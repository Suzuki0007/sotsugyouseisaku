/*********************************************************************/
// * \file   SteamVent.cs
// * \brief  蒸気：管の継ぎ目・バルブから、ときどき白い蒸気が噴いて消える（Particle System を決まった間隔で噴かせる）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 蒸気（ときどき噴く）
/// </summary>
///
/// ・間隔（ばらつきつき）ごとに、蒸気の粒をまとめて噴かせる。粒は上へ上がりながら広がって消える
/// ・条件（空ならいつも）を満たしている間だけ噴く（色が戻る物の「戻ったら動き出す物」に入れてもよい）
/// ・明かりを受ける（暗い部屋では暗く、ランプのそばでは明るい）
/// ・Hierarchy 右クリック > マップの見た目 > 蒸気（ときどき噴く）
[AddComponentMenu("マップの見た目/蒸気")]
[DisallowMultipleComponent]
[RequireComponent(typeof(ParticleSystem))]
public class SteamVent : MonoBehaviour
{
    [SerializeField, Label("噴く間隔（秒）", 0.2f, 30.0f)]
    private float interval = 3.0f;

    [SerializeField, Label("間隔のばらつき（秒）", 0.0f, 10.0f)]
    private float jitter = 1.5f;

    [SerializeField, Label("1 回の粒の数", 1, 60)]
    private int burst = 14;

    [SerializeField]
    [Tooltip("噴く条件（すべて満たす間だけ。空ならいつも）")]
    private List<GameCondition> conditions = new List<GameCondition>();

    private ParticleSystem ps;
    private float timer;
    private float checkTimer;
    private bool ok = true;
    private System.Random random;

    /// <summary> 噴いた回数（確かめ用） </summary>
    public int Bursts { get; private set; }

    private void Awake()
    {
        ps = GetComponent<ParticleSystem>();
        Vector3 p = transform.position;
        random = new System.Random(Mathf.RoundToInt(p.x * 73.0f) * 7919 + Mathf.RoundToInt(p.y * 37.0f));   // 場所で決まる（毎回同じ）
        timer = (float)random.NextDouble() * interval;
    }

    private void Update()
    {
        checkTimer -= Time.deltaTime;
        if(checkTimer <= 0.0f) { checkTimer = 0.25f; ok = GameCondition.AllMet(conditions); }
        if(!ok) { return; }
        timer -= Time.deltaTime;
        if(timer > 0.0f) { return; }
        timer = interval + ((float)random.NextDouble() * 2.0f - 1.0f) * jitter;
        if(timer < 0.2f) { timer = 0.2f; }
        ps.Emit(burst);
        Bursts++;
    }
}
