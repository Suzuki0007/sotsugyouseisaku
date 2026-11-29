/*********************************************************************/
// * \file   LightRigEditor.cs
// * \brief  光のセットの Inspector（今の明かりを状態として保存・状態を見る）と、Hierarchy 右クリックのメニュー（光のセット・ランタンを持つ範囲）
// *
// * \author uh
/*********************************************************************/

using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(LightRig))]
public class LightRigEditor : Editor
{
    private string newName = "新しい状態";

    public override void OnInspectorGUI()
    {
        var rig = (LightRig)target;
        EditorGUILayout.HelpBox("子の明かり（Light 2D）をシーンで調整してから「今の明かりを状態として保存」。状態の切り替えは部品「光のセットを切り替える」。", MessageType.Info);

        EditorGUILayout.BeginHorizontal();
        newName = EditorGUILayout.TextField("状態の名前", newName);
        if(GUILayout.Button("今の明かりを状態として保存", GUILayout.Width(190)))
        {
            Undo.RecordObject(rig, "光のセット：状態を保存");
            rig.EditorCapture(newName);
            EditorUtility.SetDirty(rig);
        }
        EditorGUILayout.EndHorizontal();

        if(rig.States.Count > 0)
        {
            EditorGUILayout.LabelField("状態を見る（エディタで明かりを切り替える）", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            for(int i = 0; i < rig.States.Count; i++)
            {
                if(i > 0 && i % 4 == 0) { EditorGUILayout.EndHorizontal(); EditorGUILayout.BeginHorizontal(); }
                if(GUILayout.Button(rig.States[i].name)) { rig.EditorPreview(i); SceneView.RepaintAll(); }
            }
            EditorGUILayout.EndHorizontal();
        }
        if(Application.isPlaying) { EditorGUILayout.LabelField("今の状態", rig.CurrentName); }
        EditorGUILayout.Space();
        DrawDefaultInspector();
    }

    //=====================================================================
    // メニュー
    //=====================================================================

    [MenuItem("GameObject/マップの見た目/光のセット（部屋の明かりの切り替え）", false, 50)]
    private static void CreateRig(MenuCommand cmd)
    {
        Vector3 pos = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
        var go = new GameObject("光のセット");
        go.transform.position = new Vector3(pos.x, pos.y, 0.0f);
        Undo.RegisterCreatedObjectUndo(go, "光のセット");
        if(cmd.context is GameObject parent) { go.transform.SetParent(parent.transform, true); }
        go.AddComponent<LightRig>();
        Selection.activeGameObject = go;
    }

    [MenuItem("GameObject/マップの見た目/ランタンを持つ範囲（暗い部屋）", false, 51)]
    private static void CreateLanternArea(MenuCommand cmd)
    {
        Vector3 pos = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
        GameObject go = CreateLanternArea("ランタンを持つ範囲", new Rect(pos.x - 6.0f, pos.y - 4.0f, 12.0f, 8.0f));
        Undo.RegisterCreatedObjectUndo(go, "ランタンを持つ範囲");
        if(cmd.context is GameObject parent) { go.transform.SetParent(parent.transform, true); }
        Selection.activeGameObject = go;
    }

    /// <summary> ランタンを持つ範囲を作る（絵は Ranpu.1） </summary>
    public static GameObject CreateLanternArea(string name, Rect rect)
    {
        var go = new GameObject(name);
        go.transform.position = new Vector3(rect.center.x, rect.center.y, 0.0f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = rect.size;
        var area = go.AddComponent<LanternArea>();
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/Mapchip/Ranpu.1.png");
        area.EditorSet(s, 0.5f, new Color(1.0f, 0.72f, 0.4f, 1.0f), 1.1f, 3.2f);
        return go;
    }
}
