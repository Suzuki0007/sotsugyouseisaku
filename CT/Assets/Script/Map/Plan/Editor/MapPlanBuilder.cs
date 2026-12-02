/*********************************************************************/
// * \file   MapPlanBuilder.cs
// * \brief  設計図（意味のマス）→ 見た目のタイル・隅の影・壁の影・歩ける範囲 を作る（エディタ）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 設計図から見た目と歩ける範囲を作る（エディタ）
/// </summary>
///
/// ・BuildTiles：見た目のタイル（海と砂・床・積もる物・影・壁の面・縁）。塗るたびに自動で呼ばれる（MapPlanLive）
/// ・BuildAll：BuildTiles ＋ 隅の影（AutoShade）＋ 壁の影（Shadow Caster 2D）＋ 歩ける範囲（四角の組み合わせ）
/// ・壁の決まりは Docs/マップチップの置き方.md の「壁の形の決まり」と同じ（奥＝面 N 段＋縁、左右＝縁、手前＝縁＋面 N 段＋影）
public static class MapPlanBuilder
{
    public const string WalkChildName = "設計図から作った範囲";

    //=====================================================================
    // 設計図を読む
    //=====================================================================

    private class PlanGrid
    {
        public int x0, y0, w, h;
        public int[] kinds;
        public bool[] pile;
        public bool[] water;   // 水（下の意味は、まわりの意味を引き継ぐ）
        public bool[] hole;    // 穴（同じ）

        public bool Water(int x, int y) { x -= x0; y -= y0; return x >= 0 && y >= 0 && x < w && y < h && water[x + y * w]; }
        public bool Hole(int x, int y)  { x -= x0; y -= y0; return x >= 0 && y >= 0 && x < w && y < h && hole[x + y * w]; }

        public int K(int x, int y)
        {
            x -= x0; y -= y0;
            if(x < 0 || y < 0 || x >= w || y >= h) { return -1; }
            return kinds[x + y * w];
        }

        public bool Pile(int x, int y)
        {
            x -= x0; y -= y0;
            if(x < 0 || y < 0 || x >= w || y >= h) { return false; }
            return pile[x + y * w];
        }
    }

    private const int Sea = (int)PlanKind.Sea, Ground = (int)PlanKind.Ground, PathK = (int)PlanKind.Path, RoomK = (int)PlanKind.Room,
                      Door = (int)PlanKind.Door, Crumble = (int)PlanKind.Crumble, Fragment = (int)PlanKind.Fragment, Exit = (int)PlanKind.Exit;

    private static bool IsRoom(int k)  { return k == RoomK || k == Door || k == Crumble; }
    private static bool IsOpen(int k)  { return k == Door || k == Crumble; }
    private static bool IsLand(int k)  { return k >= 0 && k != Sea; }
    private static bool IsFloor(int k) { return k == PathK || IsRoom(k) || k == Exit; }

    private static PlanGrid Read(MapPlan p)
    {
        var bounds = new List<BoundsInt>();
        if(p.plan != null) { p.plan.CompressBounds(); bounds.Add(p.plan.cellBounds); }
        if(p.pilePlan != null) { p.pilePlan.CompressBounds(); bounds.Add(p.pilePlan.cellBounds); }
        int xMin = int.MaxValue, yMin = int.MaxValue, xMax = int.MinValue, yMax = int.MinValue;
        foreach(BoundsInt b in bounds)
        {
            if(b.size.x <= 0 || b.size.y <= 0) { continue; }
            xMin = Mathf.Min(xMin, b.xMin); yMin = Mathf.Min(yMin, b.yMin);
            xMax = Mathf.Max(xMax, b.xMax); yMax = Mathf.Max(yMax, b.yMax);
        }
        var g = new PlanGrid();
        if(xMin == int.MaxValue) { g.w = 0; g.h = 0; g.kinds = new int[0]; g.pile = new bool[0]; g.water = new bool[0]; g.hole = new bool[0]; return g; }
        g.x0 = xMin; g.y0 = yMin; g.w = xMax - xMin; g.h = yMax - yMin;
        g.kinds = new int[g.w * g.h];
        g.pile = new bool[g.w * g.h];
        g.water = new bool[g.w * g.h];
        g.hole = new bool[g.w * g.h];
        for(int i = 0; i < g.kinds.Length; i++) { g.kinds[i] = -1; }
        var pending = new List<int>();
        for(int y = 0; y < g.h; y++)
        {
            for(int x = 0; x < g.w; x++)
            {
                var c = new Vector3Int(g.x0 + x, g.y0 + y, 0);
                int i = x + y * g.w;
                if(p.plan != null && p.plan.GetTile(c) is PlanTile t && t.Kind != PlanKind.Pile)
                {
                    if(t.Kind == PlanKind.Water) { g.water[i] = true; pending.Add(i); }
                    else if(t.Kind == PlanKind.Hole) { g.hole[i] = true; pending.Add(i); }
                    else { g.kinds[i] = (int)t.Kind; }
                }
                if(p.pilePlan != null && p.pilePlan.GetTile(c) is PlanTile pt && pt.Kind == PlanKind.Pile) { g.pile[i] = true; }
            }
        }
        // 水・穴のマスは、まわりの意味（部屋の床・道・外の地面）を引き継ぐ（部屋の中の水たまりで壁ができないように）
        for(int pass = 0; pass < 16 && pending.Count > 0; pass++)
        {
            var still = new List<int>();
            var set = new List<KeyValuePair<int, int>>();
            foreach(int i in pending)
            {
                int x = i % g.w, y = i / g.w, best = -1;
                int[] n = { g.K(g.x0 + x - 1, g.y0 + y), g.K(g.x0 + x + 1, g.y0 + y), g.K(g.x0 + x, g.y0 + y + 1), g.K(g.x0 + x, g.y0 + y - 1) };
                foreach(int k in n)
                {
                    int b = k == RoomK || k == Door || k == Crumble ? RoomK : k == PathK || k == Exit ? PathK : k == Ground ? Ground : -1;
                    if(b == RoomK) { best = RoomK; break; }
                    if(b >= 0 && best < 0) { best = b; }
                }
                if(best >= 0) { set.Add(new KeyValuePair<int, int>(i, best)); } else { still.Add(i); }
            }
            foreach(var kv in set) { g.kinds[kv.Key] = kv.Value; }
            if(set.Count == 0) { foreach(int i in still) { g.kinds[i] = Ground; } still.Clear(); }
            pending = still;
        }
        return g;
    }

