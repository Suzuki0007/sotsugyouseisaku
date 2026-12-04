/*********************************************************************/
// * \file   FontFallback.cs
// * \brief  文字のデータにない文字を描く予備のフォント（起動のたびに作る。保存しない）
// *
// * \author
/*********************************************************************/

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// 文字の予備（自動。設定は Resources/UI/FontFallback）
/// </summary>
///
/// ・ふだんの文字のデータ（NotoSansJP-Regular SDF）は「静的」にして、遊んでもファイルが変わらないようにした
///   （12-04。前は新しい文字を表示するたびにファイルが書き換わり、毎回コミットから外していた）
/// ・文字のデータにない文字は、起動のたびに同じフォント・同じ設定で作る予備（保存しない）で描く。見た目は同じ
/// ・エディタで再生していないとき（シーンの表示）も、エディタの側（FontFallbackEditor）が同じ予備を付ける
/// ・新しい文字を文字のデータに足したいとき（予備で毎回作るのをやめたいとき）は Tools > 素材 > 文字のデータに文字を足す
public class FontFallback : ScriptableObject
{
    [SerializeField, Label("ふだんの文字のデータ")]
    [Tooltip("TextMeshPro の既定の文字のデータ（静的）。ここにない文字を予備で描く")]
    private TMP_FontAsset main;

    [SerializeField, Label("元のフォント")]
    [Tooltip("予備を作る元のフォント（.ttf）。ふだんの文字のデータと同じ物にする（見た目がそろう）")]
    private Font source;

    /// <summary> 設定の場所（Resources の中） </summary>
    public const string ResourcePath = "UI/FontFallback";

    // 作った予備。エディタではドメインの読み直しをしていないので、再生をまたいで使い回す（作り直すと文字を作り直すぶん重い）
    private static TMP_FontAsset made;
    private static FontFallback settings;

    /// <summary> ふだんの文字のデータ（設定がなければ null） </summary>
    public static TMP_FontAsset Main => Load() != null ? settings.main : null;

    /// <summary> 作った予備（まだなら null） </summary>
    public static TMP_FontAsset Made => made;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void OnLoad()
    {
        Ensure();
    }

    private static FontFallback Load()
    {
        if(settings == null) { settings = Resources.Load<FontFallback>(ResourcePath); }
        return settings;
    }

    /// <summary>
    /// ふだんの文字のデータの予備の一覧に、作った予備を付ける（なければ作る）。付けた予備を返す
    /// </summary>
    public static TMP_FontAsset Ensure()
    {
        FontFallback s = Load();
        if(s == null || s.main == null || s.source == null) { return null; }
        List<TMP_FontAsset> list = s.main.fallbackFontAssetTable;
        if(list == null) { list = new List<TMP_FontAsset>(); s.main.fallbackFontAssetTable = list; }
        if(made != null && list.Contains(made)) { return made; }
        if(made == null)
        {
            made = TMP_FontAsset.CreateFontAsset(s.source, Mathf.RoundToInt(s.main.faceInfo.pointSize), s.main.atlasPadding, s.main.atlasRenderMode,
                                                 s.main.atlasWidth, s.main.atlasHeight, AtlasPopulationMode.Dynamic, true);
            if(made == null) { Debug.LogWarning("[文字の予備] 作れませんでした（元のフォント: " + s.source.name + "）"); return null; }
            made.name = s.main.name + "（予備・保存しない）";
            made.hideFlags = HideFlags.DontSave;
            if(made.material != null) { made.material.hideFlags = HideFlags.DontSave; }
            foreach(Texture2D t in made.atlasTextures) { if(t != null) { t.hideFlags = HideFlags.DontSave; } }
        }
        list.Add(made);
        TMPro_EventManager.ON_FONT_PROPERTY_CHANGED(true, s.main);
        return made;
    }

    /// <summary>
    /// 予備の一覧から外す（ふだんの文字のデータを保存する直前。保存しない物への参照を書かないため）。外したら true
    /// </summary>
    public static bool Detach()
    {
        FontFallback s = Load();
        if(s == null || s.main == null || made == null || s.main.fallbackFontAssetTable == null) { return false; }
        return s.main.fallbackFontAssetTable.Remove(made);
    }
}
