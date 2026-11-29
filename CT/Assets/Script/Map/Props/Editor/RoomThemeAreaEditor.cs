/*********************************************************************/
// * \file   RoomThemeAreaEditor.cs
// * \brief  部屋のテーマの範囲の Inspector（テーマをかける）とメニュー
// *
// * \author uh
/*********************************************************************/

using UnityEditor;
using UnityEngine;

/// <summary>
/// 部屋のテーマの範囲の Inspector
/// </summary>
[CustomEditor(typeof(RoomThemeArea))]
public class RoomThemeAreaEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var a = (RoomThemeArea)target;
        if(a.Theme != null && !string.IsNullOrEmpty(a.Theme.story)) { EditorGUILayout.HelpBox(a.Theme.story, MessageType.None); }
        using(new EditorGUI.DisabledScope(a.Theme == null))
        {
            if(GUILayout.Button("テーマをかける（色味・空・霧・ちりを作り直す）", GUILayout.Height(26))) { Debug.Log("[部屋のテーマ] " + Apply(a, true)); }
        }
        EditorGUILayout.Space();
        DrawDefaultInspector();
    }

    [MenuItem("GameObject/マップの見た目/部屋のテーマの範囲", false, 52)]
    private static void Create(MenuCommand cmd)
    {
        var go = new GameObject("部屋のテーマ");
        Undo.RegisterCreatedObjectUndo(go, "部屋のテーマの範囲");
        if(cmd.context is GameObject parent) { go.transform.SetParent(parent.transform, false); }
        if(SceneView.lastActiveSceneView != null) { go.transform.position = SceneView.lastActiveSceneView.pivot; }
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(12.0f, 9.0f);
        go.AddComponent<RoomThemeArea>();
        Selection.activeGameObject = go;
    }

    /// <summary>
    /// テーマの色味・空・霧・ちりを、子「テーマ（自動）」に作り直す。レシピからも使う
    /// </summary>
    public static string Apply(RoomThemeArea a, bool undo)
    {
        RoomTheme t = a.Theme;
        if(t == null) { return "テーマが空です"; }
        Transform old = a.transform.Find(RoomThemeArea.GeneratedName);
        if(old != null) { if(undo) { Undo.DestroyObjectImmediate(old.gameObject); } else { Object.DestroyImmediate(old.gameObject); } }

        var root = new GameObject(RoomThemeArea.GeneratedName);
        root.transform.SetParent(a.transform, false);
        if(undo) { Undo.RegisterCreatedObjectUndo(root, "テーマをかける"); }

        var box = a.GetComponent<BoxCollider2D>();
        Vector2 size = Vector2.Scale(box.size, (Vector2)a.transform.lossyScale);
        Vector2 center = (Vector2)a.transform.TransformPoint(box.offset);
        System.Func<string, GameObject> Area = n =>
        {
            var g = new GameObject(n);
            g.transform.SetParent(root.transform, false);
            g.transform.position = center;
            var b = g.AddComponent<BoxCollider2D>();
            b.isTrigger = true;
            b.size = size;
            return g;
        };

        // 場所の色味
        var tone = Area("場所の色味").AddComponent<AreaTone>();
        var so = new SerializedObject(tone);
        so.FindProperty("color").colorValue = t.toneColor;
        so.FindProperty("intensity").floatValue = t.toneIntensity;
        so.FindProperty("priority").intValue = a.Priority;
        so.ApplyModifiedPropertiesWithoutUndo();

        // 場所の空（空が空欄で見え方が「シーンのまま」なら変えない＝塔の外の部屋）
        if(t.sky != null || t.skyMode != SkyArea.ModeChoice.Scene)
        {
            Area("場所の空").AddComponent<SkyArea>().Setup(t.sky, t.skyMode, false, a.Priority, 1.2f);
        }

        // 床をはう霧：範囲の下半分に、場所で決まる位置でずらして置く
        for(int i = 0; i < t.fogCount; i++)
        {
            float u = (i + 0.5f) / Mathf.Max(1, t.fogCount);
            float v = 0.2f + 0.25f * Mathf.Abs(Mathf.Sin((center.x + i * 7.3f) * 1.7f));
            var pos = new Vector3(center.x - size.x * 0.5f + size.x * u, center.y - size.y * 0.5f + size.y * v, 0.0f);
            GameObject fog = MapAirMaker.CreateFog("床をはう霧", pos, Mathf.Clamp(size.x / Mathf.Max(1, t.fogCount) * 0.18f, 0.6f, 1.2f), t.fogStrength);
            fog.transform.SetParent(root.transform, true);
        }

        // 光の中のちり
        if(t.dust)
        {
            GameObject d = MapAirMaker.CreateDust("光の中のちり", center, new Vector2(size.x * 0.6f, size.y * 0.5f), t.dustColor);
            d.transform.SetParent(root.transform, true);
        }
        EditorUtility.SetDirty(a);
        return $"「{t.name}」をかけた（色味・空・霧 {t.fogCount}・ちり {(t.dust ? 1 : 0)}）";
    }
}
