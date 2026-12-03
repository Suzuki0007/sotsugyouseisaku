/*********************************************************************/
// * \file   ScriptStage.cs
// * \brief  台本から場面を作る・場面を台本に書き戻す（会話の CSV の「#!」の行に書いた命令 ⇄ 場面の流れ。シーンの作業台 段階 4）
// *
// * \author uh
/*********************************************************************/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 台本 ⇄ 場面（書き方は Docs/シーンの作業台の使い方.md の 7 章）
/// </summary>
///
/// ・会話の CSV の中に「#! 場面 ID きっかけ ...」〜「#! 場面おわり」を書くと、その間が 1 つの場面になる
/// ・間の会話（会話 ID の行）は「会話」の部品に、「#! 部品の名前 項目=値 ...」はその部品になる（どの部品も名前で書ける）
/// ・「#! 会話を選ぶ」〜「#! 選ぶおわり」の間は、「#? 優先=2 一度だけ 条件=フラグ:ON」を前に置いた会話が候補になる
/// ・場面の流れを Inspector で直したら「台本に書き戻す」で、その場面の行を作り直す（会話の文はそのまま）
public static class ScriptStage
{
    public const string BeginWord = "場面";
    public const string EndWord = "場面おわり";
    public const string PickWord = "会話を選ぶ";
    public const string PickEndWord = "選ぶおわり";

    //=====================================================================
    // 読む
    //=====================================================================

    /// <summary> CSV の 1 行（"" の中の改行はつなげる） </summary>
    public class Row
    {
        public string raw;            // ファイルの中の文字そのまま（改行なし）
        public List<string> cells;
        public bool IsCommand => raw.TrimStart().StartsWith("#!");
        public bool IsOption => raw.TrimStart().StartsWith("#?");
        public bool IsMemo => raw.TrimStart().StartsWith("#") && !IsCommand && !IsOption;
        public string Id => cells.Count > 0 ? cells[0].Trim() : "";
        public string CommandText { get { string s = raw.TrimStart().Substring(2); int c = s.IndexOf(" #"); if(c >= 0) { s = s.Substring(0, c); } return s.Trim().TrimEnd(','); } }
    }

    /// <summary> 場面の中の 1 つ </summary>
    public class Step
    {
        public string talkId;                // 会話（この CSV の会話 ID）
        public string command;               // 部品の名前
        public List<string> args = new List<string>();
        public List<(string options, string talkId)> pick;   // 会話を選ぶ
        public int rowIndex;
    }

    /// <summary> 台本の場面 1 つ </summary>
    public class Block
    {
        public string id;
        public List<string> header = new List<string>();
        public List<Step> steps = new List<Step>();
        public int beginRow, endRow;         // 行の番号（endRow は「場面おわり」の行。なければ -1）
        public List<string> errors = new List<string>();
    }

    /// <summary> CSV を行に分ける </summary>
    public static List<Row> ReadRows(string csvPath)
    {
        string text = DialogueCsv.ReadText(Path.GetFullPath(csvPath)).Replace("\r\n", "\n");
        var rows = new List<Row>();
        var sb = new StringBuilder();
        bool quoted = false;
        foreach(string line in text.Split('\n'))
        {
            if(sb.Length > 0) { sb.Append('\n'); }
            sb.Append(line);
            foreach(char c in line) { if(c == '"') { quoted = !quoted; } }
            if(quoted) { continue; }
            string raw = sb.ToString();
            sb.Clear();
            var parsed = DialogueCsv.Parse(raw + "\n");
            rows.Add(new Row { raw = raw, cells = parsed.Count > 0 ? parsed[0] : new List<string>() });
        }
        // 最後の空行（ファイルの終わりの改行）を落とす
        while(rows.Count > 0 && rows[rows.Count - 1].raw.Length == 0) { rows.RemoveAt(rows.Count - 1); }
        return rows;
    }

    /// <summary> 命令の行を言葉に分ける（"" で囲むと空白を含められる） </summary>
    public static List<string> Words(string s)
    {
        var list = new List<string>();
        var sb = new StringBuilder();
        bool q = false;
        foreach(char c in s)
        {
            if(c == '"') { q = !q; continue; }
            if(!q && (c == ' ' || c == '\t' || c == '　')) { if(sb.Length > 0) { list.Add(sb.ToString()); sb.Clear(); } continue; }
            sb.Append(c);
        }
        if(sb.Length > 0) { list.Add(sb.ToString()); }
        return list;
    }

