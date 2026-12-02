/*********************************************************************/
// * \file   FlagQuickTools.cs
// * \brief  フラグをその場で作る（欄の横の「＋」）・シーンでどこが立てて／見ているかを集める（シーンの作業台 段階 1）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// フラグをその場で作る・使っている所を集める
/// </summary>
public static class FlagQuickTools
{
    public const string Folder = "Assets/Data/Flags";

    /// <summary> フラグの名前の頭（シーンごとに覚える。既定はシーン名から「Stage」を除いた物） </summary>
    public static string Prefix(Scene scene)
    {
        string def = scene.IsValid() ? scene.name.Replace("Stage", "") : "";
        if(!scene.IsValid() || string.IsNullOrEmpty(scene.path)) { return def; }
        return EditorPrefs.GetString("CT.FlagPrefix." + scene.path, def);
    }

    public static void SetPrefix(Scene scene, string prefix)
    {
        if(scene.IsValid() && !string.IsNullOrEmpty(scene.path)) { EditorPrefs.SetString("CT.FlagPrefix." + scene.path, prefix); }
    }

    /// <summary> 「Flag_&lt;頭&gt;_&lt;名前&gt;」を作る（あればそれを返す） </summary>
    public static GameFlag Create(string prefix, string name, string memo, bool saved)
    {
        string id = "Flag_" + (string.IsNullOrEmpty(prefix) ? "" : prefix.Trim() + "_") + name.Trim();
        string path = Folder + "/" + id + ".asset";
        var flag = AssetDatabase.LoadAssetAtPath<GameFlag>(path);
        if(flag != null) { return flag; }
        if(!AssetDatabase.IsValidFolder("Assets/Data")) { AssetDatabase.CreateFolder("Assets", "Data"); }
        if(!AssetDatabase.IsValidFolder(Folder)) { AssetDatabase.CreateFolder("Assets/Data", "Flags"); }
        flag = ScriptableObject.CreateInstance<GameFlag>();
        AssetDatabase.CreateAsset(flag, path);
        var so = new SerializedObject(flag);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("memo").stringValue = memo ?? "";
        so.FindProperty("saved").boolValue = saved;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return flag;
    }

    /// <summary> シーンの中でフラグを使っている所 </summary>
    public class Use
    {
        public GameFlag flag;
        public readonly List<Component> sets = new List<Component>();
        public readonly List<Component> reads = new List<Component>();
    }

    /// <summary> シーンのコンポーネントの保存される欄からフラグを集める（部品「フラグを設定」は立てる、ほかは見る） </summary>
    public static List<Use> Collect(Scene scene)
    {
        var map = new Dictionary<GameFlag, Use>();
        if(!scene.IsValid()) { return new List<Use>(); }
        foreach(GameObject root in scene.GetRootGameObjects())
        {
            foreach(MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if(mb == null) { continue; }
                bool sets = mb is SetFlagEventAction;
                var so = new SerializedObject(mb);
                SerializedProperty p = so.GetIterator();
                while(p.Next(true))
                {
                    if(p.propertyType != SerializedPropertyType.ObjectReference) { continue; }
                    var f = p.objectReferenceValue as GameFlag;
                    if(f == null) { continue; }
                    if(!map.TryGetValue(f, out Use u)) { u = new Use { flag = f }; map[f] = u; }
                    List<Component> list = sets ? u.sets : u.reads;
                    if(!list.Contains(mb)) { list.Add(mb); }
                }
            }
        }
        var result = new List<Use>(map.Values);
        result.Sort((a, b) => string.CompareOrdinal(a.flag.name, b.flag.name));
        return result;
    }
}

/// <summary>
/// フラグの欄の横に「＋」（空のとき。押すと名前を入れてその場で作って入れる）
/// </summary>
[CustomPropertyDrawer(typeof(GameFlag))]
public class GameFlagQuickDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if(property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue != null)
        {
            // PropertyField だとこの描き方がまた呼ばれるので、ObjectField で描く
            EditorGUI.ObjectField(position, property, typeof(GameFlag), label);
            return;
        }
        const float w = 22f;
        var field = new Rect(position.x, position.y, position.width - w - 2f, position.height);
        var button = new Rect(position.xMax - w, position.y, w, EditorGUIUtility.singleLineHeight);
        EditorGUI.ObjectField(field, property, typeof(GameFlag), label);
        if(GUI.Button(button, new GUIContent("＋", "フラグをその場で作って入れる（Flag_<シーン>_<名前>）")))
        {
            Object owner = property.serializedObject.targetObject;
            string path = property.propertyPath;
            Scene scene = owner is Component c ? c.gameObject.scene : SceneManager.GetActiveScene();
            PopupWindow.Show(button, new FlagCreatePopup(scene, flag =>
            {
                var so = new SerializedObject(owner);
                SerializedProperty p = so.FindProperty(path);
                if(p == null) { return; }
                p.objectReferenceValue = flag;
                so.ApplyModifiedProperties();
            }));
        }
    }
}

/// <summary> フラグの名前を入れる小さな窓 </summary>
public class FlagCreatePopup : PopupWindowContent
{
    private readonly Scene scene;
    private readonly System.Action<GameFlag> done;
    private string prefix;
    private string name = "";
    private string memo = "";
    private bool saved = true;

    public FlagCreatePopup(Scene scene, System.Action<GameFlag> done)
    {
        this.scene = scene; this.done = done;
        prefix = FlagQuickTools.Prefix(scene);
    }

    public override Vector2 GetWindowSize() => new Vector2(320f, 120f);

    public override void OnGUI(Rect rect)
    {
        prefix = EditorGUILayout.TextField("頭（シーン）", prefix);
        GUI.SetNextControlName("flagName");
        name = EditorGUILayout.TextField("名前", name);
        memo = EditorGUILayout.TextField("メモ", memo);
        saved = EditorGUILayout.Toggle("セーブする", saved);
        EditorGUI.FocusTextInControl("flagName");
        string id = "Flag_" + (prefix == "" ? "" : prefix + "_") + name;
        using(new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(name)))
        {
            if(GUILayout.Button("作って入れる：" + id) || (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return && !string.IsNullOrWhiteSpace(name)))
            {
                FlagQuickTools.SetPrefix(scene, prefix);
                GameFlag f = FlagQuickTools.Create(prefix, name, memo, saved);
                done?.Invoke(f);
                editorWindow.Close();
            }
        }
    }
}
