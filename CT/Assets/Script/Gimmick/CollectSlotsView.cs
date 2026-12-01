/*********************************************************************/
// * \file   CollectSlotsView.cs
// * \brief  集める物の枠：画面の下に、集める物の数だけ空いた枠を出し、拾うと埋まる（文字は出さない）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 集める物の枠（足りない部品を 3 つ探す、など。文字の説明の代わりに枠で見せる）
/// </summary>
///
/// ・「埋まる条件」のフラグ 1 つにつき枠 1 つ。フラグが立つと枠に絵がふわっと入る
/// ・「出す条件」（フラグ）を満たしている間だけ、画面の下の真ん中に出す（例：音楽生物を調べて「足りない」と分かったあと）
/// ・全部埋まると、少し見せてから消える。ロードしても、フラグから今の状態で出る
/// ・Add Component > 仕掛け > 集める物の枠
[AddComponentMenu("仕掛け/集める物の枠")]
public class CollectSlotsView : MonoBehaviour
{
    [SerializeField]
    [Tooltip("枠ごとの「埋まる」フラグ（拾ったら立てるフラグ）。数だけ枠が出る")]
    private List<GameFlag> slots = new List<GameFlag>();

    [SerializeField]
    [Tooltip("枠に入る絵（枠ごと。足りなければ最後の絵を使う）")]
    private List<Sprite> icons = new List<Sprite>();

    [SerializeField, Label("出す条件（フラグ）")]
    [Tooltip("このフラグが立っている間だけ出す（空ならいつも出す）")]
    private GameFlag showFlag;

    [SerializeField, Label("全部埋まったら消す")]
    private bool hideWhenFull = true;

    [SerializeField, Label("枠の大きさ（画面の高さに対する割合）", 0.03f, 0.2f)]
    private float slotSize = 0.075f;

    [SerializeField, Label("下からの高さ（割合）", 0.0f, 0.5f)]
    private float bottom = 0.06f;

    private Canvas canvas;
    private RectTransform rowRect;
    private CanvasGroup group;
    private readonly List<Image> frames = new List<Image>();
    private readonly List<Image> fills = new List<Image>();
    private readonly List<float> fillAlpha = new List<float>();
    private float fullTimer;
    private float checkTimer;
    private bool[] filled;
    private static Sprite frameSprite;

    /// <summary> 埋まった数（確かめ用） </summary>
    public int FilledCount { get; private set; }

    /// <summary> 画面に出ているか（確かめ用） </summary>
    public bool IsShown => group != null && group.alpha > 0.5f;

    private void Start()
    {
        Build();
        filled = new bool[slots.Count];
        for(int i = 0; i < slots.Count; i++) { filled[i] = slots[i] != null && GameFlags.Get(slots[i]); fillAlpha[i] = filled[i] ? 1.0f : 0.0f; }
        FilledCount = CountFilled();
        // すでに全部埋まっているなら最初から出さない
        if(hideWhenFull && FilledCount >= slots.Count && slots.Count > 0) { fullTimer = 99.0f; }
        group.alpha = 0.0f;
    }

    private void OnDestroy()
    {
        if(canvas != null) { Destroy(canvas.gameObject); }
    }

    private void Update()
    {
        if(group == null) { return; }
        checkTimer -= Time.unscaledDeltaTime;
        if(checkTimer <= 0.0f)
        {
            checkTimer = 0.15f;
            for(int i = 0; i < slots.Count; i++) { filled[i] = slots[i] != null && GameFlags.Get(slots[i]); }
            FilledCount = CountFilled();
        }
        bool full = slots.Count > 0 && FilledCount >= slots.Count;
        if(full) { fullTimer += Time.unscaledDeltaTime; } else { fullTimer = 0.0f; }

        bool want = (showFlag == null || GameFlags.Get(showFlag)) && !(hideWhenFull && fullTimer > 1.6f) && !DialogueManager.IsBusy;
        group.alpha = Mathf.MoveTowards(group.alpha, want ? 1.0f : 0.0f, Time.unscaledDeltaTime * 2.5f);
        for(int i = 0; i < fills.Count; i++)
        {
            fillAlpha[i] = Mathf.MoveTowards(fillAlpha[i], filled[i] ? 1.0f : 0.0f, Time.unscaledDeltaTime * 1.8f);
            Color c = fills[i].color; c.a = fillAlpha[i]; fills[i].color = c;
            Color f = frames[i].color; f.a = 0.55f + 0.45f * fillAlpha[i]; frames[i].color = f;
        }
        // 並べ直すのは画面（カメラの範囲）が変わったときだけ（毎フレームだと UI の作り直しが起きる）
        Camera cam = Camera.main;
        Rect pr = cam != null ? cam.pixelRect : new Rect(0, 0, Screen.width, Screen.height);
        if(pr != laidOutRect) { Layout(); }
    }

