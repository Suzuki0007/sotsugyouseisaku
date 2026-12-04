/*********************************************************************/
// * \file   StillnessPattern.cs
// * \brief  立ち止まると浮かぶ模様：操作中のキャラが止まっている秒数で、足元の地面に振動の模様を薄く浮かべる（歩くと消える）
// *
// * \author uh
/*********************************************************************/

using UnityEngine;

/// <summary>
/// 立ち止まると浮かぶ模様（遠くの振動が、止まっている間だけ足元の砂に見える）
/// </summary>
///
/// ・操作中のキャラが範囲の中で止まると、「浮かぶまでの秒数」のあと足元に模様が出て、「濃くなりきる秒数」かけて濃くなる
/// ・歩き出すとすぐ薄れて消える。イベントの間（入力が止まっている間）は出さない
/// ・模様の絵は子の SpriteRenderer（並び順は床の上・キャラの下に）。ゆっくり回り、少しふくらんだり縮んだりする
/// ・「初めて濃くなりきったら立てるフラグ」で、気づいた人だけの寄り道に使える（セーブはフラグの決まりどおり）
[AddComponentMenu("マップの見た目/立ち止まると浮かぶ模様")]
public class StillnessPattern : MonoBehaviour
{
    //=====================================================================
    // 変数
    //=====================================================================

    [SerializeField, Label("範囲")]
    [Tooltip("この四角の中で止まったときだけ出す（空ならシーンのどこでも）。Is Trigger の BoxCollider2D")]
    private BoxCollider2D area;

    [SerializeField, Label("模様の絵")]
    [Tooltip("子に置いた模様の SpriteRenderer（ふだんは見えない。濃さはこの部品が決める）")]
    private SpriteRenderer pattern;

    [SerializeField, Label("浮かぶまでの秒数", 0.0f)]
    [Tooltip("止まってから模様が出はじめるまで")]
    private float waitSeconds = 0.8f;

    [SerializeField, Label("濃くなりきる秒数", 0.1f)]
    [Tooltip("出はじめてから一番濃くなるまで（長く止まっている人ほど濃く見える）")]
    private float fullSeconds = 3.0f;

    [SerializeField, Label("一番濃いとき", 0.0f, 1.0f)]
    private float maxAlpha = 0.65f;

    [SerializeField, Label("消える秒数", 0.01f)]
    [Tooltip("歩き出してから消えるまで")]
    private float fadeOutSeconds = 0.3f;

    [SerializeField, Label("足元のずれ")]
    [Tooltip("キャラの位置から模様の中心までのずれ（足元＝少し下）")]
    private Vector2 feetOffset = new Vector2(0.0f, -0.5f);

    [SerializeField, Label("回る速さ（度／秒）")]
    private float spinSpeed = 6.0f;

    [SerializeField, Label("ふくらむ強さ", 0.0f, 0.5f)]
    private float pulseAmount = 0.05f;

    [SerializeField, Label("初めて濃くなりきったら立てるフラグ")]
    [Tooltip("空でもよい。寄り道に気づいたかを、あとの場面の条件に使う")]
    private GameFlag seenFlag;

    // 止まっているとみなす動き（1 フレームのマス）
    private const float StillDistance = 0.004f;

    private Transform watched;
    private Vector3 lastPos;
    private float stillTime;
    private float alpha;
    private Vector3 baseScale = Vector3.one;
    private Color baseColor = Color.white;
    private Rect areaRect;
    private bool hasArea;

    //=====================================================================
    // プロパティ（確かめ用）
    //=====================================================================

    /// <summary> 今の模様の濃さ（0〜一番濃いとき） </summary>
    public float Alpha => alpha;

    /// <summary> 止まっている秒数 </summary>
    public float StillTime => stillTime;

    //=====================================================================
    // 実行
    //=====================================================================

    private void Awake()
    {
        if(pattern != null)
        {
            baseScale = pattern.transform.localScale;
            baseColor = pattern.color;
            Apply(0.0f);
        }
        if(area != null)
        {
            Bounds b = area.bounds;
            areaRect = new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
            hasArea = true;
            area.enabled = false;   // 範囲の形を読むだけ（キャラの当たり判定に入らない）
        }
    }

    private void LateUpdate()
    {
        if(pattern == null) { return; }
        PlayerSwitchManager m = PlayerSwitchManager.Instance;
        Transform current = m != null && m.CurrentPlayer != null ? m.CurrentPlayer.transform : null;
        if(current != watched) { watched = current; if(watched != null) { lastPos = watched.position; } stillTime = 0.0f; }
        if(watched == null) { Fade(false); return; }

        Vector3 p = watched.position;
        bool moved = (p - lastPos).sqrMagnitude > StillDistance * StillDistance;
        lastPos = p;
        bool inside = !hasArea || areaRect.Contains(new Vector2(p.x, p.y));
        bool can = inside && !InputBlock.IsBlocked;

        if(moved || !can) { stillTime = 0.0f; }
        else
        {
            if(stillTime <= 0.0f)
            {
                // 止まりはじめた所に模様を置く
                pattern.transform.position = new Vector3(p.x + feetOffset.x, p.y + feetOffset.y, pattern.transform.position.z);
            }
            stillTime += Time.deltaTime;
        }
        Fade(stillTime > waitSeconds);

        if(alpha > 0.0f)
        {
            pattern.transform.Rotate(0.0f, 0.0f, spinSpeed * Time.deltaTime);
            float s = 1.0f + Mathf.Sin(Time.time * 1.7f) * pulseAmount;
            pattern.transform.localScale = baseScale * s;
        }
    }

    private void Fade(bool show)
    {
        float target = show ? maxAlpha * Mathf.Clamp01((stillTime - waitSeconds) / fullSeconds) : 0.0f;
        float rate = show ? maxAlpha / Mathf.Max(0.1f, fullSeconds) : maxAlpha / fadeOutSeconds;
        float next = Mathf.MoveTowards(alpha, target, rate * Time.deltaTime);
        if(Mathf.Approximately(next, alpha)) { return; }
        Apply(next);
        if(show && seenFlag != null && next >= maxAlpha - 0.001f && !GameFlags.Get(seenFlag)) { GameFlags.Set(seenFlag, true); }
    }

    private void Apply(float a)
    {
        alpha = a;
        Color c = baseColor;
        c.a = baseColor.a * a;
        pattern.color = c;
        pattern.enabled = a > 0.001f;
    }
}
