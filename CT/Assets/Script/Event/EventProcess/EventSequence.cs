/*********************************************************************/
// * \file   EventSequence.cs
// * \brief  イベントシーケンスのクラス
// *
// * \author 成田悠真
/*********************************************************************/

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// イベントのシーケンスを管理するクラス
/// </summary>
///
/// ・順番に実行：Actions を上から順に実行し、会話や待機など「終わるまで待つ」部品は終わってから次へ進む
/// ・すべて同時に実行：Actions を一度に実行する（以前の動き）
/// ・Actions が空なら、同じオブジェクトに付いている EventAction を上から順に使う
public class EventSequence : MonoBehaviour
{
    //=====================================================================
    // 型
    //=====================================================================

    public enum PlayMode
    {
        [InspectorName("順番に実行（会話などが終わるのを待つ）")]
        Sequential,

        [InspectorName("すべて同時に実行")]
        Simultaneous,
    }

    //=====================================================================
    // 変数
    //=====================================================================

    [SerializeField, Tooltip("実行のしかた")]
    private PlayMode playMode = PlayMode.Sequential;

    [SerializeField, Tooltip("実行中はプレイヤーを動けなくする（演出の待ち時間に歩き回らせたくないとき）")]
    private bool lockPlayer = false;

    [SerializeField, Tooltip("実行する部品。上から順に実行する（空なら同じオブジェクトの部品を上から順に使う）")]
    private List<EventAction> actions = new List<EventAction>();

    private Coroutine running;

    // プレイヤーを止めているシーケンスの数
    private static int lockCount;

    private bool isLocking;

    //=====================================================================
    // プロパティ
    //=====================================================================

    /// <summary>
    /// 実行中かどうか
    /// </summary>
    public bool IsPlaying => running != null;

    /// <summary>
    /// 順番に実行しているとき、今実行している部品（Inspector の表示用。実行していなければ null）
    /// </summary>
    public EventAction CurrentAction { get; private set; }

    /// <summary>
    /// プレイヤーを止めるシーケンスが実行中か（プレイヤーの操作側はこれを見て入力を止める）
    /// </summary>
    public static bool IsBusy => lockCount > 0;

    //=====================================================================
    // アクションの実行関数
    //=====================================================================

    /// <summary>
    /// アクションを実行する関数
    /// </summary>
    /// <param name="gameObject"> 実行するGameObject </param>
    public void Play(GameObject gameObject)
    {
        if(playMode == PlayMode.Simultaneous)
        {
            foreach(EventAction action in GetActions())
            {
                if(action == null) { continue; }
                action.Execute(gameObject);
            }
            return;
        }

        // 実行中にもう一度呼ばれたら無視する（会話中に同じイベントが重なるのを防ぐ）
        if(IsPlaying) { return; }

        if(!isActiveAndEnabled)
        {
            Debug.LogWarning($"{name}: 非表示のオブジェクトの EventSequence は順番に実行できません", this);
            return;
        }

        running = StartCoroutine(PlayRoutine(gameObject, 0, -1));
    }

    /// <summary>
    /// （12-03 uh 追加）順番に実行を、途中の部品から始める（確かめ用。first＝始める番号、onlyCount＝その数だけ流す〔-1 なら最後まで〕）
    /// </summary>
    public void PlayFrom(GameObject gameObject, int first, int onlyCount = -1)
    {
        if(IsPlaying || !isActiveAndEnabled) { return; }
        running = StartCoroutine(PlayRoutine(gameObject, Mathf.Max(0, first), onlyCount));
    }

    /// <summary> （12-03 uh 追加）最後に流したときの、部品ごとの始まりの時刻と長さ（秒。流れの一覧の「時間の帯」が使う） </summary>
    public IReadOnlyList<float> LastStarts => lastStarts;
    public IReadOnlyList<float> LastDurations => lastDurations;
    private readonly List<float> lastStarts = new List<float>();
    private readonly List<float> lastDurations = new List<float>();

