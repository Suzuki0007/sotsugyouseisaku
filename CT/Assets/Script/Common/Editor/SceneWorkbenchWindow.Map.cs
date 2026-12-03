/*********************************************************************/
// * \file   SceneWorkbenchWindow.Map.cs
// * \brief  シーンの作業台「地図」「素材」：塔の地図（全部のシーンを 1 枚に）・仮の絵と音を作る・素材のお願いを書く（段階 7）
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
    private string mapSelected = "";
    private string mapLog = "";

    // 素材
    private string kariName = "新しい物";
    private KariMaker.Shape kariShape = KariMaker.Shape.Box;
    private Color kariColor = new Color(0.62f, 0.5f, 0.38f, 1.0f);
    private Vector2 kariSize = new Vector2(1.0f, 1.0f);
    private bool kariPreset = true;
    private string soundName = "新しい音";
    private KariMaker.Sound soundKind = KariMaker.Sound.Click;
    private List<string[]> requestRows;
    private string requestScene = "";

    private static readonly string[] GroupOrder = { "タイトル", "序章（浜・砂漠）", "第一層", "第二層", "中庭", "地下", "回想", "三層・頂上", "そのほか" };

    //=====================================================================
    // 地図
    //=====================================================================

    private void MapTab(Scene scene)
    {
        Header("塔の地図");
        EditorGUILayout.HelpBox("Build Settings の全部のシーンを開いて（保存しない）、出口のつながり・場面の数・仮の素材・点検の問題・テストシナリオを 1 枚にまとめます。文書は Docs/塔の地図（自動）.md。", MessageType.None);
        using(new EditorGUI.DisabledScope(Application.isPlaying || scene.isDirty))
        {
            if(GUILayout.Button(scene.isDirty ? "シーンを保存してから作り直せます" : "地図を作り直す（全部のシーンを見る・1 分ほど）", GUILayout.Height(24)))
            {
                mapLog = TowerMap.Build();
            }
        }
        if(mapLog != "") { EditorGUILayout.LabelField(mapLog, EditorStyles.miniLabel); }
        TowerMap.MapData d = TowerMap.Load();
        if(d == null) { EditorGUILayout.HelpBox("まだ地図がありません。上のボタンで作ります。", MessageType.Info); return; }
        EditorGUILayout.LabelField("作った時刻：" + d.built + "（シーンを直したら作り直す）", EditorStyles.miniLabel);

        // ---- 箱を並べる（まとまりごとに列） ----
        var cols = new List<List<TowerMap.SceneInfo>>();
        var colNames = new List<string>();
        foreach(string g in GroupOrder)
        {
            var list = d.scenes.FindAll(s => s.group == g);
            if(list.Count == 0) { continue; }
            cols.Add(list); colNames.Add(g);
        }
        const float bw = 150.0f, bh = 58.0f, gapX = 40.0f, gapY = 10.0f, top = 20.0f;
        int maxRows = 0; foreach(var c in cols) { maxRows = Mathf.Max(maxRows, c.Count); }
        Rect area = GUILayoutUtility.GetRect(cols.Count * (bw + gapX), top + maxRows * (bh + gapY) + 8.0f, GUILayout.ExpandWidth(false));
        var rects = new Dictionary<string, Rect>();
        for(int ci = 0; ci < cols.Count; ci++)
        {
            float x = area.x + ci * (bw + gapX);
            GUI.Label(new Rect(x, area.y, bw, 18.0f), colNames[ci], EditorStyles.miniBoldLabel);
            for(int ri = 0; ri < cols[ci].Count; ri++) { rects[cols[ci][ri].name] = new Rect(x, area.y + top + ri * (bh + gapY), bw, bh); }
        }
        if(Event.current.type == EventType.Repaint)
        {
            Handles.color = new Color(1.0f, 0.7f, 0.3f, 0.8f);
            foreach(TowerMap.SceneInfo s in d.scenes)
            {
                if(!rects.TryGetValue(s.name, out Rect a)) { continue; }
                foreach(string to in s.exitsTo)
                {
                    if(!rects.TryGetValue(to, out Rect b) || to == s.name) { continue; }
                    Vector3 p0 = new Vector3(b.center.x > a.center.x ? a.xMax : a.xMin, a.center.y);
                    Vector3 p1 = new Vector3(b.center.x > a.center.x ? b.xMin : (b.center.x < a.center.x ? b.xMax : b.xMin), b.center.y);
                    if(Mathf.Approximately(a.x, b.x)) { p0 = new Vector3(a.xMax, a.center.y); p1 = new Vector3(b.xMax, b.center.y); }
                    Handles.DrawAAPolyLine(2.0f, p0, p1);
                }
            }
        }
        foreach(TowerMap.SceneInfo s in d.scenes)
        {
            if(!rects.TryGetValue(s.name, out Rect r)) { continue; }
            Color bg = s.errors > 0 ? new Color(0.75f, 0.3f, 0.3f, 0.35f) : s.warnings > 0 ? new Color(0.85f, 0.65f, 0.25f, 0.3f) : new Color(0.3f, 0.6f, 0.35f, 0.25f);
            if(s.name == mapSelected) { bg.a += 0.25f; }
            EditorGUI.DrawRect(r, bg);
            GUI.Label(new Rect(r.x + 4, r.y + 2, r.width - 8, 18), (s.name == scene.name ? "● " : "") + s.name, EditorStyles.boldLabel);
            GUI.Label(new Rect(r.x + 4, r.y + 20, r.width - 8, 16), "場面 " + s.moments.Count + "・前 " + s.legacyEvents + "・仮 " + s.kari.Count, EditorStyles.miniLabel);
            GUI.Label(new Rect(r.x + 4, r.y + 36, r.width - 8, 16), (s.errors > 0 ? "✖" + s.errors + " " : "") + (s.warnings > 0 ? "⚠" + s.warnings + " " : "") + (s.scenarios.Count == 0 ? "シナリオなし" : "シナリオ " + s.scenarios.Count), EditorStyles.miniLabel);
            if(GUI.Button(r, GUIContent.none, GUIStyle.none)) { mapSelected = s.name; }
        }

        // ---- 選んだシーン ----
        TowerMap.SceneInfo sel = d.scenes.Find(s => s.name == mapSelected);
        if(sel == null) { EditorGUILayout.LabelField("箱を押すと、そのシーンのくわしい中身が出ます。", EditorStyles.miniLabel); return; }
        EditorGUILayout.Space(6);
        using(new EditorGUILayout.HorizontalScope())
        {
            Header(sel.name + "（" + sel.group + "）");
            using(new EditorGUI.DisabledScope(Application.isPlaying || scene.isDirty || sel.name == scene.name))
            {
                if(GUILayout.Button("開く", GUILayout.Width(48))) { EditorSceneManager.OpenScene(sel.path, OpenSceneMode.Single); }
            }
        }
        EditorGUILayout.LabelField("行き先：" + (sel.exitsTo.Count == 0 ? "なし" : string.Join("・", sel.exitsTo)), EditorStyles.wordWrappedMiniLabel);
        EditorGUILayout.LabelField("場面：" + (sel.moments.Count == 0 ? "なし" : string.Join("・", sel.moments)) + "（前の作り方のイベント " + sel.legacyEvents + "）", EditorStyles.wordWrappedMiniLabel);
        EditorGUILayout.LabelField("テストシナリオ：" + (sel.scenarios.Count == 0 ? "なし" : string.Join("・", sel.scenarios)) + "　最後に保存：" + sel.modified, EditorStyles.wordWrappedMiniLabel);
        if(sel.kari.Count > 0) { EditorGUILayout.LabelField("仮の素材：" + string.Join("、", sel.kari), EditorStyles.wordWrappedMiniLabel); }
        foreach(string i in sel.issues) { EditorGUILayout.LabelField(i, EditorStyles.wordWrappedMiniLabel); }
    }

    //=====================================================================
    // 素材
    //=====================================================================

    private void AssetTab(Scene scene)
    {
        Header("仮の絵を作る");
        EditorGUILayout.HelpBox("素材が届くまでの代わりの絵を、形・色・大きさから作ります（Assets/Images/Mapchip/仮/kari_<名前>.png・64px＝1 マス・足元が基準）。小物のプリセットも作ると、小物の置き場や飾りの筆で使えます。", MessageType.None);
        kariName = EditorGUILayout.TextField("名前", kariName);
        kariShape = (KariMaker.Shape)EditorGUILayout.EnumPopup("形", kariShape);
        kariColor = EditorGUILayout.ColorField("色", kariColor);
        kariSize = EditorGUILayout.Vector2Field("大きさ（マス）", kariSize);
        kariPreset = EditorGUILayout.Toggle("小物のプリセットも作る", kariPreset);
        using(new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(kariName)))
        {
            if(GUILayout.Button("仮の絵を作る"))
            {
                Sprite sp = KariMaker.MakeSprite(kariName.Trim(), kariShape, kariColor, Mathf.Max(0.1f, kariSize.x), Mathf.Max(0.1f, kariSize.y));
                Object pick = sp;
                if(kariPreset && sp != null) { pick = KariMaker.MakePreset(kariName.Trim(), sp, kariShape); }
                EditorGUIUtility.PingObject(pick); Selection.activeObject = pick;
            }
        }

        EditorGUILayout.Space(8);
        Header("仮の音を作る");
        soundName = EditorGUILayout.TextField("名前", soundName);
        soundKind = (KariMaker.Sound)EditorGUILayout.EnumPopup("型", soundKind);
        using(new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(soundName)))
        {
            if(GUILayout.Button("仮の音を作る（wav と SeData）")) { var se = KariMaker.MakeSound(soundName.Trim(), soundKind); EditorGUIUtility.PingObject(se); Selection.activeObject = se; }
        }

        EditorGUILayout.Space(8);
        Header("素材のお願いを書く（このシーン）");
        EditorGUILayout.HelpBox("このシーンで使っている仮の絵・音（名前に kari・placeholder・仮）を集め、素材チェックリストと同じ列の行を Docs/素材のお願い（自動）/<シーン>.tsv に書きます。「どんな物が良いか」を書き足してから、チェックリストの「素材リスト」に貼ってください。", MessageType.None);
        using(new EditorGUILayout.HorizontalScope())
        {
            if(GUILayout.Button("仮の素材を調べる")) { requestRows = AssetRequest.Rows(scene); requestScene = scene.name; }
            using(new EditorGUI.DisabledScope(requestRows == null || requestRows.Count == 0))
            {
                if(GUILayout.Button("TSV に書く")) { string p = AssetRequest.Write(scene); ShowNotification(new GUIContent(p)); EditorUtility.RevealInFinder(p); }
            }
        }
        if(requestRows != null && requestScene == scene.name)
        {
            if(requestRows.Count == 0) { EditorGUILayout.LabelField("このシーンに仮の素材はありません。", EditorStyles.miniLabel); }
            foreach(string[] r in requestRows) { EditorGUILayout.LabelField("・" + r[1] + "「" + r[4] + "」 " + r[7] + (r[11].StartsWith("チェックリストにある") ? "　（チェックリストにある）" : ""), EditorStyles.wordWrappedMiniLabel); }
        }
    }
}
