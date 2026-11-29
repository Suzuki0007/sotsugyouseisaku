/*********************************************************************/
// * \file   MapFx.cs
// * \brief  マップの演出の小さな効果：ちり・砂ぼこり（その場で 1 回だけ噴く粒）。動く物・壊れる物から使う
// *
// * \author uh
/*********************************************************************/

using UnityEngine;

/// <summary>
/// マップの演出の小さな効果（ちり・砂ぼこり）
/// </summary>
///
/// ・粒は 1 回だけ出して、消えたら自分で消える（ParticleSystem の stopAction）
/// ・粒の絵は実行中に作る柔らかい丸（1 回だけ作って使い回す）
public static class MapFx
{
    private static Texture2D soft;
    private static Material mat;
    private static Sprite softSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        soft = null; mat = null; softSprite = null;
    }

    /// <summary> 柔らかい丸の絵（光のかけら・ちり） </summary>
    public static Sprite SoftDot
    {
        get
        {
            if(softSprite == null) { softSprite = Sprite.Create(Soft(), new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32.0f); softSprite.name = "柔らかい丸（自動）"; }
            return softSprite;
        }
    }

    private static Texture2D Soft()
    {
        if(soft != null) { return soft; }
        soft = new Texture2D(32, 32, TextureFormat.RGBA32, false) { name = "柔らかい丸（自動）", wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[32 * 32];
        for(int y = 0; y < 32; y++)
        {
            for(int x = 0; x < 32; x++)
            {
                float dx = (x + 0.5f) / 16.0f - 1.0f, dy = (y + 0.5f) / 16.0f - 1.0f;
                float a = Mathf.Clamp01(1.0f - Mathf.Sqrt(dx * dx + dy * dy));
                a = a * a * (3.0f - 2.0f * a);
                px[y * 32 + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        soft.SetPixels32(px);
        soft.Apply(false, true);
        return soft;
    }

    private static Material Mat()
    {
        if(mat != null) { return mat; }
        Material baseMat = Resources.Load<Material>("Presentation/Materials/Mat_Weather_Lit");
        mat = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default"));
        mat.name = "マップの粒（自動）";
        mat.mainTexture = Soft();
        return mat;
    }

    /// <summary>
    /// 砂ぼこり・ちりを 1 回噴く（center の幅 width に count 粒。up＝上へ舞う／下へ落ちる）
    /// </summary>
    public static void Dust(Vector2 center, float width, int count, Color color, bool up, int sortingOrder = 101)
    {
        if(count <= 0) { return; }
        var go = new GameObject("砂ぼこり（自動）");
        go.transform.position = new Vector3(center.x, center.y, 0.0f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.8f);
        main.startColor = color;
        main.gravityModifier = up ? -0.02f : 0.15f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.maxParticles = Mathf.Max(count, 8);
        var em = ps.emission; em.enabled = false;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(Mathf.Max(0.1f, width), 0.2f, 0.0f);
        shape.rotation = new Vector3(up ? -90.0f : 90.0f, 0.0f, 0.0f);
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0.0f), new GradientColorKey(Color.white, 1.0f) },
                  new[] { new GradientAlphaKey(0.0f, 0.0f), new GradientAlphaKey(1.0f, 0.15f), new GradientAlphaKey(0.0f, 1.0f) });
        col.color = g;
        var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1.0f, AnimationCurve.Linear(0, 0.6f, 1, 1.4f));
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Mat();
        r.sortingOrder = sortingOrder;
        ps.Emit(count);
        ps.Play();
    }
}
