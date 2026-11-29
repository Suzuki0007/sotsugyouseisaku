/*********************************************************************/
// * \file   FadeAway.cs
// * \brief  消えていく物：近づくと（または条件で）光の粒になってほどけて消える。記憶のかけら・雪の花・幻の家具（はかなさ）
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 消えていく物（手を伸ばすと消える記憶のかけら）
/// </summary>
///
/// ・付けた物（と子の絵）を、操作中のキャラが「消える距離」まで近づくか、「消える条件」を満たすと、上へ光の粒になってほどけながら消す
/// ・消える前は、ゆっくり明滅して「そこにある」ことを伝える（「息づかい」0 で止める）
/// ・「セーブする」なら、消えたことを覚える（ロードしても消えたまま）。オフなら入り直すとまた現れる（何度でも手からこぼれる）
/// ・当たり判定は消えた後に切る（消えたら通れる）
/// ・Add Component > マップの見た目 > 消えていく物
[AddComponentMenu("マップの見た目/消えていく物")]
public class FadeAway : MonoBehaviour
{
    [SerializeField, Label("消える距離（マス）", 0.0f, 20.0f)]
    [Tooltip("操作中のキャラがこの距離まで近づくと消える（0 なら近づいても消えない＝条件だけ）")]
    private float distance = 1.5f;

    [SerializeField]
    [Tooltip("消える条件（すべて満たすと消える）。空なら距離だけ")]
    private List<GameCondition> conditions = new List<GameCondition>();

    [SerializeField, Label("消える秒数", 0.1f, 10.0f)]
    private float seconds = 1.6f;

    [SerializeField, Label("粒の色")]
    private Color moteColor = new Color(1.0f, 0.96f, 0.85f, 0.9f);

    [SerializeField, Label("息づかい", 0.0f, 0.5f)]
    [Tooltip("消える前のゆっくりした明滅の強さ（0 で止める）")]
    private float breathe = 0.15f;

    [SerializeField, Label("セーブする")]
    private bool save = false;

    [SerializeField, Label("セーブの ID")]
    [Tooltip("空なら階層の名前")]
    private string saveId = "";

    private SpriteRenderer[] renderers;
    private Color[] baseColors;
    private Collider2D[] colliders;
    private bool gone;
    private bool going;
    private float checkTimer;
    private string saveKey;
    private float seed;

    /// <summary> 消えたか（確かめ用） </summary>
    public bool IsGone => gone;

    private void Awake()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        baseColors = new Color[renderers.Length];
        for(int i = 0; i < renderers.Length; i++) { baseColors[i] = renderers[i].color; }
        colliders = GetComponentsInChildren<Collider2D>(true);
        seed = transform.position.x * 1.7f + transform.position.y * 0.9f;
    }

    private void Start()
    {
        if(!save) { return; }
        saveKey = "FadeAway/" + gameObject.scene.name + "/" + (string.IsNullOrEmpty(saveId) ? name : saveId);
        if(Save.Get(saveKey, false)) { gone = true; SetAlpha(0.0f); SetColliders(false); }
    }

    /// <summary> 消す（イベントから） </summary>
    public void Vanish()
    {
        if(gone || going) { return; }
        if(save && !string.IsNullOrEmpty(saveKey)) { Save.SetPending(saveKey, true); }
        StartCoroutine(VanishRoutine());
    }

    private void LateUpdate()
    {
        if(gone || going) { return; }
        if(breathe > 0.0f) { SetAlpha(1.0f - breathe * (0.5f + 0.5f * Mathf.Sin(Time.time * 1.3f + seed))); }

        checkTimer -= Time.deltaTime;
        if(checkTimer > 0.0f) { return; }
        checkTimer = 0.1f;
        bool near = false;
        if(distance > 0.0f)
        {
            PlayerSwitchManager psm = PlayerSwitchManager.Instance;
            GameObject player = psm != null ? psm.CurrentPlayer : null;
            near = player != null && Vector2.Distance(player.transform.position, transform.position) <= distance;
        }
        bool cond = conditions.Count > 0 && GameCondition.AllMet(conditions);
        if(near || cond) { Vanish(); }
    }

    private IEnumerator VanishRoutine()
    {
        going = true;
        Bounds b = renderers.Length > 0 ? renderers[0].bounds : new Bounds(transform.position, Vector3.one);
        for(int i = 1; i < renderers.Length; i++) { b.Encapsulate(renderers[i].bounds); }
        float moteTimer = 0.0f;
        Vector3 basePos = transform.position;
        for(float t = 0.0f; t < seconds; t += Time.deltaTime)
        {
            float k = t / seconds;
            SetAlpha(1.0f - k * k);
            transform.position = basePos + new Vector3(0.0f, k * 0.25f, 0.0f);
            moteTimer -= Time.deltaTime;
            if(moteTimer <= 0.0f)
            {
                moteTimer = 0.15f;
                MapFx.Dust(new Vector2(b.center.x, Mathf.Lerp(b.min.y, b.max.y, k)), b.size.x, 4, moteColor, true, 102);
            }
            yield return null;
        }
        transform.position = basePos;
        SetAlpha(0.0f);
        SetColliders(false);
        gone = true;
        going = false;
    }

    private void SetAlpha(float a)
    {
        for(int i = 0; i < renderers.Length; i++)
        {
            if(renderers[i] == null) { continue; }
            Color c = baseColors[i]; c.a *= a; renderers[i].color = c;
        }
    }

    private void SetColliders(bool on)
    {
        foreach(Collider2D c in colliders) { if(c != null && !c.isTrigger) { c.enabled = on; } }
    }

#if UNITY_EDITOR
    public void EditorSet(float dist, float sec, Color c, float breath, bool saveOn, string id)
    {
        distance = dist; seconds = sec; moteColor = c; breathe = breath; save = saveOn; saveId = id;
    }
    public List<GameCondition> EditorConditions => conditions;
#endif
}
