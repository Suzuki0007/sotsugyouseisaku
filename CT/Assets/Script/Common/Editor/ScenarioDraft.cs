/*********************************************************************/
// * \file   ScenarioDraft.cs
// * \brief  確かめの下書き：開いているシーンの場面・出口から、テストシナリオの下書きを作る（シーンの作業台 段階 7）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// テストシナリオの下書き（Tests/Scenarios/_drafts/&lt;シーン&gt;.txt。直してから Tests/Scenarios/ へ移す）
/// </summary>
///
/// ・場面（着いたとき・調べる・入る・条件）ごとに、立つ位置（足元が範囲に入る所）・キー・待つ・終わったフラグの確かめを並べる
/// ・最後にオートセーブ → ロード（タイトル → つづきから）→ 確かめ → エラーなし
/// ・会話のある場面は「advance all」を入れる。条件が足りない場面は順番を直す（下書きは置いた順・きっかけの順）
public static class ScenarioDraft
{
    public const string Dir = "Tests/Scenarios/_drafts";

    public static string Build(Scene scene)
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.Append("# 下書き（シーンの作業台が作った）：").Append(scene.name).Append("。直してから Tests/Scenarios/ へ移す（ファイル名は英小文字と _）\n");
        sb.Append("# 書き方：Docs/テストシナリオの書き方.md。warp の座標は「足元（0.6 下）が範囲に入る」ように作ってある\n");
        sb.Append("scene ").Append(scene.name).Append('\n');
        sb.Append("save on\n");
        sb.Append("wait 1\n");
        sb.Append("expect eval !UnityEditor.EditorApplication.isPaused             # 着いた瞬間のエラーで止まっていない\n");

        var moments = new List<SceneMoment>();
        var exits = new List<ExitLink>();
        foreach(GameObject root in scene.GetRootGameObjects())
        {
            moments.AddRange(root.GetComponentsInChildren<SceneMoment>(true));
            exits.AddRange(root.GetComponentsInChildren<ExitLink>(true));
        }
        moments.Sort((a, b) => Order(a).CompareTo(Order(b)));
        string lastFlag = null;
        foreach(SceneMoment m in moments)
        {
            sb.Append("# ---- 場面：").Append(m.name).Append("（").Append(TriggerName(m.TriggerKind)).Append(m.Once ? "・一度だけ" : "").Append("） ----\n");
            if(m.Condition != null && !m.Condition.IsEmpty)
            {
                sb.Append("# 条件：");
                foreach(FlagCondition f in m.Condition.flags) { if(f.flag != null) { sb.Append(f.flag.name).Append(f.state == FlagCondition.State.On ? " ON " : " OFF "); } }
                sb.Append("（足りないなら前の場面を先に）\n");
            }
            bool talk = HasTalk(m);
            switch(m.TriggerKind)
            {
                case SceneMoment.Trigger.Arrive:
                    break;
                case SceneMoment.Trigger.ConditionMet:
                    sb.Append("# （条件がそろうと流れる。前の場面のあとで）\n");
                    break;
                default:
                {
                    Vector2 p = StandPoint(m);
                    sb.Append("wait until 5 !EventSequence.IsBusy\n");
                    sb.Append("warp ").Append(p.x.ToString("0.##", inv)).Append(',').Append(p.y.ToString("0.##", inv)).Append("                 # ").Append(m.name).Append(" の範囲の中\n");
                    sb.Append("wait 0.8\n");
                    if(m.TriggerKind == SceneMoment.Trigger.Interact) { sb.Append("key E\n"); }
                    break;
                }
            }
            if(talk) { sb.Append("expect within 5 DialogueManager.Instance != null && DialogueManager.Instance.IsTalking\nadvance all\n"); }
            if(m.DoneFlag != null)
            {
                sb.Append("expect within 10 GameFlags.Get(UnityEditor.AssetDatabase.LoadAssetAtPath<GameFlag>(\"").Append(AssetDatabase.GetAssetPath(m.DoneFlag)).Append("\"))\n");
                lastFlag = AssetDatabase.GetAssetPath(m.DoneFlag);
            }
            else { sb.Append("wait until 10 !EventSequence.IsBusy\n"); }
        }

        sb.Append("# ---- ロード（タイトル → つづきから）：終わった場面がもう一度流れない ----\n");
        sb.Append("wait until 5 !EventSequence.IsBusy\nautosave\nreload\nwait 1.5\n");
        sb.Append("expect within 4 UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == \"").Append(scene.name).Append("\"\n");
        sb.Append("expect eval !EventSequence.IsBusy\n");
        if(lastFlag != null) { sb.Append("expect eval GameFlags.Get(UnityEditor.AssetDatabase.LoadAssetAtPath<GameFlag>(\"").Append(lastFlag).Append("\"))\n"); }

        foreach(ExitLink e in exits)
        {
            if(string.IsNullOrEmpty(e.TargetScene)) { continue; }
            var box = e.GetComponent<BoxCollider2D>();
            Vector2 c = box != null ? (Vector2)e.transform.TransformPoint(box.offset) : (Vector2)e.transform.position;
            sb.Append("# ---- 出口 ").Append(e.ExitId).Append(" → ").Append(e.TargetScene).Append("（別のシナリオに分けてもよい） ----\n");
            sb.Append("warp ").Append(c.x.ToString("0.##", inv)).Append(',').Append((c.y + 0.6f).ToString("0.##", inv)).Append("                 # 出口の上\n");
            sb.Append("expect within 6 UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == \"").Append(e.TargetScene).Append("\"\n");
            break;   // 1 つだけ（移ったあとはこのシーンではないので）
        }
        sb.Append("expect no-error\n");
        return sb.ToString();
    }

    /// <summary> 下書きを書く。書いたパスを返す </summary>
    public static string Write(Scene scene)
    {
        Directory.CreateDirectory(Dir);
        string path = Dir + "/" + scene.name + ".txt";
        File.WriteAllText(path, Build(scene), new UTF8Encoding(false));
        return path;
    }

    /// <summary> 足元（位置の 0.6 下）が範囲の真ん中に来る立ち位置 </summary>
    private static Vector2 StandPoint(SceneMoment m)
    {
        var box = m.GetComponent<BoxCollider2D>();
        Vector2 c = box != null ? (Vector2)m.transform.TransformPoint(box.offset) : (Vector2)m.transform.position;
        return c + new Vector2(0.0f, 0.6f);
    }

    private static bool HasTalk(SceneMoment m)
    {
        var seq = m.GetComponent<EventSequence>();
        if(seq == null) { return false; }
        foreach(EventAction a in seq.GetActions()) { if(a is DialogueEventAction || a is TalkPickEventAction) { return true; } }
        return false;
    }

    private static int Order(SceneMoment m) => m.TriggerKind == SceneMoment.Trigger.Arrive ? 0 : m.TriggerKind == SceneMoment.Trigger.ConditionMet ? 3 : 1;

    private static string TriggerName(SceneMoment.Trigger t) => t == SceneMoment.Trigger.Arrive ? "着いたとき" : t == SceneMoment.Trigger.EnterArea ? "入ったとき" : t == SceneMoment.Trigger.Interact ? "調べたとき" : "条件で";
}
