/*********************************************************************/
// * \file   SkyTintLight.cs
// * \brief  窓の光を空に合わせる：Light 2D の色を、今の空の地平線の色へ寄せる（夕焼けなら橙、夜なら青白く）
// *
// * \author uh
/*********************************************************************/

using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 窓の光を空に合わせる（窓の光・光だまりに付ける）
/// </summary>
///
/// ・Light 2D の色を、外に見える空（場所の空・空を変える）の地平線の色へ「寄せる割合」だけ寄せる
/// ・空が変わると部屋の中の光も変わるので、外と中がつながって見える（空がないときは元の色）
/// ・Add Component > マップの見た目 > 窓の光を空に合わせる（窓の光・光だまりの物に）
[AddComponentMenu("マップの見た目/窓の光を空に合わせる")]
[DisallowMultipleComponent]
[RequireComponent(typeof(Light2D))]
public class SkyTintLight : MonoBehaviour
{
    [SerializeField, Label("空の色へ寄せる割合", 0.0f, 1.0f)]
    [Tooltip("0＝元の色のまま、1＝空の地平線の色そのもの（0.5 くらいがおすすめ）")]
    private float amount = 0.5f;

    [SerializeField, Label("明るさを保つ")]
    [Tooltip("オン：色だけを寄せて、明るさ（いちばん明るい色の成分）は元のまま")]
    private bool keepBrightness = true;

    private Light2D light2D;
    private Color baseColor;

    private void Awake()
    {
        light2D = GetComponent<Light2D>();
        baseColor = light2D.color;
    }

    private void LateUpdate()
    {
        Color sky = PresentationDirector.SkyHorizonColor;
        Color c = Color.Lerp(baseColor, sky, amount);
        if(keepBrightness)
        {
            float b0 = Mathf.Max(baseColor.r, Mathf.Max(baseColor.g, baseColor.b));
            float b1 = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            if(b1 > 0.0001f) { c *= b0 / b1; }
        }
        c.a = 1.0f;
        light2D.color = c;
    }
}
