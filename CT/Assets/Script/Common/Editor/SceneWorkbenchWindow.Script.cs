/*********************************************************************/
// * \file   SceneWorkbenchWindow.Script.cs
// * \brief  シーンの作業台「台本」：会話の CSV の台本から場面を作る・場面を台本に書き戻す（段階 4）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class SceneWorkbenchWindow
{
    private int scriptCsv;
    private string[] csvList;
    private List<ScriptStage.Block> scriptBlocks;
    private string scriptLog = "";

    private void ScriptTab(Scene scene)
    {
        if(csvList == null)
        {
            var l = new List<string>();
            foreach(string p in Directory.GetFiles("Assets/Data/Dialogue", "*.csv")) { l.Add(p.Replace('\\', '/')); }
            l.Sort();
            csvList = l.ToArray();
            scriptBlocks = null;
        }
        Header("台本（会話の CSV）");
        if(csvList.Length == 0) { EditorGUILayout.HelpBox("Assets/Data/Dialogue/ に会話の CSV がありません。", MessageType.Info); return; }
        var names = new string[csvList.Length];
        for(int i = 0; i < names.Length; i++) { names[i] = System.IO.Path.GetFileName(csvList[i]); }
        int nc = EditorGUILayout.Popup("台本", Mathf.Clamp(scriptCsv, 0, csvList.Length - 1), names);
        if(nc != scriptCsv) { scriptCsv = nc; scriptBlocks = null; }
        string csv = csvList[Mathf.Clamp(scriptCsv, 0, csvList.Length - 1)];
        using(new EditorGUILayout.HorizontalScope())
        {
            if(GUILayout.Button("開く（Excel など）")) { EditorUtility.OpenWithDefaultApp(csv); }
            if(GUILayout.Button("読み直す")) { scriptBlocks = null; csvList = null; return; }
        }
        EditorGUILayout.HelpBox(
            "台本の書き方（会話の CSV の中）：\n" +
            "#! 場面 S05_直す 調べたとき 一度だけ フラグ=Flag_4W_Fixed 場所=台座\n" +
            "#! カメラワーク …／#! 待つ 0.8／#! 効果音 Se_kari_snap\n" +
            "F1_4W_Fix,Noah,通常,,（ここに会話の行。会話の部品になる）\n" +
            "#! フラグ … ／ #! 表示・非表示 表示=壊れた姿 …\n" +
            "#! 場面おわり\n" +
            "部品は日本語名で書き、値は「項目=値」（Inspector の項目名）か、上の項目から順に並べる。くわしくは手順書の 7 章。", MessageType.None);

        if(scriptBlocks == null)
        {
            try { scriptBlocks = ScriptStage.ReadBlocks(ScriptStage.ReadRows(csv)); }
            catch(System.Exception e) { scriptBlocks = new List<ScriptStage.Block>(); scriptLog = "読めませんでした：" + e.Message; }
        }

        EditorGUILayout.Space(6);
        Header("台本の場面（" + scriptBlocks.Count + "）");
        if(scriptBlocks.Count == 0) { EditorGUILayout.HelpBox("この台本には「#! 場面」がまだありません。", MessageType.None); }
        foreach(ScriptStage.Block b in scriptBlocks)
        {
            using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                bool exists = ScriptStage.FindInScene(scene, "場面：" + b.id) != null;
                using(new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label((exists ? "✓ " : "＋ ") + b.id + "　" + string.Join(" ", b.header), EditorStyles.boldLabel);
                    if(GUILayout.Button(exists ? "作り直す" : "作る", GUILayout.Width(64)))
                    {
                        scriptLog = ScriptStage.Build(csv, scene, b.id);
                        momentIssues = null;
                    }
                    using(new EditorGUI.DisabledScope(!exists))
                    {
                        if(GUILayout.Button("選ぶ", GUILayout.Width(44))) { Selection.activeGameObject = ScriptStage.FindInScene(scene, "場面：" + b.id); }
                    }
                }
                var parts = new List<string>();
                foreach(ScriptStage.Step st in b.steps) { parts.Add(st.talkId != null ? "会話 " + st.talkId : st.pick != null ? "会話を選ぶ（" + st.pick.Count + "）" : st.command); }
                GUILayout.Label("流れ：" + (parts.Count == 0 ? "（空）" : string.Join(" → ", parts)), EditorStyles.wordWrappedMiniLabel);
                foreach(string e in b.errors) { GUILayout.Label("⚠ " + e, EditorStyles.wordWrappedMiniLabel); }
            }
        }
        using(new EditorGUI.DisabledScope(scriptBlocks.Count == 0))
        {
            if(GUILayout.Button("台本の場面を全部作る・作り直す", GUILayout.Height(24))) { scriptLog = ScriptStage.Build(csv, scene); momentIssues = null; }
        }

        EditorGUILayout.Space(6);
        Header("場面を台本に書き戻す");
        SceneMoment sel = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<SceneMoment>() : null;
        if(sel == null) { EditorGUILayout.HelpBox("場面（SceneMoment）を選ぶと、その流れを台本（上で選んだ CSV）の行にして書き戻せます。Inspector で流れを直したら、台本から作り直す前に書き戻してください（作り直すと流れは台本の内容になります）。", MessageType.None); }
        else
        {
            if(GUILayout.Button("「" + sel.name + "」を " + System.IO.Path.GetFileName(csv) + " に書き戻す"))
            {
                scriptLog = ScriptStage.WriteBack(sel, csv);
                scriptBlocks = null;
            }
        }
        if(scriptLog != "") { EditorGUILayout.HelpBox(scriptLog.TrimEnd(), MessageType.Info); }
    }
}
