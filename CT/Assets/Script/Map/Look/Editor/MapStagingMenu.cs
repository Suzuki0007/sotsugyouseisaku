/*********************************************************************/
// * \file   MapStagingMenu.cs
// * \brief  マップ演出の型：Hierarchy 右クリック > 演出 > マップ演出の型 > … で、部品を並べたイベント（EventSequence）と構図の目印をまとめて作る
// *
// * \author uh
/*********************************************************************/

using UnityEditor;
using UnityEngine;

/// <summary>
/// マップ演出の型（道が現れる・壁が壊れる・機関が動き出す・見上げる・光が変わる・ショック・寂しさ・回想）
/// </summary>
///
/// ・部品の並びと秒数は、調べた作品の見せ方から決めた「よくある形」。値を変えるだけで使える
/// ・空の欄（動く物・壊れる物・光のセット・1 枚絵）は ⚠ が出るので、シーンの物を入れる
/// ・きっかけ（調べる・範囲に入る・仕掛けを満たす）は別に付ける（仕掛けの「条件で動く物」の「満たしたときのイベント」にこの物を入れる、など）
public static class MapStagingMenu
{
    /// <summary> 型（番号はメニューの順） </summary>
    public enum Kind
    {
        Reveal = 0,     // 道が現れる
        Break = 1,      // 壁が壊れる
        Engine = 2,     // 機関が動き出す
        LookUp = 3,     // 見上げる
        LightShift = 4, // 光が変わる
        Shock = 5,      // ショック
        Lonely = 6,     // 寂しさ
        MemoryIn = 7,   // 回想に入る
        MemoryOut = 8,  // 回想から戻る
        Tune = 9,       // 調律がそろう
        Vista = 10,     // 見晴らし（狭い通路 → 開ける）
    }

    public static string NameOf(Kind k)
    {
        switch(k)
        {
            case Kind.Reveal:     return "道が現れる";
            case Kind.Break:      return "壁が壊れる";
            case Kind.Engine:     return "機関が動き出す";
            case Kind.LookUp:     return "見上げる";
            case Kind.LightShift: return "光が変わる";
            case Kind.Shock:      return "ショック";
            case Kind.Lonely:     return "寂しさ";
            case Kind.MemoryIn:   return "回想に入る";
            case Kind.Tune:       return "調律がそろう";
            case Kind.Vista:      return "見晴らし";
            default:              return "回想から戻る";
        }
    }

    private const string Root = "GameObject/演出/マップ演出の型/";

    [MenuItem(Root + "道が現れる（構図 → 動く物 → 戻す）", false, 60)] private static void M0(MenuCommand c) { Menu(c, Kind.Reveal); }
    [MenuItem(Root + "壁が壊れる（前ぶれ → 割れる → 静けさ）", false, 61)] private static void M1(MenuCommand c) { Menu(c, Kind.Break); }
    [MenuItem(Root + "機関が動き出す（管の光 → 揺れ → 動き出す所を見せる）", false, 62)] private static void M2(MenuCommand c) { Menu(c, Kind.Engine); }
    [MenuItem(Root + "見上げる（ゆっくり上へ・範囲の外まで）", false, 63)] private static void M3(MenuCommand c) { Menu(c, Kind.LookUp); }
    [MenuItem(Root + "光が変わる（ちらつき → 別の光）", false, 64)] private static void M4(MenuCommand c) { Menu(c, Kind.LightShift); }
    [MenuItem(Root + "ショック（止まる → 白い光 → 寄る → 無音 → 1 枚絵）", false, 65)] private static void M5(MenuCommand c) { Menu(c, Kind.Shock); }
    [MenuItem(Root + "寂しさ（ゆっくり引く → 色が薄れる → 雪 → 1 枚絵）", false, 66)] private static void M6(MenuCommand c) { Menu(c, Kind.Lonely); }
    [MenuItem(Root + "回想に入る（色が抜ける・白い空間）", false, 67)] private static void M7(MenuCommand c) { Menu(c, Kind.MemoryIn); }
    [MenuItem(Root + "回想から戻る", false, 68)] private static void M8(MenuCommand c) { Menu(c, Kind.MemoryOut); }
    [MenuItem(Root + "調律がそろう（無音 → 色が戻る → そろった曲）", false, 69)] private static void M9(MenuCommand c) { Menu(c, Kind.Tune); }
    [MenuItem(Root + "見晴らし（狭い通路を抜けると 1 度だけゆっくり引く）", false, 70)] private static void M10(MenuCommand c) { Menu(c, Kind.Vista); }

