// 序章（Prologue_Shore・Prologue_Dark。シーン構成案 第 2 版の E01〜E05）の仮の絵とフラグ：手紙（空の譜面）・墓標・足あと・小舟・塔の正面・塔のてっぺん・闇の目・砂の模様・ふさぐ壁・白い光。アセットだけ（シーンは開かない）。何度流しても同じ
// @helpers
const string ImgDir = "Assets/Images/Mapchip/仮";
if (!UnityEditor.AssetDatabase.IsValidFolder(ImgDir)) UnityEditor.AssetDatabase.CreateFolder("Assets/Images/Mapchip", "仮");
UnityEngine.Color32 C(int r, int g, int b, int a = 255) => new UnityEngine.Color32((byte)r, (byte)g, (byte)b, (byte)a);
// ---- 絵を描く道具（64px＝1 マス）。pivot：0＝足元（下の真ん中）、1＝真ん中 ----
System.Func<string, int, int, int, System.Action<UnityEngine.Color32[], int, int>, UnityEngine.Sprite> Draw = (name, w, h, pivot, paint) => {
  string path = ImgDir + "/" + name + ".png";
  var px = new UnityEngine.Color32[w * h]; paint(px, w, h);
  var tex = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGBA32, false); tex.SetPixels32(px); tex.Apply();
  System.IO.File.WriteAllBytes(path, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
  UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
  var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
  imp.textureType = UnityEditor.TextureImporterType.Sprite; imp.spriteImportMode = UnityEditor.SpriteImportMode.Single;
  imp.spritePixelsPerUnit = 64; imp.filterMode = UnityEngine.FilterMode.Point; imp.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false;
  var st = new UnityEditor.TextureImporterSettings(); imp.ReadTextureSettings(st); st.spriteAlignment = pivot == 0 ? (int)UnityEngine.SpriteAlignment.BottomCenter : (int)UnityEngine.SpriteAlignment.Center; st.spriteMeshType = UnityEngine.SpriteMeshType.FullRect; imp.SetTextureSettings(st);
  imp.SaveAndReimport(); Log.Append("img ").Append(name).Append("\n");
  return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(path); };
System.Action<UnityEngine.Color32[], int, int, int, int, int, UnityEngine.Color32> R = (px, w, x0, y0, x1, y1, c) => {
  int h = px.Length / w; for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = c; };
System.Func<float, float, float, float, float> Dist = (x, y, cx, cy) => UnityEngine.Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
System.Func<int, int, float> Hash = (x, y) => { double v = System.Math.Sin(x * 12.9898 + y * 78.233) * 43758.5453; return (float)(v - System.Math.Floor(v)); };

// 手紙（1 枚絵。640×480）：古い紙に、7 小節の空の譜面。左上に宛名の場所（字は字幕で出す）、右下の差出人はにじんで読めない
Draw("kari_pro_letter", 640, 480, 1, (px, w, h) => {
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
    float n = Hash(x / 3, y / 3) * 10f; float edge = UnityEngine.Mathf.Min(UnityEngine.Mathf.Min(x, w - 1 - x), UnityEngine.Mathf.Min(y, h - 1 - y));
    float burn = UnityEngine.Mathf.Clamp01(1f - edge / 40f);
    px[y * w + x] = C((int)(236 - n - 40 * burn), (int)(228 - n - 46 * burn), (int)(210 - n - 60 * burn)); }
  // 折り目（縦横の薄い線）
  R(px, w, 0, h / 2, w - 1, h / 2, C(206, 196, 176)); R(px, w, w / 2, 0, w / 2, h - 1, C(212, 202, 182));
  // 譜面：2 段（上 4 小節・下 3 小節）。中は空（音符が 1 つもない）
  for (int row = 0; row < 2; row++) {
    int top = row == 0 ? 330 : 200; int bars = row == 0 ? 4 : 3; int x0 = 70, x1 = row == 0 ? 570 : 445;
    for (int i = 0; i < 5; i++) R(px, w, x0, top - i * 10, x1, top - i * 10, C(96, 84, 70));
    for (int b = 0; b <= bars; b++) { int bx = x0 + (x1 - x0) * b / bars; R(px, w, bx, top - 40, bx + 1, top, C(96, 84, 70)); } }
  // 終わりの二重線（7 小節目のあと）
  R(px, w, 449, 160, 452, 200, C(70, 60, 50));
  // 宛名の場所（左上。インクのかすれ）・差出人（右下。にじんだインク）
  R(px, w, 70, 400, 150, 402, C(150, 136, 118));
  for (int y = 60; y < 110; y++) for (int x = 440; x < 580; x++) { float d = Dist(x, y, 510f, 84f) / 60f; float k = UnityEngine.Mathf.Clamp01(1f - d) * (0.5f + 0.5f * Hash(x / 2, y / 2)); if (k <= 0.05f) continue; var c = px[y * w + x]; px[y * w + x] = C((int)(c.r - 90 * k), (int)(c.g - 96 * k), (int)(c.b - 84 * k)); }
});
// 墓標（1×1.5 マス・足元が基準）：細い白い石の板。上に薄く雪
Draw("kari_pro_tomb", 48, 96, 0, (px, w, h) => {
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
    float dx = (x + 0.5f - 24f) / 20f, dy = (y + 0.5f - 76f) / 20f; bool inside = (y < 76 && x >= 4 && x < 44) || (y >= 76 && dx * dx + dy * dy <= 1f); if (!inside) continue;
    var c = x < 9 ? C(150, 152, 160) : x > 38 ? C(176, 178, 186) : C(206, 208, 214); if (y < 6) c = C(120, 122, 132);
    if (Hash(x, y) < 0.04f) c = C(160, 162, 170); px[y * w + x] = c; }
  for (int y = 84; y < 96; y++) for (int x = 0; x < w; x++) { float dx = (x + 0.5f - 24f) / 21f, dy = (y + 0.5f - 76f) / 21f; if (dx * dx + dy * dy <= 1f && y > 86 - (int)(Hash(x, 1) * 3)) px[y * w + x] = C(246, 248, 252); }
  // 刻まれた譜の印（名前の代わりに、短い 5 本線）
  for (int i = 0; i < 5; i++) R(px, w, 14, 50 + i * 4, 33, 50 + i * 4, C(150, 152, 162)); });
