/*********************************************************************/
// * \file   KariMaker.cs
// * \brief  仮の絵・仮の音を作る：形・色・大きさから PNG（64px＝1 マス・足元が基準）、型から短い音（wav）と SeData を作る（シーンの作業台 段階 7）
// *
// * \author uh
/*********************************************************************/

using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 仮の絵・仮の音（素材が届くまでの代わり。名前に kari が付くので、仮の素材の一覧・素材のお願いに出る）
/// </summary>
///
/// ・絵：Assets/Images/Mapchip/仮/kari_&lt;名前&gt;.png（PPU 64・Point・足元が基準）。小物のプリセットも作れる（作業台の「小物の置き場」に出る）
/// ・音：Assets/SE/仮/kari_&lt;名前&gt;.wav と Se_kari_&lt;名前&gt;.asset
/// ・本物が届いたら、同じ名前で上書きするか、素材の取り込み（asset-intake）で差し替える
public static class KariMaker
{
    public const string ImgDir = "Assets/Images/Mapchip/仮";
    public const string SeDir = "Assets/SE/仮";

    public enum Shape
    {
        [InspectorName("四角（家具・箱）")] Box = 0,
        [InspectorName("丸（器・石）")] Circle = 1,
        [InspectorName("人の影（キャラの代わり）")] Person = 2,
        [InspectorName("縦長（本棚・柱）")] Tall = 3,
        [InspectorName("光の円（ぼやけた丸）")] Glow = 4,
        [InspectorName("平ら（床の上の物）")] Flat = 5,
    }

    public enum Sound
    {
        [InspectorName("短い音（カチッ）")] Click = 0,
        [InspectorName("ループのうなり（機械）")] Hum = 1,
        [InspectorName("水滴")] Drip = 2,
        [InspectorName("足音（1 歩）")] Step = 3,
        [InspectorName("澄んだ一音")] Bell = 4,
    }

