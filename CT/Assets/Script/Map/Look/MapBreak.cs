/*********************************************************************/
// * \file   MapBreak.cs
// * \brief  壊れる物：前ぶれ（きしむ・ちりが落ちる）→ 割れる（破片・白い光・一瞬止まる・揺れ）→ 壊れた後（崩れの絵・穴の向こうの光・通れる）。セーブする
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 壊れる物（急に壁が壊れる・天井が落ちる・床が抜ける）
/// </summary>
///
/// ・「壊れる前」の物（壁の絵・ここをふさぐ歩けない形）と「壊れた後」の物（崩れの絵・がれき・穴から差す光・外の空）を入れる
/// ・きっかけは「壊れる条件」（仕掛け・フラグ）か、部品「壊す」。どちらも「前ぶれ」→「割れる」→「壊れた後」の順に進む
/// ・前ぶれ：壊れる前の物がきしんで震え、上からちりが落ちる（何かが起きると先に伝える）
/// ・割れる：破片が飛び散り、白い光・一瞬止まる・画面の揺れ・砂ぼこり。そのあと壊れる前の物を消し、壊れた後の物を出す
/// ・壊れたことはセーブする。ロードすると壊れた後から始まる（破片・揺れは出さない）
/// ・Add Component > マップの見た目 > 壊れる物
[AddComponentMenu("マップの見た目/壊れる物")]
public class MapBreak : MonoBehaviour
{
    //=====================================================================
    // 変数
    //=====================================================================

    [SerializeField, Label("セーブの ID")]
    [Tooltip("壊れたことをセーブする名前（シーンの中で重ならないように）。空なら階層の名前")]
    private string saveId = "";

    [SerializeField, Label("壊れる前の物")]
    [Tooltip("壊れるまで見えている物（壁の絵・ここをふさぐ歩けない形〔WalkAreaExclude〕）。壊れると非表示")]
    private GameObject[] before = new GameObject[0];

    [SerializeField, Label("壊れた後の物")]
    [Tooltip("壊れてから出る物（崩れの絵・がれき・穴から差す光・外の空）。壊れるまで非表示")]
    private GameObject[] after = new GameObject[0];

    [SerializeField]
    [Tooltip("壊れる条件（すべて満たすと壊れる）。空なら部品「壊す」でだけ壊れる")]
    private List<GameCondition> conditions = new List<GameCondition>();

    [Header("前ぶれ")]

    [SerializeField, Label("前ぶれの秒数", 0.0f, 10.0f)]
    [Tooltip("きしむ・ちりが落ちる時間（0 で前ぶれなし＝本当に急に壊れる）")]
    private float warnSeconds = 1.2f;

    [SerializeField, Label("前ぶれの音")]
    private SeData warnSound;

    [Header("割れる")]

    [SerializeField, Label("破片の絵")]
    [Tooltip("飛び散る破片の絵（壁のかけら）。空なら柔らかい丸")]
    private Sprite debrisSprite;

    [SerializeField, Label("破片の数", 0, 60)]
    private int debrisCount = 16;

    [SerializeField, Label("破片の大きさ", 0.05f, 2.0f)]
    private float debrisScale = 0.25f;

    [SerializeField, Label("破片の色")]
    private Color debrisColor = new Color(0.85f, 0.83f, 0.8f, 1.0f);

    [SerializeField, Label("白い光")]
    [Tooltip("割れた瞬間、画面を白く光らせる")]
    private bool flash = true;

    [SerializeField, Label("一瞬止める（秒）", 0.0f, 0.5f)]
    [Tooltip("割れた瞬間のヒットストップ（0 で止めない）")]
    private float hitStop = 0.1f;

    [SerializeField, Label("画面の揺れ（マス）", 0.0f, 1.0f)]
    private float shake = 0.35f;

    [SerializeField, Label("割れる音")]
    private SeData breakSound;

    [SerializeField, Label("砂ぼこりの色")]
    private Color dustColor = new Color(0.9f, 0.88f, 0.84f, 0.7f);

    private bool broken;
    private bool breaking;
    private float checkTimer;
    private string saveKey;

    /// <summary> 壊れているか </summary>
    public bool IsBroken => broken;