// 足あと（1 組。32×32・真ん中が基準）：行きと帰りで向きを変えて置く
Draw("kari_pro_footprint", 32, 32, 1, (px, w, h) => {
  foreach (var p in new[]{ new[]{ 10f, 12f }, new[]{ 21f, 20f } }) for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
    float dx = (x + 0.5f - p[0]) / 3.2f, dy = (y + 0.5f - p[1]) / 5.2f; if (dx * dx + dy * dy <= 1f) px[y * w + x] = C(150, 156, 172, 150); } });
// 小舟（2×1 マス・足元が基準）
Draw("kari_pro_boat", 128, 64, 0, (px, w, h) => {
  for (int y = 0; y < 34; y++) { int inset = (int)(UnityEngine.Mathf.Pow(1f - y / 34f, 1.6f) * 26f); R(px, w, 8 + inset, y + 6, w - 9 - inset, y + 6, y > 28 ? C(120, 86, 56) : y > 24 ? C(92, 64, 40) : C(72, 50, 32)); }
  R(px, w, 10, 38, w - 11, 40, C(150, 112, 74));
  R(px, w, 30, 20, 33, 36, C(52, 36, 24)); R(px, w, 94, 20, 97, 36, C(52, 36, 24));
  // 櫂
  for (int i = 0; i < 40; i++) R(px, w, 100 + i / 2, 30 + i / 2, 101 + i / 2, 31 + i / 2, C(110, 80, 50)); });
