/*********************************************************************/
// * \file   MomentChecks.cs
// * \brief  場面とイベントの落とし穴の点検（シーンチェックの一部。12-01 に S05・S06・S16 を作ってつまずいた所を止める。シーンの作業台 段階 3）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 場面・イベントの落とし穴の点検（SceneChecker.CheckScene の最後から呼ぶ）
/// </summary>
public static class MomentChecks
{
    public static void Check(Scene scene, System.Action<SceneChecker.Level, Object, string> add)
    {
        var moments = new List<SceneMoment>();
        var starts = new List<SceneStartEvent>();
        var reactions = new List<GimmickReaction>();
        var spawns = new List<PlayerSpawnPoint>();
        var rooms = new List<PlanRoom>();
        foreach(GameObject root in scene.GetRootGameObjects())
        {
            moments.AddRange(root.GetComponentsInChildren<SceneMoment>(true));
            starts.AddRange(root.GetComponentsInChildren<SceneStartEvent>(true));
            reactions.AddRange(root.GetComponentsInChildren<GimmickReaction>(true));
            spawns.AddRange(root.GetComponentsInChildren<PlayerSpawnPoint>(true));
            rooms.AddRange(root.GetComponentsInChildren<PlanRoom>(true));
        }

        // ---- 場面 ----
        foreach(SceneMoment m in moments)
        {
            EventSequence seq = m.GetComponent<EventSequence>();
            int count = seq != null ? seq.GetActions().Count : 0;
            if(count == 0) { add(SceneChecker.Level.Warning, m, "場面の流れが空です（部品を足す）"); }

            bool needsArea = m.TriggerKind == SceneMoment.Trigger.EnterArea || m.TriggerKind == SceneMoment.Trigger.Interact;
            Collider2D col = m.GetComponent<Collider2D>();
            if(needsArea && (col == null || !col.isTrigger)) { add(SceneChecker.Level.Error, m, "きっかけが「範囲に入る／調べる」なのに、Is Trigger の当たり判定がありません"); }
            if(m.TriggerKind == SceneMoment.Trigger.ConditionMet && (m.Condition == null || m.Condition.IsEmpty)) { add(SceneChecker.Level.Error, m, "きっかけが「条件を満たしたとき」なのに、条件が空です（いつまでも流れません）"); }

            // 終わったら立てるフラグを、流れの途中でも立てている（途中のロードで、場面がもう一度流れなくなる）
            if(m.DoneFlag != null && seq != null)
            {
                foreach(EventAction a in seq.GetActions())
                {
                    if(a is SetFlagEventAction sf && SetsFlag(sf, m.DoneFlag)) { add(SceneChecker.Level.Warning, a, "「終わったら立てるフラグ」（" + m.DoneFlag.name + "）を流れの中でも立てています。場面が最後に自動で立てるので、流れからは外してください（途中のロードに強くなる）"); }
                }
            }
            if(!m.Once && m.DoneFlag == null && m.TriggerKind == SceneMoment.Trigger.Arrive && (m.Condition == null || m.Condition.IsEmpty))
            {
                add(SceneChecker.Level.Info, m, "着いたときの場面が「一度だけ」でなく条件もないので、シーンに来るたびに流れます");
            }

            // 出現位置に立ったとき、入ると流れる場面の範囲に触れる
            if(m.TriggerKind == SceneMoment.Trigger.EnterArea && col != null)
            {
                foreach(PlayerSpawnPoint sp in spawns)
                {
                    Vector2 feet = (Vector2)sp.transform.position + new Vector2(0.0f, -0.6f);
                    if(col.bounds.Contains(new Vector3(feet.x, feet.y, col.bounds.center.z))) { add(SceneChecker.Level.Warning, m, "出現位置「" + sp.SpawnPointId + "」に着いた瞬間に、この場面の範囲に入ります"); }
                }
            }
        }

        // 着いたときの場面が、同じ条件で 2 つ以上（同時に流れる）
        var arrive = moments.FindAll(m => m.TriggerKind == SceneMoment.Trigger.Arrive && m.isActiveAndEnabled);
        for(int i = 0; i < arrive.Count; i++)
        {
            for(int j = i + 1; j < arrive.Count; j++)
            {
                if(SameCondition(arrive[i].Condition, arrive[j].Condition)) { add(SceneChecker.Level.Warning, arrive[j], "着いたときの場面「" + arrive[i].name + "」と同じ条件です（同時に流れます）"); }
            }
        }

        // ---- 前の作り方：着いたとき（SceneStartEvent）の「1 回だけ」のフラグを、流れの途中で立てている ----
        foreach(SceneStartEvent st in starts)
        {
            var so = new UnityEditor.SerializedObject(st);
            var seqProp = so.FindProperty("sequence");
            EventSequence seq = seqProp != null && seqProp.objectReferenceValue != null ? (EventSequence)seqProp.objectReferenceValue : st.GetComponent<EventSequence>();
            if(seq == null) { continue; }
            IList<EventAction> acts = seq.GetActions();
            var offFlags = OffFlags(so.FindProperty("condition"));
            for(int i = 0; i < acts.Count; i++)
            {
                if(!(acts[i] is SetFlagEventAction sf)) { continue; }
                foreach(GameFlag f in offFlags)
                {
                    if(!SetsFlag(sf, f)) { continue; }
                    bool lastish = true;
                    for(int k = i + 1; k < acts.Count; k++) { if(!(acts[k] is SetFlagEventAction) && !(acts[k] is AutoSaveEventAction)) { lastish = false; break; } }
                    if(!lastish) { add(SceneChecker.Level.Warning, sf, "着いたときのイベントの「1 回だけ」のフラグ（" + f.name + "）を流れの途中で立てています。最後に立ててください（途中でセーブ・ロードすると、続きが二度と流れない）"); }
                }
            }
        }

        // ---- 見た目の切り替え：同じ物を 2 つ以上の「条件で動く物」が表示・非表示にしている（ぶつかる） ----
        var owner = new Dictionary<GameObject, GimmickReaction>();
        foreach(GimmickReaction r in reactions)
        {
            foreach(GameObject go in Concat(r.ShowWhenMet, r.HideWhenMet))
            {
                if(go == null) { continue; }
                if(owner.TryGetValue(go, out GimmickReaction other) && other != r) { add(SceneChecker.Level.Warning, r, "「" + go.name + "」の表示を「" + other.name + "」も切り替えています（ぶつかります。1 つにまとめる）"); }
                else { owner[go] = r; }
            }
        }
        // （イベントの「表示を切り替える」＋同じ物を「条件で動く物」で残す、はロードに強くするいつもの組み方なので知らせない）

        // ---- 部屋の大きさ ----
        foreach(PlanRoom pr in rooms)
        {
            string w = pr.SizeWarning();
            if(w != "") { add(SceneChecker.Level.Info, pr, "部屋の形「" + pr.name + "」：" + w); }
        }
    }

