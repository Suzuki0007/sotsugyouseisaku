/*********************************************************************/
// * \file   SceneMoment.cs
// * \brief  場面：きっかけ・条件・一度だけ・流れ・終わったら立てるフラグ・オートセーブを 1 つにまとめた物（シーンの作業台 段階 3）
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using UnityEngine;

/// <summary>
/// 場面（きっかけ＋条件＋流れ＋終わったら立てるフラグを 1 つに）
/// </summary>
///
/// ・同じオブジェクトの「流れ」（EventSequence）を、きっかけ（着いたとき／範囲に入ったとき／調べたとき／条件を満たしたとき）で実行する
/// ・「終わったら立てるフラグ」は流れが**全部終わってから**立てる（途中でセーブ・ロードしても、もう一度最初から流れる）
/// ・「一度だけ」なら、終わったことを覚えて二度と流れない。ロードしたときは、流れの見た目だけ終わった後にする
/// ・「終わったらオートセーブ」で、通り道が変わる場面の最後のオートセーブを忘れない
/// ・作り方：シーンの作業台の「場面」タブのひな形から（Hierarchy 右クリック > イベント > 場面 でも）
[AddComponentMenu("イベント/場面")]
[RequireComponent(typeof(EventSequence))]
public class SceneMoment : Intaractable, IInteractPrompt
{
    //=====================================================================
    // 型
    //=====================================================================

    /// <summary> きっかけ（番号で保存されるので末尾に足す） </summary>
    public enum Trigger
    {
        [InspectorName("シーンに着いたとき")] Arrive = 0,
        [InspectorName("範囲に入ったとき")] EnterArea = 1,
        [InspectorName("調べたとき（E キー）")] Interact = 2,
        [InspectorName("条件を満たしたとき")] ConditionMet = 3,
    }

    //=====================================================================
    // 変数
    //=====================================================================

    [SerializeField, Label("きっかけ")]
    [Tooltip("着いたとき：シーンに着いたら／範囲に入ったとき・調べたとき：同じオブジェクトの Is Trigger の当たり判定／条件を満たしたとき：条件がそろった瞬間")]
    private Trigger trigger = Trigger.Arrive;

    [SerializeField, Label("条件")]
    [Tooltip("すべて満たしているときだけ流す（空ならいつも）。「条件を満たしたとき」では、これがきっかけになる")]
    private GameCondition condition = new GameCondition();

    [SerializeField, Label("着いた時点で満たしていれば流す")]
    [Tooltip("きっかけが「条件を満たしたとき」のとき：シーンに着いた時点で、もう条件を満たしていても流す（ほかの部屋で直して戻ってきたとき、など）")]
    private bool runIfMetOnArrive = false;

    [SerializeField, Label("一度だけ")]
    [Tooltip("オン：一度流れ終わったら、二度と流れない（終わったことはセーブする）")]
    private bool once = true;

    [SerializeField, Label("終わったら立てるフラグ")]
    [Tooltip("流れが全部終わってから立てる（空でもよい）。ほかの場面・見た目の切り替えの条件に使う")]
    private GameFlag doneFlag;

    [SerializeField, Label("終わったらオートセーブ")]
    [Tooltip("流れが終わったら、今のキャラの位置でオートセーブする（入口に戻れなくなる・通り道が変わる場面では必ずオン）")]
    private bool autoSave = true;

    [SerializeField, Label("始めるまでの時間（秒）", 0.0f)]
    private float delay = 0.0f;

    [SerializeField, Label("最初から暗転しておく")]
    [Tooltip("着いたとき：流す場合、シーンの最初から画面を真っ暗にしておく（流れの中の「画面の暗転」で明るくする）")]
    private bool startDark = false;

    [SerializeField, Label("キーの案内の文")]
    [Tooltip("調べたとき：近づいたときに出す「[E] ○○」の文")]
    private string promptLabel = "調べる";

    [SerializeField, Label("セーブ用の ID")]
    [Tooltip("一度だけのときに、終わったことを記録する ID（空なら名前の階層）。名前を変えても記録を残したいときに入れる")]
    private string saveId = "";

    [SerializeField, TextArea(1, 4), Label("メモ")]
    [Tooltip("何の場面か（台本の ID・演出のメモ。ゲームには出ない）")]
    private string memo = "";

    private EventSequence sequence;
    private bool running;
    private bool done;
    private bool lastMet;
    private string saveKey;

    //=====================================================================
    // プロパティ
    //=====================================================================

