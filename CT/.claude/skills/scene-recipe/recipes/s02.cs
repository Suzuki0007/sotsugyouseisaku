// S02「白い浜と歯車」（37 シーン案の E02）：雪の浜を歩く → 砂に埋もれた歯車と、消えかけた 2 人の足跡（大きく粗い父カイロス・小さいシグル）→ 奥で揺れて足跡が消え、ノアが下がる → S03
// 砂・海は北川さんの Suna・Umi。歯車は Haguruma.1〜3 を回して下を砂に埋める。調べると語り（この島に何があったか）
// @helpers
// @tiledmap
const int MW = 24, MH = 26;
Begin("S02", "白い浜", MW, MH, true, "白い廃墟", "昼", "雪");
// 絵：歯車の根もとの砂・足跡
System.Action<string, int, int, UnityEngine.Color32[]> SaveB = (n, w, h, px) => { var tex = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGBA32, false); tex.SetPixels32(px); tex.Apply(); string path = KARI + n + ".png";
  System.IO.File.WriteAllBytes(path, UnityEngine.ImageConversion.EncodeToPNG(tex)); UnityEngine.Object.DestroyImmediate(tex); UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
  var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path); imp.textureType = UnityEditor.TextureImporterType.Sprite; imp.spriteImportMode = UnityEditor.SpriteImportMode.Single; imp.spritePixelsPerUnit = 64; imp.filterMode = UnityEngine.FilterMode.Point; imp.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false;
  var st = new UnityEditor.TextureImporterSettings(); imp.ReadTextureSettings(st); st.spriteAlignment = (int)UnityEngine.SpriteAlignment.BottomCenter; imp.SetTextureSettings(st); imp.SaveAndReimport(); };
{ var src = new UnityEngine.Texture2D(2, 2); UnityEngine.ImageConversion.LoadImage(src, System.IO.File.ReadAllBytes("Assets/Images/Mapchip/Suna.1.png"));
  int w = 128, h = 36; var px = new UnityEngine.Color32[w * h];   // 歯車の手前に盛る砂（Suna.1 の色。ふちはでこぼこ、下はなじませる）
  for (int x = 0; x < w; x++) { float u = (x - 63.5f) / 63.5f; float top = 20f + 12f * UnityEngine.Mathf.Sqrt(UnityEngine.Mathf.Max(0f, 1f - u * u)) - 18f * u * u + 2.5f * UnityEngine.Mathf.Sin(x * 0.23f) + 1.5f * UnityEngine.Mathf.Sin(x * 0.61f); float bottom = 20f * u * u + 2f * UnityEngine.Mathf.Sin(x * 0.31f);
    for (int y = 0; y < h; y++) { if (y >= top || y < bottom) continue; UnityEngine.Color c = src.GetPixel(x % 64, y % 64); float k = y > top - 3f ? 1.05f : 1f; float a = UnityEngine.Mathf.Clamp01((y - bottom) / 8f) * UnityEngine.Mathf.Clamp01((1f - UnityEngine.Mathf.Abs(u)) * 10f);
      px[y * w + x] = new UnityEngine.Color(UnityEngine.Mathf.Min(1f, c.r * k), UnityEngine.Mathf.Min(1f, c.g * k), UnityEngine.Mathf.Min(1f, c.b * k), a); } }
  UnityEngine.Object.DestroyImmediate(src); SaveB("kari_s02_sand", w, h, px); }
// 足跡の絵：カイロス＝大きく、ふちが欠けた作業靴（かかとが別）。シグル＝ノアより小さく、細くそろった形。それぞれ消え具合 3 種類
for (int k = 0; k < 3; k++) { var rnd = new System.Random(11 + k); float wear = new[]{ 0.2f, 0.42f, 0.62f }[k];
  { int w = 20, h = 34; var px = new UnityEngine.Color32[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float sole = UnityEngine.Mathf.Pow((x - 9.5f) / 8.5f, 2) + UnityEngine.Mathf.Pow((y - 23f) / 10f, 2), heel = UnityEngine.Mathf.Pow((x - 9.5f) / 7f, 2) + UnityEngine.Mathf.Pow((y - 5f) / 5f, 2); float dd = UnityEngine.Mathf.Min(sole, heel) + (float)rnd.NextDouble() * 0.45f; if (dd < 1.05f && rnd.NextDouble() > wear && !(y > 14 && y % 5 == 0)) px[y * w + x] = new UnityEngine.Color32(104, 96, 96, (byte)(130 - k * 34)); } SaveB("kari_s02_print_kairos_" + (k + 1), w, h, px); }
  { int w = 7, h = 11; var px = new UnityEngine.Color32[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float dd = UnityEngine.Mathf.Pow((x - 3f) / 2.6f, 2) + UnityEngine.Mathf.Pow((y - 5f) / 5f, 2); if (dd < 1f && rnd.NextDouble() > wear * 0.8f) px[y * w + x] = new UnityEngine.Color32(96, 100, 122, (byte)(140 - k * 36)); } SaveB("kari_s02_print_sigle_" + (k + 1), w, h, px); } }


