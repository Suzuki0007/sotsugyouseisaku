/*********************************************************************/
// * \file   MapStagingChecks.cs
// * \brief  マップ演出の点検（シーンチェックの一部。マップの点検から呼ぶ）：セーブの ID の重なり・壊れる物の空欄・光のセットの状態の名前・
// *         カメラワークの空の構図と範囲の外を映したまま戻らない・壊れた後／動いた後に何も通れるようにならない
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// マップ演出の点検（Tools > シーンチェック に出る）
/// </summary>
///
/// ・動く物・壊れる物・光のセット・消えていく物のセーブの ID が重なっている（片方を動かすと、ロードでもう片方も動く）
/// ・壊れる物の「壊れる前」「壊れた後」が空
/// ・部品「光のセットを切り替える」の状態の名前が、光のセットにない
/// ・部品「カメラワーク」の構図の目印が空・範囲の外を映したまま戻さない
/// ・動く物・壊れる物が、何も通れるようにしない（歩けない形を非表示にしていない。わざとならそのまま）
public static class MapStagingChecks
{
    public static void Check(Scene scene, System.Action<SceneChecker.Level, Object, string> add)
    {
        var ids = new Dictionary<string, Object>();
        foreach(GameObject root in scene.GetRootGameObjects())
        {
            foreach(MapMover m in root.GetComponentsInChildren<MapMover>(true))
            {
                Id(ids, "Mover", m, scene, add);
                GameObject[] hide = Array(m, "hideWhenDone");
                if(!HasExclude(hide)) { add(SceneChecker.Level.Info, m, "動く物「" + m.name + "」は、動いても歩ける範囲が変わりません（通れるようにするなら、ふさいでいる歩けない形を「終わったら非表示にする物」に）"); }
                if(m.EditorOffset == Vector2.zero && Mathf.Approximately(m.EditorRotation, 0.0f)) { add(SceneChecker.Level.Info, m, "動く物「" + m.name + "」の位置のずれ・回転が 0 です（大きさ・濃さだけ変わります）"); }
            }
            foreach(MapBreak b in root.GetComponentsInChildren<MapBreak>(true))
            {
                Id(ids, "Break", b, scene, add);
                if(b.EditorBefore.Length == 0) { add(SceneChecker.Level.Warning, b, "壊れる物「" + b.name + "」の「壊れる前の物」が空です（何も消えません）"); }
                if(b.EditorAfter.Length == 0) { add(SceneChecker.Level.Info, b, "壊れる物「" + b.name + "」の「壊れた後の物」が空です（崩れの絵・がれきを出すとロードしても壊れたまま見えます）"); }
                foreach(GameObject g in b.EditorBefore) { if(g == b.gameObject) { add(SceneChecker.Level.Error, b, "壊れる物「" + b.name + "」の「壊れる前の物」に自分が入っています（自分が消えると破片が飛びません。親に付けてください）"); } }
                if(!HasExclude(b.EditorBefore)) { add(SceneChecker.Level.Info, b, "壊れる物「" + b.name + "」は、壊れても歩ける範囲が変わりません（通れるようにするなら、ふさいでいる歩けない形を「壊れる前の物」に）"); }
            }
            foreach(LightRig r in root.GetComponentsInChildren<LightRig>(true))
            {
                Id(ids, "LightRig", r, scene, add);
                if(r.States.Count == 0) { add(SceneChecker.Level.Warning, r, "光のセット「" + r.name + "」に状態がありません（Inspector の「今の明かりを状態として保存」）"); }
            }
            foreach(FadeAway f in root.GetComponentsInChildren<FadeAway>(true))
            {
                if(new SerializedObject(f).FindProperty("save").boolValue) { Id(ids, "FadeAway", f, scene, add); }
            }
            foreach(LightRigEventAction a in root.GetComponentsInChildren<LightRigEventAction>(true))
            {
                var so = new SerializedObject(a);
                var rig = so.FindProperty("rig").objectReferenceValue as LightRig;
                string state = so.FindProperty("stateName").stringValue;
                bool byGimmick = so.FindProperty("byGimmick").objectReferenceValue != null;
                if(rig != null && !byGimmick && rig.IndexOf(state) < 0) { add(SceneChecker.Level.Error, a, "部品「光のセットを切り替える」の状態「" + state + "」が、光のセット「" + rig.name + "」にありません"); }
            }
            foreach(CameraShotEventAction a in root.GetComponentsInChildren<CameraShotEventAction>(true))
            {
                List<CameraShotEventAction.Shot> shots = a.EditorShots;
                bool lastOutside = false;
                for(int i = 0; i < shots.Count; i++)
                {
                    CameraShotEventAction.Shot s = shots[i];
                    if(s == null) { continue; }
                    if(s.subject == CameraShotEventAction.Subject.Point && s.point == null) { add(SceneChecker.Level.Warning, a, "部品「カメラワーク」の " + (i + 1) + " 番目のショットの構図の目印が空です（そのショットは動きません）"); }
                    lastOutside = s.subject == CameraShotEventAction.Subject.Point && s.point != null && s.point.Outside;
                }
                bool returns = new SerializedObject(a).FindProperty("returnAfter").boolValue;
                if(lastOutside && !returns && !LaterReturn(a)) { add(SceneChecker.Level.Warning, a, "部品「カメラワーク」が範囲の外を映したまま戻りません（後ろに「戻す」カメラワークを置くか、「最後に戻す」をオン）"); }
            }
            // 見晴らし（11-29）：見せるイベント・手前の通路の幅・1 つの部屋に 1 つまで
            var vistaRooms = new Dictionary<Room, Vista>();
            foreach(Vista v in root.GetComponentsInChildren<Vista>(true))
            {
                Id(ids, "Vista", v, scene, add);
                if(v.Sequence == null) { add(SceneChecker.Level.Warning, v, "見晴らし「" + v.name + "」の「見せるイベント」が空です（入っても何も起きません）"); }
                Collider2D own = v.GetComponent<Collider2D>();
                if(own != null && !own.isTrigger) { add(SceneChecker.Level.Error, v, "見晴らし「" + v.name + "」の当たり判定が Is Trigger ではありません（キャラが入れません）"); }
                if(v.Corridor == null) { add(SceneChecker.Level.Info, v, "見晴らし「" + v.name + "」の「手前の通路」が空です（息をのむ場所の前は、狭く暗い通路にするのがよい）"); }
                else
                {
                    Bounds b = v.Corridor.bounds;
                    float w = Mathf.Min(b.size.x, b.size.y);
                    if(w > Vista.NarrowWidth + 0.01f) { add(SceneChecker.Level.Warning, v, "見晴らし「" + v.name + "」の手前の通路の幅が " + w.ToString("0.0") + " マスです（" + Vista.NarrowWidth + " マス以下にすると、開けた所が広く感じられます）"); }
                }
                Room room = v.GetComponentInParent<Room>(true);
                if(room != null)
                {
                    if(vistaRooms.TryGetValue(room, out Vista first)) { add(SceneChecker.Level.Warning, v, "部屋「" + room.name + "」に見晴らしが 2 つ以上あります（「" + first.name + "」と。くどくなるので 1 つの階に 1 つまで）"); }
                    else { vistaRooms[room] = v; }
                }
            }
            foreach(FarScenery f in root.GetComponentsInChildren<FarScenery>(true))
            {
                if(f.GetComponentInChildren<SpriteRenderer>(true) == null) { add(SceneChecker.Level.Warning, f, "遠くの景色「" + f.name + "」に絵（SpriteRenderer）がありません"); }
            }
        }
    }

