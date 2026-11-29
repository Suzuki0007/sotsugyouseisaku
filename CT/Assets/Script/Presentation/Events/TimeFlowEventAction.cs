/*********************************************************************/
// * \file   TimeFlowEventAction.cs
// * \brief  イベントの部品「時間の流れを変える」（一瞬止める・スロー・元の速さ・音を消す・音を戻す）
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using UnityEngine;

/// <summary>
/// イベントの部品「時間の流れを変える」（一瞬止める・スロー・音を消す）
/// </summary>
///
/// ・一瞬止める：衝撃の瞬間、ゲームの時間を「秒数」だけ止める（0.08〜0.15 くらい）
/// ・スロー：ゲームの時間を「速さ」まで遅くする（「元の速さ」で戻す）
/// ・音を消す／戻す：全部の音を「秒数」でしぼる・戻す。大きなできごとの直後の静けさ（ノアに聞こえない世界）
/// ・シーンを移ると元に戻る。ロードしたときは何もしない
public class TimeFlowEventAction : EventAction
{
    /// <summary> 何をするか（番号で保存されるので末尾に足す） </summary>
    public enum Kind
    {
        [InspectorName("一瞬止める（ヒットストップ）")] HitStop = 0,
        [InspectorName("スロー")] Slow = 1,
        [InspectorName("元の速さ")] Normal = 2,
        [InspectorName("音を消す")] Mute = 3,
        [InspectorName("音を戻す")] Unmute = 4,
    }

    [SerializeField, Label("すること")]
    private Kind kind = Kind.HitStop;

    [SerializeField, Label("秒数", 0.0f, 10.0f)]
    [Tooltip("一瞬止める：止める秒数。スロー・元の速さ・音：変わるまでの秒数")]
    private float seconds = 0.12f;

    [SerializeField, Label("速さ（スロー）", 0.05f, 1.0f)]
    [Tooltip("スローのときの速さ（0.3 で 3 割の速さ）")]
    private float speed = 0.3f;

    [SerializeField, Label("終わるまで待つ")]
    [Tooltip("オン：止める・変わる秒数のあいだ、次の部品へ進まない")]
    private bool wait = true;

    public override void Execute(GameObject gameObject)
    {
        switch(kind)
        {
            case Kind.HitStop: TimeFlow.HitStop(seconds); break;
            case Kind.Slow:    TimeFlow.SetSpeed(speed, seconds); break;
            case Kind.Normal:  TimeFlow.SetSpeed(1.0f, seconds); break;
            case Kind.Mute:    TimeFlow.SetVolume(0.0f, seconds); break;
            case Kind.Unmute:  TimeFlow.SetVolume(1.0f, seconds); break;
        }
    }

    public override IEnumerator Run(GameObject gameObject)
    {
        Execute(gameObject);
        if(!wait) { yield break; }
        for(float t = 0.0f; t < seconds; t += Time.unscaledDeltaTime) { yield return null; }
    }

#if UNITY_EDITOR
    public void EditorSet(Kind k, float sec, float spd, bool w) { kind = k; seconds = sec; speed = spd; wait = w; }
#endif
}