    /// <summary> 設計図に塗った、ある意味のマスの数（マップの点検が使う） </summary>
    public static int CountKind(MapPlan p, PlanKind kind)
    {
        PlanGrid g = Read(p);
        int n = 0;
        foreach(int k in g.kinds) { if(k == (int)kind) { n++; } }
        return n;
    }

    /// <summary> 設計図と作り方の設定の要約（変わったかを見る） </summary>
    public static int Signature(MapPlan p)
    {
        PlanGrid g = Read(p);
        unchecked
        {
            int h = 17;
            h = h * 31 + g.x0; h = h * 31 + g.y0; h = h * 31 + g.w; h = h * 31 + g.h;
            for(int i = 0; i < g.kinds.Length; i++) { h = h * 31 + g.kinds[i] + (g.pile[i] ? 100 : 0) + (g.water[i] ? 1000 : 0) + (g.hole[i] ? 10000 : 0); }
            if(p.lookRules != null) { foreach(char ch in p.lookRules.name) { h = h * 31 + ch; } }
            if(p.wallStyle != null)
            {
                // 名前の文字から（GetHashCode は起動ごとに変わることがあるので使わない）
                foreach(char ch in p.wallStyle.name) { h = h * 31 + ch; }
                h = h * 31 + p.wallStyle.faceRows;
            }
            h = h * 31 + (int)p.edgeRims + (p.useCrumbleTiles ? 1000 : 0) + (int)p.placeKind * 7919 + p.dropRows * 104729;
            h = h * 31 + Mathf.RoundToInt((p.feet + p.frontFeet * 3 + p.sideInset * 5 + p.shoreInset * 7 + p.topInset * 11 + p.exitOverlap * 13 + p.pathEdgeInset * 17) * 1000);
            return h;
        }
    }

    /// <summary> つなぎのマスの、(dx, dy) の向きの何もない辺が「ほかの範囲へ開いている」か（反対側が、つなぎ以外の陸＝道がそちらへ続いている） </summary>
    private static bool ExitOpen(PlanGrid g, int k, int x, int y, int dx, int dy)
    {
        int back = g.K(x - dx, y - dy);
        return k == Exit && g.K(x + dx, y + dy) < 0 && IsLand(back) && back != Exit;
    }

    /// <summary> 場所で決まる乱数（0〜1。何度作っても同じ） </summary>
    private static float Hash(int x, int y)
    {
        double v = System.Math.Sin(x * 12.9898 + y * 78.233) * 43758.5453;
        return (float)(v - System.Math.Floor(v));
    }

    //=====================================================================
    // 見た目のタイル
    //=====================================================================

    private class Layer
    {
        public readonly Dictionary<Vector3Int, TileBase> cells = new Dictionary<Vector3Int, TileBase>();
        public void Put(int x, int y, TileBase t) { if(t != null) { cells[new Vector3Int(x, y, 0)] = t; } }
        public bool Has(int x, int y) { return cells.ContainsKey(new Vector3Int(x, y, 0)); }

        public void WriteTo(Tilemap tm)
        {
            if(tm == null) { return; }
            tm.ClearAllTiles();
            var pos = new Vector3Int[cells.Count];
            var tiles = new TileBase[cells.Count];
            int i = 0;
            foreach(var kv in cells) { pos[i] = kv.Key; tiles[i] = kv.Value; i++; }
            tm.SetTiles(pos, tiles);
            tm.CompressBounds();
        }
    }

    /// <summary> 足りない設定（空なら作れる） </summary>
    public static string Missing(MapPlan p)
    {
        var sb = new StringBuilder();
        if(p.plan == null) { sb.Append("設計図の層、"); }
        if(p.baseLayer == null || p.floorLayer == null || p.shadeLayer == null || p.faceLayer == null || p.rimLayerA == null || p.rimLayerB == null) { sb.Append("作る層（海と砂・床・影・壁の面・縁 A・B）、"); }
        if(p.wallStyle == null) { sb.Append("壁の素材、"); }
        return sb.Length == 0 ? "" : sb.ToString().TrimEnd('、') + " が空です";
    }

