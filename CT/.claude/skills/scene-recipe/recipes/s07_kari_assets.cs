// S07「声を合わせる」の仮の絵（音楽生物 3 体。大扉は北川さんのチップで組む）。コードで描く（Assets/Images/Mapchip/仮/kari_s07_*.png）。アセットだけ。何度流しても同じ
// @helpers
const string ImgDir = "Assets/Images/Mapchip/仮";
UnityEngine.Color32 C(int r, int g, int b, int a = 255) => new UnityEngine.Color32((byte)r, (byte)g, (byte)b, (byte)a);
System.Action<string, int, int, System.Action<UnityEngine.Color32[], int, int>> Draw = (name, w, h, paint) => {
  string path = ImgDir + "/" + name + ".png";
  var px = new UnityEngine.Color32[w * h]; paint(px, w, h);
  var tex = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGBA32, false); tex.SetPixels32(px); tex.Apply();
  System.IO.File.WriteAllBytes(path, UnityEngine.ImageConversion.EncodeToPNG(tex)); UnityEngine.Object.DestroyImmediate(tex);
  UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
  var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
  imp.textureType = UnityEditor.TextureImporterType.Sprite; imp.spriteImportMode = UnityEditor.SpriteImportMode.Single;
  imp.spritePixelsPerUnit = 64; imp.filterMode = UnityEngine.FilterMode.Point; imp.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false;
  var st = new UnityEditor.TextureImporterSettings(); imp.ReadTextureSettings(st); st.spriteAlignment = (int)UnityEngine.SpriteAlignment.BottomCenter; imp.SetTextureSettings(st);
  imp.SaveAndReimport(); Log.Append("img ").Append(name).Append("\n"); };
System.Action<UnityEngine.Color32[], int, int, int, int, int, UnityEngine.Color32> R = (px, w, x0, y0, x1, y1, c) => {
  int h = px.Length / w; for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = c; };
System.Action<UnityEngine.Color32[], int, float, float, float, float, UnityEngine.Color32> E = (px, w, cx, cy, rx, ry, c) => {
  int h = px.Length / w;
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry; float d = dx * dx + dy * dy; if (d > 1f) continue;
    float k = dy < -0.45f ? 0.72f : (d > 0.82f ? 0.65f : 1f); px[y * w + x] = new UnityEngine.Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), c.a); } };
var brass = C(196, 150, 72); var brassD = C(132, 96, 44); var brassL = C(236, 200, 120); var ink = C(40, 30, 20);
var wood = C(150, 96, 62); var woodD = C(96, 60, 40); var silver = C(190, 194, 206); var silverD = C(120, 126, 142);
System.Action<UnityEngine.Color32[], int, int, int> Eyes = (px, w, cx, y) => { R(px, w, cx - 9, y, cx - 6, y + 5, ink); R(px, w, cx + 6, y, cx + 9, y + 5, ink); };

// 太鼓の生物（低くて丸い）
Draw("kari_s07_creature_drum", 60, 48, (px, w, h) => { R(px, w, 14, 0, 18, 8, woodD); R(px, w, 41, 0, 45, 8, woodD); E(px, w, 30, 22, 26, 18, wood); E(px, w, 30, 37, 23, 8, C(226, 214, 188)); R(px, w, 6, 24, 53, 25, brassD); Eyes(px, w, 30, 14); });
// 鐘の生物（釣り鐘の形）
Draw("kari_s07_creature_bell", 52, 64, (px, w, h) => { R(px, w, 16, 0, 19, 8, brassD); R(px, w, 32, 0, 35, 8, brassD); for (int y = 8; y < 52; y++) { int half = 22 - (y - 8) * 10 / 44; R(px, w, 26 - half, y, 26 + half, y, y < 13 ? brassD : brass); R(px, w, 26 - half + 3, y, 26 - half + 5, y, brassL); } E(px, w, 26, 55, 6, 6, brassL); Eyes(px, w, 26, 24); });
// 笛の生物（細長い。管が 3 本）
Draw("kari_s07_creature_flute", 48, 72, (px, w, h) => { R(px, w, 14, 0, 17, 8, silverD); R(px, w, 30, 0, 33, 8, silverD); R(px, w, 8, 8, 39, 34, silver); R(px, w, 8, 8, 39, 11, silverD); int[] tops = { 52, 68, 60 }; for (int i = 0; i < 3; i++) { int x = 9 + i * 11; R(px, w, x, 34, x + 8, tops[i], silver); R(px, w, x, 34, x + 1, tops[i], silverD); R(px, w, x + 2, tops[i] - 2, x + 6, tops[i], ink); } Eyes(px, w, 24, 18); });

UnityEditor.AssetDatabase.SaveAssets();
return Log.ToString();
