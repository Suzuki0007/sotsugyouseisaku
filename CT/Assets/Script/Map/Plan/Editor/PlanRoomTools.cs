/*********************************************************************/
// * \file   PlanRoomTools.cs
// * \brief  部屋の形（PlanRoom）から設計図を塗る・出口（ExitLink）を作ってつなぐ・マップの範囲を合わせる（シーンの作業台 段階 1）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// 部屋の形・出口の道具（作業台・部屋の取っ手・レシピから使う）
/// </summary>
public static class PlanRoomTools
{
    public const string RoomTilePath = "Assets/Images/Mapchip/設計図/設計図_部屋の床.asset";
    public const string DoorTilePath = "Assets/Images/Mapchip/設計図/設計図_扉.asset";
    public const string ContainerName = "部屋の形";

    /// <summary> 大きさの型 </summary>
    public static readonly (string name, PlanRoom.Kind kind, Vector2Int size)[] Presets =
    {
        ("小部屋 8×6", PlanRoom.Kind.Room, new Vector2Int(8, 6)),
        ("部屋 12×9", PlanRoom.Kind.Room, new Vector2Int(12, 9)),
        ("見せ場 16×12", PlanRoom.Kind.Showcase, new Vector2Int(16, 12)),
        ("通路 5×2", PlanRoom.Kind.Corridor, new Vector2Int(5, 2)),
    };

    //=====================================================================
    // 探す
    //=====================================================================

    /// <summary> シーンのマップの土台（なければ null） </summary>
    public static MapPlan FindPlan(Scene scene)
    {
        if(!scene.IsValid()) { return null; }
        foreach(GameObject g in scene.GetRootGameObjects())
        {
            MapPlan p = g.GetComponentInChildren<MapPlan>(true);
            if(p != null) { return p; }
        }
        return null;
    }

    /// <summary> 設計図の部屋の形（並びの順） </summary>
    public static List<PlanRoom> Rooms(MapPlan plan)
    {
        var list = new List<PlanRoom>();
        if(plan != null) { plan.GetComponentsInChildren(true, list); }
        return list;
    }

    /// <summary> シーンの出口の印 </summary>
    public static List<ExitLink> Exits(Scene scene)
    {
        var list = new List<ExitLink>();
        if(!scene.IsValid()) { return list; }
        foreach(GameObject g in scene.GetRootGameObjects()) { list.AddRange(g.GetComponentsInChildren<ExitLink>(true)); }
        return list;
    }

    //=====================================================================
    // 部屋を足す
    //=====================================================================

    /// <summary> 部屋の形を足す（設計図も塗る） </summary>
    public static PlanRoom AddRoom(MapPlan plan, string name, PlanRoom.Kind kind, Vector2Int min, Vector2Int size, bool undo)
    {
        Transform parent = plan.transform.Find(ContainerName);
        if(parent == null)
        {
            var c = new GameObject(ContainerName);
            c.transform.SetParent(plan.transform, false);
            if(undo) { Undo.RegisterCreatedObjectUndo(c, "部屋の形"); }
            parent = c.transform;
        }
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        if(undo) { Undo.RegisterCreatedObjectUndo(go, "部屋の形"); }
        PlanRoom r = go.AddComponent<PlanRoom>();
        r.RoomKind = kind; r.Min = min; r.Size = size;
        Repaint(plan, undo);
        return r;
    }

    /// <summary> 部屋の辺の外に、別の部屋（通路）をくっつけて足す（接した辺は壁を作らない＝つながる） </summary>
    public static PlanRoom AddNextTo(PlanRoom from, PlanRoom.Side side, string name, PlanRoom.Kind kind, Vector2Int size, bool undo)
    {
        MapPlan plan = from.GetComponentInParent<MapPlan>();
        // 通路は向きに合わせて長さ×幅 2 にする
        if(kind == PlanRoom.Kind.Corridor)
        {
            int len = Mathf.Max(size.x, size.y), wid = Mathf.Min(size.x, size.y);
            size = side == PlanRoom.Side.East || side == PlanRoom.Side.West ? new Vector2Int(len, wid) : new Vector2Int(wid, len);
        }
        RectInt r = from.Rect;
        int cx = r.x + r.width / 2, cy = r.y + r.height / 2;
        Vector2Int min;
        switch(side)
        {
            case PlanRoom.Side.East:  min = new Vector2Int(r.xMax, cy - size.y / 2); break;
            case PlanRoom.Side.West:  min = new Vector2Int(r.x - size.x, cy - size.y / 2); break;
            case PlanRoom.Side.North: min = new Vector2Int(cx - size.x / 2, r.yMax); break;
            default:                  min = new Vector2Int(cx - size.x / 2, r.y - size.y); break;
        }
        return AddRoom(plan, name, kind, min, size, undo);
    }

