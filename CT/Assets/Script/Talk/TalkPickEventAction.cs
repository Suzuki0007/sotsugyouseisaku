/*********************************************************************/
// * \file   TalkPickEventAction.cs
// * \brief  イベントの部品「会話を選ぶ」：条件と優先度の付いた候補から、今いちばん合う会話を 1 つ出す（シーンの作業台 段階 4）
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// イベントの部品「会話を選ぶ」（たくさん書いておくと、今の状態にいちばん合う 1 つが出る）
/// </summary>
///
/// ・候補ごとに 会話・条件・優先度・一度だけ を決める。条件を満たす候補のうち、優先度がいちばん大きい物を出す（同じなら上の物）
/// ・「一度だけ」の候補は一度出たら二度と出ない（セーブする）。何度でも出る候補を一番下に置いておくと、いつも何か言う
/// ・調べる場面（何度でも）の流れに置くと、調べるたびに状況に合った一言になる
/// ・台本（会話の CSV）では「#! 会話を選ぶ」〜「#! 選ぶおわり」の間に、「#? 優先=2 一度だけ 条件=フラグ:ON」と会話を並べて書ける
public class TalkPickEventAction : EventAction
{
    /// <summary> 候補 </summary>
    [System.Serializable]
    public class Candidate
    {
        [Label("会話")] public DialogueData talk;
        [Label("条件")]
        [Tooltip("満たしているときだけ候補になる（空ならいつも）")]
        public GameCondition condition = new GameCondition();
        [Label("優先度")]
        [Tooltip("大きいほど先に選ばれる")]
        public int priority = 0;
        [Label("一度だけ")]
        [Tooltip("一度出たら二度と出ない（セーブする）")]
        public bool once = false;
    }

    [SerializeField]
    [Tooltip("候補（条件を満たす物のうち、優先度がいちばん大きい物を出す）")]
    private List<Candidate> candidates = new List<Candidate>();

    [SerializeField, Label("セーブ用の ID")]
    [Tooltip("一度だけの候補を記録する ID（空なら名前の階層）")]
    private string saveId = "";

    /// <summary> 最後に選んだ候補の番号（確かめ用。なければ -1） </summary>
    public int LastPicked { get; private set; } = -1;

    public List<Candidate> Candidates => candidates;

    /// <summary> 今選ぶ候補（なければ -1） </summary>
    public int Pick()
    {
        int best = -1;
        for(int i = 0; i < candidates.Count; i++)
        {
            Candidate c = candidates[i];
            if(c == null || c.talk == null) { continue; }
            if(c.once && Save.Get(Key(i), false)) { continue; }
            if(c.condition != null && !c.condition.IsEmpty && !c.condition.IsMet()) { continue; }
            if(best < 0 || c.priority > candidates[best].priority) { best = i; }
        }
        return best;
    }

    public override void Execute(GameObject player)
    {
        int i = Pick();
        LastPicked = i;
        if(i < 0 || DialogueManager.Instance == null) { return; }
        if(candidates[i].once) { Save.SetPending(Key(i), true); }
        DialogueManager.Instance.StartDialogue(candidates[i].talk, null);
    }

    public override IEnumerator Run(GameObject player)
    {
        while(DialogueManager.Instance != null && DialogueManager.Instance.IsTalking) { yield return null; }
        int i = Pick();
        LastPicked = i;
        if(i < 0 || DialogueManager.Instance == null) { yield break; }
        if(candidates[i].once) { Save.SetPending(Key(i), true); }
        bool closed = false;
        DialogueManager.Instance.StartDialogue(candidates[i].talk, () => closed = true);
        while(!closed && DialogueManager.Instance != null && DialogueManager.Instance.IsTalking) { yield return null; }
    }

    private string Key(int index)
    {
        string id = string.IsNullOrEmpty(saveId) ? ScenePath(transform) : saveId;
        return "TalkPick/" + gameObject.scene.name + "/" + id + "/" + index;
    }

    private static string ScenePath(Transform t)
    {
        string path = t.name;
        for(Transform p = t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
        return path;
    }
}
