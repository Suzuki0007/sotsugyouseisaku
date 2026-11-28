// 2026-11-29 に届いたマップチップ 11 枚（スチームパンクの飾り・配管・本棚・崩れた壁など）の取り込みの仕上げ（アセットだけ。シーンは開かない）。何度流しても同じ
// @helpers
// 前提：画像は Assets/Images/Mapchip/ にコピー済み（名前は今のチップに合わせて「名前.番号」：Haikan_1.png → Haikan.1.png）。取り込みの決まり（PPU 64・Point・圧縮なし）は初めての取り込みでかかる。
// 1) 2 マスの配管 Haikan.1・Haikan.2 を 1 マスずつにも切る（全体の絵も残す）
// 2) 足元で立つ物（本棚 Hontana.1・割れた板 Object.1）は、足元を基準（ピボット）にする
// 3) 1 マスのタイルを作る（向き違いは反転で：崩れた壁の左右・手すりの左端）。配管のつながる向きの違いは、次の段階の「つながるタイル」で作る
// 4) パレット Mapchip の下の段（-9・-10）に足す（-8 段はつながるタイル＝レシピ mapchip_connect_tiles）
// 5) 継ぎ目の対策（MapchipSeamFix：取り込み設定をそろえ直し、アトラスに入れ直す）
const string Dir = "Assets/Images/Mapchip/";
const string Palette = "Assets/Images/Mapchip/Mapchip.prefab";
UnityEditor.AssetDatabase.Refresh();

System.Func<string, UnityEditor.TextureImporter> Imp = n => {
  var i = UnityEditor.AssetImporter.GetAtPath(Dir + n + ".png") as UnityEditor.TextureImporter;
  if (i == null) throw new System.Exception("no image " + n + "（先に Assets/Images/Mapchip/ にコピーする）"); return i; };

// ---- 1) 配管を 1 マスずつに切る（Multiple。全体の絵＋左右のマス。ID は名前で使い回す＝流し直してもタイルの参照が切れない） ----
System.Action<string, string[], UnityEngine.Rect[]> Slice = (n, names, rects) => {
  var imp = Imp(n);
  if (imp.spriteImportMode != UnityEditor.SpriteImportMode.Multiple) { imp.spriteImportMode = UnityEditor.SpriteImportMode.Multiple; imp.SaveAndReimport(); }
  var f = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories(); f.Init();
  var dp = f.GetSpriteEditorDataProviderFromObject(imp); dp.InitSpriteEditorDataProvider();
  var old = dp.GetSpriteRects();
  var list = new System.Collections.Generic.List<UnityEditor.SpriteRect>();
  for (int i = 0; i < names.Length; i++) {
    var sr = new UnityEditor.SpriteRect(); sr.name = names[i]; sr.rect = rects[i];   // 新しい SpriteRect は ID を自分で作る
    sr.alignment = UnityEngine.SpriteAlignment.Center; sr.pivot = new UnityEngine.Vector2(0.5f, 0.5f);
    foreach (var o in old) if (o.name == names[i]) sr.spriteID = o.spriteID;   // 前からある名前は ID を使い回す
    list.Add(sr); }
  dp.SetSpriteRects(list.ToArray());
  var nm = dp.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider>();
  if (nm != null) { var pairs = new System.Collections.Generic.List<UnityEditor.SpriteNameFileIdPair>(); foreach (var s in list) pairs.Add(new UnityEditor.SpriteNameFileIdPair(s.name, s.spriteID)); nm.SetNameFileIdPairs(pairs); }
  dp.Apply(); imp.SaveAndReimport();
  Log.Append("slice ").Append(n).Append(" → ").Append(string.Join(", ", names)).Append("\n"); };
var whole = new UnityEngine.Rect(0, 0, 128, 64); var left = new UnityEngine.Rect(0, 0, 64, 64); var right = new UnityEngine.Rect(64, 0, 64, 64);
Slice("Haikan.1", new[]{ "Haikan.1", "Haikan.1_左", "Haikan.1_右" }, new[]{ whole, left, right });          // まっすぐの管＋大きなバルブ（2 マス）
Slice("Haikan.2", new[]{ "Haikan.2", "Haikan.2_曲がり", "Haikan.2_まっすぐ" }, new[]{ whole, left, right });   // 左マス＝右と下につながる曲がり、右マス＝横のまっすぐ

// ---- 2) 足元を基準に（立つ物。上の透明な所は残す＝絵の大きさは変えない） ----
System.Action<string, UnityEngine.Vector2> Pivot = (n, pv) => {
  var imp = Imp(n); var s = new UnityEditor.TextureImporterSettings(); imp.ReadTextureSettings(s);
  if (s.spriteAlignment == (int)UnityEngine.SpriteAlignment.Custom && (s.spritePivot - pv).sqrMagnitude < 1e-6f) { Log.Append("pivot ").Append(n).Append(" same\n"); return; }
  s.spriteAlignment = (int)UnityEngine.SpriteAlignment.Custom; s.spritePivot = pv; imp.SetTextureSettings(s); imp.SaveAndReimport();
  Log.Append("pivot ").Append(n).Append(" = ").Append(pv).Append("\n"); };
