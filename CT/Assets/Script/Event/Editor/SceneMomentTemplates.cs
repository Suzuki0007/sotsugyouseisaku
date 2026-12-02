/*********************************************************************/
// * \file   SceneMomentTemplates.cs
// * \brief  場面のひな形：よく使う場面（着いたとき・調べる・入る・集めて直す・手の動作・NPC・揺れ・マップ演出の型）をまとめて作る（シーンの作業台 段階 3）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 場面のひな形（作業台の「場面」タブ・Hierarchy 右クリック > イベント > 場面）
/// </summary>
///
/// ・場面（SceneMoment）と流れの部品、終わったら立てるフラグ（Flag_&lt;頭&gt;_&lt;名前&gt;）までそろえて作る
/// ・空の欄（会話・音・動かす物など）は流れの一覧に ⚠ が出るので、シーンの物を入れる
public static class SceneMomentTemplates
{
    public const string RootName = "場面";

    public enum Kind
    {
        Arrive = 0,
        Examine = 1,
        ExamineTwice = 2,
        Enter = 3,
        Collect = 4,
        Gesture = 5,
        NpcEnter = 6,
        Vibrate = 7,
    }

    public static readonly (Kind kind, string name, string help)[] All =
    {
        (Kind.Arrive, "着いたとき（一度だけ）", "シーンに着いたら一度だけ：少し待って会話。終わったらフラグとオートセーブ"),
        (Kind.Examine, "調べると会話（一度だけ）", "E で調べると会話。終わったらフラグ"),
        (Kind.ExamineTwice, "調べると会話（1 回目と 2 回目から）", "1 回目の会話のあと、2 回目からは別の短い会話（何度でも）"),
        (Kind.Enter, "範囲に入ると（一度だけ）", "四角い範囲に入ったら一度だけ流れる"),
        (Kind.Collect, "集めて直す（S05 の形）", "調べて「足りない」→ 拾う物 3 つ（集める物の枠）→ もう一度調べると直る"),
        (Kind.Gesture, "手の動作で変わる（S06 の形）", "調べると手の動作（長押し・くり返し）→ 終わると変わる"),
        (Kind.NpcEnter, "NPC が入ってくる（着いたとき）", "着いたら NPC を出して歩かせ、会話"),
        (Kind.Vibrate, "揺れで知らせる（S16 の形）", "着いたら少し待って揺れ・物の震えで知らせる"),
    };

    //=====================================================================
    // 作る
    //=====================================================================

