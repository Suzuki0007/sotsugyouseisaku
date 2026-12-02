/*********************************************************************/
// * \file   PlanRoomEditor.cs
// * \brief  部屋の形の Inspector とシーンビューの取っ手（辺を引っぱる・画面の枠・大きさの注意）
// *
// * \author uh
/*********************************************************************/

using UnityEditor;
using UnityEngine;

/// <summary>
/// 部屋の形の取っ手（選ぶと四辺に取っ手。引っぱると設計図を塗り直し、離すと歩ける範囲まで作り直す）
/// </summary>
[CustomEditor(typeof(PlanRoom))]
[CanEditMultipleObjects]
public class PlanRoomEditor : Editor
{
    private bool dragging;
    private static readonly Color FrameColor = new Color(0.4f, 0.85f, 1.0f, 0.9f);
    private static readonly Color ScreenColor = new Color(1.0f, 1.0f, 1.0f, 0.35f);
    private static readonly Color WarnColor = new Color(1.0f, 0.6f, 0.2f, 1.0f);

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUI.BeginChangeCheck();
        DrawDefaultInspector();
        bool changed = EditorGUI.EndChangeCheck();
        serializedObject.ApplyModifiedProperties();

        var room = (PlanRoom)target;
        string warn = room.SizeWarning();
        if(warn != "") { EditorGUILayout.HelpBox(warn, MessageType.Warning); }
        EditorGUILayout.HelpBox("シーンビューで辺の取っ手（四角）を引っぱると大きさ、真ん中の取っ手で場所が変わります。白い枠は画面に映る大きさ（14.4×10.8 マス）。", MessageType.None);

        MapPlan plan = room.GetComponentInParent<MapPlan>();
        if(plan == null) { EditorGUILayout.HelpBox("マップの土台（MapPlan）の子に置いてください。", MessageType.Error); return; }
        if(changed) { PlanRoomTools.Repaint(plan, true); }

