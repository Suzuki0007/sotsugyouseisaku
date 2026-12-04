/*********************************************************************/
// * \file   ChorusEventAction.cs
// * \brief  イベントの部品「声を合わせる」
// *
// * \author kura
/*********************************************************************/

using UnityEngine;

/// <summary>
/// イベントの部品「声を合わせる」（集まった物の歌と光を、ばらばら → 同じ拍にそろえる）
/// </summary>
///
/// ・「声を合わせる」（Chorus）を付けた物を選んで、歌い出す・そろえる・やめる、を並べる
/// ・すぐ次の部品へ進む。ロードしても歌は戻らない
public class ChorusEventAction : EventAction
{
    /// <summary> する事（番号で保存されるので末尾にだけ足す） </summary>
    public enum Kind
    {
        [InspectorName("歌い出す（ばらばら）")] Begin = 0,
        [InspectorName("そろえる（同じ拍）")] Sync = 1,
        [InspectorName("やめる")] Stop = 2,
    }

    [SerializeField, Label("声を合わせる物")]
    [Tooltip("Chorus を付けた物。空なら何もしない")]
    private Chorus chorus;

    [SerializeField, Label("する事")]
    private Kind kind = Kind.Begin;

    [SerializeField, Label("消えるまでの秒数", 0.0f)]
    [Tooltip("「やめる」のときだけ使う")]
    private float seconds = 2.0f;

    public override void Execute(GameObject gameObject)
    {
        if(chorus == null) { return; }
        switch(kind)
        {
            case Kind.Begin: chorus.Begin(); break;
            case Kind.Sync: chorus.Sync(); break;
            case Kind.Stop: chorus.Stop(seconds); break;
        }
    }
}
