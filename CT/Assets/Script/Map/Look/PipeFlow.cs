/*********************************************************************/
// * \file   PipeFlow.cs
// * \brief  管を伝う光：配管（つながるタイル）の道筋をたどって、始まりの場所から光が流れていく（音を光で見せる・道しるべ）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 管を伝う光（配管の Tilemap に付ける）
/// </summary>
///
/// ・この Tilemap に塗った配管（つながるタイルと、そのつながる相手）を、始まりの場所からたどって、光の帯が端まで流れていく
/// ・ノアは音が聞こえないので、機械の音・調律の音を「管を走る光」で見せる。光が次の部屋の方へ走るので道しるべにもなる
/// ・条件（空ならいつも）を満たしている間、決まった間隔でくり返す。イベントの部品「管に光を走らせる」で 1 回ずつ走らせることもできる
/// ・光の粒は再生中に作る（シーンには保存しない）
[AddComponentMenu("マップの見た目/管を伝う光")]
[DisallowMultipleComponent]
[RequireComponent(typeof(Tilemap))]
public class PipeFlow : MonoBehaviour
{
    //=====================================================================
    // 変数
    //=====================================================================

    [SerializeField, Label("始まりの場所")]
    [Tooltip("光が出る所（バルブ・機械のそばなど）。この位置に一番近い配管のマスから流れる。空ならこの物の位置")]
    private Transform startPoint;

    [SerializeField, Label("光の色")]
    private Color color = new Color(1.0f, 0.85f, 0.5f, 1.0f);

    [SerializeField, Label("明るさ", 0.0f, 2.0f)]
    private float intensity = 0.9f;

    [SerializeField, Label("流れる速さ（マス／秒）", 0.5f, 30.0f)]
    private float speed = 6.0f;

    [SerializeField, Label("光の帯の長さ（マス）", 0.5f, 10.0f)]
    private float length = 1.6f;

    [SerializeField, Label("くり返す間隔（秒）", 0.0f)]
    [Tooltip("条件を満たしている間、この間隔で流す。0 ならくり返さない（イベントの部品からだけ）")]
    private float interval = 3.0f;

    [SerializeField]
    [Tooltip("流す条件（すべて満たす間だけくり返す。空ならいつも）")]
    private List<GameCondition> conditions = new List<GameCondition>();

    [SerializeField, Label("光の大きさ（マス）", 0.3f, 3.0f)]
    private float glowSize = 1.1f;

    private const int MaxWaves = 8;
    private readonly float[] waveStart = new float[MaxWaves];
    private int waveCount;
    private float clock;
    private float repeatTimer;
    private float checkTimer;
    private bool conditionMet;
    private float maxDistance;

    private readonly List<SpriteRenderer> glows = new List<SpriteRenderer>();
    private readonly List<float> distances = new List<float>();
    private static Sprite glowSprite;

    /// <summary> 管のマスの数（確かめ用） </summary>
    public int CellCount => glows.Count;

    /// <summary> 今流れている光の数（確かめ用） </summary>
    public int ActiveWaves => waveCount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { glowSprite = null; }

    //=====================================================================
    // 実行中
    //=====================================================================

    private void Start()
    {
        BuildPath();
        repeatTimer = 0.5f;
    }

    /// <summary> 光を 1 回流す（イベントの部品から） </summary>
    public void Play()
    {
        if(waveCount >= MaxWaves) { return; }
        waveStart[waveCount++] = clock;
    }

    /// <summary> 1 回の光が端まで流れきる秒数 </summary>
    public float Duration => speed <= 0.0f ? 0.0f : (maxDistance + length) / speed;

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        clock += dt;

        checkTimer -= dt;
        if(checkTimer <= 0.0f) { checkTimer = 0.25f; conditionMet = GameCondition.AllMet(conditions); }
        if(interval > 0.0f && conditionMet)
        {
            repeatTimer -= dt;
            if(repeatTimer <= 0.0f) { repeatTimer = interval; Play(); }
        }

