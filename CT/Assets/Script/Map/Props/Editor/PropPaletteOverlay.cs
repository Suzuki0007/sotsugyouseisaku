/*********************************************************************/
// * \file   PropPaletteOverlay.cs
// * \brief  小物の置き場（シーンビューのパネル）：小物・組み物を一覧から選び、シーンをクリックで置く・Shift＋ドラッグで散らす
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;

/// <summary>
/// 小物の置き場（シーンビューのパネル）
/// </summary>
///
/// ・シーンビューの右上の「⋮」> Overlays > 小物の置き場 で出す（一度出せば残る）
/// ・小物（Assets/Data/Map/小物/ のプリセット）を選ぶ → シーンをクリックで置く。Shift を押しながらドラッグすると間隔ごとに散らす
/// ・組み物（Assets/Data/Map/組み物/）を選ぶとまとめて置ける（「左右反転」で向きを変える）。選んだ物を組み物にするボタンもある
/// ・Esc か「やめる」で置くのをやめる。置いた物は Ctrl+Z で戻せる
[Overlay(typeof(SceneView), "小物の置き場", false)]
public class PropPaletteOverlay : IMGUIOverlay
{
    private static PropPreset selected;
    private static string selectedStamp;
    private static string theme = "";
    private static bool randomize = true;
    private static bool snap = false;
    private static bool flipStamp = false;
    private static string stampName = "組み物";
    private static Vector2 scroll;
    private static List<PropPreset> presets = new List<PropPreset>();
    private static List<string> stamps = new List<string>();
    private static double lastLoad;

    /// <summary> 今選んでいる小物（確かめ用） </summary>
    public static PropPreset Selected { get => selected; set { selected = value; selectedStamp = null; } }

    public override void OnGUI()
    {
        if(EditorApplication.timeSinceStartup - lastLoad > 2.0 || presets.Count == 0)
        {
            presets = PropPlacer.LoadPresets();
            stamps = PropPlacer.LoadStamps();
            lastLoad = EditorApplication.timeSinceStartup;
        }

        // テーマで絞る
        var themes = new List<string> { "（すべて）" };
        foreach(PropPreset p in presets)
        {
            foreach(string t in Split(p.themes)) { if(!themes.Contains(t)) { themes.Add(t); } }
        }
        int ti = Mathf.Max(0, themes.IndexOf(theme == "" ? "（すべて）" : theme));
        ti = EditorGUILayout.Popup("テーマ", ti, themes.ToArray(), GUILayout.Width(240));
        theme = ti == 0 ? "" : themes[ti];

        EditorGUILayout.BeginHorizontal();
        randomize = GUILayout.Toggle(randomize, "ばらつき", GUILayout.Width(70));
        snap = GUILayout.Toggle(snap, "0.25 マスに合わせる", GUILayout.Width(130));
        EditorGUILayout.EndHorizontal();

        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.Width(250), GUILayout.Height(260));
        EditorGUILayout.LabelField("小物（クリックで置く・Shift＋ドラッグで散らす）", EditorStyles.miniBoldLabel);
        int col = 0;
        EditorGUILayout.BeginHorizontal();
        foreach(PropPreset p in presets)
        {
            if(theme != "" && p.themes.Trim() != "" && !Split(p.themes).Contains(theme)) { continue; }
            Texture icon = p.sprite != null ? AssetPreview.GetAssetPreview(p.sprite) : null;
            var content = new GUIContent(icon, p.name.Replace("小物_", "") + "\n" + p.memo);
            bool on = selected == p;
            GUI.backgroundColor = on ? new Color(0.5f, 0.9f, 1.0f) : Color.white;
            if(GUILayout.Button(content, GUILayout.Width(52), GUILayout.Height(52))) { selected = on ? null : p; selectedStamp = null; }
            GUI.backgroundColor = Color.white;
            if(++col == 4) { col = 0; EditorGUILayout.EndHorizontal(); EditorGUILayout.BeginHorizontal(); }
        }
        EditorGUILayout.EndHorizontal();
        if(selected != null) { EditorGUILayout.LabelField("選んでいる：" + selected.name.Replace("小物_", ""), EditorStyles.miniLabel); }

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("組み物（まとめて置く）", EditorStyles.miniBoldLabel);
        foreach(string s in stamps)
        {
            string n = System.IO.Path.GetFileNameWithoutExtension(s);
            bool on = selectedStamp == s;
            GUI.backgroundColor = on ? new Color(0.5f, 0.9f, 1.0f) : Color.white;
            if(GUILayout.Button(n, EditorStyles.miniButton)) { selectedStamp = on ? null : s; selected = null; }
            GUI.backgroundColor = Color.white;
        }
        flipStamp = GUILayout.Toggle(flipStamp, "組み物を左右反転");
        EditorGUILayout.EndScrollView();

