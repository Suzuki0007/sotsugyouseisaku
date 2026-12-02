/*********************************************************************/
// * \file   PlanTile.cs
// * \brief  設計図のマス（海・外の地面・道・部屋の床・扉・崩れ・壁のかけら・つなぎ・積もる物）
// *
// * \author uh
/*********************************************************************/

using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 設計図のマスの意味（番号で保存されるので、足すときは末尾に）
/// </summary>
public enum PlanKind
{
    [InspectorName("海")]             Sea = 0,
    [InspectorName("外の地面（砂）")] Ground = 1,
    [InspectorName("道（床だけ・壁なし）")] Path = 2,
    [InspectorName("部屋の床")]       Room = 3,
    [InspectorName("扉（部屋の床・開いている）")] Door = 4,
    [InspectorName("崩れ（扉＋両脇の壁が低い）")] Crumble = 5,
    [InspectorName("壁のかけら")]     Fragment = 6,
    [InspectorName("つなぎ（ほかの範囲へ続く床）")] Exit = 7,
    [InspectorName("積もる物（砂・雪）")] Pile = 8,
    [InspectorName("水（浅い・歩ける・足音が変わる）")] Water = 9,
    [InspectorName("穴（床がない・歩けない）")] Hole = 10,
}

/// <summary>
/// 設計図のマス（意味だけを持つタイル）
/// </summary>
///
/// ・パレット「設計図」から、設計図の層に塗る。色つきの半透明の四角で、ゲーム中は見えない
/// ・塗ると「マップの土台」（MapPlan）が、見た目のタイル（海・砂・床・壁の面・縁・影）を自動で置き直す
/// ・どのマスが何かは Docs/マップチップの置き方.md の「設計図で作る」
[CreateAssetMenu(menuName = "マップ/設計図のマス", fileName = "設計図_")]
public class PlanTile : TileBase
{
    [SerializeField, Label("意味")]
    [Tooltip("このマスが何か。塗った意味から見た目と歩ける範囲が作られる")]
    private PlanKind kind = PlanKind.Ground;

    [SerializeField, Label("設計図での色")]
    [Tooltip("設計図の層に見える色（半透明）")]
    private Color color = new Color(1.0f, 1.0f, 1.0f, 0.45f);

    [SerializeField, Label("設計図での絵")]
    [Tooltip("色をのせる四角の絵（設計図のマス.png）")]
    private Sprite sprite;

    /// <summary> このマスの意味 </summary>
    public PlanKind Kind => kind;

    /// <summary> 設計図での色 </summary>
    public Color Color => color;

    /// <summary> エディタ用：値を入れる（設計図のマスを作る道具から） </summary>
    public void Setup(PlanKind k, Color c, Sprite s) { kind = k; color = c; sprite = s; }

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        tileData.sprite = sprite;
        tileData.color = color;
        tileData.flags = TileFlags.LockColor | TileFlags.LockTransform;
        tileData.colliderType = Tile.ColliderType.None;
        tileData.transform = Matrix4x4.identity;
    }
}