    private Rect laidOutRect;

    private int CountFilled()
    {
        int n = 0;
        for(int i = 0; i < filled.Length; i++) { if(filled[i]) { n++; } }
        return n;
    }

    private void Build()
    {
        var go = new GameObject("集める物の枠（画面）");
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        group = go.AddComponent<CanvasGroup>();
        group.interactable = false; group.blocksRaycasts = false;
        var row = new GameObject("並び");
        row.transform.SetParent(go.transform, false);
        rowRect = row.AddComponent<RectTransform>();
        for(int i = 0; i < slots.Count; i++)
        {
            var fr = new GameObject("枠" + (i + 1)).AddComponent<Image>();
            fr.transform.SetParent(row.transform, false);
            fr.sprite = FrameSprite(); fr.type = Image.Type.Sliced; fr.color = new Color(0.97f, 0.95f, 0.9f, 0.55f);
            var fi = new GameObject("中身").AddComponent<Image>();
            fi.transform.SetParent(fr.transform, false);
            Sprite icon = icons.Count == 0 ? null : icons[Mathf.Min(i, icons.Count - 1)];
            fi.sprite = icon; fi.preserveAspect = true; fi.color = new Color(1.0f, 1.0f, 1.0f, 0.0f);
            if(icon == null) { fi.color = new Color(0.97f, 0.9f, 0.7f, 0.0f); }
            frames.Add(fr); fills.Add(fi); fillAlpha.Add(0.0f);
        }
        Layout();
    }

    /// <summary> マップの範囲（4:3）の下の真ん中に並べる </summary>
    private void Layout()
    {
        Camera cam = Camera.main;
        Rect r = cam != null ? cam.pixelRect : new Rect(0, 0, Screen.width, Screen.height);
        laidOutRect = r;
        float s = r.height * slotSize;
        float gap = s * 0.35f;
        float total = slots.Count * s + (slots.Count - 1) * gap;
        rowRect.anchorMin = rowRect.anchorMax = Vector2.zero;
        rowRect.pivot = new Vector2(0.5f, 0.0f);
        rowRect.anchoredPosition = new Vector2(r.x + r.width * 0.5f, r.y + r.height * bottom);
        rowRect.sizeDelta = new Vector2(total, s);
        for(int i = 0; i < frames.Count; i++)
        {
            RectTransform fr = frames[i].rectTransform;
            fr.anchorMin = fr.anchorMax = new Vector2(0.0f, 0.5f);
            fr.pivot = new Vector2(0.0f, 0.5f);
            fr.sizeDelta = new Vector2(s, s);
            fr.anchoredPosition = new Vector2(i * (s + gap), 0.0f);
            RectTransform fi = fills[i].rectTransform;
            fi.anchorMin = Vector2.zero; fi.anchorMax = Vector2.one; fi.offsetMin = new Vector2(s * 0.15f, s * 0.15f); fi.offsetMax = new Vector2(-s * 0.15f, -s * 0.15f);
        }
    }

    /// <summary> 細い角の丸い枠の絵（実行中に 1 回だけ作る） </summary>
    private static Sprite FrameSprite()
    {
        if(frameSprite != null && frameSprite.texture != null) { return frameSprite; }
        const int N = 32;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
        var px = new Color32[N * N];
        for(int y = 0; y < N; y++)
        {
            for(int x = 0; x < N; x++)
            {
                int dx = Mathf.Min(x, N - 1 - x), dy = Mathf.Min(y, N - 1 - y);
                bool corner = dx < 4 && dy < 4 && (4 - dx) * (4 - dx) + (4 - dy) * (4 - dy) > 16;
                bool edge = (dx < 2 || dy < 2) && !corner;
                px[y * N + x] = edge ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, dx < 2 || dy < 2 ? (byte)0 : (byte)70);
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        frameSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(6, 6, 6, 6));
        frameSprite.hideFlags = HideFlags.DontSave;
        return frameSprite;
    }

#if UNITY_EDITOR
    public void EditorSet(List<GameFlag> s, List<Sprite> i, GameFlag show) { slots = s; icons = i; showFlag = show; }
#endif
}