    /// <summary> 壊れている途中か </summary>
    public bool IsBreaking => breaking;

    /// <summary> 前ぶれ＋割れるまでの秒数 </summary>
    public float TotalSeconds => warnSeconds + 0.6f;

    //=====================================================================
    // 公開
    //=====================================================================

    /// <summary> 壊す（前ぶれから） </summary>
    public void Break()
    {
        if(broken || breaking) { return; }
        if(!string.IsNullOrEmpty(saveKey)) { Save.SetPending(saveKey, true); }
        if(!isActiveAndEnabled) { SetBroken(true); return; }
        StartCoroutine(BreakRoutine());
    }

    //=====================================================================
    // 実行中
    //=====================================================================

    private void Start()
    {
        saveKey = "Break/" + gameObject.scene.name + "/" + (string.IsNullOrEmpty(saveId) ? PathOf(transform) : saveId);
        bool saved = Save.Get(saveKey, false);
        bool met = conditions.Count > 0 && GameCondition.AllMet(conditions);
        SetBroken(saved || met);
    }

    private void LateUpdate()
    {
        if(conditions.Count == 0 || broken || breaking) { return; }
        checkTimer -= Time.deltaTime;
        if(checkTimer > 0.0f) { return; }
        checkTimer = 0.2f;
        if(GameCondition.AllMet(conditions)) { Break(); }
    }

