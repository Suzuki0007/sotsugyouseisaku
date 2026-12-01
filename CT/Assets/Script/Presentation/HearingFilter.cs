/*********************************************************************/
// * \file   HearingFilter.cs
// * \brief  聞こえ方：全体の音を「こもる ⇔ 澄む」へなめらかに変える（耳の位置〔AudioListener〕の Lowpass）。ノアの耳で聞く場面に
// *
// * \author uh
/*********************************************************************/

using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 聞こえ方（全体の音のこもり具合）。部品「聞こえ方を変える」から使う
/// </summary>
///
/// ・AudioListener（ふつうはカメラ）に Lowpass を付けて、高い音を削る＝水の中・壁越しのような音
/// ・セーブはしない。シーンを移ると「澄む」に戻る
/// ・時間は止まっていても進む（メニュー中もなめらかに）
public static class HearingFilter
{
    private static AudioLowPassFilter filter;
    private static float current = AudioClear;
    private static float target = AudioClear;
    private static float speed;
    private static Runner runner;

    /// <summary> 澄んだ音（Lowpass なし） </summary>
    public const float AudioClear = 22000.0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        filter = null; runner = null;
        current = AudioClear; target = AudioClear; speed = 0.0f;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene s, LoadSceneMode mode)
    {
        if(mode != LoadSceneMode.Single) { return; }
        current = AudioClear; target = AudioClear; speed = 0.0f;
        filter = null; runner = null;
    }

    /// <summary> 今のこもり具合（Hz。22000＝澄む。確かめ用） </summary>
    public static float Cutoff => current;

    /// <summary> こもり具合を変える（cutoff Hz。小さいほどこもる。800＝壁越し・2500＝少しこもる）。seconds でなめらかに </summary>
    public static void Set(float cutoff, float seconds)
    {
        target = Mathf.Clamp(cutoff, 200.0f, AudioClear);
        if(!Application.isPlaying) { return; }
        EnsureRunner();
        speed = seconds <= 0.0f ? float.MaxValue : Mathf.Abs(Mathf.Log(target) - Mathf.Log(current)) / seconds;
        if(seconds <= 0.0f) { current = target; Apply(); }
    }

    private static void EnsureRunner()
    {
        if(runner != null) { return; }
        runner = new GameObject("聞こえ方（自動）").AddComponent<Runner>();
    }

    private static void Apply()
    {
        if(filter == null)
        {
            AudioListener l = Object.FindAnyObjectByType<AudioListener>();
            if(l == null) { return; }
            filter = l.GetComponent<AudioLowPassFilter>();
            if(filter == null) { filter = l.gameObject.AddComponent<AudioLowPassFilter>(); }
        }
        filter.enabled = current < AudioClear - 1.0f;
        filter.cutoffFrequency = current;
        filter.lowpassResonanceQ = 1.0f;
    }

    private class Runner : MonoBehaviour
    {
        private void Update()
        {
            if(Mathf.Approximately(current, target)) { return; }
            // 周波数は耳の感じに合わせて対数で寄せる
            float lc = Mathf.Log(current), lt = Mathf.Log(target);
            lc = Mathf.MoveTowards(lc, lt, speed * Time.unscaledDeltaTime);
            current = Mathf.Exp(lc);
            if(Mathf.Abs(current - target) < 1.0f) { current = target; }
            Apply();
        }
    }
}
