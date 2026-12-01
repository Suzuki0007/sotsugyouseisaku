// S05・S06・S16 の仮の絵と仮の音（Docs/シーン制作プラン_S05_S06_S16.md 段階 0）。コードで描く（Assets/Images/Mapchip/仮/kari_*.png・Assets/SE/仮/kari_*.wav）。
// 小物のプリセット（Assets/Data/Map/小物/）も作る。アセットだけ（シーンは開かない）。何度流しても同じ。本物が届いたら同じ名前で上書きするか、プリセットの絵を差し替える
// @helpers
const string ImgDir = "Assets/Images/Mapchip/仮";
if (!UnityEditor.AssetDatabase.IsValidFolder(ImgDir)) UnityEditor.AssetDatabase.CreateFolder("Assets/Images/Mapchip", "仮");
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/SE/仮")) UnityEditor.AssetDatabase.CreateFolder("Assets/SE", "仮");
UnityEngine.Color32 C(int r, int g, int b, int a = 255) => new UnityEngine.Color32((byte)r, (byte)g, (byte)b, (byte)a);
// ---- 絵を描く道具（64px＝1 マス・足元が基準） ----
System.Func<string, int, int, System.Action<UnityEngine.Color32[], int, int>, UnityEngine.Sprite> Draw = (name, w, h, paint) => {
  string path = ImgDir + "/" + name + ".png";
  var px = new UnityEngine.Color32[w * h]; paint(px, w, h);
  var tex = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGBA32, false); tex.SetPixels32(px); tex.Apply();
  System.IO.File.WriteAllBytes(path, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
  UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
  var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
  imp.textureType = UnityEditor.TextureImporterType.Sprite; imp.spriteImportMode = UnityEditor.SpriteImportMode.Single;
  imp.spritePixelsPerUnit = 64; imp.filterMode = UnityEngine.FilterMode.Point; imp.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false;
  var st = new UnityEditor.TextureImporterSettings(); imp.ReadTextureSettings(st); st.spriteAlignment = (int)UnityEngine.SpriteAlignment.BottomCenter; imp.SetTextureSettings(st);
  imp.SaveAndReimport(); Log.Append("img ").Append(name).Append("\n");
  return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(path); };
System.Action<UnityEngine.Color32[], int, int, int, int, int, UnityEngine.Color32> R = (px, w, x0, y0, x1, y1, c) => {
  int h = px.Length / w; for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = c; };
// 楕円（中心 cx,cy・半径 rx,ry）。shade=true で下を暗く・上に光
System.Action<UnityEngine.Color32[], int, float, float, float, float, UnityEngine.Color32, bool> E = (px, w, cx, cy, rx, ry, c, shade) => {
  int h = px.Length / w;
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry; float d = dx * dx + dy * dy; if (d > 1f) continue;
    var cc = c; if (shade) { float k = dy < -0.45f ? 0.72f : (dy > 0.5f && dx < 0.1f ? 1.18f : 1f); if (d > 0.82f) k *= 0.6f;
      cc = new UnityEngine.Color32((byte)UnityEngine.Mathf.Min(255, c.r * k), (byte)UnityEngine.Mathf.Min(255, c.g * k), (byte)UnityEngine.Mathf.Min(255, c.b * k), c.a); }
    px[y * w + x] = cc; } };
System.Action<UnityEngine.Color32[], int, int, int, int, int, UnityEngine.Color32> Line = (px, w, x0, y0, x1, y1, c) => {
  int n = UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(x1 - x0), UnityEngine.Mathf.Abs(y1 - y0)); int h = px.Length / w;
  for (int i = 0; i <= n; i++) { int x = x0 + (x1 - x0) * i / UnityEngine.Mathf.Max(1, n), y = y0 + (y1 - y0) * i / UnityEngine.Mathf.Max(1, n); if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = c; } };

var stone = C(118, 114, 128); var stoneD = C(84, 80, 94); var stoneL = C(150, 146, 160);
var brass = C(196, 150, 72); var brassD = C(132, 96, 44); var brassL = C(236, 200, 120);
var gray = C(128, 128, 134); var grayD = C(88, 88, 94); var grayL = C(162, 162, 168);
var wood = C(122, 86, 58); var woodD = C(84, 58, 40); var woodL = C(150, 110, 76);
var cloth = C(160, 150, 190); var clothD = C(112, 104, 140); var paper = C(226, 218, 196); var ink = C(70, 80, 120);
var tile = C(176, 190, 204); var tileD = C(130, 144, 160); var water = C(120, 160, 210, 150); var waterL = C(190, 220, 250, 190);