    /// <summary>
    /// 見た目のタイルを作り直す（自動の層は全部消してから置く）。置いたマスの数を返す
    /// </summary>
    public static int BuildTiles(MapPlan p, bool undo)
    {
        ApplyRules(p);
        if(Missing(p) != "") { return 0; }
        PlanGrid g = Read(p);
        MapLookRules rules = p.lookRules;
        var waterL = new Layer();
        WallStyle st = p.wallStyle;
        int rows = Mathf.Max(1, st.faceRows);

        var baseL = new Layer(); var floorL = new Layer(); var pileL = new Layer(); var shadeL = new Layer();
        var faceL = new Layer(); var rimA = new Layer(); var rimB = new Layer();
        var drops = new List<Vector2Int>();   // 塔の中：下へ続く外壁の一番上のマス
        System.Action<int, int, TileBase> Rim = (x, y, t) =>
        {
            if(t == null) { return; }
            if(!rimA.Has(x, y)) { rimA.Put(x, y, t); }
            else if(!rimB.Has(x, y)) { rimB.Put(x, y, t); }
        };

        for(int y = g.y0; y < g.y0 + g.h; y++)
        {
            for(int x = g.x0; x < g.x0 + g.w; x++)
            {
                int k = g.K(x, y);
                if(k < 0) { continue; }

                // ---- 穴：床も地面も置かない（塔の中なら宙＝空が見える）。上の縁の下に壁の面（落ちていく壁） ----
                if(g.Hole(x, y))
                {
                    if(!g.Hole(x, y + 1) && g.K(x, y + 1) >= 0) { faceL.Put(x, y, st.face); }
                    continue;
                }
                if(g.Water(x, y)) { waterL.Put(x, y, rules != null ? rules.waterTile : null); }

                // ---- 海と砂（波打ち際は海のある側：下 → 左 → 右 → 上） ----
                if(k == Sea)
                {
                    baseL.Put(x, y, p.seaTile);
                    if(p.shadeDeepSea)
                    {
                        int d = 1;
                        while(d < 64 && g.K(x, y + d) == Sea) { d++; }
                        if(g.K(x, y + d) < 0) { d = 99; }
                        if(d >= 4) { shadeL.Put(x, y, p.shadeDark); }
                        else if(d == 3) { shadeL.Put(x, y, p.shadeLight); }
                    }
                    continue;
                }
                if(g.K(x, y - 1) == Sea)      { baseL.Put(x, y, p.shoreDown); }
                else if(g.K(x - 1, y) == Sea) { baseL.Put(x, y, p.shoreLeft); }
                else if(g.K(x + 1, y) == Sea) { baseL.Put(x, y, p.shoreRight); }
                else if(g.K(x, y + 1) == Sea) { baseL.Put(x, y, p.shoreUp); }
                else                          { baseL.Put(x, y, rules != null ? MapLookRules.Pick(rules.grounds, x, y, p.groundTile) : p.groundTile); }

                if(IsFloor(k)) { floorL.Put(x, y, rules != null ? MapLookRules.Pick(rules.floors, x, y, p.floorTile) : p.floorTile); }
            }
        }

        // ---- 部屋の壁（左右の縁を先に置く＝角は縁 A に左右、縁 B に下） ----
        for(int y = g.y0; y < g.y0 + g.h; y++)
        {
            for(int x = g.x0; x < g.x0 + g.w; x++)
            {
                int k = g.K(x, y);
                if(!IsRoom(k) || IsOpen(k)) { continue; }
                if(!IsRoom(g.K(x - 1, y))) { Rim(x, y, st.rimLeft); }
                if(!IsRoom(g.K(x + 1, y))) { Rim(x, y, st.rimRight); }
            }
        }
        for(int y = g.y0; y < g.y0 + g.h; y++)
        {
            for(int x = g.x0; x < g.x0 + g.w; x++)
            {
                int k = g.K(x, y);
                if(!IsRoom(k) || IsOpen(k)) { continue; }
                bool left = !IsRoom(g.K(x - 1, y)), right = !IsRoom(g.K(x + 1, y));

                // 奥の壁：面 N 段＋その上に縁。面の段の左右の端にも縁
                if(!IsRoom(g.K(x, y + 1)))
                {
                    for(int i = 1; i <= rows; i++)
                    {
                        if(IsRoom(g.K(x, y + i))) { break; }
                        faceL.Put(x, y + i, st.face);
                        if(left)  { Rim(x, y + i, st.rimLeft); }
                        if(right) { Rim(x, y + i, st.rimRight); }
                    }
                    if(!IsRoom(g.K(x, y + rows + 1))) { Rim(x, y + rows + 1, st.rimDown); }
                }

                // 手前の壁：縁＋その下に面 N 段＋面の下に薄い影。崩れの隣は 1 段低い
                if(!IsRoom(g.K(x, y - 1)))
                {
                    bool lowered = rows >= 2 && (g.K(x - 1, y) == Crumble || g.K(x + 1, y) == Crumble);
                    if(!lowered)
                    {
                        Rim(x, y, st.rimDown);
                        for(int i = 1; i <= rows; i++) { if(!IsRoom(g.K(x, y - i))) { faceL.Put(x, y - i, st.face); } }
                    }
                    else
                    {
                        for(int i = 2; i <= rows; i++) { if(!IsRoom(g.K(x, y - i))) { faceL.Put(x, y - i, st.face); } }
                        TileBase end = g.K(x + 1, y) == Crumble ? st.crumbleRight : st.crumbleLeft;
                        if(p.useCrumbleTiles && end != null) { faceL.Put(x, y - 2, end); }
                        else { Rim(x, y - 1, st.rimDown); }
                    }
                    // 面の下の影は、塗ってある所にだけ（塔の中の宙には落とさない）
                    int below = g.K(x, y - rows - 1);
                    if(below >= 0 && !IsRoom(below)) { shadeL.Put(x, y - rows - 1, p.shadeLight); }
                    if(p.placeKind == MapPlan.PlaceKind.Tower && below < 0) { drops.Add(new Vector2Int(x, y - rows - 1)); }
                }
            }
        }

        // ---- 壁のかけら（面＋上に縁＋下に影）・崖の縁 ----
        for(int y = g.y0; y < g.y0 + g.h; y++)
        {
            for(int x = g.x0; x < g.x0 + g.w; x++)
            {
                int k = g.K(x, y);
                if(k == Fragment)
                {
                    faceL.Put(x, y, st.face);
                    if(g.K(x, y + 1) != Fragment && !IsRoom(g.K(x, y + 1))) { Rim(x, y + 1, st.rimDown); }
                    if(g.K(x, y - 1) != Fragment) { shadeL.Put(x, y - 1, p.shadeLight); }
                }
                // 崖の縁（外の地面・海が何もない所と接する辺。向きは設定で）
                if(k == Ground || k == Sea)
                {
                    if((p.edgeRims & MapPlan.EdgeSides.Left) != 0 && g.K(x - 1, y) < 0)  { Rim(x, y, st.rimLeft); }
                    if((p.edgeRims & MapPlan.EdgeSides.Right) != 0 && g.K(x + 1, y) < 0) { Rim(x, y, st.rimRight); }
                    if((p.edgeRims & MapPlan.EdgeSides.Up) != 0 && g.K(x, y + 1) < 0)    { Rim(x, y, st.rimUp); }
                    if((p.edgeRims & MapPlan.EdgeSides.Down) != 0 && g.K(x, y - 1) < 0)  { Rim(x, y, st.rimDown); }
                }
                // 道が何もない所と接する辺：外側のマスに縁（宙に渡した道。道の幅は狭くしない）。
                // つなぎは、ほかの範囲へ開いている辺（反対側が陸）には付けない
                if(k == PathK || k == Exit)
                {
                    if(g.K(x - 1, y) < 0 && !ExitOpen(g, k, x, y, -1, 0)) { Rim(x - 1, y, st.rimRight); }
                    if(g.K(x + 1, y) < 0 && !ExitOpen(g, k, x, y, 1, 0))  { Rim(x + 1, y, st.rimLeft); }
                    if(g.K(x, y + 1) < 0 && !ExitOpen(g, k, x, y, 0, 1))  { Rim(x, y + 1, st.rimDown); }
                    if(g.K(x, y - 1) < 0 && !ExitOpen(g, k, x, y, 0, -1)) { Rim(x, y - 1, st.rimUp); }
                }
            }
        }

        // ---- 積もる物（床の上だけ。ふちはところどころ欠けさせる） ----
        for(int y = g.y0; y < g.y0 + g.h; y++)
        {
            for(int x = g.x0; x < g.x0 + g.w; x++)
            {
                if(!g.Pile(x, y) || !floorL.Has(x, y)) { continue; }
                bool edge = !g.Pile(x - 1, y) || !g.Pile(x + 1, y) || !g.Pile(x, y - 1) || !g.Pile(x, y + 1);
                if(p.erodePileEdge && edge && Hash(x, y) < 0.35f) { continue; }
                pileL.Put(x, y, p.pileTile);
            }
        }

        if(waterL.cells.Count > 0 && p.waterLayer == null) { p.waterLayer = MakeLayer(p, "水（自動）", 2); EditorUtility.SetDirty(p); }
        var targets = new Object[] { p.baseLayer, p.floorLayer, p.pileLayer, p.shadeLayer, p.faceLayer, p.rimLayerA, p.rimLayerB, p.waterLayer };
        if(undo)
        {
            var list = new List<Object>();
            foreach(Object o in targets) { if(o != null) { list.Add(o); } }
            Undo.RegisterCompleteObjectUndo(list.ToArray(), "設計図から作り直す");
        }
        baseL.WriteTo(p.baseLayer);
        floorL.WriteTo(p.floorLayer);
        pileL.WriteTo(p.pileLayer);
        if(p.pileLayer != null) { p.pileLayer.color = p.pileColor; }
        shadeL.WriteTo(p.shadeLayer);
        faceL.WriteTo(p.faceLayer);
        rimA.WriteTo(p.rimLayerA);
        rimB.WriteTo(p.rimLayerB);
        p.faceLayer.color = st.tint;
        p.rimLayerA.color = st.tint;
        p.rimLayerB.color = st.tint;
        BuildDrops(p, drops, undo);
        if(p.waterLayer != null)
        {
            waterL.WriteTo(p.waterLayer);
            p.waterLayer.color = rules != null ? rules.waterColor : new Color(0.55f, 0.7f, 0.9f, 0.55f);
        }

        return waterL.cells.Count + baseL.cells.Count + floorL.cells.Count + pileL.cells.Count + shadeL.cells.Count + faceL.cells.Count + rimA.cells.Count + rimB.cells.Count;
    }

