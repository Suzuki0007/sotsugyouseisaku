/*********************************************************************/
// * \file   SceneWorkbenchWindow.Stage.cs
// * \brief  シーンの作業台「演出」：場所の雰囲気（部屋にテーマ）・光を置く・編集中に見る・演出の型と強さ（段階 6）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class SceneWorkbenchWindow
{
    public const string ThemeDir = "Assets/Data/Map/テーマ";
    public const string StagingDir = "Assets/Data/Map/演出の型";
    public const string MoodRootName = "場所の雰囲気";
    public const string LightRootName = "光（置いた物）";

    private int themeIndex;
    private int lightKind = -1;
    private bool placingLight;
    private string presetName = "新しい型";
    private float strength = 1.3f;

    private static readonly string[] LightKinds = { "置きランタン", "吊りランタン", "ゆらぐ明かり", "光だまり", "窓の光", "細い光（扉の隙間）" };

    private void StageTab(Scene scene)
    {
        // ---- 場所の雰囲気 ----
        Header("場所の雰囲気（部屋にテーマをかける）");
        EditorGUILayout.HelpBox("部屋のテーマ（色味・外の空・霧・ちり・環境音）を、部屋の形の大きさにかけます。かけたら下の「明るさ」で部屋ごとの暗さを決めます。", MessageType.None);
        List<RoomTheme> themes = LoadAll<RoomTheme>(ThemeDir);
        if(themes.Count == 0) { EditorGUILayout.HelpBox("テーマがありません（" + ThemeDir + "）。", MessageType.Info); }
        else
        {
            var tn = new string[themes.Count];
            for(int i = 0; i < tn.Length; i++) { tn[i] = themes[i].name.Replace("テーマ_", ""); }
            themeIndex = EditorGUILayout.Popup("テーマ", Mathf.Clamp(themeIndex, 0, tn.Length - 1), tn);
            PlanRoom room = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<PlanRoom>() : null;
            using(new EditorGUI.DisabledScope(room == null))
            {
                if(GUILayout.Button(room != null ? "「" + room.name + "」にテーマ「" + tn[themeIndex] + "」をかける" : "部屋の形を選ぶと、その部屋にかけられます"))
                {
                    RoomThemeArea a = ApplyThemeToRoom(room, themes[themeIndex]);
                    Selection.activeGameObject = a.gameObject;
                }
            }
        }
        var areas = new List<RoomThemeArea>();
        foreach(GameObject r in scene.GetRootGameObjects()) { areas.AddRange(r.GetComponentsInChildren<RoomThemeArea>(true)); }
        foreach(RoomThemeArea a in areas)
        {
            using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using(new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(a.name + "（" + (a.Theme != null ? a.Theme.name.Replace("テーマ_", "") : "テーマなし") + "）", EditorStyles.boldLabel);
                    if(GUILayout.Button("選ぶ", GUILayout.Width(44))) { Selection.activeGameObject = a.gameObject; }
                    if(GUILayout.Button("かけ直す", GUILayout.Width(64))) { RoomThemeAreaEditor.Apply(a, true); }
                }
                AreaTone tone = a.GetComponentInChildren<AreaTone>(true);
                if(tone != null)
                {
                    var so = new SerializedObject(tone);
                    so.Update();
                    EditorGUILayout.PropertyField(so.FindProperty("intensity"), new GUIContent("明るさ", "この部屋の全体の光の明るさ（0＝真っ暗）"));
                    EditorGUILayout.PropertyField(so.FindProperty("color"), new GUIContent("色"));
                    so.ApplyModifiedProperties();
                }
            }
        }

        // ---- 光を置く ----
        EditorGUILayout.Space(8);
        Header("光を置く");
        int nk = GUILayout.SelectionGrid(lightKind, LightKinds, 3);
        if(nk != lightKind) { lightKind = nk; }
        bool wantPlace = GUILayout.Toggle(placingLight, placingLight ? "シーンビューをクリックして置く（もう一度押すとやめる）" : "シーンビューで置く", "Button", GUILayout.Height(24));
        if(wantPlace != placingLight && lightKind >= 0) { placingLight = wantPlace; if(placingLight) { SceneView.duringSceneGui += OnPlaceLight; } else { SceneView.duringSceneGui -= OnPlaceLight; } }
        if(lightKind < 0) { EditorGUILayout.LabelField("光の型を選んでください。", EditorStyles.miniLabel); }
        ScenePresentation sp = null;
        foreach(GameObject r in scene.GetRootGameObjects()) { if(sp == null) { sp = r.GetComponentInChildren<ScenePresentation>(true); } }
        if(sp != null)
        {
            var so = new SerializedObject(sp);
            so.Update();
            EditorGUILayout.PropertyField(so.FindProperty("lightPreset"), new GUIContent("シーン全体の光（既定）", "場所の色味の外で使う光のプリセット"));
            so.ApplyModifiedProperties();
        }

        // ---- 編集中に見る ----
        EditorGUILayout.Space(8);
        Header("編集中に見る（再生しないで）");
        bool tone2 = GUILayout.Toggle(EditPreview.ToneOn, EditPreview.ToneOn ? "見た目を試している：" + EditPreview.ToneLabel : "見た目を試す（シーンビューの真ん中の場所の光をかける）", "Button");
        if(tone2 != EditPreview.ToneOn) { EditPreview.SetTone(tone2); }
        CameraShotPoint shot = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<CameraShotPoint>() : null;
        using(new EditorGUI.DisabledScope(shot == null && !EditPreview.ShotOn))
        {
            string label = EditPreview.ShotOn ? "構図を見るのをやめる" : shot != null ? "ゲームビューを構図「" + shot.name + "」にする" : "構図の目印を選ぶと、ゲームビューをその構図にできます";
            if(GUILayout.Button(label)) { EditPreview.ShowShot(EditPreview.ShotOn ? null : shot); }
        }
        EditorGUILayout.LabelField("仮の見た目です。保存・再生するとき・やめたときに元に戻ります（シーンには残りません）。", EditorStyles.miniLabel);

        // ---- 演出の型と強さ ----
        EditorGUILayout.Space(8);
        Header("演出の型と強さ");
        EventSequence seq = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<EventSequence>() : null;
        if(seq == null) { EditorGUILayout.HelpBox("場面（流れ）を選ぶと、その流れを型にする・型を足す・強さを変えるができます。", MessageType.None); }
        else
        {
            using(new EditorGUILayout.HorizontalScope())
            {
                presetName = EditorGUILayout.TextField(presetName);
                if(GUILayout.Button("流れを型にする", GUILayout.Width(110))) { ShowNotification(new GUIContent(SavePreset(seq, presetName.Trim()))); }
            }
            List<StagingPreset> presets = LoadAll<StagingPreset>(StagingDir);
            foreach(StagingPreset p in presets)
            {
                using(new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(p.name.Replace("演出の型_", "") + "（" + p.lines.Count + "）", EditorStyles.miniLabel);
                    if(GUILayout.Button("開く", GUILayout.Width(40))) { Selection.activeObject = p; }
                    if(GUILayout.Button("流れの最後に足す", GUILayout.Width(110))) { ShowNotification(new GUIContent(InsertPreset(seq, p))); }
                }
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                strength = EditorGUILayout.Slider(new GUIContent("強さ", "1 より大きい＝強め（間が長く・揺れが大きく）、小さい＝控えめ"), strength, 0.5f, 2.0f);
                if(GUILayout.Button("かける", GUILayout.Width(60))) { ShowNotification(new GUIContent(ScaleStrength(seq, strength))); }
            }
            EditorGUILayout.LabelField("秒数（待つ・寄る・止める…）と強さ（揺れ・光の強さ）の項目を、そろえて掛け算します（Undo できる）。", EditorStyles.miniLabel);
        }
    }

    //=====================================================================
    // 場所の雰囲気
    //=====================================================================

    /// <summary> 部屋の形の大きさ（＋まわりの壁 1 マス）に部屋のテーマの範囲を作り（あれば合わせ直し）、テーマをかける </summary>
    public static RoomThemeArea ApplyThemeToRoom(PlanRoom room, RoomTheme theme)
    {
        Scene scene = room.gameObject.scene;
        MapPlan plan = room.GetComponentInParent<MapPlan>();
        Transform root = null;
        foreach(GameObject g in scene.GetRootGameObjects()) { if(g.name == MoodRootName) { root = g.transform; } }
        if(root == null) { var r = new GameObject(MoodRootName); SceneManager.MoveGameObjectToScene(r, scene); Undo.RegisterCreatedObjectUndo(r, "場所の雰囲気"); root = r.transform; }
        string name = "場所の雰囲気：" + room.name;
        Transform t = root.Find(name);
        GameObject go = t != null ? t.gameObject : null;
        if(go == null) { go = new GameObject(name); go.transform.SetParent(root, false); Undo.RegisterCreatedObjectUndo(go, "場所の雰囲気"); }
        var box = go.GetComponent<BoxCollider2D>();
        if(box == null) { box = Undo.AddComponent<BoxCollider2D>(go); }
        RoomThemeArea a = go.GetComponent<RoomThemeArea>();
        if(a == null) { a = Undo.AddComponent<RoomThemeArea>(go); }
        RectInt rr = room.Rect;
        Vector3 o = plan != null && plan.plan != null ? plan.plan.CellToWorld(Vector3Int.zero) : Vector3.zero;
        Undo.RecordObject(go.transform, "場所の雰囲気"); Undo.RecordObject(box, "場所の雰囲気"); Undo.RecordObject(a, "場所の雰囲気");
        go.transform.position = new Vector3(o.x + rr.center.x, o.y + rr.center.y, 0.0f);
        box.isTrigger = true; box.offset = Vector2.zero;
        box.size = new Vector2(rr.width + 2.0f, rr.height + 2.0f);
        a.Theme = theme;
        EditorUtility.SetDirty(a);
        RoomThemeAreaEditor.Apply(a, true);
        EditorSceneManager.MarkSceneDirty(scene);
        return a;
    }

    //=====================================================================
    // 光を置く
    //=====================================================================

    private void OnPlaceLight(SceneView view)
    {
        if(!placingLight || lightKind < 0 || Application.isPlaying) { return; }
        Event e = Event.current;
        int id = GUIUtility.GetControlID(FocusType.Passive);
        if(e.type == EventType.Layout) { HandleUtility.AddDefaultControl(id); }
        Vector2 p = HandleUtility.GUIPointToWorldRay(e.mousePosition).origin;
        Handles.color = new Color(1.0f, 0.85f, 0.4f, 0.9f);
        Handles.DrawWireDisc(p, Vector3.forward, 0.4f);
        Handles.Label((Vector3)p + new Vector3(0.5f, 0.5f, 0.0f), LightKinds[lightKind], EditorStyles.whiteMiniLabel);
        if(e.type == EventType.MouseMove) { view.Repaint(); }
        if(e.type == EventType.MouseDown && e.button == 0 && !e.alt)
        {
            GameObject go = PlaceLight(SceneManager.GetActiveScene(), lightKind, p);
            if(go != null) { Selection.activeGameObject = go; }
            e.Use();
        }
    }

    /// <summary> 光の型を 1 つ置く（レシピ・確かめからも使う） </summary>
    public static GameObject PlaceLight(Scene scene, int kind, Vector2 p)
    {
        Transform root = null;
        foreach(GameObject g in scene.GetRootGameObjects()) { if(g.name == LightRootName) { root = g.transform; } }
        if(root == null) { var r = new GameObject(LightRootName); SceneManager.MoveGameObjectToScene(r, scene); Undo.RegisterCreatedObjectUndo(r, "光を置く"); root = r.transform; }
        var warm = new Color(1.0f, 0.72f, 0.42f, 1.0f);
        var cool = new Color(0.75f, 0.85f, 1.0f, 1.0f);
        GameObject go = null;
        switch(kind)
        {
            case 0: go = PropPlacer.Place(AssetDatabase.LoadAssetAtPath<PropPreset>("Assets/Data/Map/小物/小物_ランタン（置く）.asset"), p, true, true, root); break;
            case 1: go = PropPlacer.Place(AssetDatabase.LoadAssetAtPath<PropPreset>("Assets/Data/Map/小物/小物_ランタン（吊る・揺れる）.asset"), p, true, true, root); break;
            case 2: go = MapLookMenu.CreateLight("ゆらぐ明かり", p, warm, 0.9f, 3.0f, true); break;
            case 3: go = MapLightSpriteMaker.CreatePool("光だまり", p, new Color(1.0f, 0.95f, 0.85f, 1.0f), 0.9f, 3.0f); break;
            case 4: go = MapLightSpriteMaker.CreateWindow("窓の光", p, cool, 0.7f, 1.6f); break;
            default:
                go = MapLightSpriteMaker.CreateWindow("細い光（扉の隙間）", p, warm, 0.8f, 1.0f);
                if(go != null) { go.transform.localScale = new Vector3(0.35f, 1.2f, 1.0f); }
                break;
        }
        if(go == null) { return null; }
        if(kind >= 2) { Undo.RegisterCreatedObjectUndo(go, "光を置く"); go.transform.SetParent(root, true); }
        EditorSceneManager.MarkSceneDirty(scene);
        return go;
    }

    //=====================================================================
    // 演出の型・強さ
    //=====================================================================

    public static string SavePreset(EventSequence seq, string name)
    {
        if(string.IsNullOrEmpty(name)) { return "型の名前を入れてください"; }
        if(!AssetDatabase.IsValidFolder(StagingDir)) { AssetDatabase.CreateFolder("Assets/Data/Map", "演出の型"); }
        string path = StagingDir + "/演出の型_" + name + ".asset";
        var p = AssetDatabase.LoadAssetAtPath<StagingPreset>(path);
        if(p == null) { p = ScriptableObject.CreateInstance<StagingPreset>(); AssetDatabase.CreateAsset(p, path); }
        p.lines.Clear();
        foreach(EventAction a in seq.GetActions()) { if(a != null) { p.lines.Add(ScriptStage.CommandLine(a)); } }
        EditorUtility.SetDirty(p);
        AssetDatabase.SaveAssets();
        return "型「" + name + "」に " + p.lines.Count + " 個の部品を覚えました";
    }

    public static string InsertPreset(EventSequence seq, StagingPreset p)
    {
        var log = new StringBuilder();
        int before = seq.GetComponents<EventAction>().Length;
        foreach(string line in p.lines) { ScriptStage.AddFromLine(seq.gameObject, line, seq.gameObject.scene, log); }
        int added = seq.GetComponents<EventAction>().Length - before;
        EditorSceneManager.MarkSceneDirty(seq.gameObject.scene);
        return "部品を " + added + " 個足しました" + (log.Length > 0 ? "（⚠ " + log.ToString().Replace("\n", " ") + "）" : "");
    }

    private static readonly string[] StrengthWords = { "second", "duration", "hold", "wait", "fade", "move", "strength", "intensity", "amount", "power", "magnitude", "shake", "amplitude" };

    /// <summary> 流れの部品の秒数と強さの項目を、そろえて掛け算する。変えた項目の数を返す </summary>
    public static string ScaleStrength(EventSequence seq, float factor)
    {
        int n = 0;
        foreach(EventAction a in seq.GetActions())
        {
            if(a == null) { continue; }
            var so = new SerializedObject(a);
            SerializedProperty p = so.GetIterator();
            while(p.NextVisible(true))
            {
                if(p.propertyType != SerializedPropertyType.Float) { continue; }
                string nm = p.name.ToLowerInvariant();
                bool hit = nm == "time";
                foreach(string w in StrengthWords) { if(nm.Contains(w)) { hit = true; break; } }
                if(!hit || p.floatValue == 0.0f) { continue; }
                p.floatValue *= factor;
                n++;
            }
            if(so.hasModifiedProperties) { Undo.RecordObject(a, "演出の強さ"); so.ApplyModifiedProperties(); }
        }
        return "秒数・強さの項目 " + n + " 個に ×" + factor.ToString("0.##") + " をかけました（Undo できる）";
    }
}
