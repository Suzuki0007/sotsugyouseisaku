/*********************************************************************/
// * \file   TowerMap.cs
// * \brief  塔の地図：Build Settings の全部のシーンを開いて（保存しない）、出口のつながり・場面・仮の素材・点検の問題・テストシナリオを 1 枚にまとめる（シーンの作業台 段階 7）
// *
// * \author uh
/*********************************************************************/

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 塔の地図（情報地図）。作業台の「地図」タブと Docs/塔の地図（自動）.md
/// </summary>
public static class TowerMap
{
    public const string DocPath = "Docs/塔の地図（自動）.md";
    private const string CachePath = "Library/CT_TowerMap.json";

    [Serializable]
    public class SceneInfo
    {
        public string name;
        public string path;
        public string group;
        public List<string> exitsTo = new List<string>();
        public List<string> moments = new List<string>();
        public int legacyEvents;
        public List<string> kari = new List<string>();
        public int errors, warnings;
        public List<string> issues = new List<string>();
        public List<string> scenarios = new List<string>();
        public string modified;
    }

    [Serializable]
    public class MapData
    {
        public string built;
        public List<SceneInfo> scenes = new List<SceneInfo>();
    }

    private static MapData cache;

    /// <summary> 前に作った地図（なければ null） </summary>
    public static MapData Load()
    {
        if(cache != null) { return cache; }
        if(!File.Exists(CachePath)) { return null; }
        try { cache = JsonUtility.FromJson<MapData>(File.ReadAllText(CachePath)); } catch { cache = null; }
        return cache;
    }

    /// <summary> シーンの名前から層（まとまり） </summary>
    public static string GroupOf(string n)
    {
        if(n == "Title") { return "タイトル"; }
        if(n.StartsWith("Stage1_0") || n.StartsWith("Stage1_1")) { return "序章（浜・砂漠）"; }
        if(n.StartsWith("Stage1") || n == "Stage_1_Boss") { return "第一層"; }
        if(n.StartsWith("Stage2")) { return "第二層"; }
        if(n.StartsWith("Stage3")) { return "中庭"; }
        if(n.StartsWith("Stage4")) { return "地下"; }
        if(n.StartsWith("Stage5")) { return "三層・頂上"; }
        if(n.StartsWith("Mem")) { return "回想"; }
        return "そのほか";
    }

