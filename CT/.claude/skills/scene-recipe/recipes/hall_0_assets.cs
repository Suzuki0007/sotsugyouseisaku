// 広間（Stage1_Hall・E06／E12）の仮の絵とフラグ：鳴らない大きな楽器の胴・穴（暗い／灯った）・パイプの口・上の闇・てっぺんの光・奥の扉。アセットだけ（シーンは開かない）。何度流しても同じ
// @helpers
const string ImgDir = "Assets/Images/Mapchip/仮";
if (!UnityEditor.AssetDatabase.IsValidFolder(ImgDir)) UnityEditor.AssetDatabase.CreateFolder("Assets/Images/Mapchip", "仮");
UnityEngine.Color32 C(int r, int g, int b, int a = 255) => new UnityEngine.Color32((byte)r, (byte)g, (byte)b, (byte)a);
// ---- 絵を描く道具（64px＝1 マス）。pivot：0＝足元（下の真ん中）、1＝真ん中、2＝上の真ん中 ----
System.Func<string, int, int, int, System.Action<UnityEngine.Color32[], int, int>, UnityEngine.Sprite> Draw = (name, w, h, pivot, paint) => {
  string path = ImgDir + "/" + name + ".png";
  var px = new UnityEngine.Color32[w * h]; paint(px, w, h);
  var tex = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGBA32, false); tex.SetPixels32(px); tex.Apply();
  System.IO.File.WriteAllBytes(path, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
  UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
  var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
  imp.textureType = UnityEditor.TextureImporterType.Sprite; imp.spriteImportMode = UnityEditor.SpriteImportMode.Single;
  imp.spritePixelsPerUnit = 64; imp.filterMode = UnityEngine.FilterMode.Point; imp.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false;
  var st = new UnityEditor.TextureImporterSettings(); imp.ReadTextureSettings(st); st.spriteAlignment = pivot == 0 ? (int)UnityEngine.SpriteAlignment.BottomCenter : pivot == 2 ? (int)UnityEngine.SpriteAlignment.TopCenter : (int)UnityEngine.SpriteAlignment.Center; st.spriteMeshType = UnityEngine.SpriteMeshType.FullRect; imp.SetTextureSettings(st);
  imp.SaveAndReimport(); Log.Append("img ").Append(name).Append("\n");
  return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(path); };
System.Action<UnityEngine.Color32[], int, int, int, int, int, UnityEngine.Color32> R = (px, w, x0, y0, x1, y1, c) => {
  int h = px.Length / w; for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = c; };
// 円（中心 cx,cy・半径 r）。ring>0 なら輪の太さ
System.Action<UnityEngine.Color32[], int, float, float, float, float, UnityEngine.Color32> Disc = (px, w, cx, cy, r, ring, c) => {
  int h = px.Length / w;
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float d = UnityEngine.Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
    if (d <= r && (ring <= 0f || d >= r - ring)) px[y * w + x] = c; } };

var brass = C(196, 150, 72); var brassD = C(128, 92, 42); var brassDD = C(84, 58, 28); var brassL = C(236, 200, 120);
var iron = C(64, 60, 70); var ironD = C(38, 36, 44); var ironL = C(98, 94, 108);

