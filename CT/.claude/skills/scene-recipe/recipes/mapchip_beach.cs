// Test_Mapchip の東：マップチップで「時計塔のふもとの、砂に半分埋もれた遺跡と浜辺」を作る（x26〜66・y0〜28、40×28 マス）。mapchip_tiles → mapplan_assets → mapchip_test のあとに流す。11-29 から壁・影・歩ける範囲はマップの土台（設計図）で作る。ルート「浜辺と遺跡（Test_Mapchip_Beach）」と「Grid（浜辺と遺跡）」を消して作る（何度でも）
// @helpers
// 置き方のコツ（2026-11-25 に調べた物）をここで使っている：
//  ・層を分ける（海と砂 0 → 床 1 → 隅の影 2 → 床の上の砂 3・影 3（物の影 4）→ 壁の面 4 → 平らな小物 5 →〔キャラ 100・立っている物 100 は Y で前後〕→ 壁の縁 110・111）
//  ・同じ絵の繰り返しを崩す（砂・海・床はランダム反転の Rule Tile）、四角い形を避ける（段々の海岸線・入り江・崩れて砂が入り込んだ部屋・途切れた石畳）
//  ・奥行き（海は沖ほど暗く、壁の面の下に影）、見せ場は 1 つ（奥の部屋の大きな歯車）、小物は濃い所と薄い所を作る（歯車の散らばり）
// マス：1 マス＝64px＝1 ワールド単位。ここの座標 (lx, ly) は、この場所の左下を (0,0) にしたマス（ワールド x = 26 + lx、y = ly）。
const string ScenePath = "Assets/Scenes/Test_Mapchip.unity";
const string Chip = "Assets/Images/Mapchip/";
const int OX = 26, BW = 40, BH = 28;

var scene = OpenSceneSafe(ScenePath);
System.Func<string, UnityEngine.GameObject> FindRoot = n => { foreach (var g in scene.GetRootGameObjects()) if (g.name == n) return g; return null; };
foreach (var n in new[]{ "浜辺と遺跡（Test_Mapchip_Beach）", "Grid（浜辺と遺跡）" }) { var old = FindRoot(n); if (old != null) { UnityEngine.Object.DestroyImmediate(old); Log.Append("removed ").Append(n).Append("\n"); } }
if (FindRoot("マップチップの試し（Test_Mapchip）") == null) throw new System.Exception("先に mapchip_test を流す");

System.Func<string, UnityEngine.Tilemaps.TileBase> T = n => {
  var t = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.TileBase>(Chip + n + ".asset");
  if (t == null) throw new System.Exception("no tile " + n + "（先に mapchip_tiles を流す）"); return t; };
var sand = T("Suna_ランダム反転"); var sea = T("Umi_ランダム反転"); var stone = T("Yuka_ランダム反転");
var face = T("Kabe.1");
var rimD = T("Kabe.2"); var rimU = T("Kabe.2_縁が上"); var rimL = T("Kabe.2_縁が左"); var rimR = T("Kabe.2_縁が右");
var shoreD = T("Umi.2"); var shoreU = T("Umi.2_海が上"); var shoreL = T("Umi.2_海が左"); var shoreR = T("Umi.2_海が右");
var shadeL = T("影_薄い"); var shadeD = T("影_濃い");
UnityEngine.Material litMat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
var gear1 = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(Chip + "Haguruma.1.png");
var gear2 = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(Chip + "Haguruma.2.png");
// 決まった乱数（何度流しても同じ形）
System.Func<int, int, float> Hash = (x, y) => { double v = System.Math.Sin(x * 12.9898 + y * 78.233) * 43758.5453; return (float)(v - System.Math.Floor(v)); };

