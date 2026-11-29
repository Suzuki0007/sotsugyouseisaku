/*********************************************************************/
// * \file   MapBreakEventAction.cs
// * \brief  イベントの部品「壊す」
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using UnityEngine;

/// <summary>
/// イベントの部品「壊す」（急に壁が壊れる・天井が落ちる）
/// </summary>
///
/// ・「壊れる物」を付けた物を、前ぶれ → 割れる → 壊れた後 の順に壊す
/// ・壊れたことは壊れる物がセーブする（ロードすると壊れた後から。この部品は何もしない）
public class MapBreakEventAction : EventAction
{
    [SerializeField, Label("壊れる物")]
    [Tooltip("壊す物（「壊れる物」を付けた物）。空なら何もしない")]
    private MapBreak target;

    [SerializeField, Label("壊れるまで待つ")]
    private bool wait = true;

    public override void Execute(GameObject gameObject)
    {
        if(target != null) { target.Break(); }
    }

    public override IEnumerator Run(GameObject gameObject)
    {
        if(target == null) { yield break; }
        target.Break();
        if(!wait) { yield break; }
        yield return null;
        while(target != null && target.IsBreaking) { yield return null; }
    }

#if UNITY_EDITOR
    public void EditorSet(MapBreak b, bool w) { target = b; wait = w; }
#endif
}
