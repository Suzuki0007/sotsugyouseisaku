/*********************************************************************/
// * \file   MapchipSceneBuilder.cs
// * \brief  マップチップのシーンの型：T字通路（Stage1_4）をコピーし、マップの絵と中身を外して、塔の中の設計図・Pixel Perfect のカメラ・部屋の型・演出の既定・BGM をそろえる
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// マップチップのシーンの型（塔の中の新しいシーンを 1 回でそろえる）
/// </summary>
///
/// ・Tools > マップ > マップチップのシーンを作る（または レシピから MapchipSceneBuilder.Create）
/// ・できる物：Grid と設計図（塔の中・壁の素材「塔の中」）／マップの範囲（見えない絵）／部屋の型（歩ける範囲＝設計図から・カメラの範囲・出現位置）／
///   Pixel Perfect のカメラ（64px・920×690）／シーンの演出の既定（見下ろす・塔の外壁）／BGM（塔の探索＋調律のエフェクト）／Build Settings に追加
/// ・プレイヤー・会話・セーブ・メニューなどゲームに要る物は、コピー元の T字通路から引き継ぐ
/// ・何度作り直しても同じ（同じ名前のシーンがあれば中身だけ作り直す。設計図のマスは消さない）
public static class MapchipSceneBuilder
{
    public const string SourceScene = "Assets/Scenes/Stage1_4.unity";

    /// <summary> 作った物の参照（レシピで続きを組むため） </summary>
    public class Result
    {
        public Scene scene;
        public GameObject room;
        public MapPlan plan;
        public SpriteRenderer bounds;
        public Transform spawn;
        public ScenePresentation presentation;
        public SceneBgm bgm;
        public string log = "";
    }

    [MenuItem("Tools/マップ/マップチップのシーンを作る（塔の中）", false, 40)]
    private static void Menu()
    {
        string path = EditorUtility.SaveFilePanelInProject("マップチップのシーンを作る", "Stage_New", "unity", "作るシーンの名前（Assets/Scenes/ の中）", "Assets/Scenes");
        if(string.IsNullOrEmpty(path)) { return; }
        string id = System.IO.Path.GetFileNameWithoutExtension(path);
        Result r = Create(path, id, id, 30, 20);
        Debug.Log("[マップチップのシーン] " + r.log);
    }

