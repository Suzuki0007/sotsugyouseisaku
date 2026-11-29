/*********************************************************************/
// * \file   RoomThemeArea.cs
// * \brief  部屋のテーマの範囲：テーマの色味・空・空気をまとめて置き（エディタのボタン）、入ると環境音を鳴らす
// *
// * \author uh
/*********************************************************************/

using UnityEngine;

/// <summary>
/// 部屋のテーマの範囲
/// </summary>
///
/// ・Hierarchy 右クリック > マップの見た目 > 部屋のテーマの範囲。四角を部屋（＋壁）に合わせ、テーマを入れて「テーマをかける」を押す
/// ・子「テーマ（自動）」に、場所の色味・場所の空・床をはう霧・光の中のちりを作る（押し直すと作り直す。手で直した値は消える）
/// ・操作中のキャラが範囲に入ると、テーマの環境音が鳴り、出ると止まる
[AddComponentMenu("マップの見た目/部屋のテーマの範囲")]
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public class RoomThemeArea : MonoBehaviour
{
    public const string GeneratedName = "テーマ（自動）";

    [SerializeField, Label("テーマ")]
    [Tooltip("部屋のテーマ（Assets/Data/Map/テーマ/）")]
    private RoomTheme theme;

    [SerializeField, Label("優先度")]
    [Tooltip("範囲が重なっている所（廊下など）では、大きいほうの色味・空になる")]
    private int priority = 1;

    public RoomTheme Theme { get => theme; set => theme = value; }
    public int Priority => priority;

    private Rect area;
    private SeHandle se;
    private bool playing;
    private float checkTimer;

    private void Start()
    {
        var box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        Vector2 size = Vector2.Scale(box.size, (Vector2)transform.lossyScale);
        Vector2 center = (Vector2)transform.TransformPoint(box.offset);
        area = new Rect(center - size * 0.5f, size);
        box.enabled = false;   // 範囲を表すだけ（キャラ・弾をふさがない）
    }

    private void Update()
    {
        if(theme == null || theme.ambient == null) { return; }
        checkTimer -= Time.deltaTime;
        if(checkTimer > 0.0f) { return; }
        checkTimer = 0.25f;
        PlayerSwitchManager psm = PlayerSwitchManager.Instance;
        GameObject player = psm != null ? psm.CurrentPlayer : null;
        bool inside = player != null && area.Contains((Vector2)player.transform.position);
        if(inside && !playing) { se = SeManager.PlaySe(theme.ambient); playing = true; }
        else if(!inside && playing) { SeManager.StopSe(se); playing = false; }
    }

    private void OnDisable()
    {
        if(playing) { SeManager.StopSe(se); playing = false; }
    }

    private void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider2D>();
        if(box == null) { return; }
        Gizmos.color = new Color(1.0f, 0.75f, 0.4f, 0.9f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.offset, box.size);
    }
}