    /// <summary> 全部のシーンを開いて調べ、地図と文書を作る。結果の説明を返す </summary>
    public static string Build()
    {
        if(Application.isPlaying) { return "再生中は作れません"; }
        Scene active = SceneManager.GetActiveScene();
        var data = new MapData { built = DateTime.Now.ToString("yyyy-MM-dd HH:mm") };
        var opened = new List<Scene>();
        string[] scenarioFiles = Directory.Exists("Tests/Scenarios") ? Directory.GetFiles("Tests/Scenarios", "*.txt") : new string[0];
        try
        {
            foreach(EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if(!s.enabled || !File.Exists(s.path)) { continue; }
                Scene scene = SceneManager.GetSceneByPath(s.path);
                if(!scene.IsValid() || !scene.isLoaded) { scene = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Additive); opened.Add(scene); }
                SceneInfo info = Inspect(scene);
                info.modified = File.GetLastWriteTime(s.path).ToString("MM-dd HH:mm");
                foreach(string f in scenarioFiles)
                {
                    foreach(string line in File.ReadAllLines(f))
                    {
                        string l = line.Trim();
                        if(l.StartsWith("scene ") && l.Substring(6).Trim() == info.name) { info.scenarios.Add(Path.GetFileNameWithoutExtension(f)); break; }
                    }
                }
                data.scenes.Add(info);
            }
        }
        finally
        {
            foreach(Scene sc in opened) { EditorSceneManager.CloseScene(sc, true); }
            if(active.IsValid()) { SceneManager.SetActiveScene(active); }
        }
        cache = data;
        File.WriteAllText(CachePath, JsonUtility.ToJson(data, true));
        WriteDoc(data);
        int kari = 0, err = 0; foreach(SceneInfo i in data.scenes) { kari += i.kari.Count; err += i.errors; }
        return data.scenes.Count + " シーン・仮の素材 " + kari + "・点検のエラー " + err + " → " + DocPath;
    }

    /// <summary> 1 つのシーンを調べる（開いているシーン） </summary>
    public static SceneInfo Inspect(Scene scene)
    {
        var info = new SceneInfo { name = scene.name, path = scene.path, group = GroupOf(scene.name) };
        foreach(GameObject root in scene.GetRootGameObjects())
        {
            foreach(ExitLink e in root.GetComponentsInChildren<ExitLink>(true)) { if(!string.IsNullOrEmpty(e.TargetScene)) { AddOnce(info.exitsTo, e.TargetScene); } }
            foreach(SceneChangeEventAction a in root.GetComponentsInChildren<SceneChangeEventAction>(true))
            {
                string to = new SerializedObject(a).FindProperty("sceneName").stringValue;
                if(!string.IsNullOrEmpty(to)) { AddOnce(info.exitsTo, to); }
            }
            foreach(SceneChange c in root.GetComponentsInChildren<SceneChange>(true))
            {
                var p = new SerializedObject(c).FindProperty("sceneName");
                if(p != null && p.propertyType == SerializedPropertyType.String && !string.IsNullOrEmpty(p.stringValue)) { AddOnce(info.exitsTo, p.stringValue); }
            }
            foreach(SceneMoment m in root.GetComponentsInChildren<SceneMoment>(true)) { info.moments.Add(m.name); }
            info.legacyEvents += root.GetComponentsInChildren<SceneStartEvent>(true).Length + root.GetComponentsInChildren<ItemInteraction>(true).Length;
        }
        foreach(KariUse k in KariScan.Collect(scene)) { info.kari.Add(Path.GetFileName(k.assetPath)); }
        var issues = new List<SceneChecker.Issue>();
        try { SceneChecker.CheckScene(scene, issues); } catch(Exception e) { info.issues.Add("点検が止まった：" + e.Message); }
        foreach(SceneChecker.Issue i in issues)
        {
            if(i.level == SceneChecker.Level.Error) { info.errors++; info.issues.Add("✖ " + i.objectPath + "：" + i.message); }
            else if(i.level == SceneChecker.Level.Warning) { info.warnings++; info.issues.Add("⚠ " + i.objectPath + "：" + i.message); }
        }
        return info;
    }

    private static void AddOnce(List<string> list, string v) { if(!list.Contains(v)) { list.Add(v); } }

    private static void WriteDoc(MapData d)
    {
        var sb = new StringBuilder();
        sb.Append("# 塔の地図（自動）\n\n");
        sb.Append("シーンの作業台の「地図」タブ（`TowerMap.Build()`）が作る。**直接直さない。** 作った時刻：").Append(d.built).Append("\n\n");
        sb.Append("## つながり\n\n```mermaid\ngraph LR\n");
        var ids = new Dictionary<string, string>();
        for(int i = 0; i < d.scenes.Count; i++) { ids[d.scenes[i].name] = "S" + i; sb.Append("  S").Append(i).Append("[\"").Append(d.scenes[i].name).Append("\"]\n"); }
        foreach(SceneInfo s in d.scenes)
        {
            foreach(string to in s.exitsTo) { if(ids.TryGetValue(to, out string t)) { sb.Append("  ").Append(ids[s.name]).Append(" --> ").Append(t).Append('\n'); } }
        }
        sb.Append("```\n\n## シーンごと\n\n| シーン | まとまり | 行き先 | 場面 | 前の作り方のイベント | 仮の素材 | 点検 | テストシナリオ | 最後に保存 |\n|---|---|---|---|---|---|---|---|---|\n");
        foreach(SceneInfo s in d.scenes)
        {
            sb.Append("| ").Append(s.name).Append(" | ").Append(s.group).Append(" | ").Append(string.Join("・", s.exitsTo)).Append(" | ").Append(s.moments.Count).Append(" | ").Append(s.legacyEvents)
              .Append(" | ").Append(s.kari.Count).Append(" | ").Append(s.errors > 0 ? "✖" + s.errors + " " : "").Append(s.warnings > 0 ? "⚠" + s.warnings : (s.errors == 0 ? "✓" : ""))
              .Append(" | ").Append(s.scenarios.Count == 0 ? "（なし）" : string.Join("・", s.scenarios)).Append(" | ").Append(s.modified).Append(" |\n");
        }
        sb.Append("\n## 点検の問題（エラー・注意）\n\n");
        foreach(SceneInfo s in d.scenes)
        {
            if(s.issues.Count == 0) { continue; }
            sb.Append("### ").Append(s.name).Append("\n");
            foreach(string i in s.issues) { sb.Append("- ").Append(i.Replace("|", "／")).Append('\n'); }
            sb.Append('\n');
        }
        sb.Append("## 仮の素材\n\n");
        foreach(SceneInfo s in d.scenes)
        {
            if(s.kari.Count == 0) { continue; }
            sb.Append("- **").Append(s.name).Append("**：").Append(string.Join("、", s.kari)).Append('\n');
        }
        File.WriteAllText(DocPath, sb.ToString(), new UTF8Encoding(false));
    }
}

