/*********************************************************************/
// * \file   PlanRoom.cs
// * \brief  設計図の部屋の形：四角（マス）を覚え、シーンビューで引っぱると設計図のマスを塗り直す（シーンの作業台 段階 1）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 部屋の形（設計図に塗る四角。シーンビューで辺を引っぱって大きさを変える）
/// </summary>
///
/// ・シーンの作業台（Tools > シーンの作業台）の「部屋」で足す。マップの土台（MapPlan）の子に置く
/// ・選ぶとシーンビューに取っ手が出る。辺を引っぱると、設計図の「部屋の床」が塗り直され、壁・床の見た目が付いてくる。離すと歩ける範囲も作り直す
/// ・角を落とす・扉（出口の穴）もここで決める。画面の枠（14.4×10.8 マス）を重ねて見せ、大きすぎると注意
/// ・ゲーム中は何もしない（エディタで形を決めるための物）
[AddComponentMenu("マップの見た目/部屋の形（設計図）")]
public class PlanRoom : MonoBehaviour
{
    //=====================================================================
    // 型
    //=====================================================================

    /// <summary> 部屋の種類（大きさの目安が変わる。番号で保存されるので末尾に足す） </summary>
    public enum Kind
    {
        [InspectorName("部屋（画面に収まる）")] Room = 0,
        [InspectorName("通路（幅 2・短く）")]   Corridor = 1,
        [InspectorName("見せ場（広さが見せ場）")] Showcase = 2,
    }

    /// <summary> 扉の向き（番号で保存されるので末尾に足す） </summary>
    public enum Side
    {
        [InspectorName("東（右）")] East = 0,
        [InspectorName("西（左）")] West = 1,
        [InspectorName("北（上）")] North = 2,
        [InspectorName("南（下）")] South = 3,
    }

    /// <summary> 扉（部屋の辺の外側 1 マスを「扉」で塗る） </summary>
    [System.Serializable]
    public class Door
    {
        [Label("向き")]
        public Side side = Side.East;

        [Label("辺の上の位置（マス）")]
        [Tooltip("辺の始まり（西・南の端）から何マス目か。-1 なら辺の真ん中")]
        public int offset = -1;

        [Label("幅（マス）", 1, 6)]
        public int width = 2;
    }

    //=====================================================================
    // 変数
    //=====================================================================

    [SerializeField, Label("種類")]
    [Tooltip("部屋＝画面（14×11 マス）に収める。通路＝幅 2・7 マス以上で注意。見せ場＝大きくても注意しない")]
    private Kind kind = Kind.Room;

    [SerializeField, Label("左下のマス")]
    [Tooltip("部屋の左下のマス（設計図の座標）。シーンビューの取っ手で動かせる")]
    private Vector2Int min = new Vector2Int(2, 2);

    [SerializeField, Label("大きさ（マス）")]
    [Tooltip("部屋の床の幅と高さ（壁は含まない。壁は設計図が外側に付ける）")]
    private Vector2Int size = new Vector2Int(12, 9);

    [SerializeField, Label("角を落とす")]
    [Tooltip("四隅の 1 マスを塗らない（丸く開けた部屋に見える）")]
    private bool cutCorners;

    [SerializeField, Label("扉")]
    [Tooltip("部屋の辺の外側に塗る扉（出口の穴）。出口（ExitLink）はここに付く")]
    private List<Door> doors = new List<Door>();

    [SerializeField, TextArea(1, 3), Label("メモ")]
    private string memo;

    // 前に塗ったマス（引っぱったとき、自分が塗った所だけ消すため）
    [SerializeField, HideInInspector]
    private List<Vector2Int> painted = new List<Vector2Int>();

    //=====================================================================
    // プロパティ
    //=====================================================================

    public Kind RoomKind { get => kind; set => kind = value; }
    public Vector2Int Min { get => min; set => min = value; }
    public Vector2Int Size { get => size; set => size = new Vector2Int(Mathf.Max(1, value.x), Mathf.Max(1, value.y)); }
    public bool CutCorners { get => cutCorners; set => cutCorners = value; }
    public List<Door> Doors => doors;
    public List<Vector2Int> Painted => painted;
    public RectInt Rect => new RectInt(min, size);

    /// <summary> 画面に映る大きさ（マス。4:3・縦 10.8） </summary>
    public static readonly Vector2 ScreenCells = new Vector2(14.4f, 10.8f);

    /// <summary> 床のマス（角を落とした所を除く） </summary>
    public IEnumerable<Vector2Int> FloorCells()
    {
        for(int x = min.x; x < min.x + size.x; x++)
        {
            for(int y = min.y; y < min.y + size.y; y++)
            {
                if(cutCorners && size.x >= 3 && size.y >= 3 && IsCorner(x, y)) { continue; }
                yield return new Vector2Int(x, y);
            }
        }
    }

    private bool IsCorner(int x, int y)
    {
        bool ex = x == min.x || x == min.x + size.x - 1;
        bool ey = y == min.y || y == min.y + size.y - 1;
        return ex && ey;
    }

    /// <summary> 扉のマス（辺の外側） </summary>
    public List<Vector2Int> DoorCells(Door d)
    {
        var list = new List<Vector2Int>();
        bool horizontal = d.side == Side.North || d.side == Side.South;
        int len = horizontal ? size.x : size.y;
        int w = Mathf.Clamp(d.width, 1, len);
        int start = d.offset < 0 ? (len - w) / 2 : Mathf.Clamp(d.offset, 0, len - w);
        for(int i = 0; i < w; i++)
        {
            switch(d.side)
            {
                case Side.East:  list.Add(new Vector2Int(min.x + size.x, min.y + start + i)); break;
                case Side.West:  list.Add(new Vector2Int(min.x - 1, min.y + start + i)); break;
                case Side.North: list.Add(new Vector2Int(min.x + start + i, min.y + size.y)); break;
                case Side.South: list.Add(new Vector2Int(min.x + start + i, min.y - 1)); break;
            }
        }
        return list;
    }

    /// <summary> 扉の外向きの向き（マス） </summary>
    public static Vector2Int Outward(Side s)
    {
        switch(s)
        {
            case Side.East:  return Vector2Int.right;
            case Side.West:  return Vector2Int.left;
            case Side.North: return Vector2Int.up;
            default:         return Vector2Int.down;
        }
    }

    /// <summary> 大きさの注意（なければ空） </summary>
    public string SizeWarning()
    {
        switch(kind)
        {
            case Kind.Room:
                if(size.x > 14 || size.y > 11) { return "画面（約 14×11 マス）より大きい部屋です。広さが見せ場なら種類を「見せ場」に"; }
                if(size.x > 12 || size.y > 9) { return "ふつうの部屋は 10〜12×7〜9 マスが目安です"; }
                break;
            case Kind.Corridor:
                int len = Mathf.Max(size.x, size.y), wid = Mathf.Min(size.x, size.y);
                if(len > 6) { return "通路が " + len + " マスあります（つなぎの通路は 3〜6 マス。長くするのは途中で何かが起きるときだけ）"; }
                if(wid > 2) { return "通路の幅は 2 マスが目安です"; }
                break;
        }
        return "";
    }
}
