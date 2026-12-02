/*********************************************************************/
// * \file   MapPlan.cs
// * \brief  マップの土台：設計図（意味のマス）から、見た目のタイル・影・歩ける範囲を作るための設定
// *
// * \author uh
/*********************************************************************/

using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// マップの土台（設計図から見た目と歩ける範囲を作る）
/// </summary>
///
/// ・作り方：Hierarchy 右クリック > マップの見た目 > マップの土台を作る（層・設計図・歩ける範囲がそろう）
/// ・パレット「設計図」で、設計図の層に意味（海・外の地面・道・部屋の床・扉・崩れ・壁のかけら・つなぎ）を塗る。積もる物は「設計図：積もる物」の層に
/// ・塗るとその場で、海と砂・床・壁の面・縁・影のタイルが置き直される（自動の層は手で塗らない。塗っても消える）
/// ・Inspector の「まとめて作り直す」で、隅の影・壁の影（明かりをさえぎる形）・歩ける範囲も作り直す（黄色の表示が出たら押す）
/// ・ゲーム中は設計図の層は見えない
[AddComponentMenu("マップの見た目/マップの土台（設計図）")]
[DisallowMultipleComponent]
public class MapPlan : MonoBehaviour
{
    //=====================================================================
    // 型
    //=====================================================================

    /// <summary> 場所の種類（番号で保存されるので末尾に足す） </summary>
    public enum PlaceKind
    {
        [InspectorName("外（地面の上に建物）")] Outside = 0,
        [InspectorName("塔の中（輪切りの床が宙に浮く）")] Tower = 1,
    }

    /// <summary> 崖の縁を付ける向き </summary>
    [System.Flags]
    public enum EdgeSides
    {
        [InspectorName("なし")] None = 0,
        [InspectorName("左")]   Left = 1,
        [InspectorName("右")]   Right = 2,
        [InspectorName("上")]   Up = 4,
        [InspectorName("下")]   Down = 8,
    }

    //=====================================================================
    // 変数
    //=====================================================================

    [Header("設計図（ここに塗る）")]

    [Label("設計図の層")]
    [Tooltip("意味のマスを塗る Tilemap（パレット「設計図」）")]
    public Tilemap plan;

    [Label("設計図：積もる物の層")]
    [Tooltip("床の上に砂や雪を積もらせる所を塗る Tilemap（パレット「設計図」の「積もる物」）")]
    public Tilemap pilePlan;

    [Label("設計図：飾りの層")]
    [Tooltip("飾りの筆（散らかり・水たまりなど）を塗る Tilemap。シーンの作業台の「塗る」で塗ると自動で作る")]
    public Tilemap decorPlan;

    [Label("見た目の決まり")]
    [Tooltip("意味ごとの絵（壁・床の柄違い・水・影）と水の足音をまとめた物（Assets/Data/Map/見た目の決まり/）。空なら下の「使う絵」の欄を使う")]
    public MapLookRules lookRules;

    [HideInInspector] public int decorSeed;

    [Header("作る層（自動。手で塗らない）")]

    [Label("水")]
    [Tooltip("水のマスに重ねる層（自動。なければ作る）")]
    public Tilemap waterLayer;


    [Label("海と砂")]        public Tilemap baseLayer;
    [Label("床")]            public Tilemap floorLayer;
    [Label("床の上の積もる物")] public Tilemap pileLayer;
    [Label("影")]            public Tilemap shadeLayer;
    [Label("壁の面")]        public Tilemap faceLayer;
    [Label("壁の縁 A")]      public Tilemap rimLayerA;
    [Label("壁の縁 B（角の重ね）")] public Tilemap rimLayerB;

    [Label("隅の影")]
    [Tooltip("隅の影（AutoShade）。「まとめて作り直す」で塗り直す")]
    public AutoShade autoShade;

    [Label("歩ける範囲")]
    [Tooltip("ここに「設計図から作った範囲」を作る（部屋の型の「歩ける範囲」など）")]
    public WalkArea walkArea;

    [Header("使う絵")]

    [Label("壁の素材")]
    [Tooltip("壁の面・縁・崩れの端の絵と段数（Assets/Data/Map/壁の素材_石 など）")]
    public WallStyle wallStyle;

    [Label("海")]          public TileBase seaTile;
    [Label("外の地面（砂）")] public TileBase groundTile;
    [Label("床")]          public TileBase floorTile;
    [Label("積もる物")]    public TileBase pileTile;
    [Label("波打ち際（海が下）")] public TileBase shoreDown;
    [Label("波打ち際（海が上）")] public TileBase shoreUp;
    [Label("波打ち際（海が左）")] public TileBase shoreLeft;
    [Label("波打ち際（海が右）")] public TileBase shoreRight;
    [Label("影（薄い）")]  public TileBase shadeLight;
    [Label("影（濃い）")]  public TileBase shadeDark;