    public Trigger TriggerKind { get => trigger; set => trigger = value; }
    public GameCondition Condition => condition;
    public bool Once { get => once; set => once = value; }
    public bool RunIfMetOnArrive { get => runIfMetOnArrive; set => runIfMetOnArrive = value; }
    public GameFlag DoneFlag { get => doneFlag; set => doneFlag = value; }
    public bool AutoSave { get => autoSave; set => autoSave = value; }
    public float Delay { get => delay; set => delay = value; }
    public bool StartDark { get => startDark; set => startDark = value; }
    public string Memo { get => memo; set => memo = value; }
    public string PromptText { get => promptLabel; set => promptLabel = value; }
    public EventSequence Sequence => sequence != null ? sequence : GetComponent<EventSequence>();

    /// <summary> 流れ終わったか（一度だけのとき） </summary>
    public bool IsDone => done;

    /// <summary> 流れている途中か </summary>
    public bool IsRunning => running;

    public bool PromptVisible => trigger == Trigger.Interact && player != null && CanRun();
    public string PromptLabel => promptLabel;

    //=====================================================================
    // 実行
    //=====================================================================

    private void Awake()
    {
        sequence = GetComponent<EventSequence>();
        saveKey = "Moment/" + gameObject.scene.name + "/" + (string.IsNullOrEmpty(saveId) ? ScenePath(transform) : saveId);
        done = once && (Save.Get(saveKey, false) || (doneFlag != null && GameFlags.Get(doneFlag)));
        if(trigger == Trigger.Arrive && startDark && CanRun()) { ScreenCurtain.Fade(1.0f, 0.0f, Color.black); }
    }

    private IEnumerator Start()
    {
        // ロード：終わった場面は、見た目だけ終わった後にする
        if(done && sequence != null) { sequence.Restore(gameObject); }
        lastMet = CondMet();
        bool arriveMet = trigger == Trigger.ConditionMet && runIfMetOnArrive && lastMet;
        if((trigger != Trigger.Arrive && !arriveMet) || !CanRun()) { yield break; }
        // プレイヤーの生成など、ほかの Start が終わるのを待つ
        yield return null;
        Begin();
    }

    /// <summary> 条件を満たしたとき：満たした瞬間に流す（Update は土台が使うので LateUpdate で見る） </summary>
    private void LateUpdate()
    {
        if(trigger != Trigger.ConditionMet) { return; }
        bool met = CondMet();
        if(met && !lastMet && CanRun()) { Begin(); }
        lastMet = met;
    }

    protected override void OnPlayerEnter(GameObject enteredPlayer)
    {
        if(trigger == Trigger.EnterArea && CanRun()) { Begin(); }
    }

    protected override void Interact()
    {
        if(trigger == Trigger.Interact && CanRun()) { Begin(); }
    }

    /// <summary> 今流せるか（流れていない・一度だけで終わっていない・条件） </summary>
    public bool CanRun()
    {
        if(running || done || Sequence == null) { return false; }
        return condition == null || condition.IsEmpty || condition.IsMet();
    }

    private bool CondMet() => condition != null && !condition.IsEmpty && condition.IsMet();

    /// <summary> きっかけに関係なく流す（作業台・確かめ用） </summary>
    public void Begin()
    {
        if(running || !isActiveAndEnabled) { return; }
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        running = true;
        // ほかのイベント（入力を止める流れ）が流れている間は待つ（着いたときの場面と、直した場面が続けて起きるときなど）
        while(EventSequence.IsBusy) { yield return null; }
        if(delay > 0.0f) { yield return new WaitForSeconds(delay); }
        EventSequence seq = Sequence;
        seq.Play(gameObject);
        while(seq.IsPlaying) { yield return null; }

        // 全部終わってから：フラグ → 一度だけの記録 → オートセーブ
        if(doneFlag != null) { GameFlags.Set(doneFlag, true); }
        if(once) { done = true; Save.SetPending(saveKey, true); }
        running = false;
        if(autoSave)
        {
            Vector2 at = transform.position;
            PlayerSwitchManager m = PlayerSwitchManager.Instance;
            if(m != null && m.CurrentPlayer != null) { at = m.CurrentPlayer.transform.position; }
            GameSession.AutoSaveAt(gameObject.scene.name, at);
        }
    }

    private static string ScenePath(Transform target)
    {
        string path = target.name;
        for(Transform parent = target.parent; parent != null; parent = parent.parent) { path = parent.name + "/" + path; }
        return path;
    }
}
