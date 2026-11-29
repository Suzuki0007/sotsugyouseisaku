/*********************************************************************/
// * \file   HeldLantern.cs
// * \brief  手に持つランタン（自動）：「ランタンを持つ範囲」に操作中のキャラがいる間、キャラの手元にランタンの絵と明かりを出す
// *
// * \author uh
/*********************************************************************/

using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 手に持つランタン（自動。シーンに置かなくてよい）
/// </summary>
///
/// ・「ランタンを持つ範囲」があるシーンで自動で作られる。範囲に入ると出し、出るとしまう
/// ・キャラの向きで持つ側を変え、上を向いたときはキャラの後ろに描く
public class HeldLantern : MonoBehaviour
{
    private static HeldLantern instance;

    private SpriteRenderer spriteRenderer;
    private Light2D light2D;
    private GameObject owner;
    private CharacterMovement movement;
    private SpriteRenderer ownerSprite;
    private LanternArea area;           // 今使っている範囲の値（出た後もしまい終わるまで使う）
    private float amount;               // 0＝しまった、1＝持っている
    private float seed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    /// <summary> 今ランタンを持っている割合（0〜1。確かめ用） </summary>
    public static float Amount => instance != null ? instance.amount : 0.0f;

    /// <summary> シーンに 1 つ作る（ランタンを持つ範囲から呼ぶ） </summary>
    public static void Ensure()
    {
        if(instance != null) { return; }
        var go = new GameObject("手に持つランタン（自動）");
        instance = go.AddComponent<HeldLantern>();
    }

    private void Awake()
    {
        var spriteGo = new GameObject("ランタンの絵");
        spriteGo.transform.SetParent(transform, false);
        spriteRenderer = spriteGo.AddComponent<SpriteRenderer>();
        Material lit = Resources.Load<Material>("Presentation/Materials/Mat_Weather_Lit");
        if(lit != null) { spriteRenderer.sharedMaterial = lit; }
        spriteRenderer.enabled = false;

        var lightGo = new GameObject("ランタンの明かり");
        lightGo.transform.SetParent(transform, false);
        light2D = lightGo.AddComponent<Light2D>();
        light2D.lightType = Light2D.LightType.Point;
        light2D.falloffIntensity = 0.55f;
        light2D.shadowsEnabled = true;
        light2D.shadowIntensity = 0.7f;
        light2D.shadowSoftness = 0.35f;
        var layers = SortingLayer.layers;
        var ids = new int[layers.Length];
        for(int i = 0; i < layers.Length; i++) { ids[i] = layers[i].id; }
        light2D.targetSortingLayers = ids;
        light2D.enabled = false;
        seed = Random.value * 100.0f;
    }

    private void OnDestroy()
    {
        if(instance == this) { instance = null; }
    }

    private void LateUpdate()
    {
        PlayerSwitchManager psm = PlayerSwitchManager.Instance;
        GameObject player = psm != null ? psm.CurrentPlayer : null;
        if(player != owner)
        {
            owner = player;
            movement = player != null ? player.GetComponent<CharacterMovement>() : null;
            ownerSprite = player != null ? player.GetComponentInChildren<SpriteRenderer>() : null;
        }

        LanternArea now = player != null ? LanternArea.Find(player.transform.position) : null;
        if(now != null) { area = now; }
        float goal = now != null ? 1.0f : 0.0f;
        float fade = area != null ? area.FadeSeconds : 0.5f;
        amount = Mathf.MoveTowards(amount, goal, fade <= 0.0001f ? 1.0f : Time.deltaTime / fade);

        bool show = amount > 0.001f && area != null && player != null;
        if(spriteRenderer.enabled != (show && area.LanternSprite != null)) { spriteRenderer.enabled = show && area.LanternSprite != null; }
        if(light2D.enabled != show) { light2D.enabled = show; }
        if(!show) { return; }

        // 持つ側：横を向けばその側、上下ならキャラの右手。上を向いたらキャラの後ろ
        Vector2 dir = movement != null ? movement.LastDirection : Vector2.down;
        float side = Mathf.Abs(dir.x) > 0.3f ? Mathf.Sign(dir.x) : 1.0f;
        bool back = dir.y > 0.5f && Mathf.Abs(dir.x) < 0.5f;
        Vector3 p = player.transform.position;
        float bob = Mathf.Sin(Time.time * 5.0f + seed) * 0.03f;
        transform.position = new Vector3(p.x + side * 0.32f, p.y + 0.38f + bob, 0.0f);

        if(area.LanternSprite != null)
        {
            if(spriteRenderer.sprite != area.LanternSprite) { spriteRenderer.sprite = area.LanternSprite; }
            float s = area.SpriteScale * Mathf.Lerp(0.6f, 1.0f, amount);
            spriteRenderer.transform.localScale = new Vector3(s, s, 1.0f);
            Color c = Color.white; c.a = amount;
            spriteRenderer.color = c;
            if(ownerSprite != null)
            {
                spriteRenderer.sortingLayerID = ownerSprite.sortingLayerID;
                spriteRenderer.sortingOrder = ownerSprite.sortingOrder + (back ? -1 : 1);
            }
        }

        float n = area.Flicker > 0.0f ? (Mathf.PerlinNoise(seed, Time.time * 3.0f) * 2.0f - 1.0f) * area.Flicker : 0.0f;
        light2D.color = area.LightColor;
        light2D.intensity = area.Intensity * amount * (1.0f + n);
        float r = area.Radius * Mathf.Lerp(0.4f, 1.0f, amount) * (1.0f + n * 0.4f);
        light2D.pointLightOuterRadius = r;
        light2D.pointLightInnerRadius = r * 0.12f;
    }
}
