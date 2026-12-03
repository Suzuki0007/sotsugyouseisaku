/*********************************************************************/
// * \file   EditPreview.cs
// * \brief  編集中に見る：再生しないで、シーンビューの真ん中の場所の色味（光）と、選んだ構図をゲームビューに出す（シーンの作業台 段階 6）
// *
// * \author uh
/*********************************************************************/

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// 編集中に見る（作業台の「演出」）
/// </summary>
///
/// ・「見た目を試す」：シーンビューの真ん中にある場所の色味（AreaTone）、なければシーンの演出の既定の光のプリセットを、全体の光（Global Light 2D）に仮にかける
/// ・「構図を見る」：選んだ構図の目印の位置と寄り具合に、ゲームビューのカメラを仮に動かす
/// ・どちらも仮の値。シーンを保存するとき・再生するとき・やめたときに元へ戻す（シーンには残らない）
[InitializeOnLoad]
public static class EditPreview
{
    private static Light2D global;
    private static Color origColor;
    private static float origIntensity;
    private static bool toneOn;
    private static string toneLabel = "";

    private static Camera cam;
    private static Vector3 origCamPos;
    private static float origCamSize;
    private static bool shotOn;
    private static bool ppcWasEnabled;

    private static double nextTick;

    static EditPreview()
    {
        EditorSceneManager.sceneSaving += (s, p) => RestoreAll();
        EditorSceneManager.sceneSaved += s => ReapplyAfterSave();
        EditorApplication.playModeStateChanged += st => { if(st == PlayModeStateChange.ExitingEditMode) { StopAll(); } };
        EditorSceneManager.activeSceneChangedInEditMode += (a, b) => StopAll();
        EditorApplication.update += Tick;
    }

    public static bool ToneOn => toneOn;
    public static bool ShotOn => shotOn;
    public static string ToneLabel => toneLabel;

    //=====================================================================
    // 見た目を試す（光）
    //=====================================================================

    public static void SetTone(bool on)
    {
        if(on == toneOn) { return; }
        if(on)
        {
            global = FindGlobal(SceneManager.GetActiveScene());
            if(global == null) { Debug.LogWarning("[編集中に見る] このシーンに全体の光（Global Light 2D）がありません"); return; }
            origColor = global.color; origIntensity = global.intensity;
            toneOn = true;
            ApplyTone();
        }
        else
        {
            RestoreTone();
            toneOn = false;
        }
        SceneView.RepaintAll();
    }

    private static Light2D FindGlobal(Scene scene)
    {
        foreach(GameObject r in scene.GetRootGameObjects())
        {
            foreach(Light2D l in r.GetComponentsInChildren<Light2D>(true)) { if(l.lightType == Light2D.LightType.Global && l.isActiveAndEnabled) { return l; } }
        }
        return null;
    }

    private static void Tick()
    {
        if(EditorApplication.timeSinceStartup < nextTick) { return; }
        nextTick = EditorApplication.timeSinceStartup + 0.2;
        if(toneOn && !Application.isPlaying) { ApplyTone(); }
    }