    /// <summary> ひな形から場面を作る。name＝場面の名前（フラグの名前にも使う） </summary>
    public static GameObject Create(Kind k, string name, Vector2 position, Scene scene, bool undo)
    {
        Transform root = Root(scene, undo);
        string prefix = FlagQuickTools.Prefix(scene);
        string flagName = Safe(name);
        var created = new List<GameObject>();
        GameObject top;

        switch(k)
        {
            case Kind.Arrive:
            {
                top = Moment(root, "場面：" + name, position, SceneMoment.Trigger.Arrive, true, Flag(prefix, flagName, name + "（着いたとき）が終わった"));
                Wait(top, 0.5f); top.AddComponent<DialogueEventAction>();
                break;
            }
            case Kind.Examine:
            {
                top = Moment(root, "場面：" + name, position, SceneMoment.Trigger.Interact, true, Flag(prefix, flagName, name + "を調べた"));
                Box(top, 1.4f, 1.2f); top.AddComponent<DialogueEventAction>();
                top.GetComponent<SceneMoment>().AutoSave = false;
                break;
            }
            case Kind.ExamineTwice:
            {
                top = NewGO(root, "場面：" + name, position);
                GameFlag f = Flag(prefix, flagName, name + "を一度調べた");
                GameObject first = Moment(top.transform, "1 回目", position, SceneMoment.Trigger.Interact, true, f);
                Box(first, 1.4f, 1.2f); first.AddComponent<DialogueEventAction>(); first.GetComponent<SceneMoment>().AutoSave = false;
                GameObject again = Moment(top.transform, "2 回目から", position, SceneMoment.Trigger.Interact, false, null);
                Box(again, 1.4f, 1.2f); again.AddComponent<DialogueEventAction>(); again.GetComponent<SceneMoment>().AutoSave = false;
                Cond(again.GetComponent<SceneMoment>(), f, true);
                break;
            }
            case Kind.Enter:
            {
                top = Moment(root, "場面：" + name, position, SceneMoment.Trigger.EnterArea, true, Flag(prefix, flagName, name + "（範囲に入った）が終わった"));
                Box(top, 2.0f, 2.0f); top.AddComponent<DialogueEventAction>();
                break;
            }
            case Kind.Collect:
            {
                top = NewGO(root, "場面：" + name, position);
                GameFlag need = Flag(prefix, flagName + "_NeedParts", name + "：足りないと分かった（集める物の枠を出す）");
                GameFlag fixedF = Flag(prefix, flagName + "_Fixed", name + "：直した");
                var parts = new List<GameFlag>();
                for(int i = 1; i <= 3; i++)
                {
                    GameFlag pf = Flag(prefix, flagName + "_Part" + i, name + "：拾う物 " + i + " を拾った");
                    parts.Add(pf);
                    Vector2 at = position + new Vector2(-3.0f + 3.0f * (i - 1), -2.5f);
                    GameObject pick = Moment(top.transform, "拾う物 " + i, at, SceneMoment.Trigger.Interact, true, pf);
                    Box(pick, 1.2f, 1.0f);
                    var look = NewGO(pick.transform, "見た目（拾うと消える）", at);
                    look.AddComponent<SpriteRenderer>().sortingOrder = 101;
                    pick.AddComponent<SeEventAction>();
                    SetList(pick.AddComponent<SetActiveEventAction>(), "hide", new Object[] { look });
                    SceneMoment pm = pick.GetComponent<SceneMoment>(); pm.AutoSave = false; pm.PromptText = "拾う";
                }
                GameObject lack = Moment(top.transform, "調べる：まだ足りない", position, SceneMoment.Trigger.Interact, true, need);
                Box(lack, 1.6f, 1.2f); lack.AddComponent<DialogueEventAction>(); lack.GetComponent<SceneMoment>().AutoSave = false;
                GameObject fix = Moment(top.transform, "調べる：そろったら直す", position, SceneMoment.Trigger.Interact, true, fixedF);
                Box(fix, 1.6f, 1.2f); fix.AddComponent<SeEventAction>(); fix.AddComponent<DialogueEventAction>();
                SceneMoment fm = fix.GetComponent<SceneMoment>();
                Cond(fm, need, true); foreach(GameFlag pf in parts) { Cond(fm, pf, true); }
                var slots = NewGO(top.transform, "集める物の枠", position).AddComponent<CollectSlotsView>();
                slots.EditorSet(parts, new List<Sprite>(), need);
                break;
            }
            case Kind.Gesture:
            {
                top = Moment(root, "場面：" + name, position, SceneMoment.Trigger.Interact, true, Flag(prefix, flagName, name + "（手の動作）が終わった"));
                Box(top, 1.6f, 1.2f);
                top.AddComponent<GestureEventAction>(); top.AddComponent<SeEventAction>(); top.AddComponent<DialogueEventAction>();
                break;
            }
            case Kind.NpcEnter:
            {
                top = Moment(root, "場面：" + name, position, SceneMoment.Trigger.Arrive, true, Flag(prefix, flagName, name + "（NPC が入ってきた）が終わった"));
                var npc = NewGO(top.transform, "NPC（絵を入れる。はじめは隠す）", position + new Vector2(4.0f, 0.0f));
                npc.AddComponent<SpriteRenderer>().sortingOrder = 99;
                npc.SetActive(false);
                Wait(top, 0.3f);
                SetList(top.AddComponent<SetActiveEventAction>(), "show", new Object[] { npc });
                var mv = top.AddComponent<MoveObjectEventAction>();
                var so = new SerializedObject(mv);
                so.FindProperty("target").objectReferenceValue = npc.transform;
                so.FindProperty("offset").vector2Value = new Vector2(-3.0f, 0.0f);
                SerializedProperty type = so.FindProperty("type"); if(type != null) { type.enumValueIndex = 1; }
                SerializedProperty wait = so.FindProperty("waitUntilDone"); if(wait != null) { wait.boolValue = true; }
                so.ApplyModifiedPropertiesWithoutUndo();
                top.AddComponent<DialogueEventAction>();
                break;
            }
            default:   // Vibrate
            {
                top = Moment(root, "場面：" + name, position, SceneMoment.Trigger.Arrive, true, Flag(prefix, flagName, name + "（揺れで知らせた）が終わった"));
                Wait(top, 1.5f); top.AddComponent<VibrateEventAction>(); top.AddComponent<ShakeEventAction>(); Wait(top, 0.8f);
                break;
            }
        }
        if(undo) { Undo.RegisterCreatedObjectUndo(top, "場面を作る"); }
        EditorSceneManager.MarkSceneDirty(scene);
        return top;
    }

