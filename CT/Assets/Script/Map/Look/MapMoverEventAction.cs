/*********************************************************************/
// * \file   MapMoverEventAction.cs
// * \brief  イベントの部品「動く物を動かす」
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using UnityEngine;

/// <summary>
/// イベントの部品「動く物を動かす」（壁がずれて道が現れる・跳ね橋が下りる・本棚が動く）
/// </summary>
///
/// ・「動く物」を付けた物を、終わりの形へ動かす（「戻す」なら始めの形へ）
/// ・動いたことは動く物がセーブする（ロードすると動いた形から。この部品は何もしない）
public class MapMoverEventAction : EventAction
{
    [SerializeField, Label("動く物")]
    [Tooltip("動かす物（「動く物」を付けた物）。空なら何もしない")]
    private MapMover mover;

    [SerializeField, Label("戻す")]
    [Tooltip("オン：終わりの形から始めの形へ戻す（閉じる）")]
    private bool back = false;

    [SerializeField, Label("動き終わるまで待つ")]
    private bool wait = true;

    public override void Execute(GameObject gameObject)
    {
        if(mover != null) { mover.Play(!back); }
    }

    public override IEnumerator Run(GameObject gameObject)
    {
        if(mover == null) { yield break; }
        mover.Play(!back);
        if(!wait) { yield break; }
        yield return null;
        while(mover != null && mover.IsMoving) { yield return null; }
    }

#if UNITY_EDITOR
    public void EditorSet(MapMover m, bool b, bool w) { mover = m; back = b; wait = w; }
#endif
}
