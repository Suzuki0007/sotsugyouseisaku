/*********************************************************************/
// * \file   Vista.cs
// * \brief  見晴らし：狭い通路を抜けて開けた所に出たとき、1 度だけゆっくり引いて、遠くの景色と高い所の灯りを見せる
// *
// * \author uh
/*********************************************************************/

using UnityEngine;

/// <summary>
/// 見晴らし（狭い → 開ける。息をのむ場所）
/// </summary>
///
/// ・付けた物の当たり判定（Is Trigger）に操作中のキャラが入ると、1 度だけ「見せるイベント」を流す（ゆっくり引く → 見せる → 戻す）
/// ・1 度見たことはセーブに残る（ロードしても 2 度目は流れない）。「何度でも」をオンにすると入るたびに
/// ・「手前の通路」を入れると、点検で通路が狭いか（3 マス以下）を見る。息をのむ場所の前は必ず狭く（暗く）する
/// ・1 つの階（部屋の型）に見晴らしは 1 つまで（多いとくどい。点検が注意を出す）
/// ・作り方：Hierarchy 右クリック > 演出 > マップ演出の型 > 見晴らし
[AddComponentMenu("マップの見た目/見晴らし")]
[RequireComponent(typeof(Collider2D))]
public class Vista : MonoBehaviour
{
    [SerializeField, Label("見せるイベント")]
    [Tooltip("入ったときに流す EventSequence（型で作ると、ゆっくり引く → 止まる → 戻すのカメラワーク）")]
    private EventSequence sequence;

    [SerializeField, Label("手前の通路")]
    [Tooltip("見晴らしの手前の狭い通路の範囲（四角の当たり判定）。点検で、短い方の幅が 3 マス以下かを見る")]
    private Collider2D corridor;

    [SerializeField, Label("何度でも")]
    [Tooltip("オフ＝1 度だけ（セーブに残る）。オン＝入るたびに見せる")]
    private bool repeat = false;

    [SerializeField, Label("セーブの ID")]
    [Tooltip("空なら階層の名前")]
    private string saveId = "";

    private string saveKey;
    private bool seen;

    /// <summary> 見たか（確かめ用） </summary>
    public bool Seen => seen;

    public Collider2D Corridor => corridor;
    public EventSequence Sequence => sequence;

    /// <summary> 狭いとみなす通路の幅（マス） </summary>
    public const float NarrowWidth = 3.0f;

    private void Start()
    {
        saveKey = "Vista/" + gameObject.scene.name + "/" + (string.IsNullOrEmpty(saveId) ? name : saveId);
        seen = !repeat && Save.Get(saveKey, false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if(seen || sequence == null) { return; }
        PlayerSwitchManager m = PlayerSwitchManager.Instance;
        GameObject current = m != null ? m.CurrentPlayer : null;
        if(current == null || other.attachedRigidbody == null || other.attachedRigidbody.gameObject != current) { return; }
        if(sequence.IsPlaying || EventSequence.IsBusy) { return; }
        if(!repeat) { seen = true; Save.SetPending(saveKey, true); }
        sequence.Play(gameObject);
    }

#if UNITY_EDITOR
    public void EditorSet(EventSequence seq, Collider2D corr, string id) { sequence = seq; corridor = corr; saveId = id; }

    private void OnDrawGizmosSelected()
    {
        if(corridor == null) { return; }
        Bounds b = corridor.bounds;
        float w = Mathf.Min(b.size.x, b.size.y);
        Gizmos.color = w <= NarrowWidth ? new Color(0.4f, 1.0f, 0.5f, 0.8f) : new Color(1.0f, 0.6f, 0.2f, 0.9f);
        Gizmos.DrawWireCube(b.center, b.size);
        UnityEditor.Handles.Label(b.center, "手前の通路（幅 " + w.ToString("0.0") + " マス）");
    }
#endif
}
