/*********************************************************************/
// * \file   LightRig.cs
// * \brief  光のセット：部屋の明かり（子の Light 2D）と部屋の色味の組み合わせを「状態」として覚え、なめらかに／ちらついて／一瞬で切り替える
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 光のセット（部屋の明かりの組み合わせを切り替える）
/// </summary>
///
/// ・部屋の明かりの親に付ける。子の明かり（Light 2D）の明るさ・色と、部屋の色味（場所の色味）を「状態」として覚える（青が主・黄が主・停電・非常灯 など）
/// ・Inspector の「今の明かりを状態として保存」で、シーンで調整した明かりをそのまま状態にできる。「この状態を見る」でエディタでも切り替わる
/// ・切り替えは部品「光のセットを切り替える」から。切り替え方は なめらか／ちらついてから／一瞬
/// ・切り替えた状態はセーブする（ロードすると同じ明かり）。演出の窓口の「光」（全体の光）とは別に、部屋の中の明かりだけを変える
/// ・Add Component > マップの見た目 > 光のセット
[AddComponentMenu("マップの見た目/光のセット")]
[DisallowMultipleComponent]
public class LightRig : MonoBehaviour
{
    /// <summary> 切り替え方（番号で保存されるので末尾に足す） </summary>
    public enum SwitchStyle
    {
        [InspectorName("なめらか")] Smooth = 0,
        [InspectorName("ちらついてから（停電・電気が戻る）")] Flicker = 1,
        [InspectorName("一瞬")] Cut = 2,
    }

    [System.Serializable]
    public class Entry
    {
        [Label("明かり")]
        public Light2D light;

        [Label("明るさ", 0.0f, 5.0f)]
        [Tooltip("0 で消す")]
        public float intensity = 1.0f;

        [Label("色")]
        public Color color = Color.white;
    }

    [System.Serializable]
    public class State
    {
        [Label("名前")]
        [Tooltip("部品「光のセットを切り替える」で選ぶ名前（青が主・停電 など）")]
        public string name = "通常";

        [Label("部屋の色味も変える")]
        [Tooltip("オン：「部屋の色味」（場所の色味）の色と明るさも、この状態の値にする")]
        public bool changeTone = false;

        [Label("部屋の色")]
        public Color toneColor = Color.white;

        [Label("部屋の明るさ", 0.0f, 2.0f)]
        public float toneIntensity = 1.0f;

        [Tooltip("明かりごとの明るさ・色（書いていない明かりはそのまま）")]
        public List<Entry> lights = new List<Entry>();
    }

    //=====================================================================
    // 変数
    //=====================================================================

    [SerializeField, Label("セーブの ID")]
    [Tooltip("切り替えた状態をセーブする名前（シーンの中で重ならないように）。空なら階層の名前")]
    private string saveId = "";

    [SerializeField, Label("部屋の色味")]
    [Tooltip("状態の「部屋の色味も変える」で値を書き換える「場所の色味」（空ならしない）")]
    private AreaTone tone;

    [SerializeField, Label("はじめの状態")]
    [Tooltip("シーンを始めたときの状態の番号（セーブがあればそちら）")]
    private int startState = 0;

    [SerializeField]
    private List<State> states = new List<State>();

    private int current = -1;
    private Coroutine running;
    private string saveKey;

    /// <summary> 今の状態の名前（確かめ用） </summary>
    public string CurrentName => current >= 0 && current < states.Count ? states[current].name : "";

    public IReadOnlyList<State> States => states;

    //=====================================================================
    // 公開
    //=====================================================================

    /// <summary> 名前で状態を切り替える（見つからなければ false） </summary>
    public bool Switch(string stateName, SwitchStyle style, float seconds)
    {
        int i = IndexOf(stateName);
        if(i < 0) { Debug.LogWarning("光のセット「" + name + "」に状態「" + stateName + "」がありません", this); return false; }
        Switch(i, style, seconds);
        return true;
    }

    public void Switch(int index, SwitchStyle style, float seconds)
    {
        if(index < 0 || index >= states.Count) { return; }
        current = index;
        if(!string.IsNullOrEmpty(saveKey)) { Save.SetPending(saveKey, states[index].name); }
        if(running != null) { StopCoroutine(running); running = null; }
        if(!isActiveAndEnabled || style == SwitchStyle.Cut || seconds <= 0.0f) { ApplyNow(states[index], 0.0f); return; }
        running = StartCoroutine(style == SwitchStyle.Flicker ? FlickerTo(states[index], seconds) : BlendTo(states[index], seconds));
    }

    public int IndexOf(string stateName)
    {
        for(int i = 0; i < states.Count; i++) { if(states[i] != null && states[i].name == stateName) { return i; } }
        return -1;
    }

    //=====================================================================
    // 実行中
    //=====================================================================

    private void Start()
    {
        if(states.Count == 0) { return; }
        saveKey = "LightRig/" + gameObject.scene.name + "/" + (string.IsNullOrEmpty(saveId) ? PathOf(transform) : saveId);
        string saved = Save.Get(saveKey, "");
        int i = string.IsNullOrEmpty(saved) ? -1 : IndexOf(saved);
        current = i >= 0 ? i : Mathf.Clamp(startState, 0, states.Count - 1);
        ApplyNow(states[current], 0.0f);
    }

