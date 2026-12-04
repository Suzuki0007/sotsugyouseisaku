/*********************************************************************/
// * \file   FontFallbackEditor.cs
// * \brief  エディタでも文字の予備を付ける・保存のときに外す・文字のデータに文字を足す
// *
// * \author
/*********************************************************************/

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// 文字の予備（エディタ）
/// </summary>
///
/// ・エディタを開いたとき・スクリプトを読み直したときに、再生していなくても予備を付ける（シーンの表示で文字が四角にならない）
/// ・ふだんの文字のデータを保存するときは、その直前に予備を外し、保存のあとで付け直す（保存しない物への参照を書かないため）
[InitializeOnLoad]
public static class FontFallbackEditor
{
    static FontFallbackEditor()
    {
        EditorApplication.delayCall += EnsureLater;
    }

    /// <summary> delayCall から呼ぶ（ラムダにしない：ドメインリロードの点検の警告を避ける） </summary>
    public static void EnsureLater() { FontFallback.Ensure(); }

    //=====================================================================
    // 文字のデータに文字を足す（メニュー）
    //=====================================================================

    /// <summary>
    /// 会話の CSV・シーン・プレハブ・データ・スクリプトの文字のうち、文字のデータにない物を足して保存する（足した数を返す）
    /// ・予備で毎回作る文字を減らしたいときだけ。ファイルが大きくなる（1 枚 1024×1024 に約 80 文字）
    /// </summary>
    [MenuItem("Tools/素材/文字のデータに文字を足す")]
    public static void AddProjectCharactersMenu()
    {
        Debug.Log("[文字の予備] " + AddProjectCharacters());
    }

    public static string AddProjectCharacters()
    {
        TMP_FontAsset main = FontFallback.Main;
        if(main == null) { return "設定（Resources/UI/FontFallback）がありません"; }
        var chars = new HashSet<char>();
        foreach(string p in Directory.GetFiles("Assets/Data/Dialogue", "*.csv", SearchOption.AllDirectories)) { Collect(File.ReadAllText(p), chars); }
        foreach(string ext in new[] { "*.unity", "*.prefab", "*.asset" })
        {
            foreach(string p in Directory.GetFiles("Assets", ext, SearchOption.AllDirectories))
            {
                if(p.Replace('\\', '/').StartsWith("Assets/Fonts/")) { continue; }
                Collect(Unescape(File.ReadAllText(p)), chars);
            }
        }
        foreach(string p in Directory.GetFiles("Assets/Script", "*.cs", SearchOption.AllDirectories)) { Collect(File.ReadAllText(p), chars); }

        var missing = new StringBuilder();
        foreach(char c in chars) { if(!main.HasCharacter(c, false, false)) { missing.Append(c); } }
        if(missing.Length == 0) { return "足りない文字はありません（" + main.characterTable.Count + " 文字）"; }

        FontFallback.Detach();
        AtlasPopulationMode mode = main.atlasPopulationMode;
        main.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        main.TryAddCharacters(missing.ToString(), out string failed);
        main.atlasPopulationMode = mode;
        EditorUtility.SetDirty(main);
        AssetDatabase.SaveAssets();
        FontFallback.Ensure();
        return "足した " + (missing.Length - (failed?.Length ?? 0)) + " 文字（フォントにない " + (failed?.Length ?? 0) + "）。今 " + main.characterTable.Count + " 文字";
    }

    // 日本語・記号だけ集める（英数字はもうある）
    private static void Collect(string text, HashSet<char> set)
    {
        foreach(char c in text)
        {
            if(c < 0x80 || char.IsControl(c) || char.IsSurrogate(c)) { continue; }
            set.Add(c);
        }
    }

    // Unity の YAML の "あ" を文字に戻す
    private static string Unescape(string s)
    {
        return Regex.Replace(s, @"\\u([0-9A-Fa-f]{4})", m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString());
    }
}

/// <summary>
/// ふだんの文字のデータを保存するときだけ、予備を外す（エディタ専用）
/// </summary>
public class FontFallbackSaveGuard : AssetModificationProcessor
{
    private static string[] OnWillSaveAssets(string[] paths)
    {
        TMP_FontAsset main = FontFallback.Main;
        if(main == null) { return paths; }
        string p = AssetDatabase.GetAssetPath(main);
        if(Array.IndexOf(paths, p) >= 0 && FontFallback.Detach())
        {
            EditorApplication.delayCall += FontFallbackEditor.EnsureLater;
        }
        return paths;
    }
}
