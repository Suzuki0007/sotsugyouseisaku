/*********************************************************************/
// * \file   AssetRequest.cs
// * \brief  素材のお願いを書く：シーンで使っている仮の絵・音から、素材チェックリストと同じ列の行（TSV）を作る（シーンの作業台 段階 7）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 素材のお願い（Docs/素材のお願い（自動）/&lt;シーン&gt;.tsv。素材チェックリストの「素材リスト」に貼れる列）
/// </summary>
///
/// ・列：ID（空＝チェックリストで決める）・区分・状態・優先度・素材名・どんな物が良いか・使う場所・Unity の入れる欄・形式の目安・根拠・進み具合
/// ・すでにチェックリストの確認キーに名前がある素材は「チェックリストにある」と書く（二重に足さない）
/// ・「どんな物が良いか」は空なので、プランナーが書き足す
public static class AssetRequest
{
    public const string Dir = "Docs/素材のお願い（自動）";
    private const string KeysPath = ".claude/skills/asset-audit/data/keys.tsv";

    public static readonly string[] Header = { "ID", "区分", "状態", "優先度", "素材名", "どんな物が良いか", "使う場所", "Unity の入れる欄", "形式の目安", "根拠", "進み具合", "メモ" };

    public static List<string[]> Rows(Scene scene)
    {
        string keys = File.Exists(KeysPath) ? File.ReadAllText(KeysPath) : "";
        var rows = new List<string[]>();
        foreach(KariUse k in KariScan.Collect(scene))
        {
            string file = Path.GetFileNameWithoutExtension(k.assetPath);
            string name = file.Replace("kari_", "").Replace("Se_kari_", "").Replace("_placeholder", "").Replace("placeholder", "");
            bool still = k.assetPath.ToLowerInvariant().Contains("still");
            bool sound = k.type == "SeData" || k.type == "AudioClip";
            string kind = sound ? "効果音" : still ? "一枚絵・演出" : k.type == "Sprite" ? "背景・マップ" : "その他";
            string format = sound ? "wav・短く（ループなら継ぎ目なく）"
                : still ? "1920×1080 か 4:3、PNG"
                : k.pixelSize.x > 0 ? "PPU 64・透過 PNG・今の仮は " + k.pixelSize.x + "×" + k.pixelSize.y + "px（" + (k.pixelSize.x / 64.0f).ToString("0.#") + "×" + (k.pixelSize.y / 64.0f).ToString("0.#") + " マス）・足元が基準"
                : "";
            string listed = keys.Contains(file) ? "チェックリストにある（確認キーに名前）" : "";
            rows.Add(new[] { "", kind, "仮素材", "B", name, "", scene.name, k.where + "（" + k.field + "）× " + k.count, format, "シーンの作業台の素材のお願い（" + System.DateTime.Now.ToString("yyyy-MM-dd") + "）", "制作", listed + "　仮：" + k.assetPath });
        }
        return rows;
    }

    /// <summary> TSV に書く。書いたパスを返す </summary>
    public static string Write(Scene scene)
    {
        Directory.CreateDirectory(Dir);
        string path = Dir + "/" + scene.name + ".tsv";
        var sb = new StringBuilder();
        sb.Append(string.Join("\t", Header)).Append('\n');
        foreach(string[] r in Rows(scene)) { sb.Append(string.Join("\t", r)).Append('\n'); }
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));   // Excel で開いても文字化けしない
        return path;
    }
}
