/*********************************************************************/
// * \file   SceneWorkbenchWindow.Paint.cs
// * \brief  シーンの作業台「塗る」：見た目の決まりを選ぶ・意味（床・水・穴…）と飾りの筆をシーンビューに塗る・小物を撒く（段階 2）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public partial class SceneWorkbenchWindow
{
    public const string RulesDir = "Assets/Data/Map/見た目の決まり";
    public const string BrushDir = "Assets/Data/Map/飾りの筆";

    private bool painting;
    private int paintMode;           // 0＝意味、1＝飾りの筆
    private PlanTile paintTile;
    private DecorBrush paintBrush;
    private int brushSize = 1;
    private bool strokeChanged;
    private MapPlan strokePlan;
    private List<PlanTile> planTiles;
    private List<DecorBrush> brushes;
    private List<MapLookRules> rulesList;

    private void LoadPaintAssets()
    {
        planTiles = LoadAll<PlanTile>(MapPlanMenu.PlanTileDir.TrimEnd('/'));
        planTiles.Sort((a, b) => a.Kind.CompareTo(b.Kind));
        brushes = LoadAll<DecorBrush>(BrushDir);
        rulesList = LoadAll<MapLookRules>(RulesDir);
    }

    private static List<T> LoadAll<T>(string dir) where T : Object
    {
        var list = new List<T>();
        if(!AssetDatabase.IsValidFolder(dir)) { return list; }
        foreach(string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { dir }))
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            if(a != null) { list.Add(a); }
        }
        list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return list;
    }

    private void PaintTab(Scene scene)
    {
        if(planTiles == null) { LoadPaintAssets(); }
        MapPlan plan = PlanRoomTools.FindPlan(scene);
        if(plan == null) { EditorGUILayout.HelpBox("このシーンにはマップの土台（設計図）がありません。「部屋」タブで新しいシーンを作るか、Hierarchy 右クリック > マップの見た目 > マップの土台を作る。", MessageType.Info); StopPaint(); return; }

        // ---- 見た目の決まり ----
        Header("見た目の決まり");
        EditorGUILayout.HelpBox("壁・床の柄違い・水・影・水の足音をまとめた物です。切り替えると、設計図はそのままで全部の絵が替わります。", MessageType.None);
        var names = new List<string> { "（使わない：土台の欄の絵）" };
        foreach(MapLookRules r in rulesList) { names.Add(r.name.Replace("見た目の決まり_", "")); }
        int cur = plan.lookRules == null ? 0 : rulesList.IndexOf(plan.lookRules) + 1;
        int next = EditorGUILayout.Popup("使う決まり", Mathf.Max(0, cur), names.ToArray());
        if(next != cur)
        {
            Undo.RecordObject(plan, "見た目の決まり");
            plan.lookRules = next == 0 ? null : rulesList[next - 1];
            EditorUtility.SetDirty(plan);
            ShowNotification(new GUIContent(MapPlanBuilder.BuildAll(plan, true)));
        }
        using(new EditorGUILayout.HorizontalScope())
        {
            if(plan.lookRules != null && GUILayout.Button("決まりを開く")) { Selection.activeObject = plan.lookRules; }
            if(GUILayout.Button("一覧を読み直す")) { LoadPaintAssets(); }
        }

        // ---- 塗る ----
        EditorGUILayout.Space(8);
        Header("シーンビューに塗る");
        paintMode = GUILayout.Toolbar(paintMode, new[] { "意味（床・水・穴…）", "飾りの筆" });
        if(paintMode == 0)
        {
            foreach(PlanTile t in planTiles)
            {
                using(new EditorGUILayout.HorizontalScope())
                {
                    Rect sw = GUILayoutUtility.GetRect(16f, 16f, GUILayout.Width(16f));
                    Color c = t.Color; c.a = 1.0f;
                    EditorGUI.DrawRect(sw, c);
                    bool on = GUILayout.Toggle(paintTile == t, KindLabel(t.Kind), "Button");
                    if(on && paintTile != t) { paintTile = t; }
                }
            }
        }
        else
        {
            if(brushes.Count == 0) { EditorGUILayout.HelpBox("飾りの筆がありません（" + BrushDir + "）。", MessageType.Info); }
            foreach(DecorBrush b in brushes)
            {
                using(new EditorGUILayout.HorizontalScope())
                {
                    Rect sw = GUILayoutUtility.GetRect(16f, 16f, GUILayout.Width(16f));
                    Color c = b.color; c.a = 1.0f;
                    EditorGUI.DrawRect(sw, c);
                    bool on = GUILayout.Toggle(paintBrush == b, b.displayName + "（" + WhereLabel(b.where) + "・1 マスに " + b.density.ToString("0.##") + "）", "Button");
                    if(on && paintBrush != b) { paintBrush = b; }
                    if(GUILayout.Button("開く", GUILayout.Width(40))) { Selection.activeObject = b; }
                }
            }
        }
        brushSize = EditorGUILayout.IntSlider("筆の太さ（マス）", brushSize, 1, 5);
        bool canPaint = paintMode == 0 ? paintTile != null : paintBrush != null;
        using(new EditorGUI.DisabledScope(!canPaint))
        {
            bool want = GUILayout.Toggle(painting, painting ? "塗っている（もう一度押すとやめる）" : "シーンビューで塗る", "Button", GUILayout.Height(26));
            if(want != painting) { if(want) { StartPaint(); } else { StopPaint(); } }
        }
        EditorGUILayout.HelpBox("左ドラッグで塗る・Shift＋左ドラッグで消す。意味を塗ると、壁・床・歩ける範囲がその場で付いてきます（離すと影・歩ける範囲まで作り直す）。", MessageType.None);

        // ---- 撒く ----
        EditorGUILayout.Space(8);
        Header("飾りを撒く");
        EditorGUILayout.HelpBox("飾りの筆で塗った所に小物を撒きます。出口・出現位置・調べる物の近くは避け、立つ物は通り道をふさがない所だけに置きます。気に入った物は選んで「固定」すると、撒き直しても残ります。", MessageType.None);
        using(new EditorGUILayout.HorizontalScope())
        {
            if(GUILayout.Button("撒く")) { ShowNotification(new GUIContent(DecorScatter.Scatter(plan, true))); }
            if(GUILayout.Button("並びを変えて撒く"))
            {
                Undo.RecordObject(plan, "並びを変える"); plan.decorSeed++; EditorUtility.SetDirty(plan);
                ShowNotification(new GUIContent(DecorScatter.Scatter(plan, true)));
            }
        }
        using(new EditorGUILayout.HorizontalScope())
        {
            if(GUILayout.Button("選んだ物を固定")) { ShowNotification(new GUIContent("固定 " + DecorScatter.PinSelection())); }
            if(GUILayout.Button("撒いた物を消す")) { ShowNotification(new GUIContent("消した " + DecorScatter.Clear(plan, true))); }
        }
    }

    private static string WhereLabel(DecorBrush.Where w) => w == DecorBrush.Where.BackWall ? "奥の壁ぎわ" : w == DecorBrush.Where.Open ? "真ん中寄り" : "どこでも";

    private static string KindLabel(PlanKind k)
    {
        switch(k)
        {
            case PlanKind.Sea: return "海";
            case PlanKind.Ground: return "外の地面（砂）";
            case PlanKind.Path: return "道（床だけ・壁なし）";
            case PlanKind.Room: return "部屋の床";
            case PlanKind.Door: return "扉（壁に穴）";
            case PlanKind.Crumble: return "崩れ（扉＋両脇が低い）";
            case PlanKind.Fragment: return "壁のかけら";
            case PlanKind.Exit: return "つなぎ（ほかの範囲へ）";
            case PlanKind.Pile: return "積もる物（砂・雪）";
            case PlanKind.Water: return "水（浅い・歩ける）";
            case PlanKind.Hole: return "穴（歩けない）";
        }
        return k.ToString();
    }

    //=====================================================================
    // シーンビューで塗る
    //=====================================================================

    private void StartPaint()
    {
        if(painting) { return; }
        painting = true;
        SceneView.duringSceneGui += OnPaintScene;
        SceneView.RepaintAll();
    }

    private void StopPaint()
    {
        if(!painting) { return; }
        painting = false;
        SceneView.duringSceneGui -= OnPaintScene;
        FinishStroke();
        SceneView.RepaintAll();
    }

    private void OnPaintScene(SceneView view)
    {
        MapPlan plan = PlanRoomTools.FindPlan(SceneManager.GetActiveScene());
        if(plan == null || plan.plan == null || Application.isPlaying) { return; }
        Event e = Event.current;
        int id = GUIUtility.GetControlID(FocusType.Passive);
        if(e.type == EventType.Layout) { HandleUtility.AddDefaultControl(id); }

        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        Vector3 world = ray.origin;
        Vector3Int cell = plan.plan.WorldToCell(new Vector3(world.x, world.y, 0.0f));
        int half = (brushSize - 1) / 2;
        Vector3 o = plan.plan.CellToWorld(new Vector3Int(cell.x - half, cell.y - half, 0));
        Color col = e.shift ? new Color(1.0f, 0.3f, 0.3f, 1.0f) : new Color(1.0f, 1.0f, 1.0f, 1.0f);
        Handles.DrawSolidRectangleWithOutline(new Rect(o.x, o.y, brushSize, brushSize), new Color(col.r, col.g, col.b, 0.08f), col);
        Handles.Label(new Vector3(o.x, o.y + brushSize + 0.4f, 0.0f), e.shift ? "消す" : (paintMode == 0 ? (paintTile != null ? KindLabel(paintTile.Kind) : "") : (paintBrush != null ? paintBrush.displayName : "")), EditorStyles.whiteMiniLabel);

        if(e.alt) { return; }
        if((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0)
        {
            Tilemap tm = Target(plan, out TileBase tile);
            if(tm == null) { return; }
            if(e.type == EventType.MouseDown)
            {
                Undo.RegisterCompleteObjectUndo(tm, "塗る");
                strokePlan = plan;
            }
            for(int x = 0; x < brushSize; x++)
            {
                for(int y = 0; y < brushSize; y++)
                {
                    var c = new Vector3Int(cell.x - half + x, cell.y - half + y, 0);
                    TileBase set = e.shift ? null : tile;
                    if(tm.GetTile(c) != set) { tm.SetTile(c, set); strokeChanged = true; }
                }
            }
            e.Use();
        }
        else if(e.type == EventType.MouseUp && e.button == 0)
        {
            FinishStroke();
            e.Use();
        }
        if(e.type == EventType.MouseMove) { view.Repaint(); }
    }

    /// <summary> 塗る先の層と絵（意味の「積もる物」は積もる物の層、飾りの筆は飾りの層） </summary>
    private Tilemap Target(MapPlan plan, out TileBase tile)
    {
        tile = null;
        if(paintMode == 0)
        {
            if(paintTile == null) { return null; }
            tile = paintTile;
            return paintTile.Kind == PlanKind.Pile ? plan.pilePlan : plan.plan;
        }
        if(paintBrush == null) { return null; }
        tile = paintBrush;
        return DecorScatter.EnsureLayer(plan, true);
    }

    /// <summary> 塗り終わり：意味を塗ったなら影・歩ける範囲まで作り直す </summary>
    private void FinishStroke()
    {
        if(!strokeChanged || strokePlan == null) { strokeChanged = false; return; }
        strokeChanged = false;
        if(paintMode == 0) { PlanRoomTools.Rebuild(strokePlan, true); }
        EditorSceneManager.MarkSceneDirty(strokePlan.gameObject.scene);
        strokePlan = null;
    }
}