/// <summary> シーンで使っている仮の素材 1 つ </summary>
public class KariUse
{
    public string assetPath;
    public string type;          // Sprite・SeData・AudioClip など
    public string where;         // 最初に見つけた物の階層
    public string field;         // 欄の名前
    public int count;
    public Vector2Int pixelSize; // 絵の大きさ（絵のとき）
}

/// <summary>
/// 仮の素材を探す（名前に kari・placeholder・仮 を含む、または「仮」のフォルダにある絵・音・データ）
/// </summary>
public static class KariScan
{
    public static bool IsKari(string path)
    {
        if(string.IsNullOrEmpty(path) || !path.StartsWith("Assets/")) { return false; }
        string p = path.ToLowerInvariant();
        return p.Contains("/仮/") || p.Contains("kari") || p.Contains("placeholder") || p.Contains("karisozai");
    }

    public static List<KariUse> Collect(Scene scene)
    {
        var map = new Dictionary<string, KariUse>();
        void Add(UnityEngine.Object o, Component owner, string field)
        {
            if(o == null) { return; }
            // 素材（絵・音）だけ。小物のプリセットなどのデータは数えない
            if(!(o is Sprite || o is Texture || o is AudioClip || o is SeData)) { return; }
            string path = AssetDatabase.GetAssetPath(o);
            if(!IsKari(path)) { return; }
            if(!map.TryGetValue(path, out KariUse u))
            {
                u = new KariUse { assetPath = path, type = o.GetType().Name, where = PathOf(owner.transform), field = field };
                if(o is Sprite sp) { u.pixelSize = new Vector2Int(Mathf.RoundToInt(sp.rect.width), Mathf.RoundToInt(sp.rect.height)); }
                map[path] = u;
            }
            u.count++;
        }
        foreach(GameObject root in scene.GetRootGameObjects())
        {
            foreach(SpriteRenderer r in root.GetComponentsInChildren<SpriteRenderer>(true)) { Add(r.sprite, r, "絵"); }
            foreach(Image im in root.GetComponentsInChildren<Image>(true)) { Add(im.sprite, im, "絵（UI）"); }
            foreach(MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if(mb == null) { continue; }
                SerializedProperty p = new SerializedObject(mb).GetIterator();
                while(p.Next(true))
                {
                    if(p.propertyType != SerializedPropertyType.ObjectReference || p.objectReferenceValue == null) { continue; }
                    UnityEngine.Object v = p.objectReferenceValue;
                    if(v is GameObject || v is Component) { continue; }
                    Add(v, mb, mb.GetType().Name + "." + p.name);
                }
            }
        }
        var list = new List<KariUse>(map.Values);
        list.Sort((a, b) => string.CompareOrdinal(a.assetPath, b.assetPath));
        return list;
    }

    private static string PathOf(Transform t)
    {
        string s = t.name;
        for(Transform p = t.parent; p != null; p = p.parent) { s = p.name + "/" + s; }
        return s;
    }
}