    /// <summary>
    /// 部屋の辺を動かしたとき、その辺にくっついていた部屋（通路など）を一緒にずらす（つながったままにする）。
    /// ずれた部屋にくっついている部屋も同じだけずらす
    /// </summary>
    public static void MoveAttached(PlanRoom room, RectInt before, RectInt after, bool undo)
    {
        MapPlan plan = room.GetComponentInParent<MapPlan>();
        List<PlanRoom> rooms = Rooms(plan);
        var moved = new HashSet<PlanRoom> { room };
        var queue = new Queue<(PlanRoom r, Vector2Int d)>();
        foreach(PlanRoom o in rooms)
        {
            if(o == room) { continue; }
            RectInt q = o.Rect;
            Vector2Int d = Vector2Int.zero;
            bool yOverlap = q.y < before.yMax && q.yMax > before.y;
            bool xOverlap = q.x < before.xMax && q.xMax > before.x;
            if(yOverlap && q.x == before.xMax) { d = new Vector2Int(after.xMax - before.xMax, 0); }
            else if(yOverlap && q.xMax == before.x) { d = new Vector2Int(after.x - before.x, 0); }
            else if(xOverlap && q.y == before.yMax) { d = new Vector2Int(0, after.yMax - before.yMax); }
            else if(xOverlap && q.yMax == before.y) { d = new Vector2Int(0, after.y - before.y); }
            if(d != Vector2Int.zero) { queue.Enqueue((o, d)); moved.Add(o); }
        }
        while(queue.Count > 0)
        {
            (PlanRoom r, Vector2Int d) = queue.Dequeue();
            RectInt old = r.Rect;
            if(undo) { Undo.RecordObject(r, "部屋の形を変える"); }
            r.Min += d;
            // ずらした部屋にくっついている部屋も同じだけ
            foreach(PlanRoom o in rooms)
            {
                if(moved.Contains(o)) { continue; }
                RectInt q = o.Rect;
                bool touch = (q.y < old.yMax && q.yMax > old.y && (q.x == old.xMax || q.xMax == old.x)) ||
                             (q.x < old.xMax && q.xMax > old.x && (q.y == old.yMax || q.yMax == old.y));
                if(touch) { moved.Add(o); queue.Enqueue((o, d)); }
            }
        }
    }

    //=====================================================================
    // 塗る
    //=====================================================================