        EditorGUILayout.BeginHorizontal();
        stampName = EditorGUILayout.TextField(stampName, GUILayout.Width(110));
        using(new EditorGUI.DisabledScope(Selection.gameObjects.Length == 0))
        {
            if(GUILayout.Button("選んだ物を組み物にする", EditorStyles.miniButton))
            {
                string path = PropPlacer.SaveStamp(Selection.gameObjects, stampName);
                if(path != null) { Debug.Log("[小物の置き場] 組み物を作りました：" + path); lastLoad = 0; }
            }
        }
        EditorGUILayout.EndHorizontal();
        if((selected != null || selectedStamp != null) && GUILayout.Button("置くのをやめる（Esc）")) { selected = null; selectedStamp = null; }
    }

    private static List<string> Split(string s)
    {
        var list = new List<string>();
        if(string.IsNullOrEmpty(s)) { return list; }
        foreach(string t in s.Split(',', '、')) { string u = t.Trim(); if(u != "") { list.Add(u); } }
        return list;
    }

    //=====================================================================
    // シーンビューでのクリック
    //=====================================================================

    [InitializeOnLoadMethod]
    private static void Hook()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private static bool dragging;
    private static Vector2 lastScatter;

    private static void OnSceneGUI(SceneView view)
    {
        if(selected == null && string.IsNullOrEmpty(selectedStamp)) { return; }
        if(EditorApplication.isPlaying) { return; }
        Event e = Event.current;
        int id = GUIUtility.GetControlID(FocusType.Passive);
        if(e.type == EventType.Layout) { HandleUtility.AddDefaultControl(id); }

        Vector2 world = HandleUtility.GUIPointToWorldRay(e.mousePosition).origin;
        if(snap) { world = new Vector2(Mathf.Round(world.x * 4.0f) / 4.0f, Mathf.Round(world.y * 4.0f) / 4.0f); }

        // 置く所の目印
        Handles.color = new Color(0.4f, 0.9f, 1.0f, 0.9f);
        Handles.DrawWireDisc(world, Vector3.forward, 0.3f);
        if(selected != null && selected.sprite != null)
        {
            Vector2 size = selected.sprite.bounds.size * selected.scaleMax;
            Vector2 piv = selected.sprite.pivot / selected.sprite.pixelsPerUnit * selected.scaleMax;
            Rect r = new Rect(world - piv, size);
            Handles.DrawSolidRectangleWithOutline(r, new Color(0.4f, 0.9f, 1.0f, 0.08f), new Color(0.4f, 0.9f, 1.0f, 0.8f));
        }
        if(e.type == EventType.MouseMove) { view.Repaint(); }

        if(e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { selected = null; selectedStamp = null; e.Use(); return; }
        if(e.button != 0 || e.alt) { return; }

        if(e.type == EventType.MouseDown)
        {
            PlaceAt(world);
            dragging = e.shift && selected != null;
            lastScatter = world;
            e.Use();
        }
        else if(e.type == EventType.MouseDrag && dragging)
        {
            float spacing = Mathf.Max(0.1f, selected.scatterSpacing);
            if(Vector2.Distance(world, lastScatter) >= spacing)
            {
                // 線に並ばないように、横と縦に少しずらす
                Vector2 jitter = new Vector2(Mathf.Sin(world.x * 12.9898f + world.y * 78.233f), Mathf.Cos(world.x * 39.3468f + world.y * 11.135f)) * spacing * 0.45f;
                PlaceAt(world + jitter);
                lastScatter = world;
            }
            e.Use();
        }
        else if(e.type == EventType.MouseUp) { dragging = false; }
    }

    private static void PlaceAt(Vector2 world)
    {
        GameObject go = selected != null
            ? PropPlacer.Place(selected, world, randomize, true)
            : PropPlacer.PlaceStamp(selectedStamp, world, flipStamp, true);
        if(go != null) { UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene); }
    }
}