    /// <summary> マップ演出の型を作り、場面にする（きっかけ：範囲に入ったとき・一度だけ） </summary>
    public static GameObject CreateStaging(MapStagingMenu.Kind kind, string name, Vector2 position, Scene scene, bool undo)
    {
        GameObject go = MapStagingMenu.Create(kind, position);
        if(go == null) { return null; }
        go.transform.SetParent(Root(scene, undo), true);
        if(kind != MapStagingMenu.Kind.Vista && go.GetComponent<EventSequence>() != null && go.GetComponent<SceneMoment>() == null)
        {
            go.name = "場面：" + name + "（" + MapStagingMenu.NameOf(kind) + "）";
            SceneMoment m = go.AddComponent<SceneMoment>();
            m.TriggerKind = SceneMoment.Trigger.EnterArea;
            m.DoneFlag = Flag(FlagQuickTools.Prefix(scene), Safe(name), name + "（" + MapStagingMenu.NameOf(kind) + "）が終わった");
            Box(go, 2.0f, 2.0f);
        }
        if(undo) { Undo.RegisterCreatedObjectUndo(go, "場面を作る"); }
        EditorSceneManager.MarkSceneDirty(scene);
        return go;
    }

    //=====================================================================
    // 小物
    //=====================================================================

    private static Transform Root(Scene scene, bool undo)
    {
        foreach(GameObject g in scene.GetRootGameObjects()) { if(g.name == RootName) { return g.transform; } }
        var go = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(go, scene);
        if(undo) { Undo.RegisterCreatedObjectUndo(go, "場面を作る"); }
        return go.transform;
    }

    private static GameObject NewGO(Transform parent, string name, Vector2 position)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, position.y, 0.0f);
        return go;
    }

    private static GameObject Moment(Transform parent, string name, Vector2 position, SceneMoment.Trigger trigger, bool once, GameFlag flag)
    {
        GameObject go = NewGO(parent, name, position);
        var seq = go.AddComponent<EventSequence>();
        var so = new SerializedObject(seq); so.FindProperty("lockPlayer").boolValue = true; so.ApplyModifiedPropertiesWithoutUndo();
        SceneMoment m = go.AddComponent<SceneMoment>();
        m.TriggerKind = trigger; m.Once = once; m.DoneFlag = flag;
        return go;
    }

    private static void Box(GameObject go, float w, float h)
    {
        var b = go.GetComponent<BoxCollider2D>();
        if(b == null) { b = go.AddComponent<BoxCollider2D>(); }
        b.isTrigger = true; b.size = new Vector2(w, h);
    }

    private static void Wait(GameObject go, float seconds)
    {
        var a = go.AddComponent<WaitEventAction>();
        var so = new SerializedObject(a); so.FindProperty("seconds").floatValue = seconds; so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetList(Object target, string field, Object[] values)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        p.arraySize = values.Length;
        for(int i = 0; i < values.Length; i++) { p.GetArrayElementAtIndex(i).objectReferenceValue = values[i]; }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Cond(SceneMoment m, GameFlag f, bool on)
    {
        m.Condition.flags.Add(new FlagCondition { flag = f, state = on ? FlagCondition.State.On : FlagCondition.State.Off });
        EditorUtility.SetDirty(m);
    }

    private static GameFlag Flag(string prefix, string name, string memo) => FlagQuickTools.Create(prefix, name, memo, true);

    /// <summary> フラグの名前に使えるように（空白・記号を _ に） </summary>
    public static string Safe(string s)
    {
        var sb = new System.Text.StringBuilder();
        foreach(char c in s.Trim()) { sb.Append(char.IsWhiteSpace(c) || "/\\:*?\"<>|（）()「」".IndexOf(c) >= 0 ? '_' : c); }
        return sb.Length == 0 ? "Moment" : sb.ToString();
    }

    //=====================================================================
    // Hierarchy 右クリック
    //=====================================================================

    [MenuItem("GameObject/イベント/場面（着いたとき・一度だけ）", false, 30)]
    private static void MenuArrive(MenuCommand c) { FromMenu(Kind.Arrive); }

    [MenuItem("GameObject/イベント/場面（調べると会話・一度だけ）", false, 31)]
    private static void MenuExamine(MenuCommand c) { FromMenu(Kind.Examine); }

    private static void FromMenu(Kind k)
    {
        if(Selection.objects.Length > 1 && Selection.activeObject != Selection.objects[0]) { return; }
        Vector3 pos = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
        GameObject go = Create(k, "新しい場面", pos, SceneManager.GetActiveScene(), true);
        Selection.activeGameObject = go;
    }
}