// 楽器の胴（6×3 マス。足元が基準）：上が丸い真鍮の板。リベット・横の帯・真ん中に大きな歯車の座・下に穴を 3 つはめる台
Draw("kari_hall_housing", 384, 192, 0, (px, w, h) => {
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
    // 上が丸い形（楕円の上半分＋下の四角）
    float dx = (x + 0.5f - 192f) / 190f, dy = (y + 0.5f - 96f) / 96f;
    bool inside = y < 96 ? (x >= 2 && x < w - 2) : (dx * dx + dy * dy <= 1f);
    if (!inside) continue;
    var c = brass;
    if (y < 8) c = brassDD; else if (y < 14) c = brassD;           // 足元の影
    if (y > 150) c = brassL;                                          // 上の光
    if (x < 10 || x > w - 11) c = brassD;                             // 左右の縁
    px[y * w + x] = c; }
  // 横の帯（3 本）
  foreach (int y in new[]{ 40, 76, 112 }) { R(px, w, 4, y, w - 5, y + 3, brassD); R(px, w, 4, y + 4, w - 5, y + 4, brassL); }
  // 板の継ぎ目（縦）
  foreach (int x in new[]{ 96, 288 }) R(px, w, x, 14, x + 2, 140, brassD);
  // リベット（帯にそって並ぶ）
  for (int x = 16; x < w - 12; x += 16) foreach (int y in new[]{ 34, 70, 106 }) { R(px, w, x, y, x + 2, y + 2, brassL); R(px, w, x + 1, y - 1, x + 3, y, brassDD); }
  // 真ん中：大きな歯車の座（暗い円）
  Disc(px, w, 192f, 140f, 44f, 0f, brassDD); Disc(px, w, 192f, 140f, 44f, 4f, brassL);
  // 下：穴をはめる 3 つの台（暗い四角）
  foreach (int cx in new[]{ 64, 192, 320 }) { R(px, w, cx - 30, 14, cx + 30, 38, brassDD); R(px, w, cx - 30, 38, cx + 30, 39, brassL); }
});
// 穴（48×48・真ん中が基準）：暗い輪（灯っていない）と灯った輪
Draw("kari_hall_socket_dark", 48, 48, 1, (px, w, h) => {
  Disc(px, w, 24f, 24f, 23f, 0f, brassDD); Disc(px, w, 24f, 24f, 23f, 4f, brass); Disc(px, w, 24f, 24f, 19f, 2f, brassD);
  Disc(px, w, 24f, 24f, 15f, 0f, C(18, 16, 22)); Disc(px, w, 24f, 24f, 6f, 0f, C(30, 28, 36)); });
Draw("kari_hall_socket_lit", 48, 48, 1, (px, w, h) => {
  Disc(px, w, 24f, 24f, 23f, 0f, brassDD); Disc(px, w, 24f, 24f, 23f, 4f, brassL); Disc(px, w, 24f, 24f, 19f, 2f, brass);
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float d = UnityEngine.Mathf.Sqrt((x + 0.5f - 24f) * (x + 0.5f - 24f) + (y + 0.5f - 24f) * (y + 0.5f - 24f));
    if (d <= 15f) { float k = 1f - d / 15f; px[y * w + x] = C(255, (int)(190 + 60 * k), (int)(110 + 130 * k)); } } });
// パイプの口（64×48・足元が基準）：オルガンの管の口（暗い切れ込みと唇）
Draw("kari_hall_pipe_mouth", 64, 48, 0, (px, w, h) => {
  R(px, w, 10, 0, 53, 47, brass); R(px, w, 10, 0, 13, 47, brassD); R(px, w, 50, 0, 53, 47, brassD); R(px, w, 24, 0, 29, 47, brassL);
  // 口（逆三角の切れ込み）
  for (int y = 14; y < 34; y++) { int half = (y - 14) / 2 + 3; R(px, w, 32 - half, y, 32 + half, y, y < 18 ? brassDD : C(24, 20, 26)); }
  R(px, w, 16, 12, 47, 13, brassDD); R(px, w, 16, 34, 47, 35, brassL); });
// 上の闇（64×64・足元が基準。下は透明 → 上は黒。引きのばして管の上の端にかぶせる＝管が闇へ消える）
Draw("kari_hall_dark_fade", 64, 64, 0, (px, w, h) => {
  for (int y = 0; y < h; y++) { float k = UnityEngine.Mathf.SmoothStep(0f, 1f, y / (float)(h - 1)); for (int x = 0; x < w; x++) px[y * w + x] = C(0, 0, 0, (int)(255 * k)); } });