Pivot("Hontana.1", new UnityEngine.Vector2(0.5f, 0f));            // 本棚：絵の下の端＝足元（上 52px は透明）
Pivot("Object.1", new UnityEngine.Vector2(0.5f, 6f / 128f));      // 割れた板：絵のある一番下（下 6px は透明）

// ---- 3) タイル ----
System.Func<string, UnityEngine.Sprite> Spr = n => {
  int c = n.IndexOf(':'); string file = c < 0 ? n : n.Substring(0, c), sub = c < 0 ? n : n.Substring(c + 1);
  foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(Dir + file + ".png")) { var s = o as UnityEngine.Sprite; if (s != null && s.name == sub) return s; }
  throw new System.Exception("no sprite " + n); };
System.Func<string, string, UnityEngine.Matrix4x4, UnityEngine.Tilemaps.Tile> MakeTile = (src, name, m) => {
  var path = Dir + name + ".asset";
  var t = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.Tile>(path);
  if (t == null) { t = UnityEngine.ScriptableObject.CreateInstance<UnityEngine.Tilemaps.Tile>(); UnityEditor.AssetDatabase.CreateAsset(t, path); }
  t.sprite = Spr(src); t.transform = m; t.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
  t.flags = UnityEngine.Tilemaps.TileFlags.LockColor | UnityEngine.Tilemaps.TileFlags.LockTransform;
  UnityEditor.EditorUtility.SetDirty(t); Log.Append("tile ").Append(name).Append("\n"); return t; };
var id = UnityEngine.Matrix4x4.identity; var flipX = UnityEngine.Matrix4x4.Scale(new UnityEngine.Vector3(-1, 1, 1));
// バルブの 2 マスは「つながるタイル」（レシピ mapchip_connect_tiles。11-29 段階 3）で作る
var pStraight = MakeTile("Haikan.2:Haikan.2_まっすぐ", "配管_横", id);
var pBendRD = MakeTile("Haikan.2:Haikan.2_曲がり", "配管_曲がり（右と下）", id);
var pBendUR = MakeTile("Haikan.3", "配管_曲がり（上と右）", id);
var wallR = MakeTile("Kabe.3", "Kabe.3_右が崩れ", id);
var wallL = MakeTile("Kabe.3", "Kabe.3_左が崩れ", flipX);
var window = MakeTile("Mado.1", "Mado.1_窓", id);
var rail = MakeTile("Saku.1", "Saku.1_手すり", id);
var railR = MakeTile("Saku.2", "Saku.2_手すりの右端", id);
var railL = MakeTile("Saku.2", "Saku.2_手すりの左端", flipX);
UnityEditor.AssetDatabase.SaveAssets();

// ---- 4) パレットの下の段（今あるタイルは動かさない） ----
var root = UnityEditor.PrefabUtility.LoadPrefabContents(Palette);
var tm = root.GetComponentInChildren<UnityEngine.Tilemaps.Tilemap>();
System.Action<int, UnityEngine.Tilemaps.TileBase[]> Row = (y, tiles) => { for (int i = 0; i < tiles.Length; i++) tm.SetTile(new UnityEngine.Vector3Int(-1 + i, y, 0), tiles[i]); };
Row(-10, new UnityEngine.Tilemaps.TileBase[]{ pStraight, pBendRD, pBendUR });   // 1 枚ずつ手で選ぶ配管（ふだんは -8 段の「配管（つながる）」で塗る）
Row(-9, new UnityEngine.Tilemaps.TileBase[]{ wallL, wallR, window, railL, rail, railR });
tm.CompressBounds();
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, Palette);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
Log.Append("palette rows -9..-10 set\n");

// ---- 5) 継ぎ目の対策（取り込み設定とアトラス） ----
Log.Append(MapchipSeamFix.Fix()).Append("\n");

// ---- 確かめ：絵ごとの大きさ・PPU・ピボット ----
foreach (var n in new[]{ "Haguruma.3", "Haikan.1", "Haikan.2", "Haikan.3", "Hontana.1", "Kabe.3", "Mado.1", "Object.1", "Ranpu.1", "Saku.1", "Saku.2" }) {
  var imp = Imp(n);
  foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(Dir + n + ".png")) { var s = o as UnityEngine.Sprite; if (s == null) continue;
    Log.Append("sprite ").Append(s.name).Append(" rect=").Append(s.rect.width).Append("x").Append(s.rect.height).Append(" ppu=").Append(s.pixelsPerUnit)
       .Append(" pivot=").Append((s.pivot.x / s.rect.width).ToString("0.###")).Append(",").Append((s.pivot.y / s.rect.height).ToString("0.###"))
       .Append(" filter=").Append(imp.filterMode).Append(" comp=").Append(imp.textureCompression).Append("\n"); } }
return Log.ToString();