    // ---- 部品をまとめて付けるメニュー ----

    [MenuItem("GameObject/マップの見た目/動く物（選んだ物を動かせるようにする）", false, 52)]
    private static void AddMover(MenuCommand cmd)
    {
        if(!(cmd.context is GameObject go)) { Debug.LogWarning("動く物：動かしたい物を選んでから右クリックしてください"); return; }
        if(go.GetComponent<MapMover>() == null) { Undo.AddComponent<MapMover>(go); }
        Selection.activeGameObject = go;
    }

    [MenuItem("GameObject/マップの見た目/壊れる物（壊れる前・後をまとめる親）", false, 53)]
    private static void AddBreak(MenuCommand cmd)
    {
        Vector3 pos = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
        var go = new GameObject("壊れる物");
        go.transform.position = new Vector3(pos.x, pos.y, 0.0f);
        Undo.RegisterCreatedObjectUndo(go, "壊れる物");
        if(cmd.context is GameObject parent) { go.transform.SetParent(parent.transform, true); }
        var before = new GameObject("壊れる前"); before.transform.SetParent(go.transform, false);
        var after = new GameObject("壊れた後"); after.transform.SetParent(go.transform, false); after.SetActive(false);
        var b = go.AddComponent<MapBreak>();
        b.EditorSet("", new[] { before }, new[] { after }, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/Mapchip/Kabe.1.png"), 1.2f);
        Selection.activeGameObject = go;
    }

    [MenuItem("GameObject/カメラ/構図の目印", false, 40)]
    private static void AddShotPoint(MenuCommand cmd)
    {
        Vector3 pos = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
        var go = new GameObject("構図");
        go.transform.position = new Vector3(pos.x, pos.y, 0.0f);
        Undo.RegisterCreatedObjectUndo(go, "構図の目印");
        if(cmd.context is GameObject parent) { go.transform.SetParent(parent.transform, true); }
        go.AddComponent<CameraShotPoint>();
        Selection.activeGameObject = go;
    }

    [MenuItem("GameObject/マップの見た目/記憶の影（昔の誰かが歩く）", false, 54)]
    private static void AddGhost(MenuCommand cmd)
    {
        Vector3 pos = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
        GameObject go = CreateGhost("記憶の影", new Vector2(pos.x, pos.y), new[] { Vector2.zero, new Vector2(4.0f, 0.0f) }, null);
        Undo.RegisterCreatedObjectUndo(go, "記憶の影");
        if(cmd.context is GameObject parent) { go.transform.SetParent(parent.transform, true); }
        Selection.activeGameObject = go;
    }

    /// <summary> 記憶の影を作る（道筋は start からのずれ。絵が空ならノアの絵） </summary>
    public static GameObject CreateGhost(string name, Vector2 start, Vector2[] path, Sprite sprite)
    {
        var root = new GameObject(name);
        root.transform.position = new Vector3(start.x, start.y, 0.0f);
        var body = new GameObject("影の絵");
        body.transform.SetParent(root.transform, false);
        var sr = body.AddComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : GuessCharacterSprite();
        sr.sortingOrder = 99;
        var points = new Transform[path.Length];
        var pathRoot = new GameObject(name + "の道筋");
        pathRoot.transform.position = root.transform.position;
        for(int i = 0; i < path.Length; i++)
        {
            var p = new GameObject("点" + (i + 1));
            p.transform.SetParent(pathRoot.transform, false);
            p.transform.localPosition = new Vector3(path[i].x, path[i].y, 0.0f);
            points[i] = p.transform;
        }
        pathRoot.transform.SetParent(root.transform.parent, true);
        var ghost = root.AddComponent<MemoryGhost>();
        ghost.EditorSet(points, 1.1f, 4.0f, new Color(0.92f, 0.95f, 1.0f, 0.55f), true, 6.0f);
        // 道筋はルートの兄弟（影と一緒に動かない）。まとめるための親を返したいので、道筋を影の子ではなく横に置く
        var holder = new GameObject(name + "（影と道筋）");
        holder.transform.position = root.transform.position;
        root.transform.SetParent(holder.transform, true);
        pathRoot.transform.SetParent(holder.transform, true);
        return holder;
    }

    private static Sprite GuessCharacterSprite()
    {
        foreach(string guid in AssetDatabase.FindAssets("t:Sprite Noah", new[] { "Assets/Images" }))
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
            if(s != null) { return s; }
        }
        return null;
    }

