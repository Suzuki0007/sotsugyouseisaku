/*********************************************************************/
// * \file   PipeFlowEventAction.cs
// * \brief  イベントの部品「管に光を走らせる」
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using UnityEngine;

/// <summary>
/// イベントの部品「管に光を走らせる」（調律した音が管を伝って次の部屋へ届く、など）
/// </summary>
///
/// ・「管を伝う光」を付けた配管の Tilemap を入れると、光をその回数だけ流す
/// ・「流れきるまで待つ」なら、最後の光が端に着くまで次の部品へ進まない
/// ・ロードしたときは何もしない（光は一瞬の演出）
public class PipeFlowEventAction : EventAction
{
    [SerializeField, Label("管を伝う光")]
    [Tooltip("光を流す配管（「管を伝う光」を付けた Tilemap）。空なら何もしない")]
    private PipeFlow flow;

    [SerializeField, Label("回数", 1, 8)]
    private int count = 1;

    [SerializeField, Label("間の秒数", 0.0f, 5.0f)]
    [Tooltip("2 回以上流すときの間")]
    private float gap = 0.4f;

    [SerializeField, Label("流れきるまで待つ")]
    private bool waitUntilDone = false;

    public override void Execute(GameObject gameObject)
    {
        if(flow != null) { flow.Play(); }
    }

    public override IEnumerator Run(GameObject gameObject)
    {
        if(flow == null) { yield break; }
        for(int i = 0; i < count; i++)
        {
            flow.Play();
            if(i < count - 1 && gap > 0.0f) { yield return new WaitForSeconds(gap); }
        }
        if(waitUntilDone) { yield return new WaitForSeconds(flow.Duration); }
    }
}
