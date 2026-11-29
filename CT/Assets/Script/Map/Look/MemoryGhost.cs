/*********************************************************************/
// * \file   MemoryGhost.cs
// * \brief  記憶の影：昔の誰かの白い影が、決めた道筋を歩き、着くと光の粒になって消える（回想の道。はかなさ）
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 記憶の影（昔の 2 人の影が同じ道を歩く）
/// </summary>
///
/// ・付けた物の子の絵を、白く透けた影にして、「道筋」の点を順に歩かせる（初めは見えない）
/// ・操作中のキャラが「歩き出す距離」まで近づくと、ふっと現れて歩き出す。最後の点に着くと、光の粒になって消える
/// ・「くり返す」なら、しばらくしてまた最初から（記憶が何度も再生される）
/// ・「歩く絵」に絵を並べると、その順にめくって歩く（空なら子の絵のまま、上下に小さく揺れて歩く）
/// ・Add Component > マップの見た目 > 記憶の影（道筋は子の空の物を並べて入れる）
[AddComponentMenu("マップの見た目/記憶の影")]
public class MemoryGhost : MonoBehaviour
{
    [SerializeField, Label("道筋")]
    [Tooltip("歩く点（順に）。最初の点から歩き始める")]
    private Transform[] path = new Transform[0];

    [SerializeField, Label("速さ（マス／秒）", 0.1f, 10.0f)]
    [Tooltip("ゆっくりなほど、懐かしく寂しい")]
    private float speed = 1.2f;

    [SerializeField, Label("歩き出す距離（マス）", 0.0f, 30.0f)]
    [Tooltip("操作中のキャラが最初の点からこの距離に入ると歩き出す（0 ならすぐ）")]
    private float triggerDistance = 4.0f;

    [SerializeField, Label("影の色")]
    [Tooltip("影の色（白く透けた色。不透明さで濃さ）")]
    private Color tint = new Color(0.92f, 0.95f, 1.0f, 0.55f);

    [SerializeField, Label("歩く絵")]
    [Tooltip("歩くときにめくる絵（空なら子の絵のまま揺れて歩く）")]
    private Sprite[] walkFrames = new Sprite[0];

    [SerializeField, Label("めくる速さ（1 秒に）", 1.0f, 24.0f)]
    private float frameRate = 6.0f;

    [SerializeField, Label("くり返す")]
    private bool loop = true;

    [SerializeField, Label("次までの秒数", 0.0f, 60.0f)]
    [Tooltip("消えてから、また最初から歩くまで")]
    private float loopDelay = 6.0f;

    private SpriteRenderer[] renderers;
    private Color[] baseColors;
    private bool started;

    /// <summary> 今歩いているか（確かめ用） </summary>
    public bool IsWalking { get; private set; }

    /// <summary> 歩いた回数（確かめ用） </summary>
    public int Count { get; private set; }

    private void Awake()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        baseColors = new Color[renderers.Length];
        for(int i = 0; i < renderers.Length; i++) { baseColors[i] = renderers[i].color; }
        SetAlpha(0.0f);
    }

    private void LateUpdate()
    {
        if(started || path.Length == 0 || path[0] == null) { return; }
        if(triggerDistance > 0.0f)
        {
            PlayerSwitchManager psm = PlayerSwitchManager.Instance;
            GameObject player = psm != null ? psm.CurrentPlayer : null;
            if(player == null || Vector2.Distance(player.transform.position, path[0].position) > triggerDistance) { return; }
        }
        started = true;
        StartCoroutine(Walk());
    }

    private IEnumerator Walk()
    {
        while(true)
        {
            IsWalking = true;
            Count++;
            transform.position = path[0].position;
            // ふっと現れる
            for(float t = 0.0f; t < 0.8f; t += Time.deltaTime) { SetAlpha(t / 0.8f); Animate(); yield return null; }
            SetAlpha(1.0f);
            for(int i = 1; i < path.Length; i++)
            {
                if(path[i] == null) { continue; }
                Vector3 to = path[i].position;
                while((transform.position - to).sqrMagnitude > 0.0004f)
                {
                    Vector3 d = to - transform.position;
                    if(Mathf.Abs(d.x) > 0.05f) { foreach(SpriteRenderer r in renderers) { r.flipX = d.x < 0.0f; } }
                    transform.position = Vector3.MoveTowards(transform.position, to, speed * Time.deltaTime);
                    Animate();
                    yield return null;
                }
            }
            // 着いたら、光の粒になって消える
            Bounds b = renderers.Length > 0 ? renderers[0].bounds : new Bounds(transform.position, Vector3.one);
            MapFx.Dust(new Vector2(b.center.x, b.min.y), Mathf.Max(0.4f, b.size.x), 18, new Color(tint.r, tint.g, tint.b, 0.9f), true, 102);
            for(float t = 0.0f; t < 1.2f; t += Time.deltaTime) { SetAlpha(1.0f - t / 1.2f); yield return null; }
            SetAlpha(0.0f);
            IsWalking = false;
            if(!loop) { yield break; }
            yield return new WaitForSeconds(loopDelay);
        }
    }

    private void Animate()
    {
        if(walkFrames.Length > 0)
        {
            Sprite s = walkFrames[(int)(Time.time * frameRate) % walkFrames.Length];
            if(renderers.Length > 0 && s != null) { renderers[0].sprite = s; }
            return;
        }
        if(renderers.Length > 0)
        {
            renderers[0].transform.localPosition = new Vector3(0.0f, Mathf.Abs(Mathf.Sin(Time.time * frameRate * 1.2f)) * 0.06f, 0.0f);
        }
    }

    private void SetAlpha(float a)
    {
        for(int i = 0; i < renderers.Length; i++)
        {
            Color c = new Color(tint.r, tint.g, tint.b, tint.a * baseColors[i].a * a);
            renderers[i].color = c;
        }
    }

#if UNITY_EDITOR
    public void EditorSet(Transform[] points, float spd, float trigger, Color c, bool repeat, float delay)
    {
        path = points; speed = spd; triggerDistance = trigger; tint = c; loop = repeat; loopDelay = delay;
    }

    private void OnDrawGizmos()
    {
        if(path == null) { return; }
        Gizmos.color = new Color(0.8f, 0.9f, 1.0f, 0.8f);
        for(int i = 0; i + 1 < path.Length; i++) { if(path[i] != null && path[i + 1] != null) { Gizmos.DrawLine(path[i].position, path[i + 1].position); } }
        if(path.Length > 0 && path[0] != null) { Gizmos.DrawWireSphere(path[0].position, triggerDistance); }
    }
#endif
}