// 塔の正面（12×26 マス＝768×1664・足元が基準）：雪の積もった黒い石の塔。大きな扉（2 マス）・灯りのない窓・半分割れた時計の輪。上は霧の中へ
Draw("kari_pro_tower", 768, 1664, 0, (px, w, h) => {
  for (int y = 0; y < h; y++) { float hw = UnityEngine.Mathf.Lerp(376f, 300f, y / (float)h); for (int x = 0; x < w; x++) { float dx = x + 0.5f - 384f; if (UnityEngine.Mathf.Abs(dx) > hw) continue;
    float k = 1f - UnityEngine.Mathf.Abs(dx) / hw; int brick = ((y / 24) % 2 == 0 ? x : x + 32) % 64;
    var c = k > 0.6f ? C(70, 72, 86) : k > 0.3f ? C(56, 58, 72) : C(40, 42, 54);
    if (y % 24 < 2 || brick < 2) c = C(30, 32, 42);
    if (Hash(x / 4, y / 4) < 0.05f) c = C(84, 86, 100);
    px[y * w + x] = c; } }
  // 段ごとに雪（細い白い帯）
  foreach (int sy in new[]{ 300, 620, 940, 1260 }) for (int x = 0; x < w; x++) for (int y = sy; y < sy + 8; y++) if (px[y * w + x].a > 0 && Hash(x, y) > 0.15f) px[y * w + x] = C(232, 236, 246);
  // 大きな扉（足元の真ん中。2.5×4 マス。上が丸い）
  for (int y = 0; y < 280; y++) for (int x = 304; x < 464; x++) { float dx = (x + 0.5f - 384f) / 80f, dy = (y + 0.5f - 200f) / 80f; if (y >= 200 && dx * dx + dy * dy > 1f) continue;
    px[y * w + x] = (x < 314 || x > 453) ? C(110, 86, 52) : (x > 380 && x < 388) ? C(20, 16, 18) : C(34, 28, 30); }
  // 扉の上の譜の彫り物
  for (int i = 0; i < 5; i++) R(px, w, 300, 300 + i * 8, 468, 302 + i * 8, C(120, 100, 64));
  // 窓（暗い）
  foreach (var p in new[]{ new[]{ 220, 520 }, new[]{ 548, 520 }, new[]{ 260, 860 }, new[]{ 508, 860 }, new[]{ 384, 1180 } }) for (int y = p[1]; y < p[1] + 110; y++) for (int x = p[0] - 26; x < p[0] + 26; x++) { float dx = (x + 0.5f - p[0]) / 26f, dy = (y + 0.5f - (p[1] + 84)) / 26f; if (y >= p[1] + 84 && dx * dx + dy * dy > 1f) continue; px[y * w + x] = C(16, 16, 24); }
  // 割れた時計の輪（真ん中より上）
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float d = Dist(x + 0.5f, y + 0.5f, 384f, 700f); if (d < 120f && d > 104f && !(x > 400 && y < 700 && y > 600)) px[y * w + x] = C(150, 124, 80); else if (d <= 104f && px[y * w + x].a > 0) px[y * w + x] = C(30, 30, 40); }
  // 上は霧の中へ（上 500px を透明へ）
  for (int y = h - 500; y < h; y++) { float k = UnityEngine.Mathf.SmoothStep(0f, 1f, (h - y) / 500f); for (int x = 0; x < w; x++) { var c = px[y * w + x]; if (c.a == 0) continue; c.a = (byte)(255 * k); px[y * w + x] = c; } } });
// 塔のてっぺん（6×8 マス・足元が基準）：霧の上に出た細い尖塔。小さな窓だけ暖かく灯っている
Draw("kari_pro_tower_top", 384, 512, 0, (px, w, h) => {
  for (int y = 0; y < h; y++) { float hw = y < 300 ? UnityEngine.Mathf.Lerp(150f, 120f, y / 300f) : UnityEngine.Mathf.Lerp(130f, 2f, (y - 300) / 212f); for (int x = 0; x < w; x++) { float dx = x + 0.5f - 192f; if (UnityEngine.Mathf.Abs(dx) > hw) continue;
    float k = 1f - UnityEngine.Mathf.Abs(dx) / hw; px[y * w + x] = y >= 300 ? (k > 0.5f ? C(76, 66, 70) : C(52, 46, 52)) : (k > 0.5f ? C(66, 68, 82) : C(46, 48, 60)); } }
  for (int y = 0; y < 120; y++) { float k = UnityEngine.Mathf.SmoothStep(0f, 1f, y / 120f); for (int x = 0; x < w; x++) { var c = px[y * w + x]; if (c.a == 0) continue; c.a = (byte)(255 * k); px[y * w + x] = c; } }
  for (int y = 200; y < 262; y++) for (int x = 172; x < 212; x++) { float dx = (x + 0.5f - 192f) / 20f, dy = (y + 0.5f - 242f) / 20f; if (y >= 242 && dx * dx + dy * dy > 1f) continue; float g = 1f - UnityEngine.Mathf.Abs(x + 0.5f - 192f) / 20f; px[y * w + x] = C(255, (int)(196 + 50 * g), (int)(110 + 90 * g)); } });
// 闇の目（64×24・真ん中が基準）：白く光る 2 つの細い目（Unlit で置く）
Draw("kari_pro_eyes", 64, 24, 1, (px, w, h) => {
  foreach (float cx in new[]{ 18f, 46f }) for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
    float dx = (x + 0.5f - cx) / 9f, dy = (y + 0.5f - 12f) / 3.2f; float d = dx * dx + dy * dy;
    if (d <= 1f) px[y * w + x] = C(255, 250, 240); else if (d <= 3.2f) { var c = px[y * w + x]; byte a = (byte)UnityEngine.Mathf.Max(c.a, (int)(150 * (1f - (d - 1f) / 2.2f))); px[y * w + x] = C(220, 230, 255, a); } } });
