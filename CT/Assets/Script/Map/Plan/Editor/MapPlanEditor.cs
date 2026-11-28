/*********************************************************************/
// * \file   MapPlanEditor.cs
// * \brief  マップの土台の Inspector（まとめて作り直す・設計図だけを見る）と、塗ったらすぐ作り直す仕組み・メニュー
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// マップの土台の Inspector
/// </summary>
[CustomEditor(typeof(MapPlan))]
public class MapPlanEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var p = (MapPlan)target;

        EditorGUILayout.HelpBox(
            "パレット「設計図」で「設計図の層」に意味を塗ると、見た目のタイルがすぐに置き直されます。\n" +
            "影・明かりをさえぎる壁・歩ける範囲は「まとめて作り直す」で作ります（自動の層は手で塗らない）。",
            MessageType.Info);

        string missing = MapPlanBuilder.Missing(p);
        if(missing != "") { EditorGUILayout.HelpBox(missing, MessageType.Error); }
        else if(MapPlanBuilder.Signature(p) != p.builtSignature)
        {
            EditorGUILayout.HelpBox("設計図か設定が変わりました。「まとめて作り直す」を押してください（影・歩ける範囲が古いままです）。", MessageType.Warning);
        }

        using(new EditorGUI.DisabledScope(missing != ""))
        {
            if(GUILayout.Button("まとめて作り直す（タイル・影・歩ける範囲）", GUILayout.Height(28)))
            {
                string msg = MapPlanBuilder.BuildAll(p, true);
                Debug.Log("[マップの土台] " + msg);
            }
            if(GUILayout.Button("見た目のタイルだけ作り直す")) { MapPlanBuilder.BuildTiles(p, true); }
        }

        EditorGUILayout.BeginHorizontal();
        bool planShown = PlanVisible(p);
        if(GUILayout.Button(planShown ? "設計図を隠す" : "設計図を表示")) { SetPlanVisible(p, !planShown); }
        bool looksShown = LooksVisible(p);
        if(GUILayout.Button(looksShown ? "見た目を隠す（意味だけを見る）" : "見た目を表示")) { SetLooksVisible(p, !looksShown); }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        DrawDefaultInspector();
    }

    //=====================================================================
    // 表示の切り替え
    //=====================================================================

    private static IEnumerable<TilemapRenderer> Renderers(params Tilemap[] maps)
    {
        foreach(Tilemap tm in maps)
        {
            if(tm == null) { continue; }
            var r = tm.GetComponent<TilemapRenderer>();
            if(r != null) { yield return r; }
        }
    }

    private static bool PlanVisible(MapPlan p)
    {
        foreach(TilemapRenderer r in Renderers(p.plan, p.pilePlan)) { if(r.enabled) { return true; } }
        return false;
    }

    private static void SetPlanVisible(MapPlan p, bool on)
    {
        foreach(TilemapRenderer r in Renderers(p.plan, p.pilePlan)) { Undo.RecordObject(r, "設計図の表示"); r.enabled = on; }
    }

    private static bool LooksVisible(MapPlan p)
    {
        foreach(TilemapRenderer r in Renderers(p.baseLayer, p.floorLayer, p.faceLayer)) { if(r.enabled) { return true; } }
        return false;
    }

    private static void SetLooksVisible(MapPlan p, bool on)
    {
        foreach(TilemapRenderer r in Renderers(p.baseLayer, p.floorLayer, p.pileLayer, p.shadeLayer, p.faceLayer, p.rimLayerA, p.rimLayerB))
        {
            Undo.RecordObject(r, "見た目の表示"); r.enabled = on;
        }
    }
}

/// <summary>
/// 設計図を塗ったら、見た目のタイルをすぐに作り直す（エディタ・再生していないときだけ）
/// </summary>
[InitializeOnLoad]
public static class MapPlanLive
{
    private static readonly HashSet<MapPlan> queued = new HashSet<MapPlan>();
    private static bool scheduled;

    static MapPlanLive()
    {
        Tilemap.tilemapTileChanged += OnTilesChanged;
        Undo.undoRedoPerformed += OnUndoRedo;
    }

    private static void OnTilesChanged(Tilemap tm, Tilemap.SyncTile[] tiles)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || tm == null) { return; }
        MapPlan p = tm.GetComponentInParent<MapPlan>();
        if(p == null || (p.plan != tm && p.pilePlan != tm)) { return; }
        Queue(p);
    }

    private static void OnUndoRedo()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) { return; }
        foreach(MapPlan p in Object.FindObjectsByType<MapPlan>()) { Queue(p); }
    }

    private static void Queue(MapPlan p)
    {
        queued.Add(p);
        if(scheduled) { return; }
        scheduled = true;
        EditorApplication.delayCall += Flush;
    }

    private static void Flush()
    {
        scheduled = false;
        var list = new List<MapPlan>(queued);
        queued.Clear();
        foreach(MapPlan p in list) { if(p != null) { MapPlanBuilder.BuildTiles(p, false); } }
    }
}