    /// <summary> 台本の場面を全部読む </summary>
    public static List<Block> ReadBlocks(List<Row> rows)
    {
        var blocks = new List<Block>();
        Block cur = null;
        Step pick = null;
        string pendingOption = null;
        for(int i = 0; i < rows.Count; i++)
        {
            Row r = rows[i];
            if(r.IsMemo || r.raw.Trim().Length == 0 || r.raw.Trim().Trim(',').Length == 0) { continue; }
            if(r.IsCommand)
            {
                List<string> w = Words(r.CommandText);
                if(w.Count == 0) { continue; }
                if(w[0] == BeginWord)
                {
                    if(cur != null) { cur.errors.Add((i + 1) + " 行目：前の場面「" + cur.id + "」に「#! 場面おわり」がありません"); cur.endRow = -1; }
                    cur = new Block { id = w.Count > 1 ? w[1] : "名前なし", beginRow = i, endRow = -1 };
                    for(int k = 2; k < w.Count; k++) { cur.header.Add(w[k]); }
                    blocks.Add(cur);
                    pick = null;
                    continue;
                }
                if(cur == null) { continue; }   // 場面の外の命令は使わない
                if(w[0] == EndWord) { cur.endRow = i; cur = null; pick = null; continue; }
                if(w[0] == PickWord) { pick = new Step { command = PickWord, pick = new List<(string, string)>(), rowIndex = i }; cur.steps.Add(pick); continue; }
                if(w[0] == PickEndWord) { pick = null; continue; }
                var st = new Step { command = w[0], rowIndex = i };
                for(int k = 1; k < w.Count; k++) { st.args.Add(w[k]); }
                cur.steps.Add(st);
                continue;
            }
            if(cur == null) { continue; }
            if(r.IsOption) { pendingOption = r.CommandText; continue; }
            // 会話の行（ID がある行が会話の始まり。ID のない行は続き）
            if(r.Id.Length == 0) { continue; }
            if(pick != null) { pick.pick.Add((pendingOption ?? "", r.Id)); pendingOption = null; }
            else { cur.steps.Add(new Step { talkId = r.Id, rowIndex = i }); }
        }
        if(cur != null) { cur.errors.Add("場面「" + cur.id + "」に「#! 場面おわり」がありません（ファイルの終わりまでを場面にしました）"); }
        return blocks;
    }

    //=====================================================================
    // 台本 → 場面
    //=====================================================================

