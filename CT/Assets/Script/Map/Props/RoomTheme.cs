/*********************************************************************/
// * \file   RoomTheme.cs
// * \brief  部屋のテーマ：その部屋の物語・色味・外の空・空気（霧・ちり）・環境音・小物の候補をひとまとめにした物
// *
// * \author uh
/*********************************************************************/

using UnityEngine;

/// <summary>
/// 部屋のテーマ（書斎・機関室・記憶の部屋など。「その部屋だけの小さな世界」をまとめる）
/// </summary>
///
/// ・部屋に「部屋のテーマ」の範囲（RoomThemeArea）を置いてこのテーマを入れ、「テーマをかける」を押すと、
///   場所の色味・場所の空・床をはう霧・光の中のちりがまとめて置かれ、範囲に入ると環境音が鳴る
/// ・「小物のテーマ名」は、小物の置き場の「テーマ」の絞り込みと同じ名前にする（書斎・機関室など）
/// ・まず「この部屋は何の部屋だったか」（物語）を書いてから、色・小物を決める
/// ・置き場所は Assets/Data/Map/テーマ/。Project 右クリック > Create > マップ > 部屋のテーマ
[CreateAssetMenu(menuName = "マップ/部屋のテーマ", fileName = "テーマ_")]
public class RoomTheme : ScriptableObject
{
    [Header("物語（先に決める）")]

    [Label("何の部屋だったか")]
    [TextArea(2, 5)]
    [Tooltip("例：カイロスの書斎。楽譜と本で埋まっていたが、今は本棚が崩れている。小物・色・音はここから決める")]
    public string story = "";

    [Label("小物のテーマ名")]
    [Tooltip("小物の置き場の「テーマ」で絞る名前（例：書斎）")]
    public string propTheme = "";

    [Label("塔の高さ")]
    [Tooltip("下の階＝暗い・さび・暖かい炉／真ん中＝書斎・楽器／上の階＝白い雪と光（気分の目安。値は下で決める）")]
    public Height height = Height.Middle;

    /// <summary> 塔の高さ（気分の目安。番号で保存されるので末尾に足す） </summary>
    public enum Height
    {
        [InspectorName("塔の外")] Outside = 0,
        [InspectorName("下の階（暗い・さび・炉）")] Low = 1,
        [InspectorName("真ん中（書斎・楽器）")] Middle = 2,
        [InspectorName("上の階（白い雪と光）")] High = 3,
    }

    [Header("色味（場所の色味）")]

    [Label("色")]
    public Color toneColor = new Color(0.62f, 0.66f, 0.85f, 1.0f);

    [Label("明るさ", 0.0f, 1.5f)]
    public float toneIntensity = 0.5f;

    [Header("外の空（場所の空）")]

    [Label("空")]
    [Tooltip("空なら黒（閉じた部屋）。空欄で見え方が「シーンのまま」なら、空は変えない（塔の外の部屋）")]
    public SkyPreset sky;

    [Label("見え方")]
    public SkyArea.ModeChoice skyMode = SkyArea.ModeChoice.LookDown;

    [Header("空気")]

    [Label("床をはう霧の数", 0, 8)]
    public int fogCount = 2;

    [Label("霧の濃さ", 0.0f, 1.0f)]
    public float fogStrength = 0.22f;

    [Label("光の中のちり")]
    public bool dust = true;

    [Label("ちりの色")]
    public Color dustColor = new Color(1.0f, 0.9f, 0.7f, 0.7f);

    [Header("音")]

    [Label("環境音（くり返す SE）")]
    [Tooltip("範囲に入ると鳴り、出ると止まる（機械のうなり・風など。ループの SeData）")]
    public SeData ambient;
}