// ---- S05 止まった歌の部屋 ----
// 台座（石。上に音楽生物が乗る）
var pedestal = Draw("kari_pedestal", 72, 40, (px, w, h) => { R(px, w, 4, 0, 67, 6, stoneD); R(px, w, 8, 6, 63, 30, stone); R(px, w, 4, 30, 67, 37, stoneL); R(px, w, 8, 12, 63, 13, stoneD); R(px, w, 8, 22, 63, 23, stoneD); });
// 壊れた音楽生物（灰色・ひび・目は閉じた線。真鍮の管が一本）／直った姿（真鍮色・目が開き、管が光る）
System.Action<UnityEngine.Color32[], int, bool> Creature = (px, w, ok) => {
  var body = ok ? brass : gray; var bodyD = ok ? brassD : grayD; var bodyL = ok ? brassL : grayL;
  E(px, w, 32, 26, 22, 20, body, true);                       // 胴（丸い）
  R(px, w, 18, 2, 22, 8, bodyD); R(px, w, 42, 2, 46, 8, bodyD); // 脚
  E(px, w, 32, 48, 10, 6, bodyL, false);                       // 頭の上の鐘（ラッパの口）
  E(px, w, 32, 49, 6, 3, ok ? C(255, 236, 170) : grayD, false);
  R(px, w, 30, 40, 34, 46, bodyD);                             // 首の管
  if (ok) { E(px, w, 25, 28, 3, 3, C(40, 30, 20), false); E(px, w, 39, 28, 3, 3, C(40, 30, 20), false); E(px, w, 26, 29, 1, 1, C(255, 250, 230), false); E(px, w, 40, 29, 1, 1, C(255, 250, 230), false); R(px, w, 29, 19, 35, 20, bodyD); }
  else { Line(px, w, 22, 28, 28, 27, C(50, 50, 56)); Line(px, w, 36, 27, 42, 28, C(50, 50, 56)); Line(px, w, 40, 40, 34, 30, C(60, 60, 66)); Line(px, w, 34, 30, 38, 22, C(60, 60, 66)); }
};
var creatureBroken = Draw("kari_creature_broken", 64, 60, (px, w, h) => Creature(px, w, false));
var creatureFixed = Draw("kari_creature_fixed", 64, 60, (px, w, h) => Creature(px, w, true));
// 部品 3 つ（小さな歯車・ねじ巻きの軸・鐘の舌）
var part1 = Draw("kari_part_gear", 24, 24, (px, w, h) => { E(px, w, 12, 12, 10, 10, brass, true); for (int i = 0; i < 8; i++) { float a = i * UnityEngine.Mathf.PI / 4f; int x = 12 + (int)(UnityEngine.Mathf.Cos(a) * 10), y = 12 + (int)(UnityEngine.Mathf.Sin(a) * 10); R(px, w, x - 1, y - 1, x + 1, y + 1, brassD); } E(px, w, 12, 12, 3, 3, C(40, 30, 20), false); });
var part2 = Draw("kari_part_spring", 24, 24, (px, w, h) => { R(px, w, 10, 2, 13, 21, brassD); for (int y = 4; y < 20; y += 4) R(px, w, 6, y, 17, y + 1, brass); R(px, w, 8, 20, 15, 23, brassL); });
var part3 = Draw("kari_part_clapper", 24, 24, (px, w, h) => { R(px, w, 11, 8, 12, 22, brassD); E(px, w, 12, 6, 5, 5, brassL, true); });
// 光だまり（崩れた天井から落ちる光。床に置く薄い円）
var lightPool = Draw("kari_light_pool", 128, 64, (px, w, h) => { for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float dx = (x - 64f) / 62f, dy = (y - 32f) / 30f; float d = dx * dx + dy * dy; if (d < 1f) px[y * w + x] = C(255, 240, 200, (int)(70 * (1f - d))); } });