    [Header("作り方")]

    [Label("場所の種類")]
    [Tooltip("外＝地面の上に建物（浜辺・遺跡）。塔の中＝輪切りにした床が宙に浮く（壁の外は何も塗らない＝空・黒・白が見える。手前の壁の下に外壁が下へ続いて消える）")]
    public PlaceKind placeKind = PlaceKind.Outside;

    [Label("下へ続く外壁の段数（塔の中）", 0, 10)]
    [Tooltip("塔の中で、手前の壁の面の下に続く外壁の段数（だんだん暗く・薄くなって消える）")]
    public int dropRows = 4;

    [Label("下へ続く外壁の色（塔の中）")]
    [Tooltip("下へ続く外壁の色（壁の素材の色にさらにかける。下の段ほど薄くなる）")]
    public Color dropColor = new Color(0.55f, 0.55f, 0.62f, 1.0f);

    [Label("崖の縁を付ける向き")]
    [Tooltip("外の地面・道が、何も塗っていない所と接する辺に縁を付ける向き（マップの外が崖・段差のとき）。マップの端がそのまま続くなら付けない")]
    public EdgeSides edgeRims = EdgeSides.Left | EdgeSides.Right | EdgeSides.Up | EdgeSides.Down;

    [Label("崩れの端の絵を使う")]
    [Tooltip("オン：崩れた所の両脇の壁の上の段を「崩れの端」（Kabe.3）にする。オフ：1 段低い壁に縁をのせる")]
    public bool useCrumbleTiles = false;

    [Label("海を沖ほど暗く")]
    [Tooltip("波打ち際から 3 マス目に薄い影、4 マス目より沖に濃い影を重ねる")]
    public bool shadeDeepSea = true;

    [Label("積もる物のふちを欠けさせる")]
    [Tooltip("塗った積もる物のふちのマスを、ところどころ抜く（四角く見えないように。場所で決まるので毎回同じ）")]
    public bool erodePileEdge = true;

    [Label("積もる物の色")]
    [Tooltip("床の上の積もる物の層の色（砂は少し暗く暖かく＝暗い部屋で穴に見えないように）")]
    public Color pileColor = new Color(0.8f, 0.74f, 0.64f, 1.0f);

    [Header("歩ける範囲の作り方（マス）")]

    [Label("壁の縁から足の分", 0.0f, 2.0f)]
    [Tooltip("上下の壁の縁から、これだけ離れた所まで歩ける（キャラの絵は位置から約 0.6 下まで出るため。0.7）")]
    public float feet = 0.7f;

    [Label("手前の壁の面の前", 0.0f, 2.0f)]
    [Tooltip("手前の壁の外から近づいたとき、面の下の端からこれだけ上まで歩ける（足が面に乗らない。0.61）")]
    public float frontFeet = 0.61f;

    [Label("左右の縁の太さ", 0.0f, 1.0f)]
    [Tooltip("左右の壁の縁・横の海から、これだけ内側まで歩けない（0.45）")]
    public float sideInset = 0.45f;

    [Label("波打ち際", 0.0f, 1.0f)]
    [Tooltip("下が海の砂のマスは、下からこれだけ歩けない（0.55）")]
    public float shoreInset = 0.55f;

    [Label("マップの上の端", 0.0f, 1.0f)]
    [Tooltip("上に何もないマス（縁なし）は、上からこれだけ歩けない（0.3）")]
    public float topInset = 0.3f;

    [Label("道の外側", 0.0f, 1.0f)]
    [Tooltip("「道」が何もない所と接する辺は、外側のマスに縁を描き、ふちからこれだけ歩けない（0.1）")]
    public float pathEdgeInset = 0.1f;

    [Label("つなぎのはみ出し", 0.0f, 0.5f)]
    [Tooltip("「つなぎ」のマスは、何もない側へこれだけ歩ける範囲を伸ばす（隣の範囲と重ねてつなぐ。0.1）")]
    public float exitOverlap = 0.1f;

    [HideInInspector] public int builtSignature;

    //=====================================================================
    // 実行中
    //=====================================================================

    private void Awake()
    {
        // ゲーム中は設計図を見せない
        if(!Application.isPlaying) { return; }
        HidePlan(plan);
        HidePlan(pilePlan);
        HidePlan(decorPlan);
    }

    private static void HidePlan(Tilemap tm)
    {
        if(tm == null) { return; }
        var r = tm.GetComponent<TilemapRenderer>();
        if(r != null) { r.enabled = false; }
    }
}
