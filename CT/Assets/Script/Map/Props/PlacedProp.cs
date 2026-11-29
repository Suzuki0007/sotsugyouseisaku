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
}
