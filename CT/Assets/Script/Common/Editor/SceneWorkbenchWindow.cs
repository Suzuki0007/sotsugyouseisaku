/*********************************************************************/
// * \file   SceneWorkbenchWindow.cs
// * \brief  シーンの作業台：部屋を作る・形を変える・出口をつなぐ・フラグを作るを 1 つの窓で（段階 1。ほかのタブは次の段階）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// シーンの作業台（プランナーが 1 人でシーンを作る窓。Tools > シーンの作業台）
/// </summary>
///
/// ・部屋：新しい部屋のシーンを作る／部屋の形を足す・選ぶ・大きさの注意
/// ・出口：部屋の辺に出口を作る／向こうのシーンとつなぐ（戻りの出口と出現位置も作って ID をそろえる）
/// ・フラグ：Flag_&lt;シーン&gt;_&lt;名前&gt; を作る／このシーンで立てる所・見る所
/// ・計画：Docs/プランナーがシーンを作る道具のプラン.md（塗る・場面・台本・演出・試すは次の段階）
public partial class SceneWorkbenchWindow : EditorWindow
{
    private static readonly string[] Tabs = { "部屋", "出口", "フラグ", "塗る", "場面", "台本", "演出", "試す", "地図", "素材" };
    private static readonly string[] Later = { "", "", "", "", "", "",
                                               "", "", "", "" };
    private int tab;
    private Vector2 scroll;

    // 部屋
    private string newScene = "Stage_New";
    private string newName = "新しい部屋";
    private int newPreset = 1;
    private PlanRoom.Side newSide = PlanRoom.Side.East;
    private int newCorridor = 4;
    private int addPreset = 3;
    private PlanRoom.Side addSide = PlanRoom.Side.East;

    // 出口
    private PlanRoom.Side exitSide = PlanRoom.Side.East;
    private string exitId = "East";

    // フラグ
    private string flagName = "";
    private string flagMemo = "";
    private bool flagSaved = true;
    private List<FlagQuickTools.Use> flagUses;
    private readonly HashSet<GameFlag> flagOpen = new HashSet<GameFlag>();

    [MenuItem("Tools/シーンの作業台", false, 0)]
    public static void Open()
    {
        var w = GetWindow<SceneWorkbenchWindow>("シーンの作業台");
        w.minSize = new Vector2(360f, 300f);
    }

    private void OnEnable()
    {
        EditorSceneManager.activeSceneChangedInEditMode += OnSceneChanged;
        Selection.selectionChanged += Repaint;
    }

    private void OnDisable()
    {
        EditorSceneManager.activeSceneChangedInEditMode -= OnSceneChanged;
        StopPaint();
        if(placingLight) { placingLight = false; SceneView.duringSceneGui -= OnPlaceLight; }
        Selection.selectionChanged -= Repaint;
    }

    private void OnSceneChanged(Scene a, Scene b) { flagUses = null; Repaint(); }

    private void OnGUI()
    {
        tab = GUILayout.SelectionGrid(tab, Tabs, 5);
        EditorGUILayout.Space(4);
        Scene scene = SceneManager.GetActiveScene();
        EditorGUILayout.LabelField("シーン：" + (string.IsNullOrEmpty(scene.path) ? "（保存していない）" : scene.name) + (scene.isDirty ? "  ＊保存していない変更あり" : ""), EditorStyles.miniLabel);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        if(Application.isPlaying) { EditorGUILayout.HelpBox("再生中は作れません（止めてから）。", MessageType.Info); }
        using(new EditorGUI.DisabledScope(Application.isPlaying && tab != 7 && tab != 8))
        {
            switch(tab)
            {
                case 0: RoomTab(scene); break;
                case 1: ExitTab(scene); break;
                case 2: FlagTab(scene); break;
                case 3: PaintTab(scene); break;
                case 4: MomentTab(scene); break;
                case 5: ScriptTab(scene); break;
                case 6: StageTab(scene); break;
                case 7: TrialTab(scene); break;
                case 8: MapTab(scene); break;
                case 9: AssetTab(scene); break;
                default: EditorGUILayout.HelpBox("このタブは " + Later[tab] + " で作ります。", MessageType.Info); break;
            }
        }
        EditorGUILayout.EndScrollView();
    }

