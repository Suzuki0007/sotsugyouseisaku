/*********************************************************************/
// * \file   MapLookRules.cs
// * \brief  見た目の決まり：設計図の意味ごとに使う絵（壁の素材・床の柄違い・水・影）と足音をひとまとめにした物（シーンの作業台 段階 2）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 見た目の決まり（塔の中・浜辺など。切り替えると、設計図はそのままで全部の絵が替わる）
/// </summary>
///
/// ・マップの土台（MapPlan）の「見た目の決まり」に入れると、こちらの絵が使われる（空なら土台の欄の絵）
/// ・床・外の地面は「柄違い」を重み付きで混ぜられる（場所で決まるので、何度作り直しても同じ並び）
/// ・素材が届いたら、ここの絵を入れ替えるだけで、この決まりを使う全部の部屋に入る
/// ・水のマスの足音（水の足音）もここで決める
/// ・置き場所は Assets/Data/Map/見た目の決まり/。Project 右クリック > Create > マップ > 見た目の決まり
[CreateAssetMenu(menuName = "マップ/見た目の決まり", fileName = "見た目の決まり_")]
public class MapLookRules : ScriptableObject
{
    /// <summary> 柄違い（重み付き） </summary>
    [System.Serializable]
    public class Variant
    {
        [Label("絵")] public TileBase tile;
        [Label("重み", 0.0f, 10.0f)]
        [Tooltip("大きいほどよく出る（1＝ふつう、0.1＝ときどき）")]
        public float weight = 1.0f;
    }

    [Label("メモ")]
    [TextArea(1, 3)]
    public string memo = "";

    [Header("壁")]

    [Label("壁の素材")]
    [Tooltip("壁の面・縁・崩れの端の絵と段数")]
    public WallStyle wallStyle;

    [Header("床・地面（柄違いを混ぜる）")]

    [Tooltip("部屋の床・道の柄違い。1 つだけならそれを使う")]
    public List<Variant> floors = new List<Variant>();

    [Tooltip("外の地面（砂）の柄違い")]
    public List<Variant> grounds = new List<Variant>();

    [Label("海")] public TileBase seaTile;
    [Label("波打ち際（海が下）")] public TileBase shoreDown;
    [Label("波打ち際（海が上）")] public TileBase shoreUp;
    [Label("波打ち際（海が左）")] public TileBase shoreLeft;
    [Label("波打ち際（海が右）")] public TileBase shoreRight;
    [Label("影（薄い）")] public TileBase shadeLight;
    [Label("影（濃い）")] public TileBase shadeDark;

    [Label("積もる物")] public TileBase pileTile;
    [Label("積もる物の色")] public Color pileColor = new Color(0.8f, 0.74f, 0.64f, 1.0f);

    [Header("水（浅い）")]

    [Label("水の絵")]
    [Tooltip("床の上に重ねる水の絵（半透明）")]
    public TileBase waterTile;

    [Label("水の色")]
    public Color waterColor = new Color(0.55f, 0.7f, 0.9f, 0.55f);

    [Label("水の足音")]
    [Tooltip("水のマスを歩いたときの足音（一歩ずつ）。空なら変えない")]
    public SeData waterStep;

    /// <summary> 場所で決まる柄違いを選ぶ（なければ fallback） </summary>
    public static TileBase Pick(List<Variant> list, int x, int y, TileBase fallback)
    {
        if(list == null || list.Count == 0) { return fallback; }
        float total = 0.0f;
        foreach(Variant v in list) { if(v.tile != null) { total += Mathf.Max(0.0f, v.weight); } }
        if(total <= 0.0f) { return fallback; }
        double s = System.Math.Sin(x * 127.1 + y * 311.7) * 43758.5453;
        float r = (float)(s - System.Math.Floor(s)) * total;
        foreach(Variant v in list)
        {
            if(v.tile == null) { continue; }
            r -= Mathf.Max(0.0f, v.weight);
            if(r <= 0.0f) { return v.tile; }
        }
        return list[list.Count - 1].tile ?? fallback;
    }
}