// ---- S06 水の部屋 ----
var puddle = Draw("kari_puddle", 72, 28, (px, w, h) => { E(px, w, 36, 14, 34, 12, water, false); E(px, w, 30, 17, 14, 4, waterL, false); });
var basin = Draw("kari_basin", 64, 64, (px, w, h) => { R(px, w, 26, 0, 37, 30, tileD); E(px, w, 32, 40, 28, 14, tile, true); E(px, w, 32, 44, 20, 8, C(90, 110, 130), false); R(px, w, 30, 54, 34, 62, C(150, 150, 160)); R(px, w, 24, 60, 40, 63, C(150, 150, 160)); });
var toilet = Draw("kari_toilet", 48, 60, (px, w, h) => { R(px, w, 10, 0, 37, 24, tile); E(px, w, 24, 26, 20, 10, tile, true); E(px, w, 24, 28, 13, 5, C(80, 100, 120), false); R(px, w, 8, 36, 39, 58, tileD); R(px, w, 10, 38, 37, 56, tile); });
// ハーモニカの音楽生物（汚れ＝緑がかった茶・涙／きれい＝銀）
System.Action<UnityEngine.Color32[], int, bool> Harmonica = (px, w, clean) => {
  var b = clean ? C(196, 200, 210) : C(110, 112, 80); var bd = clean ? C(140, 144, 156) : C(74, 76, 52);
  R(px, w, 4, 6, 67, 26, b); R(px, w, 4, 6, 67, 8, bd); R(px, w, 4, 24, 67, 26, bd);
  for (int x = 8; x < 64; x += 6) R(px, w, x, 12, x + 2, 18, C(40, 40, 46));     // 穴
  E(px, w, 22, 30, 3, 3, clean ? C(40, 40, 50) : C(30, 30, 20), false); E(px, w, 48, 30, 3, 3, clean ? C(40, 40, 50) : C(30, 30, 20), false); // 目（上に乗る）
  if (!clean) { R(px, w, 21, 22, 22, 27, C(140, 190, 230)); R(px, w, 49, 21, 50, 27, C(140, 190, 230)); for (int i = 0; i < 18; i++) R(px, w, 6 + (i * 37) % 60, 7 + (i * 11) % 18, 7 + (i * 37) % 60, 8 + (i * 11) % 18, C(70, 84, 40)); }
  R(px, w, 10, 0, 13, 5, bd); R(px, w, 58, 0, 61, 5, bd);
};
var harmDirty = Draw("kari_harmonica_dirty", 72, 36, (px, w, h) => Harmonica(px, w, false));
var harmClean = Draw("kari_harmonica_clean", 72, 36, (px, w, h) => Harmonica(px, w, true));
var drop = Draw("kari_drop", 8, 12, (px, w, h) => { E(px, w, 4, 4, 3, 4, waterL, false); R(px, w, 3, 7, 4, 11, waterL); });

// ---- S16 休む部屋と作業場 ----
var bed = Draw("kari_bed", 64, 112, (px, w, h) => { R(px, w, 2, 0, 61, 7, woodD); R(px, w, 4, 8, 59, 100, C(214, 208, 196)); R(px, w, 2, 100, 61, 111, wood); R(px, w, 10, 82, 53, 96, C(236, 232, 224)); });
var blanket = Draw("kari_blanket", 60, 64, (px, w, h) => { R(px, w, 0, 0, 59, 63, cloth); R(px, w, 0, 58, 59, 63, clothD); for (int y = 6; y < 56; y += 10) R(px, w, 0, y, 59, y, clothD); });
var sleeper = Draw("kari_noah_sleeping", 40, 28, (px, w, h) => { E(px, w, 20, 14, 13, 12, C(236, 214, 140), true); R(px, w, 8, 0, 31, 6, C(236, 214, 140)); E(px, w, 20, 12, 10, 8, C(246, 226, 200), false); Line(px, w, 15, 12, 18, 12, C(60, 50, 40)); Line(px, w, 22, 12, 25, 12, C(60, 50, 40)); });
var jug = Draw("kari_jug", 28, 40, (px, w, h) => { E(px, w, 14, 14, 11, 13, C(150, 170, 190), true); R(px, w, 10, 26, 18, 36, C(150, 170, 190)); R(px, w, 8, 36, 20, 39, C(120, 140, 160)); E(px, w, 14, 24, 7, 2, waterL, false); });
var table = Draw("kari_side_table", 40, 36, (px, w, h) => { R(px, w, 4, 0, 7, 26, woodD); R(px, w, 32, 0, 35, 26, woodD); R(px, w, 0, 26, 39, 35, wood); R(px, w, 0, 33, 39, 35, woodL); });
var desk = Draw("kari_workdesk", 128, 72, (px, w, h) => { R(px, w, 6, 0, 13, 44, woodD); R(px, w, 114, 0, 121, 44, woodD); R(px, w, 0, 44, 127, 71, wood); R(px, w, 0, 68, 127, 71, woodL);
  R(px, w, 20, 52, 60, 66, paper); for (int y = 55; y < 64; y += 3) R(px, w, 24, y, 56, y, ink); E(px, w, 92, 58, 12, 7, brass, true); R(px, w, 70, 50, 74, 66, C(60, 60, 70)); });
