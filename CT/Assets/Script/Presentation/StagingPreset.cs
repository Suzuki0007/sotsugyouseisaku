/*********************************************************************/
// * \file   StagingPreset.cs
// * \brief  演出の型：よく使う部品の並び（「寄って間を置く」「静けさのあと一音」など）を、台本と同じ書き方の行で覚えて使い回す（シーンの作業台 段階 6）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 演出の型（部品の並びを使い回す）
/// </summary>
///
/// ・シーンの作業台の「演出」で、選んだ場面の流れを「型にする」と、ここに台本と同じ書き方（#! 部品の名前 値 …）で入る
/// ・「場面に足す」で、選んだ場面の流れの最後に同じ部品を足す（シーンの物の名前が同じなら、物も入る）
/// ・行は手で直してもよい（書き方は Docs/シーンの作業台の使い方.md の 7 章）
/// ・置き場所は Assets/Data/Map/演出の型/
[CreateAssetMenu(menuName = "マップ/演出の型", fileName = "演出の型_")]
public class StagingPreset : ScriptableObject
{
    [Label("説明")]
    [TextArea(2, 4)]
    public string memo = "";

    [Tooltip("部品の行（台本と同じ書き方。1 行に 1 つ）")]
    public List<string> lines = new List<string>();
}