    private IEnumerator PlayRoutine(GameObject gameObject, int first, int onlyCount)
    {
        SetLock(lockPlayer);

        // 実行中に Actions が変わっても大丈夫なようにコピーしておく
        List<EventAction> list = new List<EventAction>(GetActions());
        lastStarts.Clear(); lastDurations.Clear();
        for(int k = 0; k < list.Count; k++) { lastStarts.Add(-1.0f); lastDurations.Add(-1.0f); }
        float t0 = Time.time;
        int end = onlyCount < 0 ? list.Count : Mathf.Min(list.Count, first + onlyCount);

        int i = first;
        while(i < end)
        {
            // 「前と同時に始める」が続く部品をひとまとめにして、同時に始め、全部終わるまで待つ
            int groupEnd = i + 1;
            while(groupEnd < end && list[groupEnd] != null && list[groupEnd].StartWithPrevious) { groupEnd++; }

            if(groupEnd - i == 1)
            {
                EventAction action = list[i];
                if(action != null)
                {
                    CurrentAction = action;
                    lastStarts[i] = Time.time - t0;
                    yield return action.Run(gameObject);
                    lastDurations[i] = Time.time - t0 - lastStarts[i];
                }
            }
            else
            {
                int remaining = 0;
                for(int k = i; k < groupEnd; k++)
                {
                    if(list[k] == null) { continue; }
                    remaining++;
                    lastStarts[k] = Time.time - t0;
                    StartCoroutine(RunOne(list[k], gameObject, k, t0, () => remaining--));
                }
                CurrentAction = list[i];
                while(remaining > 0) { yield return null; }
            }
            i = groupEnd;
        }

        CurrentAction = null;
        SetLock(false);
        running = null;
    }

    private IEnumerator RunOne(EventAction action, GameObject gameObject, int index, float t0, System.Action done)
    {
        yield return action.Run(gameObject);
        lastDurations[index] = Time.time - t0 - lastStarts[index];
        done();
    }

    /// <summary>
    /// アクションが終了したときに呼ばれる関数
    /// </summary>
    /// <param name="gameObject"></param>
    public void Exit(GameObject gameObject)
    {
        foreach(EventAction action in GetActions())
        {
            if(action == null) { continue; }
            action.OnExit(gameObject);
        }
    }

    /// <summary>
    /// セーブから復元するときに呼ばれる関数（見た目だけを実行後の状態にする。待機はしない）
    /// </summary>
    /// <param name="gameObject"></param>
    public void Restore(GameObject gameObject)
    {
        foreach(EventAction action in GetActions())
        {
            if(action == null) { continue; }
            action.Restore(gameObject);
        }
    }

    /// <summary>
    /// 実行中のシーケンスを止める
    /// </summary>
    public void Stop()
    {
        // （12-03）同時に始めた部品のコルーチンも止める
        if(running != null) { StopAllCoroutines(); running = null; }
        CurrentAction = null;
        SetLock(false);
    }

    /// <summary>
    /// アクションを追加する（エディタのひな形作成用）
    /// </summary>
    public void AddAction(EventAction action)
    {
        if(action == null || actions.Contains(action)) { return; }
        actions.Add(action);
    }

    //=====================================================================
    // 補助
    //=====================================================================

    /// <summary>
    /// 実行する部品（Actions が空なら同じオブジェクトの部品）
    /// </summary>
    public IList<EventAction> GetActions()
    {
        if(actions.Count > 0) { return actions; }

        return GetComponents<EventAction>();
    }

    private void SetLock(bool value)
    {
        if(isLocking == value) { return; }

        isLocking = value;
        lockCount += value ? 1 : -1;
        if(lockCount < 0) { lockCount = 0; }
    }

    // 実行中に非表示・破棄されるとコルーチンが止まるので、ロックを解除しておく
    private void OnDisable()
    {
        running = null;
        CurrentAction = null;
        SetLock(false);
    }

    // ドメインリロードを無効にしていても、再生のたびに数え直す
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        lockCount = 0;
    }
}
