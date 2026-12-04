/*********************************************************************/
// * \file   ChaseNoah.cs
// * \brief  表示されている間、ノアに向かって追いかける影（戦わない。ふれたときのことは ItemInteraction の「エリアに入ったとき」で）
// *
// * \author kura
/*********************************************************************/

using UnityEngine;

/// <summary>
/// ノアを追いかける影
/// </summary>
///
/// ・表示されている間だけ、ノアの足もとへまっすぐ向かう（壁は通り抜ける）
/// ・イベントの流れが動いている間は止まる
/// ・離れすぎると少し速くなる（置いていかれて、怖くなくなるのを防ぐ）
[AddComponentMenu("マップの見た目/ノアを追いかける影")]
public class ChaseNoah : MonoBehaviour
{
    [SerializeField, Label("速さ", 0.0f)]
    [Tooltip("ノアの歩く速さは 3。それより少し遅くすると、走り続ければ逃げきれる")]
    private float speed = 2.7f;

    [SerializeField, Label("離れたときの速さ", 0.0f)]
    [Tooltip("「離れた」距離より遠いときの速さ")]
    private float farSpeed = 3.3f;

    [SerializeField, Label("離れた、と見る距離（マス）", 0.0f)]
    private float farDistance = 4.0f;

    [SerializeField, Label("揺れの大きさ", 0.0f)]
    [Tooltip("影のふくらみ・縮みの大きさ。0 なら揺れない")]
    private float wobble = 0.06f;

    // ノアの位置（腰）から足もとまで
    private const float FeetOffset = 0.8f;

    private Vector3 baseScale;

    private void Awake()
    {
        baseScale = transform.localScale;
    }

    private void Update()
    {
        float w = Mathf.Sin(Time.time * 6.0f) * wobble;
        transform.localScale = new Vector3(baseScale.x * (1.0f + w), baseScale.y * (1.0f - w), baseScale.z);

        if(EventSequence.IsBusy) { return; }
        PlayerSwitchManager manager = PlayerSwitchManager.Instance;
        if(manager == null || manager.Noah == null) { return; }

        Vector3 target = manager.Noah.transform.position;
        target.y -= FeetOffset;
        target.z = transform.position.z;
        float now = Vector2.Distance(transform.position, target) > farDistance ? farSpeed : speed;
        transform.position = Vector3.MoveTowards(transform.position, target, now * Time.deltaTime);
    }
}