// てっぺんの光（64×64・真ん中が基準）：小さな暖かい光の粒
Draw("kari_hall_top_light", 64, 64, 1, (px, w, h) => {
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float d = UnityEngine.Mathf.Sqrt((x + 0.5f - 32f) * (x + 0.5f - 32f) + (y + 0.5f - 32f) * (y + 0.5f - 32f)) / 32f;
    if (d > 1f) continue; float k = UnityEngine.Mathf.Pow(1f - d, 2.2f); px[y * w + x] = C(255, (int)(220 + 35 * k), (int)(150 + 100 * k), (int)(255 * UnityEngine.Mathf.Clamp01(k * 1.6f))); } });
// 奥の扉（閉じた鉄の扉。2×3 マス・足元が基準）
Draw("kari_hall_door_closed", 128, 192, 0, (px, w, h) => {
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float dx = (x + 0.5f - 64f) / 62f, dy = (y + 0.5f - 128f) / 62f; bool inside = y < 128 ? (x >= 2 && x < w - 2) : (dx * dx + dy * dy <= 1f); if (!inside) continue;
    px[y * w + x] = (x < 8 || x > w - 9 || y < 6) ? ironD : iron; }
  R(px, w, 62, 6, 65, 180, ironD);                                                   // 合わせ目
  foreach (int y in new[]{ 40, 100, 150 }) R(px, w, 8, y, w - 9, y + 4, ironL);      // 帯
  foreach (int x in new[]{ 52, 74 }) { Disc(px, w, x + 0.5f, 80f, 6f, 2f, brass); }  // 取っ手
  // 扉の真ん中に、譜面の 5 本線（この扉は「調律の扉」）
  for (int i = 0; i < 5; i++) R(px, w, 24, 116 + i * 5, 103, 116 + i * 5, brassD); });
// ---- 開く門と、その先の道（12-04 ユーザーの指示「直し終わると壁が動き出し道が開く・開いた道が光で照らされる」）----
// 門の扉 1 枚（1×5 マス＝64×320・足元が基準）：鉄の枠に真鍮の帯、譜面の線の半分。右の扉は左右反転で使う
Draw("kari_hall_gate_leaf", 64, 320, 0, (px, w, h) => {
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = (x < 6 || y < 6 || y > h - 7) ? ironD : ((x / 16 + y / 24) % 2 == 0 ? iron : C(70, 66, 78));
  R(px, w, w - 4, 0, w - 1, h - 1, brassDD);                                          // 合わせ目
  foreach (int y in new[]{ 40, 150, 270 }) { R(px, w, 6, y, w - 1, y + 5, brassD); R(px, w, 6, y + 6, w - 1, y + 6, brassL); }   // 真鍮の帯
  for (int i = 0; i < 5; i++) R(px, w, 12, 196 + i * 7, w - 1, 197 + i * 7, brass);   // 譜面の線（2 枚そろうと 1 段）
  for (int y = 60; y < 140; y += 20) { R(px, w, 20, y, 23, y + 3, brassL); }           // 鋲
});
// 開いた先の道（2×5 マス＝128×320・足元が基準）：奥へ上る石段。上ほど明るい暖かい光（塔の上の階から差す）
Draw("kari_hall_passage", 128, 320, 0, (px, w, h) => {
  for (int y = 0; y < h; y++) { float t = y / (float)(h - 1); bool step = (y % 32) < 4;
    var stone = step ? C(120, 96, 72) : C(196, 168, 128);
    var glow = C(255, 236, 196);
    float k = UnityEngine.Mathf.SmoothStep(0f, 1f, t);
    for (int x = 0; x < w; x++) { float edge = UnityEngine.Mathf.Min(x, w - 1 - x) / 20f; float e = UnityEngine.Mathf.Clamp01(edge);
      var c = UnityEngine.Color32.Lerp(stone, glow, k * 0.85f); c = UnityEngine.Color32.Lerp(C(40, 32, 30), c, 0.35f + 0.65f * e); px[y * w + x] = c; } } });