    //=====================================================================
    // 見た目の決まり・水
    //=====================================================================

    /// <summary> 見た目の決まりが入っていれば、土台の「使う絵」の欄にその絵を入れる（柄違いは作るときに選ぶ） </summary>
    public static void ApplyRules(MapPlan p)
    {
        MapLookRules r = p.lookRules;
        if(r == null) { return; }
        if(r.wallStyle != null) { p.wallStyle = r.wallStyle; }
        TileBase floor0 = MapLookRules.Pick(r.floors, 0, 0, null), ground0 = MapLookRules.Pick(r.grounds, 0, 0, null);
        if(floor0 != null) { p.floorTile = floor0; }
        if(ground0 != null) { p.groundTile = ground0; }
        if(r.seaTile != null) { p.seaTile = r.seaTile; }
        if(r.shoreDown != null) { p.shoreDown = r.shoreDown; }
        if(r.shoreUp != null) { p.shoreUp = r.shoreUp; }
        if(r.shoreLeft != null) { p.shoreLeft = r.shoreLeft; }
        if(r.shoreRight != null) { p.shoreRight = r.shoreRight; }
        if(r.shadeLight != null) { p.shadeLight = r.shadeLight; }
        if(r.shadeDark != null) { p.shadeDark = r.shadeDark; }
        if(r.pileTile != null) { p.pileTile = r.pileTile; }
        p.pileColor = r.pileColor;
    }

