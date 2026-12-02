/*********************************************************************/
// * \file   SceneWorkbenchWindow.Moment.cs
// * \brief  シーンの作業台「場面」：ひな形から場面を作る・シーンの場面を起きる順に並べる・落とし穴の点検・流れ図（段階 3）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class SceneWorkbenchWindow
{
    private int momentTemplate;
    private int stagingTemplate = -1;
    private string momentName = "新しい場面";
    private List<string> momentIssues;

    private void MomentTab(Scene scene)
    {
        // ---- ひな形 ----
        Header("ひな形から場面を作る");
        EditorGUILayout.HelpBox("場面＝きっかけ（着いた・入った・調べた・条件）＋条件＋流れ＋終わったら立てるフラグ＋オートセーブ。フラグは流れが全部終わってから立つので、途中でロードしても困りません。", MessageType.None);
        momentName = EditorGUILayout.TextField(new GUIContent("場面の名前", "フラグの名前（Flag_<頭>_<名前>）にも使う"), momentName);
        var names = new string[SceneMomentTemplates.All.Length];
        for(int i = 0; i < names.Length; i++) { names[i] = SceneMomentTemplates.All[i].name; }
        int nt = GUILayout.SelectionGrid(stagingTemplate < 0 ? momentTemplate : -1, names, 2);
        if(nt >= 0 && (nt != momentTemplate || stagingTemplate >= 0)) { momentTemplate = nt; stagingTemplate = -1; }
        EditorGUILayout.LabelField("マップ演出の型（範囲に入ると・一度だけ）", EditorStyles.miniBoldLabel);
        var sn = new string[11];
        for(int i = 0; i < sn.Length; i++) { sn[i] = MapStagingMenu.NameOf((MapStagingMenu.Kind)i); }
        int ns = GUILayout.SelectionGrid(stagingTemplate, sn, 4);
        if(ns != stagingTemplate && ns >= 0) { stagingTemplate = ns; }
        EditorGUILayout.HelpBox(stagingTemplate >= 0 ? "マップ演出の型「" + sn[stagingTemplate] + "」を場面にして作ります（⚠ の空欄にシーンの物を入れる）" : SceneMomentTemplates.All[momentTemplate].help, MessageType.Info);
        using(new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(momentName)))
        {
            if(GUILayout.Button("シーンビューの真ん中に作る", GUILayout.Height(24)))
            {
                Vector3 c = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
                GameObject go = stagingTemplate >= 0
                    ? SceneMomentTemplates.CreateStaging((MapStagingMenu.Kind)stagingTemplate, momentName.Trim(), c, scene, true)
                    : SceneMomentTemplates.Create(SceneMomentTemplates.All[momentTemplate].kind, momentName.Trim(), c, scene, true);
                if(go != null) { Selection.activeGameObject = go; EditorGUIUtility.PingObject(go); }
                flagUses = null; momentIssues = null;
            }
        }

        // ---- 一覧 ----
        EditorGUILayout.Space(8);
        Header("このシーンの場面（起きる順）");
        var moments = new List<SceneMoment>();
        foreach(GameObject r in scene.GetRootGameObjects()) { moments.AddRange(r.GetComponentsInChildren<SceneMoment>(true)); }
        moments.Sort((a, b) => Order(a).CompareTo(Order(b)));
        if(moments.Count == 0) { EditorGUILayout.HelpBox("場面はまだありません。", MessageType.None); }
        foreach(SceneMoment m in moments)
        {
            using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using(new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(TriggerName(m.TriggerKind) + "｜" + m.name + (m.Once ? "（一度だけ）" : ""), EditorStyles.boldLabel);
                    if(GUILayout.Button("選ぶ", GUILayout.Width(44))) { Selection.activeGameObject = m.gameObject; SceneView.lastActiveSceneView?.FrameSelected(); }
                    using(new EditorGUI.DisabledScope(!Application.isPlaying))
                    {
                        if(GUILayout.Button(new GUIContent("流す", "再生中だけ：きっかけ・条件に関係なく流す"), GUILayout.Width(44))) { m.Begin(); }
                    }
                }
                GUILayout.Label("条件：" + CondText(m.Condition) + "　→　終わったら：" + (m.DoneFlag != null ? m.DoneFlag.name : "（フラグなし）") + (m.AutoSave ? "・オートセーブ" : ""), EditorStyles.miniLabel);
                EventSequence seq = m.GetComponent<EventSequence>();
                if(seq != null)
                {
                    var parts = new List<string>();
                    foreach(EventAction a in seq.GetActions()) { if(a != null) { parts.Add(EventActionCatalog.NameOf(a.GetType())); } }
                    GUILayout.Label("流れ：" + (parts.Count == 0 ? "（空）" : string.Join(" → ", parts)), EditorStyles.wordWrappedMiniLabel);
                }
                if(Application.isPlaying) { GUILayout.Label(m.IsRunning ? "▶ 流れている" : m.IsDone ? "✓ 終わった" : "", EditorStyles.miniLabel); }
            }
        }
        int legacy = 0;
        foreach(GameObject r in scene.GetRootGameObjects()) { legacy += r.GetComponentsInChildren<SceneStartEvent>(true).Length + r.GetComponentsInChildren<ItemInteraction>(true).Length; }
        if(legacy > 0) { EditorGUILayout.LabelField("前の作り方のイベント（着いたとき・調べる／入る）：" + legacy + " 個（そのまま動きます）", EditorStyles.miniLabel); }

        // ---- 点検 ----
        EditorGUILayout.Space(8);
        using(new EditorGUILayout.HorizontalScope())
        {
            Header("落とし穴の点検");
            if(GUILayout.Button("点検する", GUILayout.Width(72)))
            {
                momentIssues = new List<string>();
                var list = new List<SceneChecker.Issue>();
                SceneChecker.CheckScene(scene, list);
                foreach(SceneChecker.Issue i in list) { if(i.level != SceneChecker.Level.Info || i.message.Contains("場面") || i.message.Contains("部屋の形")) { momentIssues.Add((i.level == SceneChecker.Level.Error ? "✖ " : i.level == SceneChecker.Level.Warning ? "⚠ " : "ℹ ") + i.objectPath + "：" + i.message); } }
                if(momentIssues.Count == 0) { momentIssues.Add("✓ 問題は見つかりませんでした"); }
            }
            if(GUILayout.Button("流れ図", GUILayout.Width(60))) { ShowNotification(new GUIContent(FlowMap.Build())); }
        }
        if(momentIssues != null) { foreach(string s in momentIssues) { EditorGUILayout.LabelField(s, EditorStyles.wordWrappedMiniLabel); } }
    }

    private static int Order(SceneMoment m)
    {
        switch(m.TriggerKind)
        {
            case SceneMoment.Trigger.Arrive: return 0;
            case SceneMoment.Trigger.EnterArea: return 1;
            case SceneMoment.Trigger.Interact: return 2;
            default: return 3;
        }
    }

    private static string TriggerName(SceneMoment.Trigger t)
    {
        switch(t)
        {
            case SceneMoment.Trigger.Arrive: return "着いたとき";
            case SceneMoment.Trigger.EnterArea: return "入ったとき";
            case SceneMoment.Trigger.Interact: return "調べたとき";
            default: return "条件で";
        }
    }

    private static string CondText(GameCondition c)
    {
        if(c == null || c.IsEmpty) { return "いつも"; }
        var parts = new List<string>();
        foreach(FlagCondition f in c.flags) { if(f != null && f.flag != null) { parts.Add(f.flag.name + (f.state == FlagCondition.State.On ? " ON" : " OFF")); } }
        if(parts.Count == 0) { return "（フラグ以外の条件）"; }
        return string.Join("・", parts);
    }
}