    /// <summary> 会話の CSV を取り込み、台本の場面を開いているシーンに作る（only が空でなければその場面だけ）。結果の説明を返す </summary>
    public static string Build(string csvPath, Scene scene, string only = null)
    {
        DialogueCsv.Import(csvPath, false);
        List<Row> rows = ReadRows(csvPath);
        List<Block> blocks = ReadBlocks(rows);
        var log = new StringBuilder();
        int made = 0;
        foreach(Block b in blocks)
        {
            if(!string.IsNullOrEmpty(only) && b.id != only) { continue; }
            foreach(string e in b.errors) { log.Append("⚠ ").Append(e).Append('\n'); }
            string res = BuildBlock(b, csvPath, scene, log);
            if(res != null) { made++; }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        return "場面 " + made + " こを作りました\n" + log;
    }

    private static string DialogueFolder(string csvPath) => Path.GetDirectoryName(csvPath).Replace('\\', '/') + "/" + Path.GetFileNameWithoutExtension(csvPath);

    private static GameObject FindMoment(Scene scene, string id)
    {
        foreach(GameObject root in scene.GetRootGameObjects())
        {
            foreach(SceneMoment m in root.GetComponentsInChildren<SceneMoment>(true)) { if(m.name == "場面：" + id) { return m.gameObject; } }
        }
        return null;
    }

    private static string BuildBlock(Block b, string csvPath, Scene scene, StringBuilder log)
    {
        GameObject go = FindMoment(scene, b.id);
        if(go == null)
        {
            Transform root = null;
            foreach(GameObject g in scene.GetRootGameObjects()) { if(g.name == SceneMomentTemplates.RootName) { root = g.transform; } }
            if(root == null) { var r = new GameObject(SceneMomentTemplates.RootName); SceneManager.MoveGameObjectToScene(r, scene); root = r.transform; }
            go = new GameObject("場面：" + b.id);
            go.transform.SetParent(root, false);
            Vector3 pos = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
            go.transform.position = new Vector3(pos.x, pos.y, 0.0f);
            Undo.RegisterCreatedObjectUndo(go, "台本から場面");
            log.Append("＋ 場面「").Append(b.id).Append("」を作りました\n");
        }
        EventSequence seq = go.GetComponent<EventSequence>();
        if(seq == null) { seq = go.AddComponent<EventSequence>(); var so = new SerializedObject(seq); so.FindProperty("lockPlayer").boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); }
        SceneMoment m = go.GetComponent<SceneMoment>();
        if(m == null) { m = go.AddComponent<SceneMoment>(); }
        ApplyHeader(b, m, scene, log);

        // 流れを作り直す（今の部品は消す。Inspector で直した値は、先に「台本に書き戻す」で台本へ）
        foreach(EventAction a in go.GetComponents<EventAction>()) { Undo.DestroyObjectImmediate(a); }
        string folder = DialogueFolder(csvPath);
        foreach(Step st in b.steps)
        {
            if(st.talkId != null)
            {
                var data = AssetDatabase.LoadAssetAtPath<DialogueData>(folder + "/" + st.talkId + ".asset");
                if(data == null) { log.Append("⚠ 「").Append(b.id).Append("」：会話「").Append(st.talkId).Append("」がありません\n"); continue; }
                AddTalk(go, data);
                continue;
            }
            if(st.pick != null)
            {
                var pickAction = Undo.AddComponent<TalkPickEventAction>(go);
                foreach((string options, string talkId) in st.pick)
                {
                    var data = AssetDatabase.LoadAssetAtPath<DialogueData>(folder + "/" + talkId + ".asset");
                    if(data == null) { log.Append("⚠ 「").Append(b.id).Append("」：候補の会話「").Append(talkId).Append("」がありません\n"); continue; }
                    var c = new TalkPickEventAction.Candidate { talk = data };
                    foreach(string w in Words(options))
                    {
                        if(w == "一度だけ") { c.once = true; }
                        else if(w.StartsWith("優先=")) { int.TryParse(w.Substring(3), out c.priority); }
                        else if(w.StartsWith("条件=")) { c.condition = ParseCondition(w.Substring(3), log, b.id); }
                    }
                    pickAction.Candidates.Add(c);
                }
                EditorUtility.SetDirty(pickAction);
                continue;
            }
            AddCommand(go, st, scene, log, b.id);
        }
        EditorUtility.SetDirty(go);
        return go.name;
    }

