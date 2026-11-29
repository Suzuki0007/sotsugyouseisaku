/*********************************************************************/
// * \file   BgmEffectProfile.cs
// * \brief  進行度ごとのBGMエフェクト設定
// *
// * \author
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 進行度 (0〜1) ごとのエフェクト設定をまとめたアセット
/// キーとキーの間の進行度では、前後のキーの設定を補間する
///
/// 作り方 : Projectウィンドウで右クリック → Create → Audio → BGM Effect Profile
/// </summary>
[CreateAssetMenu(menuName = "Audio/BGM Effect Profile", fileName = "BgmEffectProfile")]
public class BgmEffectProfile : ScriptableObject
{
    //=====================================================================
    // 型
    //=====================================================================

    [System.Serializable]
    public class Key
    {
        [Tooltip("メモ用の名前 (例: 序盤)")]
        public string label;

        [Range(0.0f, 1.0f), Tooltip("この設定になる進行度")]
        public float progress;

        public BgmEffectSettings settings = new BgmEffectSettings();
    }

    //=====================================================================
    // 変数
    //=====================================================================

    /// <summary> 何の値でキーを選ぶか（番号で保存されるので末尾に足す） </summary>
    public enum Source
    {
        [InspectorName("ゲームの進行度（BgmProgress）")] Progress = 0,
        [InspectorName("色の戻り具合（調律した分。シーンごとにセーブ）")] ColorRestore = 1,
    }

    [SerializeField, Label("何で変えるか")]
    [Tooltip("ゲームの進行度：BgmProgress の値（セーブされない）。色の戻り具合：部品「色の戻り具合を変える」の値（調律するほど 1 に近づく。シーンごとにセーブされる）")]
    private Source source = Source.Progress;

    [SerializeField, Tooltip("進行度ごとの設定 (並び順は自由)")]
    private List<Key> keys = new List<Key>();

    /// <summary> 今の値（何で変えるか に合わせて 0〜1） </summary>
    public float CurrentValue => source == Source.ColorRestore ? PresentationDirector.RestoreAmount : BgmProgress.Value;

    public Source ValueSource => source;

    //=====================================================================
    // 関数
    //=====================================================================

    /// <summary>
    /// 進行度に応じたエフェクトを求めて result に書き込む
    /// </summary>
    public void Evaluate(float progress, BgmEffectSettings result)
    {
        Key lower = null;// progress 以下で最も大きいキー
        Key upper = null;// progress 以上で最も小さいキー

        foreach(Key key in keys)
        {
            if(key == null || key.settings == null) { continue; }

            if(key.progress <= progress && (lower == null || key.progress > lower.progress)) { lower = key; }
            if(key.progress >= progress && (upper == null || key.progress < upper.progress)) { upper = key; }
        }

        if(lower == null && upper == null) { result.ResetToClean(); return; }
        if(lower == null) { result.CopyFrom(upper.settings); return; }
        if(upper == null || upper == lower) { result.CopyFrom(lower.settings); return; }

        float t = Mathf.InverseLerp(lower.progress, upper.progress, progress);
        BgmEffectSettings.Lerp(lower.settings, upper.settings, t, result);
    }
}