    /// <summary>
    /// シーンを作る（なければ T字通路をコピー）。roomId＝部屋の ID（出現位置は「&lt;ID&gt;_Entrance」）、displayName＝場所の名前、w・h＝マップの大きさ（マス）
    /// </summary>
    public static Result Create(string scenePath, string roomId, string displayName, int w, int h)
    {
        var r = new Result();
        var log = new System.Text.StringBuilder();
        Scene cur = EditorSceneManager.GetActiveScene();
        if(cur.isDirty) { throw new System.Exception("開いているシーンに保存していない変更があります: " + cur.path); }
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
        {
            if(!AssetDatabase.CopyAsset(SourceScene, scenePath)) { throw new System.Exception("コピーできません: " + scenePath); }
            log.Append("copied from Stage1_4; ");
        }
        Scene scene = cur.path == scenePath ? cur : EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        SceneManager.SetActiveScene(scene);
        r.scene = scene;

        // コピー元の物・前に作った物を外す（プレイヤー・会話・システムは残す）
        string roomName = displayName + "（" + roomId + "）";
        foreach(GameObject g in scene.GetRootGameObjects())
        {
            if(g.name == "T字通路（Stage1_4）" || g.name == "Grid" || g.name == "MapEntity" || g.name == roomName || g.name == "シーンの演出の既定")
            {
                Object.DestroyImmediate(g);
            }
        }
        // 設計図は残す（塗ったマスを消さない）。なければ作る
        MapPlan plan = null;
        string gridName = "Grid（" + displayName + "）";
        foreach(GameObject g in scene.GetRootGameObjects()) { if(g.name == gridName) { plan = g.GetComponent<MapPlan>(); } }
        if(plan == null)
        {
            plan = MapPlanMenu.Create(gridName, Vector3.zero, false, false);
            SceneManager.MoveGameObjectToScene(plan.gameObject, scene);
            plan.placeKind = MapPlan.PlaceKind.Tower;
            plan.wallStyle = AssetDatabase.LoadAssetAtPath<WallStyle>("Assets/Data/Map/壁の素材_塔の中.asset");
            plan.edgeRims = MapPlan.EdgeSides.None;
            log.Append("new map plan; ");
        }
        r.plan = plan;

        // マップの範囲（見えない絵）と部屋の型
        Material lit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
        var tmp = new GameObject("tmp");
        SceneManager.MoveGameObjectToScene(tmp, scene);
        var boundsGo = new GameObject("マップの範囲（見えない絵。" + w + "×" + h + " マス）");
        boundsGo.transform.SetParent(tmp.transform, false);
        boundsGo.transform.position = new Vector3(w / 2f, h / 2f, 0f);
        var sr = boundsGo.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/Mapchip/Suna.1.png");
        sr.color = new Color(1f, 1f, 1f, 0f); sr.sortingOrder = -100; sr.sharedMaterial = lit;
        boundsGo.transform.localScale = new Vector3(w / sr.sprite.bounds.size.x, h / sr.sprite.bounds.size.y, 1f);
        boundsGo.AddComponent<MapBounds>();
        GameObject room = RoomMenu.Build(RoomKind.Normal, sr, roomId);
        room.name = roomName;
        SceneManager.MoveGameObjectToScene(room, scene);
        boundsGo.transform.SetParent(room.transform, true);
        boundsGo.transform.SetSiblingIndex(0);
        Object.DestroyImmediate(tmp);
        { var so = new SerializedObject(room.GetComponent<Room>()); var p = so.FindProperty("displayName"); if(p != null) { p.stringValue = displayName; so.ApplyModifiedPropertiesWithoutUndo(); } }
        r.room = room; r.bounds = sr;

        // 歩ける範囲：部屋の型の WalkArea を設計図に渡す（仮の四角は消す。形は設計図が作る）
        WalkArea walk = room.GetComponentInChildren<WalkArea>(true);
        var kill = new List<GameObject>();
        foreach(Transform c in walk.transform) { kill.Add(c.gameObject); }
        foreach(GameObject k in kill) { Object.DestroyImmediate(k); }
        plan.walkArea = walk;
        EditorUtility.SetDirty(plan);

        // カメラの範囲＝マップ全体
        Transform camArea = room.transform.Find("カメラの範囲");
        camArea.position = new Vector3(w / 2f, h / 2f, 0f);
        camArea.GetComponent<BoxCollider2D>().size = new Vector2(w, h);
        // 出現位置（あとでレシピが動かす）と直接再生の位置
        Transform spawn = null;
        foreach(PlayerSpawnPoint sp in room.GetComponentsInChildren<PlayerSpawnPoint>(true)) { spawn = sp.transform; }
        r.spawn = spawn;
        // 着いたときのイベント（部屋の型が作る・非表示）はそのまま（レシピで使う）

        // シーンの参照：マップの範囲＝見えない絵、Tilemap＝床
        PlayerSceneContext ctx = Object.FindAnyObjectByType<PlayerSceneContext>();
        if(ctx != null)
        {
            var so = new SerializedObject(ctx);
            so.FindProperty("mapBounds").objectReferenceValue = boundsGo.GetComponent<MapBounds>();
            so.FindProperty("playerLimitTilemap").objectReferenceValue = plan.floorLayer;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // カメラ：Pixel Perfect（Test_Mapchip と同じ）
        Camera cam = Camera.main;
        if(cam != null)
        {
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            var ppc = cam.GetComponent<UnityEngine.Rendering.Universal.PixelPerfectCamera>();
            if(ppc == null) { ppc = cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.PixelPerfectCamera>(); }
            ppc.assetsPPU = 64;
            ppc.refResolutionX = 920;
            ppc.refResolutionY = 690;
            ppc.cropFrame = UnityEngine.Rendering.Universal.PixelPerfectCamera.CropFrame.StretchFill;
            ppc.gridSnapping = UnityEngine.Rendering.Universal.PixelPerfectCamera.GridSnapping.PixelSnapping;
        }

        // シーンの演出の既定（塔の中＝見下ろす・外壁を下へ。外は黒）
        var presGo = new GameObject("シーンの演出の既定");
        SceneManager.MoveGameObjectToScene(presGo, scene);
        ScenePresentation pres = presGo.AddComponent<ScenePresentation>();
        {
            var so = new SerializedObject(pres);
            so.FindProperty("sky").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SkyPreset>("Assets/Resources/Presentation/Sky/Sky_黒.asset");
            so.FindProperty("skyView").enumValueIndex = (int)SkyViewMode.LookDown;
            so.FindProperty("towerWall").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        r.presentation = pres;

        // BGM：塔の探索の曲（コピー元のまま）＋調律のエフェクト
        SceneBgm bgm = Object.FindAnyObjectByType<SceneBgm>();
        if(bgm != null)
        {
            var so = new SerializedObject(bgm);
            so.FindProperty("effectProfile").objectReferenceValue = AssetDatabase.LoadAssetAtPath<BgmEffectProfile>("Assets/Data/Audio/Bgm_調律（ずれ → そろう）.asset");
            so.FindProperty("rules").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        r.bgm = bgm;

        // Build Settings に足す
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if(!scenes.Exists(s => s.path == scenePath)) { scenes.Add(new EditorBuildSettingsScene(scenePath, true)); EditorBuildSettings.scenes = scenes.ToArray(); log.Append("added to build settings; "); }

        log.Append("room=").Append(roomName).Append(" size=").Append(w).Append("x").Append(h);
        r.log = log.ToString();
        return r;
    }

    /// <summary> 設計図を作り直してシーンを保存する（レシピの最後に） </summary>
    public static string BuildAndSave(Result r)
    {
        string s = MapPlanBuilder.BuildAll(r.plan, false);
        EditorSceneManager.MarkSceneDirty(r.scene);
        EditorSceneManager.SaveScene(r.scene);
        return s;
    }
}
