/*********************************************************************/
// * \file   MapLookChecks.cs
// * \brief  マップの点検（シーンチェックの一部）：設計図の作り直し忘れ・塔の外の地面・開いた管の口・奥行きのない立つ物・
// *         出入口を隠す手前の飾り・1 画面の物の多さ・影を落とす明かりの数。白黒で撮る道具
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// マップの点検（Tools > シーンチェック に出る）と、白黒で撮る道具
/// </summary>
///
/// ・設計図を変えたのに「まとめて作り直す」を押していない・塔の中なのに外の地面が塗ってある
/// ・配管の口が開いたまま（行き止まりのふたの絵はまだないので、わざとならそのまま）
/// ・小物の置き場で置いた「立つ物」なのに奥行きのある物になっていない
/// ・手前の飾りが出入口・調べる物の上にある（キャラが見えなくなる）
/// ・1 画面に小物が多すぎる（物は物語のある所だけに。空白も儚さの一部）
/// ・Tools > マップの見た目 > 白黒で撮る：シーンビューを白黒にして、明るさの順番（床は控えめ・見せ場が一番目立つ）を確かめる
public static class MapLookChecks
{
    /// <summary> 1 画面（14.4×10.8 マス）あたりの小物の目安 </summary>
    public const int MaxPropsPerScreen = 24;

    /// <summary> 影を落とす明かりの目安（1 シーン） </summary>
    public const int MaxShadowLights = 14;

    public static void Check(Scene scene, System.Action<SceneChecker.Level, Object, string> add)
    {
        var plans = new List<MapPlan>();
        var tilemaps = new List<Tilemap>();
        var placed = new List<PlacedProp>();
        var fgs = new List<ForegroundDecor>();
        var lights = new List<Light2D>();
        var triggers = new List<Collider2D>();
        foreach(GameObject root in scene.GetRootGameObjects())
        {
            plans.AddRange(root.GetComponentsInChildren<MapPlan>(true));
            tilemaps.AddRange(root.GetComponentsInChildren<Tilemap>(true));
            placed.AddRange(root.GetComponentsInChildren<PlacedProp>(true));
            fgs.AddRange(root.GetComponentsInChildren<ForegroundDecor>(true));
            lights.AddRange(root.GetComponentsInChildren<Light2D>(true));
            foreach(SceneChange sc in root.GetComponentsInChildren<SceneChange>(true)) { triggers.AddRange(sc.GetComponents<Collider2D>()); }
            foreach(Intaractable it in root.GetComponentsInChildren<Intaractable>(true)) { foreach(Collider2D c in it.GetComponents<Collider2D>()) { if(c.isTrigger) { triggers.Add(c); } } }
        }

        // ---- 設計図 ----
        foreach(MapPlan p in plans)
        {
            string missing = MapPlanBuilder.Missing(p);
            if(missing != "") { add(SceneChecker.Level.Error, p, "マップの土台：" + missing); continue; }
            if(MapPlanBuilder.Signature(p) != p.builtSignature)
            {
                add(SceneChecker.Level.Warning, p, "マップの土台の設計図か設定が変わっています。Inspector の「まとめて作り直す」を押してください（影・歩ける範囲が古いままです）");
            }
            if(p.placeKind == MapPlan.PlaceKind.Tower)
            {
                int g = MapPlanBuilder.CountKind(p, PlanKind.Ground) + MapPlanBuilder.CountKind(p, PlanKind.Sea);
                if(g > 0) { add(SceneChecker.Level.Info, p, $"塔の中なのに、外の地面・海が {g} マス塗ってあります（宙に浮く床の外に地面が見えます。わざと〔外の見える露台など〕ならそのまま）"); }
            }
            if(p.walkArea == null) { add(SceneChecker.Level.Warning, p, "マップの土台の「歩ける範囲」が空です（歩ける範囲が作られません）"); }
        }

        // ---- 開いた管の口 ----
        foreach(Tilemap tm in tilemaps)
        {
            tm.CompressBounds();
            int open = 0;
            Vector3Int first = default;
            foreach(Vector3Int c in tm.cellBounds.allPositionsWithin)
            {
                if(!(tm.GetTile(c) is ConnectTile t) || t.horizontalOnly) { continue; }
                int n = 0;
                foreach(Vector3Int d in new[] { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left })
                {
                    TileBase o = tm.GetTile(c + d);
                    if(o != null && (o == t || t.connectsTo.Contains(o))) { n++; }
                }
                if(n <= 1) { if(open == 0) { first = c; } open++; }
            }
            if(open > 0)
            {
                add(SceneChecker.Level.Info, tm, $"配管の口が開いたままの所が {open} か所あります（例：マス {first.x},{first.y}）。管は壁の中・機械・床へ消えるように置くと自然です（行き止まりのふたの絵はまだありません）");
            }
        }

        // ---- 置いた小物 ----
        foreach(PlacedProp pp in placed)
        {
            if(pp.preset != null && pp.preset.kind == PropPreset.Kind.Standing && pp.GetComponentInParent<DepthProp>(true) == null)
            {
                add(SceneChecker.Level.Warning, pp, "立つ物なのに「奥行きのある物」になっていません（キャラの前後が決まらず、中へ入れます）。Hierarchy 右クリック > マップの見た目 > 奥行きのある物にする");
            }
        }

        // ---- 手前の飾りが出入口・調べる物を隠す ----
        foreach(ForegroundDecor fg in fgs)
        {
            foreach(SpriteRenderer sr in fg.GetComponentsInChildren<SpriteRenderer>(true))
            {
                foreach(Collider2D c in triggers)
                {
                    if(c == null) { continue; }
                    if(sr.bounds.Intersects(c.bounds))
                    {
                        add(SceneChecker.Level.Warning, fg, $"手前の飾りが「{c.name}」（出入口・調べる物）の上にあります（近づいたとき見えにくい）。少しずらしてください");
                        break;
                    }
                }
            }
        }

        // ---- 1 画面の物の多さ ----
        const float W = 14.4f, H = 10.8f;
        var counts = new Dictionary<Vector2Int, int>();
        var samples = new Dictionary<Vector2Int, PlacedProp>();
        foreach(PlacedProp pp in placed)
        {
            Vector3 p = pp.transform.position;
            var key = new Vector2Int(Mathf.FloorToInt(p.x / W * 2.0f), Mathf.FloorToInt(p.y / H * 2.0f));   // 半画面ずつずらした升目
            counts[key] = counts.TryGetValue(key, out int n) ? n + 1 : 1;
            if(!samples.ContainsKey(key)) { samples[key] = pp; }
        }
        foreach(var kv in counts)
        {
            // 4 つの升目（＝1 画面）の合計
            int sum = 0;
            for(int dx = 0; dx < 2; dx++) { for(int dy = 0; dy < 2; dy++) { if(counts.TryGetValue(kv.Key + new Vector2Int(dx, dy), out int m)) { sum += m; } } }
            if(sum > MaxPropsPerScreen)
            {
                add(SceneChecker.Level.Info, samples[kv.Key], $"このあたりの 1 画面に小物が {sum} 個あります（目安 {MaxPropsPerScreen} 個まで）。物は物語のある所だけに寄せ、ほかは空けると見やすくなります");
            }
        }

        // ---- 影を落とす明かり ----
        int shadowLights = 0;
        foreach(Light2D l in lights) { if(l.lightType != Light2D.LightType.Global && l.shadowsEnabled) { shadowLights++; } }
        if(shadowLights > MaxShadowLights)
        {
            add(SceneChecker.Level.Info, null, $"影を落とす明かり（Shadows がオン）が {shadowLights} 個あります（目安 {MaxShadowLights} 個まで。重くなります。小さな明かりは Shadows をオフに）");
        }

        // ---- マップ演出（動く物・壊れる物・光のセット・カメラワーク） ----
        MapStagingChecks.Check(scene, add);
    }

