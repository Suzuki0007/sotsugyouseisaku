/*********************************************************************/
// * \file   EventAction.cs
// * \brief  イベントアクションのクラス
// *
// * \author 成田悠真
/*********************************************************************/

using System.Collections;
using UnityEngine;

/// <summary>
/// イベント時に実行されるアクションのクラス
/// </summary>
public abstract class EventAction : MonoBehaviour
{
    // （12-03 uh 追加）順番に実行するとき、前の部品と同時に始める（流れの一覧の「⇉ 同時」。Inspector では流れの一覧から切り替える）
    [SerializeField, HideInInspector]
    private bool startWithPrevious = false;

    /// <summary> 順番に実行するとき、前の部品と同時に始めるか（カメラと歩きと音を同時に、など） </summary>
    public bool StartWithPrevious { get => startWithPrevious; set => startWithPrevious = value; }

    /// <summary>
    /// アクションを実行する純粋仮想関数
    /// </summary>
    /// <param name="gameObject"></param>
    public abstract void Execute(GameObject gameObject);

    /// <summary>
    /// 順番に実行するときに呼ばれる仮想関数
    /// </summary>
    /// <param name="gameObject"></param>
    ///
    /// 終わるまで次のアクションを待たせたいもの（会話・待機・アニメなど）がオーバーライドする
    /// 何もしなければ Execute を呼んですぐに次へ進む
    public virtual IEnumerator Run(GameObject gameObject)
    {
        Execute(gameObject);
        yield break;
    }

    /// <summary>
    /// アクションが終了したときに呼ばれる仮想関数
    /// </summary>
    /// <param name="gameObject"></param>
    public virtual void OnExit(GameObject gameObject) { }

    /// <summary>
    /// セーブから復元するときに呼ばれる仮想関数
    /// </summary>
    /// <param name="gameObject"></param>
    ///
    /// 会話やSEは鳴らさず、見た目（表示・非表示、スプライトなど）だけを
    /// 実行後の状態にしたいアクションがオーバーライドする
    public virtual void Restore(GameObject gameObject) { }
}