// ---- マップの土台（設計図。11-29 見せ方と配置の道具 段階 2）----
// 意味（海・外の地面・道・部屋の床・扉・崩れ・壁のかけら・つなぎ・積もる物）だけを塗り、見た目のタイル・隅の影・壁の影・歩ける範囲は
// MapPlanBuilder.BuildAll が作る（壁の決まり・足の分の決まりは、前にこのレシピに手で書いていた物と同じ）。前の手書きの版は git の履歴（11-28 まで）
var plan = MapPlanMenu.Create("Grid（浜辺と遺跡）", UnityEngine.Vector3.zero, false, false);   // 歩ける範囲は部屋の型の物を使う（下）
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(plan.gameObject, scene);
plan.edgeRims = MapPlan.EdgeSides.Left;   // 西の端だけ崖（ほかの辺はカメラの範囲の端＝この先も続く）
plan.useCrumbleTiles = true;              // 崩れの両脇は崩れの端の絵（Kabe.3。11-29 段階 9。前は 1 段低い壁＋縁）
plan.erodePileEdge = false;               // 入り込んだ砂は下の SandBlob の形のまま
plan.pileColor = new UnityEngine.Color(0.8f, 0.74f, 0.64f, 1f);   // 少し暗く・暖かく（暗い遺跡で床の穴に見えないように）
const string PlanDir = "Assets/Images/Mapchip/設計図/設計図_";
System.Func<string, PlanTile> PT = n => { var t = UnityEditor.AssetDatabase.LoadAssetAtPath<PlanTile>(PlanDir + n + ".asset"); if (t == null) throw new System.Exception("no plan tile " + n + "（先に mapplan_assets を流す）"); return t; };
var pSea = PT("海"); var pGround = PT("外の地面"); var pPath = PT("道"); var pRoom = PT("部屋の床"); var pDoor = PT("扉"); var pCrumble = PT("崩れ"); var pFrag = PT("壁のかけら"); var pExit = PT("つなぎ"); var pPile = PT("積もる物");
System.Action<int, int, PlanTile> Paint = (lx, ly, t) => plan.plan.SetTile(new UnityEngine.Vector3Int(OX + lx, ly, 0), t);
System.Func<int, int, PlanKind> KindAt = (lx, ly) => { var t = plan.plan.GetTile(new UnityEngine.Vector3Int(OX + lx, ly, 0)) as PlanTile; return t == null ? (PlanKind)(-1) : t.Kind; };

// ---- 海岸線（段々・入り江）：その列の「波打ち際のマス」の高さ。これより下が海 ----
int[] coast = new int[BW];
for (int lx = 0; lx < BW; lx++) coast[lx] = lx <= 5 ? 6 : lx <= 11 ? 5 : lx <= 15 ? 3 : lx <= 21 ? 4 : lx <= 29 ? 5 : 6;
for (int lx = 0; lx < BW; lx++) for (int ly = 0; ly < BH; ly++) Paint(lx, ly, ly < coast[lx] ? pSea : pGround);

// ---- 遺跡の部屋（床だけ塗る。壁は自動）：部屋 A（西の小部屋）・部屋 B（奥の広間・見せ場）・廊下 A↔B ----
System.Action<int, int, int, int> RoomCells = (x0, x1, y0, y1) => { for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) Paint(x, y, pRoom); };
RoomCells(8, 16, 14, 20);
RoomCells(20, 35, 15, 22);
RoomCells(17, 19, 16, 17);
Paint(11, 14, pDoor); Paint(12, 14, pDoor);                               // 部屋 A の下の扉
Paint(26, 15, pCrumble); Paint(27, 15, pCrumble); Paint(28, 15, pCrumble); // 部屋 B の下の辺は崩れて開いている（両脇は自動で崩れの端）
// 11-29 段階 9：部屋 B の奥の扉（lx27〜28）から北の塔の中へ。砂の上を石畳が続き、マップの上の端は「つなぎ」（塔の中の歩ける範囲と重ねる）
Paint(27, 22, pDoor); Paint(28, 22, pDoor);

// ---- 石畳の道：西の入口（y8〜9）から東へ → 北へ曲がって部屋 A の扉へ。外側の辺だけ数マス欠けさせる・東の端は 1 枚はみ出して途切れる ----
var path = new System.Collections.Generic.List<UnityEngine.Vector2Int>();
for (int x = 0; x <= 12; x++) { path.Add(new UnityEngine.Vector2Int(x, 8)); path.Add(new UnityEngine.Vector2Int(x, 9)); }
for (int y = 10; y <= 13; y++) { path.Add(new UnityEngine.Vector2Int(11, y)); path.Add(new UnityEngine.Vector2Int(12, y)); }
var notches = new System.Collections.Generic.HashSet<UnityEngine.Vector2Int>{ new UnityEngine.Vector2Int(3, 9), new UnityEngine.Vector2Int(4, 9), new UnityEngine.Vector2Int(8, 8), new UnityEngine.Vector2Int(12, 11) };
foreach (var p in path) if (!notches.Contains(p)) Paint(p.x, p.y, pPath);
Paint(13, 9, pPath);
// 西の端の外：試しの場所からの細い通り道（x24〜25）。一番外は「つなぎ」＝試しの場所の通り道と歩ける範囲を重ねる
Paint(-1, 8, pPath); Paint(-1, 9, pPath); Paint(-2, 8, pExit); Paint(-2, 9, pExit);
for (int y = 23; y <= 26; y++) { Paint(27, y, pPath); Paint(28, y, pPath); }
Paint(27, 27, pExit); Paint(28, 27, pExit);

