/*********************************************************************/
// * \file   VoiceSubtitleEventAction.cs
// * \brief  イベントの部品「声の字幕（聞こえ方つき）」：届かない声は薄くにじませ、届く声の間だけ音が澄んで字幕もはっきり出す
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using UnityEngine;

/// <summary>
/// イベントの部品「声の字幕（聞こえ方つき）」（話し手ごとに、ノアに届くか届かないかを見せる）
/// </summary>
///
/// ・映画の字幕（中央より少し下の大きな文字）で文を出す。会話データを入れると上から順に出す
/// ・届かない：字幕を薄く・字の間を広げてにじませる（音はこもったまま）
/// ・届く：この字幕の間だけ聞こえ方を「澄む」にして、字幕をはっきり出す。終わったら前の聞こえ方へ戻す（序章の「帰れ。」）
/// ・ロードしても字幕・聞こえ方は戻らない
public class VoiceSubtitleEventAction : EventAction
{
    //=====================================================================
    // 型
    //=====================================================================

    /// <summary> 声が届くか（番号で保存されるので末尾にだけ足す） </summary>
    public enum Reach
    {
        [InspectorName("届かない（薄く・にじむ。音はこもったまま）")]
        Faint = 0,

        [InspectorName("届く（この間だけ音が澄み、字幕がはっきり）")]
        Clear = 1,

        [InspectorName("ふつう（聞こえ方は変えない）")]
        Normal = 2,
    }

    public enum Advance
    {
        [InspectorName("キーで送る（E・Space・Enter）")]
        Key = 0,

        [InspectorName("秒数で次へ")]
        Seconds = 1,
    }

    //=====================================================================
    // 変数
    //=====================================================================

    [SerializeField, Label("声が届くか")]
    [Tooltip("届かない：薄くにじんだ字幕（ほかの人の声・音）／届く：この字幕の間だけ音が澄んで、字幕がはっきり出る／ふつう：そのまま出す")]
    private Reach reach = Reach.Faint;

    [SerializeField, Label("会話データ")]
    [Tooltip("入れると、この会話の文を上から順に出す（下の「字幕の文」は使わない）")]
    private DialogueData dialogueData;

    [SerializeField, Label("字幕の文")]
    [Tooltip("会話データが空のときに出す文")]
    private string text;

    [SerializeField, Label("送り方")]
    [Tooltip("キーで送る：E・Space・Enter を押すまで待つ／秒数で次へ：下の秒数で次へ")]
    private Advance advance = Advance.Seconds;

    [SerializeField, Label("出しておく秒数", 0.0f)]
    [Tooltip("送り方が「秒数で次へ」のとき、1 つの文を出しておく秒数")]
    private float seconds = 2.5f;

    [SerializeField, Label("届かない字幕の濃さ", 0.05f, 1.0f)]
    [Tooltip("届かないときの字幕の濃さ（1＝はっきり）")]
    private float faintAlpha = 0.42f;

    [SerializeField, Label("音が澄むまでの秒数", 0.0f)]
    [Tooltip("届くとき：字幕を出す前に音が澄むまでの秒数（0＝一瞬で）")]
    private float clearSeconds = 0.12f;

    [SerializeField, Label("こもりに戻る秒数", 0.0f)]
    [Tooltip("届くとき：字幕が消えたあと、前の聞こえ方へ戻るまでの秒数")]
    private float backSeconds = 1.2f;

    private const float FadeTime = 0.4f;
    private const string KeyHint = "<b>E</b> / <b>Space</b> / <b>Enter</b>　次へ";

    public Reach VoiceReach => reach;

    /// <summary> 出す文がないか（シーンチェック用） </summary>
    public bool IsEmpty => (dialogueData == null || dialogueData.Lines.Length == 0) && string.IsNullOrWhiteSpace(text);

    //=====================================================================
    // アクション関数
    //=====================================================================

    public override void Execute(GameObject gameObject)
    {
        CinemaMode cinema = CinemaMode.Get();
        if(cinema == null) { return; }
        cinema.ShowMovieSubtitle(Decorate(FirstText()), FadeTime);
    }

    public override IEnumerator Run(GameObject gameObject)
    {
        CinemaMode cinema = CinemaMode.Get();
        if(cinema == null) { yield break; }

        float before = HearingFilter.Cutoff;
        if(reach == Reach.Clear)
        {
            HearingFilter.Set(HearingFilter.AudioClear, clearSeconds);
            if(clearSeconds > 0.0f) { yield return new WaitForSecondsRealtime(clearSeconds); }
        }

        try
        {
            if(dialogueData != null && dialogueData.Lines.Length > 0)
            {
                foreach(DialogueData.Line line in dialogueData.Lines)
                {
                    if(line == null) { continue; }
                    cinema.ShowMovieSubtitle(Decorate(line.text), FadeTime);
                    yield return Wait(cinema);
                }
            }
            else
            {
                cinema.ShowMovieSubtitle(Decorate(text), FadeTime);
                yield return Wait(cinema);
            }
        }
        finally
        {
            CinemaMode.CancelWait();
            if(cinema != null) { cinema.SetKeyHint(null); cinema.SetNextMark(false); }
        }

        if(cinema != null) { cinema.HideMovieSubtitle(FadeTime); }
        if(reach == Reach.Clear && before < HearingFilter.AudioClear - 1.0f)
        {
            yield return new WaitForSecondsRealtime(FadeTime);
            HearingFilter.Set(before, backSeconds);
        }
    }

    //=====================================================================
    // 補助
    //=====================================================================

    private string FirstText()
    {
        if(dialogueData != null && dialogueData.Lines.Length > 0 && dialogueData.Lines[0] != null) { return dialogueData.Lines[0].text; }
        return text;
    }

    /// <summary> 届かない声は、TextMeshPro の濃さと字の間で薄くにじませる（字幕の仕組みは変えない） </summary>
    private string Decorate(string body)
    {
        body = body ?? "";
        if(reach != Reach.Faint) { return body; }
        int a = Mathf.Clamp(Mathf.RoundToInt(faintAlpha * 255.0f), 0, 255);
        return "<alpha=#" + a.ToString("X2") + "><cspace=0.18em>" + body + "</cspace>";
    }

    private IEnumerator Wait(CinemaMode cinema)
    {
        if(advance == Advance.Key)
        {
            cinema.SetNextMark(true);
            cinema.SetKeyHint(KeyHint);
            yield return CinemaMode.WaitForAdvanceKey();
            if(cinema != null) { cinema.SetNextMark(false); }
            yield break;
        }
        float t = 0.0f;
        while(t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
    }
}
