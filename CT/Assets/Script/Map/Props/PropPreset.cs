/*********************************************************************/
// * \file   PropPreset.cs
// * \brief  小物のプリセット：小物の置き場（シーンビューのパネル）で置く絵と、置いたときに付ける物（奥行き・影・明かり・蒸気など）
// *
// * \author uh
/*********************************************************************/

using UnityEngine;

/// <summary>
/// 小物のプリセット（本棚・歯車・がれき・ランプ・窓・蒸気など）
/// </summary>
///
/// ・小物の置き場（シーンビューの右上のパネル「小物の置き場」）に一覧で出る。選んでシーンをクリックすると置ける
/// ・置くと、種類に合わせて並び順・奥行きのある物・影・明かり・蒸気・手前の飾りが初めから付く（手で付けなくてよい）
/// ・「テーマ」に書いた名前（書斎・機関室・遺跡など。カンマ区切り）で、パネルの一覧を絞れる
/// ・置き場所は Assets/Data/Map/小物/（ここに置いた物が一覧に出る）。Project 右クリック > Create > マップ > 小物のプリセット
[CreateAssetMenu(menuName = "マップ/小物のプリセット", fileName = "小物_")]
public class PropPreset : ScriptableObject
{
    /// <summary> 小物の種類（番号で保存されるので末尾に足す） </summary>
    public enum Kind
    {
        [InspectorName("立つ物（奥行きのある物。キャラが後ろを通れる）")] Standing = 0,
        [InspectorName("平らな物（床に転がる。踏める）")] Flat = 1,
        [InspectorName("壁の飾り（壁の面に貼る）")] Wall = 2,
        [InspectorName("手前の飾り（一番手前を横切る）")] Foreground = 3,
        [InspectorName("蒸気（ときどき噴く）")] Steam = 4,
    }

    [Label("絵")]
    [Tooltip("置く絵（蒸気は空でよい）")]
    public Sprite sprite;

    [Label("種類")]
    public Kind kind = Kind.Flat;

    [Label("テーマ")]
    [Tooltip("どの部屋で使うか（カンマ区切り。例：書斎,機関室）。空ならどのテーマでも出る")]
    public string themes = "";

    [Label("メモ")]
    [TextArea(1, 3)]
    public string memo = "";

    [Header("ばらつき（置くたびに少し変える）")]

    [Label("左右の反転をばらつかせる")]
    public bool randomFlip = true;

    [Label("大きさ（最小）", 0.1f, 5.0f)]
    public float scaleMin = 1.0f;

    [Label("大きさ（最大）", 0.1f, 5.0f)]
    public float scaleMax = 1.0f;

    [Label("明るさのばらつき", 0.0f, 0.5f)]
    [Tooltip("色を少し暗くする幅（0.15 なら 0.85〜1 の明るさ）")]
    public float shadeJitter = 0.1f;

    [Label("色")]
    public Color color = Color.white;

    [Header("付ける物")]

    [Label("影を付ける")]
    public bool shadow = true;

    [Label("影の濃さ", 0.0f, 1.0f)]
    public float shadowStrength = 0.3f;

    [Label("当たり判定の幅（見た目の割合）", 0.1f, 1.0f)]
    [Tooltip("立つ物：足元の当たり判定の幅")]
    public float footWidth = 0.7f;

    [Label("当たり判定の高さ（見た目の割合）", 0.05f, 1.0f)]
    [Tooltip("立つ物：足元の当たり判定の高さ（下から）")]
    public float footHeight = 0.35f;

    [Label("明かりを付ける")]
    public bool hasLight = false;

    [Label("明かりの色")]
    public Color lightColor = new Color(1.0f, 0.66f, 0.36f, 1.0f);

    [Label("明かりの明るさ", 0.0f, 3.0f)]
    public float lightIntensity = 0.9f;

    [Label("明かりの大きさ（マス）", 0.5f, 20.0f)]
    public float lightRadius = 4.0f;

    [Label("明かりの位置（絵の中心から）")]
    public Vector2 lightOffset = Vector2.zero;

    [Header("散らす（ドラッグで置くとき）")]

    [Label("散らす間隔（マス）", 0.1f, 5.0f)]
    [Tooltip("Shift を押しながらドラッグすると、この間隔ごとに少しずらして置く（がれき・小石など）")]
    public float scatterSpacing = 0.6f;

    [Header("動き")]

    [Label("揺れる（片側の角度）", 0.0f, 30.0f)]
    [Tooltip("0 より大きいと、絵の上の端を吊り元にして振り子のように揺れる（吊りランタン）。0 なら揺れない")]
    public float swingAngle = 0.0f;
}