Cells("海", 0, MW - 1, 0, 3); Cells("外の地面", 0, MW - 1, 4, MH - 1);
const float CX = 12f;
Rect("海の白いかすみ", MW / 2f, 2f, MW, 4f, new UnityEngine.Color(0.94f, 0.96f, 1f, 0.6f), 3, null);
var boat = Pic("小舟（岸）", Spr("Assets/Images/Map/sunahama_hune.png"), CX + 2.6f, 4f, 50, 1f, null);
Spawn(CX, 6.6f);
int count = 0;
System.Action<int, float, float, float, float, float> Gear = (kind, x, y, size, angle, v) => {
  float rad = size * 0.5f, up = rad * (2f * v - 1f), chord = 2f * UnityEngine.Mathf.Sqrt(UnityEngine.Mathf.Max(0.05f, rad * rad - up * up));
  var root = NewGO(objs, "歯車 " + (++count), new UnityEngine.Vector3(x, y, 0f)); var sg = root.AddComponent<UnityEngine.Rendering.SortingGroup>(); sg.sortingOrder = 100;
  var g = NewGO(root.transform, "絵", new UnityEngine.Vector3(x, y + up, 0f)); g.transform.rotation = UnityEngine.Quaternion.Euler(0f, 0f, angle); g.transform.localScale = new UnityEngine.Vector3(size, size, 1f);
  var r = g.AddComponent<UnityEngine.SpriteRenderer>(); r.sprite = Spr("Assets/Images/Mapchip/Haguruma." + kind + ".png"); r.sharedMaterial = lit; r.sortingOrder = 0; r.maskInteraction = UnityEngine.SpriteMaskInteraction.VisibleInsideMask;
  var m = NewGO(root.transform, "地面より上だけ見せる", new UnityEngine.Vector3(x, y + size, 0f)); m.transform.localScale = new UnityEngine.Vector3(size * 1.6f, size * 2f, 1f); m.AddComponent<UnityEngine.SpriteMask>().sprite = Spr(WhitePath);
  var s = NewGO(root.transform, "根もとの砂", new UnityEngine.Vector3(x, y - 0.1f * UnityEngine.Mathf.Sqrt(size) - 0.12f, 0f)); s.transform.localScale = new UnityEngine.Vector3(chord * 0.72f, 0.55f + size * 0.16f, 1f); var sr = s.AddComponent<UnityEngine.SpriteRenderer>(); sr.sprite = Spr("Assets/Images/Mapchip/仮/kari_s02_sand.png"); sr.sharedMaterial = lit; sr.sortingOrder = 1;
  if (size < 1.1f) return;   // 小さな部品はまたげる
  var solid = NewGO(plan.walkArea.transform, "歯車の足元 " + count, new UnityEngine.Vector3(x, y + 0.1f, 0f)); var sb = solid.AddComponent<UnityEngine.BoxCollider2D>(); sb.isTrigger = true; sb.size = new UnityEngine.Vector2(chord * 0.95f, 0.4f); solid.AddComponent<WalkAreaExclude>(); };