var chairF = Draw("kari_chair_fallen_dark", 60, 30, (px, w, h) => { R(px, w, 0, 2, 32, 7, woodD); R(px, w, 26, 0, 31, 28, woodD); R(px, w, 33, 3, 59, 6, wood); R(px, w, 33, 20, 59, 23, wood); });
var dustSpr = Draw("kari_dust", 4, 4, (px, w, h) => { R(px, w, 1, 1, 2, 2, C(220, 210, 190, 220)); });

// ---- 小物のプリセット ----
const string Dir = "Assets/Data/Map/小物/";
System.Func<string, PropPreset> P = name => { var path = Dir + "小物_" + name + ".asset"; var p = UnityEditor.AssetDatabase.LoadAssetAtPath<PropPreset>(path);
  if (p == null) { p = UnityEngine.ScriptableObject.CreateInstance<PropPreset>(); UnityEditor.AssetDatabase.CreateAsset(p, path); } return p; };
System.Action<string, UnityEngine.Sprite, PropPreset.Kind, string, string, float, float> Pre = (n, s, k, th, memo, fw, fh) => {
  var p = P(n); p.sprite = s; p.kind = k; p.themes = th; p.memo = memo; p.randomFlip = false; p.scaleMin = 1f; p.scaleMax = 1f; p.shadeJitter = 0.05f;
  p.shadow = k != PropPreset.Kind.Wall; p.shadowStrength = 0.28f; p.footWidth = fw; p.footHeight = fh; p.hasLight = false; p.color = UnityEngine.Color.white; p.swingAngle = 0f; UnityEditor.EditorUtility.SetDirty(p); };
Pre("台座", pedestal, PropPreset.Kind.Standing, "止まった歌の部屋", "音楽生物を乗せる石の台座（仮）", 0.9f, 0.5f);
Pre("洗面台", basin, PropPreset.Kind.Standing, "水の部屋", "タイルの洗面台（仮）", 0.8f, 0.3f);
Pre("便器", toilet, PropPreset.Kind.Standing, "水の部屋", "（仮）", 0.8f, 0.3f);
Pre("水たまり", puddle, PropPreset.Kind.Flat, "水の部屋", "床の水たまり。音の見える揺れの輪を出す場所に", 1f, 1f);
Pre("ベッド", bed, PropPreset.Kind.Standing, "休む部屋", "木のベッド（仮）", 0.95f, 0.85f);
Pre("水差し", jug, PropPreset.Kind.Standing, "休む部屋", "水面が揺れで震える（揺れで知らせる）", 0.6f, 0.3f);
Pre("小さな机", table, PropPreset.Kind.Standing, "休む部屋", "（仮）", 0.9f, 0.4f);
Pre("作業机", desk, PropPreset.Kind.Standing, "作業場", "カイロスの作業机。設計図・音叉（仮）", 0.95f, 0.4f);
Pre("倒れた椅子（暗い）", chairF, PropPreset.Kind.Flat, "作業場", "（仮）", 1f, 1f);
UnityEditor.AssetDatabase.SaveAssets();

