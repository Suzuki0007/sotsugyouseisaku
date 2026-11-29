/*********************************************************************/
// * \file   LightRigEventAction.cs
// * \brief  イベントの部品「光のセットを切り替える」
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using UnityEngine;

/// <summary>
/// イベントの部品「光のセットを切り替える」（停電・非常灯・ランタンを灯す・青から黄へ など）
/// </summary>
///
/// ・「光のセット」を付けた部屋の明かりの親と、状態の名前を入れる。部屋の明かりと部屋の色味がその状態になる
/// ・切り替え方：なめらか／ちらついてから（停電・電気が戻る）／一瞬
/// ・切り替えた状態はセーブする（ロードすると同じ明かり。光のセットがセーブから戻すので、この部品は何もしない）
public class LightRigEventAction : EventAction
{
    [SerializeField, Label("光のセット")]
    [Tooltip("切り替える部屋の明かり（「光のセット」を付けた物）。空なら何もしない")]
    private LightRig rig;

    [SerializeField, Label("状態の名前")]
    [Tooltip("光のセットの「状態」の名前（青が主・停電 など）")]
    private string stateName = "";

    [SerializeField, Label("仕掛けの値で選ぶ")]
    [Tooltip("入れると、状態の名前ではなく、この仕掛けの今の値の番号（0＝1 つ目）の状態にする（台座を調べるたびに次の光へ、など）")]
    private GimmickState byGimmick;

    [SerializeField, Label("切り替え方")]
    private LightRig.SwitchStyle style = LightRig.SwitchStyle.Smooth;

    [SerializeField, Label("秒数", 0.0f, 10.0f)]
    [Tooltip("切り替えにかける秒数（一瞬のときは使わない）")]
    private float seconds = 1.0f;

    [SerializeField, Label("切り替わるまで待つ")]
    private bool wait = false;

    public override void Execute(GameObject gameObject)
    {
        if(rig == null) { return; }
        if(byGimmick != null) { rig.Switch(byGimmick.Value % Mathf.Max(1, rig.States.Count), style, seconds); return; }
        rig.Switch(stateName, style, seconds);
    }

    public override IEnumerator Run(GameObject gameObject)
    {
        Execute(gameObject);
        if(wait && style != LightRig.SwitchStyle.Cut) { yield return new WaitForSeconds(seconds); }
    }

#if UNITY_EDITOR
    public void EditorSet(LightRig r, string state, LightRig.SwitchStyle s, float sec, bool w)
    {
        rig = r; stateName = state; style = s; seconds = sec; wait = w;
    }

    public void EditorSetGimmick(GimmickState g) { byGimmick = g; }
#endif
}
