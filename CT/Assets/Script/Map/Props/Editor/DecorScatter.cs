/*********************************************************************/
// * \file   DecorScatter.cs
// * \brief  飾りの筆で塗った所に小物を撒く（出口・出現位置・調べる物を避け、立つ物は通り道をふさがない所だけ。シーンの作業台 段階 2）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// 飾りを撒く（作業台の「撒く」・レシピから）
/// </summary>
public static class DecorScatter
{
    public const string RootName = "飾り（撒いた）";
    public const string LayerName = "設計図：飾り（ここに塗る）";

    /// <summary> 飾りの層（なければ作る） </summary>
    public static Tilemap EnsureLayer(MapPlan p, bool undo)
    {
        if(p.decorPlan != null) { return p.decorPlan; }
        Transform old = p.transform.Find(LayerName);
        Tilemap tm = old != null ? old.GetComponent<Tilemap>() : null;
        if(tm == null)
        {
            var g = new GameObject(LayerName);
            g.transform.SetParent(p.transform, false);
            if(undo) { Undo.RegisterCreatedObjectUndo(g, "飾りの層"); }
            tm = g.AddComponent<Tilemap>();
            var r = g.AddComponent<TilemapRenderer>();
            r.sortingOrder = 202;
            Material unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            if(unlit != null) { r.sharedMaterial = unlit; }
        }
        if(undo) { Undo.RecordObject(p, "飾りの層"); }
        p.decorPlan = tm;
        EditorUtility.SetDirty(p);
        return tm;
    }

    /// <summary> 撒いた物を入れる親（土台と同じシーンのルート） </summary>
    private static Transform Root(MapPlan p, bool undo)
    {
        Scene scene = p.gameObject.scene;
        foreach(GameObject g in scene.GetRootGameObjects()) { if(g.name == RootName) { return g.transform; } }
        var go = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(go, scene);
        if(undo) { Undo.RegisterCreatedObjectUndo(go, "飾りを撒く"); }
        return go.transform;
    }

    /// <summary> 撒いた物（固定していない物）を消す。消した数を返す </summary>
    public static int Clear(MapPlan p, bool undo)
    {
        Transform root = Root(p, undo);
        var kill = new List<GameObject>();
        foreach(Transform c in root)
        {
            PlacedProp pp = c.GetComponentInChildren<PlacedProp>(true);
            if(pp != null && pp.scattered && !pp.pinned) { kill.Add(c.gameObject); }
        }
        foreach(GameObject g in kill)
        {
            foreach(DepthProp dp in g.GetComponentsInChildren<DepthProp>(true))
            {
                if(dp.footprint != null) { if(undo) { Undo.DestroyObjectImmediate(dp.footprint); } else { Object.DestroyImmediate(dp.footprint); } }
            }
            if(undo) { Undo.DestroyObjectImmediate(g); } else { Object.DestroyImmediate(g); }
        }
        return kill.Count;
    }

    /// <summary> 選んだ物（撒いた物）を固定する </summary>
    public static int PinSelection()
    {
        int n = 0;
        foreach(GameObject g in Selection.gameObjects)
        {
            foreach(PlacedProp pp in g.GetComponentsInChildren<PlacedProp>(true))
            {
                if(!pp.scattered) { continue; }
                Undo.RecordObject(pp, "飾りを固定");
                pp.pinned = true; n++;
            }
        }
        return n;
    }

    private static float H(int x, int y, int seed, int i)
    {
        double v = System.Math.Sin(x * 12.9898 + y * 78.233 + seed * 37.719 + i * 4.581) * 43758.5453;
        return (float)(v - System.Math.Floor(v));
    }

    /// <summary> 歩ける床のマス（設計図の意味から。水・穴・海・壁のかけらは除く） </summary>
    private static HashSet<Vector2Int> FloorCells(MapPlan p)
    {
        var set = new HashSet<Vector2Int>();
        if(p.plan == null) { return set; }
        p.plan.CompressBounds();
        foreach(Vector3Int c in p.plan.cellBounds.allPositionsWithin)
        {
            if(!(p.plan.GetTile(c) is PlanTile t)) { continue; }
            switch(t.Kind)
            {
                case PlanKind.Room: case PlanKind.Door: case PlanKind.Crumble: case PlanKind.Path: case PlanKind.Exit: case PlanKind.Ground:
                    set.Add(new Vector2Int(c.x, c.y)); break;
            }
        }
        return set;
    }

    /// <summary> 避ける所（出口・出現位置・調べる物・入ると動く範囲）の位置 </summary>
    private static List<Vector2> AvoidPoints(Scene scene)
    {
        var list = new List<Vector2>();
        foreach(GameObject root in scene.GetRootGameObjects())
        {
            foreach(PlayerSpawnPoint sp in root.GetComponentsInChildren<PlayerSpawnPoint>(true)) { list.Add(sp.transform.position); }
            foreach(ItemInteraction it in root.GetComponentsInChildren<ItemInteraction>(true)) { list.Add(it.transform.position); }
            foreach(SceneChangeEventAction a in root.GetComponentsInChildren<SceneChangeEventAction>(true)) { list.Add(a.transform.position); }
            foreach(Intaractable i in root.GetComponentsInChildren<Intaractable>(true)) { list.Add(i.transform.position); }
        }
        return list;
    }