    private IEnumerator BreakRoutine()
    {
        breaking = true;
        Bounds b = BoundsOf(before);

        // 前ぶれ：きしむ（震える）・上からちりが落ちる
        if(warnSeconds > 0.0f)
        {
            if(warnSound != null) { SeManager.PlaySe(warnSound, b.center); }
            var bases = new Vector3[before.Length];
            for(int i = 0; i < before.Length; i++) { if(before[i] != null) { bases[i] = before[i].transform.localPosition; } }
            float dustTimer = 0.0f;
            for(float t = 0.0f; t < warnSeconds; t += Time.deltaTime)
            {
                float k = t / warnSeconds;
                float amp = Mathf.Lerp(0.01f, 0.05f, k);
                for(int i = 0; i < before.Length; i++)
                {
                    if(before[i] == null) { continue; }
                    float n = Mathf.PerlinNoise(Time.time * 35.0f, i * 3.1f) - 0.5f;
                    before[i].transform.localPosition = bases[i] + new Vector3(n * 2.0f * amp, 0.0f, 0.0f);
                }
                dustTimer -= Time.deltaTime;
                if(dustTimer <= 0.0f)
                {
                    dustTimer = Mathf.Lerp(0.35f, 0.12f, k);
                    MapFx.Dust(new Vector2(b.center.x, b.max.y), b.size.x, 3, dustColor, false);
                    CameraShake.Shake(0.03f + 0.05f * k, 0.2f);
                }
                yield return null;
            }
            for(int i = 0; i < before.Length; i++) { if(before[i] != null) { before[i].transform.localPosition = bases[i]; } }
        }

        // 割れる
        if(breakSound != null) { SeManager.PlaySe(breakSound, b.center); }
        if(flash) { ScreenCurtain.Fade(0.75f, 0.0f, Color.white); }
        if(hitStop > 0.0f) { TimeFlow.HitStop(hitStop); }
        if(shake > 0.0f) { CameraShake.Shake(shake, 0.6f); }
        SetBroken(true);
        MapFx.Dust(new Vector2(b.center.x, b.min.y), b.size.x * 1.3f, 30, dustColor, true);
        StartCoroutine(Debris(b));
        if(flash)
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0.05f, hitStop));
            ScreenCurtain.Fade(0.0f, 0.45f, Color.white);
        }
        yield return new WaitForSeconds(0.5f);
        breaking = false;
    }

    private IEnumerator Debris(Bounds b)
    {
        if(debrisCount <= 0) { yield break; }
        var rnd = new System.Random(Mathf.RoundToInt(b.center.x * 97.0f) + Mathf.RoundToInt(b.center.y * 131.0f));
        var root = new GameObject("破片（自動）");
        var pieces = new Transform[debrisCount];
        var vel = new Vector2[debrisCount];
        var land = new float[debrisCount];
        var spin = new float[debrisCount];
        var renderers = new SpriteRenderer[debrisCount];
        Sprite sprite = debrisSprite != null ? debrisSprite : MapFx.SoftDot;
        Material lit = Resources.Load<Material>("Presentation/Materials/Mat_Weather_Lit");
        for(int i = 0; i < debrisCount; i++)
        {
            var go = new GameObject("破片");
            go.transform.SetParent(root.transform, false);
            float x = Mathf.Lerp(b.min.x, b.max.x, (float)rnd.NextDouble());
            float y = Mathf.Lerp(b.min.y, b.max.y, (float)rnd.NextDouble());
            go.transform.position = new Vector3(x, y, 0.0f);
            float s = debrisScale * Mathf.Lerp(0.5f, 1.3f, (float)rnd.NextDouble());
            go.transform.localScale = new Vector3(s, s, 1.0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if(lit != null) { sr.sharedMaterial = lit; }
            sr.color = debrisColor * Mathf.Lerp(0.75f, 1.0f, (float)rnd.NextDouble());
            sr.sortingOrder = 101;
            renderers[i] = sr;
            pieces[i] = go.transform;
            float dir = x < b.center.x ? -1.0f : 1.0f;
            vel[i] = new Vector2(dir * Mathf.Lerp(0.5f, 3.0f, (float)rnd.NextDouble()), Mathf.Lerp(1.5f, 5.0f, (float)rnd.NextDouble()));
            land[i] = b.min.y - Mathf.Lerp(0.1f, 1.4f, (float)rnd.NextDouble());
            spin[i] = Mathf.Lerp(-400.0f, 400.0f, (float)rnd.NextDouble());
        }
        const float Gravity = -14.0f;
        for(float t = 0.0f; t < 3.2f; t += Time.deltaTime)
        {
            float dt = Time.deltaTime;
            float fade = t < 2.2f ? 1.0f : 1.0f - (t - 2.2f);
            for(int i = 0; i < debrisCount; i++)
            {
                Transform p = pieces[i];
                Vector3 pos = p.position;
                if(pos.y > land[i] || vel[i].y > 0.0f)
                {
                    vel[i].y += Gravity * dt;
                    pos += (Vector3)(vel[i] * dt);
                    p.Rotate(0.0f, 0.0f, spin[i] * dt);
                    if(pos.y <= land[i] && vel[i].y < 0.0f)
                    {
                        pos.y = land[i];
                        // 1 回だけ小さく跳ねる
                        vel[i] = new Vector2(vel[i].x * 0.4f, Mathf.Abs(vel[i].y) > 2.0f ? -vel[i].y * 0.25f : 0.0f);
                        spin[i] *= 0.3f;
                        if(Mathf.Approximately(vel[i].y, 0.0f)) { vel[i] = Vector2.zero; }
                    }
                    p.position = pos;
                }
                Color c = renderers[i].color; c.a = fade; renderers[i].color = c;
            }
            yield return null;
        }
        Destroy(root);
    }

    private void SetBroken(bool value)
    {
        broken = value;
        foreach(GameObject go in before) { if(go != null && go.activeSelf == value) { go.SetActive(!value); } }
        foreach(GameObject go in after) { if(go != null && go.activeSelf != value) { go.SetActive(value); } }
    }

    private Bounds BoundsOf(GameObject[] objects)
    {
        bool any = false;
        Bounds b = new Bounds(transform.position, new Vector3(2.0f, 2.0f, 0.0f));
        foreach(GameObject go in objects)
        {
            if(go == null) { continue; }
            foreach(Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                if(!any) { b = r.bounds; any = true; } else { b.Encapsulate(r.bounds); }
            }
        }
        return b;
    }

    private static string PathOf(Transform t)
    {
        string path = t.name;
        for(Transform p = t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
        return path;
    }

#if UNITY_EDITOR
    public void EditorSet(string id, GameObject[] beforeObjects, GameObject[] afterObjects, Sprite debris, float warn)
    {
        saveId = id; before = beforeObjects; after = afterObjects; debrisSprite = debris; warnSeconds = warn;
    }
    public List<GameCondition> EditorConditions => conditions;
    public GameObject[] EditorBefore => before;
    public GameObject[] EditorAfter => after;
#endif
}
