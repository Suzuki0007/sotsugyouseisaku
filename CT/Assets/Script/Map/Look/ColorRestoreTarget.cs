/*********************************************************************/
// * \file   ColorRestoreTarget.cs
// * \brief  色が戻る物：条件（フラグ・仕掛け）か「色の戻り具合」で、霜の付いた灰色 → 本当の色へゆっくり戻る
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 色が戻る物（調律すると真鍮色が戻る管・歯車など）
/// </summary>
///
/// ・付けた物と子の絵（SpriteRenderer）・Tilemap に、霜の色（冷たい灰色）をかけておき、戻る条件を満たすとゆっくり本当の色に戻す
/// ・戻るきっかけは「条件」（フラグ・仕掛けの状態など。空なら最初から戻っている）か「色の戻り具合」（演出の部品「色の戻り具合を変える」）
/// ・戻りきったら「戻ったら動き出す物」（蒸気・管を伝う光・明かりなど）を表示する
/// ・ロードしたときは、条件から今の状態ですぐ始める（戻る途中の動きはしない）
/// ・Add Component > マップの見た目 > 色が戻る物（部屋の飾りの親や、配管の Tilemap に付ける）
[AddComponentMenu("マップの見た目/色が戻る物")]
[DisallowMultipleComponent]
public class ColorRestoreTarget : MonoBehaviour
{
    /// <summary> 戻るきっかけ </summary>
    public enum Source
    {
        [InspectorName("条件（フラグ・仕掛け）")] Condition = 0,
        [InspectorName("色の戻り具合（演出）")] RestoreAmount = 1,
        [InspectorName("演出の数値（回数で少しずつ）")] Value = 2,
    }

    //=====================================================================
    // 変数
    //=====================================================================

    [SerializeField, Label("戻るきっかけ")]
    [Tooltip("条件＝下の条件をすべて満たすと戻る。色の戻り具合＝演出の「色の戻り具合」がしきい値を超えると戻る")]
    private Source source = Source.Condition;

    [SerializeField]
    [Tooltip("戻る条件（すべて満たすと戻る。空なら最初から戻っている）")]
    private List<GameCondition> conditions = new List<GameCondition>();

    [SerializeField, Label("戻り具合のしきい値", 0.0f, 1.0f)]
    [Tooltip("「色の戻り具合」がこの値以上で戻る")]
    private float threshold = 0.5f;

    [SerializeField, Label("演出の数値の名前")]
    [Tooltip("きっかけが「演出の数値」のとき：この名前の数値（手の動作の回数など）を「いっぱいの値」で割った割合だけ戻る＝こするたびに少しずつきれいになる")]
    private string valueName = "";

    [SerializeField, Label("いっぱいの値", 0.01f, 100.0f)]
    [Tooltip("演出の数値がこの値で戻りきる（手の動作の回数なら回数）")]
    private float valueMax = 1.0f;

    [SerializeField, Label("霜の色")]
    [Tooltip("戻る前にかける色（絵の色にかける。冷たい灰色にすると、真鍮がくすんだ鉄のように見える）")]
    private Color frozenColor = new Color(0.55f, 0.6f, 0.7f, 1.0f);

    [SerializeField, Label("戻る秒数", 0.0f)]
    [Tooltip("霜の色から本当の色に戻るまでの秒数")]
    private float seconds = 2.5f;

    [SerializeField, Label("戻ったら動き出す物")]
    [Tooltip("戻りきったら表示する物（蒸気・管を伝う光・明かりなど）。戻る前は非表示")]
    private GameObject[] startWhenRestored = new GameObject[0];

    private readonly List<SpriteRenderer> sprites = new List<SpriteRenderer>();
    private readonly List<Color> spriteColors = new List<Color>();
    private readonly List<Tilemap> tilemaps = new List<Tilemap>();
    private readonly List<Color> tilemapColors = new List<Color>();
    private float value;          // 0＝霜、1＝戻った
    private float checkTimer;
    private bool objectsOn;

    /// <summary> 今の戻り具合（0〜1。確かめ用） </summary>
    public float Value => value;

    //=====================================================================
    // 実行中
    //=====================================================================

    private void Awake()
    {
        // 子の絵の元の色を覚える（影を付けるの隠れた影は HideFlags が付いているので除く）
        foreach(SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if((sr.gameObject.hideFlags & HideFlags.DontSave) != 0) { continue; }
            sprites.Add(sr); spriteColors.Add(sr.color);
        }
        foreach(Tilemap tm in GetComponentsInChildren<Tilemap>(true)) { tilemaps.Add(tm); tilemapColors.Add(tm.color); }
    }

    private void Start()
    {
        goalValue = Goal();
        value = goalValue;
        ApplyColors();
        SetObjects(value >= 0.999f);
    }

    private float goalValue;

    /// <summary> 目標の戻り具合（条件・色の戻り具合は 0 か 1、演出の数値は割合） </summary>
    private float Goal()
    {
        if(source == Source.Value) { return string.IsNullOrEmpty(valueName) ? 0.0f : Mathf.Clamp01(PresentationValues.Get(valueName) / Mathf.Max(0.01f, valueMax)); }
        return Wanted() ? 1.0f : 0.0f;
    }

    private void LateUpdate()
    {
        checkTimer -= Time.deltaTime;
        if(checkTimer <= 0.0f) { checkTimer = 0.2f; goalValue = Goal(); }

        float goal = goalValue;
        if(!Mathf.Approximately(value, goal))
        {
            value = Mathf.MoveTowards(value, goal, seconds <= 0.0001f ? 1.0f : Time.deltaTime / seconds);
            ApplyColors();
        }
        bool on = value >= 0.999f;
        if(on != objectsOn) { SetObjects(on); }
    }

    private bool Wanted()
    {
        if(source == Source.RestoreAmount) { return PresentationDirector.RestoreAmount >= threshold; }
        return GameCondition.AllMet(conditions);
    }

    private void ApplyColors()
    {
        float t = value * value * (3.0f - 2.0f * value);
        for(int i = 0; i < sprites.Count; i++)
        {
            if(sprites[i] == null) { continue; }
            Color o = spriteColors[i];
            sprites[i].color = Color.Lerp(o * frozenColor, o, t);
        }
        for(int i = 0; i < tilemaps.Count; i++)
        {
            if(tilemaps[i] == null) { continue; }
            Color o = tilemapColors[i];
            tilemaps[i].color = Color.Lerp(o * frozenColor, o, t);
        }
    }

    private void SetObjects(bool on)
    {
        objectsOn = on;
        foreach(GameObject go in startWhenRestored) { if(go != null && go.activeSelf != on) { go.SetActive(on); } }
    }
}
