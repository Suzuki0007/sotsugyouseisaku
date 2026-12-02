// シーンの作業台 段階 2 のアセット（Docs/プランナーがシーンを作る道具のプラン.md）。アセットだけ（シーンは開かない）。何度流しても同じ。
// 設計図のマス「水」「穴」（パレット「設計図」にも足す）・仮の水の絵とタイル・仮の水の足音・見た目の決まり 2 つ・飾りの筆 3 つ
// @helpers
const string ImgDir = "Assets/Images/Mapchip/仮";
const string PlanDir = "Assets/Images/Mapchip/設計図";
const string RulesDir = "Assets/Data/Map/見た目の決まり";
const string BrushDir = "Assets/Data/Map/飾りの筆";
foreach (var d in new[]{ new[]{"Assets/Data/Map", "見た目の決まり"}, new[]{"Assets/Data/Map", "飾りの筆"}, new[]{"Assets/Images/Mapchip", "仮"}, new[]{"Assets/SE", "仮"} })
  if (!UnityEditor.AssetDatabase.IsValidFolder(d[0] + "/" + d[1])) UnityEditor.AssetDatabase.CreateFolder(d[0], d[1]);
System.Func<string, UnityEngine.Object> A = path => { var o = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path); if (o == null) throw new System.Exception("no asset " + path); return o; };
System.Func<string, UnityEngine.Tilemaps.TileBase> T = n => (UnityEngine.Tilemaps.TileBase)A("Assets/Images/Mapchip/" + n + ".asset");

// ---------------- 仮の水の絵（64px・1 マス・中心が基準。薄い青に細いさざ波）とタイル ----------------
string waterPng = ImgDir + "/kari_water.png";
{ int N = 64; var px = new UnityEngine.Color32[N * N];
  for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) {
    float w = UnityEngine.Mathf.Sin((x * 0.35f) + UnityEngine.Mathf.Sin(y * 0.21f) * 2.0f + y * 0.5f);
    byte a = (byte)(w > 0.92f ? 210 : 150);
    byte v = (byte)(w > 0.92f ? 255 : 230);
    px[y * N + x] = new UnityEngine.Color32(v, v, 255, a); }
  var tex = new UnityEngine.Texture2D(N, N, UnityEngine.TextureFormat.RGBA32, false); tex.SetPixels32(px); tex.Apply();
  System.IO.File.WriteAllBytes(waterPng, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
  UnityEditor.AssetDatabase.ImportAsset(waterPng, UnityEditor.ImportAssetOptions.ForceUpdate);
  var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(waterPng);
  imp.textureType = UnityEditor.TextureImporterType.Sprite; imp.spriteImportMode = UnityEditor.SpriteImportMode.Single;
  imp.spritePixelsPerUnit = 64; imp.filterMode = UnityEngine.FilterMode.Point; imp.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false;
  imp.SaveAndReimport(); }
string waterTilePath = ImgDir + "/kari_water_tile.asset";
var waterTile = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.Tile>(waterTilePath);
if (waterTile == null) { waterTile = UnityEngine.ScriptableObject.CreateInstance<UnityEngine.Tilemaps.Tile>(); UnityEditor.AssetDatabase.CreateAsset(waterTile, waterTilePath); }
waterTile.sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(waterPng); waterTile.color = UnityEngine.Color.white; UnityEditor.EditorUtility.SetDirty(waterTile);
Log.Append("water tile ").Append(waterTilePath).Append("\n");

