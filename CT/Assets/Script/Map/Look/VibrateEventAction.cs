/*********************************************************************/
// * \file   VibrateEventAction.cs
// * \brief  イベントの部品「揺れで知らせる」：部屋の中の選んだ物だけを震わせ、水面に輪を出し、ちりを落とす（画面は揺らさない）
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// イベントの部品「揺れで知らせる」（音の代わりに、物の揺れでノアに伝える）
/// </summary>
///
/// ・「震わせる物」（水差し・吊りランタン・本・床のかけら）を、何回か小さく震わせる。画面全体は揺らさない（画面を揺らすのは「画面を揺らす」）
/// ・「輪を出す場所」（水差しの水面・水たまり）に輪が広がる。「ちり」（ParticleSystem）があれば、揺れるたびに落とす
/// ・回数をくり返すほど強くできる（遠くの物音がだんだん近づく・ノアが目を覚ます）
/// ・ロードしたときは何もしない
public class VibrateEventAction : EventAction
{
    [SerializeField]
    [Tooltip("震わせる物")]
    private List<Transform> targets = new List<Transform>();

    [SerializeField]
    [Tooltip("輪を出す場所（水面・水たまり）")]
    private List<Transform> ringPoints = new List<Transform>();

    [SerializeField]
    [Tooltip("揺れるたびに落とすちり（ParticleSystem。Emit で数粒）")]
    private List<ParticleSystem> dust = new List<ParticleSystem>();

    [SerializeField, Label("回数", 1, 12)]
    private int count = 3;

    [SerializeField, Label("間（秒）", 0.1f, 5.0f)]
    [Tooltip("揺れと揺れの間")]
    private float interval = 0.9f;

    [SerializeField, Label("はじめの強さ（マス）", 0.0f, 0.3f)]
    private float strengthStart = 0.02f;

    [SerializeField, Label("最後の強さ（マス）", 0.0f, 0.3f)]
    [Tooltip("回数ごとに、はじめ → 最後の強さへ")]
    private float strengthEnd = 0.06f;

    [SerializeField, Label("輪の大きさ（半径・マス）", 0.1f, 3.0f)]
    private float ringRadius = 0.35f;

    [SerializeField, Label("ちりの数（1 回）", 0, 40)]
    private int dustPerPulse = 6;

    [SerializeField, Label("終わるまで待つ")]
    private bool wait = true;

    public override void Execute(GameObject gameObject)
    {
        StartCoroutine(Pulses());
    }

    public override IEnumerator Run(GameObject gameObject)
    {
        if(!wait) { Execute(gameObject); yield break; }
        yield return Pulses();
    }

    private IEnumerator Pulses()
    {
        int n = Mathf.Max(1, count);
        for(int i = 0; i < n; i++)
        {
            float k = n <= 1 ? 1.0f : i / (float)(n - 1);
            float s = Mathf.Lerp(strengthStart, strengthEnd, k);
            foreach(Transform t in targets) { if(t != null) { PulseFx.ShakeObject(t, s, 0.5f, 16.0f); } }
            foreach(Transform t in ringPoints) { if(t != null) { PulseFx.RingAt(t.position, ringRadius * (0.7f + 0.6f * k), 1.2f, new Color(0.85f, 0.9f, 1.0f, 0.6f), 4); } }
            foreach(ParticleSystem p in dust) { if(p != null && dustPerPulse > 0) { p.Emit(dustPerPulse); } }
            if(i < n - 1) { for(float t = 0.0f; t < interval; t += Time.deltaTime) { yield return null; } }
        }
    }

#if UNITY_EDITOR
    public void EditorSet(List<Transform> t, List<Transform> rings, List<ParticleSystem> d, int c, float gap, float s0, float s1)
    {
        targets = t; ringPoints = rings; dust = d; count = c; interval = gap; strengthStart = s0; strengthEnd = s1;
    }
#endif
}
