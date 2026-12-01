/*********************************************************************/
// * \file   PulseFx.cs
// * \brief  小さな揺れの見せ方の土台：水面の輪（広がって消える）と、物の小さな震え。音の見える揺れ・揺れで知らせる が使う
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 小さな揺れの見せ方（水面の輪・物の震え）。シーンごとに自動で作る（置かなくてよい）
/// </summary>
///
/// ・輪：その場で広がって薄くなって消える輪（水たまりの波紋・床のちりの輪）。Light 2D の波紋より軽い（絵 1 枚）
/// ・震え：物を小さく揺らして元の位置に戻す（水差し・吊りランタン・床のかけら）。同じ物を重ねて震わせると強い方
public class PulseFx : MonoBehaviour
{
    private struct Ring
    {
        public SpriteRenderer sr;
        public float start;
        public float seconds;
        public float radius;
        public Color color;
    }

    private struct Shake
    {
        public Transform t;
        public Vector3 basePos;
        public float start;
        public float seconds;
        public float strength;
        public float freq;
        public float seed;
    }

    private static PulseFx instance;
    private static Sprite ringSprite;

    private readonly List<Ring> rings = new List<Ring>();
    private readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
    private readonly List<Shake> shakes = new List<Shake>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        RingsSpawned = 0;
        // 輪の絵は再生をまたいで使い回す（DontSave）
    }

    private static PulseFx Get()
    {
        if(instance != null) { return instance; }
        instance = new GameObject("小さな揺れ（自動）").AddComponent<PulseFx>();
        return instance;
    }

    private void OnDestroy()
    {
        if(instance == this) { instance = null; }
        // 震えの途中でシーンが消えたときは何もしない（物ごと消える）
    }

    //=====================================================================
    // 公開
    //=====================================================================

    /// <summary> その場に輪を出す（広がって消える）。radius＝広がりきった半径（マス） </summary>
    public static void RingAt(Vector3 position, float radius, float seconds, Color color, int sortingOrder)
    {
        if(!Application.isPlaying) { return; }
        PulseFx fx = Get();
        SpriteRenderer sr = fx.TakeRenderer();
        sr.transform.position = new Vector3(position.x, position.y, 0.0f);
        sr.transform.localScale = Vector3.zero;
        sr.sortingOrder = sortingOrder;
        sr.color = color;
        sr.gameObject.SetActive(true);
        fx.rings.Add(new Ring { sr = sr, start = Time.time, seconds = Mathf.Max(0.05f, seconds), radius = radius, color = color });
    }

    /// <summary> 物を小さく震わせる（終わると元の位置へ戻す）。strength＝マス、freq＝1 秒の回数 </summary>
    public static void ShakeObject(Transform t, float strength, float seconds, float freq)
    {
        if(!Application.isPlaying || t == null) { return; }
        PulseFx fx = Get();
        // 震えている途中なら、元の位置はそのままで強い方・長い方に
        for(int i = 0; i < fx.shakes.Count; i++)
        {
            if(fx.shakes[i].t != t) { continue; }
            Shake s = fx.shakes[i];
            float left = s.start + s.seconds - Time.time;
            s.start = Time.time;
            s.seconds = Mathf.Max(left, seconds);
            s.strength = Mathf.Max(s.strength, strength);
            s.freq = freq;
            fx.shakes[i] = s;
            return;
        }
        fx.shakes.Add(new Shake { t = t, basePos = t.localPosition, start = Time.time, seconds = Mathf.Max(0.05f, seconds), strength = strength, freq = freq, seed = t.position.x * 1.7f + t.position.y * 0.9f });
    }

    /// <summary> 今震えている物の数（確かめ用） </summary>
    public static int ShakingCount => instance != null ? instance.shakes.Count : 0;

    /// <summary> 今出ている輪の数（確かめ用） </summary>
    public static int RingCount => instance != null ? instance.rings.Count : 0;

    /// <summary> これまでに出した輪の数（確かめ用。再生ごとに 0） </summary>
    public static int RingsSpawned { get; private set; }

    //=====================================================================
    // 実行中
    //=====================================================================

    private SpriteRenderer TakeRenderer()
    {
        RingsSpawned++;
        for(int i = 0; i < pool.Count; i++) { if(!pool[i].gameObject.activeSelf) { return pool[i]; } }
        var go = new GameObject("輪");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = RingSprite();
        pool.Add(sr);
        return sr;
    }

    private void LateUpdate()
    {
        float now = Time.time;
        for(int i = rings.Count - 1; i >= 0; i--)
        {
            Ring r = rings[i];
            if(r.sr == null) { rings.RemoveAt(i); continue; }
            float t = (now - r.start) / r.seconds;
            if(t >= 1.0f) { r.sr.gameObject.SetActive(false); rings.RemoveAt(i); continue; }
            float e = 1.0f - (1.0f - t) * (1.0f - t);   // はじめ速く、だんだんゆっくり
            float d = r.radius * 2.0f * e;
            r.sr.transform.localScale = new Vector3(d, d * 0.5f, 1.0f);   // 床の上なので横長（斜め上から見ている）
            Color c = r.color; c.a = r.color.a * (1.0f - t);
            r.sr.color = c;
        }
        for(int i = shakes.Count - 1; i >= 0; i--)
        {
            Shake s = shakes[i];
            if(s.t == null) { shakes.RemoveAt(i); continue; }
            float t = (now - s.start) / s.seconds;
            if(t >= 1.0f) { s.t.localPosition = s.basePos; shakes.RemoveAt(i); continue; }
            float amp = s.strength * (1.0f - t);
            float x = Mathf.Sin((now * s.freq + s.seed) * Mathf.PI * 2.0f) * amp;
            float y = Mathf.Sin((now * s.freq * 1.37f + s.seed * 2.0f) * Mathf.PI * 2.0f) * amp * 0.4f;
            s.t.localPosition = s.basePos + new Vector3(x, y, 0.0f);
        }
    }

    /// <summary> 輪の絵（64×64 の細い輪。1 マス。実行中に 1 回だけ作る） </summary>
    private static Sprite RingSprite()
    {
        if(ringSprite != null && ringSprite.texture != null) { return ringSprite; }
        const int N = 64;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        var px = new Color32[N * N];
        float c = (N - 1) * 0.5f;
        for(int y = 0; y < N; y++)
        {
            for(int x = 0; x < N; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = Mathf.Clamp01(1.0f - Mathf.Abs(d - 0.9f) / 0.08f);
                px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        ringSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
        ringSprite.hideFlags = HideFlags.DontSave;
        return ringSprite;
    }
}
