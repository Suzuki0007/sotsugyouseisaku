/*********************************************************************/
// * \file   MapMover.cs
// * \brief  動く物：壁がずれて道が現れる・跳ね橋が下りる・本棚が横へ動く など。条件かイベントで「始め → 終わり」へ動き、歩ける範囲も変わる。セーブする
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 動く物（壁がずれて道が現れる・跳ね橋・隠し扉）
/// </summary>
///
/// ・付けた物を、置いた位置から「位置のずれ・回転・大きさ・濃さ」の終わりの形へ動かす
/// ・きっかけは「動く条件」（仕掛け・フラグ。満たすと動く）か、部品「動く物を動かす」
/// ・動いている間は揺れ・砂ぼこりを出せる。動き終わったら「終わったら表示／非表示」を切り替える（歩けない形〔WalkAreaExclude〕を非表示にすると、そこが通れるようになる）
/// ・動いたことはセーブする。ロードすると動き終わった形から始まる（条件で動く物は、条件を満たしていればすぐ終わりの形）
/// ・Add Component > マップの見た目 > 動く物（Hierarchy 右クリック > マップの見た目 > 動く物 で選んだ物に付く）
[AddComponentMenu("マップの見た目/動く物")]
public class MapMover : MonoBehaviour
{
    //=====================================================================
    // 変数
    //=====================================================================

    [SerializeField, Label("セーブの ID")]
    [Tooltip("動いたことをセーブする名前（シーンの中で重ならないように）。空なら階層の名前")]
    private string saveId = "";

    [Header("終わりの形（置いた形から）")]

    [SerializeField, Label("位置のずれ（マス）")]
    [Tooltip("終わりの位置＝置いた位置＋これ（本棚を横へ 2 マス＝(2, 0)、壁が床へ沈む＝(0, -1.5)）")]
    private Vector2 offset = new Vector2(2.0f, 0.0f);

    [SerializeField, Label("回転（度）")]
    [Tooltip("終わりの角度（跳ね橋が倒れる＝-90 など）")]
    private float rotation = 0.0f;

    [SerializeField, Label("大きさ（倍）", 0.0f, 5.0f)]
    private float scale = 1.0f;

    [SerializeField, Label("濃さ", 0.0f, 1.0f)]
    [Tooltip("終わりの絵の濃さ（0 にすると消えていく。幻の壁）")]
    private float alpha = 1.0f;

    [Header("動き方")]

    [SerializeField, Label("秒数", 0.0f, 20.0f)]
    private float seconds = 2.0f;

    [SerializeField, Label("動き方")]
    [Tooltip("なめらか＝ゆっくり始まり止まる。一定の速さ＝重い石がずるずる動く")]
    private PresentationCurve curve = PresentationCurve.Smooth;

    [SerializeField, Label("ガタガタ揺らす（マス）", 0.0f, 0.3f)]
    [Tooltip("動いている間、物を小刻みに揺らす（石・重い機械）。0 で揺らさない")]
    private float rattle = 0.03f;

    [SerializeField, Label("画面を揺らす（マス）", 0.0f, 0.5f)]
    [Tooltip("動き始めと終わりの画面の揺れ。0 で揺らさない")]
    private float shake = 0.08f;

    [SerializeField, Label("砂ぼこり")]
    [Tooltip("動いている間、足元から砂ぼこりを出す")]
    private bool dust = true;

    [SerializeField, Label("砂ぼこりの色")]
    private Color dustColor = new Color(0.9f, 0.86f, 0.78f, 0.6f);

    [SerializeField, Label("動く音")]
    [Tooltip("動き始めに鳴らす音（空なら鳴らさない）")]
    private SeData sound;

    [Header("きっかけと結果")]

    [SerializeField]
    [Tooltip("動く条件（すべて満たすと動く）。空なら部品「動く物を動かす」でだけ動く")]
    private List<GameCondition> conditions = new List<GameCondition>();

    [SerializeField, Label("終わったら表示する物")]
    [Tooltip("動き終わったら表示する物（光・通り道の床・次の仕掛けなど）")]
    private GameObject[] showWhenDone = new GameObject[0];

    [SerializeField, Label("終わったら非表示にする物")]
    [Tooltip("動き終わったら非表示にする物（ここをふさいでいた歩けない形〔WalkAreaExclude〕など）")]
    private GameObject[] hideWhenDone = new GameObject[0];

    private Vector3 startPos;
    private Quaternion startRot;
    private Vector3 startScale;
    private readonly List<SpriteRenderer> sprites = new List<SpriteRenderer>();
    private readonly List<Color> spriteColors = new List<Color>();
    private float value;           // 0＝始め、1＝終わり
    private bool done;
    private bool moving;
    private float checkTimer;
    private string saveKey;

    /// <summary> 動き終わっているか </summary>
    public bool IsDone => done;

    /// <summary> 動いている途中か </summary>
    public bool IsMoving => moving;

    /// <summary> 動く秒数 </summary>
    public float Seconds => seconds;

    //=====================================================================
    // 公開
    //=====================================================================

    /// <summary> 終わりの形へ動かす（toEnd＝false で始めの形へ戻す） </summary>
    public void Play(bool toEnd = true)
    {
        if(moving) { StopAllCoroutines(); moving = false; }
        if(!string.IsNullOrEmpty(saveKey)) { Save.SetPending(saveKey, toEnd); }
        if(!isActiveAndEnabled) { Snap(toEnd ? 1.0f : 0.0f); return; }
        StartCoroutine(Move(toEnd ? 1.0f : 0.0f));
    }

