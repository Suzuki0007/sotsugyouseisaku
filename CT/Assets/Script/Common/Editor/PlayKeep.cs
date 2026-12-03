/*********************************************************************/
// * \file   PlayKeep.cs
// * \brief  再生中に直した値を残す：選んだ物の光・色・場所の雰囲気・イベントの部品の値・構図・小物の位置を覚え、再生を止めたらシーンに書き戻す（シーンの作業台 段階 5）
// *
// * \author uh
/*********************************************************************/

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 再生中に直した値を残す（作業台の「試す」・メニューから）
/// </summary>
///
/// ・残せる物（12-02 ユーザーと決めた種類）：光（Light 2D）・色（絵の色）・場所の雰囲気（場所の色味・場所の空）・イベントの部品の値（待つ秒数など）・構図（構図の目印）・小物の位置
/// ・「残す」を押した時点の値を覚え、再生を止めた直後にシーンの同じ物へ書き戻す（Undo できる。シーンは保存しない）
[InitializeOnLoad]
public static class PlayKeep
{
    private const string Key = "CT.PlayKeep.Pending";

    [Serializable]
    private class Item
    {
        public string scenePath;
        public string objectPath;
        public string type;      // 部品の型の名前（"Transform" は位置だけ、"SpriteRenderer" は色だけ）
        public int index;        // 同じ型が 2 つ以上あるときの番号
        public string json;
        public string label;
    }

    [Serializable]
    private class ItemList { public List<Item> items = new List<Item>(); }

    static PlayKeep()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    /// <summary> 覚えている物の説明 </summary>
    public static List<string> PendingLabels()
    {
        var r = new List<string>();
        foreach(Item i in Load().items) { r.Add(i.label); }
        return r;
    }

    public static void Clear() { SessionState.EraseString(Key); }

    private static ItemList Load()
    {
        string s = SessionState.GetString(Key, "");
        if(s == "") { return new ItemList(); }
        try { return JsonUtility.FromJson<ItemList>(s) ?? new ItemList(); } catch { return new ItemList(); }
    }

    private static void SaveList(ItemList l) { SessionState.SetString(Key, JsonUtility.ToJson(l)); }

    /// <summary> 残せる部品か </summary>
    private static bool Keepable(Component c)
    {
        if(c == null) { return false; }
        if(c is EventAction) { return true; }
        string n = c.GetType().Name;
        return n == "Light2D" || n == "AreaTone" || n == "SkyArea" || n == "CameraShotPoint" || n == "LightFlicker" || n == "ColorRestoreTarget";
    }

    /// <summary> 位置を残す物か（小物・光・構図の目印） </summary>
    private static bool KeepPosition(GameObject g)
    {
        return g.GetComponent<PlacedProp>() != null || g.GetComponent<DepthProp>() != null || g.GetComponent("CameraShotPoint") != null || g.GetComponent("Light2D") != null;
    }

    /// <summary> 再生中：選んだ物の値を覚える。覚えた数を返す </summary>
    public static int KeepSelection()
    {
        if(!Application.isPlaying) { return 0; }
        ItemList list = Load();
        int n = 0;
        foreach(GameObject g in Selection.gameObjects)
        {
            if(g == null || !g.scene.IsValid() || string.IsNullOrEmpty(g.scene.path)) { continue; }
            string path = Path(g.transform);
            var counts = new Dictionary<Type, int>();
            foreach(Component c in g.GetComponents<Component>())
            {
                if(!Keepable(c)) { continue; }
                counts.TryGetValue(c.GetType(), out int idx);
                counts[c.GetType()] = idx + 1;
                Put(list, new Item { scenePath = g.scene.path, objectPath = path, type = c.GetType().Name, index = idx, json = EditorJsonUtility.ToJson(c), label = g.name + "：" + Name(c) });
                n++;
            }
            var sr = g.GetComponent<SpriteRenderer>();
            if(sr != null)
            {
                Put(list, new Item { scenePath = g.scene.path, objectPath = path, type = "SpriteRenderer", json = JsonUtility.ToJson(new ColorBox { c = sr.color }), label = g.name + "：絵の色" });
                n++;
            }
            if(KeepPosition(g))
            {
                Put(list, new Item { scenePath = g.scene.path, objectPath = path, type = "Transform", json = JsonUtility.ToJson(new PosBox { p = g.transform.localPosition }), label = g.name + "：位置" });
                n++;
            }
        }
        SaveList(list);
        return n;
    }

    [Serializable] private class ColorBox { public Color c; }
    [Serializable] private class PosBox { public Vector3 p; }

    private static string Name(Component c) => c is EventAction ? "部品「" + EventActionCatalog.NameOf(c.GetType()) + "」" : c.GetType().Name;

    private static void Put(ItemList list, Item it)
    {
        list.items.RemoveAll(x => x.scenePath == it.scenePath && x.objectPath == it.objectPath && x.type == it.type && x.index == it.index);
        list.items.Add(it);
    }

    private static string Path(Transform t)
    {
        string s = t.name;
        for(Transform p = t.parent; p != null; p = p.parent) { s = p.name + "/" + s; }
        return s;
    }

    private static void OnPlayMode(PlayModeStateChange state)
    {
        if(state == PlayModeStateChange.ExitingPlayMode) { Time.timeScale = 1.0f; }
        if(state != PlayModeStateChange.EnteredEditMode) { return; }
        ItemList list = Load();
        if(list.items.Count == 0) { return; }
        Debug.Log("[直した値を残す] " + Apply(list));
        Clear();
    }

    /// <summary> 覚えた値をシーンに書き戻す（開いているシーンだけ） </summary>
    private static string Apply(ItemList list)
    {
        int ok = 0, miss = 0;
        foreach(Item it in list.items)
        {
            Scene scene = SceneManager.GetSceneByPath(it.scenePath);
            GameObject g = scene.IsValid() && scene.isLoaded ? Find(scene, it.objectPath) : null;
            if(g == null) { miss++; continue; }
            if(it.type == "Transform")
            {
                Undo.RecordObject(g.transform, "直した値を残す");
                g.transform.localPosition = JsonUtility.FromJson<PosBox>(it.json).p;
            }
            else if(it.type == "SpriteRenderer")
            {
                var sr = g.GetComponent<SpriteRenderer>();
                if(sr == null) { miss++; continue; }
                Undo.RecordObject(sr, "直した値を残す");
                sr.color = JsonUtility.FromJson<ColorBox>(it.json).c;
            }
            else
            {
                Component c = null;
                int idx = 0;
                foreach(Component x in g.GetComponents<Component>()) { if(x != null && x.GetType().Name == it.type) { if(idx == it.index) { c = x; break; } idx++; } }
                if(c == null) { miss++; continue; }
                Undo.RecordObject(c, "直した値を残す");
                EditorJsonUtility.FromJsonOverwrite(it.json, c);
                EditorUtility.SetDirty(c);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            ok++;
        }
        return "シーンに書き戻した " + ok + "（見つからなかった " + miss + "）。保存はまだです";
    }

    private static GameObject Find(Scene scene, string path)
    {
        foreach(GameObject root in scene.GetRootGameObjects())
        {
            foreach(Transform t in root.GetComponentsInChildren<Transform>(true)) { if(Path(t) == path) { return t.gameObject; } }
        }
        return null;
    }

    [MenuItem("GameObject/再生中に直した値を残す", false, 0)]
    private static void Menu() { Debug.Log("[直した値を残す] 覚えた " + KeepSelection()); }

    [MenuItem("GameObject/再生中に直した値を残す", true)]
    private static bool MenuValid() => Application.isPlaying && Selection.activeGameObject != null;
}
