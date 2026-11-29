/*********************************************************************/
// * \file   CameraShotPoint.cs
// * \brief  構図の目印：カメラワークで映す場所と寄り具合。シーンビューに、映る範囲（4:3 の枠）を描く
// *
// * \author uh
/*********************************************************************/

using UnityEngine;

/// <summary>
/// 構図の目印（カメラワークでどこをどの大きさで映すか）
/// </summary>
///
/// ・置いた位置が画面の真ん中になる。「寄り具合」で大きさを決める（1＝ふだん、2＝寄る、0.6＝引く）
/// ・シーンビューに映る範囲の枠（4:3）が出るので、置きながら構図を決められる。オレンジの枠＝マップの範囲で止まる位置、点線＝範囲の外も映すとき
/// ・部品「カメラワーク」のショットにこの目印を入れる
/// ・Hierarchy 右クリック > カメラ > 構図の目印
[AddComponentMenu("カメラ/構図の目印")]
public class CameraShotPoint : MonoBehaviour
{
    [SerializeField, Label("寄り具合", 0.2f, 4.0f)]
    [Tooltip("1＝ふだんの大きさ。2＝2 倍に寄る（表情・手元）。0.6＝引く（部屋の広さ・ひとりぼっち）")]
    private float zoom = 1.0f;

    [SerializeField, Label("範囲の外も映す")]
    [Tooltip("オン：マップ・カメラの範囲の外まで映す（見上げる・空・塔の外）。オフ：範囲の中で止まる")]
    private bool outside = false;

    [SerializeField, Label("メモ")]
    [Tooltip("何を見せる構図か（動きには関係ない）")]
    private string memo = "";

    public float ShotZoom => zoom;
    public bool Outside => outside;
    public string Memo => memo;

#if UNITY_EDITOR
    public void EditorSet(float z, bool o, string m) { zoom = z; outside = o; memo = m; }

    private void OnDrawGizmos()
    {
        Camera main = Camera.main;
        float size = main != null && main.orthographic ? main.orthographicSize : 5.0f;
        float h = size / Mathf.Max(0.1f, zoom);
        float w = h * 4.0f / 3.0f;
        Vector3 c = transform.position;
        Gizmos.color = new Color(1.0f, 0.6f, 0.15f, 0.9f);
        if(outside)
        {
            // 点線
            DashedRect(c, w, h);
        }
        else
        {
            Gizmos.DrawWireCube(c, new Vector3(w * 2.0f, h * 2.0f, 0.0f));
        }
        Gizmos.DrawLine(c + new Vector3(-0.3f, 0.0f, 0.0f), c + new Vector3(0.3f, 0.0f, 0.0f));
        Gizmos.DrawLine(c + new Vector3(0.0f, -0.3f, 0.0f), c + new Vector3(0.0f, 0.3f, 0.0f));
        UnityEditor.Handles.Label(c + new Vector3(-w, h + 0.4f, 0.0f), "構図：" + name + "（×" + zoom.ToString("0.##") + "）");
    }

    private static void DashedRect(Vector3 c, float w, float h)
    {
        Vector3 a = c + new Vector3(-w, -h), b = c + new Vector3(w, -h), d = c + new Vector3(w, h), e = c + new Vector3(-w, h);
        UnityEditor.Handles.color = Gizmos.color;
        UnityEditor.Handles.DrawDottedLine(a, b, 4.0f);
        UnityEditor.Handles.DrawDottedLine(b, d, 4.0f);
        UnityEditor.Handles.DrawDottedLine(d, e, 4.0f);
        UnityEditor.Handles.DrawDottedLine(e, a, 4.0f);
    }
#endif
}