    //=====================================================================
    // 部屋
    //=====================================================================

    private void RoomTab(Scene scene)
    {
        MapPlan plan = PlanRoomTools.FindPlan(scene);

        Header("新しい部屋のシーンを作る");
        EditorGUILayout.HelpBox("塔の中のマップチップのシーンを作ります（T字通路をコピー → 設計図・カメラ・演出の既定・BGM・Build Settings）。部屋 1 つと、出口までの通路ができます。", MessageType.None);
        newScene = EditorGUILayout.TextField(new GUIContent("シーンの名前", "Assets/Scenes/<名前>.unity。部屋の ID にもなる"), newScene);
        newName = EditorGUILayout.TextField(new GUIContent("場所の名前", "画面に出る場所の名前"), newName);
        newPreset = EditorGUILayout.Popup("大きさ", newPreset, PresetNames(false));
        newSide = (PlanRoom.Side)EnumPopup("出口の向き", newSide);
        newCorridor = EditorGUILayout.IntSlider(new GUIContent("出口までの通路（マス）", "0 なら部屋の辺に直接出口。つなぎの通路は 3〜6 マス"), newCorridor, 0, 6);
        if(GUILayout.Button("作って保存する"))
        {
            string path = "Assets/Scenes/" + newScene.Trim() + ".unity";
            if(scene.isDirty) { EditorUtility.DisplayDialog("シーンの作業台", "開いているシーンに保存していない変更があります。先に保存してください。", "OK"); }
            else if(AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null && !EditorUtility.DisplayDialog("シーンの作業台", path + " はもうあります。中身を作り直しますか？（部屋の形と塗ったマスも作り直します）", "作り直す", "やめる")) { }
            else
            {
                try
                {
                    PlanRoom r = PlanRoomTools.CreateRoomScene(path, newScene.Trim(), newName.Trim(), newPreset, newSide, newCorridor, true);
                    Selection.activeGameObject = r.gameObject;
                    SceneView.FrameLastActiveSceneView();
                }
                catch(System.Exception e) { EditorUtility.DisplayDialog("シーンの作業台", "作れませんでした：" + e.Message, "OK"); }
            }
        }

        EditorGUILayout.Space(8);
        Header("このシーンの部屋の形");
        if(plan == null) { EditorGUILayout.HelpBox("このシーンにはマップの土台（設計図）がありません。上で新しいシーンを作るか、Hierarchy 右クリック > マップの見た目 > マップの土台を作る。", MessageType.Info); return; }

        List<PlanRoom> rooms = PlanRoomTools.Rooms(plan);
        if(rooms.Count == 0) { EditorGUILayout.HelpBox("部屋の形がありません（手で塗った設計図はそのまま使えます）。下の「部屋を足す」で足すと、引っぱって形を変えられます。", MessageType.None); }
        PlanRoom selected = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<PlanRoom>() : null;
        foreach(PlanRoom r in rooms)
        {
            using(new EditorGUILayout.HorizontalScope())
            {
                string warn = r.SizeWarning();
                var style = new GUIStyle(r == selected ? EditorStyles.boldLabel : EditorStyles.label);
                GUILayout.Label((warn != "" ? "⚠ " : "") + r.name + "（" + KindName(r.RoomKind) + " " + r.Size.x + "×" + r.Size.y + "）", style);
                if(GUILayout.Button("選ぶ", GUILayout.Width(48))) { Selection.activeGameObject = r.gameObject; SceneView.lastActiveSceneView?.Frame(new Bounds(plan.plan.CellToWorld(new Vector3Int(r.Rect.x + r.Size.x / 2, r.Rect.y + r.Size.y / 2, 0)), new Vector3(16f, 12f, 1f)), false); }
            }
            string w = r.SizeWarning();
            if(w != "") { EditorGUILayout.HelpBox(w, MessageType.Warning); }
        }

        EditorGUILayout.Space(4);
        addPreset = EditorGUILayout.Popup("足す物", addPreset, PresetNames(false));
        if(selected != null)
        {
            addSide = (PlanRoom.Side)EnumPopup("「" + selected.name + "」の", addSide);
            if(GUILayout.Button("選んだ部屋の" + SideName(addSide) + "にくっつけて足す"))
            {
                var p = PlanRoomTools.Presets[addPreset];
                PlanRoom r = PlanRoomTools.AddNextTo(selected, addSide, p.kind == PlanRoom.Kind.Corridor ? "通路" : "部屋", p.kind, p.size, true);
                PlanRoomTools.Rebuild(plan, true);
                Selection.activeGameObject = r.gameObject;
            }
        }
        else
        {
            EditorGUILayout.HelpBox("部屋の形を選ぶと、その横にくっつけて足せます（くっついた辺は壁ができず、つながります）。", MessageType.None);
            if(GUILayout.Button("シーンビューの真ん中に足す"))
            {
                var p = PlanRoomTools.Presets[addPreset];
                Vector3 c = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
                Vector3Int cell = plan.plan.WorldToCell(c);
                PlanRoom r = PlanRoomTools.AddRoom(plan, p.kind == PlanRoom.Kind.Corridor ? "通路" : "部屋", p.kind, new Vector2Int(cell.x - p.size.x / 2, cell.y - p.size.y / 2), p.size, true);
                PlanRoomTools.Rebuild(plan, true);
                Selection.activeGameObject = r.gameObject;
            }
        }
        if(GUILayout.Button("歩ける範囲・影・マップの範囲まで作り直す")) { ShowNotification(new GUIContent(PlanRoomTools.Rebuild(plan, true))); }
    }

