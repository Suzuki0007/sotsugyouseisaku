/*********************************************************************/
// * \file   SpeechStyle.cs
// * \brief  話し方：会話の文の「出し方」（にじむ・速く一気に・手書きで 1 字ずつ）と字・記号・色
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 話し方（会話の文の出し方。キャラの設定・会話の仕組みの「心の声の話し方」に入れる）
/// </summary>
///
/// ・出し方で人を分ける（色だけに頼らない）：心の声＝にじんで現れる／シグル＝速く、ほぼ一気に／カイロス＝手書きの字で 1 字ずつゆっくり
/// ・前後の記号（「」『』〈〉など）で、過去の会話の話し手も形で分けられる
/// ・何も入れなければ、今までの会話と同じ出し方
/// ・Project で右クリック > Create > CT > 会話 > 話し方
[CreateAssetMenu(menuName = "CT/会話/話し方", fileName = "Speech_")]
public class SpeechStyle : ScriptableObject
{
    /// <summary> 出し方（番号で保存されるので末尾に足す） </summary>
    public enum Reveal
    {
        [InspectorName("ふつう（1 字ずつ）")] Normal = 0,
        [InspectorName("にじむ（1 字ずつ、ゆっくり浮かぶ）")] Bleed = 1,
        [InspectorName("速く、ほぼ一気に")] Burst = 2,
        [InspectorName("手書きで 1 字ずつ（ゆっくり）")] Handwritten = 3,
    }

    [SerializeField, Label("出し方")]
    private Reveal reveal = Reveal.Normal;

    [SerializeField, Label("1 字の間（秒）", 0.0f, 0.3f)]
    [Tooltip("次の字が出始めるまでの秒数。ふつう 0.04・にじむ 0.06・速く 0.01・手書き 0.09 がめやす")]
    private float charInterval = 0.04f;

    [SerializeField, Label("1 字が浮かぶ秒数", 0.0f, 1.5f)]
    [Tooltip("0 なら字はぱっと出る。にじむ 0.45・手書き 0.25 がめやす（字が透明から出てくる）")]
    private float fadeSeconds = 0.0f;

    [SerializeField, Label("字（フォント）")]
    [Tooltip("この話し方だけ別の字にする（ttf・otf）。空なら会話の字のまま。足りない字は会話の字で出す")]
    private Font font;

    [SerializeField, Label("前の記号")]
    [Tooltip("文の前に付ける記号（「 『 〈 など）。空なら付けない")]
    private string prefix = "";

    [SerializeField, Label("後ろの記号")]
    [Tooltip("文の後ろに付ける記号（」 』 〉 など）")]
    private string suffix = "";

    [SerializeField, Label("文字の色を変える")]
    [Tooltip("オンなら下の色にする（色は補助。出し方・記号でも分かるようにする）")]
    private bool useColor = false;

    [SerializeField, Label("文字の色")]
    private Color color = new Color(0.97f, 0.95f, 0.9f, 1.0f);

    public Reveal RevealKind => reveal;
    public float CharInterval => charInterval;
    public float FadeSeconds => fadeSeconds;
    public string Prefix => prefix ?? "";
    public string Suffix => suffix ?? "";
    public bool UseColor => useColor;
    public Color TextColor => color;
    public Font SourceFont => font;

    //=====================================================================
    // 実行中に作る字（保存しない。SubtitleStyle と同じ作り方）
    //=====================================================================

    private static readonly Dictionary<Font, TMP_FontAsset> fontAssets = new Dictionary<Font, TMP_FontAsset>();

    /// <summary> この話し方の字（空なら null＝会話の字のまま）。fallback に会話の字を付ける </summary>
    public TMP_FontAsset FontAsset(TMP_FontAsset fallback)
    {
        if(font == null) { return null; }
        if(fontAssets.TryGetValue(font, out TMP_FontAsset fa) && fa != null && fa.atlasTexture != null) { return fa; }
        fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
        if(fa == null) { return null; }
        fa.name = font.name + "（話し方・実行中）";
        fa.hideFlags = HideFlags.DontSave;
        if(fa.atlasTextures != null) { foreach(var t in fa.atlasTextures) { if(t != null) { t.hideFlags = HideFlags.DontSave; } } }
        if(fa.material != null) { fa.material.hideFlags = HideFlags.DontSave; }
        TMP_FontAsset fb = fallback != null ? fallback : TMP_Settings.defaultFontAsset;
        if(fb != null) { fa.fallbackFontAssetTable = new List<TMP_FontAsset> { fb }; }
        fontAssets[font] = fa;
        return fa;
    }

#if UNITY_EDITOR
    public void EditorSet(Reveal r, float interval, float fade, Font f, string pre, string suf, bool useCol, Color col)
    {
        reveal = r; charInterval = interval; fadeSeconds = fade; font = f; prefix = pre; suffix = suf; useColor = useCol; color = col;
    }
#endif
}