    private static void Id(Dictionary<string, Object> ids, string kind, Component c, Scene scene, System.Action<SceneChecker.Level, Object, string> add)
    {
        string id = new SerializedObject(c).FindProperty("saveId").stringValue;
        if(string.IsNullOrEmpty(id)) { id = Path(c.transform); }
        string key = kind + "/" + id;
        if(ids.TryGetValue(key, out Object other)) { add(SceneChecker.Level.Error, c, "セーブの ID「" + id + "」が「" + other.name + "」と重なっています（ロードすると両方が同じ状態になります）"); return; }
        ids[key] = c;
    }

    private static bool LaterReturn(CameraShotEventAction a)
    {
        // 同じ物の後ろの部品に「戻す」カメラワークがあるか
        bool after = false;
        foreach(EventAction e in a.GetComponents<EventAction>())
        {
            if(e == a) { after = true; continue; }
            if(after && e is CameraShotEventAction c && new SerializedObject(c).FindProperty("returnAfter").boolValue) { return true; }
        }
        return false;
    }

    private static GameObject[] Array(Object o, string field)
    {
        SerializedProperty p = new SerializedObject(o).FindProperty(field);
        var list = new List<GameObject>();
        for(int i = 0; p != null && i < p.arraySize; i++) { if(p.GetArrayElementAtIndex(i).objectReferenceValue is GameObject g) { list.Add(g); } }
        return list.ToArray();
    }

    private static bool HasExclude(GameObject[] objects)
    {
        foreach(GameObject g in objects) { if(g != null && g.GetComponentInChildren<WalkAreaExclude>(true) != null) { return true; } }
        return false;
    }

    private static string Path(Transform t)
    {
        string path = t.name;
        for(Transform p = t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
        return path;
    }
}
