/*********************************************************************/
// * \file   WallStyle.cs
// * \brief  壁の素材（設計図から壁を作るときの絵：面・縁 4 向き・崩れの端・段数）
// *
// * \author uh
/*********************************************************************/

using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 壁の素材（石の壁・塔の中の暗い壁など）
/// </summary>
///
/// ・「マップの土台」の「壁の素材」に入れると、設計図の部屋のまわりの壁をこの絵で作る
/// ・素材を差し替えるだけで、同じ設計図のまま壁の見た目が変わる（石 → 鉄 など）
/// ・作り方：Project 右クリック > Create > マップ > 壁の素材。今ある物は Assets/Data/Map/
[CreateAssetMenu(menuName = "マップ/壁の素材", fileName = "壁の素材_")]
public class WallStyle : ScriptableObject
{
    [Label("壁の面")]
    [Tooltip("壁のこちらを向いた面（Kabe.1）")]
    public TileBase face;

    [Label("壁の面の段数", 1, 6)]
    [Tooltip("奥の壁・手前の壁の面を何段重ねるか（外の遺跡は 2、本棚を置く塔の中は 3）")]
    public int faceRows = 2;

    [Label("色")]
    [Tooltip("壁の面・縁の層にかける色（白でそのまま。塔の中は少し暗く冷たく）")]
    public Color tint = Color.white;

    [Label("縁（縁が下）")]
    [Tooltip("壁の上を上から見た縁。マスの下に縁がある向き（Kabe.2）")]
    public TileBase rimDown;

    [Label("縁（縁が上）")]
    public TileBase rimUp;

    [Label("縁（縁が左）")]
    public TileBase rimLeft;

    [Label("縁（縁が右）")]
    public TileBase rimRight;

    [Label("崩れの端（右が崩れ）")]
    [Tooltip("崩れた所の左にある壁の、一番上の段（Kabe.3_右が崩れ）。「マップの土台」の「崩れの端の絵を使う」がオンのとき")]
    public TileBase crumbleRight;

    [Label("崩れの端（左が崩れ）")]
    [Tooltip("崩れた所の右にある壁の、一番上の段（Kabe.3_左が崩れ）")]
    public TileBase crumbleLeft;
}