    /// <summary>
    /// 全部の部屋の形から設計図を塗り直す（前に自分が塗ったマスだけ消す＝手で塗ったマスは残す）。出口の位置もそろえる
    /// </summary>
    public static void Repaint(MapPlan plan, bool undo)
    {
        if(plan == null || plan.plan == null) { return; }
        var roomTile = AssetDatabase.LoadAssetAtPath<PlanTile>(RoomTilePath);
        var doorTile = AssetDatabase.LoadAssetAtPath<PlanTile>(DoorTilePath);
        if(roomTile == null || doorTile == null) { Debug.LogWarning("[部屋の形] 設計図のマスが見つかりません: " + RoomTilePath); return; }

        List<PlanRoom> rooms = Rooms(plan);
        Tilemap tm = plan.plan;
        if(undo) { Undo.RegisterCompleteObjectUndo(tm, "部屋の形を塗る"); }

        // 前に塗ったマスを消す（まだ部屋の床・扉のままの所だけ）
        foreach(PlanRoom r in rooms)
        {
            foreach(Vector2Int c in r.Painted)
            {
                var p = new Vector3Int(c.x, c.y, 0);
                TileBase t = tm.GetTile(p);
                if(t == roomTile || t == doorTile) { tm.SetTile(p, null); }
            }
        }

        // 床を塗る → 扉は空いている所だけ（隣の部屋の床の上には塗らない＝そのままつながる）
        var floors = new Dictionary<PlanRoom, List<Vector2Int>>();
        foreach(PlanRoom r in rooms)
        {
            if(!r.gameObject.activeInHierarchy || !r.enabled) { floors[r] = new List<Vector2Int>(); continue; }
            var cells = new List<Vector2Int>();
            foreach(Vector2Int c in r.FloorCells())
            {
                // 手で塗った意味（水・穴など）は上書きしない
                var p = new Vector3Int(c.x, c.y, 0);
                TileBase t = tm.GetTile(p);
                if(t == null || t == doorTile || t == roomTile) { tm.SetTile(p, roomTile); cells.Add(c); }
            }
            floors[r] = cells;
        }
        foreach(PlanRoom r in rooms)
        {
            if(undo) { Undo.RecordObject(r, "部屋の形を塗る"); }
            r.Painted.Clear();
            r.Painted.AddRange(floors[r]);
            if(floors[r].Count == 0) { EditorUtility.SetDirty(r); continue; }
            foreach(PlanRoom.Door d in r.Doors)
            {
                foreach(Vector2Int c in r.DoorCells(d))
                {
                    var p = new Vector3Int(c.x, c.y, 0);
                    if(tm.GetTile(p) == null) { tm.SetTile(p, doorTile); r.Painted.Add(c); }
                }
            }
            EditorUtility.SetDirty(r);
        }
        EditorUtility.SetDirty(tm);
        SyncExitPositions(plan, undo);
    }

    /// <summary> 設計図を塗ったあとの仕上げ：マップの範囲を合わせて、影・歩ける範囲まで作り直す </summary>
    public static string Rebuild(MapPlan plan, bool undo)
    {
        string fit = FitBounds(plan, undo);
        string s = MapPlanBuilder.BuildAll(plan, undo);
        return s + (fit != "" ? "・" + fit : "");
    }

    //=====================================================================
    // マップの範囲・カメラの範囲
    //=====================================================================

    /// <summary> 塗ったマス全体（＋まわりの壁と下へ続く外壁の分）にマップの範囲（MapBounds）とカメラの範囲を合わせる </summary>
    public static string FitBounds(MapPlan plan, bool undo)
    {
        if(plan == null || plan.plan == null) { return ""; }
        plan.plan.CompressBounds();
        BoundsInt cb = plan.plan.cellBounds;
        if(cb.size.x <= 0 || cb.size.y <= 0) { return ""; }
        int faceRows = plan.wallStyle != null ? plan.wallStyle.faceRows : 3;
        // 左右は縁の分 1＋あき 1、上は奥の壁の面と縁＋1、下は手前の壁と下へ続く外壁＋1
        float x0 = cb.xMin - 2, x1 = cb.xMax + 2;
        float y0 = cb.yMin - (plan.placeKind == MapPlan.PlaceKind.Tower ? plan.dropRows + faceRows + 1 : 2);
        float y1 = cb.yMax + faceRows + 2;
        Vector3 origin = plan.plan.CellToWorld(Vector3Int.zero);
        var rect = new Rect(origin.x + x0, origin.y + y0, x1 - x0, y1 - y0);

        Scene scene = plan.gameObject.scene;
        string done = "";
        foreach(GameObject root in scene.GetRootGameObjects())
        {
            foreach(MapBounds mb in root.GetComponentsInChildren<MapBounds>(true))
            {
                var sr = mb.GetComponent<SpriteRenderer>();
                if(sr == null || sr.sprite == null) { continue; }
                if(undo) { Undo.RecordObject(mb.transform, "マップの範囲"); }
                SetWorldRect(mb.transform, sr.sprite.bounds.size, rect);
                done = "マップの範囲 " + rect.width + "×" + rect.height;
            }
            foreach(Room room in root.GetComponentsInChildren<Room>(true))
            {
                Transform cam = room.transform.Find("カメラの範囲");
                if(cam == null) { continue; }
                var box = cam.GetComponent<BoxCollider2D>();
                if(box == null) { continue; }
                if(undo) { Undo.RecordObject(cam, "カメラの範囲"); Undo.RecordObject(box, "カメラの範囲"); }
                cam.position = rect.center;
                box.offset = Vector2.zero;
                Vector3 s = cam.lossyScale;
                box.size = new Vector2(rect.width / Mathf.Max(0.0001f, Mathf.Abs(s.x)), rect.height / Mathf.Max(0.0001f, Mathf.Abs(s.y)));
            }
        }
        return done;
    }