        // 流れきった光を消す（並びを詰める。確保なし）
        float life = Duration;
        int w = 0;
        for(int i = 0; i < waveCount; i++) { if(clock - waveStart[i] <= life) { waveStart[w++] = waveStart[i]; } }
        waveCount = w;

        for(int c = 0; c < glows.Count; c++)
        {
            float a = 0.0f;
            for(int i = 0; i < waveCount; i++)
            {
                float head = (clock - waveStart[i]) * speed;
                float d = head - distances[c];          // 帯の先から後ろへ
                if(d < 0.0f || d > length) { continue; }
                float k = 1.0f - d / length;             // 先が明るく、後ろへ消える
                if(k > a) { a = k; }
            }
            SpriteRenderer g = glows[c];
            bool on = a > 0.01f;
            if(g.enabled != on) { g.enabled = on; }
            if(on)
            {
                Color col = color;
                col.a = Mathf.Clamp01(a * intensity);
                g.color = col;
            }
        }
    }

    //=====================================================================
    // 道筋
    //=====================================================================

    private void BuildPath()
    {
        var tm = GetComponent<Tilemap>();
        var renderer = GetComponent<TilemapRenderer>();
        tm.CompressBounds();

        // 配管のマス（つながるタイルと、そのつながる相手）
        var cells = new HashSet<Vector3Int>();
        foreach(Vector3Int c in tm.cellBounds.allPositionsWithin)
        {
            TileBase t = tm.GetTile(c);
            if(t is ConnectTile) { cells.Add(c); }
        }
        if(cells.Count == 0) { return; }

        // 始まりに一番近いマスから、上下左右のつながりで距離を数える
        Vector3 start = startPoint != null ? startPoint.position : transform.position;
        Vector3Int first = default;
        float best = float.MaxValue;
        foreach(Vector3Int c in cells)
        {
            float d = (tm.GetCellCenterWorld(c) - start).sqrMagnitude;
            if(d < best) { best = d; first = c; }
        }
        var dist = new Dictionary<Vector3Int, int> { { first, 0 } };
        var queue = new Queue<Vector3Int>();
        queue.Enqueue(first);
        var dirs = new[] { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
        while(queue.Count > 0)
        {
            Vector3Int c = queue.Dequeue();
            foreach(Vector3Int d in dirs)
            {
                Vector3Int n = c + d;
                if(cells.Contains(n) && !dist.ContainsKey(n)) { dist[n] = dist[c] + 1; queue.Enqueue(n); }
            }
        }

        if(glowSprite == null) { glowSprite = MakeGlow(); }
        Material mat = Resources.Load<Material>("Presentation/Materials/Mat_Weather_Unlit");
        var root = new GameObject("管を伝う光（実行中）");
        root.transform.SetParent(transform, false);
        maxDistance = 0.0f;
        foreach(var kv in dist)
        {
            var go = new GameObject("光");
            go.transform.SetParent(root.transform, false);
            go.transform.position = tm.GetCellCenterWorld(kv.Key);
            go.transform.localScale = new Vector3(glowSize, glowSize, 1.0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = glowSprite;
            if(mat != null) { sr.sharedMaterial = mat; }
            sr.sortingOrder = (renderer != null ? renderer.sortingOrder : 5) + 1;
            sr.enabled = false;
            glows.Add(sr);
            distances.Add(kv.Value);
            if(kv.Value > maxDistance) { maxDistance = kv.Value; }
        }
    }

    /// <summary> ふちのぼけた丸い光（32px・1 マス） </summary>
    private static Sprite MakeGlow()
    {
        const int S = 32;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "管を伝う光（実行中）" };
        var px = new Color32[S * S];
        for(int y = 0; y < S; y++)
        {
            for(int x = 0; x < S; x++)
            {
                float dx = (x + 0.5f) / S - 0.5f, dy = (y + 0.5f) / S - 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) * 2.0f;
                float a = Mathf.Clamp01(1.0f - r);
                a = a * a;
                px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255.0f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), S);
    }
}
