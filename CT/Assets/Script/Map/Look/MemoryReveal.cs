/*********************************************************************/
// * \file   MemoryReveal.cs
// * \brief  足元から現れる物：回想の道・記憶の部屋で、操作中のキャラが近づいた所から床や物が浮かび上がる（離れると薄れる、も選べる）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 足元から現れる物（回想の道・記憶の中の部屋）
/// </summary>
///
/// ・付けた物の子の絵（SpriteRenderer）を、操作中のキャラが「現れる距離」まで近づくと、ゆっくり浮かび上がらせる（初めは見えない）
/// ・子の Tilemap は、マスごとに近づいた所から現れる（回想の道の床）
/// ・「離れると薄れる」をオンにすると、通り過ぎた所はまた薄れていく（記憶が手からこぼれる。はかなさ）
/// ・セーブはしない（入るたびに、白い空間から道が現れ直す）
/// ・Add Component > マップの見た目 > 足元から現れる物
[AddComponentMenu("マップの見た目/足元から現れる物")]
[DisallowMultipleComponent]
public class MemoryReveal : MonoBehaviour
{
    [SerializeField, Label("現れる距離（マス）", 0.5f, 20.0f)]
    [Tooltip("キャラからこの距離の中に入った物が現れる")]
    private float radius = 3.0f;

    [SerializeField, Label("ぼかしの幅（マス）", 0.1f, 10.0f)]
    [Tooltip("現れる距離の外側、この幅で少しずつ薄くなる")]
    private float feather = 1.5f;

    [SerializeField, Label("現れる秒数", 0.0f, 10.0f)]
    private float fadeIn = 1.2f;

    [SerializeField, Label("離れると薄れる")]
    [Tooltip("オン：キャラが離れると、また薄れていく（下の「残る濃さ」まで）。オフ：一度現れたら残る")]
    private bool fadeWhenLeft = false;

    [SerializeField, Label("残る濃さ", 0.0f, 1.0f)]
    [Tooltip("離れると薄れるときの、いちばん薄い濃さ（0 で消える）")]
    private float leftAlpha = 0.25f;

    [SerializeField, Label("薄れる秒数", 0.0f, 20.0f)]
    private float fadeOut = 4.0f;

    private readonly List<SpriteRenderer> sprites = new List<SpriteRenderer>();
    private readonly List<float> spriteAlpha = new List<float>();
    private readonly List<float> spriteValue = new List<float>();
    private readonly List<Tilemap> tilemaps = new List<Tilemap>();
    private readonly List<Vector3Int[]> tileCells = new List<Vector3Int[]>();
    private readonly List<float[]> tileValue = new List<float[]>();
    private readonly List<Color> tileColor = new List<Color>();

    /// <summary> 現れている割合（全部の平均。確かめ用） </summary>
    public float Revealed { get; private set; }

    private void Awake()
    {
        foreach(SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if((sr.gameObject.hideFlags & HideFlags.DontSave) != 0) { continue; }
            sprites.Add(sr); spriteAlpha.Add(sr.color.a); spriteValue.Add(0.0f);
            Color c = sr.color; c.a = 0.0f; sr.color = c;
        }
        foreach(Tilemap tm in GetComponentsInChildren<Tilemap>(true))
        {
            var cells = new List<Vector3Int>();
            foreach(Vector3Int p in tm.cellBounds.allPositionsWithin) { if(tm.HasTile(p)) { cells.Add(p); } }
            Vector3Int[] arr = cells.ToArray();
            tilemaps.Add(tm); tileCells.Add(arr); tileValue.Add(new float[arr.Length]); tileColor.Add(tm.color);
            foreach(Vector3Int p in arr)
            {
                tm.SetTileFlags(p, TileFlags.None);
                tm.SetColor(p, new Color(1.0f, 1.0f, 1.0f, 0.0f));
            }
        }
    }

    private void LateUpdate()
    {
        PlayerSwitchManager psm = PlayerSwitchManager.Instance;
        GameObject player = psm != null ? psm.CurrentPlayer : null;
        if(player == null) { return; }
        Vector2 p = player.transform.position;
        float dt = Time.deltaTime;
        float sum = 0.0f;
        int count = 0;

        for(int i = 0; i < sprites.Count; i++)
        {
            SpriteRenderer sr = sprites[i];
            if(sr == null) { continue; }
            float v = Step(spriteValue[i], Target(Vector2.Distance(p, sr.bounds.center)), dt);
            if(!Mathf.Approximately(v, spriteValue[i]))
            {
                spriteValue[i] = v;
                Color c = sr.color; c.a = spriteAlpha[i] * Ease(v); sr.color = c;
            }
            sum += v; count++;
        }

        for(int k = 0; k < tilemaps.Count; k++)
        {
            Tilemap tm = tilemaps[k];
            if(tm == null) { continue; }
            Vector3Int[] cells = tileCells[k];
            float[] vals = tileValue[k];
            Color baseColor = tileColor[k];
            for(int i = 0; i < cells.Length; i++)
            {
                Vector2 c = tm.GetCellCenterWorld(cells[i]);
                float v = Step(vals[i], Target(Vector2.Distance(p, c)), dt);
                if(!Mathf.Approximately(v, vals[i]))
                {
                    vals[i] = v;
                    tm.SetColor(cells[i], new Color(1.0f, 1.0f, 1.0f, Ease(v) * baseColor.a));
                }
                sum += v; count++;
            }
        }
        Revealed = count > 0 ? sum / count : 0.0f;
    }

    private float Target(float distance)
    {
        if(distance <= radius) { return 1.0f; }
        return Mathf.Clamp01(1.0f - (distance - radius) / Mathf.Max(0.01f, feather));
    }

    private float Step(float value, float near, float dt)
    {
        if(near > value) { return Mathf.MoveTowards(value, near, fadeIn <= 0.0001f ? 1.0f : dt / fadeIn); }
        if(!fadeWhenLeft) { return value; }
        float floor = Mathf.Max(near, leftAlpha);
        return value > floor ? Mathf.MoveTowards(value, floor, fadeOut <= 0.0001f ? 1.0f : dt / fadeOut) : value;
    }

    private static float Ease(float v) => v * v * (3.0f - 2.0f * v);

#if UNITY_EDITOR
    public void EditorSet(float r, float f, float inSec, bool left, float leftA, float outSec)
    {
        radius = r; feather = f; fadeIn = inSec; fadeWhenLeft = left; leftAlpha = leftA; fadeOut = outSec;
    }
#endif
}