    private static IEnumerable<GameObject> Concat(IReadOnlyList<GameObject> a, IReadOnlyList<GameObject> b)
    {
        foreach(GameObject g in a) { yield return g; }
        foreach(GameObject g in b) { yield return g; }
    }

    /// <summary> 部品「フラグを設定」がこのフラグを ON にするか </summary>
    private static bool SetsFlag(SetFlagEventAction a, GameFlag flag)
    {
        var so = new UnityEditor.SerializedObject(a);
        var list = so.FindProperty("flags");
        if(list == null) { return false; }
        for(int i = 0; i < list.arraySize; i++)
        {
            var e = list.GetArrayElementAtIndex(i);
            var f = e.FindPropertyRelative("flag");
            var v = e.FindPropertyRelative("value");
            if(f != null && f.objectReferenceValue == flag && (v == null || v.boolValue)) { return true; }
        }
        return false;
    }

    /// <summary> 条件の中の「OFF」のフラグ </summary>
    private static List<GameFlag> OffFlags(UnityEditor.SerializedProperty condition)
    {
        var result = new List<GameFlag>();
        if(condition == null) { return result; }
        var flags = condition.FindPropertyRelative("flags");
        if(flags == null) { return result; }
        for(int i = 0; i < flags.arraySize; i++)
        {
            var e = flags.GetArrayElementAtIndex(i);
            var f = e.FindPropertyRelative("flag").objectReferenceValue as GameFlag;
            var st = e.FindPropertyRelative("state");
            if(f != null && st != null && st.enumValueIndex == (int)FlagCondition.State.Off) { result.Add(f); }
        }
        return result;
    }

    private static bool SameCondition(GameCondition a, GameCondition b)
    {
        bool ea = a == null || a.IsEmpty, eb = b == null || b.IsEmpty;
        if(ea || eb) { return ea && eb; }
        return JsonUtility.ToJson(a) == JsonUtility.ToJson(b);
    }
}