    private static void Menu(MenuCommand cmd, Kind k)
    {
        Vector3 pos = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
        GameObject go = Create(k, new Vector2(pos.x, pos.y));
        Undo.RegisterCreatedObjectUndo(go, "マップ演出の型");
        if(cmd.context is GameObject parent) { go.transform.SetParent(parent.transform, true); }
        Selection.activeGameObject = go;
    }

    //=====================================================================
    // 作る
    //=====================================================================

    /// <summary>
    /// 型のイベントを作る（ルートに EventSequence と部品、子に構図の目印）。レシピからも使う
    /// </summary>
    public static GameObject Create(Kind k, Vector2 position)
    {
        if(k == Kind.Vista) { return CreateVista(position); }
        var go = new GameObject("演出：" + NameOf(k));
        go.transform.position = new Vector3(position.x, position.y, 0.0f);
        var seq = go.AddComponent<EventSequence>();
        Set(seq, "lockPlayer", true);

        switch(k)
        {
            case Kind.Reveal:
            {
                CameraShotPoint p = Point(go, "構図：動く所", new Vector2(0.0f, 2.0f), 1.0f, false, "動く物が見える構図");
                Shots(go, true, 1.0f, Shot(p, 0.9f, 0.4f, PresentationCurve.Smooth, 0.0f));
                go.AddComponent<MapMoverEventAction>().EditorSet(null, false, true);
                Wait(go, 0.6f);
                break;
            }
            case Kind.Break:
            {
                CameraShotPoint p = Point(go, "構図：壊れる所", new Vector2(0.0f, 2.0f), 1.15f, false, "壊れる壁と、その向こう");
                Shots(go, false, 0.0f, Shot(p, 0.7f, 0.2f, PresentationCurve.Smooth, 0.0f));
                go.AddComponent<MapBreakEventAction>().EditorSet(null, true);
                go.AddComponent<TimeFlowEventAction>().EditorSet(TimeFlowEventAction.Kind.Mute, 0.15f, 1.0f, false);
                Wait(go, 1.2f);   // 静けさ（舞うちりだけ）
                go.AddComponent<TimeFlowEventAction>().EditorSet(TimeFlowEventAction.Kind.Unmute, 1.5f, 1.0f, false);
                Return(go, 1.2f);
                break;
            }
            case Kind.Engine:
            {
                CameraShotPoint p = Point(go, "構図：動き出す所", new Vector2(0.0f, 2.0f), 0.85f, false, "機関全体と、動き出す物");
                var pipe = go.AddComponent<PipeFlowEventAction>();
                Set(pipe, "count", 2);
                Shake(go, 0.06f, 1.2f, false);
                Shots(go, true, 1.2f, Shot(p, 1.4f, 2.4f, PresentationCurve.Smooth, 0.12f));
                break;
            }
            case Kind.LookUp:
            {
                CameraShotPoint top = Point(go, "構図：見上げる（高い所）", new Vector2(0.0f, 8.0f), 0.7f, true, "天井・高い所にある物。範囲の外まで映す");
                Shots(go, true, 2.2f, Shot(top, 3.5f, 2.0f, PresentationCurve.Smooth, 0.0f));
                break;
            }
            case Kind.LightShift:
            {
                go.AddComponent<LightRigEventAction>().EditorSet(null, "停電", LightRig.SwitchStyle.Flicker, 1.6f, true);
                Shake(go, 0.05f, 0.4f, false);
                Wait(go, 0.8f);
                break;
            }
            case Kind.Shock:
            {
                go.AddComponent<TimeFlowEventAction>().EditorSet(TimeFlowEventAction.Kind.HitStop, 0.12f, 1.0f, true);
                Fade(go, true, 0.0f, Color.white, false);
                CameraShotEventAction cs = Shots(go, false, 0.0f);
                cs.EditorShots.Add(new CameraShotEventAction.Shot { subject = CameraShotEventAction.Subject.Player, playerZoom = 1.8f, moveSeconds = 0.18f, holdSeconds = 0.0f, curve = PresentationCurve.Smooth, shake = 0.3f });
                Fade(go, false, 0.5f, Color.white, false);
                go.AddComponent<TimeFlowEventAction>().EditorSet(TimeFlowEventAction.Kind.Mute, 0.1f, 1.0f, true);
                Wait(go, 1.2f);   // 無音で、寄ったまま
                Still(go, StillView.Motion.ZoomIn);
                go.AddComponent<TimeFlowEventAction>().EditorSet(TimeFlowEventAction.Kind.Unmute, 2.0f, 1.0f, false);
                Return(go, 1.5f);
                break;
            }
            case Kind.Lonely:
            {
                CameraShotEventAction cs = Shots(go, false, 0.0f);
                cs.EditorShots.Add(new CameraShotEventAction.Shot { subject = CameraShotEventAction.Subject.Player, playerZoom = 0.6f, moveSeconds = 6.0f, holdSeconds = 1.5f, curve = PresentationCurve.Linear, shake = 0.0f });
                Mood(go, "Mood_喪失", 4.0f);
                Weather(go, "Weather_雪", 3.0f);
                Wait(go, 1.0f);
                Still(go, StillView.Motion.ZoomOut);
                Return(go, 3.0f);
                break;
            }
            case Kind.MemoryIn:
            {
                var fb = go.AddComponent<FlashbackEnterEventAction>();
                Set(fb, "preset", PresentationDirector.Find<FlashbackPreset>("Flashback_回想"));
                Set(fb, "seconds", 3.0f);
                break;
            }
            case Kind.MemoryOut:
            {
                var fb = go.AddComponent<FlashbackExitEventAction>();
                Set(fb, "seconds", 3.0f);
                break;
            }
            case Kind.Tune:
            {
                // 一瞬の無音（ノアの世界）→ 無音のうちに色の戻り具合を 1 へ（曲の音程のずれもここで消える）→ そろった曲が戻ってくる
                // 曲がそろうのは、シーンの BGM のエフェクトが「何で変えるか＝色の戻り具合」のときだけ（見本 Bgm_調律（ずれ → そろう））
                go.AddComponent<TimeFlowEventAction>().EditorSet(TimeFlowEventAction.Kind.Mute, 0.4f, 1.0f, true);
                Wait(go, 0.8f);
                var cr = go.AddComponent<ColorRestoreEventAction>();
                Set(cr, "mode", (int)ColorRestoreEventAction.Mode.Set);
                Set(cr, "amount", 1.0f);
                Set(cr, "seconds", 3.0f);
                Wait(go, 1.6f);   // 曲のエフェクトは 1.5 秒ほどで目標に寄る。そろってから音を戻す
                go.AddComponent<TimeFlowEventAction>().EditorSet(TimeFlowEventAction.Kind.Unmute, 2.5f, 1.0f, true);
                break;
            }
        }
        return go;
    }