    private static void AddTalk(GameObject go, DialogueData data)
    {
        var a = Undo.AddComponent<DialogueEventAction>(go);
        var so = new SerializedObject(a);
        so.FindProperty("dialogueData").objectReferenceValue = data;
        so.FindProperty("closeMode").enumValueIndex = 0;
        so.FindProperty("waitUntilClosed").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary> 場面の見出し：きっかけ・一度だけ／何度でも・フラグ=・条件=・セーブしない・場所=・範囲=・案内= </summary>
    private static void ApplyHeader(Block b, SceneMoment m, Scene scene, StringBuilder log)
    {
        Undo.RecordObject(m, "台本から場面");
        m.Once = true; m.AutoSave = true; m.Condition.flags.Clear();
        Vector2? area = null;
        foreach(string w in b.header)
        {
            switch(w)
            {
                case "着いたとき": m.TriggerKind = SceneMoment.Trigger.Arrive; continue;
                case "入ったとき": m.TriggerKind = SceneMoment.Trigger.EnterArea; continue;
                case "調べたとき": m.TriggerKind = SceneMoment.Trigger.Interact; continue;
                case "条件で": case "条件を満たしたとき": m.TriggerKind = SceneMoment.Trigger.ConditionMet; continue;
                case "一度だけ": m.Once = true; continue;
                case "何度でも": m.Once = false; continue;
                case "セーブしない": m.AutoSave = false; continue;
            }
            int eq = w.IndexOf('=');
            if(eq < 0) { log.Append("⚠ 「").Append(b.id).Append("」：見出しの「").Append(w).Append("」がわかりません\n"); continue; }
            string key = w.Substring(0, eq), val = w.Substring(eq + 1);
            switch(key)
            {
                case "フラグ":
                    m.DoneFlag = FindAsset<GameFlag>(val);
                    if(m.DoneFlag == null) { m.DoneFlag = FlagQuickTools.Create("", val.StartsWith("Flag_") ? val.Substring(5) : val, "台本の場面「" + b.id + "」が終わった", true); log.Append("＋ フラグ ").Append(m.DoneFlag.name).Append(" を作りました\n"); }
                    break;
                case "条件": m.Condition.flags.AddRange(ParseCondition(val, log, b.id).flags); break;
                case "場所":
                    GameObject at = FindInScene(scene, val);
                    if(at != null) { m.transform.position = at.transform.position; } else { log.Append("⚠ 「").Append(b.id).Append("」：場所「").Append(val).Append("」がシーンにありません\n"); }
                    break;
                case "範囲":
                    string[] xy = val.Split('x', '×');
                    if(xy.Length == 2 && float.TryParse(xy[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float ax) && float.TryParse(xy[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float ay)) { area = new Vector2(ax, ay); }
                    break;
                case "案内": m.PromptText = val; break;
                case "待つ": if(float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float d)) { m.Delay = d; } break;
                default: log.Append("⚠ 「").Append(b.id).Append("」：見出しの「").Append(key).Append("」がわかりません\n"); break;
            }
        }
        bool needsArea = m.TriggerKind == SceneMoment.Trigger.EnterArea || m.TriggerKind == SceneMoment.Trigger.Interact;
        var box = m.GetComponent<BoxCollider2D>();
        if(needsArea && box == null) { box = Undo.AddComponent<BoxCollider2D>(m.gameObject); box.isTrigger = true; box.size = m.TriggerKind == SceneMoment.Trigger.Interact ? new Vector2(1.4f, 1.2f) : new Vector2(2.0f, 2.0f); }
        if(box != null && area.HasValue) { box.size = area.Value; box.isTrigger = true; }
        EditorUtility.SetDirty(m);
    }

    /// <summary> 条件：「Flag_A:ON|Flag_B:OFF」 </summary>
    private static GameCondition ParseCondition(string s, StringBuilder log, string id)
    {
        var c = new GameCondition();
        foreach(string part in s.Split('|'))
        {
            if(part.Trim().Length == 0) { continue; }
            string[] kv = part.Split(':');
            GameFlag f = FindAsset<GameFlag>(kv[0].Trim());
            if(f == null) { log.Append("⚠ 「").Append(id).Append("」：フラグ「").Append(kv[0]).Append("」がありません\n"); continue; }
            bool on = kv.Length < 2 || kv[1].Trim().ToUpperInvariant() != "OFF";
            c.flags.Add(new FlagCondition { flag = f, state = on ? FlagCondition.State.On : FlagCondition.State.Off });
        }
        return c;
    }

    //=====================================================================
    // 部品と項目（名前で）
    //=====================================================================

    /// <summary> 部品の日本語名（またはクラス名）から型 </summary>
    public static Type ActionType(string name)
    {
        foreach(Type t in EventActionCatalog.AllTypes())
        {
            if(EventActionCatalog.NameOf(t) == name || t.Name == name || t.Name == name + "EventAction") { return t; }
        }
        return null;
    }

    /// <summary> Label のない項目の日本語の呼び名（台本で書く名前 → 変数の名前） </summary>
    private static readonly Dictionary<string, string> Alias = new Dictionary<string, string>
    {
        { "表示", "show" }, { "隠す", "hide" },
    };

    /// <summary> 台本に出す項目（Inspector に出る一番上の段の項目） </summary>
    private static List<SerializedProperty> Fields(SerializedObject so)
    {
        var list = new List<SerializedProperty>();
        SerializedProperty p = so.GetIterator();
        bool enter = true;
        while(p.NextVisible(enter))
        {
            enter = false;
            if(p.name == "m_Script") { continue; }
            list.Add(p.Copy());
        }
        return list;
    }

    /// <summary> 項目の名前（Label があればその文字、なければ変数の名前） </summary>
    public static string FieldName(Type owner, SerializedProperty p)
    {
        for(Type t = owner; t != null && t != typeof(MonoBehaviour); t = t.BaseType)
        {
            FieldInfo f = t.GetField(p.name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if(f == null) { continue; }
            var label = f.GetCustomAttribute<LabelAttribute>();
            if(label != null) { return label.label.Replace(" ", "").Replace("　", ""); }
            foreach(var kv in Alias) { if(kv.Value == p.name) { return kv.Key; } }
            return p.name;
        }
        return p.name;
    }

    /// <summary> 台本の 1 行（#! 部品の名前 値 …）から、部品を go の流れの最後に足す（演出の型から使う） </summary>
    public static void AddFromLine(GameObject go, string line, Scene scene, StringBuilder log)
    {
        string s = line.TrimStart();
        if(s.StartsWith("#!")) { s = s.Substring(2); }
        int c = s.IndexOf(" #"); if(c >= 0) { s = s.Substring(0, c); }
        List<string> w = Words(s.Trim());
        if(w.Count == 0) { return; }
        var st = new Step { command = w[0] };
        for(int k = 1; k < w.Count; k++) { st.args.Add(w[k]); }
        AddCommand(go, st, scene, log, go.name);
    }

    private static void AddCommand(GameObject go, Step st, Scene scene, StringBuilder log, string id)
    {
        Type t = ActionType(st.command);
        if(t == null) { log.Append("⚠ 「").Append(id).Append("」：部品「").Append(st.command).Append("」がありません（").Append(st.rowIndex + 1).Append(" 行目）\n"); return; }
        var a = (EventAction)Undo.AddComponent(go, t);
        var so = new SerializedObject(a);
        if(a is DialogueEventAction) { so.FindProperty("closeMode").enumValueIndex = 0; so.FindProperty("waitUntilClosed").boolValue = true; }
        List<SerializedProperty> fields = Fields(so);
        int pos = 0;
        foreach(string arg in st.args)
        {
            int eq = arg.IndexOf('=');
            SerializedProperty target = null;
            string val = arg;
            if(eq > 0)
            {
                string key = arg.Substring(0, eq);
                val = arg.Substring(eq + 1);
                if(Alias.TryGetValue(key, out string alias)) { key = alias; }
                foreach(SerializedProperty f in fields) { if(FieldName(t, f) == key || f.name == key || f.displayName == key) { target = f; break; } }
                if(target == null) { log.Append("⚠ 「").Append(id).Append("」：部品「").Append(st.command).Append("」に項目「").Append(key).Append("」がありません\n"); continue; }
            }
            else
            {
                // 「=」のない値は、上の項目から順に入れる
                if(pos >= fields.Count) { log.Append("⚠ 「").Append(id).Append("」：部品「").Append(st.command).Append("」の値「").Append(arg).Append("」が多すぎます\n"); continue; }
                target = fields[pos++];
            }
            if(!SetValue(target, val, scene, out string err)) { log.Append("⚠ 「").Append(id).Append("」：「").Append(st.command).Append(" ").Append(arg).Append("」：").Append(err).Append('\n'); }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static bool SetValue(SerializedProperty p, string v, Scene scene, out string err)
    {
        err = "";
        var inv = CultureInfo.InvariantCulture;
        switch(p.propertyType)
        {
            case SerializedPropertyType.Float: if(float.TryParse(v, NumberStyles.Float, inv, out float f)) { p.floatValue = f; return true; } err = "数ではありません"; return false;
            case SerializedPropertyType.Integer: if(int.TryParse(v, out int n)) { p.intValue = n; return true; } err = "整数ではありません"; return false;
            case SerializedPropertyType.Boolean: p.boolValue = v == "ON" || v == "はい" || v == "true" || v == "オン"; return true;
            case SerializedPropertyType.String: p.stringValue = v; return true;
            case SerializedPropertyType.Enum:
                for(int i = 0; i < p.enumDisplayNames.Length; i++) { if(p.enumDisplayNames[i] == v || p.enumNames[i] == v) { p.enumValueIndex = i; return true; } }
                err = "選べる値：" + string.Join("／", p.enumDisplayNames); return false;
            case SerializedPropertyType.Vector2:
            {
                string[] xy = v.Split(';');
                if(xy.Length == 2 && float.TryParse(xy[0], NumberStyles.Float, inv, out float x) && float.TryParse(xy[1], NumberStyles.Float, inv, out float y)) { p.vector2Value = new Vector2(x, y); return true; }
                err = "「x;y」で書きます"; return false;
            }
            case SerializedPropertyType.Color:
                if(ColorUtility.TryParseHtmlString(v.StartsWith("#") ? v : "#" + v, out Color c)) { p.colorValue = c; return true; }
                err = "色は #RRGGBB"; return false;
            case SerializedPropertyType.ObjectReference:
            {
                UnityEngine.Object o = FindObject(p, v, scene);
                if(o == null && v != "なし") { err = "「" + v + "」が見つかりません"; return false; }
                p.objectReferenceValue = o; return true;
            }
            case SerializedPropertyType.Generic:
                if(p.isArray && p.arrayElementType.StartsWith("PPtr"))
                {
                    string[] parts = v.Split('|');
                    p.arraySize = parts.Length;
                    for(int i = 0; i < parts.Length; i++)
                    {
                        SerializedProperty e = p.GetArrayElementAtIndex(i);
                        UnityEngine.Object o = FindObject(e, parts[i], scene);
                        if(o == null) { err += "「" + parts[i] + "」が見つかりません "; }
                        e.objectReferenceValue = o;
                    }
                    return err == "";
                }
                err = "この項目は台本では書けません（Inspector で）"; return false;
        }
        err = "この項目は台本では書けません（Inspector で）";
        return false;
    }

    /// <summary> 項目の型に合わせて探す：シーンの物（GameObject・部品）は名前で、アセットは名前で </summary>
    private static UnityEngine.Object FindObject(SerializedProperty p, string name, Scene scene)
    {
        Type t = FieldType(p);
        if(t == null) { return null; }
        if(t == typeof(GameObject) || typeof(Component).IsAssignableFrom(t))
        {
            GameObject g = FindInScene(scene, name);
            if(g == null) { return null; }
            if(t == typeof(GameObject)) { return g; }
            return g.GetComponent(t);
        }
        return FindAsset(t, name);
    }

    private static Type FieldType(SerializedProperty p)
    {
        // "PPtr<$GameObject>" の形から
        string s = p.type;
        int a = s.IndexOf('$'), b = s.LastIndexOf('>');
        if(a < 0 || b < a) { return null; }
        string tn = s.Substring(a + 1, b - a - 1);
        foreach(Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            foreach(string ns in new[] { "", "UnityEngine.", "UnityEngine.Tilemaps.", "UnityEngine.Rendering.Universal." })
            {
                Type t = asm.GetType(ns + tn);
                if(t != null && typeof(UnityEngine.Object).IsAssignableFrom(t)) { return t; }
            }
        }
        return null;
    }

    public static GameObject FindInScene(Scene scene, string name)
    {
        foreach(GameObject root in scene.GetRootGameObjects())
        {
            foreach(Transform t in root.GetComponentsInChildren<Transform>(true)) { if(t.name == name) { return t.gameObject; } }
        }
        return null;
    }

    public static T FindAsset<T>(string name) where T : UnityEngine.Object => (T)FindAsset(typeof(T), name);

    private static UnityEngine.Object FindAsset(Type t, string name)
    {
        foreach(string guid in AssetDatabase.FindAssets(name + " t:" + t.Name))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if(Path.GetFileNameWithoutExtension(path) != name) { continue; }
            UnityEngine.Object o = AssetDatabase.LoadAssetAtPath(path, t);
            if(o != null) { return o; }
        }
        return null;
    }

    //=====================================================================
    // 場面 → 台本（書き戻す）
    //=====================================================================

    /// <summary> 場面の流れを台本の行にする（会話の行は、この場面の中にある物はそのまま、外にある物は「#! 会話 会話データ=ID」） </summary>
    public static List<string> ToLines(SceneMoment m, string csvPath, List<Row> rows, Block old)
    {
        string id = m.name.StartsWith("場面：") ? m.name.Substring(3) : m.name;
        var lines = new List<string>();
        var head = new StringBuilder("#! " + BeginWord + " " + id + " ");
        head.Append(m.TriggerKind == SceneMoment.Trigger.Arrive ? "着いたとき" : m.TriggerKind == SceneMoment.Trigger.EnterArea ? "入ったとき" : m.TriggerKind == SceneMoment.Trigger.Interact ? "調べたとき" : "条件で");
        head.Append(m.Once ? " 一度だけ" : " 何度でも");
        if(m.DoneFlag != null) { head.Append(" フラグ=").Append(m.DoneFlag.name); }
        string cond = CondText(m.Condition);
        if(cond != "") { head.Append(" 条件=").Append(cond); }
        if(!m.AutoSave) { head.Append(" セーブしない"); }
        if(m.Delay > 0.0f) { head.Append(" 待つ=").Append(m.Delay.ToString(CultureInfo.InvariantCulture)); }
        if(m.TriggerKind == SceneMoment.Trigger.Interact && m.PromptText != "調べる") { head.Append(" 案内=").Append(Quote(m.PromptText)); }
        var box = m.GetComponent<BoxCollider2D>();
        if(box != null) { head.Append(" 範囲=").Append(box.size.x.ToString(CultureInfo.InvariantCulture)).Append('x').Append(box.size.y.ToString(CultureInfo.InvariantCulture)); }
        lines.Add(head.ToString());

        // この場面の中に書いてある会話の行（ID → 行）
        var inside = new Dictionary<string, List<string>>();
        if(old != null)
        {
            int end = old.endRow >= 0 ? old.endRow : rows.Count;
            string curId = null;
            for(int i = old.beginRow + 1; i < end; i++)
            {
                Row r = rows[i];
                if(r.IsCommand || r.IsOption || r.IsMemo) { curId = null; continue; }
                if(r.Id.Length > 0) { curId = r.Id; inside[curId] = new List<string>(); }
                if(curId != null) { inside[curId].Add(r.raw); }
            }
        }
        string folder = DialogueFolder(csvPath);
        foreach(EventAction a in m.GetComponents<EventAction>())
        {
            if(a is DialogueEventAction d && d.DirectData != null)
            {
                string tid = d.DirectData.name;
                if(inside.TryGetValue(tid, out List<string> talkRows)) { lines.AddRange(talkRows); inside.Remove(tid); }
                else { lines.Add("#! 会話 会話データ=" + tid); }
                continue;
            }
            if(a is TalkPickEventAction pick)
            {
                lines.Add("#! " + PickWord);
                foreach(TalkPickEventAction.Candidate c in pick.Candidates)
                {
                    if(c.talk == null) { continue; }
                    var opt = new StringBuilder("#?");
                    opt.Append(" 優先=").Append(c.priority);
                    if(c.once) { opt.Append(" 一度だけ"); }
                    string cc = CondText(c.condition);
                    if(cc != "") { opt.Append(" 条件=").Append(cc); }
                    lines.Add(opt.ToString());
                    if(inside.TryGetValue(c.talk.name, out List<string> talkRows)) { lines.AddRange(talkRows); inside.Remove(c.talk.name); }
                    else { lines.Add("#! 会話 会話データ=" + c.talk.name + "  # ⚠ 候補の会話はこの場面の中に書いてください"); }
                }
                lines.Add("#! " + PickEndWord);
                continue;
            }
            lines.Add(CommandLine(a));
        }
        // 流れから外れた会話の行も消さずに残す（メモで印を付ける）
        foreach(var kv in inside) { lines.Add("# （流れから外れた会話）"); lines.AddRange(kv.Value); }
        lines.Add("#! " + EndWord);
        return lines;
    }

    /// <summary> 部品 1 つを「#! 名前 項目=値 ...」に（初めの値と同じ項目は書かない） </summary>
    public static string CommandLine(EventAction a)
    {
        Type t = a.GetType();
        var sb = new StringBuilder("#! " + EventActionCatalog.NameOf(t));
        var tmp = new GameObject("tmp") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            var def = new SerializedObject(tmp.AddComponent(t));
            var cur = new SerializedObject(a);
            List<SerializedProperty> fields = Fields(cur);
            var warn = new StringBuilder();
            for(int i = 0; i < fields.Count; i++)
            {
                SerializedProperty p = fields[i];
                SerializedProperty d = def.FindProperty(p.propertyPath);
                if(d != null && SerializedProperty.DataEquals(p, d)) { continue; }
                string v = ValueText(p, out bool ok);
                if(!ok) { warn.Append(warn.Length == 0 ? "  # ⚠ " : "・").Append(FieldName(t, p)); continue; }
                // 一番上の項目は値だけ（「#! 待つ 0.8」）。ほかは「項目=値」
                if(i == 0) { sb.Append(' ').Append(Quote(v)); }
                else { sb.Append(' ').Append(FieldName(t, p)).Append('=').Append(Quote(v)); }
            }
            if(warn.Length > 0) { sb.Append(warn).Append(" は Inspector で"); }
        }
        finally { UnityEngine.Object.DestroyImmediate(tmp); }
        return sb.ToString();
    }

    private static string ValueText(SerializedProperty p, out bool ok)
    {
        ok = true;
        var inv = CultureInfo.InvariantCulture;
        switch(p.propertyType)
        {
            case SerializedPropertyType.Float: return p.floatValue.ToString("0.###", inv);
            case SerializedPropertyType.Integer: return p.intValue.ToString();
            case SerializedPropertyType.Boolean: return p.boolValue ? "ON" : "OFF";
            case SerializedPropertyType.String: return p.stringValue;
            case SerializedPropertyType.Enum: return p.enumValueIndex >= 0 && p.enumValueIndex < p.enumDisplayNames.Length ? p.enumDisplayNames[p.enumValueIndex] : p.intValue.ToString();
            case SerializedPropertyType.Vector2: return p.vector2Value.x.ToString("0.###", inv) + ";" + p.vector2Value.y.ToString("0.###", inv);
            case SerializedPropertyType.Color: return "#" + ColorUtility.ToHtmlStringRGBA(p.colorValue);
            case SerializedPropertyType.ObjectReference: return p.objectReferenceValue != null ? p.objectReferenceValue.name : "なし";
            case SerializedPropertyType.Generic:
                if(p.isArray && p.arrayElementType.StartsWith("PPtr"))
                {
                    var parts = new List<string>();
                    for(int i = 0; i < p.arraySize; i++) { var o = p.GetArrayElementAtIndex(i).objectReferenceValue; parts.Add(o != null ? o.name : "なし"); }
                    return string.Join("|", parts);
                }
                break;
        }
        ok = false;
        return "";
    }

    private static string Quote(string v) => v.IndexOfAny(new[] { ' ', '　', '\t' }) >= 0 ? "\"" + v + "\"" : v;

    private static string CondText(GameCondition c)
    {
        if(c == null) { return ""; }
        var parts = new List<string>();
        foreach(FlagCondition f in c.flags) { if(f != null && f.flag != null) { parts.Add(f.flag.name + ":" + (f.state == FlagCondition.State.On ? "ON" : "OFF")); } }
        return string.Join("|", parts);
    }

    /// <summary> 場面を台本に書き戻す（同じ ID の場面があれば置き換え、なければ CSV の最後に足す）。結果の説明を返す </summary>
    public static string WriteBack(SceneMoment m, string csvPath)
    {
        List<Row> rows = ReadRows(csvPath);
        List<Block> blocks = ReadBlocks(rows);
        string id = m.name.StartsWith("場面：") ? m.name.Substring(3) : m.name;
        Block old = blocks.Find(b => b.id == id);
        List<string> lines = ToLines(m, csvPath, rows, old);
        var outLines = new List<string>();
        foreach(Row r in rows) { outLines.Add(r.raw); }
        if(old != null)
        {
            int end = old.endRow >= 0 ? old.endRow : outLines.Count - 1;
            outLines.RemoveRange(old.beginRow, end - old.beginRow + 1);
            outLines.InsertRange(old.beginRow, lines);
        }
        else
        {
            outLines.Add("# 【場面】" + id + "（作業台から書き戻した）");
            outLines.AddRange(lines);
        }
        string nl = DialogueCsv.ReadText(Path.GetFullPath(csvPath)).Contains("\r\n") ? "\r\n" : "\n";
        DialogueCsv.WriteUtf8Bom(csvPath, string.Join(nl, outLines) + nl);
        AssetDatabase.ImportAsset(csvPath);
        return csvPath + " の場面「" + id + "」を" + (old != null ? "書き直しました" : "足しました") + "（" + lines.Count + " 行）";
    }
}