/// <summary>
/// メニュー：マップの土台を作る
/// </summary>
public static class MapPlanMenu
{
    public const string ChipDir = "Assets/Images/Mapchip/";
    public const string PlanTileDir = "Assets/Images/Mapchip/設計図/";
    public const string DefaultWallStyle = "Assets/Data/Map/壁の素材_石.asset";

    [MenuItem("GameObject/マップの見た目/マップの土台を作る（設計図）", false, 39)]
    private static void CreateFromMenu(MenuCommand cmd)
    {
        // 位置は原点（マスがワールドの整数にそろう＝ほかの Grid・歩ける範囲と合わせやすい）
        MapPlan p = Create("マップの土台", Vector3.zero, true);
        Selection.activeGameObject = p.gameObject;
        EditorGUIUtility.PingObject(p.gameObject);
        Debug.Log("[マップの土台] 作りました。パレット「設計図」（" + PlanTileDir + "設計図.prefab）で「設計図」の層に塗ってください");
    }

    /// <summary>
    /// マップの土台（Grid・層・設計図・隅の影・歩ける範囲）を作る。レシピからも使う
    /// </summary>
    /// <param name="makeWalkArea"> 子に「歩ける範囲（設計図から）」を作る（部屋の型など、ほかの歩ける範囲を使うなら false にして walkArea を入れる） </param>
    public static MapPlan Create(string name, Vector3 position, bool undo, bool makeWalkArea = true)
    {
        var root = new GameObject(name);
        if(undo) { Undo.RegisterCreatedObjectUndo(root, "マップの土台を作る"); }
        root.transform.position = position;
        root.AddComponent<Grid>();
        var p = root.AddComponent<MapPlan>();

        Material lit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
        Material unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        System.Func<string, int, Material, Tilemap> Layer = (n, order, mat) =>
        {
            var g = new GameObject(n);
            g.transform.SetParent(root.transform, false);
            var tm = g.AddComponent<Tilemap>();
            var r = g.AddComponent<TilemapRenderer>();
            r.sortingOrder = order;
            if(mat != null) { r.sharedMaterial = mat; }
            return tm;
        };

        // 層の決まり（Docs/マップチップの置き方.md の 3 章）
        p.baseLayer  = Layer("海と砂（自動）", 0, lit);
        p.floorLayer = Layer("床（自動）", 1, lit);
        Tilemap ao   = Layer("隅の影（自動）", 2, lit);
        p.pileLayer  = Layer("床の上の積もる物（自動）", 3, lit);
        p.shadeLayer = Layer("影（自動）", 3, lit);
        p.faceLayer  = Layer("壁の面（自動）", 4, lit);
        Layer("飾り（手で塗る・並び順 5）", 5, lit);
        p.rimLayerA  = Layer("壁の縁 A（自動・キャラより手前）", 110, lit);
        p.rimLayerB  = Layer("壁の縁 B（自動・角の重ね）", 111, lit);
        Layer("常に手前（手で塗る・並び順 150）", 150, lit);
        p.plan       = Layer("設計図（ここに塗る）", 200, unlit);
        p.pilePlan   = Layer("設計図：積もる物（ここに塗る）", 201, unlit);

        p.autoShade = ao.gameObject.AddComponent<AutoShade>();

        if(makeWalkArea)
        {
            var walk = new GameObject("歩ける範囲（設計図から）");
            walk.transform.SetParent(root.transform, false);
            p.walkArea = walk.AddComponent<WalkArea>();
        }

        // 使う絵（今のチップ）
        System.Func<string, TileBase> T = n => AssetDatabase.LoadAssetAtPath<TileBase>(ChipDir + n + ".asset");
        p.wallStyle = AssetDatabase.LoadAssetAtPath<WallStyle>(DefaultWallStyle);
        p.seaTile = T("Umi_ランダム反転"); p.groundTile = T("Suna_ランダム反転"); p.floorTile = T("Yuka_ランダム反転"); p.pileTile = T("Suna_ランダム反転");
        p.shoreDown = T("Umi.2"); p.shoreUp = T("Umi.2_海が上"); p.shoreLeft = T("Umi.2_海が左"); p.shoreRight = T("Umi.2_海が右");
        p.shadeLight = T("影_薄い"); p.shadeDark = T("影_濃い");
        p.autoShade.lightShade = p.shadeLight; p.autoShade.darkShade = p.shadeDark;
        p.autoShade.floors = new[] { p.floorLayer };
        p.autoShade.walls = new[] { p.faceLayer, p.rimLayerA, p.rimLayerB };
        return p;
    }
}
