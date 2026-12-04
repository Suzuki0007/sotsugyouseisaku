/*********************************************************************/
// * \file   Chorus.cs
// * \brief  声を合わせる：何体かの歌と光を、ばらばら → 同じ拍にそろえる
// *
// * \author kura
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 声を合わせる（集まった音楽生物の歌と光を、同じ拍にそろえる）
/// </summary>
///
/// ・イベントの部品「声を合わせる」から「歌い出す」「そろえる」「やめる」を呼ぶ
/// ・歌い出すと、1 体ずつずれて歌い、光もばらばらに脈打つ。そろえると、全員が同じ拍になる
/// ・ノアには歌が聞こえないので、光でそろったことが分かる
/// ・セーブはしない（イベントの中だけで使う）
[AddComponentMenu("音/声を合わせる")]
[DisallowMultipleComponent]
public class Chorus : MonoBehaviour
{
    //=====================================================================
    // 変数
    //=====================================================================

    [SerializeField]
    [Tooltip("歌う物の光（Light 2D）。1 体に 1 つ")]
    private List<Light2D> lights = new List<Light2D>();

    [SerializeField]
    [Tooltip("歌（ループの効果音）。同じ速さの物を入れる")]
    private List<SeData> songs = new List<SeData>();

    [SerializeField, Label("拍の速さ（BPM）", 30.0f, 240.0f)]
    private float bpm = 90.0f;

    [SerializeField, Label("脈の明るさ", 0.0f, 5.0f)]
    private float peak = 1.4f;

    [SerializeField, Label("ばらばらのとき、次の 1 つが歌い出すまで（秒）", 0.0f, 3.0f)]
    private float stagger = 0.45f;

    private enum State { Silent, Ragged, Synced }

    private State state = State.Silent;
    private readonly List<SeHandle> handles = new List<SeHandle>();
    private float clock;
    private int started;
    private float presence;
    private float blend;
    private float fadeSeconds = 1.0f;

    /// <summary> 歌っているか（確かめ用） </summary>
    public bool IsSinging => state != State.Silent;

    /// <summary> 全員そろったか（確かめ用） </summary>
    public bool IsSynced => state == State.Synced && blend >= 1.0f;

    //=====================================================================
    // 操作
    //=====================================================================

    /// <summary> ばらばらに歌い出す </summary>
    public void Begin()
    {
        StopSongs();
        state = State.Ragged;
        clock = 0.0f;
        started = 0;
        blend = 0.0f;
    }

    /// <summary> 全員の歌を同じ所から始めて、光を同じ拍にする </summary>
    public void Sync()
    {
        StopSongs();
        state = State.Synced;
        clock = 0.0f;
        for(int i = 0; i < songs.Count; i++) { PlaySong(i); }
    }

    /// <summary> 歌をやめる（光はゆっくり消える） </summary>
    public void Stop(float seconds)
    {
        state = State.Silent;
        fadeSeconds = Mathf.Max(0.01f, seconds);
    }

    //=====================================================================
    // 実行中
    //=====================================================================

    private void OnEnable() { ApplyLights(); }

    private void OnDisable() { StopSongs(); }

    private void Update()
    {
        if(state == State.Silent && presence <= 0.0f) { return; }

        clock += Time.deltaTime;
        if(state == State.Ragged && started < songs.Count && clock >= started * stagger) { PlaySong(started++); }

        float goal = state == State.Silent ? 0.0f : 1.0f;
        presence = Mathf.MoveTowards(presence, goal, Time.deltaTime / fadeSeconds);
        if(state == State.Synced) { blend = Mathf.MoveTowards(blend, 1.0f, Time.deltaTime); }

        for(int i = 0; i < handles.Count; i++) { SeManager.SetVolumeScale(handles[i], presence * 0.6f); }
        if(state == State.Silent && presence <= 0.0f) { StopSongs(); }

        ApplyLights();
    }

    private void ApplyLights()
    {
        float beat = bpm / 60.0f;
        for(int i = 0; i < lights.Count; i++)
        {
            if(lights[i] == null) { continue; }
            // ばらばら：1 体ごとに速さとずれが違う／そろう：全員が同じ
            float ragged = Pulse(clock * beat * (0.65f + 0.13f * i) + 0.31f * i);
            float together = Pulse(clock * beat);
            lights[i].intensity = peak * presence * (0.25f + 0.75f * Mathf.Lerp(ragged, together, blend));
        }
    }

    private static float Pulse(float phase) { return Mathf.Exp(-Mathf.Repeat(phase, 1.0f) * 4.0f); }

    private void PlaySong(int index)
    {
        if(songs[index] == null) { return; }
        SeHandle h = SeManager.PlaySe(songs[index], transform);
        if(h.IsValid) { handles.Add(h); SeManager.SetVolumeScale(h, presence * 0.6f); }
    }

    private void StopSongs()
    {
        for(int i = 0; i < handles.Count; i++) { SeManager.StopSe(handles[i]); }
        handles.Clear();
    }

#if UNITY_EDITOR
    public void EditorSet(List<Light2D> l, List<SeData> s) { lights = l; songs = s; }
#endif
}
