/*********************************************************************/
// * \file   SkyArea.cs
// * \brief  場所の空：操作中のキャラがこの四角に入ると、外に見える空（黒・空・白い空間）と見え方を変える
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 場所の空（入ると、マップの外に見える空が変わる）
/// </summary>
///
/// ・四角（BoxCollider2D）に操作中のキャラが入ると、空をここで決めた物にする（空のプリセットが空なら「空なし」＝真っ黒）
/// ・「見え方」を変えると、見上げる（屋外）／見下ろす（塔の中）も切り替わる（一度空を薄くしてから切り替える）
/// ・出るとシーンの既定（シーンの演出の既定の「外側の空」）に戻る。重なる所は「優先度」の大きいほう
/// ・イベントで変えた空（部品「空を変える」）のほうが強い。セーブはしない（いる場所で決まる）
/// ・塔の中で部屋ごとに、閉じた部屋は黒・窓や吹き抜けの部屋は空・記憶の部屋は白い空間、のように使い分ける
/// ・Hierarchy 右クリック > 演出 > 場所の空
[AddComponentMenu("演出/場所の空")]
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public class SkyArea : MonoBehaviour
{
    /// <summary> 見え方（シーンのまま・見上げる・見下ろす） </summary>
    public enum ModeChoice
    {
        [InspectorName("シーンのまま")] Scene = 0,
        [InspectorName("見上げる（屋外・地上）")] LookUp = 1,
        [InspectorName("見下ろす（塔の中・高い所）")] LookDown = 2,
    }

    [SerializeField, Label("空")]
    [Tooltip("範囲の中で見える空（Assets/Resources/Presentation/Sky/）。空なら真っ黒（空なし）")]
    private SkyPreset sky;

    [SerializeField, Label("見え方")]
    [Tooltip("見上げる＝空・雲・星／見下ろす＝かすみの下の地面と雲。シーンのままなら変えない")]
    private ModeChoice mode = ModeChoice.Scene;

    [SerializeField, Label("下へ続く外壁（見下ろすとき）")]
    [Tooltip("見下ろすとき、マップの下の端から塔の外壁が下へ続く（マップチップの設計図の「塔の中」は部屋ごとに付くので、そのときはオフ）")]
    private bool towerWall = false;

    [SerializeField, Label("優先度")]
    [Tooltip("範囲が重なっている所では、大きいほうになる")]
    private int priority = 0;

    [SerializeField, Label("切り替わる秒数", 0.0f)]
    [Tooltip("入った・出たときに、この秒数をかけて空を変える")]
    private float blendSeconds = 1.0f;

    private Rect area;

    private static readonly List<SkyArea> active = new List<SkyArea>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        active.Clear();
    }

    public SkyPreset Sky => sky;
    public ModeChoice Mode => mode;
    public bool TowerWall => towerWall;
    public int Priority => priority;
    public float BlendSeconds => blendSeconds;

    /// <summary> 今シーンにある場所の空 </summary>
    public static IReadOnlyList<SkyArea> Active => active;

    public bool Contains(Vector2 point) => area.Contains(point);

    /// <summary> エディタ用（レシピから）：値を入れる </summary>
    public void Setup(SkyPreset preset, ModeChoice viewMode, bool wall, int prio, float seconds)
    {
        sky = preset; mode = viewMode; towerWall = wall; priority = prio; blendSeconds = seconds;
    }

    private void OnEnable()
    {
        var box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        Vector2 size = Vector2.Scale(box.size, (Vector2)transform.lossyScale);
        Vector2 center = (Vector2)transform.TransformPoint(box.offset);
        area = new Rect(center - size * 0.5f, size);
        if(Application.isPlaying) { box.enabled = false; }

        if(!active.Contains(this)) { active.Add(this); }
        PresentationDirector.Ensure();
    }

    private void OnDisable()
    {
        active.Remove(this);
    }

    private void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider2D>();
        if(box == null) { return; }
        Gizmos.color = new Color(0.6f, 0.85f, 1.0f, 0.08f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(box.offset, box.size);
        Gizmos.color = new Color(0.6f, 0.85f, 1.0f, 0.9f);
        Gizmos.DrawWireCube(box.offset, box.size);
    }
}
