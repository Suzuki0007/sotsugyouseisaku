/*********************************************************************/
// * \file   ForegroundDecor.cs
// * \brief  手前の飾り：画面の一番手前を横切る梁・管・鎖。カメラが動くと少し速くずれ（視差）、キャラが下に来ると薄くなる
// *
// * \author uh
/*********************************************************************/

using UnityEngine;

/// <summary>
/// 手前の飾り（梁・管・鎖など、カメラのすぐ前にある物）
/// </summary>
///
/// ・並び順 150（キャラ・壁の縁より手前）に描く。カメラが動くと、置いた位置から「ずれの強さ」だけ逆へずれて、手前にあるように見える
/// ・操作中のキャラがこの絵の下に入ると薄くなる（キャラが見えなくならない）
/// ・出入口・調べる物の上には置かない（マップの点検が知らせる）
/// ・Hierarchy 右クリック > マップの見た目 > 手前の飾り（選んだ絵を手前の飾りにする）か、小物の置き場の「手前の飾り」
[AddComponentMenu("マップの見た目/手前の飾り")]
[DisallowMultipleComponent]
public class ForegroundDecor : MonoBehaviour
{
    /// <summary> 手前の飾りの並び順 </summary>
    public const int SortingOrder = 150;

    [SerializeField, Label("ずれの強さ", 0.0f, 1.0f)]
    [Tooltip("カメラが 1 マス動くと、この分だけ逆へずれる（手前ほど大きい。0.15〜0.3 くらい）")]
    private float parallax = 0.2f;

    [SerializeField, Label("キャラが下にいるときの濃さ", 0.0f, 1.0f)]
    [Tooltip("操作中のキャラがこの絵に重なったときの不透明さ")]
    private float fadeAlpha = 0.35f;

    [SerializeField, Label("薄くなる速さ", 0.5f, 20.0f)]
    private float fadeSpeed = 6.0f;

    private Vector3 home;
    private SpriteRenderer[] renderers;
    private Color[] colors;
    private float alpha = 1.0f;
    private Camera cam;
    private Vector3 camHome;

    private void Start()
    {
        home = transform.position;
        renderers = GetComponentsInChildren<SpriteRenderer>();
        colors = new Color[renderers.Length];
        for(int i = 0; i < renderers.Length; i++) { colors[i] = renderers[i].color; }
        cam = Camera.main;
        // 置いた位置でちょうど見える：置いた所がカメラの真ん中に来たときにずれ 0
        camHome = home;
    }

    private void LateUpdate()
    {
        if(cam == null) { cam = Camera.main; if(cam == null) { return; } }
        Vector3 c = cam.transform.position;
        transform.position = new Vector3(home.x - (c.x - camHome.x) * parallax, home.y - (c.y - camHome.y) * parallax, home.z);

        // キャラが重なったら薄く
        bool over = false;
        PlayerSwitchManager psm = PlayerSwitchManager.Instance;
        GameObject player = psm != null ? psm.CurrentPlayer : null;
        if(player != null)
        {
            Vector2 p = player.transform.position;
            for(int i = 0; i < renderers.Length; i++)
            {
                if(renderers[i] == null) { continue; }
                Bounds b = renderers[i].bounds;
                b.Expand(new Vector3(1.2f, 2.4f, 0.0f));   // 大きさを足す（左右 0.6・上下 1.2 ずつ広がる。キャラの絵は位置の上下に約 0.6 出る）
                if(b.Contains(new Vector3(p.x, p.y, b.center.z))) { over = true; break; }
            }
        }
        float target = over ? fadeAlpha : 1.0f;
        if(!Mathf.Approximately(alpha, target))
        {
            alpha = Mathf.MoveTowards(alpha, target, fadeSpeed * Time.deltaTime);
            for(int i = 0; i < renderers.Length; i++)
            {
                if(renderers[i] == null) { continue; }
                Color col = colors[i];
                col.a *= alpha;
                renderers[i].color = col;
            }
        }
    }

    /// <summary> 確かめ用：今の濃さ </summary>
    public float Alpha => alpha;
}