        using(new EditorGUILayout.HorizontalScope())
        {
            if(GUILayout.Button("設計図を塗り直す")) { PlanRoomTools.Repaint(plan, true); }
            if(GUILayout.Button("歩ける範囲まで作り直す")) { Debug.Log("[部屋の形] " + PlanRoomTools.Rebuild(plan, true)); }
        }
        if(GUILayout.Button("シーンの作業台を開く")) { SceneWorkbenchWindow.Open(); }
    }

    private void OnSceneGUI()
    {
        var room = (PlanRoom)target;
        MapPlan plan = room.GetComponentInParent<MapPlan>();
        if(plan == null || plan.plan == null) { return; }
        DrawRoom(plan, room, true);

        Event e = Event.current;
        RectInt r = room.Rect;
        Vector3 o = plan.plan.CellToWorld(Vector3Int.zero);
        float x0 = o.x + r.x, x1 = o.x + r.xMax, y0 = o.y + r.y, y1 = o.y + r.yMax;
        float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
        float hs = HandleUtility.GetHandleSize(new Vector3(cx, cy, 0f)) * 0.08f;

        EditorGUI.BeginChangeCheck();
        Handles.color = FrameColor;
        float nx1 = Handles.Slider(new Vector3(x1, cy, 0f), Vector3.right, hs, Handles.CubeHandleCap, 1f).x;
        float nx0 = Handles.Slider(new Vector3(x0, cy, 0f), Vector3.left, hs, Handles.CubeHandleCap, 1f).x;
        float ny1 = Handles.Slider(new Vector3(cx, y1, 0f), Vector3.up, hs, Handles.CubeHandleCap, 1f).y;
        float ny0 = Handles.Slider(new Vector3(cx, y0, 0f), Vector3.down, hs, Handles.CubeHandleCap, 1f).y;
        Vector3 moved = Handles.FreeMoveHandle(new Vector3(cx, cy, 0f), hs * 1.4f, Vector3.one, Handles.RectangleHandleCap);
        if(EditorGUI.EndChangeCheck())
        {
            int ix0 = Mathf.RoundToInt(nx0 - o.x), ix1 = Mathf.RoundToInt(nx1 - o.x);
            int iy0 = Mathf.RoundToInt(ny0 - o.y), iy1 = Mathf.RoundToInt(ny1 - o.y);
            var min = new Vector2Int(ix0, iy0);
            var size = new Vector2Int(Mathf.Max(1, ix1 - ix0), Mathf.Max(1, iy1 - iy0));
            // 真ん中の取っ手：大きさはそのままで動かす
            Vector2Int shift = new Vector2Int(Mathf.RoundToInt(moved.x - cx), Mathf.RoundToInt(moved.y - cy));
            if(shift != Vector2Int.zero) { min = r.position + shift; size = r.size; }
            if(min != r.position || size != r.size)
            {
                Undo.RecordObject(room, "部屋の形を変える");
                // 辺を動かしたときは、くっついている通路なども一緒にずらす（真ん中の取っ手で動かすときは、ほかの部屋から離せる）
                if(shift == Vector2Int.zero) { PlanRoomTools.MoveAttached(room, r, new RectInt(min, size), true); }
                room.Min = min; room.Size = size;
                PlanRoomTools.Repaint(plan, true);
                dragging = true;
            }
        }
        // 離したら歩ける範囲・影・マップの範囲まで作り直す
        if(dragging && e.rawType == EventType.MouseUp)
        {
            dragging = false;
            PlanRoomTools.Rebuild(plan, true);
        }
    }

    /// <summary> 部屋の枠・名前・画面の枠・注意を描く（作業台からも使う） </summary>
    public static void DrawRoom(MapPlan plan, PlanRoom room, bool selected)
    {
        RectInt r = room.Rect;
        Vector3 o = plan.plan.CellToWorld(Vector3Int.zero);
        var rect = new Rect(o.x + r.x, o.y + r.y, r.width, r.height);
        string warn = room.SizeWarning();
        Color line = warn != "" ? WarnColor : FrameColor;
        Handles.DrawSolidRectangleWithOutline(rect, new Color(line.r, line.g, line.b, selected ? 0.06f : 0.02f), line);

        if(selected && room.RoomKind != PlanRoom.Kind.Corridor)
        {
            // 画面に映る大きさ（部屋の真ん中に重ねる）
            Vector2 sc = PlanRoom.ScreenCells;
            var screen = new Rect(rect.center.x - sc.x * 0.5f, rect.center.y - sc.y * 0.5f, sc.x, sc.y);
            Handles.color = ScreenColor;
            Handles.DrawDottedLines(new Vector3[] {
                new Vector3(screen.xMin, screen.yMin), new Vector3(screen.xMax, screen.yMin),
                new Vector3(screen.xMax, screen.yMin), new Vector3(screen.xMax, screen.yMax),
                new Vector3(screen.xMax, screen.yMax), new Vector3(screen.xMin, screen.yMax),
                new Vector3(screen.xMin, screen.yMax), new Vector3(screen.xMin, screen.yMin) }, 4f);
        }
        var style = new GUIStyle(EditorStyles.whiteMiniLabel) { normal = { textColor = line } };
        string label = room.name + "  " + r.width + "×" + r.height + (warn != "" ? "  ⚠ " + warn : "");
        Handles.Label(new Vector3(rect.xMin + 0.1f, rect.yMax + 0.45f, 0f), label, style);
    }

    //=====================================================================
    // 選んでいなくても、部屋の枠と出口の行き先を薄く出す
    //=====================================================================

    [DrawGizmo(GizmoType.NonSelected | GizmoType.Pickable)]
    private static void DrawUnselected(PlanRoom room, GizmoType type)
    {
        MapPlan plan = room.GetComponentInParent<MapPlan>();
        if(plan == null || plan.plan == null) { return; }
        if(Selection.activeGameObject == room.gameObject) { return; }
        DrawRoom(plan, room, false);
    }

    [DrawGizmo(GizmoType.NonSelected | GizmoType.Selected)]
    private static void DrawExitLabel(ExitLink link, GizmoType type)
    {
        string to = string.IsNullOrEmpty(link.TargetScene) ? "（行き先なし）" : link.TargetScene + " / " + (string.IsNullOrEmpty(link.TargetSpawnId) ? "出現位置なし" : link.TargetSpawnId);
        var style = new GUIStyle(EditorStyles.whiteMiniLabel) { normal = { textColor = new Color(1.0f, 0.7f, 0.2f) } };
        Handles.Label(link.transform.position + new Vector3(0.2f, 0.9f, 0f), "出口 " + link.ExitId + " → " + to, style);
    }
}