// ---- 崩れた壁のかけら（何もない砂浜の目印）：かけらのマス＝面の段（縁はその上、影はその下に自動） ----
var fragments = new System.Collections.Generic.List<int[]>{ new[]{ 2, 4, 22 }, new[]{ 30, 31, 9 }, new[]{ 37, 38, 18 }, new[]{ 15, 17, 25 }, new[]{ 4, 5, 15 } };
foreach (var f in fragments) for (int x = f[0]; x <= f[1]; x++) Paint(x, f[2], pFrag);

// ---- 入り込んだ砂（部屋 B の崩れた所から）：積もる物の層に塗る（床の上だけに出る） ----
System.Action<float, float, float> SandBlob = (cx, cy, r) => {
  for (int x = (int)(cx - r - 1); x <= (int)(cx + r + 1); x++) for (int y = (int)(cy - r - 1); y <= (int)(cy + r + 1); y++) {
    float d = UnityEngine.Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
    var k = KindAt(x, y);
    bool floor = k == PlanKind.Room || k == PlanKind.Door || k == PlanKind.Crumble || k == PlanKind.Path || k == PlanKind.Exit;
    if (d < r - Hash(x, y) * 1.1f && floor) plan.pilePlan.SetTile(new UnityEngine.Vector3Int(OX + x, y, 0), pPile); } };
SandBlob(27.5f, 15.2f, 3.2f);
Log.Append("plan tiles=").Append(MapPlanBuilder.BuildTiles(plan, false)).Append("\n");

// ---- ルート（部屋の型）・歩ける範囲・カメラの範囲・出現位置 ----
var room = RoomMenu.Build(RoomKind.Normal, null, "Test_Mapchip_Beach");
room.name = "浜辺と遺跡（Test_Mapchip_Beach）";
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(room, scene);
var center = new UnityEngine.Vector3(OX + BW / 2f, BH / 2f, 0f);
room.transform.position += center - room.transform.position;
{ var r = room.GetComponent<Room>(); var so = new UnityEditor.SerializedObject(r); var p = so.FindProperty("displayName"); if (p != null) { p.stringValue = "浜辺と遺跡（マップチップの見本）"; so.ApplyModifiedPropertiesWithoutUndo(); } }
var walk = room.transform.Find("歩ける範囲");
UnityEngine.Object.DestroyImmediate(walk.Find("床（仮の四角。マスク画像から作ったら消す）").gameObject);
// ---- 見た目のタイル・隅の影・壁の影・歩ける範囲を設計図から作る（歩ける範囲は部屋の型の「歩ける範囲」の子に） ----
plan.walkArea = walk.GetComponent<WalkArea>();
Log.Append("map plan: ").Append(MapPlanBuilder.BuildAll(plan, false)).Append("\n");