// 砂の模様（立ち止まると浮かぶ。3×3 マス・真ん中が基準）：同心の輪と、放射の筋（遠くの振動の形）
Draw("kari_pro_pattern", 192, 192, 1, (px, w, h) => {
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
    float d = Dist(x + 0.5f, y + 0.5f, 96f, 96f); if (d > 94f) continue;
    float ang = UnityEngine.Mathf.Atan2(y + 0.5f - 96f, x + 0.5f - 96f); float fade = 1f - d / 94f;
    bool ring = UnityEngine.Mathf.Abs(((d + 2f) % 16f) - 8f) < 1.1f && d > 10f;
    bool ray = UnityEngine.Mathf.Abs(UnityEngine.Mathf.Sin(ang * 7f)) < 0.05f && d > 20f;
    if (ring || ray) px[y * w + x] = C(210, 226, 255, (int)(255 * UnityEngine.Mathf.Clamp01(fade * 1.4f))); } });
// ふさぐ壁（闇の中の、崩れる前の壁。3×3 マス・足元が基準）
Draw("kari_pro_wall", 192, 192, 0, (px, w, h) => {
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int brick = ((y / 16) % 2 == 0 ? x : x + 24) % 48; var c = C(62, 60, 72); if (y % 16 < 2 || brick < 2) c = C(36, 34, 44); if (Hash(x / 3, y / 3) < 0.06f) c = C(80, 78, 92); if (y > h - 8) c = C(92, 90, 104); px[y * w + x] = c; }
  // ひび（壊れる場所）
  for (int i = 0; i < 70; i++) { int x = 96 + (int)(UnityEngine.Mathf.Sin(i * 0.7f) * 18f) + (i % 3) - 1; int y = 20 + i * 2; R(px, w, x, y, x + 1, y + 1, C(20, 18, 24)); } });
// 白い光（壁の穴から差す。4×4 マス・足元が基準）：下が明るく上へ薄く
Draw("kari_pro_white", 256, 256, 0, (px, w, h) => {
  // 縁はどこも硬くしない（12-04 撮影：下の端が四角く切れて見えた）。下は短くぼかし、横は丸く、上へ長く薄れる
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float dx = UnityEngine.Mathf.Abs(x + 0.5f - 128f) / 128f; float side = UnityEngine.Mathf.Clamp01(1f - dx * dx);
    float bottom = UnityEngine.Mathf.SmoothStep(0f, 1f, y / 48f); float up = UnityEngine.Mathf.Pow(UnityEngine.Mathf.Clamp01(1f - y / (float)h), 1.3f);
    float k = side * bottom * up; if (k <= 0.004f) continue; px[y * w + x] = C(255, 255, 255, (int)(255 * k)); } });
// 海のもや（64×64・足元が基準。引きのばして海にかぶせる）：上（波打ち際）は薄く、下（沖）ほど白く溶ける
Draw("kari_pro_mist", 64, 64, 0, (px, w, h) => {
  for (int y = 0; y < h; y++) { float k = UnityEngine.Mathf.SmoothStep(1f, 0.25f, y / (float)(h - 1)); for (int x = 0; x < w; x++) px[y * w + x] = C(226, 232, 240, (int)(255 * k)); } });
UnityEditor.AssetDatabase.SaveAssets();

// ---- フラグ ----
foreach (var f in new[]{
  new[]{ "Flag_Pro_Landed", "序章：小舟で浜辺に着いた（E01 が終わった）" },
  new[]{ "Flag_Pro_LookedUp", "序章：浜辺の奥で塔を見上げた（E03 が終わった）" },
  new[]{ "Flag_Pro_PatternSeen", "序章：浜辺で立ち止まって、砂の振動の模様に気づいた（寄り道。なくても進める）" },
  new[]{ "Flag_Pro_Escaped", "序章：怪物から逃げて塔の扉に入った（E04 が終わった）" },
  new[]{ "Flag_Pro_DarkArrived", "序章：塔の中の闇に着いた（E05 の始め）" },
  new[]{ "Flag_Pro_Lantern", "序章：闇の中でランタンを拾った" },
  new[]{ "Flag_Pro_SigleMet", "序章：壁が崩れて仮面の青年（シグル）に会った。シグルは先へ行った（E05 が終わった）" } }) {
  string path = "Assets/Data/Flags/" + f[0] + ".asset"; var a = UnityEditor.AssetDatabase.LoadAssetAtPath<GameFlag>(path);
  if (a == null) { a = UnityEngine.ScriptableObject.CreateInstance<GameFlag>(); UnityEditor.AssetDatabase.CreateAsset(a, path); }
  SetProp(a, "id", f[0]); SetProp(a, "memo", f[1]); SetProp(a, "saved", true); }
UnityEditor.AssetDatabase.SaveAssets();
return Log.ToString();