// ---------------- 仮の水の足音（ぴちゃっ：短いノイズを水っぽく） ----------------
SeData waterStep;
{ string wav = "Assets/SE/仮/kari_water_step.wav"; int rate = 44100; int len = (int)(rate * 0.22f); var rnd = new System.Random(7);
  using (var fs = new System.IO.FileStream(wav, System.IO.FileMode.Create)) using (var bw = new System.IO.BinaryWriter(fs)) {
    bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); bw.Write(36 + len * 2); bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(rate); bw.Write(rate * 2); bw.Write((short)2); bw.Write((short)16);
    bw.Write(System.Text.Encoding.ASCII.GetBytes("data")); bw.Write(len * 2);
    float lp = 0f;
    for (int i = 0; i < len; i++) { float t = i / (float)rate; float n = (float)(rnd.NextDouble() * 2 - 1); lp += (n - lp) * 0.25f;
      float env = UnityEngine.Mathf.Exp(-t * 22f); float bloop = UnityEngine.Mathf.Sin(2 * UnityEngine.Mathf.PI * (900f - 1800f * t) * t) * UnityEngine.Mathf.Exp(-t * 30f) * 0.4f;
      bw.Write((short)UnityEngine.Mathf.Clamp((lp * env * 0.7f + bloop) * 26000f, -32000f, 32000f)); } }
  UnityEditor.AssetDatabase.ImportAsset(wav, UnityEditor.ImportAssetOptions.ForceUpdate);
  string sePath = "Assets/SE/仮/Se_kari_water_step.asset"; waterStep = UnityEditor.AssetDatabase.LoadAssetAtPath<SeData>(sePath);
  if (waterStep == null) { waterStep = UnityEngine.ScriptableObject.CreateInstance<SeData>(); UnityEditor.AssetDatabase.CreateAsset(waterStep, sePath); }
  var so = new UnityEditor.SerializedObject(waterStep); var clips = so.FindProperty("clips"); clips.arraySize = 1; clips.GetArrayElementAtIndex(0).objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>(wav);
  so.FindProperty("volume").floatValue = 0.5f; so.FindProperty("loop").boolValue = false; so.FindProperty("spatialBlend").floatValue = 0f; so.FindProperty("pitchMin").floatValue = 0.92f; so.FindProperty("pitchMax").floatValue = 1.08f; so.FindProperty("minInterval").floatValue = 0.08f;
  so.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(waterStep); Log.Append("snd ").Append(sePath).Append("\n"); }

// ---------------- 設計図のマス「水」「穴」 ----------------
var planSprite = (UnityEngine.Sprite)new UnityEditor.SerializedObject(A(PlanDir + "/設計図_部屋の床.asset")).FindProperty("sprite").objectReferenceValue;
System.Func<string, PlanKind, UnityEngine.Color, PlanTile> PT = (n, k, c) => {
  string path = PlanDir + "/設計図_" + n + ".asset"; var t = UnityEditor.AssetDatabase.LoadAssetAtPath<PlanTile>(path);
  if (t == null) { t = UnityEngine.ScriptableObject.CreateInstance<PlanTile>(); UnityEditor.AssetDatabase.CreateAsset(t, path); }
  t.Setup(k, c, planSprite); UnityEditor.EditorUtility.SetDirty(t); Log.Append("plan tile ").Append(n).Append("\n"); return t; };
var pWater = PT("水", PlanKind.Water, new UnityEngine.Color(0.2f, 0.55f, 1.0f, 0.45f));
var pHole = PT("穴", PlanKind.Hole, new UnityEngine.Color(0.1f, 0.1f, 0.1f, 0.6f));
// パレット「設計図」にも足す（並んでいる一番右の隣）
{ string pal = PlanDir + "/設計図.prefab"; var root = UnityEditor.PrefabUtility.LoadPrefabContents(pal);
  try { var tm = root.GetComponentInChildren<UnityEngine.Tilemaps.Tilemap>(); tm.CompressBounds(); var b = tm.cellBounds;
    bool hasW = false, hasH = false; foreach (var c in b.allPositionsWithin) { var t = tm.GetTile(c); if (t == pWater) hasW = true; if (t == pHole) hasH = true; }
    int x = b.xMax; if (!hasW) { tm.SetTile(new UnityEngine.Vector3Int(x, b.yMin, 0), pWater); x++; } if (!hasH) tm.SetTile(new UnityEngine.Vector3Int(x, b.yMin, 0), pHole);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, pal); Log.Append("palette: water ").Append(!hasW).Append(" hole ").Append(!hasH).Append("\n"); }
  finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); } }

// ---------------- 見た目の決まり ----------------
System.Func<string, MapLookRules> Rules = n => { string path = RulesDir + "/見た目の決まり_" + n + ".asset"; var r = UnityEditor.AssetDatabase.LoadAssetAtPath<MapLookRules>(path);
  if (r == null) { r = UnityEngine.ScriptableObject.CreateInstance<MapLookRules>(); UnityEditor.AssetDatabase.CreateAsset(r, path); } return r; };
