/*********************************************************************/
// * \file   VisibleSound.cs
// * \brief  音の見える揺れ：音（ループ）を鳴らし、その音に合わせて水たまりの輪・物の震え・明かりのゆらぎを出す（ノアは音ではなく揺れで気づく）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 音の見える揺れ（ノアには聞こえない音を、目に見える揺れにする）
/// </summary>
///
/// ・「音」（ループの効果音）をこの場所で鳴らす。聞こえるのはプレイヤーだけ（近づくほど大きい）
/// ・音の中の「揺れる時刻」（秒。泣き声のしゃくり上げなど）ごとに、水たまりの輪・物の震え・明かりのゆらぎを出す＝ノアはこれで気づく
/// ・「止まる条件」を満たすと、音と揺れがゆっくり止む（洗い終わった・直した）。ロードしても条件から決まる
/// ・Add Component > マップの見た目 > 音の見える揺れ
[AddComponentMenu("マップの見た目/音の見える揺れ")]
public class VisibleSound : MonoBehaviour
{
    [Header("音")]

    [SerializeField, Label("音（ループの効果音）")]
    [Tooltip("鳴らす音（SeData の「ループ」オン・3D の割合 0）。空なら揺れだけ（音なしで揺れを見せる）")]
    private SeData sound;

    [SerializeField, Label("聞こえる距離（マス）", 1.0f, 30.0f)]
    private float hearDistance = 9.0f;

    [SerializeField, Label("1 回の長さ（秒）", 0.2f, 30.0f)]
    [Tooltip("下の「揺れる時刻」をくり返す長さ。音のループの長さと同じにする")]
    private float loopSeconds = 4.0f;

    [SerializeField]
    [Tooltip("1 回の中で揺れる時刻（秒）。泣き声のしゃくり上げ・叩く音の頭など。空なら 1 回の頭だけ")]
    private List<float> pulseTimes = new List<float> { 0.0f };

    [Header("揺れる物")]

    [SerializeField]
    [Tooltip("輪を出す場所（水たまりなど）。それぞれの位置に輪が広がる")]
    private List<Transform> ringPoints = new List<Transform>();

    [SerializeField, Label("輪の大きさ（半径・マス）", 0.1f, 5.0f)]
    private float ringRadius = 0.6f;

    [SerializeField, Label("輪の色")]
    private Color ringColor = new Color(0.75f, 0.85f, 1.0f, 0.55f);

    [SerializeField, Label("輪の並び順")]
    [Tooltip("床（1）より上・キャラ（100）より下。水たまりの絵より 1 つ上")]
    private int ringOrder = 4;

    [SerializeField]
    [Tooltip("小さく震わせる物（水差し・ランタン・かけら）")]
    private List<Transform> shakeTargets = new List<Transform>();

    [SerializeField, Label("震えの強さ（マス）", 0.0f, 0.3f)]
    private float shakeStrength = 0.03f;

    [SerializeField]
    [Tooltip("揺れる時刻に一瞬明るくする明かり（Light 2D）")]
    private List<Light2D> flickerLights = new List<Light2D>();

    [SerializeField, Label("明かりのゆらぎ", 0.0f, 2.0f)]
    private float flickerAmount = 0.35f;

    [Header("止まる")]

    [SerializeField]
    [Tooltip("すべて満たすと、音と揺れがゆっくり止む（空なら止まらない）")]
    private List<GameCondition> stopConditions = new List<GameCondition>();

    [SerializeField, Label("止まるまでの秒数", 0.0f, 10.0f)]
    private float fadeOutSeconds = 2.0f;

    private SeHandle handle;
    private float startTime;
    private float lastPhase;
    private float presence = 1.0f;
    private bool stopping;
    private float checkTimer;
    private float[] lightBase;
    private float flickerBoost;

    /// <summary> 揺れた回数（確かめ用） </summary>
    public int PulseCount { get; private set; }

    /// <summary> 鳴っているか・揺れているか（確かめ用） </summary>
    public bool IsActive => presence > 0.0f && !stopping;

    /// <summary> 今の音量の割合（確かめ用） </summary>
    public float CurrentVolume { get; private set; }

    private void Awake()
    {
        lightBase = new float[flickerLights.Count];
        for(int i = 0; i < flickerLights.Count; i++) { lightBase[i] = flickerLights[i] != null ? flickerLights[i].intensity : 0.0f; }
    }