// ---- 仮の音（コードで作る） ----
System.Func<string, float, System.Func<float, float>, bool, float, SeData> Snd = (name, seconds, f, loop, vol) => {
  string wav = "Assets/SE/仮/" + name + ".wav"; int rate = 44100; int len = (int)(rate * seconds);
  using (var fs = new System.IO.FileStream(wav, System.IO.FileMode.Create)) using (var bw = new System.IO.BinaryWriter(fs)) {
    bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); bw.Write(36 + len * 2); bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(rate); bw.Write(rate * 2); bw.Write((short)2); bw.Write((short)16);
    bw.Write(System.Text.Encoding.ASCII.GetBytes("data")); bw.Write(len * 2);
    for (int i = 0; i < len; i++) bw.Write((short)UnityEngine.Mathf.Clamp(f(i / (float)rate) * 30000f, -32000f, 32000f)); }
  UnityEditor.AssetDatabase.ImportAsset(wav, UnityEditor.ImportAssetOptions.ForceUpdate);
  string sePath = "Assets/SE/仮/Se_" + name + ".asset"; var se = UnityEditor.AssetDatabase.LoadAssetAtPath<SeData>(sePath);
  if (se == null) { se = UnityEngine.ScriptableObject.CreateInstance<SeData>(); UnityEditor.AssetDatabase.CreateAsset(se, sePath); }
  var so = new UnityEditor.SerializedObject(se); var clips = so.FindProperty("clips"); clips.arraySize = 1; clips.GetArrayElementAtIndex(0).objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>(wav);
  so.FindProperty("volume").floatValue = vol; so.FindProperty("loop").boolValue = loop; so.FindProperty("spatialBlend").floatValue = 0f; so.FindProperty("pitchMin").floatValue = 1f; so.FindProperty("pitchMax").floatValue = 1f; so.FindProperty("minInterval").floatValue = 0f;
  so.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(se); Log.Append("snd ").Append(sePath).Append("\n"); return se; };
float TAU = UnityEngine.Mathf.PI * 2f;
var rnd = new System.Random(7);
// ハーモニカの泣き声（4 秒ループ。0.3・1.6・2.9 秒にしゃくり上げ＝音の見える揺れの時刻と同じ）
Snd("kari_cry_harmonica", 4f, t => {
  float v = 0f; foreach (float s0 in new[]{ 0.3f, 1.6f, 2.9f }) { float u = t - s0; if (u < 0f || u > 1.1f) continue;
    float env = UnityEngine.Mathf.Sin(UnityEngine.Mathf.Clamp01(u / 1.1f) * UnityEngine.Mathf.PI) * (1f - u * 0.5f);
    float fr = 523f * (1f - u * 0.12f) + UnityEngine.Mathf.Sin(u * 38f) * 6f;
    v += env * (UnityEngine.Mathf.Sin(TAU * fr * t) * 0.5f + UnityEngine.Mathf.Sin(TAU * fr * 1.5f * t) * 0.25f + (float)(rnd.NextDouble() - 0.5) * 0.12f); }
  return v * 0.35f; }, true, 0.7f);
// 水滴（短い）
Snd("kari_drip", 0.25f, t => UnityEngine.Mathf.Sin(TAU * (1400f - t * 2600f) * t) * UnityEngine.Mathf.Exp(-t * 26f) * 0.4f, false, 0.45f);
// 遠くの足音（3 歩。こもった低い音）
Snd("kari_far_steps", 2.2f, t => { float v = 0f; foreach (float s0 in new[]{ 0.1f, 0.8f, 1.5f }) { float u = t - s0; if (u < 0f || u > 0.25f) continue; v += UnityEngine.Mathf.Sin(TAU * 90f * u) * UnityEngine.Mathf.Exp(-u * 22f); } return v * 0.45f; }, false, 0.6f);
// はめる音（カチッ）
Snd("kari_snap", 0.18f, t => ((float)(rnd.NextDouble() - 0.5) * 0.9f + UnityEngine.Mathf.Sin(TAU * 2200f * t) * 0.4f) * UnityEngine.Mathf.Exp(-t * 60f), false, 0.6f);
// こする音（短いノイズ）
Snd("kari_rub", 0.35f, t => (float)(rnd.NextDouble() - 0.5) * UnityEngine.Mathf.Sin(UnityEngine.Mathf.Clamp01(t / 0.35f) * UnityEngine.Mathf.PI) * 0.5f, false, 0.5f);
// 澄んだ一音（泣き止んだあと）
Snd("kari_one_note", 2.5f, t => (UnityEngine.Mathf.Sin(TAU * 659f * t) + 0.3f * UnityEngine.Mathf.Sin(TAU * 1318f * t)) * UnityEngine.Mathf.Exp(-t * 1.6f) * 0.35f, false, 0.6f);
UnityEditor.AssetDatabase.SaveAssets();
return Log.ToString();
