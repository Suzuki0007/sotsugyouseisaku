/*********************************************************************/
// * \file   FarScenery.cs
// * \brief  遠くの景色：マップより奥にある大きな物（止まった巨大な機関・昔の音楽生物の骨）。かすみ越しのシルエットで、遠いほどカメラについてくる
// *
// * \author uh
/*********************************************************************/

using UnityEngine;

/// <summary>
/// 遠くの景色（吹き抜け・崩れた外壁・窓の向こうに見える、昔の大きさ）
/// </summary>
///
/// ・付けた物と子の絵を、かすみの色に寄せて暗く薄くし（空気遠近）、マップより後ろに並べる
/// ・「遠さ」の分だけカメラについてくる（0＝マップと同じ場所／1＝とても遠い＝カメラと一緒に動く）。カメラがこの物の置いた位置を映しているとき、置いた位置に見える
/// ・動きは画面の点の大きさにそろえる（揺れて見えない）
/// ・動き出す物（歯車など）は、子に「回る・揺れる・往復」を付けて条件で動かす（最後の調律で動き出す など）
/// ・開いた所（吹き抜け・窓）から見えるように置く。マップの床の後ろに隠れる所は見えない
/// ・子の絵のマテリアルは Sprite-Unlit-Default がよい（Lit だと暗い部屋の明かりで真っ黒に沈み、かすみの色が出ない）
/// ・Add Component > マップの見た目 > 遠くの景色
[AddComponentMenu("マップの見た目/遠くの景色")]
[DisallowMultipleComponent]
public class FarScenery : MonoBehaviour
{
    [SerializeField, Label("遠さ", 0.0f, 1.0f)]
    [Tooltip("0.3 で少し遠く、0.7 でずっと遠く。遠いほどカメラについてきて、動きが小さく見える")]
    private float depth = 0.6f;

    [SerializeField, Label("基準の場所")]
    [Tooltip("カメラがここを映しているとき、置いた位置に見える（吹き抜け・窓の真ん中に置く）。空なら置いた位置。開いた所が小さいときは「遠さ」を小さく（0.2〜0.3）しないと、カメラが動いたときに開いた所の外へずれて隠れる")]
    private Transform referencePoint;

    [SerializeField, Label("かすみの色")]
    [Tooltip("遠くの物が寄っていく色。塔の中の暗い青・夕方の橙など、部屋の空気の色")]
    private Color hazeColor = new Color(0.32f, 0.34f, 0.45f, 1.0f);

    [SerializeField, Label("かすみの濃さ", 0.0f, 1.0f)]
    [Tooltip("絵の色に掛ける色を、白からかすみの色へ寄せる割合。0 で元の色、1 でかすみの色を掛けた色（暗い背景の前では、暗さと合わせて 0.9・0.45 くらいで青く沈んだシルエットになる）")]
    private float haze = 0.65f;

    [SerializeField, Label("暗さ", 0.0f, 1.0f)]
    [Tooltip("全体を暗くする量（0 で暗くしない）")]
    private float darken = 0.35f;

    [SerializeField, Label("薄さ", 0.0f, 1.0f)]
    [Tooltip("1 で不透明。下げると後ろが透ける")]
    private float opacity = 0.9f;

    [SerializeField, Label("並び順", -32000, 0)]
    [Tooltip("マップの床より後ろ（小さい値）。空（-32000〜）より前")]
    private int sortingOrder = -60;

    [SerializeField, Label("画面の点にそろえる")]
    [Tooltip("動きを 1 点ずつにする（Pixel Perfect のとき揺れて見えない）")]
    private bool pixelSnap = true;

    [SerializeField, Label("1 マスの点の数", 1.0f, 256.0f)]
    [Tooltip("マップチップは 64")]
    private float pixelsPerUnit = 64.0f;

    private Vector3 anchor;
    private Camera cam;
    private SpriteRenderer[] renderers;
    private Color[] baseColors;

    /// <summary> 今のずれ（確かめ用） </summary>
    public Vector2 CurrentOffset { get; private set; }

    private void Awake()
    {
        anchor = transform.position;
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        baseColors = new Color[renderers.Length];
        baseOrders = new int[renderers.Length];
        minOrder = int.MaxValue;
        for(int i = 0; i < renderers.Length; i++)
        {
            baseColors[i] = renderers[i].color;
            baseOrders[i] = renderers[i].sortingOrder;
            minOrder = Mathf.Min(minOrder, baseOrders[i]);
        }
        if(renderers.Length == 0) { minOrder = 0; }
        ApplyLook();
    }

    private void OnValidate()
    {
        if(!Application.isPlaying) { return; }
        if(renderers != null) { ApplyLook(); }
    }

    /// <summary> かすみ・暗さ・薄さ・並び順を絵に入れる </summary>
    private void ApplyLook()
    {
        for(int i = 0; i < renderers.Length; i++)
        {
            if(renderers[i] == null) { continue; }
            Color o = baseColors[i];
            Color c = Color.Lerp(o, hazeColor, haze) * (1.0f - darken);
            c.a = o.a * opacity;
            renderers[i].color = c;
            renderers[i].sortingOrder = sortingOrder + (baseOrders[i] - minOrder);   // 子どうしの前後はそのまま
        }
    }

    private int[] baseOrders;
    private int minOrder;

    private void LateUpdate()
    {
        if(cam == null) { cam = Camera.main; if(cam == null) { return; } }
        Vector2 camPos = cam.transform.position;
        Vector2 refPos = referencePoint != null ? (Vector2)referencePoint.position : (Vector2)anchor;
        Vector2 off = (camPos - refPos) * depth;
        if(pixelSnap && pixelsPerUnit > 0.0f)
        {
            off.x = Mathf.Round(off.x * pixelsPerUnit) / pixelsPerUnit;
            off.y = Mathf.Round(off.y * pixelsPerUnit) / pixelsPerUnit;
        }
        CurrentOffset = off;
        transform.position = new Vector3(anchor.x + off.x, anchor.y + off.y, anchor.z);
    }

#if UNITY_EDITOR
    public void EditorSetReference(Transform t) { referencePoint = t; }

    public void EditorSet(float d, Color hazeCol, float hazeAmount, float dark, float alpha, int order)
    {
        depth = d; hazeColor = hazeCol; haze = hazeAmount; darken = dark; opacity = alpha; sortingOrder = order;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.6f, 0.7f, 1.0f, 0.6f);
        Vector3 p = Application.isPlaying ? anchor : transform.position;
        Gizmos.DrawWireSphere(p, 0.4f);
        UnityEditor.Handles.Label(p + Vector3.up * 0.6f, "遠くの景色（置いた位置）");
    }
#endif
}