    /// <summary> シーンビューの真ん中の場所の色味（優先度の大きい物）→ なければシーンの既定の光 → なければ元の値 </summary>
    private static void ApplyTone()
    {
        if(global == null) { toneOn = false; return; }
        Vector2 at = SceneView.lastActiveSceneView != null ? (Vector2)SceneView.lastActiveSceneView.pivot : Vector2.zero;
        Scene scene = global.gameObject.scene;
        AreaTone best = null;
        int bestPri = int.MinValue;
        foreach(GameObject r in scene.GetRootGameObjects())
        {
            foreach(AreaTone t in r.GetComponentsInChildren<AreaTone>())
            {
                var box = t.GetComponent<BoxCollider2D>();
                if(box == null) { continue; }
                Vector2 size = Vector2.Scale(box.size, (Vector2)t.transform.lossyScale);
                Vector2 c = (Vector2)t.transform.TransformPoint(box.offset);
                if(!new Rect(c - size * 0.5f, size).Contains(at)) { continue; }
                int pri = new SerializedObject(t).FindProperty("priority").intValue;
                if(pri > bestPri) { best = t; bestPri = pri; }
            }
        }
        Color col = origColor; float inten = origIntensity; string label = "シーンのまま";
        if(best != null)
        {
            var so = new SerializedObject(best);
            col = so.FindProperty("color").colorValue; inten = so.FindProperty("intensity").floatValue;
            label = "場所の色味「" + best.name + "」";
        }
        else
        {
            ScenePresentation sp = null;
            foreach(GameObject r in scene.GetRootGameObjects()) { if(sp == null) { sp = r.GetComponentInChildren<ScenePresentation>(); } }
            if(sp != null && sp.DefaultLight != null) { col = sp.DefaultLight.LightColor; inten = sp.DefaultLight.Intensity; label = "シーンの既定の光「" + sp.DefaultLight.name + "」"; }
        }
        toneLabel = label;
        if(global.color != col || !Mathf.Approximately(global.intensity, inten)) { global.color = col; global.intensity = inten; SceneView.RepaintAll(); }
    }

    private static void RestoreTone()
    {
        if(global != null && toneOn) { global.color = origColor; global.intensity = origIntensity; }
    }

    //=====================================================================
    // 構図を見る（カメラ）
    //=====================================================================

    /// <summary> 構図の目印の位置と寄り具合にゲームビューのカメラを仮に動かす（null ならやめる） </summary>
    public static void ShowShot(CameraShotPoint p)
    {
        if(p == null) { RestoreShot(); shotOn = false; return; }
        if(!shotOn)
        {
            cam = Camera.main;
            if(cam == null) { Debug.LogWarning("[編集中に見る] Main Camera がありません"); return; }
            origCamPos = cam.transform.position; origCamSize = cam.orthographicSize;
            var ppc = cam.GetComponent<PixelPerfectCamera>();
            ppcWasEnabled = ppc != null && ppc.enabled;
            if(ppc != null) { ppc.enabled = false; }   // 寄り具合を変えるため（カメラワークと同じ）
            shotOn = true;
        }
        float zoom = Mathf.Max(0.1f, new SerializedObject(p).FindProperty("zoom").floatValue);
        cam.transform.position = new Vector3(p.transform.position.x, p.transform.position.y, origCamPos.z);
        cam.orthographicSize = origCamSize / zoom;
        RepaintGame();
    }

    private static void RestoreShot()
    {
        if(!shotOn || cam == null) { return; }
        cam.transform.position = origCamPos;
        cam.orthographicSize = origCamSize;
        var ppc = cam.GetComponent<PixelPerfectCamera>();
        if(ppc != null) { ppc.enabled = ppcWasEnabled; }
        RepaintGame();
    }

    private static void RepaintGame()
    {
        var t = System.Type.GetType("UnityEditor.GameView,UnityEditor");
        if(t == null) { return; }
        foreach(Object w in Resources.FindObjectsOfTypeAll(t)) { ((EditorWindow)w).Repaint(); }
    }

    //=====================================================================
    // 戻す
    //=====================================================================

    private static bool reTone, reShot;

    public static void StopAll()
    {
        RestoreAll();
        toneOn = false; shotOn = false;
    }

    private static void RestoreAll()
    {
        reTone = toneOn; reShot = shotOn;
        RestoreTone();
        RestoreShot();
    }

    private static void ReapplyAfterSave()
    {
        if(reTone && global != null) { ApplyTone(); }
        if(reShot && cam != null)
        {
            CameraShotPoint p = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<CameraShotPoint>() : null;
            if(p != null) { shotOn = false; ShowShot(p); } else { shotOn = false; }
        }
        reTone = reShot = false;
    }
}