// ---- 歯車：見せ場（部屋 B の奥）は大きく立てて重ねる（キャラと Y で前後）。ほかは小さく平らに散らす ----
// 立っている物は「奥行きのある物」（DepthProp）にする：足元の当たり判定は四角でざっくり（11-25 ユーザーの指示：丸く細かい形は挙動がおかしくなるもと）、
// キャラとの前後は Sorting Group の位置（前後の境目）で決まる。
var props = NewGO(room.transform, "歯車（見せ場と散らばり）", UnityEngine.Vector3.zero).transform;
System.Func<string, UnityEngine.Sprite, float, float, float, float, bool, UnityEngine.Color, UnityEngine.GameObject> Gear = (n, spr, x, y, scale, rot, standing, col) => {
  // ドット絵は 90 度ごとの回転と反転だけにする（斜めに回すと画素がゆがむ）。rot の 90 の倍数に丸め、端数の向きで左右反転を決める
  float r90 = UnityEngine.Mathf.Round(rot / 90f) * 90f; bool flip = UnityEngine.Mathf.Repeat(rot, 90f) > 45f;
  var g = NewGO(props, n, new UnityEngine.Vector3(x, y, 0f)); g.transform.localScale = new UnityEngine.Vector3(scale, scale, 1f); g.transform.rotation = UnityEngine.Quaternion.Euler(0, 0, r90);
  var sr = g.AddComponent<UnityEngine.SpriteRenderer>(); sr.sprite = spr; sr.sharedMaterial = litMat; sr.color = col; sr.sortingOrder = standing ? 100 : 5; sr.flipX = flip;
  // B 影を付ける（DropShadow2D：同じ形を黒く半透明にして右下へずらす。物は影がないと浮いて見える）。キャラより下に描く
  var ds = g.AddComponent<DropShadow2D>();
  SetProp(ds, "strength", standing ? 0.32f : 0.22f);
  SetProp(ds, "offset", new UnityEngine.Vector2(0.08f * scale, -(standing ? 0.14f : 0.06f) * scale));
  SetProp(ds, "shadowOrder", 4);
  // A 立っている物は明かりをさえぎる（8 角形の Shadow Caster 2D。見た目の影なので、ざっくりでよい）
  if (standing) MapLookMenu.AddCircle(g, scale * 0.42f, 8);
  return g; };
var white = UnityEngine.Color.white; var dull = new UnityEngine.Color(0.82f, 0.78f, 0.72f, 1f); var dim = new UnityEngine.Color(0.7f, 0.66f, 0.6f, 1f);
// 見せ場：大きな歯車の残骸（3 枚を重ねる）
var gBig = Gear("見せ場 大歯車", gear1, OX + 30.5f, 20.2f, 4.2f, 12f, true, white);
var gMid = Gear("見せ場 中歯車", gear2, OX + 26.8f, 19.4f, 2.4f, -24f, true, dull);
var gSmall = Gear("見せ場 小歯車", gear1, OX + 33.4f, 17.4f, 1.3f, 40f, true, dull);
// 見せ場の「奥行きのある物」（DepthProp）：大と中は重なっているので 1 つにまとめる（当たり判定 1 つ・前後の境目 1 本）。小は別。
// 赤い四角（足元の当たり判定）＝見た目の幅 7 割 × 下半分、青い線（前後の境目）＝四角の上の端から 0.25 下（11-25：同じ高さだと前後が入れ替わった）
System.Action<DepthProp> LogProp = p => { UnityEngine.Rect r; float line; p.TryGetFootprint(out r); p.TryGetSortLine(out line); Log.Append("depth ").Append(p.name).Append(" footprint=").Append(r).Append(" line=").Append(line.ToString("0.##")).Append("\n"); };
LogProp(DepthPropEditor.Wrap(new[]{ gBig, gMid }, "見せ場 大歯車と中歯車（奥行き）", false));
LogProp(DepthPropEditor.Wrap(new[]{ gSmall }, "見せ場 小歯車（奥行き）", false));
// 段階 2（11-27）：部屋 A にも見せ場を 1 つ（奥の壁に立てかけた中くらいの歯車。たいまつの明かりが当たる）
var gA = Gear("部屋 A の見せ場 立てかけた歯車", gear2, OX + 10.4f, 20.1f, 1.7f, 0f, true, white);
LogProp(DepthPropEditor.Wrap(new[]{ gA }, "部屋 A の見せ場（奥行き）", false));

