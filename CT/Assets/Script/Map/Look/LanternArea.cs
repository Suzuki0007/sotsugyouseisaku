/*********************************************************************/
// * \file   LanternArea.cs
// * \brief  ランタンを持つ範囲：操作中のキャラがこの四角に入ると、手にランタン（暖かい明かり）を持つ。出るとしまう
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ランタンを持つ範囲（暗い部屋）
/// </summary>
///
/// ・四角（BoxCollider2D）の範囲に操作中のキャラが入ると、キャラが手にランタンを持ち、まわりが暖かい明かりの円で照らされる。出るとゆっくりしまう
/// ・暗い部屋は「場所の色味」で暗く（明るさ 0.1 くらい）しておき、この範囲と重ねる。置き・吊りのランタン（小物の置き場）を道筋に点々と置くと、行く先がわかる
/// ・範囲が重なる所は「優先度」の大きいほうの値を使う
/// ・Add Component > マップの見た目 > ランタンを持つ範囲（Hierarchy 右クリック > マップの見た目 > ランタンを持つ範囲 でも作れる）
[AddComponentMenu("マップの見た目/ランタンを持つ範囲")]
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public class LanternArea : MonoBehaviour
{
    //=====================================================================
    // 変数
    //=====================================================================

    [SerializeField, Label("ランタンの絵")]
    [Tooltip("手に持つランタンの絵（空なら明かりだけ）")]
    private Sprite sprite;

    [SerializeField, Label("絵の大きさ", 0.1f, 2.0f)]
    private float spriteScale = 0.5f;

    [SerializeField, Label("明かりの色")]
    private Color lightColor = new Color(1.0f, 0.72f, 0.4f, 1.0f);

    [SerializeField, Label("明かりの明るさ", 0.0f, 3.0f)]
    private float intensity = 1.1f;

    [SerializeField, Label("明かりの大きさ（マス）", 0.5f, 12.0f)]
    [Tooltip("照らす円の半径。小さいほど心細く、まわりの暗さが際立つ")]
    private float radius = 3.2f;

    [SerializeField, Label("火のゆらぎ", 0.0f, 0.5f)]
    [Tooltip("明るさと大きさのゆれ（0 でゆらさない）")]
    private float flicker = 0.12f;

    [SerializeField, Label("出す・しまう秒数", 0.0f, 5.0f)]
    private float fadeSeconds = 0.6f;

    [SerializeField, Label("優先度")]
    private int priority = 0;

    private Rect area;

    private static readonly List<LanternArea> active = new List<LanternArea>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        active.Clear();
    }

    //=====================================================================
    // 公開
    //=====================================================================

    public static IReadOnlyList<LanternArea> Active => active;
    public Sprite LanternSprite => sprite;
    public float SpriteScale => spriteScale;
    public Color LightColor => lightColor;
    public float Intensity => intensity;
    public float Radius => radius;
    public float Flicker => flicker;
    public float FadeSeconds => fadeSeconds;
    public int Priority => priority;

    public bool Contains(Vector2 point) => area.Contains(point);

    /// <summary> その点で使う範囲（優先度の大きいほう。なければ null） </summary>
    public static LanternArea Find(Vector2 point)
    {
        LanternArea best = null;
        for(int i = 0; i < active.Count; i++)
        {
            LanternArea a = active[i];
            if(a.Contains(point) && (best == null || a.priority > best.priority)) { best = a; }
        }
        return best;
    }

    //=====================================================================
    // 初期化
    //=====================================================================

    private void OnEnable()
    {
        var box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        Vector2 size = Vector2.Scale(box.size, (Vector2)transform.lossyScale);
        Vector2 center = (Vector2)transform.TransformPoint(box.offset);
        area = new Rect(center - size * 0.5f, size);
        if(Application.isPlaying) { box.enabled = false; HeldLantern.Ensure(); }
        if(!active.Contains(this)) { active.Add(this); }
    }

    private void OnDisable()
    {
        active.Remove(this);
    }

    private void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider2D>();
        if(box == null) { return; }
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(lightColor.r, lightColor.g, lightColor.b, 0.12f);
        Gizmos.DrawCube(box.offset, box.size);
        Gizmos.color = new Color(lightColor.r, lightColor.g, lightColor.b, 0.8f);
        Gizmos.DrawWireCube(box.offset, box.size);
    }

#if UNITY_EDITOR
    public void EditorSet(Sprite s, float scale, Color c, float i, float r)
    {
        sprite = s; spriteScale = scale; lightColor = c; intensity = i; radius = r;
    }
#endif
}