    private void OnEnable()
    {
        stopping = stopConditions.Count > 0 && GameCondition.AllMet(stopConditions);
        presence = stopping ? 0.0f : 1.0f;
        startTime = Time.time;
        lastPhase = -1.0f;
        if(!stopping && sound != null) { handle = SeManager.PlaySe(sound, transform); SeManager.SetVolumeScale(handle, 0.0f); }
    }

    private void OnDisable()
    {
        if(handle.IsValid) { SeManager.StopSe(handle); }
        handle = SeHandle.None;
        RestoreLights();
    }

    /// <summary> すぐに止める（イベントから） </summary>
    public void StopNow() { stopping = true; }

    private void Update()
    {
        if(!stopping && stopConditions.Count > 0)
        {
            checkTimer -= Time.deltaTime;
            if(checkTimer <= 0.0f) { checkTimer = 0.2f; if(GameCondition.AllMet(stopConditions)) { stopping = true; } }
        }
        if(stopping)
        {
            presence = fadeOutSeconds <= 0.0f ? 0.0f : Mathf.MoveTowards(presence, 0.0f, Time.deltaTime / fadeOutSeconds);
            if(presence <= 0.0f && handle.IsValid) { SeManager.StopSe(handle); handle = SeHandle.None; RestoreLights(); }
        }

        // 音量（近いほど大きい）
        Vector3 listener = ListenerPosition();
        float d = Vector2.Distance(listener, transform.position);
        float near = 1.0f - Mathf.Clamp01(d / Mathf.Max(0.01f, hearDistance));
        CurrentVolume = presence * near * near;
        if(handle.IsValid) { SeManager.SetVolumeScale(handle, CurrentVolume); }
        if(presence <= 0.0f) { return; }

        // 揺れる時刻をまたいだら揺らす
        float phase = Mathf.Repeat(Time.time - startTime, Mathf.Max(0.05f, loopSeconds));
        if(lastPhase >= 0.0f)
        {
            if(pulseTimes.Count == 0) { if(phase < lastPhase) { Pulse(); } }
            for(int i = 0; i < pulseTimes.Count; i++)
            {
                float p = pulseTimes[i];
                bool crossed = phase >= lastPhase ? (p > lastPhase && p <= phase) : (p > lastPhase || p <= phase);
                if(crossed) { Pulse(); }
            }
        }
        lastPhase = phase;

        // 明かりのゆらぎ（一瞬明るく、すっと戻る）
        flickerBoost = Mathf.MoveTowards(flickerBoost, 0.0f, Time.deltaTime * 3.0f);
        for(int i = 0; i < flickerLights.Count; i++)
        {
            if(flickerLights[i] != null) { flickerLights[i].intensity = lightBase[i] * (1.0f + flickerBoost * flickerAmount * presence); }
        }
    }

    private void Pulse()
    {
        PulseCount++;
        foreach(Transform t in ringPoints)
        {
            if(t != null) { PulseFx.RingAt(t.position, ringRadius, 1.4f, new Color(ringColor.r, ringColor.g, ringColor.b, ringColor.a * presence), ringOrder); }
        }
        foreach(Transform t in shakeTargets)
        {
            if(t != null && shakeStrength > 0.0f) { PulseFx.ShakeObject(t, shakeStrength * presence, 0.45f, 14.0f); }
        }
        flickerBoost = 1.0f;
    }

    private void RestoreLights()
    {
        if(lightBase == null) { return; }
        for(int i = 0; i < flickerLights.Count && i < lightBase.Length; i++) { if(flickerLights[i] != null) { flickerLights[i].intensity = lightBase[i]; } }
    }

    private static Vector3 ListenerPosition()
    {
        PlayerSwitchManager m = PlayerSwitchManager.Instance;
        if(m != null && m.CurrentPlayer != null) { return m.CurrentPlayer.transform.position; }
        Camera cam = Camera.main;
        return cam != null ? cam.transform.position : Vector3.zero;
    }

#if UNITY_EDITOR
    public void EditorSet(SeData s, float hear, float loop, List<float> times, List<Transform> rings, List<Transform> shakes, List<Light2D> lights, List<GameCondition> stops)
    {
        sound = s; hearDistance = hear; loopSeconds = loop; pulseTimes = times; ringPoints = rings; shakeTargets = shakes; flickerLights = lights; stopConditions = stops;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.6f, 0.8f, 1.0f, 0.7f);
        Gizmos.DrawWireSphere(transform.position, hearDistance);
        foreach(Transform t in ringPoints) { if(t != null) { Gizmos.DrawWireSphere(t.position, ringRadius); } }
    }
#endif
}