    private IEnumerator BlendTo(State s, float seconds)
    {
        int n = s.lights.Count;
        var fromI = new float[n];
        var fromC = new Color[n];
        for(int i = 0; i < n; i++)
        {
            Light2D l = s.lights[i].light;
            if(l == null) { continue; }
            fromI[i] = l.enabled ? BaseIntensity(l) : 0.0f;
            fromC[i] = l.color;
        }
        if(s.changeTone && tone != null) { tone.SetTone(s.toneColor, s.toneIntensity, seconds); }
        for(float t = 0.0f; t < seconds; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0.0f, 1.0f, t / seconds);
            for(int i = 0; i < n; i++)
            {
                Entry e = s.lights[i];
                if(e.light == null) { continue; }
                SetLight(e.light, Mathf.Lerp(fromI[i], e.intensity, k), Color.Lerp(fromC[i], e.color, k));
            }
            yield return null;
        }
        ApplyNow(s, -1.0f);
        running = null;
    }

    private IEnumerator FlickerTo(State s, float seconds)
    {
        // 今の明かりのまま数回またたいて、一度消えてから新しい状態へ（停電・電気が戻る）
        var lights = GetComponentsInChildren<Light2D>(true);
        var saved = new float[lights.Length];
        for(int i = 0; i < lights.Length; i++) { saved[i] = lights[i].enabled ? BaseIntensity(lights[i]) : 0.0f; }
        float[] pattern = { 0.06f, 0.1f, 0.05f, 0.22f, 0.04f, 0.08f };
        for(int p = 0; p < pattern.Length; p++)
        {
            bool off = (p % 2) == 0;
            for(int i = 0; i < lights.Length; i++) { SetLight(lights[i], off ? saved[i] * 0.12f : saved[i], lights[i].color); }
            yield return new WaitForSeconds(pattern[p]);
        }
        for(int i = 0; i < lights.Length; i++) { SetLight(lights[i], 0.0f, lights[i].color); }
        if(s.changeTone && tone != null) { tone.SetTone(s.toneColor, s.toneIntensity, 0.0f); }
        yield return new WaitForSeconds(Mathf.Max(0.1f, seconds * 0.3f));
        running = StartCoroutine(BlendTo(s, Mathf.Max(0.05f, seconds * 0.7f)));
    }

    private void ApplyNow(State s, float toneSeconds)
    {
        foreach(Entry e in s.lights) { if(e.light != null) { SetLight(e.light, e.intensity, e.color); } }
        if(toneSeconds >= 0.0f && s.changeTone && tone != null) { tone.SetTone(s.toneColor, s.toneIntensity, toneSeconds); }
    }

    private static float BaseIntensity(Light2D l)
    {
        return l.intensity;
    }

    private static void SetLight(Light2D l, float intensity, Color c)
    {
        bool on = intensity > 0.001f;
        if(l.enabled != on) { l.enabled = on; }
        l.color = c;
        if(l.TryGetComponent(out LightFlicker f)) { f.SetBaseIntensity(intensity); if(!Application.isPlaying) { l.intensity = intensity; } }
        else { l.intensity = intensity; }
    }

    private static string PathOf(Transform t)
    {
        string path = t.name;
        for(Transform p = t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
        return path;
    }

#if UNITY_EDITOR
    //=====================================================================
    // エディタ（作る道具・レシピ）
    //=====================================================================

    public List<State> EditorStates => states;
    public AreaTone EditorTone { get => tone; set => tone = value; }
    public void EditorSetStart(int i) { startState = i; }
    public void EditorSetSaveId(string id) { saveId = id; }

    /// <summary> 子の明かりの今の値を、その名前の状態として保存する（あれば上書き） </summary>
    public State EditorCapture(string stateName)
    {
        int i = IndexOf(stateName);
        State s = i >= 0 ? states[i] : new State { name = stateName };
        if(i < 0) { states.Add(s); }
        s.lights.Clear();
        foreach(Light2D l in GetComponentsInChildren<Light2D>(true))
        {
            if(l.lightType == Light2D.LightType.Global) { continue; }
            s.lights.Add(new Entry { light = l, intensity = l.enabled && l.gameObject.activeInHierarchy ? l.intensity : 0.0f, color = l.color });
        }
        if(tone != null) { s.toneColor = tone.ToneColor; s.toneIntensity = tone.ToneIntensity; }
        return s;
    }

    /// <summary> エディタで状態を見る（明かりに値を入れる。部屋の色味の値も書き換える） </summary>
    public void EditorPreview(int index)
    {
        if(index < 0 || index >= states.Count) { return; }
        State s = states[index];
        foreach(Entry e in s.lights)
        {
            if(e.light == null) { continue; }
            UnityEditor.Undo.RecordObject(e.light, "光のセットを見る");
            e.light.enabled = e.intensity > 0.001f;
            e.light.intensity = e.intensity;
            e.light.color = e.color;
        }
        if(s.changeTone && tone != null) { UnityEditor.Undo.RecordObject(tone, "光のセットを見る"); tone.EditorSetTone(s.toneColor, s.toneIntensity); }
    }
#endif
}