// ---- 段階 2（11-27）がれき：壁の色に近い小さなかけら（Kabe.1 を小さくした絵）を、壁・崩れた所の近くに「落ちた」ように散らす ----
// 崩れた辺ほど多く、1 種類を固めない・線や四角に並べない（崖の作り方の解説）。平らな小物（並び順 5）なので歩ける
var rubble = NewGO(props, "がれき（壁のかけら）", UnityEngine.Vector3.zero).transform;
int rubbleCount = 0;
System.Action<float, float, int, float> Rubble = (cx, cy, n, spread) => {
  for (int i = 0; i < n; i++) {
    float hx = Hash((int)(cx * 10) + i * 7, (int)(cy * 10) + i * 13), hy = Hash((int)(cy * 10) + i * 11, (int)(cx * 10) - i * 5);
    float x = OX + cx + (hx - 0.5f) * 2f * spread, y = cy + (hy - 0.5f) * 2f * spread * 0.6f;
    float s = 0.16f + Hash(i * 31, (int)(cx * 7)) * 0.2f;
    var g = NewGO(rubble, "がれき", new UnityEngine.Vector3(x, y, 0f));
    g.transform.localScale = new UnityEngine.Vector3(s, s * (0.7f + hy * 0.4f), 1f);
    g.transform.rotation = UnityEngine.Quaternion.Euler(0, 0, hx > 0.5f ? 90f : 0f);
    var sr = g.AddComponent<UnityEngine.SpriteRenderer>(); sr.sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(Chip + "Kabe.1.png");
    sr.sharedMaterial = litMat; sr.sortingOrder = 5; float c = 0.72f + hx * 0.18f; sr.color = new UnityEngine.Color(c, c * 0.97f, c * 0.93f, 1f);
    var ds = g.AddComponent<DropShadow2D>(); SetProp(ds, "strength", 0.25f); SetProp(ds, "offset", new UnityEngine.Vector2(0.03f, -0.04f)); SetProp(ds, "shadowOrder", 4);
    rubbleCount++; } };
Rubble(25.6f, 12.3f, 5, 0.9f);    // 部屋 B の崩れた所の左（外へこぼれる。面の下の端 y13 より下）
Rubble(29.4f, 12.2f, 4, 0.8f);    // 崩れた所の右
Rubble(27.6f, 16.4f, 3, 1.1f);    // 崩れた所の内側（砂の上）
Rubble(22.3f, 22.3f, 3, 0.6f);    // 部屋 B の奥の壁ぎわ（左）
Rubble(34.2f, 18.2f, 2, 0.5f);    // 部屋 B の右の壁ぎわ
Rubble(9.2f, 14.6f, 2, 0.5f);     // 部屋 A の左下の隅
foreach (var f in fragments) Rubble(f[0] + (f[1] - f[0] + 1) * 0.5f + 0.4f, f[2] - 0.55f, 3, 0.8f);   // 壁のかけらの足もと
Log.Append("rubble=").Append(rubbleCount).Append("\n");

// 遺跡の入口の脇に倒れた歯車（立てる）
var gGate = Gear("入口の脇の歯車", gear2, OX + 6.2f, 12.6f, 1.6f, 8f, true, dull);
LogProp(DepthPropEditor.Wrap(new[]{ gGate }, "入口の脇の歯車（奥行き）", false));
// 部屋 A の隅にまとまって転がる歯車（濃い所）
Gear("部屋 A 転がる歯車 1", gear2, OX + 14.6f, 19.3f, 0.9f, 30f, false, dull);
Gear("部屋 A 転がる歯車 2", gear1, OX + 15.5f, 18.6f, 0.6f, -50f, false, dim);
Gear("部屋 A 転がる歯車 3", gear1, OX + 13.8f, 18.4f, 0.45f, 75f, false, dim);
// 砂浜にまばらに（薄い所）。波打ち際に打ち上げられた物も
Gear("砂浜の歯車 1", gear1, OX + 18.4f, 9.6f, 0.7f, 22f, false, dim);
Gear("砂浜の歯車 2", gear2, OX + 27.6f, 11.4f, 0.55f, -15f, false, dim);
Gear("砂浜の歯車 3", gear1, OX + 34.2f, 9.2f, 0.9f, 60f, false, dull);
Gear("波打ち際の歯車", gear2, OX + 14.2f, 4.0f, 0.5f, 100f, false, dim);
Gear("道ばたの歯車", gear1, OX + 9.8f, 10.9f, 0.4f, -35f, false, dim);

