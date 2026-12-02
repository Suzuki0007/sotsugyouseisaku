/*********************************************************************/
// * \file   ExitLink.cs
// * \brief  出口の印：行き先（シーン・出現位置）と、この出口に戻ってきたときの出現位置をまとめて持つ（シーンの作業台 段階 1）
// *
// * \author uh
/*********************************************************************/

using UnityEngine;

/// <summary>
/// 出口（行き先と、戻ってきたときの出現位置を 1 つにまとめた印）
/// </summary>
///
/// ・シーンの作業台の「出口」で作る。部屋の形（PlanRoom）の扉に付き、部屋を引っぱると一緒に動く
/// ・動くのは同じオブジェクトの「調べる・入ったとき」（ItemInteraction）と部品「シーンを移る」。この印の行き先を変えたら、作業台の「そろえる」で部品にも入る
/// ・「つなぐ」で向こうのシーンにも戻りの出口と出現位置を作り、ID をそろえる
/// ・シーンビューに行き先を文字で出す
[AddComponentMenu("マップ/出口（行き先の印）")]
public class ExitLink : MonoBehaviour
{
    [SerializeField, Label("出口の ID")]
    [Tooltip("この出口の名前（このシーンの中で重ならない）。戻ってきたときの出現位置の ID は「<シーン>_<この ID>」")]
    private string exitId = "Exit";

    [SerializeField, SceneName]
    [Tooltip("行き先のシーン：移る先のシーン（Build Settings に入っているものから）")]
    private string targetScene;

    [SerializeField, SpawnPointId(nameof(targetScene))]
    [Tooltip("行き先の出現位置：移った先での出現位置（行き先のシーンの PlayerSpawnPoint）")]
    private string targetSpawnId;

    [SerializeField, Label("戻ってきたときの出現位置")]
    [Tooltip("ほかのシーンからこの出口に戻ってきたときに立つ所（出口の内側 2 マス。足が出口に触れない所）")]
    private PlayerSpawnPoint arrival;

    [SerializeField, Label("部屋の形")]
    [Tooltip("この出口が付いている部屋の形（部屋を引っぱると一緒に動く）")]
    private PlanRoom room;

    [SerializeField, Label("扉の番号")]
    [Tooltip("部屋の形の「扉」の何番目か（0 から）")]
    private int doorIndex;

    public string ExitId { get => exitId; set => exitId = value; }
    public string TargetScene { get => targetScene; set => targetScene = value; }
    public string TargetSpawnId { get => targetSpawnId; set => targetSpawnId = value; }
    public PlayerSpawnPoint Arrival { get => arrival; set => arrival = value; }
    public PlanRoom Room { get => room; set => room = value; }
    public int DoorIndex { get => doorIndex; set => doorIndex = value; }

    /// <summary> 戻ってきたときの出現位置の ID（&lt;シーン&gt;_&lt;出口の ID&gt; の形） </summary>
    public static string ArrivalIdFor(string sceneName, string exitId) => sceneName + "_" + exitId;

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1.0f, 0.6f, 0.1f, 0.9f);
        var b = GetComponent<BoxCollider2D>();
        if(b != null) { Gizmos.DrawWireCube(transform.position + (Vector3)b.offset, b.size); }
        if(arrival != null) { Gizmos.DrawLine(transform.position, arrival.transform.position); }
    }
}
