/*********************************************************************/
// * \file   SceneWorkbenchWindow.Trial.cs
// * \brief  シーンの作業台「試す」：ここから試す（試しの状態）・速さ・場面を途中から・再生中に直した値を残す（段階 5）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class SceneWorkbenchWindow
{
    public const string TrialDir = "Assets/Data/Debug/試しの状態";
    private string trialName = "新しい状態";

    public static string TrialPath(Scene scene) => TrialDir + "/" + scene.name + ".asset";

    public static TrialState LoadTrial(Scene scene) => AssetDatabase.LoadAssetAtPath<TrialState>(TrialPath(scene));

    public static TrialState CreateTrial(Scene scene)
    {
        if(!AssetDatabase.IsValidFolder("Assets/Data/Debug")) { AssetDatabase.CreateFolder("Assets/Data", "Debug"); }
        if(!AssetDatabase.IsValidFolder(TrialDir)) { AssetDatabase.CreateFolder("Assets/Data/Debug", "試しの状態"); }
        var t = ScriptableObject.CreateInstance<TrialState>();
        t.sceneName = scene.name;
        AssetDatabase.CreateAsset(t, TrialPath(scene));
        AssetDatabase.SaveAssets();
        return t;
    }

    /// <summary> 試しの状態から再生する（シーンが開いていて保存済みのとき） </summary>
    public static bool PlayTrial(Scene scene, string entry)
    {
        if(Application.isPlaying) { return false; }
        TrialState t = LoadTrial(scene);
        if(t == null || t.Find(entry) == null) { return false; }
        SessionState.SetString(TrialState.PendingKey, TrialPath(scene) + "|" + entry);
        EditorApplication.EnterPlaymode();
        return true;
    }

    /// <summary> 再生中：今のフラグ・持ち物・位置・色の戻り具合を試しの状態に足す </summary>
    public static TrialState.Entry CaptureTrial(Scene scene, string name)
    {
        TrialState t = LoadTrial(scene);
        if(t == null) { t = CreateTrial(scene); }
        var e = new TrialState.Entry { name = name };
        foreach(string guid in AssetDatabase.FindAssets("t:GameFlag"))
        {
            var f = AssetDatabase.LoadAssetAtPath<GameFlag>(AssetDatabase.GUIDToAssetPath(guid));
            if(f != null && GameFlags.Get(f)) { e.flagsOn.Add(f); }
        }
        if(InventoryManager.Instance != null)
        {
            foreach(ItemData it in InventoryManager.Instance.Items)
            {
                if(it == null || e.items.Exists(x => x.item == it)) { continue; }
                e.items.Add(new TrialState.ItemCount { item = it, count = InventoryManager.Instance.GetCount(it) });
            }
        }
        PlayerSwitchManager m = PlayerSwitchManager.Instance;
        if(m != null && m.CurrentPlayer != null) { e.usePosition = true; e.position = m.CurrentPlayer.transform.position; }
        e.restore = PresentationDirector.RestoreAmount > 0.0f ? PresentationDirector.RestoreAmount : -1.0f;
        Undo.RecordObject(t, "試しの状態を足す");
        t.entries.RemoveAll(x => x.name == name);
        t.entries.Add(e);
        EditorUtility.SetDirty(t);
        AssetDatabase.SaveAssets();
        return e;
    }

    private void TrialTab(Scene scene)
    {
        // ---- ここから試す ----
        Header("ここから試す（試しの状態）");
        EditorGUILayout.HelpBox("「部品 3 つ持って台座の前」のように、フラグ・持ち物・立つ位置・色の戻り具合を名前付きで覚えて、そこから再生します（Assets/Data/Debug/試しの状態/<シーン>.asset）。フラグはシーンの物が動き出す前に立つので、着いたときの場面の条件にも効きます。", MessageType.None);
        TrialState t = LoadTrial(scene);
        if(t == null)
        {
            if(GUILayout.Button("このシーンの試しの状態を作る")) { t = CreateTrial(scene); }
        }
        else
        {
            if(t.entries.Count == 0) { EditorGUILayout.HelpBox("まだありません。再生中に「今の状態を足す」か、データを開いて足してください。", MessageType.None); }
            foreach(TrialState.Entry e in t.entries)
            {
                using(new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    GUILayout.Label(e.name + "　フラグ " + e.flagsOn.Count + "・持ち物 " + e.items.Count + (e.usePosition ? "・位置" : "") + (e.restore >= 0.0f ? "・色 " + e.restore.ToString("0.##") : ""), EditorStyles.miniLabel);
                    using(new EditorGUI.DisabledScope(Application.isPlaying || scene.isDirty))
                    {
                        if(GUILayout.Button(new GUIContent("▶ ここから再生", scene.isDirty ? "シーンを保存してから" : ""), GUILayout.Width(110))) { PlayTrial(scene, e.name); }
                    }
                }
            }
            if(scene.isDirty && !Application.isPlaying) { EditorGUILayout.HelpBox("シーンに保存していない変更があるので、再生の前に保存してください。", MessageType.Warning); }
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("データを開く")) { Selection.activeObject = t; }
            }
        }
        using(new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            using(new EditorGUILayout.HorizontalScope())
            {
                trialName = EditorGUILayout.TextField(trialName);
                if(GUILayout.Button("今の状態を足す", GUILayout.Width(110))) { CaptureTrial(scene, trialName.Trim()); ShowNotification(new GUIContent("「" + trialName + "」を覚えました")); }
            }
        }

        // ---- 速さ ----
        EditorGUILayout.Space(8);
        Header("速さ（再生中）");
        using(new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            using(new EditorGUILayout.HorizontalScope())
            {
                foreach(float s in new[] { 0.25f, 0.5f, 1.0f, 2.0f, 4.0f })
                {
                    bool on = Mathf.Approximately(Time.timeScale, s);
                    if(GUILayout.Toggle(on, s + " 倍", "Button") && !on) { Time.timeScale = s; }
                }
            }
        }
        EditorGUILayout.LabelField("演出をゆっくり見る・早送りする。再生を止めると 1 倍に戻ります。", EditorStyles.miniLabel);

        // ---- 途中から ----
        EditorGUILayout.Space(8);
        Header("場面を途中から流す");
        EditorGUILayout.HelpBox("再生中に場面（の流れ）を選ぶと、Inspector の流れの一覧に「▶（この部品から）」「1（この部品だけ）」が出ます。時間の帯で長さを見ながら、帯の端を引っぱって秒数を詰められます。", MessageType.None);
        if(Application.isPlaying && Selection.activeGameObject != null)
        {
            var seq = Selection.activeGameObject.GetComponent<EventSequence>();
            if(seq != null && GUILayout.Button("選んだ流れを最初から流す")) { var m = PlayerSwitchManager.Instance; seq.PlayFrom(m != null ? m.CurrentPlayer : null, 0); }
        }

        // ---- 確かめの下書き ----
        EditorGUILayout.Space(8);
        Header("確かめの下書き（テストシナリオ）");
        EditorGUILayout.HelpBox("このシーンの場面（着いた・調べる・入る・条件）と出口から、テストシナリオの下書きを Tests/Scenarios/_drafts/<シーン>.txt に作ります。立つ位置・キー・会話を送る・終わったフラグ・ロードの確かめまで入ります。直してから Tests/Scenarios/ へ移してください。", MessageType.None);
        if(GUILayout.Button("下書きを作る"))
        {
            string p = ScenarioDraft.Write(scene);
            ShowNotification(new GUIContent(p));
            EditorUtility.OpenWithDefaultApp(p);
        }

        // ---- 直した値を残す ----
        EditorGUILayout.Space(8);
        Header("再生中に直した値を残す");
        EditorGUILayout.HelpBox("再生中に光・色・場所の雰囲気・イベントの部品の値（待つ秒数など）・構図・小物の位置を直したら、その物を選んで「残す」。再生を止めた直後にシーンへ書き戻します（Undo できる。保存はしない）。", MessageType.None);
        using(new EditorGUI.DisabledScope(!Application.isPlaying || Selection.activeGameObject == null))
        {
            if(GUILayout.Button("選んだ物の値を残す")) { ShowNotification(new GUIContent("覚えた " + PlayKeep.KeepSelection())); }
        }
        List<string> pending = PlayKeep.PendingLabels();
        if(pending.Count > 0)
        {
            foreach(string s in pending) { EditorGUILayout.LabelField("・" + s, EditorStyles.miniLabel); }
            if(GUILayout.Button("残すのをやめる（全部）")) { PlayKeep.Clear(); }
        }
    }
}