// ---- 窓と光の筋（12-04 ユーザーの指示「窓から光が差し込んでいる感じ」）----
// 高い窓（1×2.5 マス＝64×160・足元が基準）：上が丸い縦長の窓。外の淡い光（明るい）と、十字の桟・鉄の枠
Draw("kari_hall_window", 64, 160, 0, (px, w, h) => {
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
    float dx = (x + 0.5f - 32f) / 30f, dy = (y + 0.5f - 128f) / 30f;
    bool inside = y < 128 ? (x >= 2 && x < w - 2) : (dx * dx + dy * dy <= 1f); if (!inside) continue;
    bool frame = x < 7 || x > w - 8 || y < 7 || (y >= 128 && dx * dx + dy * dy > 0.62f);
    if (frame) { px[y * w + x] = ironD; continue; }
    float k = y / (float)h;   // 上ほど明るい空
    px[y * w + x] = C((int)(214 + 34 * k), (int)(222 + 28 * k), 236 + (int)(16 * k)); }
  R(px, w, 30, 7, 33, 150, ironD); R(px, w, 7, 84, w - 8, 87, ironD); R(px, w, 7, 40, w - 8, 42, ironD);   // 桟
  R(px, w, 4, 0, w - 5, 6, ironL); });   // 窓の下の石の縁