    //=====================================================================
    // 出口
    //=====================================================================

    private void ExitTab(Scene scene)
    {
        Header("このシーンの出口");
        List<ExitLink> exits = PlanRoomTools.Exits(scene);
        List<string> sceneNames = SceneLookup.BuildSceneNames();
        if(exits.Count == 0) { EditorGUILayout.HelpBox("出口の印はまだありません。", MessageType.None); }
        foreach(ExitLink e in exits)
        {
            using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                string to = string.IsNullOrEmpty(e.TargetScene) ? "行き先なし" : e.TargetScene + " / " + (string.IsNullOrEmpty(e.TargetSpawnId) ? "出現位置なし" : e.TargetSpawnId);
                bool ok = !string.IsNullOrEmpty(e.TargetScene) && !string.IsNullOrEmpty(e.TargetSpawnId) && SpawnExists(e.TargetScene, e.TargetSpawnId);
                GUILayout.Label((ok ? "✓ " : "⚠ ") + "出口 " + e.ExitId + " → " + to, EditorStyles.boldLabel);
                GUILayout.Label("戻ってきたときの出現位置：" + (e.Arrival != null ? e.Arrival.SpawnPointId : "なし"), EditorStyles.miniLabel);
                using(new EditorGUILayout.HorizontalScope())
                {
                    if(GUILayout.Button("選ぶ")) { Selection.activeGameObject = e.gameObject; SceneView.lastActiveSceneView?.FrameSelected(); }
                    if(GUILayout.Button("行き先を部品にそろえる")) { PlanRoomTools.SyncExit(e); EditorSceneManager.MarkSceneDirty(scene); }
                }
                int idx = Mathf.Max(0, sceneNames.IndexOf(e.TargetScene));
                using(new EditorGUILayout.HorizontalScope())
                {
                    int ni = EditorGUILayout.Popup("つなぐ相手", idx, sceneNames.ToArray());
                    if(GUILayout.Button("つなぐ", GUILayout.Width(60)) && sceneNames.Count > 0)
                    {
                        string other = sceneNames[ni];
                        string path = SceneLookup.FindScenePath(other);
                        if(other == scene.name) { EditorUtility.DisplayDialog("シーンの作業台", "同じシーンにはつなげません。", "OK"); }
                        else if(EditorUtility.DisplayDialog("シーンの作業台", other + " を開いて、戻りの出口と出現位置を作り（あればつなぎ）、" + other + " を保存します。よろしいですか？", "つなぐ", "やめる"))
                        {
                            string log = PlanRoomTools.LinkBothWays(e, path, true);
                            EditorSceneManager.MarkSceneDirty(scene);
                            EditorUtility.DisplayDialog("シーンの作業台", log + "\nこのシーンも保存してください。", "OK");
                        }
                    }
                }
            }
        }