System.Action<MapLookRules> Common = r => {
  r.floors = new System.Collections.Generic.List<MapLookRules.Variant>{ new MapLookRules.Variant{ tile = T("Yuka_ランダム反転"), weight = 1f } };
  r.grounds = new System.Collections.Generic.List<MapLookRules.Variant>{ new MapLookRules.Variant{ tile = T("Suna_ランダム反転"), weight = 1f } };
  r.seaTile = T("Umi_ランダム反転"); r.shoreDown = T("Umi.2"); r.shoreUp = T("Umi.2_海が上"); r.shoreLeft = T("Umi.2_海が左"); r.shoreRight = T("Umi.2_海が右");
  r.shadeLight = T("影_薄い"); r.shadeDark = T("影_濃い"); r.pileTile = T("Suna_ランダム反転");
  r.waterTile = waterTile; r.waterStep = waterStep; };
{ var r = Rules("塔の中"); Common(r); r.wallStyle = (WallStyle)A("Assets/Data/Map/壁の素材_塔の中.asset");
  r.memo = "塔の中の部屋（壁は塔の中・床は Yuka）。床の柄違いが届いたら「床・地面」の柄違いに足す。水の絵と水の足音は仮（kari_water・Se_kari_water_step）";
  r.waterColor = new UnityEngine.Color(0.55f, 0.7f, 0.9f, 0.55f); UnityEditor.EditorUtility.SetDirty(r); }
{ var r = Rules("石（浜辺・遺跡）"); Common(r); r.wallStyle = (WallStyle)A("Assets/Data/Map/壁の素材_石.asset");
  r.memo = "外の浜辺・遺跡（壁は石）。水の絵と水の足音は仮";
  r.waterColor = new UnityEngine.Color(0.6f, 0.8f, 0.85f, 0.6f); UnityEditor.EditorUtility.SetDirty(r); }

// ---------------- 飾りの筆 ----------------
System.Func<string, PropPreset> Pre = n => (PropPreset)A("Assets/Data/Map/小物/小物_" + n + ".asset");
System.Action<string, UnityEngine.Color, DecorBrush.Where, float, float, object[][]> Brush = (n, c, where, density, avoid, props) => {
  string path = BrushDir + "/飾りの筆_" + n + ".asset"; var b = UnityEditor.AssetDatabase.LoadAssetAtPath<DecorBrush>(path);
  if (b == null) { b = UnityEngine.ScriptableObject.CreateInstance<DecorBrush>(); UnityEditor.AssetDatabase.CreateAsset(b, path); }
  b.displayName = n; b.color = c; b.sprite = planSprite; b.where = where; b.density = density; b.avoid = avoid;
  b.props = new System.Collections.Generic.List<DecorBrush.Entry>();
  foreach (var p in props) b.props.Add(new DecorBrush.Entry{ preset = Pre((string)p[0]), weight = (float)p[1] });
  UnityEditor.EditorUtility.SetDirty(b); Log.Append("brush ").Append(n).Append("\n"); };
Brush("散らかり", new UnityEngine.Color(0.95f, 0.6f, 0.2f, 0.35f), DecorBrush.Where.Anywhere, 0.15f, 1.5f,
  new[]{ new object[]{ "がれき", 3f }, new object[]{ "割れた板", 0.4f }, new object[]{ "歯車（転がる）", 1f }, new object[]{ "倒れた椅子", 0.4f } });
Brush("壁ぎわの家具", new UnityEngine.Color(0.6f, 0.35f, 0.9f, 0.35f), DecorBrush.Where.BackWall, 0.3f, 1.5f,
  new[]{ new object[]{ "本棚", 2f }, new object[]{ "作業机", 1f }, new object[]{ "歯車（立てる）", 0.6f } });
Brush("水たまり", new UnityEngine.Color(0.3f, 0.7f, 1.0f, 0.35f), DecorBrush.Where.Anywhere, 0.12f, 1.0f,
  new[]{ new object[]{ "水たまり", 1f } });

UnityEditor.AssetDatabase.SaveAssets();
return Log.ToString();
