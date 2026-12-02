/*********************************************************************/
// * \file   DecorBrush.cs
// * \brief  飾りの筆：設計図の「飾りの層」に塗ると、塗った所に小物を撒く（散らかり・水たまり・壁ぎわの家具など。シーンの作業台 段階 2）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 飾りの筆（「ここは散らかっている」と塗ると、その濃さで小物が撒かれる）
/// </summary>
///
/// ・シーンの作業台の「塗る」で、筆を選んでシーンビューに塗る。「撒く」で小物が置かれる（出口・出現位置・調べる物の近くは避ける）
/// ・立つ物（本棚など）は、通り道をふさぐ所には置かない（塗った床がつながったままになる所だけ）
/// ・「並びを変える」で別の撒き方。気に入った物は「固定」すると、撒き直しても残る
/// ・置き場所は Assets/Data/Map/飾りの筆/。Project 右クリック > Create > マップ > 飾りの筆
[CreateAssetMenu(menuName = "マップ/飾りの筆", fileName = "飾りの筆_")]
public class DecorBrush : TileBase
{
    /// <summary> 置く場所（番号で保存されるので末尾に足す） </summary>
    public enum Where
    {
        [InspectorName("塗った所のどこでも")] Anywhere = 0,
        [InspectorName("奥の壁ぎわだけ（上が壁のマス）")] BackWall = 1,
        [InspectorName("壁から離れた所だけ（部屋の真ん中寄り）")] Open = 2,
    }

    /// <summary> 撒く小物（重み付き） </summary>
    [System.Serializable]
    public class Entry
    {
        [Label("小物")] public PropPreset preset;
        [Label("重み", 0.0f, 10.0f)] public float weight = 1.0f;
    }

    [Label("名前")]
    public string displayName = "散らかり";

    [Label("設計図での色")]
    [Tooltip("飾りの層に塗ったときに見える色（半透明。ゲーム中は見えない）")]
    public Color color = new Color(0.9f, 0.6f, 0.2f, 0.35f);

    [Label("設計図での絵")]
    [Tooltip("色をのせる四角の絵（設計図のマス.png）")]
    public Sprite sprite;

    [Tooltip("撒く小物（重みが大きいほどよく出る）")]
    public List<Entry> props = new List<Entry>();

    [Label("1 マスに置く数（平均）", 0.0f, 3.0f)]
    [Tooltip("0.3 なら 3 マスに 1 つくらい。塗った所の広さ×この数が撒く数の目安")]
    public float density = 0.3f;

    [Label("置く場所")]
    public Where where = Where.Anywhere;

    [Label("避ける距離（マス）", 0.0f, 4.0f)]
    [Tooltip("出口・出現位置・調べる物から、この距離の中には置かない")]
    public float avoid = 1.5f;

    [Label("ずらす幅（マス）", 0.0f, 0.5f)]
    [Tooltip("マスの真ん中からずらす幅（升目に並んで見えないように）")]
    public float jitter = 0.35f;

    /// <summary> 重みで小物を選ぶ（r は 0〜1） </summary>
    public PropPreset Pick(float r)
    {
        float total = 0.0f;
        foreach(Entry e in props) { if(e.preset != null) { total += Mathf.Max(0.0f, e.weight); } }
        if(total <= 0.0f) { return null; }
        r *= total;
        foreach(Entry e in props)
        {
            if(e.preset == null) { continue; }
            r -= Mathf.Max(0.0f, e.weight);
            if(r <= 0.0f) { return e.preset; }
        }
        return null;
    }

    public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
    {
        tileData.sprite = sprite;
        tileData.color = color;
        tileData.flags = TileFlags.LockColor | TileFlags.LockTransform;
        tileData.colliderType = Tile.ColliderType.None;
        tileData.transform = Matrix4x4.identity;
    }
}
