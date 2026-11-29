/*********************************************************************/
// * \file   PropPlacer.cs
// * \brief  小物を置く処理（プリセットから置く・散らす・組み物の保存と置く・蒸気・手前の飾り）とメニュー
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 小物を置く処理（小物の置き場のパネル・レシピ・メニューから使う）
/// </summary>
///
/// ・Place：プリセットの種類に合わせて、並び順・奥行きのある物・影・明かり・蒸気・手前の飾りを付けて置く（Undo できる）
/// ・組み物：選んだ物をまとめてプレハブにし（Assets/Data/Map/組み物/）、別の所に（左右反転して）置ける
public static class PropPlacer
{
    public const string PresetDir = "Assets/Data/Map/小物";
    public const string StampDir = "Assets/Data/Map/組み物";
    public const string RootName = "小物（置いた物）";

    private const string LitPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";

    //=====================================================================
    // プリセット
    //=====================================================================

    /// <summary> 小物のプリセットの一覧（名前順） </summary>
    public static List<PropPreset> LoadPresets()
    {
        var list = new List<PropPreset>();
        if(!AssetDatabase.IsValidFolder(PresetDir)) { return list; }
        foreach(string guid in AssetDatabase.FindAssets("t:PropPreset", new[] { PresetDir }))
        {
            var p = AssetDatabase.LoadAssetAtPath<PropPreset>(AssetDatabase.GUIDToAssetPath(guid));
            if(p != null) { list.Add(p); }
        }
        list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return list;
    }

