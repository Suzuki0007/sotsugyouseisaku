/*********************************************************************/
// * \file   WorldSong.cs
// * \brief  その場で歌う：直した音楽生物などが、その場で小さく歌う（近づくと聞こえる・歌に合わせて光が脈打つ）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// その場で歌う（直した音楽生物が、自分の歌を小さく鳴らす）
/// </summary>
///
/// ・条件（フラグ・仕掛け）か「色の戻り具合」を満たすと歌い出す。近づくほど大きく聞こえる（離れると聞こえない）
/// ・ノアには聞こえないので、歌に合わせて「脈打つ光」が明るくなる（ノアはこれで歌っていると知る）
/// ・BGM の拍に合わせて歌い始められる（曲の速さ BPM と、1 小節の拍の数を入れる）
/// ・近くで歌っている間は BGM を少し下げる。同時に聞こえるのは近い 2 つまで（ほかは小さくしぼる）
/// ・ロードしたときは条件から決める（セーブは増えない）
/// ・Add Component > 音 > その場で歌う（音楽生物に付ける）
[AddComponentMenu("音/その場で歌う")]
[DisallowMultipleComponent]
public class WorldSong : MonoBehaviour
{
    /// <summary> 歌い出すきっかけ（番号で保存されるので末尾に足す） </summary>
    public enum Source
    {
        [InspectorName("条件（フラグ・仕掛け）")] Condition = 0,
        [InspectorName("色の戻り具合（調律した分）")] RestoreAmount = 1,
    }

    //=====================================================================
    // 変数
    //=====================================================================

    [Header("歌")]

    [SerializeField, Label("歌（ループの効果音）")]
    [Tooltip("歌う音。SeData の「ループ」をオンにし、3D の割合（spatialBlend）は 0 にした物（遠さの音量はこの部品が決める）。部屋の曲と同じ調・速さの物がよい")]
    private SeData song;

    [SerializeField, Label("聞こえる距離（マス）", 1.0f, 30.0f)]
    [Tooltip("この距離より遠いと聞こえない。近づくほど大きくなる")]
    private float hearDistance = 7.0f;

    [SerializeField, Label("いちばん大きく聞こえる距離（マス）", 0.0f, 10.0f)]
    [Tooltip("この距離より近いと、いちばん大きい音（SeData の音量）")]
    private float fullDistance = 1.5f;

    [Header("歌い出すきっかけ")]

    [SerializeField, Label("きっかけ")]
    [Tooltip("条件＝下の条件をすべて満たすと歌う（空なら最初から歌う）。色の戻り具合＝しきい値を超えると歌う")]
    private Source source = Source.Condition;

    [SerializeField]
    [Tooltip("歌い出す条件（すべて満たすと歌う。直したフラグ・仕掛けの状態など。空なら最初から）")]
    private List<GameCondition> conditions = new List<GameCondition>();

    [SerializeField, Label("戻り具合のしきい値", 0.0f, 1.0f)]
    [Tooltip("「色の戻り具合」がこの値以上で歌う")]
    private float threshold = 0.25f;

    [Header("拍に合わせる")]

    [SerializeField, Label("部屋の曲の速さ（BPM）", 0.0f, 240.0f)]
    [Tooltip("0 なら拍を待たずにすぐ歌う。入れると、BGM の小節の頭まで待ってから歌い出す（光の脈も拍に合う）")]
    private float bpm = 0.0f;

    [SerializeField, Label("1 小節の拍の数", 1.0f, 8.0f)]
    [Tooltip("4 拍子なら 4、3 拍子なら 3")]
    private int beatsPerBar = 4;

    [Header("まわりの音")]

    [SerializeField, Label("BGM を下げる割合", 0.0f, 0.8f)]
    [Tooltip("いちばん近いときに BGM をどれだけ下げるか（0.3 で 3 割下げる）。0 なら下げない")]
    private float bgmDuck = 0.3f;

    [Header("脈打つ光（ノアに見える歌）")]

    [SerializeField, Label("光")]
    [Tooltip("歌に合わせて明るくなる光（Light 2D）。空なら子から探す。なければ光はなし")]
    private Light2D pulseLight;

    [SerializeField, Label("歌っていないときの明るさ", 0.0f, 3.0f)]
    private float lightIdle = 0.0f;

    [SerializeField, Label("脈の明るさ", 0.0f, 5.0f)]
    [Tooltip("拍ごとにここまで明るくなって、すっと戻る")]
    private float lightPeak = 1.2f;

    [SerializeField, Label("脈の速さ（拍がないとき・秒）", 0.2f, 4.0f)]
    [Tooltip("BPM が 0 のときの脈の間")]
    private float pulseInterval = 0.75f;

    //=====================================================================
    // 状態
    //=====================================================================

    private static readonly List<WorldSong> active = new List<WorldSong>();
    private static int lastRankFrame = -1;
    private const int MaxAudible = 2;

    private SeHandle handle;
    private bool wanted;
    private bool waitingBar;
    private float checkTimer;
    private float presence;        // 歌っている割合（0〜1。歌い出し・やめるときにゆっくり）
    private float closeness;       // 近さ（0〜1）
    private bool audibleRank;      // 近い 2 つに入っているか
    private float lastBgmTime = -1.0f;

    /// <summary> 歌っているか（確かめ用） </summary>
    public bool IsSinging => handle.IsValid && SeManager.IsPlaying(handle);

    /// <summary> 今の音量の割合（確かめ用） </summary>
    public float CurrentVolume { get; private set; }

