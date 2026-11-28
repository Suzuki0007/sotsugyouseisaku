// マップの土台（設計図）のアセット：設計図のマスの絵・設計図のマス 9 種・壁の素材「石」・パレット「設計図」（アセットだけ。シーンは開かない）。何度流しても同じ（GUID は変わらない）
// @helpers
const string Dir = "Assets/Images/Mapchip/設計図/";
const string Chip = "Assets/Images/Mapchip/";
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Images/Mapchip/設計図")) UnityEditor.AssetDatabase.CreateFolder("Assets/Images/Mapchip", "設計図");
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Data/Map")) UnityEditor.AssetDatabase.CreateFolder("Assets/Data", "Map");

// ---- 設計図のマスの絵（白い四角＋ふち。色はタイルの色で付ける） ----
var spritePath = Dir + "設計図のマス.png";
if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(spritePath) == null) {
  var tex = new UnityEngine.Texture2D(64, 64, UnityEngine.TextureFormat.RGBA32, false);
  for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) {
    bool edge = x < 2 || y < 2 || x > 61 || y > 61;
    tex.SetPixel(x, y, edge ? new UnityEngine.Color(0.55f, 0.55f, 0.55f, 1f) : UnityEngine.Color.white); }
  tex.Apply();
  System.IO.File.WriteAllBytes(spritePath, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
  UnityEditor.AssetDatabase.ImportAsset(spritePath);
  Log.Append("made ").Append(spritePath).Append("\n"); }
var sq = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(spritePath);
if (sq == null) throw new System.Exception("no sprite " + spritePath);

// ---- 設計図のマス ----
System.Func<PlanKind, string, UnityEngine.Color, PlanTile> P = (k, n, c) => {
  var path = Dir + "設計図_" + n + ".asset";
  var t = UnityEditor.AssetDatabase.LoadAssetAtPath<PlanTile>(path);
  if (t == null) { t = UnityEngine.ScriptableObject.CreateInstance<PlanTile>(); UnityEditor.AssetDatabase.CreateAsset(t, path); }
  c.a = 0.5f; t.Setup(k, c, sq); UnityEditor.EditorUtility.SetDirty(t); Log.Append("plan tile ").Append(n).Append("\n"); return t; };
var tSea = P(PlanKind.Sea, "海", new UnityEngine.Color(0.15f, 0.45f, 1f));
var tGround = P(PlanKind.Ground, "外の地面", new UnityEngine.Color(1f, 0.85f, 0.4f));
var tPath = P(PlanKind.Path, "道", new UnityEngine.Color(0.65f, 0.65f, 0.65f));
var tRoom = P(PlanKind.Room, "部屋の床", new UnityEngine.Color(0.3f, 0.9f, 0.35f));
var tDoor = P(PlanKind.Door, "扉", new UnityEngine.Color(0.1f, 1f, 1f));
var tCrumble = P(PlanKind.Crumble, "崩れ", new UnityEngine.Color(1f, 0.55f, 0.1f));
var tFrag = P(PlanKind.Fragment, "壁のかけら", new UnityEngine.Color(0.75f, 0.2f, 0.25f));
var tExit = P(PlanKind.Exit, "つなぎ", new UnityEngine.Color(1f, 0.3f, 1f));
var tPile = P(PlanKind.Pile, "積もる物", new UnityEngine.Color(1f, 1f, 1f));

// ---- 壁の素材「石」（今の Kabe.1・Kabe.2・Kabe.3） ----
{ var path = "Assets/Data/Map/壁の素材_石.asset";
  var s = UnityEditor.AssetDatabase.LoadAssetAtPath<WallStyle>(path);
  if (s == null) { s = UnityEngine.ScriptableObject.CreateInstance<WallStyle>(); UnityEditor.AssetDatabase.CreateAsset(s, path); }
  System.Func<string, UnityEngine.Tilemaps.TileBase> T = n => { var t = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.TileBase>(Chip + n + ".asset"); if (t == null) throw new System.Exception("no tile " + n); return t; };
  s.face = T("Kabe.1"); s.faceRows = 2;
  s.rimDown = T("Kabe.2"); s.rimUp = T("Kabe.2_縁が上"); s.rimLeft = T("Kabe.2_縁が左"); s.rimRight = T("Kabe.2_縁が右");
  s.crumbleRight = T("Kabe.3_右が崩れ"); s.crumbleLeft = T("Kabe.3_左が崩れ");
  UnityEditor.EditorUtility.SetDirty(s); Log.Append("wall style 石\n");
  // 塔の中（11-29 段階 4）：面 3 段（本棚＝約 3.2 マスが壁の縁の下に収まる）・少し暗く冷たい色
  var tpath = "Assets/Data/Map/壁の素材_塔の中.asset";
  var tw = UnityEditor.AssetDatabase.LoadAssetAtPath<WallStyle>(tpath);
  if (tw == null) { tw = UnityEngine.ScriptableObject.CreateInstance<WallStyle>(); UnityEditor.AssetDatabase.CreateAsset(tw, tpath); }
  tw.face = s.face; tw.faceRows = 3; tw.tint = new UnityEngine.Color(0.78f, 0.77f, 0.86f, 1f);
  tw.rimDown = s.rimDown; tw.rimUp = s.rimUp; tw.rimLeft = s.rimLeft; tw.rimRight = s.rimRight; tw.crumbleRight = s.crumbleRight; tw.crumbleLeft = s.crumbleLeft;
  UnityEditor.EditorUtility.SetDirty(tw); Log.Append("wall style 塔の中\n"); }
UnityEditor.AssetDatabase.SaveAssets();

// ---- パレット「設計図」 ----
var palPath = Dir + "設計図.prefab";
if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(palPath) == null) {
  UnityEditor.Tilemaps.GridPaletteUtility.CreateNewPalette(Dir.TrimEnd('/'), "設計図", UnityEngine.GridLayout.CellLayout.Rectangle,
    UnityEditor.GridPalette.CellSizing.Automatic, UnityEngine.Vector3.one, UnityEngine.GridLayout.CellSwizzle.XYZ);
  Log.Append("made palette\n"); }
var root = UnityEditor.PrefabUtility.LoadPrefabContents(palPath);
var tm = root.GetComponentInChildren<UnityEngine.Tilemaps.Tilemap>();
tm.ClearAllTiles();
var row1 = new UnityEngine.Tilemaps.TileBase[]{ tSea, tGround, tPath, tExit };
var row2 = new UnityEngine.Tilemaps.TileBase[]{ tRoom, tDoor, tCrumble, tFrag };
for (int i = 0; i < row1.Length; i++) tm.SetTile(new UnityEngine.Vector3Int(i, 1, 0), row1[i]);
for (int i = 0; i < row2.Length; i++) tm.SetTile(new UnityEngine.Vector3Int(i, 0, 0), row2[i]);
tm.SetTile(new UnityEngine.Vector3Int(0, -1, 0), tPile);
tm.CompressBounds();
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, palPath);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
Log.Append("palette rows set\n");
return Log.ToString();