// ---- 11-29 段階 9：船の板（打ち上げられた残骸）と、砂から半分出た配管（塔の機械が地下まで来ている）----
{ System.Func<string, PropPreset> Pre = n => { var p = UnityEditor.AssetDatabase.LoadAssetAtPath<PropPreset>("Assets/Data/Map/小物/小物_" + n + ".asset"); if (p == null) throw new System.Exception("no preset " + n + "（先に mapprops_assets）"); return p; };
  PropPlacer.Place(Pre("割れた板"), new UnityEngine.Vector2(OX + 21.5f, 6.9f), true, false, props);
  PropPlacer.Place(Pre("割れた板"), new UnityEngine.Vector2(OX + 23.4f, 6.4f), true, false, props);
  PropPlacer.Place(Pre("バルブの持ち手"), new UnityEngine.Vector2(OX + 37.4f, 9.4f), true, false, props);
  var pipe = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.TileBase>("Assets/Images/Mapchip/配管（つながる）.asset");
  var decoLayer = plan.transform.Find("飾り（手で塗る・並び順 5）").GetComponent<UnityEngine.Tilemaps.Tilemap>();
  // 途切れ途切れに砂から出る（間は砂に埋もれている）。遺跡の奥（北の塔）の方へ向かう
  foreach (var c in new[]{ new UnityEngine.Vector2Int(36, 10), new UnityEngine.Vector2Int(38, 10), new UnityEngine.Vector2Int(39, 10), new UnityEngine.Vector2Int(39, 11), new UnityEngine.Vector2Int(39, 13), new UnityEngine.Vector2Int(39, 14) })
    decoLayer.SetTile(new UnityEngine.Vector3Int(OX + c.x, c.y, 0), pipe);
  decoLayer.color = new UnityEngine.Color(0.85f, 0.8f, 0.72f, 1f);   // 砂をかぶってくすんだ色
}

// ---- A 明かり（ゆらぐ）・E 場所の色味 ----
var look = NewGO(room.transform, "見た目（明かり・場所の色味）", UnityEngine.Vector3.zero).transform;
var torch = new UnityEngine.Color(1f, 0.62f, 0.3f); var seaGlow = new UnityEngine.Color(0.6f, 0.9f, 1f);
// 段階 4（11-27）：光だまりを部屋ごとに絞る。見せ場のそばだけ強く、ほかのたいまつは弱く小さく（どこを見ればよいかわかる）
foreach (var t in new[]{ new UnityEngine.Vector4(OX + 12.5f, 20.2f, 1.3f, 5f), new UnityEngine.Vector4(OX + 22.6f, 22.2f, 0.8f, 3.8f), new UnityEngine.Vector4(OX + 34.4f, 22.2f, 0.8f, 3.8f), new UnityEngine.Vector4(OX + 18.5f, 17f, 0.7f, 3.5f) }) {
  var l = MapLookMenu.CreateLight("たいまつの明かり", new UnityEngine.Vector2(t.x, t.y), torch, t.z, t.w, true); l.transform.SetParent(look, true); }
// 部屋 B の見せ場（大きな歯車）に上から差す光だまり（絵の明かり＝影を作らない・軽い）
{ var l = MapLightSpriteMaker.CreatePool("見せ場の光だまり（部屋 B）", new UnityEngine.Vector3(OX + 30.5f, 19.2f, 0f), new UnityEngine.Color(1f, 0.84f, 0.6f), 0.9f, 4f); l.transform.SetParent(look, true); }
// 部屋 A：奥の壁の高い窓から、床に窓枠の形の光が落ちる（型抜き）
{ var l = MapLightSpriteMaker.CreateWindow("窓の光（部屋 A）", new UnityEngine.Vector3(OX + 13.6f, 18.4f, 0f), new UnityEngine.Color(0.85f, 0.92f, 1f), 0.7f, 1.6f); l.transform.SetParent(look, true); }
foreach (var p in new[]{ new UnityEngine.Vector2(OX + 6f, 2.2f), new UnityEngine.Vector2(OX + 19f, 1.2f), new UnityEngine.Vector2(OX + 33f, 2.6f) }) {
  var l = MapLookMenu.CreateLight("水面のきらめき", p, seaGlow, 0.35f, 3.5f, true); l.transform.SetParent(look, true);
  var lr = l.GetComponent<UnityEngine.Rendering.Universal.Light2D>(); lr.shadowsEnabled = false;
  var fl = l.GetComponent<LightFlicker>(); SetProp(fl, "strength", 0.45f); SetProp(fl, "speed", 0.7f); SetProp(fl, "radiusStrength", 0.12f); }