    /// <summary> 仮の絵を作る（widthCells×heightCells マス）。作った Sprite を返す </summary>
    public static Sprite MakeSprite(string name, Shape shape, Color color, float widthCells, float heightCells)
    {
        if(!AssetDatabase.IsValidFolder(ImgDir)) { AssetDatabase.CreateFolder("Assets/Images/Mapchip", "仮"); }
        int w = Mathf.Clamp(Mathf.RoundToInt(widthCells * 64.0f), 4, 1024);
        int h = Mathf.Clamp(Mathf.RoundToInt(heightCells * 64.0f), 4, 1024);
        var px = new Color32[w * h];
        Color edge = color * 0.55f; edge.a = color.a;
        for(int y = 0; y < h; y++)
        {
            for(int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                Color c = Color.clear;
                switch(shape)
                {
                    case Shape.Box:
                    case Shape.Tall:
                    case Shape.Flat:
                        c = (x < 2 || y < 2 || x >= w - 2 || y >= h - 2) ? edge : color;
                        if(shape == Shape.Tall && (y % 16) < 2) { c = edge; }
                        break;
                    case Shape.Circle:
                    {
                        float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                        c = d < 0.47f ? color : d < 0.5f ? edge : Color.clear;
                        break;
                    }
                    case Shape.Person:
                    {
                        float head = Vector2.Distance(new Vector2(u, v * (float)h / w), new Vector2(0.5f, 0.82f * h / w));
                        bool body = Mathf.Abs(u - 0.5f) < 0.28f - (v * 0.08f) && v < 0.7f;
                        c = head < 0.2f || body ? color : Color.clear;
                        break;
                    }
                    case Shape.Glow:
                    {
                        float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2.0f;
                        float a = Mathf.Clamp01(1.0f - d); a *= a;
                        c = new Color(color.r, color.g, color.b, color.a * a);
                        break;
                    }
                }
                px[y * w + x] = c;
            }
        }
        string path = ImgDir + "/kari_" + name + ".png";
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(px); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 64; imp.filterMode = shape == Shape.Glow ? FilterMode.Bilinear : FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false;
        var st = new TextureImporterSettings(); imp.ReadTextureSettings(st);
        st.spriteAlignment = shape == Shape.Glow || shape == Shape.Flat ? (int)SpriteAlignment.Center : (int)SpriteAlignment.BottomCenter;
        imp.SetTextureSettings(st);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary> 仮の絵から小物のプリセットを作る（Assets/Data/Map/小物/小物_kari_&lt;名前&gt;） </summary>
    public static PropPreset MakePreset(string name, Sprite sprite, Shape shape)
    {
        string path = "Assets/Data/Map/小物/小物_kari_" + name + ".asset";
        var p = AssetDatabase.LoadAssetAtPath<PropPreset>(path);
        if(p == null) { p = ScriptableObject.CreateInstance<PropPreset>(); AssetDatabase.CreateAsset(p, path); }
        p.sprite = sprite;
        p.kind = shape == Shape.Flat || shape == Shape.Glow ? PropPreset.Kind.Flat : PropPreset.Kind.Standing;
        p.memo = "仮の絵（シーンの作業台で作った）。本物が届いたら絵を差し替える";
        p.shadow = shape != Shape.Glow;
        EditorUtility.SetDirty(p);
        AssetDatabase.SaveAssets();
        return p;
    }

    /// <summary> 仮の音を作る（wav と SeData）。作った SeData を返す </summary>
    public static SeData MakeSound(string name, Sound kind)
    {
        if(!AssetDatabase.IsValidFolder(SeDir)) { AssetDatabase.CreateFolder("Assets/SE", "仮"); }
        int rate = 44100;
        float seconds = kind == Sound.Hum ? 2.0f : kind == Sound.Bell ? 1.6f : 0.3f;
        int len = (int)(rate * seconds);
        var rnd = new System.Random(name.GetHashCode());
        string wav = SeDir + "/kari_" + name + ".wav";
        using(var fs = new FileStream(wav, FileMode.Create))
        using(var bw = new BinaryWriter(fs))
        {
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); bw.Write(36 + len * 2); bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(rate); bw.Write(rate * 2); bw.Write((short)2); bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data")); bw.Write(len * 2);
            float lp = 0.0f;
            for(int i = 0; i < len; i++)
            {
                float t = i / (float)rate, s;
                float n = (float)(rnd.NextDouble() * 2.0 - 1.0);
                switch(kind)
                {
                    case Sound.Click: s = (Mathf.Sin(2 * Mathf.PI * 2200 * t) * 0.6f + n * 0.4f) * Mathf.Exp(-t * 60.0f); break;
                    case Sound.Hum: s = (Mathf.Sin(2 * Mathf.PI * 55 * t) * 0.5f + Mathf.Sin(2 * Mathf.PI * 110 * t) * 0.25f) * 0.6f; break;   // 2 秒でちょうどつながる
                    case Sound.Drip: s = Mathf.Sin(2 * Mathf.PI * (1400 - 2600 * t) * t) * Mathf.Exp(-t * 25.0f) * 0.7f; break;
                    case Sound.Step: lp += (n - lp) * 0.12f; s = lp * Mathf.Exp(-t * 30.0f) * 1.4f; break;
                    default: s = (Mathf.Sin(2 * Mathf.PI * 880 * t) * 0.6f + Mathf.Sin(2 * Mathf.PI * 1760 * t) * 0.2f) * Mathf.Exp(-t * 2.5f); break;
                }
                bw.Write((short)Mathf.Clamp(s * 26000.0f, -32000.0f, 32000.0f));
            }
        }
        AssetDatabase.ImportAsset(wav, ImportAssetOptions.ForceUpdate);
        string sePath = SeDir + "/Se_kari_" + name + ".asset";
        var se = AssetDatabase.LoadAssetAtPath<SeData>(sePath);
        if(se == null) { se = ScriptableObject.CreateInstance<SeData>(); AssetDatabase.CreateAsset(se, sePath); }
        var so = new SerializedObject(se);
        var clips = so.FindProperty("clips"); clips.arraySize = 1; clips.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(wav);
        so.FindProperty("volume").floatValue = 0.6f;
        so.FindProperty("loop").boolValue = kind == Sound.Hum;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(se);
        AssetDatabase.SaveAssets();
        return se;
    }
}