    /// <summary> 床のマスのうち、塞いだマスを通らずに start から行けるマスの数 </summary>
    private static int Reach(HashSet<Vector2Int> floor, HashSet<Vector2Int> blocked, List<Vector2Int> starts)
    {
        var seen = new HashSet<Vector2Int>();
        var q = new Queue<Vector2Int>();
        foreach(Vector2Int s in starts) { if(floor.Contains(s) && !blocked.Contains(s) && seen.Add(s)) { q.Enqueue(s); } }
        var dirs = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
        while(q.Count > 0)
        {
            Vector2Int c = q.Dequeue();
            foreach(Vector2Int d in dirs)
            {
                Vector2Int n = c + d;
                if(floor.Contains(n) && !blocked.Contains(n) && seen.Add(n)) { q.Enqueue(n); }
            }
        }
        return seen.Count;
    }

    /// <summary>
    /// 飾りの層に塗った所に小物を撒く（前に撒いた物で固定していない物は消してから）。結果の説明を返す
    /// </summary>
    public static string Scatter(MapPlan p, bool undo)
    {
        if(p == null || p.decorPlan == null) { return "飾りの層がありません（作業台の「塗る」で飾りの筆を塗ってください）"; }
        int cleared = Clear(p, undo);
        Transform root = Root(p, undo);
        Scene scene = p.gameObject.scene;
        HashSet<Vector2Int> floor = FloorCells(p);
        List<Vector2> avoid = AvoidPoints(scene);

        // 行けるかの起点：出現位置の足元（なければ床の最初のマス）
        var starts = new List<Vector2Int>();
        foreach(GameObject r in scene.GetRootGameObjects())
        {
            foreach(PlayerSpawnPoint sp in r.GetComponentsInChildren<PlayerSpawnPoint>(true))
            {
                Vector3Int c = p.plan.WorldToCell(sp.transform.position + new Vector3(0.0f, -0.6f, 0.0f));
                starts.Add(new Vector2Int(c.x, c.y));
            }
        }
        if(starts.Count == 0) { foreach(Vector2Int c in floor) { starts.Add(c); break; } }

        var blocked = new HashSet<Vector2Int>();
        // 固定して残した立つ物のマスもふさがっている
        foreach(Transform c in root)
        {
            PlacedProp pp = c.GetComponentInChildren<PlacedProp>(true);
            if(pp != null && pp.preset != null && pp.preset.kind == PropPreset.Kind.Standing)
            {
                Vector3Int cell = p.plan.WorldToCell(c.position);
                blocked.Add(new Vector2Int(cell.x, cell.y));
            }
        }
        int reach = Reach(floor, blocked, starts);

        // 塗ったマスを順番に（場所の順＝何度撒いても同じ）
        p.decorPlan.CompressBounds();
        var cells = new List<Vector3Int>();
        foreach(Vector3Int c in p.decorPlan.cellBounds.allPositionsWithin) { if(p.decorPlan.GetTile(c) is DecorBrush) { cells.Add(c); } }
        int placed = 0, skippedPath = 0, skippedNear = 0;
        foreach(Vector3Int c3 in cells)
        {
            var b = (DecorBrush)p.decorPlan.GetTile(c3);
            var c = new Vector2Int(c3.x, c3.y);
            if(!floor.Contains(c)) { continue; }
            if(b.where == DecorBrush.Where.BackWall && floor.Contains(c + Vector2Int.up)) { continue; }
            if(b.where == DecorBrush.Where.Open)
            {
                bool open = true;
                for(int dx = -1; dx <= 1 && open; dx++) { for(int dy = -1; dy <= 1; dy++) { if(!floor.Contains(c + new Vector2Int(dx, dy))) { open = false; break; } } }
                if(!open) { continue; }
            }
            float d = Mathf.Max(0.0f, b.density);
            int n = Mathf.FloorToInt(d) + (H(c.x, c.y, p.decorSeed, 99) < d - Mathf.Floor(d) ? 1 : 0);
            for(int i = 0; i < n; i++)
            {
                PropPreset preset = b.Pick(H(c.x, c.y, p.decorSeed, i * 3));
                if(preset == null) { continue; }
                Vector3 center = p.plan.GetCellCenterWorld(c3);
                float jx = (H(c.x, c.y, p.decorSeed, i * 3 + 1) * 2.0f - 1.0f) * b.jitter;
                float jy = (H(c.x, c.y, p.decorSeed, i * 3 + 2) * 2.0f - 1.0f) * b.jitter;
                if(b.where == DecorBrush.Where.BackWall) { jy = 0.25f; }
                var pos = new Vector2(center.x + jx, center.y + jy);

                bool near = false;
                foreach(Vector2 a in avoid) { if(Vector2.Distance(a, pos) < b.avoid) { near = true; break; } }
                if(near) { skippedNear++; continue; }

                if(preset.kind == PropPreset.Kind.Standing)
                {
                    if(blocked.Contains(c)) { continue; }
                    blocked.Add(c);
                    // 塞いだマスのほかに、行けなくなるマスができるなら置かない
                    if(Reach(floor, blocked, starts) < reach - 1) { blocked.Remove(c); skippedPath++; continue; }
                    reach -= 1;
                }

                GameObject o = PropPlacer.Place(preset, pos, true, undo, root);
                if(o == null) { continue; }
                foreach(PlacedProp pp in o.GetComponentsInChildren<PlacedProp>(true)) { pp.scattered = true; }
                placed++;
                if(preset.kind == PropPreset.Kind.Standing) { break; }   // 立つ物は 1 マスに 1 つ
            }
        }
        EditorSceneManager_MarkDirty(scene);
        return $"撒いた {placed}（前の {cleared} を消した。通り道をふさぐので置かなかった {skippedPath}・出口や調べる物に近いので置かなかった {skippedNear}）";
    }

    private static void EditorSceneManager_MarkDirty(Scene s)
    {
        if(s.IsValid()) { UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(s); }
    }
}