        EditorGUILayout.Space(8);
        Header("出口を作る");
        PlanRoom selected = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<PlanRoom>() : null;
        if(selected == null) { EditorGUILayout.HelpBox("部屋の形（部屋・通路）を選ぶと、その辺に扉と出口を作れます。", MessageType.None); }
        else
        {
            exitSide = (PlanRoom.Side)EnumPopup("「" + selected.name + "」の", exitSide);
            exitId = EditorGUILayout.TextField(new GUIContent("出口の ID", "このシーンの中で重ならない名前（East・ToHall など）"), exitId);
            bool dup = exits.Exists(x => x.ExitId == exitId);
            if(dup) { EditorGUILayout.HelpBox("同じ ID の出口があります。", MessageType.Warning); }
            using(new EditorGUI.DisabledScope(dup || string.IsNullOrWhiteSpace(exitId)))
            {
                if(GUILayout.Button(SideName(exitSide) + "の辺に扉と出口を作る"))
                {
                    ExitLink l = PlanRoomTools.CreateExit(selected, exitSide, exitId.Trim(), "", "", true);
                    PlanRoomTools.Rebuild(selected.GetComponentInParent<MapPlan>(), true);
                    Selection.activeGameObject = l.gameObject;
                }
            }
        }

        // 印のない出口（前の作り方。読むだけ）
        var olds = new List<SceneChangeEventAction>();
        foreach(GameObject root in scene.GetRootGameObjects()) { olds.AddRange(root.GetComponentsInChildren<SceneChangeEventAction>(true)); }
        olds.RemoveAll(a => a.GetComponent<ExitLink>() != null);
        if(olds.Count > 0)
        {
            EditorGUILayout.Space(8);
            Header("前の作り方の出口（部品「シーンを移る」）");
            foreach(SceneChangeEventAction a in olds)
            {
                var so = new SerializedObject(a);
                using(new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(a.name + " → " + so.FindProperty("sceneName").stringValue + " / " + so.FindProperty("spawnPointId").stringValue, EditorStyles.miniLabel);
                    if(GUILayout.Button("選ぶ", GUILayout.Width(48))) { Selection.activeGameObject = a.gameObject; }
                }
            }
        }
    }

    private static bool SpawnExists(string sceneName, string id)
    {
        string path = SceneLookup.FindScenePath(sceneName);
        if(string.IsNullOrEmpty(path)) { return false; }
        Scene open = SceneManager.GetSceneByPath(path);
        if(open.IsValid() && open.isLoaded)
        {
            foreach(GameObject g in open.GetRootGameObjects()) { foreach(PlayerSpawnPoint sp in g.GetComponentsInChildren<PlayerSpawnPoint>(true)) { if(sp.SpawnPointId == id) { return true; } } }
            return false;
        }
        return SceneLookup.SpawnPointIds(path).Contains(id);
    }

    //=====================================================================
    // フラグ
    //=====================================================================

    private void FlagTab(Scene scene)
    {
        Header("フラグを作る");
        string prefix = FlagQuickTools.Prefix(scene);
        string np = EditorGUILayout.TextField(new GUIContent("頭（このシーン）", "Flag_<頭>_<名前> の頭。シーンごとに覚える（例：止まった歌の部屋＝4W）"), prefix);
        if(np != prefix) { FlagQuickTools.SetPrefix(scene, np); prefix = np; }
        flagName = EditorGUILayout.TextField("名前", flagName);
        flagMemo = EditorGUILayout.TextField(new GUIContent("メモ", "どこで立つか・何に使うか"), flagMemo);
        flagSaved = EditorGUILayout.Toggle(new GUIContent("セーブする", "オフ＝ゲームを起動し直すと OFF に戻る（一時的な物）"), flagSaved);
        using(new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(flagName)))
        {
            if(GUILayout.Button("作る：Flag_" + (prefix == "" ? "" : prefix + "_") + flagName))
            {
                GameFlag f = FlagQuickTools.Create(prefix, flagName, flagMemo, flagSaved);
                EditorGUIUtility.PingObject(f);
                flagName = ""; flagMemo = "";
            }
        }
        EditorGUILayout.HelpBox("Inspector のフラグの欄が空のときは、横の「＋」でもその場で作って入れられます。", MessageType.None);

        EditorGUILayout.Space(8);
        using(new EditorGUILayout.HorizontalScope())
        {
            Header("このシーンで使うフラグ");
            if(GUILayout.Button("調べ直す", GUILayout.Width(72))) { flagUses = null; }
        }
        if(flagUses == null) { flagUses = FlagQuickTools.Collect(scene); }
        if(flagUses.Count == 0) { EditorGUILayout.HelpBox("このシーンではフラグを使っていません。", MessageType.None); }
        foreach(FlagQuickTools.Use u in flagUses)
        {
            if(u.flag == null) { continue; }
            bool open = flagOpen.Contains(u.flag);
            using(new EditorGUILayout.HorizontalScope())
            {
                bool no = EditorGUILayout.Foldout(open, u.flag.name + "　立てる " + u.sets.Count + "・見る " + u.reads.Count + (u.sets.Count == 0 ? "（このシーンでは立てない）" : ""), true);
                if(no != open) { if(no) { flagOpen.Add(u.flag); } else { flagOpen.Remove(u.flag); } }
                if(GUILayout.Button("フラグ", GUILayout.Width(52))) { EditorGUIUtility.PingObject(u.flag); Selection.activeObject = u.flag; }
            }
            if(!open) { continue; }
            EditorGUI.indentLevel++;
            foreach(Component c in u.sets) { UseRow("立てる", c); }
            foreach(Component c in u.reads) { UseRow("見る", c); }
            EditorGUI.indentLevel--;
        }
    }

    private static void UseRow(string kind, Component c)
    {
        if(c == null) { return; }
        using(new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField(kind + "：" + Path(c.transform) + "（" + c.GetType().Name + "）", EditorStyles.miniLabel);
            if(GUILayout.Button("選ぶ", GUILayout.Width(48))) { Selection.activeGameObject = c.gameObject; EditorGUIUtility.PingObject(c.gameObject); }
        }
    }

    private static string Path(Transform t)
    {
        string s = t.name;
        while(t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    //=====================================================================
    // 小物
    //=====================================================================

    private static void Header(string text) { EditorGUILayout.LabelField(text, EditorStyles.boldLabel); }

    private static string[] PresetNames(bool unused)
    {
        var a = new string[PlanRoomTools.Presets.Length];
        for(int i = 0; i < a.Length; i++) { a[i] = PlanRoomTools.Presets[i].name; }
        return a;
    }

    private static System.Enum EnumPopup(string label, System.Enum value) => EditorGUILayout.EnumPopup(label, value);

    private static string KindName(PlanRoom.Kind k) => k == PlanRoom.Kind.Room ? "部屋" : k == PlanRoom.Kind.Corridor ? "通路" : "見せ場";

    private static string SideName(PlanRoom.Side s) => s == PlanRoom.Side.East ? "東" : s == PlanRoom.Side.West ? "西" : s == PlanRoom.Side.North ? "北" : "南";
}
