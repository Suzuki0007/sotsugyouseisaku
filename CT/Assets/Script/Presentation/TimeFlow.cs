/*********************************************************************/
// * \file   TimeFlow.cs
// * \brief  時間の流れ（自動）：一瞬止める（ヒットストップ）・スロー・音を消す／戻す。メニューで止めている間は触らない
// *
// * \author uh
/*********************************************************************/

using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 時間の流れ（自動。部品「時間の流れを変える」から使う）
/// </summary>
///
/// ・一瞬止める：衝撃の瞬間に、ゲームの時間を止めてから戻す（壁が壊れる・ショック）
/// ・スロー：ゲームの時間を遅くする（「元の速さ」で戻す）
/// ・音を消す・戻す：全部の音を、その秒数でしぼる・戻す（大きなできごとの直後の静けさ）
/// ・メニュー・アイテム画面がゲームを止めている間は、時間の速さに触らない（閉じたあとに続ける）
/// ・シーンを移ると、時間の速さも音も元に戻る（ロードしたときは何もしない）
public class TimeFlow : MonoBehaviour
{
    private static TimeFlow instance;

    private float scale = 1.0f;          // ほしい速さ
    private float written = 1.0f;        // 最後に書いた速さ（ほかが変えたら触らない）
    private float hitStopLeft;           // 一瞬止める残り（ゲームの時間に関係なく進む）
    private float slowTo = 1.0f, slowFrom = 1.0f, slowTime, slowDur;
    private float volFrom = 1.0f, volTo = 1.0f, volTime, volDur;
    private bool own;                    // 時間の速さを今こちらが持っているか

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
    }

    /// <summary> 今の速さ（確かめ用） </summary>
    public static float Scale => instance != null ? instance.scale : 1.0f;

    /// <summary> 今の音の大きさ（確かめ用） </summary>
    public static float Volume => AudioListener.volume;

    private static TimeFlow Get()
    {
        if(instance == null)
        {
            var go = new GameObject("時間の流れ（自動）");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<TimeFlow>();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        return instance;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if(mode != LoadSceneMode.Single || instance == null) { return; }
        instance.ResetAll();
    }

    //=====================================================================
    // 公開
    //=====================================================================

    /// <summary> 一瞬止める（秒） </summary>
    public static void HitStop(float seconds)
    {
        TimeFlow t = Get();
        t.hitStopLeft = Mathf.Max(t.hitStopLeft, seconds);
        t.WriteScale(0.0f);
    }

    /// <summary> 速さを変える（1＝元の速さ）。seconds で少しずつ </summary>
    public static void SetSpeed(float value, float seconds)
    {
        TimeFlow t = Get();
        t.slowFrom = t.scale;
        t.slowTo = Mathf.Clamp(value, 0.05f, 1.0f);
        t.slowTime = 0.0f;
        t.slowDur = Mathf.Max(0.0f, seconds);
        if(t.slowDur <= 0.0f) { t.scale = t.slowTo; }
    }

    /// <summary> 音の大きさを変える（0＝消す・1＝戻す） </summary>
    public static void SetVolume(float value, float seconds)
    {
        TimeFlow t = Get();
        t.volFrom = AudioListener.volume;
        t.volTo = Mathf.Clamp01(value);
        t.volTime = 0.0f;
        t.volDur = Mathf.Max(0.0f, seconds);
        if(t.volDur <= 0.0f) { AudioListener.volume = t.volTo; }
    }

    //=====================================================================
    // 毎フレーム
    //=====================================================================

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if(volDur > 0.0f && volTime < volDur)
        {
            volTime += dt;
            AudioListener.volume = Mathf.Lerp(volFrom, volTo, Mathf.Clamp01(volTime / volDur));
        }

        if(slowDur > 0.0f && slowTime < slowDur)
        {
            slowTime += dt;
            scale = Mathf.Lerp(slowFrom, slowTo, Mathf.SmoothStep(0.0f, 1.0f, slowTime / slowDur));
        }
        else { scale = slowTo; }

        // メニューなどがゲームを止めている（こちらが書いていない値になっている）間は触らない
        if(own && !Mathf.Approximately(Time.timeScale, written)) { return; }

        if(hitStopLeft > 0.0f)
        {
            hitStopLeft -= dt;
            if(hitStopLeft > 0.0f) { WriteScale(0.0f); return; }
        }
        WriteScale(scale);
    }

    private void WriteScale(float value)
    {
        if(!own && Mathf.Approximately(value, 1.0f)) { return; }   // 何もしていないときは触らない
        if(own && !Mathf.Approximately(Time.timeScale, written)) { return; }
        Time.timeScale = value;
        written = value;
        own = !Mathf.Approximately(value, 1.0f);
    }

    private void ResetAll()
    {
        hitStopLeft = 0.0f;
        scale = 1.0f; slowFrom = 1.0f; slowTo = 1.0f; slowDur = 0.0f;
        if(own && Mathf.Approximately(Time.timeScale, written)) { Time.timeScale = 1.0f; }
        own = false; written = 1.0f;
        volDur = 0.0f;
        AudioListener.volume = 1.0f;
    }

    private void OnDestroy()
    {
        if(instance == this) { ResetAll(); instance = null; SceneManager.sceneLoaded -= OnSceneLoaded; }
    }
}