    /// <summary> 置いた物を入れる親（シーンの「小物（置いた物）」。なければ作る） </summary>
    public static Transform Root(bool undo)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach(GameObject g in scene.GetRootGameObjects()) { if(g.name == RootName) { return g.transform; } }
        var go = new GameObject(RootName);
        if(undo) { Undo.RegisterCreatedObjectUndo(go, "小物を置く"); }
        return go.transform;
    }

    /// <summary>
    /// プリセットから小物を 1 つ置く。randomize＝ばらつき（反転・大きさ・明るさ）を入れる。seed は場所から決めると毎回同じ
    /// </summary>
    public static GameObject Place(PropPreset p, Vector2 position, bool randomize, bool undo, Transform parent = null)
    {
        if(p == null) { return null; }
        if(parent == null) { parent = Root(undo); }
        var rnd = new System.Random(Mathf.RoundToInt(position.x * 97.0f) * 7919 + Mathf.RoundToInt(position.y * 131.0f));
        float r1 = (float)rnd.NextDouble(), r2 = (float)rnd.NextDouble(), r3 = (float)rnd.NextDouble();

        if(p.kind == PropPreset.Kind.Steam)
        {
            GameObject steam = CreateSteam(p.name.Replace("小物_", ""), position);
            steam.transform.SetParent(parent, true);
            if(undo) { Undo.RegisterCreatedObjectUndo(steam, "小物を置く"); }
            steam.AddComponent<PlacedProp>().preset = p;
            return steam;
        }

        var go = new GameObject(p.name.Replace("小物_", ""));
        if(undo) { Undo.RegisterCreatedObjectUndo(go, "小物を置く"); }
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, position.y, 0.0f);
        float s = randomize ? Mathf.Lerp(p.scaleMin, p.scaleMax, r1) : (p.scaleMin + p.scaleMax) * 0.5f;
        go.transform.localScale = new Vector3(s, s, 1.0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = p.sprite;
        Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitPath);
        if(lit != null) { sr.sharedMaterial = lit; }
        float shade = randomize ? 1.0f - p.shadeJitter * r2 : 1.0f;
        Color col = p.color * shade; col.a = p.color.a;
        sr.color = col;
        sr.flipX = randomize && p.randomFlip && r3 > 0.5f;
        go.AddComponent<PlacedProp>().preset = p;

        switch(p.kind)
        {
            case PropPreset.Kind.Standing:   sr.sortingOrder = 100; break;
            case PropPreset.Kind.Flat:       sr.sortingOrder = 5; break;
            case PropPreset.Kind.Wall:       sr.sortingOrder = 5; break;
            case PropPreset.Kind.Foreground: sr.sortingOrder = ForegroundDecor.SortingOrder; break;
        }

        if(p.shadow && p.kind != PropPreset.Kind.Foreground && p.sprite != null)
        {
            var ds = go.AddComponent<DropShadow2D>();
            var so = new SerializedObject(ds);
            so.FindProperty("strength").floatValue = p.shadowStrength;
            bool standing = p.kind == PropPreset.Kind.Standing;
            so.FindProperty("offset").vector2Value = new Vector2(0.08f * s, -(standing ? 0.12f : 0.05f) * s);
            SerializedProperty order = so.FindProperty("shadowOrder");
            if(order != null) { order.intValue = 4; }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        if(p.hasLight)
        {
            GameObject l = MapLookMenu.CreateLight("明かり", position + p.lightOffset * s, p.lightColor, p.lightIntensity, p.lightRadius, true);
            l.transform.SetParent(go.transform, true);
        }

        if(p.kind == PropPreset.Kind.Foreground) { go.AddComponent<ForegroundDecor>(); }

        if(p.swingAngle > 0.0f && p.sprite != null)
        {
            // 吊り元（絵の上の端）に空の親を置き、親を揺らす（明かりも一緒に揺れる）
            float top = sr.bounds.max.y;
            var pivot = new GameObject(go.name + "（吊り元）");
            if(undo) { Undo.RegisterCreatedObjectUndo(pivot, "小物を置く"); }
            pivot.transform.SetParent(parent, false);
            pivot.transform.position = new Vector3(position.x, top, 0.0f);
            go.transform.SetParent(pivot.transform, true);
            // 揺れる明かりの影は毎フレーム作り直しになり重い（廊下に並べるとドローコールが増えた）ので、影は落とさない
            foreach(UnityEngine.Rendering.Universal.Light2D l in go.GetComponentsInChildren<UnityEngine.Rendering.Universal.Light2D>(true)) { l.shadowsEnabled = false; }
            var motion = pivot.AddComponent<LoopMotion>();
            motion.EditorSet(LoopMotion.Kind.Swing, 0.3f + r2 * 0.1f, p.swingAngle, 1.0f, true);
            motion.EditorSetPhase(r1);
            return pivot;
        }

        if(p.kind == PropPreset.Kind.Standing && p.sprite != null)
        {
            // 奥行きのある物（足元の当たり判定・前後の境目）
            DepthProp dp = DepthPropEditor.Wrap(new[] { go }, go.name + "（奥行き）", undo);
            if(dp != null)
            {
                dp.widthRatio = p.footWidth;
                dp.heightRatio = p.footHeight;
                DepthPropEditor.Rebuild(dp, undo);
                return dp.gameObject;
            }
        }
        return go;
    }

    //=====================================================================
    // 蒸気・手前の飾り
    //=====================================================================

    [MenuItem("GameObject/マップの見た目/蒸気（ときどき噴く）", false, 49)]
    private static void CreateSteamMenu(MenuCommand cmd)
    {
        Vector3 pos = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
        GameObject go = CreateSteam("蒸気", pos);
        Undo.RegisterCreatedObjectUndo(go, "蒸気");
        if(cmd.context is GameObject parent) { go.transform.SetParent(parent.transform, true); }
        Selection.activeGameObject = go;
    }

    /// <summary> 蒸気（Particle System＋SteamVent）を作る。粒の絵は「床をはう霧」の絵 </summary>
    public static GameObject CreateSteam(string name, Vector2 position)
    {
        var go = new GameObject(name);
        go.transform.position = new Vector3(position.x, position.y, 0.0f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.duration = 5.0f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0.0f, Mathf.PI * 2.0f);
        main.startColor = new Color(0.95f, 0.95f, 0.97f, 1.0f);
        main.gravityModifier = -0.05f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 80;

        var emission = ps.emission;
        emission.rateOverTime = 0.0f;   // SteamVent がまとめて噴かせる

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 18.0f;
        shape.radius = 0.08f;
        shape.rotation = new Vector3(-90.0f, 0.0f, 0.0f);   // 上へ

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1.0f, AnimationCurve.Linear(0.0f, 0.6f, 1.0f, 1.8f));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0.0f), new GradientColorKey(Color.white, 1.0f) },
                  new[] { new GradientAlphaKey(0.0f, 0.0f), new GradientAlphaKey(0.55f, 0.15f), new GradientAlphaKey(0.25f, 0.6f), new GradientAlphaKey(0.0f, 1.0f) });
        col.color = new ParticleSystem.MinMaxGradient(g);

        var vel = ps.limitVelocityOverLifetime;
        vel.enabled = true;
        vel.limit = 0.6f;
        vel.dampen = 0.15f;

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.15f;
        noise.frequency = 0.6f;

        Sprite puff = AssetDatabase.LoadAssetAtPath<Sprite>(MapAirMaker.FogPath);
        if(puff != null)
        {
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            sheet.AddSprite(puff);
        }

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sortingOrder = 101;   // キャラ・立つ物より少し手前
        Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitPath);
        if(lit != null) { r.sharedMaterial = lit; }

        go.AddComponent<SteamVent>();
        ps.Play();
        return go;
    }

    [MenuItem("GameObject/マップの見た目/手前の飾りにする（選んだ絵）", false, 50)]
    private static void MakeForegroundMenu(MenuCommand cmd)
    {
        foreach(GameObject go in Selection.gameObjects)
        {
            if(go.GetComponent<ForegroundDecor>() != null) { continue; }
            foreach(SpriteRenderer sr in go.GetComponentsInChildren<SpriteRenderer>())
            {
                Undo.RecordObject(sr, "手前の飾り");
                sr.sortingOrder = ForegroundDecor.SortingOrder;
            }
            Undo.AddComponent<ForegroundDecor>(go);
        }
    }

    //=====================================================================
    // 組み物（スタンプ）
    //=====================================================================

    /// <summary> 組み物の一覧（プレハブのパス） </summary>
    public static List<string> LoadStamps()
    {
        var list = new List<string>();
        if(!AssetDatabase.IsValidFolder(StampDir)) { return list; }
        foreach(string guid in AssetDatabase.FindAssets("t:GameObject", new[] { StampDir })) { list.Add(AssetDatabase.GUIDToAssetPath(guid)); }
        list.Sort(string.CompareOrdinal);
        return list;
    }

    /// <summary>
    /// 選んだ物をまとめて組み物（プレハブ）にする。基準は選んだ物の足元の真ん中。作ったパスを返す
    /// </summary>
    public static string SaveStamp(GameObject[] objects, string name)
    {
        if(objects == null || objects.Length == 0) { return null; }
        EnsureFolder(StampDir);
        Bounds b = new Bounds(objects[0].transform.position, Vector3.zero);
        foreach(GameObject o in objects)
        {
            foreach(Renderer r in o.GetComponentsInChildren<Renderer>()) { b.Encapsulate(r.bounds); }
        }
        var temp = new GameObject(string.IsNullOrEmpty(name) ? "組み物" : name);
        temp.transform.position = new Vector3(b.center.x, b.min.y, 0.0f);
        foreach(GameObject o in objects)
        {
            GameObject copy = Object.Instantiate(o, o.transform.position, o.transform.rotation);
            copy.name = o.name;
            copy.transform.localScale = o.transform.lossyScale;
            copy.transform.SetParent(temp.transform, true);
        }
        string path = AssetDatabase.GenerateUniqueAssetPath(StampDir + "/" + temp.name + ".prefab");
        PrefabUtility.SaveAsPrefabAsset(temp, path);
        Object.DestroyImmediate(temp);
        return path;
    }

    /// <summary> 組み物を置く（プレハブのつながりは外す。奥行きのある物の当たり判定を作り直す） </summary>
    public static GameObject PlaceStamp(string path, Vector2 position, bool flip, bool undo)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(prefab == null) { return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        if(undo) { Undo.RegisterCreatedObjectUndo(go, "組み物を置く"); }
        go.transform.SetParent(Root(undo), true);
        go.transform.position = new Vector3(position.x, position.y, 0.0f);
        if(flip) { go.transform.localScale = new Vector3(-1.0f, 1.0f, 1.0f); }
        foreach(DepthProp dp in go.GetComponentsInChildren<DepthProp>()) { DepthPropEditor.Rebuild(dp, undo); }
        return go;
    }

    [MenuItem("GameObject/マップの見た目/選んだ物を組み物にする", false, 51)]
    private static void SaveStampMenu(MenuCommand cmd)
    {
        // 右クリックのメニューは選んだ数だけ呼ばれるので、選んだ物のうち「今選んでいる物」のときだけ作る
        if(cmd.context != null && cmd.context != Selection.activeGameObject) { return; }
        GameObject[] sel = Selection.gameObjects;
        string path = SaveStamp(sel, sel.Length > 0 ? sel[0].name + "ほか" : "組み物");
        if(path != null) { Debug.Log("[小物の置き場] 組み物を作りました：" + path + "（小物の置き場の「組み物」に出ます。名前は Project で変えられます）"); }
    }

    private static void EnsureFolder(string path)
    {
        if(AssetDatabase.IsValidFolder(path)) { return; }
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