    /// <summary> 今の光の明るさ（確かめ用） </summary>
    public float CurrentLight => pulseLight != null ? pulseLight.intensity : 0.0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        active.Clear();
        lastRankFrame = -1;
    }

    //=====================================================================
    // 実行中
    //=====================================================================

    private void Awake()
    {
        if(pulseLight == null) { pulseLight = GetComponentInChildren<Light2D>(true); }
    }

    private void OnEnable()
    {
        if(!active.Contains(this)) { active.Add(this); }
        wanted = Wanted();
        // ロード・シーンに入ったとき：すでに満たしていれば、拍を待たずに歌っている状態から
        presence = wanted ? 1.0f : 0.0f;
        if(wanted) { StartSong(); }
        ApplyLight(0.0f);
    }

    private void OnDisable()
    {
        active.Remove(this);
        StopSong();
    }

    private void Update()
    {
        checkTimer -= Time.deltaTime;
        if(checkTimer <= 0.0f)
        {
            checkTimer = 0.2f;
            bool w = Wanted();
            if(w && !wanted) { waitingBar = bpm > 0.0f; if(!waitingBar) { StartSong(); } }
            if(!w && wanted) { waitingBar = false; }
            wanted = w;
        }

        // 小節の頭を待つ（曲の再生位置が小節の境目をまたいだら歌い出す）
        float bgmTime = BgmManager.HasInstance ? BgmManager.Instance.CurrentTime : -1.0f;
        if(waitingBar)
        {
            if(bgmTime < 0.0f) { waitingBar = false; StartSong(); }
            else if(lastBgmTime >= 0.0f)
            {
                float bar = 60.0f / bpm * Mathf.Max(1, beatsPerBar);
                if(Mathf.Floor(bgmTime / bar) != Mathf.Floor(lastBgmTime / bar) || bgmTime < lastBgmTime) { waitingBar = false; StartSong(); }
            }
        }
        lastBgmTime = bgmTime;

        // 歌っている割合
        float goal = wanted && !waitingBar ? 1.0f : 0.0f;
        presence = Mathf.MoveTowards(presence, goal, Time.deltaTime / 1.2f);
        if(presence <= 0.0f && goal <= 0.0f && handle.IsValid) { StopSong(); }

        RankAll();

        // 近さと音量
        Vector3 listener = ListenerPosition();
        float d = Vector2.Distance(listener, transform.position);
        closeness = 1.0f - Mathf.Clamp01((d - fullDistance) / Mathf.Max(0.01f, hearDistance - fullDistance));
        closeness = closeness * closeness;
        CurrentVolume = presence * closeness * (audibleRank ? 1.0f : 0.15f);
        if(handle.IsValid) { SeManager.SetVolumeScale(handle, CurrentVolume); }
        if(bgmDuck > 0.0f && CurrentVolume > 0.001f) { BgmManager.SetDuck(bgmDuck * CurrentVolume); }

        // 脈打つ光（拍の頭で明るく、すっと戻る）
        float phase = bpm > 0.0f && bgmTime >= 0.0f ? Mathf.Repeat(bgmTime * bpm / 60.0f, 1.0f) : Mathf.Repeat(Time.time / pulseInterval, 1.0f);
        ApplyLight(phase);
    }

    private void ApplyLight(float phase)
    {
        if(pulseLight == null) { return; }
        float beat = Mathf.Exp(-phase * 5.0f);   // 拍の頭で 1、すぐに小さく
        pulseLight.intensity = lightIdle + (lightPeak - lightIdle) * presence * (0.35f + 0.65f * beat);
        if(presence <= 0.0f && lightIdle <= 0.0f) { pulseLight.intensity = 0.0f; }
    }

    /// <summary> 近い 2 つだけをふつうの音量にする（1 フレームに 1 回だけ並べる。確保なし） </summary>
    private static void RankAll()
    {
        if(lastRankFrame == Time.frameCount) { return; }
        lastRankFrame = Time.frameCount;
        Vector3 listener = ListenerPosition();
        for(int i = 0; i < active.Count; i++)
        {
            WorldSong s = active[i];
            float di = s.presence > 0.0f ? Vector2.Distance(listener, s.transform.position) : float.MaxValue;
            int closer = 0;
            for(int j = 0; j < active.Count; j++)
            {
                if(i == j) { continue; }
                WorldSong o = active[j];
                if(o.presence <= 0.0f) { continue; }
                float dj = Vector2.Distance(listener, o.transform.position);
                if(dj < di || (Mathf.Approximately(dj, di) && j < i)) { closer++; }
            }
            s.audibleRank = closer < MaxAudible;
        }
    }

    private static Vector3 ListenerPosition()
    {
        PlayerSwitchManager m = PlayerSwitchManager.Instance;
        if(m != null && m.CurrentPlayer != null) { return m.CurrentPlayer.transform.position; }
        Camera cam = Camera.main;
        return cam != null ? cam.transform.position : Vector3.zero;
    }

    private bool Wanted()
    {
        if(source == Source.RestoreAmount) { return PresentationDirector.RestoreAmount >= threshold; }
        return GameCondition.AllMet(conditions);
    }

    private void StartSong()
    {
        if(song == null || (handle.IsValid && SeManager.IsPlaying(handle))) { return; }
        handle = SeManager.PlaySe(song, transform);
        if(handle.IsValid) { SeManager.SetVolumeScale(handle, 0.0f); }
    }

    private void StopSong()
    {
        if(handle.IsValid) { SeManager.StopSe(handle); }
        handle = SeHandle.None;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1.0f, 0.85f, 0.4f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, hearDistance);
        Gizmos.color = new Color(1.0f, 0.85f, 0.4f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, fullDistance);
    }

    public void EditorSet(SeData s, Source src, float thr, float hear, float bpmValue, Light2D light)
    {
        song = s; source = src; threshold = thr; hearDistance = hear; bpm = bpmValue; pulseLight = light;
    }

    public List<GameCondition> EditorConditions => conditions;
#endif
}