    private static void SetWorldRect(Transform t, Vector2 spriteSize, Rect rect)
    {
        t.position = new Vector3(rect.center.x, rect.center.y, t.position.z);
        Vector3 parentScale = t.parent != null ? t.parent.lossyScale : Vector3.one;
        t.localScale = new Vector3(rect.width / spriteSize.x / parentScale.x, rect.height / spriteSize.y / parentScale.y, 1f);
    }

    //=====================================================================
    // 出口
    //=====================================================================

    /// <summary>
    /// 部屋の辺に扉と出口を作る（行き先は空でもよい。あとで「つなぐ」）
    /// </summary>
    public static ExitLink CreateExit(PlanRoom room, PlanRoom.Side side, string exitId, string targetScene, string targetSpawnId, bool undo)
    {
        MapPlan plan = room.GetComponentInParent<MapPlan>();
        if(undo) { Undo.RecordObject(room, "出口を作る"); }
        room.Doors.Add(new PlanRoom.Door { side = side, offset = -1, width = 2 });
        int index = room.Doors.Count - 1;

        string sceneName = room.gameObject.scene.name;
        var go = new GameObject("出口：" + exitId);
        go.transform.SetParent(room.transform, false);
        if(undo) { Undo.RegisterCreatedObjectUndo(go, "出口を作る"); }
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        ExitLink link = go.AddComponent<ExitLink>();
        link.ExitId = exitId; link.TargetScene = targetScene; link.TargetSpawnId = targetSpawnId;
        link.Room = room; link.DoorIndex = index;

        // 戻ってきたときの出現位置
        var arr = new GameObject("戻ってきたときの出現位置（" + ExitLink.ArrivalIdFor(sceneName, exitId) + "）");
        arr.transform.SetParent(go.transform, false);
        PlayerSpawnPoint sp = arr.AddComponent<PlayerSpawnPoint>();
        { var so = new SerializedObject(sp); so.FindProperty("spawnPointId").stringValue = ExitLink.ArrivalIdFor(sceneName, exitId); so.ApplyModifiedPropertiesWithoutUndo(); }
        link.Arrival = sp;

        // 入ったら移る（ItemInteraction のエリアに入ったとき → 部品「シーンを移る」）
        EventSequence seq = go.AddComponent<EventSequence>();
        { var so = new SerializedObject(seq); var p = so.FindProperty("lockPlayer"); if(p != null) { p.boolValue = true; } so.ApplyModifiedPropertiesWithoutUndo(); }
        go.AddComponent<SceneChangeEventAction>();
        ItemInteraction it = go.AddComponent<ItemInteraction>();
        {
            var so = new SerializedObject(it);
            so.FindProperty("trigger").enumValueIndex = (int)ItemInteraction.TriggerType.EnterArea;
            so.FindProperty("saveId").stringValue = "Exit_" + exitId;
            so.FindProperty("saveCompleted").boolValue = false;
            so.FindProperty("promptLabel").stringValue = "";
            SerializedProperty rules = so.FindProperty("rules");
            rules.arraySize = 1;
            SerializedProperty r0 = rules.GetArrayElementAtIndex(0);
            r0.FindPropertyRelative("label").stringValue = "いつでも";
            r0.FindPropertyRelative("sequence").objectReferenceValue = seq;
            r0.FindPropertyRelative("markCompleted").boolValue = false;
            r0.FindPropertyRelative("consumeItems").boolValue = false;
            r0.FindPropertyRelative("conditions").arraySize = 0;
            r0.FindPropertyRelative("flagConditions").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        SyncExit(link);
        Repaint(plan, undo);
        return link;
    }

    /// <summary> 出口の印の行き先を、部品「シーンを移る」に入れる </summary>
    public static void SyncExit(ExitLink link)
    {
        var a = link.GetComponent<SceneChangeEventAction>();
        if(a == null) { return; }
        var so = new SerializedObject(a);
        so.FindProperty("sceneName").stringValue = link.TargetScene ?? "";
        so.FindProperty("spawnPointId").stringValue = link.TargetSpawnId ?? "";
        so.ApplyModifiedProperties();
        if(link.Arrival != null)
        {
            var sp = new SerializedObject(link.Arrival);
            string id = ExitLink.ArrivalIdFor(link.gameObject.scene.name, link.ExitId);
            sp.FindProperty("spawnPointId").stringValue = id;
            sp.ApplyModifiedProperties();
            link.Arrival.gameObject.name = "戻ってきたときの出現位置（" + id + "）";
        }
    }

    /// <summary> 出口の範囲と戻ってきたときの出現位置を、部屋の扉に合わせる </summary>
    public static void SyncExitPositions(MapPlan plan, bool undo)
    {
        foreach(ExitLink link in Exits(plan.gameObject.scene))
        {
            PlanRoom room = link.Room;
            if(room == null || link.DoorIndex < 0 || link.DoorIndex >= room.Doors.Count) { continue; }
            PlanRoom.Door d = room.Doors[link.DoorIndex];
            List<Vector2Int> cells = room.DoorCells(d);
            if(cells.Count == 0) { continue; }
            Vector3 a = plan.plan.GetCellCenterWorld(new Vector3Int(cells[0].x, cells[0].y, 0));
            Vector3 b = plan.plan.GetCellCenterWorld(new Vector3Int(cells[cells.Count - 1].x, cells[cells.Count - 1].y, 0));
            Vector3 center = (a + b) * 0.5f;
            Vector2Int o = PlanRoom.Outward(d.side);
            var outward = new Vector3(o.x, o.y, 0f);
            bool vertical = d.side == PlanRoom.Side.East || d.side == PlanRoom.Side.West;

            var box = link.GetComponent<BoxCollider2D>();
            if(undo) { Undo.RecordObject(link.transform, "出口の位置"); if(box != null) { Undo.RecordObject(box, "出口の位置"); } }
            link.transform.position = center + outward * 0.1f;
            if(box != null)
            {
                box.offset = Vector2.zero;
                box.size = vertical ? new Vector2(0.6f, cells.Count) : new Vector2(cells.Count, 0.6f);
            }
            if(link.Arrival != null)
            {
                if(undo) { Undo.RecordObject(link.Arrival.transform, "出口の位置"); }
                // 内側へ 2 マス。足（位置の 0.6 下）が出口に触れないように、南の扉は少し多めに
                Vector3 inward = -outward * (d.side == PlanRoom.Side.South ? 2.4f : 2.0f);
                Vector3 lift = vertical ? new Vector3(0f, 0.2f, 0f) : Vector3.zero;
                link.Arrival.transform.position = center + inward + lift;
            }
        }
    }

    /// <summary> 向かいの向き </summary>
    public static PlanRoom.Side Opposite(PlanRoom.Side s)
    {
        switch(s)
        {
            case PlanRoom.Side.East:  return PlanRoom.Side.West;
            case PlanRoom.Side.West:  return PlanRoom.Side.East;
            case PlanRoom.Side.North: return PlanRoom.Side.South;
            default:                  return PlanRoom.Side.North;
        }
    }

    /// <summary>
    /// 出口を向こうのシーンとつなぐ：向こうに「こちらへ戻る出口」があればそれと、なければ向こうの最初の部屋の形に向かいの向きで作り、
    /// 行き先の出現位置をおたがいに入れる。向こうのシーンは保存する（save=false なら保存しないで開いたまま）。結果の説明を返す
    /// </summary>
    public static string LinkBothWays(ExitLink link, string otherScenePath, bool save)
    {
        Scene here = link.gameObject.scene;
        Scene other = SceneManager.GetSceneByPath(otherScenePath);
        bool opened = false;
        if(!other.IsValid() || !other.isLoaded)
        {
            other = EditorSceneManager.OpenScene(otherScenePath, OpenSceneMode.Additive);
            opened = true;
        }
        string otherName = other.name;
        string log;

        // 向こうの出口を探す（こちらのシーンへ行く出口）
        ExitLink back = null;
        foreach(ExitLink e in Exits(other)) { if(e.TargetScene == here.name && (back == null || e.TargetSpawnId == link.Arrival?.SpawnPointId)) { back = e; } }
        // なければ、まだどこにもつないでいない出口を使う
        if(back == null) { foreach(ExitLink e in Exits(other)) { if(string.IsNullOrEmpty(e.TargetScene)) { back = e; break; } } }
        if(back == null)
        {
            MapPlan op = FindPlan(other);
            List<PlanRoom> rooms = Rooms(op);
            if(rooms.Count == 0)
            {
                // 部屋の形がない古いシーン：こちらの行き先だけ入れる（出現位置は手で選ぶ）
                link.TargetScene = otherName;
                SyncExit(link);
                EditorUtility.SetDirty(link);
                if(opened) { EditorSceneManager.CloseScene(other, true); }
                return otherName + " には部屋の形がないので、戻りの出口は作っていません（行き先の出現位置を選んでください）";
            }
            PlanRoom target = rooms[0];
            back = CreateExit(target, Opposite(link.Room != null && link.DoorIndex < link.Room.Doors.Count ? link.Room.Doors[link.DoorIndex].side : PlanRoom.Side.East),
                              "To_" + here.name, here.name, "", false);
            Rebuild(op, false);
            log = otherName + " の「" + target.name + "」に戻りの出口を作りました";
        }
        else
        {
            log = otherName + " の出口「" + back.ExitId + "」とつなぎました";
        }

        link.TargetScene = otherName;
        link.TargetSpawnId = back.Arrival != null ? back.Arrival.SpawnPointId : "";
        back.TargetScene = here.name;
        back.TargetSpawnId = link.Arrival != null ? link.Arrival.SpawnPointId : "";
        SyncExit(link); SyncExit(back);
        EditorUtility.SetDirty(link); EditorUtility.SetDirty(back);
        EditorSceneManager.MarkSceneDirty(here);
        EditorSceneManager.MarkSceneDirty(other);

        if(save && opened)
        {
            EditorSceneManager.SaveScene(other);
            EditorSceneManager.CloseScene(other, true);
            log += "（" + otherName + " を保存しました）";
        }
        return log;
    }

    //=====================================================================
    // 新しい部屋のシーン
    //=====================================================================

    /// <summary>
    /// 新しい部屋のシーンを作る（マップチップのシーンの型＋部屋の形 1 つ。corridorLen が 1 以上なら、その向きに通路と出口）
    /// </summary>
    public static PlanRoom CreateRoomScene(string scenePath, string roomId, string displayName, int presetIndex, PlanRoom.Side corridorSide, int corridorLen, bool save)
    {
        var preset = Presets[Mathf.Clamp(presetIndex, 0, Presets.Length - 1)];
        MapchipSceneBuilder.Result built = MapchipSceneBuilder.Create(scenePath, roomId, displayName, 30, 20);
        MapPlan plan = built.plan;

        // 前の部屋の形・塗ったマスを片付ける（作り直し）
        Transform old = plan.transform.Find(ContainerName);
        if(old != null) { Object.DestroyImmediate(old.gameObject); }
        plan.plan.ClearAllTiles();

        var min = new Vector2Int(3, plan.dropRows + 3);
        PlanRoom room = AddRoom(plan, displayName, preset.kind, min, preset.size, false);
        PlanRoom exitRoom = room;
        if(corridorLen > 0)
        {
            exitRoom = AddNextTo(room, corridorSide, "通路", PlanRoom.Kind.Corridor, new Vector2Int(corridorLen, 2), false);
        }
        CreateExit(exitRoom, corridorSide, "Exit", "", "", false);

        // 部屋の型の出現位置（<ID>_Entrance）と直接再生の位置：出口から入ったところ
        ExitLink ex = Exits(built.scene)[0];
        Vector3 spawnPos = ex.Arrival != null ? ex.Arrival.transform.position : (Vector3)plan.plan.GetCellCenterWorld(new Vector3Int(min.x + 1, min.y + 1, 0));
        if(built.spawn != null) { built.spawn.position = spawnPos; }
        foreach(var n in new[] { "Spawner/PlayerPartySpawner/NoahSpaenPoint", "Spawner/PlayerPartySpawner/SigleSpawnPoint" })
        {
            GameObject g = GameObject.Find(n);
            if(g != null && g.scene == built.scene) { g.transform.position = spawnPos; }
        }

        Rebuild(plan, false);
        EditorSceneManager.MarkSceneDirty(built.scene);
        if(save) { EditorSceneManager.SaveScene(built.scene); }
        return room;
    }
}
