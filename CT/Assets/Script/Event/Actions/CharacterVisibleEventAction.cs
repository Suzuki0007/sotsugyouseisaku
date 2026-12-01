/*********************************************************************/
// * \file   CharacterVisibleEventAction.cs
// * \brief  イベントの部品「キャラを隠す・見せる」：ノア・シグルの絵だけを隠す／見せる（眠っている絵・倒れた絵に置き換える場面）
// *
// * \author uh
/*********************************************************************/

using UnityEngine;

/// <summary>
/// イベントの部品「キャラを隠す・見せる」（眠っている・倒れている などの別の絵に置き換えるとき）
/// </summary>
///
/// ・ノア・シグル・操作中のキャラの絵（子の SpriteRenderer 全部）だけを隠す／見せる。キャラ自体は消さない（位置・当たり判定・セーブはそのまま）
/// ・隠している間は、イベントの「Lock Player」で操作を止めておく（隠したまま歩けてしまうため）
/// ・シーンを移る・ロードすると、キャラは見える状態で出てくる（隠したままにはならない）
public class CharacterVisibleEventAction : EventAction
{
    public enum Who
    {
        [InspectorName("ノア")] Noah = 0,
        [InspectorName("シグル")] Sigle = 1,
        [InspectorName("操作中のキャラ")] Current = 2,
    }

    [SerializeField, Label("だれ")]
    private Who who = Who.Noah;

    [SerializeField, Label("見せる")]
    [Tooltip("オン＝見せる／オフ＝隠す")]
    private bool visible = false;

    public override void Execute(GameObject gameObject)
    {
        PlayerSwitchManager m = PlayerSwitchManager.Instance;
        if(m == null) { return; }
        GameObject c = who == Who.Noah ? m.Noah : who == Who.Sigle ? m.Sigle : m.CurrentPlayer;
        if(c == null) { return; }
        foreach(SpriteRenderer r in c.GetComponentsInChildren<SpriteRenderer>(true))
        {
            // 影を付ける（DropShadow2D）の隠れた影も一緒に
            r.enabled = visible;
        }
    }

#if UNITY_EDITOR
    public void EditorSet(Who w, bool v) { who = w; visible = v; }
#endif
}
