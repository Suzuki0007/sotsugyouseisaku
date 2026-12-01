/*********************************************************************/
// * \file   HearingEventAction.cs
// * \brief  イベントの部品「聞こえ方を変える」：全体の音をこもらせる・澄ませる（ノアの耳で聞く場面）
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using UnityEngine;

/// <summary>
/// イベントの部品「聞こえ方を変える」（全体の音をこもらせる・澄ませる）
/// </summary>
///
/// ・こもる＝壁越し・水の中のような音（高い音が消える）。ノアの耳の感じ方に入る場面（目を覚ましたあと・ショックのあと）に
/// ・澄む＝元に戻す。シーンを移ると自動で澄む。セーブはしない（ロードすると澄んだ音）
/// ・効果音もBGMも全部にかかる（プレイヤーだけに聞こえる音を目立たせたいときは、こもらせる前に鳴らす）
public class HearingEventAction : EventAction
{
    /// <summary> どう聞こえるか（番号で保存されるので末尾に足す） </summary>
    public enum Kind
    {
        [InspectorName("澄む（元に戻す）")] Clear = 0,
        [InspectorName("少しこもる")] Slight = 1,
        [InspectorName("こもる（壁越し）")] Muffled = 2,
        [InspectorName("とてもこもる（水の中）")] Deep = 3,
        [InspectorName("数値で決める")] Custom = 4,
    }

    [SerializeField, Label("聞こえ方")]
    private Kind kind = Kind.Muffled;

    [SerializeField, Label("こもり具合（Hz）", 200.0f, 22000.0f)]
    [Tooltip("「数値で決める」のとき。小さいほどこもる（2500＝少し・900＝壁越し・400＝水の中・22000＝澄む）")]
    private float cutoff = 900.0f;

    [SerializeField, Label("変わる秒数", 0.0f, 10.0f)]
    private float seconds = 1.5f;

    [SerializeField, Label("終わるまで待つ")]
    private bool wait = false;

    public static float CutoffOf(Kind k, float custom)
    {
        switch(k)
        {
            case Kind.Clear:   return HearingFilter.AudioClear;
            case Kind.Slight:  return 2500.0f;
            case Kind.Muffled: return 900.0f;
            case Kind.Deep:    return 400.0f;
            default:           return custom;
        }
    }

    public override void Execute(GameObject gameObject)
    {
        HearingFilter.Set(CutoffOf(kind, cutoff), seconds);
    }

    public override IEnumerator Run(GameObject gameObject)
    {
        Execute(gameObject);
        if(!wait) { yield break; }
        for(float t = 0.0f; t < seconds; t += Time.unscaledDeltaTime) { yield return null; }
    }

#if UNITY_EDITOR
    public void EditorSet(Kind k, float sec, bool w) { kind = k; seconds = sec; wait = w; }
#endif
}