// 光の筋（128×512・上の真ん中が基準。縦に描き、置くときに回して長さを合わせる）：上は窓の幅（1 マス）、下へ広がり（2 マス）薄くなる。中に細い濃淡の筋
Draw("kari_hall_beam", 128, 512, 2, (px, w, h) => {
  for (int y = 0; y < h; y++) { float t = 1f - y / (float)(h - 1);           // 0＝上（窓）→ 1＝下（床）
    float half = UnityEngine.Mathf.Lerp(30f, 62f, t);
    float fade = UnityEngine.Mathf.Lerp(1f, 0.25f, t) * UnityEngine.Mathf.SmoothStep(0f, 1f, UnityEngine.Mathf.Min(1f, (1f - t) * 12f)) * UnityEngine.Mathf.SmoothStep(0f, 1f, UnityEngine.Mathf.Min(1f, t * 10f + 0.2f));
    for (int x = 0; x < w; x++) { float d = UnityEngine.Mathf.Abs(x + 0.5f - 64f) / half; if (d > 1f) continue;
      float edge = UnityEngine.Mathf.SmoothStep(0f, 1f, (1f - d) * 2.2f);
      float u = (x + 0.5f - 64f) / half;   // 筋は窓から広がる向きにそろえる
      float streak = 0.78f + 0.22f * UnityEngine.Mathf.Sin(u * 9.0f + 1.3f) * UnityEngine.Mathf.Sin(u * 4.0f);
      px[y * w + x] = C(255, 255, 255, (int)(255 * UnityEngine.Mathf.Clamp01(edge * fade * streak))); } } });
{ var bi = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(ImgDir + "/kari_hall_beam.png"); bi.filterMode = UnityEngine.FilterMode.Bilinear; bi.SaveAndReimport(); }   // 引きのばすのでなめらかに
// ---- 吹き抜けから生える巨大な楽器（12-04 ユーザーの指示「縦にも巨大に。吹き抜けの下から天井付近へ生えている」）----
// 12-04 2 回目の指示「もっと縦に長く。広間の真ん中の吹き抜けから天井付近まで」→ 22 → 32 マス。上は高い奥の壁の前を上り、天井の闇の手前で消える
// 1 枚の絵（7×32 マス＝448×2048px）を描いて、下 7 マス（キャラより奥）と上 25 マス（壁の縁より手前）の 2 枚に分ける
const int GW = 448, GH = 2048, LowH = 448;
var giant = new UnityEngine.Color32[GW * GH];
{
  var pipeC = C(176, 136, 70); var pipeD = C(112, 82, 40); var pipeL = C(226, 190, 118);
  // 本体の幅（下は吹き抜けの縁で広がり、上へ行くほど細く）
  System.Func<int, float> Half = y => { float t = y / (float)GH; return UnityEngine.Mathf.Lerp(120f, 58f, t) + (y < 200 ? (200 - y) * 0.35f : 0f); };
  for (int y = 0; y < GH; y++) { float hw = Half(y); for (int x = 0; x < GW; x++) { float dx = x + 0.5f - 224f; if (UnityEngine.Mathf.Abs(dx) > hw) continue;
    float k = 1f - UnityEngine.Mathf.Abs(dx) / hw;                    // 円筒の陰影（真ん中が明るい）
    // 青銅の円筒（真ん中が明るい）。暗い部屋でも形が読めるように、明るい側を広く
    var c = k > 0.8f ? C(222, 186, 118) : k > 0.5f ? C(178, 138, 80) : k > 0.2f ? C(132, 98, 56) : C(88, 62, 36);
    if (y % 96 < 6) c = (y % 96 < 3) ? ironL : ironD;                  // 鉄の帯
    giant[y * GW + x] = c; } }
  // 縦の管（左右に 4 本ずつ。外側ほど短い＝オルガンの形）
  int[] off = { 92, 124, 156, 188 }; int[] top = { 1880, 1560, 1200, 860 };
  for (int i = 0; i < 4; i++) foreach (int sgn in new[]{ -1, 1 }) {
    int cx = 224 + sgn * off[i]; int y0 = 120 + i * 40;
    for (int y = y0; y < top[i]; y++) for (int x = cx - 11; x <= cx + 11; x++) { var c = x < cx - 7 ? pipeD : x > cx + 5 ? pipeD : x < cx - 2 ? pipeL : pipeC; giant[y * GW + x] = c; }
    // 管の口（暗い逆三角）と頭の帽子
    int my = top[i] - 60; for (int y = my; y < my + 20; y++) { int hw2 = (y - my) / 2 + 2; for (int x = cx - hw2; x <= cx + hw2; x++) giant[y * GW + x] = C(24, 20, 26); }
    for (int y = top[i]; y < top[i] + 8; y++) for (int x = cx - 13; x <= cx + 13; x++) giant[y * GW + x] = brassD; }
  // 大きな輪（歯車の座。3 段）と小さな窓（暗い）
  // 輪の高さ（px）は hall_1_scene の歯車の位置と合わせる（y = 14.6 + px / 64）
  foreach (var r in new[]{ new[]{ 224, 520, 70 }, new[]{ 224, 1000, 58 }, new[]{ 224, 1480, 46 }, new[]{ 224, 1840, 34 } }) {
    for (int y = 0; y < GH; y++) for (int x = 0; x < GW; x++) { float d = UnityEngine.Mathf.Sqrt((x + 0.5f - r[0]) * (x + 0.5f - r[0]) + (y + 0.5f - r[1]) * (y + 0.5f - r[1]));
      if (d <= r[2] && d >= r[2] - 8) giant[y * GW + x] = brassL; else if (d < r[2] - 8) giant[y * GW + x] = C(46, 34, 26); } }
  // 手前の操作台へ降りる太い管 3 本（穴の真上＝ x 96・224・352。下の 2 マスは操作台に隠れる）
  foreach (int cx in new[]{ 96, 224, 352 }) for (int y = 40; y < 300; y++) for (int x = cx - 14; x <= cx + 14; x++) { var c = x < cx - 9 || x > cx + 8 ? pipeD : x < cx - 3 ? pipeL : pipeC; if (y % 48 < 5) c = brassDD; giant[y * GW + x] = c; }
  // 下は吹き抜けの闇から生えてくる（下 200px を黒へ）、上は天井の闇へ消える（上 360px を透明へ）
  for (int y = 0; y < GH; y++) for (int x = 0; x < GW; x++) { var c = giant[y * GW + x]; if (c.a == 0) continue;
    if (y < 200) { float k = UnityEngine.Mathf.SmoothStep(0f, 1f, y / 200f); c = new UnityEngine.Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255); }
    if (y > GH - 360) { float k = UnityEngine.Mathf.SmoothStep(0f, 1f, (GH - y) / 360f); c.a = (byte)(255 * k); }
    giant[y * GW + x] = c; }
}
// 12-04 3 回目「直すたびに楽器の上の方まで動き出す・色が戻る」→ 段ごとに色を戻せるよう 4 枚に分ける
// 下（0〜448px）＝1 つ直す／中（448〜1088）＝2 つ／上（1088〜1600）＝3 つ／てっぺん（1600〜2048）＝鳴ったとき
foreach (var part in new[]{ new object[]{ "kari_hall_giant_low", 0, 448 }, new object[]{ "kari_hall_giant_mid", 448, 1088 }, new object[]{ "kari_hall_giant_upper", 1088, 1600 }, new object[]{ "kari_hall_giant_top", 1600, 2048 } }) {
  int y0 = (int)part[1], y1 = (int)part[2];
  Draw((string)part[0], GW, y1 - y0, 0, (px, w, h) => { System.Array.Copy(giant, GW * y0, px, 0, GW * (y1 - y0)); }); }