System.Action<string, float, float, float, float, UnityEngine.Color, float, int> Tone = (n, xMin, yMin, xMax, yMax, col, inten, prio) => {
  var g = NewGO(look, n, new UnityEngine.Vector3((xMin + xMax) / 2f, (yMin + yMax) / 2f, 0f));
  var b = g.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(xMax - xMin, yMax - yMin);
  var t = g.AddComponent<AreaTone>(); SetProp(t, "color", col); SetProp(t, "intensity", inten); SetProp(t, "priority", prio); };
var dusk = new UnityEngine.Color(1f, 0.86f, 0.72f); var ruin = new UnityEngine.Color(0.55f, 0.62f, 0.88f);
Tone("場所の色味：夕方の浜辺", 23.8f, 0f, OX + BW, BH, dusk, 0.85f, 0);
Tone("場所の色味：遺跡の中（部屋 A）", OX + 8, 14f, OX + 17, 21f, ruin, 0.42f, 1);
Tone("場所の色味：遺跡の中（廊下）", OX + 17, 16f, OX + 20, 18f, ruin, 0.42f, 1);
Tone("場所の色味：遺跡の中（部屋 B）", OX + 20, 15f, OX + 36, 23f, ruin, 0.42f, 1);

// ---- 段階 3（11-27）地面の色むら（並び順 2・床の格子を目立たなくする）・流れる雲の影（並び順 120・遺跡は屋根がないので全体に） ----
{ var area = new UnityEngine.Rect(OX, 0f, BW, BH);
  var tint = MapOverlayMaker.CreateGroundTint(area, 0.45f); tint.transform.SetParent(look, true);
  var cloud = MapOverlayMaker.CreateCloudShadow(area, 0.25f); cloud.transform.SetParent(look, true); }

// ---- 段階 5（11-27）空気を動かす：遺跡の床をはう霧（2〜3 枚をずらして重ねる）・光の中のちり（光だまり・窓の光の中） ----
foreach (var f in new[]{ new UnityEngine.Vector4(OX + 10.5f, 15.6f, 0.8f, 0.24f), new UnityEngine.Vector4(OX + 14.6f, 16.8f, 0.7f, 0.2f),
                         new UnityEngine.Vector4(OX + 23.5f, 16.4f, 1.0f, 0.26f), new UnityEngine.Vector4(OX + 31.5f, 16.2f, 1.1f, 0.24f), new UnityEngine.Vector4(OX + 34f, 19.6f, 0.7f, 0.2f) }) {
  var g = MapAirMaker.CreateFog("床をはう霧", new UnityEngine.Vector3(f.x, f.y, 0f), f.z, f.w); g.transform.SetParent(look, true); }
{ var d = MapAirMaker.CreateDust("光の中のちり（部屋 B の見せ場）", new UnityEngine.Vector3(OX + 30.5f, 19.2f, 0f), new UnityEngine.Vector2(5f, 3.5f), new UnityEngine.Color(1f, 0.88f, 0.65f, 0.75f)); d.transform.SetParent(look, true); }
{ var d = MapAirMaker.CreateDust("光の中のちり（部屋 A の窓）", new UnityEngine.Vector3(OX + 13.6f, 18.4f, 0f), new UnityEngine.Vector2(2.4f, 2.4f), new UnityEngine.Color(0.9f, 0.95f, 1f, 0.7f)); d.transform.SetParent(look, true); }

// カメラの範囲＝この場所と通り道（x24〜66）。出現位置＝道の上（試すときの入口）
var camArea = room.transform.Find("カメラの範囲");
const float camX0 = 23.8f;   // 通り道の端（23.9）まで入れる
camArea.position = new UnityEngine.Vector3((camX0 + OX + BW) / 2f, BH / 2f, 0f);
camArea.GetComponent<UnityEngine.BoxCollider2D>().size = new UnityEngine.Vector2(OX + BW - camX0, BH);
var spawn = room.transform.Find("出現位置（Test_Mapchip_Beach_Entrance）");
spawn.position = new UnityEngine.Vector3(OX + 4.5f, 9f, 0f);
Log.Append("spawn=").Append(spawn.position).Append(" cam=").Append(camArea.position).Append("\n");

UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
Log.Append("saved=").Append(UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene)).Append("\n");
foreach (var c in RoomChecks.Check(room.GetComponent<Room>())) Log.Append("check ").Append(c.level).Append(": ").Append(c.text).Append("\n");
return Log.ToString();