    /// <summary>
    /// 見晴らし：入る所（Is Trigger 4×3）・手前の通路（2×6、下）・見せるイベント（ゆっくり引いて構図へ → 止まる → 戻す）
    /// 構図の目印は上へ 5 マス（遠くの景色・高い所の灯りのほう）。置いたあとで動かす
    /// </summary>
    public static GameObject CreateVista(Vector2 position)
    {
        var go = new GameObject("見晴らし");
        go.transform.position = new Vector3(position.x, position.y, 0.0f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(4.0f, 3.0f);
        var corridorGo = new GameObject("手前の通路（狭く・暗く）");
        corridorGo.transform.SetParent(go.transform, false);
        corridorGo.transform.localPosition = new Vector3(0.0f, -4.5f, 0.0f);
        var corridor = corridorGo.AddComponent<BoxCollider2D>();
        corridor.isTrigger = true;
        corridor.size = new Vector2(2.0f, 6.0f);
        // 点検で幅を見るための目印（Is Trigger なので何もぶつからない。見晴らしは自分の当たり判定にだけ反応する）
        var seqGo = new GameObject("演出：見晴らし（ゆっくり引く）");
        seqGo.transform.SetParent(go.transform, false);
        var seq = seqGo.AddComponent<EventSequence>();
        Set(seq, "lockPlayer", true);
        CameraShotPoint p = Point(seqGo, "構図：見晴らし（遠くの景色と灯り）", new Vector2(0.0f, 5.0f), 0.6f, true, "開けた所全体と、遠くの景色・高い所の灯り。範囲の外まで映す");
        Shots(seqGo, true, 2.5f, Shot(p, 3.2f, 2.2f, PresentationCurve.Smooth, 0.0f));
        var vista = go.AddComponent<Vista>();
        vista.EditorSet(seq, corridor, "");
        return go;
    }

    //=====================================================================
    // 部品を足す小道具
    //=====================================================================

    public static CameraShotPoint Point(GameObject parent, string name, Vector2 local, float zoom, bool outside, string memo)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent.transform, false);
        g.transform.localPosition = new Vector3(local.x, local.y, 0.0f);
        var p = g.AddComponent<CameraShotPoint>();
        p.EditorSet(zoom, outside, memo);
        return p;
    }

    public static CameraShotEventAction.Shot Shot(CameraShotPoint p, float move, float hold, PresentationCurve curve, float shake)
    {
        return new CameraShotEventAction.Shot { subject = CameraShotEventAction.Subject.Point, point = p, moveSeconds = move, holdSeconds = hold, curve = curve, shake = shake };
    }

    public static CameraShotEventAction Shots(GameObject go, bool returnAfter, float returnSeconds, params CameraShotEventAction.Shot[] shots)
    {
        var a = go.AddComponent<CameraShotEventAction>();
        a.EditorShots.Clear();
        a.EditorShots.AddRange(shots);
        a.EditorSetReturn(returnAfter, returnSeconds);
        return a;
    }

    private static void Return(GameObject go, float seconds)
    {
        // ショットなしで「戻す」だけのカメラワーク
        Shots(go, true, seconds);
    }

    public static void Wait(GameObject go, float seconds)
    {
        var w = go.AddComponent<WaitEventAction>();
        Set(w, "seconds", seconds);
    }

    private static void Shake(GameObject go, float strength, float duration, bool wait)
    {
        var s = go.AddComponent<ShakeEventAction>();
        Set(s, "strength", strength);
        Set(s, "duration", duration);
        Set(s, "waitUntilDone", wait);
    }

    private static void Fade(GameObject go, bool toColor, float seconds, Color c, bool wait)
    {
        var f = go.AddComponent<ScreenFadeEventAction>();
        Set(f, "type", toColor ? 0 : 1);
        Set(f, "duration", seconds);
        Set(f, "color", c);
        Set(f, "waitUntilDone", wait);
    }

    private static void Still(GameObject go, StillView.Motion motion)
    {
        var s = go.AddComponent<StillShowEventAction>();
        Set(s, "motion", (int)motion);
        Set(s, "fadeSeconds", 1.5f);
        // シネマの帯を出したままにしない（帯はカメラの大きさも動かすので、カメラワークとぶつかり、引っ込むまで操作が止まる）
        Set(s, "holdCinemaBars", false);
    }

    private static void Mood(GameObject go, string preset, float seconds)
    {
        var m = go.AddComponent<MoodChangeEventAction>();
        Set(m, "preset", PresentationDirector.Find<MoodPreset>(preset));
        Set(m, "seconds", seconds);
    }

    private static void Weather(GameObject go, string preset, float seconds)
    {
        var w = go.AddComponent<WeatherEventAction>();
        Set(w, "preset", PresentationDirector.Find<WeatherPreset>(preset));
        Set(w, "seconds", seconds);
    }

    /// <summary> 欄の名前で値を入れる（SerializedObject） </summary>
    public static void Set(Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if(p == null) { Debug.LogWarning("マップ演出の型：" + target.GetType().Name + " に欄 " + field + " がありません"); return; }
        switch(value)
        {
            case bool b:   p.boolValue = b; break;
            case int i:    if(p.propertyType == SerializedPropertyType.Enum) { p.enumValueIndex = i; } else { p.intValue = i; } break;
            case float f:  p.floatValue = f; break;
            case Color c:  p.colorValue = c; break;
            case string s: p.stringValue = s; break;
            case Object o: p.objectReferenceValue = o; break;
            case null:     p.objectReferenceValue = null; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