    //=====================================================================
    // 実行中
    //=====================================================================

    private void Awake()
    {
        startPos = transform.localPosition;
        startRot = transform.localRotation;
        startScale = transform.localScale;
        foreach(SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if((sr.gameObject.hideFlags & HideFlags.DontSave) != 0) { continue; }
            sprites.Add(sr); spriteColors.Add(sr.color);
        }
    }

    private void Start()
    {
        saveKey = "Mover/" + gameObject.scene.name + "/" + (string.IsNullOrEmpty(saveId) ? PathOf(transform) : saveId);
        bool saved = Save.Get(saveKey, false);
        bool met = conditions.Count > 0 && GameCondition.AllMet(conditions);
        Snap(saved || met ? 1.0f : 0.0f);
    }

    private void LateUpdate()
    {
        if(conditions.Count == 0 || done || moving) { return; }
        checkTimer -= Time.deltaTime;
        if(checkTimer > 0.0f) { return; }
        checkTimer = 0.2f;
        if(GameCondition.AllMet(conditions)) { Play(true); }
    }

    private IEnumerator Move(float goal)
    {
        moving = true;
        float from = value;
        if(sound != null) { SeManager.PlaySe(sound, transform.position); }
        if(shake > 0.0f) { CameraShake.Shake(shake, 0.4f); }
        float dustTimer = 0.0f;
        for(float t = 0.0f; t < seconds; t += Time.deltaTime)
        {
            float k = PresentationEase.Apply(curve, t / seconds);
            Apply(Mathf.Lerp(from, goal, k));
            if(rattle > 0.0f)
            {
                float n = Mathf.PerlinNoise(Time.time * 30.0f, 0.3f) - 0.5f;
                transform.localPosition += new Vector3(n * 2.0f * rattle, 0.0f, 0.0f);
            }
            if(dust)
            {
                dustTimer -= Time.deltaTime;
                if(dustTimer <= 0.0f) { dustTimer = 0.25f; MapFx.Dust(Bottom(), Width(), 6, dustColor, true); }
            }
            yield return null;
        }
        Snap(goal);
        if(shake > 0.0f) { CameraShake.Shake(shake * 1.5f, 0.35f); }
        if(dust) { MapFx.Dust(Bottom(), Width() * 1.2f, 14, dustColor, true); }
        moving = false;
    }

    private void Snap(float v)
    {
        Apply(v);
        done = v >= 0.999f;
        foreach(GameObject go in showWhenDone) { if(go != null && go.activeSelf != done) { go.SetActive(done); } }
        foreach(GameObject go in hideWhenDone) { if(go != null && go.activeSelf == done) { go.SetActive(!done); } }
    }

    private void Apply(float v)
    {
        value = v;
        transform.localPosition = startPos + (Vector3)(offset * v);
        transform.localRotation = startRot * Quaternion.Euler(0.0f, 0.0f, rotation * v);
        transform.localScale = startScale * Mathf.Lerp(1.0f, scale, v);
        if(!Mathf.Approximately(alpha, 1.0f))
        {
            float a = Mathf.Lerp(1.0f, alpha, v);
            for(int i = 0; i < sprites.Count; i++)
            {
                if(sprites[i] == null) { continue; }
                Color c = spriteColors[i]; c.a *= a; sprites[i].color = c;
            }
        }
    }

    private Vector2 Bottom()
    {
        Bounds b = Bounds();
        return new Vector2(b.center.x, b.min.y + 0.1f);
    }

    private float Width() => Mathf.Max(0.5f, Bounds().size.x);

    private Bounds Bounds()
    {
        bool any = false;
        Bounds b = new Bounds(transform.position, Vector3.one);
        for(int i = 0; i < sprites.Count; i++)
        {
            if(sprites[i] == null || !sprites[i].enabled) { continue; }
            if(!any) { b = sprites[i].bounds; any = true; } else { b.Encapsulate(sprites[i].bounds); }
        }
        return b;
    }

    private static string PathOf(Transform t)
    {
        string path = t.name;
        for(Transform p = t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
        return path;
    }

#if UNITY_EDITOR
    public void EditorSet(string id, Vector2 off, float rot, float sc, float al, float sec)
    {
        saveId = id; offset = off; rotation = rot; scale = sc; alpha = al; seconds = sec;
    }
    public void EditorSetFeel(PresentationCurve c, float rattleAmount, float shakeAmount, bool dustOn) { curve = c; rattle = rattleAmount; shake = shakeAmount; dust = dustOn; }
    public void EditorSetDone(GameObject[] show, GameObject[] hide) { showWhenDone = show; hideWhenDone = hide; }
    public List<GameCondition> EditorConditions => conditions;
    public Vector2 EditorOffset => offset;
    public float EditorRotation => rotation;

    private void OnDrawGizmosSelected()
    {
        // 終わりの位置を点線で
        Vector3 from = transform.position;
        Vector3 to = Application.isPlaying ? from : from + (Vector3)(transform.parent != null ? (Vector2)transform.parent.TransformVector(offset) : offset);
        UnityEditor.Handles.color = new Color(0.4f, 0.9f, 1.0f, 0.9f);
        UnityEditor.Handles.DrawDottedLine(from, to, 3.0f);
        Gizmos.color = new Color(0.4f, 0.9f, 1.0f, 0.9f);
        Gizmos.DrawWireSphere(to, 0.2f);
        UnityEditor.Handles.Label(to + Vector3.up * 0.3f, "動いた後");
    }
#endif
}