    /// <summary> 土台の子に Tilemap の層を作る（水など、あとから足す層） </summary>
    public static Tilemap MakeLayer(MapPlan p, string name, int order)
    {
        Transform old = p.transform.Find(name);
        if(old != null && old.GetComponent<Tilemap>() != null) { return old.GetComponent<Tilemap>(); }
        var g = new GameObject(name);
        g.transform.SetParent(p.transform, false);
        var tm = g.AddComponent<Tilemap>();
        var r = g.AddComponent<TilemapRenderer>();
        r.sortingOrder = order;
        Material lit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
        if(lit != null) { r.sharedMaterial = lit; }
        return tm;
    }

    public const string WaterStepName = "水の足音（自動）";

    /// <summary> 水のマスの範囲に、足音の設定（範囲の中だけ）を作る（見た目の決まりの「水の足音」があるとき） </summary>
    public static string BuildWaterSteps(MapPlan p, bool undo)
    {
        Transform old = p.transform.Find(WaterStepName);
        if(old != null) { if(undo) { Undo.DestroyObjectImmediate(old.gameObject); } else { Object.DestroyImmediate(old.gameObject); } }
        SeData se = p.lookRules != null ? p.lookRules.waterStep : null;
        if(se == null) { return ""; }
        PlanGrid g = Read(p);
        var rects = new List<Rect>();
        for(int y = g.y0; y < g.y0 + g.h; y++) { for(int x = g.x0; x < g.x0 + g.w; x++) { if(g.Water(x, y)) { rects.Add(new Rect(x, y, 1, 1)); } } }
        if(rects.Count == 0) { return ""; }
        rects = Merge(rects);
        var root = new GameObject(WaterStepName);
        root.transform.SetParent(p.transform, false);
        if(undo) { Undo.RegisterCreatedObjectUndo(root, "水の足音"); }
        Vector3 origin = p.plan.CellToWorld(Vector3Int.zero);
        foreach(Rect r in rects)
        {
            var go = new GameObject($"水 x{r.xMin}〜{r.xMax} y{r.yMin}〜{r.yMax}");
            go.transform.SetParent(root.transform, false);
            go.transform.position = origin + new Vector3(r.center.x, r.center.y, 0.0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = r.size;
            var fs = go.AddComponent<SceneFootstep>();
            var so = new SerializedObject(fs);
            so.FindProperty("playMode").enumValueIndex = (int)FootstepSe.PlayMode.PerStep;
            foreach(string n in new[] { "noahSe", "noahFollowSe", "sigleSe", "sigleFollowSe" }) { so.FindProperty(n).objectReferenceValue = se; }
            so.FindProperty("memo").stringValue = "設計図の水のマスから自動で作った（作り直すと消える）";
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        return "水の足音 " + rects.Count + " 個";
    }

    /// <summary> 設計図の水・穴のマス（作業台・飾りの点検が使う） </summary>
    public static bool IsWaterOrHole(MapPlan p, Vector3Int c)
    {
        return p.plan != null && p.plan.GetTile(c) is PlanTile t && (t.Kind == PlanKind.Water || t.Kind == PlanKind.Hole);
    }

    //=====================================================================
    // 塔の中：下へ続く外壁
    //=====================================================================

    public const string DropRootName = "下へ続く外壁（自動）";

    /// <summary> 下の段ほど薄く（宙の空・黒・白に消える） </summary>
    private static readonly float[] DropAlpha = { 0.85f, 0.6f, 0.38f, 0.2f, 0.1f, 0.05f, 0.03f, 0.02f, 0.01f, 0.01f };

    /// <summary>
    /// 塔の中で、手前の壁の面の下（何も塗っていない所）に、外壁が下へ続いて消えていく絵を置く（横に続くマスは 1 本にまとめる）
    /// </summary>
    private static void BuildDrops(MapPlan p, List<Vector2Int> tops, bool undo)
    {
        Transform old = p.transform.Find(DropRootName);
        if(old != null)
        {
            if(undo) { Undo.DestroyObjectImmediate(old.gameObject); } else { Object.DestroyImmediate(old.gameObject); }
        }
        int rows = Mathf.Clamp(p.dropRows, 0, DropAlpha.Length);
        Sprite face = p.wallStyle != null && p.wallStyle.face is Tile t ? t.sprite : null;
        if(p.placeKind != MapPlan.PlaceKind.Tower || rows == 0 || tops.Count == 0 || face == null) { return; }

        var root = new GameObject(DropRootName);
        root.transform.SetParent(p.transform, false);
        if(undo) { Undo.RegisterCreatedObjectUndo(root, "下へ続く外壁"); }

        Material lit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
        Vector3 cell = p.plan.layoutGrid != null ? p.plan.layoutGrid.cellSize : Vector3.one;
        Color baseColor = p.dropColor * p.wallStyle.tint;

        // 同じ高さで横に続くマスをまとめる
        tops.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
        int i = 0;
        while(i < tops.Count)
        {
            int j = i;
            while(j + 1 < tops.Count && tops[j + 1].y == tops[i].y && tops[j + 1].x == tops[j].x + 1) { j++; }
            int x0 = tops[i].x, x1 = tops[j].x, y = tops[i].y;
            for(int r = 0; r < rows; r++)
            {
                var go = new GameObject($"外壁 y{y - r} x{x0}〜{x1}");
                go.transform.SetParent(root.transform, false);
                Vector3 min = p.plan.CellToWorld(new Vector3Int(x0, y - r, 0));
                go.transform.position = min + new Vector3((x1 - x0 + 1) * cell.x * 0.5f, cell.y * 0.5f, 0.0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = face;
                if(lit != null) { sr.sharedMaterial = lit; }
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = new Vector2((x1 - x0 + 1) * cell.x, cell.y);
                Color c = Color.Lerp(baseColor, baseColor * 0.6f, r / (float)Mathf.Max(1, rows - 1));
                c.a = DropAlpha[r];
                sr.color = c;
                sr.sortingOrder = -40;
            }
            i = j + 1;
        }
    }

    //=====================================================================
    // まとめて作り直す
    //=====================================================================

    /// <summary>
    /// 見た目のタイル・隅の影・壁の影・歩ける範囲を作り直し、結果の説明を返す
    /// </summary>
    public static string BuildAll(MapPlan p, bool undo)
    {
        string missing = Missing(p);
        if(missing != "") { return missing; }

        var sb = new StringBuilder();
        sb.Append("タイル ").Append(BuildTiles(p, undo)).Append(" マス");

        if(p.autoShade != null)
        {
            p.autoShade.floors = new[] { p.floorLayer };
            p.autoShade.walls = new[] { p.faceLayer, p.rimLayerA, p.rimLayerB };
            if(p.autoShade.lightShade == null) { p.autoShade.lightShade = p.shadeLight; }
            if(p.autoShade.darkShade == null)  { p.autoShade.darkShade = p.shadeDark; }
            EditorUtility.SetDirty(p.autoShade);
            sb.Append("・隅の影 ").Append(AutoShadeEditor.Rebuild(p.autoShade, undo)).Append(" マス");
        }

        sb.Append("・壁の影 ").Append(MapLookMenu.BuildShadowCasters(p.faceLayer, undo)).Append(" 個");
        sb.Append("・").Append(BuildWalk(p, undo));
        string steps = BuildWaterSteps(p, undo);
        if(steps != "") { sb.Append("・").Append(steps); }

        p.builtSignature = Signature(p);
        EditorUtility.SetDirty(p);
        return sb.ToString();
    }

    //=====================================================================
    // 歩ける範囲（四角の組み合わせ：歩ける四角＋歩けない四角）
    //=====================================================================

    /// <summary>
    /// 歩ける範囲の子「設計図から作った範囲」を作り直す
    /// </summary>
    public static string BuildWalk(MapPlan p, bool undo)
    {
        if(p.walkArea == null) { return "歩ける範囲：「歩ける範囲」が空なので作っていない"; }
        PlanGrid g = Read(p);
        int rows = p.wallStyle != null ? Mathf.Max(1, p.wallStyle.faceRows) : 2;
        float si = p.sideInset, feet = p.feet + 0.05f;

        // ---- 歩ける四角：陸のマス（海以外）を、横の連なり → 縦に同じ幅の連なり でまとめる ----
        var walk = new List<Rect>();
        var open = new Dictionary<Vector2Int, int>();   // (左, 右) → 始まりの y
        for(int y = g.y0; y <= g.y0 + g.h; y++)
        {
            var runs = new HashSet<Vector2Int>();
            if(y < g.y0 + g.h)
            {
                int run = int.MinValue;
                for(int x = g.x0; x <= g.x0 + g.w; x++)
                {
                    bool land = x < g.x0 + g.w && IsLand(g.K(x, y)) && !g.Hole(x, y);
                    if(land && run == int.MinValue) { run = x; }
                    if(!land && run != int.MinValue) { runs.Add(new Vector2Int(run, x)); run = int.MinValue; }
                }
            }
            var ended = new List<Vector2Int>();
            foreach(var kv in open) { if(!runs.Contains(kv.Key)) { ended.Add(kv.Key); } }
            foreach(Vector2Int r in ended) { walk.Add(Rect.MinMaxRect(r.x, open[r], r.y, y)); open.Remove(r); }
            foreach(Vector2Int r in runs) { if(!open.ContainsKey(r)) { open[r] = y; } }
        }

        // ---- 歩けない四角 ----
        var block = new List<Rect>();
        System.Action<float, float, float, float> Block = (x0, y0, x1, y1) => { if(x1 > x0 && y1 > y0) { block.Add(Rect.MinMaxRect(x0, y0, x1, y1)); } };
        for(int y = g.y0; y < g.y0 + g.h; y++)
        {
            for(int x = g.x0; x < g.x0 + g.w; x++)
            {
                int k = g.K(x, y);
                if(!IsLand(k) || g.Hole(x, y)) { continue; }

                // つなぎ：開いている辺は何もない側へ少し伸ばす（隣の範囲と重ねる）。閉じた辺は道と同じ
                if(k == Exit)
                {
                    float ov = p.exitOverlap, e = p.pathEdgeInset;
                    if(ExitOpen(g, k, x, y, -1, 0)) { walk.Add(Rect.MinMaxRect(x - ov, y, x, y + 1)); }     else if(g.K(x - 1, y) < 0) { Block(x, y, x + e, y + 1); }
                    if(ExitOpen(g, k, x, y, 1, 0))  { walk.Add(Rect.MinMaxRect(x + 1, y, x + 1 + ov, y + 1)); } else if(g.K(x + 1, y) < 0) { Block(x + 1 - e, y, x + 1, y + 1); }
                    if(ExitOpen(g, k, x, y, 0, -1)) { walk.Add(Rect.MinMaxRect(x, y - ov, x + 1, y)); }     else if(g.K(x, y - 1) < 0) { Block(x, y, x + 1, y + e); }
                    if(ExitOpen(g, k, x, y, 0, 1))  { walk.Add(Rect.MinMaxRect(x, y + 1, x + 1, y + 1 + ov)); } else if(g.K(x, y + 1) < 0) { Block(x, y + 1 - e, x + 1, y + 1); }
                    continue;
                }

                // 波打ち際・横の海（横の海の帯は、上の段の隣が波打ち際なら、その波打ち際の帯の高さまで伸ばす＝角のすき間をふさぐ）
                if(g.K(x, y - 1) == Sea) { Block(x, y, x + 1, y + p.shoreInset); }
                if(g.K(x - 1, y) == Sea) { Block(x, y, x + si, y + 1 + (IsLand(g.K(x - 1, y + 1)) ? p.shoreInset + 0.05f : 0.0f)); }
                if(g.K(x + 1, y) == Sea) { Block(x + 1 - si, y, x + 1, y + 1 + (IsLand(g.K(x + 1, y + 1)) ? p.shoreInset + 0.05f : 0.0f)); }
                if(g.K(x, y + 1) == Sea) { Block(x, y + 1 - p.topInset, x + 1, y + 1); }

                // マップの端（何もない側）
                if(k == Ground)
                {
                    if(g.K(x - 1, y) < 0 && (p.edgeRims & MapPlan.EdgeSides.Left) != 0)  { Block(x, y, x + si, y + 1); }
                    if(g.K(x + 1, y) < 0 && (p.edgeRims & MapPlan.EdgeSides.Right) != 0) { Block(x + 1 - si, y, x + 1, y + 1); }
                    if(g.K(x, y - 1) < 0 && (p.edgeRims & MapPlan.EdgeSides.Down) != 0)  { Block(x, y, x + 1, y + feet); }
                }
                if(k == PathK)
                {
                    // 道の縁は外側のマスにあるので、ふちから少しだけ
                    float e = p.pathEdgeInset;
                    if(g.K(x - 1, y) < 0) { Block(x, y, x + e, y + 1); }
                    if(g.K(x + 1, y) < 0) { Block(x + 1 - e, y, x + 1, y + 1); }
                    if(g.K(x, y - 1) < 0) { Block(x, y, x + 1, y + e); }
                    if(g.K(x, y + 1) < 0) { Block(x, y + 1 - e, x + 1, y + 1); }
                }
                else if(g.K(x, y + 1) < 0 && k != Fragment) { Block(x, y + 1 - p.topInset, x + 1, y + 1); }

                // 部屋の壁
                if(IsRoom(k) && !IsOpen(k))
                {
                    if(!IsRoom(g.K(x - 1, y))) { Block(x, y, x + si, y + 1); }
                    if(!IsRoom(g.K(x + 1, y))) { Block(x + 1 - si, y, x + 1, y + 1); }
                    if(!IsRoom(g.K(x, y + 1))) { Block(x, y + 1, x + 1, y + rows + 1 + feet); }          // 奥：面〜縁の下の端から足の分
                    if(!IsRoom(g.K(x, y - 1))) { Block(x, y - rows + p.frontFeet, x + 1, y + feet); }    // 手前：面の前〜縁の内側の足の分
                }

                // 壁のかけら：面〜縁の下の端から足の分
                if(k == Fragment) { Block(x, y - 0.1f, x + 1, y + 1 + feet); }
            }
        }
        walk = Merge(walk);
        block = Merge(block);

        // ---- 子を作り直す ----
        Transform old = p.walkArea.transform.Find(WalkChildName);
        if(old != null)
        {
            if(undo) { Undo.DestroyObjectImmediate(old.gameObject); } else { Object.DestroyImmediate(old.gameObject); }
        }
        var root = new GameObject(WalkChildName);
        root.transform.SetParent(p.walkArea.transform, false);
        root.transform.position = Vector3.zero;
        if(undo) { Undo.RegisterCreatedObjectUndo(root, "設計図から歩ける範囲を作る"); }

        Transform walkRoot = NewChild(root.transform, "歩ける");
        Transform blockRoot = NewChild(root.transform, "歩けない（壁・海・縁）");
        Vector3 origin = p.plan.CellToWorld(Vector3Int.zero);
        Vector3 cell = p.plan.layoutGrid != null ? p.plan.layoutGrid.cellSize : Vector3.one;
        foreach(Rect r in walk)  { AddBox(walkRoot, r, origin, cell, false); }
        foreach(Rect r in block) { AddBox(blockRoot, r, origin, cell, true); }
        return $"歩ける範囲（歩ける四角 {walk.Count}・歩けない四角 {block.Count}）";
    }

    private static Transform NewChild(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static void AddBox(Transform parent, Rect r, Vector3 origin, Vector3 cell, bool exclude)
    {
        var go = new GameObject($"{(exclude ? "歩けない" : "歩ける")} x{r.xMin:0.##}〜{r.xMax:0.##} y{r.yMin:0.##}〜{r.yMax:0.##}");
        go.transform.SetParent(parent, false);
        go.transform.position = origin + new Vector3(r.center.x * cell.x, r.center.y * cell.y, 0.0f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(r.width * cell.x, r.height * cell.y);
        if(exclude) { go.AddComponent<WalkAreaExclude>(); }
    }

    /// <summary> 同じ高さで横に接する四角 → 同じ幅で縦に接する四角 をまとめる（同じ四角は 1 つに） </summary>
    private static List<Rect> Merge(List<Rect> rects)
    {
        const float E = 0.0001f;
        var list = new List<Rect>();
        foreach(Rect r in rects)
        {
            bool dup = false;
            foreach(Rect q in list) { if(Mathf.Abs(q.xMin - r.xMin) < E && Mathf.Abs(q.xMax - r.xMax) < E && Mathf.Abs(q.yMin - r.yMin) < E && Mathf.Abs(q.yMax - r.yMax) < E) { dup = true; break; } }
            if(!dup) { list.Add(r); }
        }
        for(int pass = 0; pass < 2; pass++)
        {
            bool horizontal = pass == 0;
            list.Sort((a, b) => horizontal
                ? (a.yMin != b.yMin ? a.yMin.CompareTo(b.yMin) : a.yMax != b.yMax ? a.yMax.CompareTo(b.yMax) : a.xMin.CompareTo(b.xMin))
                : (a.xMin != b.xMin ? a.xMin.CompareTo(b.xMin) : a.xMax != b.xMax ? a.xMax.CompareTo(b.xMax) : a.yMin.CompareTo(b.yMin)));
            var merged = new List<Rect>();
            foreach(Rect r in list)
            {
                if(merged.Count > 0)
                {
                    Rect last = merged[merged.Count - 1];
                    bool join = horizontal
                        ? Mathf.Abs(last.yMin - r.yMin) < E && Mathf.Abs(last.yMax - r.yMax) < E && r.xMin <= last.xMax + E
                        : Mathf.Abs(last.xMin - r.xMin) < E && Mathf.Abs(last.xMax - r.xMax) < E && r.yMin <= last.yMax + E;
                    if(join)
                    {
                        merged[merged.Count - 1] = Rect.MinMaxRect(last.xMin, last.yMin, Mathf.Max(last.xMax, r.xMax), Mathf.Max(last.yMax, r.yMax));
                        continue;
                    }
                }
                merged.Add(r);
            }
            list = merged;
        }
        return list;
    }
}