    //=====================================================================
    // 白黒で撮る
    //=====================================================================

    [MenuItem("Tools/マップの見た目/白黒で撮る（明るさの順番を確かめる）")]
    private static void GrayShotMenu()
    {
        string path = GrayShot(SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.camera : Camera.main);
        if(path == null) { EditorUtility.DisplayDialog("白黒で撮る", "シーンビューかカメラがありません", "OK"); return; }
        EditorUtility.RevealInFinder(path);
        Debug.Log("[マップの見た目] 白黒で撮りました：" + path + "（床は控えめ、壁の上面は明るく、見せ場と調べる物が一番目立つか）");
    }

    /// <summary> カメラの絵を白黒（明るさだけ）にして PNG に書き、パスを返す </summary>
    public static string GrayShot(Camera cam)
    {
        if(cam == null) { return null; }
        int w = Mathf.Max(64, cam.pixelWidth), h = Mathf.Max(64, cam.pixelHeight);
        var rt = new RenderTexture(w, h, 24);
        RenderTexture prev = cam.targetTexture;
        Texture2D tex = null;
        try
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            Color32[] px = tex.GetPixels32();
            for(int i = 0; i < px.Length; i++)
            {
                byte l = (byte)Mathf.Clamp(Mathf.RoundToInt(px[i].r * 0.299f + px[i].g * 0.587f + px[i].b * 0.114f), 0, 255);
                px[i] = new Color32(l, l, l, 255);
            }
            tex.SetPixels32(px);
            tex.Apply();
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ct_map_gray.png");
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            return path;
        }
        finally
        {
            cam.targetTexture = prev;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            if(tex != null) { Object.DestroyImmediate(tex); }
        }
    }
}
