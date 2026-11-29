/*********************************************************************/
// * \file   LoopMotion.cs
// * \brief  回る・揺れる・往復する物：歯車・ピストン・吊りランタンの揺れなど、ずっと動き続ける物（条件で動き出す・止まる）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 回る・揺れる・往復（歯車・ピストン・吊りランタン・浮かぶ物）
/// </summary>
///
/// ・付けた物を、回す／振り子のように揺らす／決めた向きへ往復させる／ふわふわ上下させる／大きさを脈打たせる
/// ・「動く条件」を満たしている間だけ動く（空ならいつも）。動き出す・止まるときは「なめらかさ」の秒数で速さを上げ下げする（急に止まらない）
/// ・条件はフラグ・仕掛けの状態なので、ロードしても同じ状態から始まる
/// ・揺らす・回すときの中心は、付けた物の位置（吊りランタンは吊り元に空の親を置いて、その親に付ける。小物の置き場の「揺れる」は自動でそうなる）
/// ・Add Component > マップの見た目 > 回る・揺れる・往復
[AddComponentMenu("マップの見た目/回る・揺れる・往復")]
public class LoopMotion : MonoBehaviour
{
    /// <summary> 動き方（番号で保存されるので末尾に足す） </summary>
    public enum Kind
    {
        [InspectorName("回る（歯車）")] Rotate = 0,
        [InspectorName("揺れる（振り子・吊りランタン）")] Swing = 1,
        [InspectorName("往復（ピストン・行ったり来たり）")] Shuttle = 2,
        [InspectorName("浮かぶ（ふわふわ上下）")] Float = 3,
        [InspectorName("脈打つ（大きさ）")] Pulse = 4,
    }

    //=====================================================================
    // 変数
    //=====================================================================

    [SerializeField, Label("動き方")]
    private Kind kind = Kind.Rotate;

    [SerializeField, Label("速さ")]
    [Tooltip("回る：1 秒に何度（マイナスで逆回り）。ほかは 1 秒に何往復（0.5 なら 2 秒で 1 往復）")]
    private float speed = 45.0f;

    [SerializeField, Label("大きさ")]
    [Tooltip("揺れる：片側に何度。往復：向き（下）へ何マス。浮かぶ：何マス上下。脈打つ：大きさを何割変える")]
    private float amount = 8.0f;

    [SerializeField, Label("往復の向き")]
    [Tooltip("往復のとき、どちらへ動くか（長さは「大きさ」）")]
    private Vector2 direction = Vector2.up;

    [SerializeField, Label("ずらし（0〜1）", 0.0f, 1.0f)]
    [Tooltip("同じ物を並べたとき、動きの始まりをずらす（全部そろうと機械的に見える）")]
    private float phase = 0.0f;

    [SerializeField]
    [Tooltip("動く条件（すべて満たす間だけ動く。空ならいつも動く）。蒸気機関を起動したら回り出す、など")]
    private List<GameCondition> conditions = new List<GameCondition>();

    [SerializeField, Label("なめらかさ（秒）", 0.0f)]
    [Tooltip("動き出す・止まるとき、この秒数をかけて速さを上げ下げする。0 ならすぐ")]
    private float rampSeconds = 1.5f;

    [SerializeField, Label("止まると元の形に戻す")]
    [Tooltip("オン：止まったら置いた位置・角度へ戻る（ピストン・揺れ）。オフ：止まった所で止まる（歯車）")]
    private bool returnWhenStopped = true;

    private Vector3 basePos;
    private Quaternion baseRot;
    private Vector3 baseScale;
    private float time;          // 動いた分の時間（速さの割合をかけて進める）
    private float rate;          // 今の速さの割合（0〜1）
    private float checkTimer;
    private bool running;
    private bool forced;         // 外から動かす／止める
    private bool forcedValue;

    /// <summary> 今動いているか（速さの割合が 0 より大きい） </summary>
    public bool IsMoving => rate > 0.001f;

    /// <summary> 今の速さの割合（0〜1。確かめ用） </summary>
    public float Rate => rate;

    //=====================================================================
    // 公開
    //=====================================================================

    /// <summary> 条件に関係なく動かす／止める（イベントから） </summary>
    public void Force(bool run)
    {
        forced = true;
        forcedValue = run;
    }

    /// <summary> 条件に戻す </summary>
    public void Release()
    {
        forced = false;
    }

    //=====================================================================
    // 実行中
    //=====================================================================

    private void Awake()
    {
        basePos = transform.localPosition;
        baseRot = transform.localRotation;
        baseScale = transform.localScale;
        time = phase;
    }

    private void Start()
    {
        running = Wanted();
        rate = running ? 1.0f : 0.0f;   // ロード：今の状態から
        Apply();
    }

    private void LateUpdate()
    {
        checkTimer -= Time.deltaTime;
        if(checkTimer <= 0.0f) { checkTimer = 0.2f; running = Wanted(); }

        float goal = running ? 1.0f : 0.0f;
        if(!Mathf.Approximately(rate, goal))
        {
            rate = Mathf.MoveTowards(rate, goal, rampSeconds <= 0.0001f ? 1.0f : Time.deltaTime / rampSeconds);
        }
        if(rate <= 0.0f && !returnWhenStopped) { return; }

        time += Time.deltaTime * rate;
        Apply();
    }

    private bool Wanted()
    {
        if(forced) { return forcedValue; }
        return conditions.Count == 0 || GameCondition.AllMet(conditions);
    }

    private void Apply()
    {
        // 往復の動きは、止まるとき「元の形に戻す」なら幅も小さくする（ふっと止まる）
        float a = returnWhenStopped ? rate : 1.0f;
        float wave = Mathf.Sin((time * Mathf.Abs(speed) + phase) * Mathf.PI * 2.0f);
        switch(kind)
        {
            case Kind.Rotate:
                transform.localRotation = baseRot * Quaternion.Euler(0.0f, 0.0f, time * speed);
                break;
            case Kind.Swing:
                transform.localRotation = baseRot * Quaternion.Euler(0.0f, 0.0f, wave * amount * a);
                break;
            case Kind.Shuttle:
                Vector2 d = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
                float s = (wave * 0.5f + 0.5f) * amount * a;
                transform.localPosition = basePos + (Vector3)(d * s);
                break;
            case Kind.Float:
                transform.localPosition = basePos + new Vector3(0.0f, wave * amount * a, 0.0f);
                break;
            case Kind.Pulse:
                transform.localScale = baseScale * (1.0f + wave * amount * a);
                break;
        }
    }

#if UNITY_EDITOR
    /// <summary> 作る道具・レシピから値を入れる </summary>
    public void EditorSet(Kind k, float spd, float amt, float rampSec, bool returnStopped)
    {
        kind = k; speed = spd; amount = amt; rampSeconds = rampSec; returnWhenStopped = returnStopped;
    }

    public void EditorSetPhase(float p) { phase = Mathf.Repeat(p, 1.0f); }
    public void EditorSetDirection(Vector2 d) { direction = d; }
    public List<GameCondition> EditorConditions => conditions;
#endif
}
