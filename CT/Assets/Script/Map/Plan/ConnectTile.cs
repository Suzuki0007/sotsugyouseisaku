/*********************************************************************/
// * \file   ConnectTile.cs
// * \brief  つながるタイル（配管・手すりなど。隣を見て、まっすぐ・曲がり・端の絵を自動で選ぶ）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// つながるタイル（線で塗るだけで配管・手すりがつながる）
/// </summary>
///
/// ・パレットから線を引くように塗ると、上下左右の隣を見て、横・縦・曲がり・端の絵を自動で選ぶ
/// ・入れる絵は「横」「曲がり（上と右）」だけでよい。縦は横を 90 度回し、ほかの向きの曲がりは反転で作る（ドット絵は 90 度ごとだけ）
/// ・「つながる相手」に入れたタイル（配管ならバルブ）とも、つながっているとみなす
/// ・3 方向・4 方向（T 字・十字）の絵はまだないので、多い向きのまっすぐで代わりにする（点検で知らせる予定）
[CreateAssetMenu(menuName = "マップ/つながるタイル", fileName = "つながる_")]
public class ConnectTile : TileBase
{
    //=====================================================================
    // 変数
    //=====================================================================

    [Label("横（左右につながる）")]
    [Tooltip("左右につながるまっすぐの絵")]
    public Sprite straight;

    [Label("縦（空なら横を回す）")]
    [Tooltip("上下につながるまっすぐの絵。空なら「横」を 90 度回して使う")]
    public Sprite straightVertical;

    [Label("曲がり（上と右）")]
    [Tooltip("上と右につながる曲がりの絵。ほかの向き（上と左・下と右・下と左）は反転で作る。空なら曲がりを作らない（まっすぐで代わりにする）")]
    public Sprite cornerUpRight;

    [Label("右の端")]
    [Tooltip("左にだけつながる所（右の端）の絵。空なら「横」")]
    public Sprite endRight;

    [Label("左の端（空なら右の端を反転）")]
    [Tooltip("右にだけつながる所（左の端）の絵。空なら「右の端」を左右反転して使う")]
    public Sprite endLeft;

    [Label("横にだけつながる")]
    [Tooltip("オン：上下の隣を見ない（手すり・柵など、横に並べるだけの物）")]
    public bool horizontalOnly;

    [Label("つながる相手")]
    [Tooltip("このタイルのほかに、隣にあるとつながっているとみなすタイル（配管ならバルブ）")]
    public List<TileBase> connectsTo = new List<TileBase>();

    [Label("色")]
    public Color color = Color.white;

    //=====================================================================
    // 向き
    //=====================================================================

    /// <summary> 隣の向き（上・右・下・左）のビット </summary>
    public const int Up = 1, Right = 2, Down = 4, Left = 8;

    private bool Connects(ITilemap tilemap, Vector3Int position)
    {
        TileBase t = tilemap.GetTile(position);
        if(t == null) { return false; }
        return t == this || (connectsTo != null && connectsTo.Contains(t));
    }

    /// <summary> つながっている向き（Up・Right・Down・Left の和） </summary>
    public int MaskAt(ITilemap tilemap, Vector3Int position)
    {
        int m = 0;
        if(!horizontalOnly && Connects(tilemap, position + Vector3Int.up))   { m |= Up; }
        if(Connects(tilemap, position + Vector3Int.right))                   { m |= Right; }
        if(!horizontalOnly && Connects(tilemap, position + Vector3Int.down)) { m |= Down; }
        if(Connects(tilemap, position + Vector3Int.left))                    { m |= Left; }
        return m;
    }

    /// <summary>
    /// つながっている向きから、絵と向き（回転・反転）を選ぶ
    /// </summary>
    public void Choose(int m, out Sprite sprite, out Matrix4x4 transform)
    {
        transform = Matrix4x4.identity;
        bool u = (m & Up) != 0, r = (m & Right) != 0, d = (m & Down) != 0, l = (m & Left) != 0;
        int count = (u ? 1 : 0) + (r ? 1 : 0) + (d ? 1 : 0) + (l ? 1 : 0);

        // 曲がり（2 方向で縦と横が 1 つずつ）
        if(count == 2 && (u || d) && (l || r) && cornerUpRight != null)
        {
            sprite = cornerUpRight;
            transform = Matrix4x4.Scale(new Vector3(l ? -1.0f : 1.0f, d ? -1.0f : 1.0f, 1.0f));
            return;
        }

        // 縦（上下だけ、または上か下の 1 方向だけ、または縦が多い T 字）
        bool vertical = (u || d) && !(l || r) || (u && d && count == 3);
        if(vertical)
        {
            if(straightVertical != null) { sprite = straightVertical; return; }
            sprite = straight;
            transform = Matrix4x4.Rotate(Quaternion.Euler(0.0f, 0.0f, -90.0f));
            return;
        }

        // 横の端
        if(l && !r && count == 1 && endRight != null) { sprite = endRight; return; }
        if(r && !l && count == 1)
        {
            if(endLeft != null) { sprite = endLeft; return; }
            if(endRight != null) { sprite = endRight; transform = Matrix4x4.Scale(new Vector3(-1.0f, 1.0f, 1.0f)); return; }
        }
        sprite = straight;
    }

    //=====================================================================
    // TileBase
    //=====================================================================

    public override void RefreshTile(Vector3Int position, ITilemap tilemap)
    {
        // 自分と上下左右（隣の絵も変わるため）
        tilemap.RefreshTile(position);
        tilemap.RefreshTile(position + Vector3Int.up);
        tilemap.RefreshTile(position + Vector3Int.right);
        tilemap.RefreshTile(position + Vector3Int.down);
        tilemap.RefreshTile(position + Vector3Int.left);
    }

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        Choose(MaskAt(tilemap, position), out Sprite sprite, out Matrix4x4 m);
        tileData.sprite = sprite;
        tileData.transform = m;
        tileData.color = color;
        tileData.flags = TileFlags.LockTransform | TileFlags.LockColor;
        tileData.colliderType = Tile.ColliderType.None;
    }
}