if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(ImgDir + "/kari_hall_giant_high.png") != null) UnityEditor.AssetDatabase.DeleteAsset(ImgDir + "/kari_hall_giant_high.png");   // 前の 2 枚分けの上の絵（使わない）
UnityEditor.AssetDatabase.SaveAssets();

// ---- フラグ ----
foreach (var f in new[]{
  new[]{ "Flag_Hall_Arrived", "広間：着いて見上げた（シグルが奥の扉の前に立った）" },
  new[]{ "Flag_Hall_Fixed1", "広間：止まった歌の部屋を直した（左の穴。止まった歌の部屋の最後で立てる予定）" },
  new[]{ "Flag_Hall_Fixed2", "広間：書斎を直した（真ん中の穴。書斎の最後で立てる予定）" },
  new[]{ "Flag_Hall_Fixed3", "広間：水の部屋を直した（右の穴。水の部屋の最後で立てる予定）" },
  new[]{ "Flag_Hall_Lit1", "広間：左の穴が灯った（直る演出の途中で立てる。見た目の切り替え用）" },
  new[]{ "Flag_Hall_Lit2", "広間：真ん中の穴が灯った（直る演出の途中で立てる。見た目の切り替え用）" },
  new[]{ "Flag_Hall_Lit3", "広間：右の穴が灯った（直る演出の途中で立てる。見た目の切り替え用）" },
  new[]{ "Flag_Hall_Stage1", "広間：楽器の下の段が動き出した（どれか 1 つ直した。下の色・大きな歯車・操作台の歯車・下の灯り・吹き抜けの蒸気）" },
  new[]{ "Flag_Hall_Stage2", "広間：楽器の中の段が動き出した（2 つ直した。中の色・中の歯車・中の灯り・壁の管を伝う光・管の口の蒸気）" },
  new[]{ "Flag_Hall_Stage3", "広間：楽器の上の段が動き出した（3 つ直した。上の色・上の歯車・上の灯り・上の管の口の蒸気。このあと一節鳴る）" },
  new[]{ "Flag_Hall_Sung", "広間：楽器が一節鳴った（全部直った演出の途中で立てる。見た目の切り替え用）" },
  new[]{ "Flag_Hall_AllDone", "広間：全部直った演出が終わった（シグルが奥の扉の先へ行った）" } }) {
  string path = "Assets/Data/Flags/" + f[0] + ".asset"; var a = UnityEditor.AssetDatabase.LoadAssetAtPath<GameFlag>(path);
  if (a == null) { a = UnityEngine.ScriptableObject.CreateInstance<GameFlag>(); UnityEditor.AssetDatabase.CreateAsset(a, path); }
  SetProp(a, "id", f[0]); SetProp(a, "memo", f[1]); SetProp(a, "saved", true); }
UnityEditor.AssetDatabase.SaveAssets();
return Log.ToString();