// 大きい物（見せ場は左の半分埋もれた物と、奥の右の物）
Gear(1, 7.6f, 12.4f, 5.2f, 18f, 0.5f); Gear(1, 17.2f, 18.2f, 6.4f, 205f, 0.55f); Gear(1, 2.8f, 19.5f, 6f, 70f, 0.4f);
// 中くらい
Gear(2, 15.6f, 9.6f, 2.8f, 25f, 0.6f); Gear(3, 16.6f, 13.2f, 2.2f, -20f, 0.6f); Gear(2, 8.4f, 18.6f, 3.2f, 140f, 0.5f); Gear(1, 9.4f, 8.6f, 1.6f, 40f, 0.25f); Gear(1, 14.9f, 22.2f, 2.4f, 100f, 0.3f); Gear(3, 7.2f, 22f, 2.4f, 35f, 0.55f); Gear(1, 3.6f, 9.4f, 3f, 120f, 0.25f); Gear(2, 20.8f, 12f, 3.4f, 80f, 0.5f); Gear(3, 4f, 14.8f, 2f, 60f, 0.6f);
// 小さな部品
Gear(1, 14.4f, 11.6f, 0.8f, 30f, 0.5f); Gear(2, 10f, 15.2f, 0.9f, 200f, 0.6f); Gear(3, 14.3f, 15.6f, 1f, 80f, 0.65f); Gear(1, 10.1f, 20.6f, 0.8f, 10f, 0.3f); Gear(1, 13.9f, 8.2f, 0.7f, 75f, 0.4f);
// 足跡 2 人分：カイロス（大きく粗い・歩幅が広い・行きだけ・途中が抜ける）／シグル（小さい・行って戻る）。奥ほど・古いほど薄い
var trails = GO("足跡", CX, 14f, null);
{ var rnd = new System.Random(5); System.Action<string, float, float, float, bool, float> Print = (n, x, y, rot, flip, fade) => { if (rnd.NextDouble() < 0.28) return; int k = rnd.NextDouble() < 0.25 ? 1 : rnd.NextDouble() < 0.5 ? 2 : 3; var g = Pic("足跡（" + (n == "kairos" ? "大きい" : "小さい") + "）", K("kari_s02_print_" + n + "_" + k), x, y, 4, 1f, trails.transform); g.transform.rotation = UnityEngine.Quaternion.Euler(0f, 0f, rot); var r = g.GetComponent<UnityEngine.SpriteRenderer>(); r.flipY = flip; r.color = new UnityEngine.Color(1f, 1f, 1f, UnityEngine.Mathf.Clamp01(fade * (0.6f + 0.4f * (float)rnd.NextDouble()))); };
  for (int i = 0; i < 17; i++) { float y = 6.8f + i * 0.98f; if (i > 4 && i < 8) continue; Print("kairos", CX - 1.1f + UnityEngine.Mathf.Sin(i * 0.5f) * 0.5f + (i % 2 == 0 ? -0.24f : 0.24f) + (float)rnd.NextDouble() * 0.12f, y, (i % 2 == 0 ? 9f : -9f) + (float)rnd.NextDouble() * 8f, false, 1f - i * 0.03f); }
  for (int i = 0; i < 38; i++) { float y = 7.6f + i * 0.42f; Print("sigle", CX + 0.8f + UnityEngine.Mathf.Sin(i * 0.22f) * 0.2f + (i % 2 == 0 ? -0.08f : 0.08f), y, 0f, false, 0.9f - i * 0.012f); Print("sigle", CX + 1.35f + UnityEngine.Mathf.Sin(i * 0.2f + 1f) * 0.22f + (i % 2 == 0 ? -0.08f : 0.08f), y + 0.15f, 0f, true, 0.35f + i * 0.012f); } }
var gone = FadeOut(trails, 3.2f);

// 着いたとき
Open(2.5f); Se("仮/Se_kari_water_step"); Wait(1.6f); 
// 調べる（一言だけ。帯・寄りなし）
Look("大きな歯車", 8f, 11.4f, 4.6f, 1.8f, new[]{ "この島の機械は、\nむかし歌ったという。" });

Look("大きな足跡", CX - 1.2f, 9.4f, 1.4f, 2f, new[]{ "父の足跡に、よく似ていた。" });
Look("小さな足跡", CX + 1.1f, 13.6f, 1.4f, 2f, new[]{ "誰かが、何度もここへ通っている。" });

// 奥：足もとが揺れる → 一歩下がる → 足跡が砂に消える → 顔を上げる → S03
Seq("奥で揺れる → S03"); Bars(1.3f, null, 0.8f, true); Face(0); Wait(0.5f); Se("SE-05_Rumble/Se_rumble_long"); Shake(0.06f, 1.2f, true); Back(0f, -0.55f, 0.5f); Shake(0.26f, 3.2f, false); Go(gone, false); Face(1); Wait(2.4f); Face(0); Wait(1f); 
GoNext("S03", 2f);
Zone("奥の帯", CX, 21.6f, MW, 1f, 1, "");
Finish(); return Log.ToString();