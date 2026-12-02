/*********************************************************************/
// * \file   PlacedProp.cs
// * \brief  小物の置き場で置いた物の印（どのプリセットから置いたか。マップの点検が使う）
// *
// * \author uh
/*********************************************************************/

using UnityEngine;

/// <summary>
/// 小物の置き場で置いた物の印（自動で付く。手で付けなくてよい）
/// </summary>
///
/// ・どのプリセット（PropPreset）から置いたかを覚える。マップの点検（1 画面の物の多さ・奥行きのない立つ物など）が使う
[AddComponentMenu("")]
[DisallowMultipleComponent]
public class PlacedProp : MonoBehaviour
{
    [Label("プリセット")]
    [Tooltip("置いたときの小物のプリセット")]
    public PropPreset preset;

    [Label("飾りの筆で撒いた")]
    [Tooltip("シーンの作業台の「撒く」で置いた物（撒き直すと消えて置き直される）")]
    public bool scattered;

    [Label("固定（撒き直しても残す）")]
    [Tooltip("撒いた物を手で動かして気に入ったら、オンにする（撒き直しても消えない）")]
    public bool pinned;
}
