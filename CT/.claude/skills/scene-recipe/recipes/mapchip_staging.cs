// Test_Mapchip の北西：マップ演出の見本「演出の館」（書斎の西の回廊と 8 部屋。11-29 マップ演出のプラン）。
//  回廊（x23〜25・y38〜126。吊りランタンが揺れる）から左右に：
//  W1 暗い部屋（ランタンを持つ・奥の大ランタンを灯す）／E1 青と黄の光の部屋（台座で光のセットを 5 つ切り替え）
//  W2 天井の高い部屋（入ると見上げる → 1 枚絵）／E2 蒸気機関の部屋（弁を回す → 管の光・歯車・蒸気・跳ね橋が下りる）
//  W3 動く壁の通路（レバーで壁が沈み、奥に記憶のかけら）／E3 光が変わる部屋（配電盤で停電 → 非常灯、奥へ進むと壁が崩れて外の光）
//  W4 回想の道（入ると回想・足元から道が現れ、昔の 2 人の影が歩く）／E4 ショックと寂しさの部屋（台座 2 つ）
// mapchip_tower のあとに流す（塔の中の設計図に部屋を塗り足して作り直す＝mapchip_tower を流し直したらこれも）。ルート「演出の館（Test_Mapchip_Staging）」を消して作る（何度でも）
// @helpers
const string ScenePath = "Assets/Scenes/Test_Mapchip.unity";
var scene = OpenSceneSafe(ScenePath);
System.Func<string, UnityEngine.GameObject> FindRoot = n => { foreach (var g in scene.GetRootGameObjects()) if (g.name == n) return g; return null; };
{ var old = FindRoot("演出の館（Test_Mapchip_Staging）"); if (old != null) { UnityEngine.Object.DestroyImmediate(old); Log.Append("removed old root\n"); } }
var gridRoot = FindRoot("Grid（塔の中）");
if (gridRoot == null) throw new System.Exception("先に mapchip_tower を流す");
UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
var plan = gridRoot.GetComponent<MapPlan>();
// 前に作った Tilemap（Grid の子にしか置けないので Grid の下にある）を消す
foreach (var n in new[]{ "高い壁（手で塗る・壁の面）", "蒸気機関の配管（つながる）" }) { var t = gridRoot.transform.Find(n); if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject); }
// 前に足した歩けない形（歩ける範囲の子。名前の頭が「演出：」）を消す
{ var wa = plan.walkArea; if (wa != null) { var kill = new System.Collections.Generic.List<UnityEngine.GameObject>(); foreach (UnityEngine.Transform c in wa.transform) if (c.name.StartsWith("演出：")) kill.Add(c.gameObject); foreach (var k in kill) UnityEngine.Object.DestroyImmediate(k); } }

// ---- マップの範囲を 66×146 に ----
{ MapBounds mb = null; foreach (var g in scene.GetRootGameObjects()) { mb = g.GetComponentInChildren<MapBounds>(true); if (mb != null) break; }
  var sr = mb.GetComponent<UnityEngine.SpriteRenderer>(); const float TotalW = 66f, TotalH = 146f;
  mb.transform.position = new UnityEngine.Vector3(TotalW / 2f, TotalH / 2f, 0f);
  mb.transform.localScale = new UnityEngine.Vector3(TotalW / sr.sprite.bounds.size.x, TotalH / sr.sprite.bounds.size.y, 1f);
  mb.gameObject.name = "マップの範囲（見えない絵。シーン全体 66×146 マス）"; }

// ---- 設計図に塗り足す（塔の中と同じ壁） ----
var pRoom = UnityEditor.AssetDatabase.LoadAssetAtPath<PlanTile>("Assets/Images/Mapchip/設計図/設計図_部屋の床.asset");
System.Action<int, int, int, int> Cells = (x0, x1, y0, y1) => { for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) plan.plan.SetTile(new UnityEngine.Vector3Int(x, y, 0), pRoom); };
// 演出の館が使う所（x≦29 かつ y≧38、または y≧52）の前のマスを消してから塗る＝これだけ流し直しても前の部屋が残らない
// （塔の中の部屋はこの外：書斎 x30〜・記憶の部屋 y≦51）
{ int erased = 0; plan.plan.CompressBounds(); var cb = plan.plan.cellBounds;
  for (int x = cb.xMin; x < cb.xMax; x++) for (int y = cb.yMin; y < cb.yMax; y++) {
    if (!((x <= 29 && y >= 38) || y >= 52)) continue;
    var c = new UnityEngine.Vector3Int(x, y, 0); if (plan.plan.HasTile(c)) { plan.plan.SetTile(c, null); erased++; } }
  Log.Append("erased old cells: ").Append(erased).Append("\n"); }
Cells(26, 29, 40, 41);          // 書斎の西の壁を抜ける通り道
Cells(23, 25, 38, 140);         // 回廊
Cells(4, 21, 56, 64);  Cells(22, 22, 59, 60);    // W1 暗い部屋
Cells(28, 44, 56, 64); Cells(26, 27, 59, 60);    // E1 青と黄
Cells(4, 21, 74, 86);  Cells(22, 22, 76, 77);    // W2 天井の高い部屋（上の 6 段は高い壁で覆う）
Cells(28, 47, 74, 82); Cells(26, 27, 77, 78);    // E2 蒸気機関
Cells(2, 21, 110, 114); Cells(22, 22, 111, 112);    // W3 動く壁の通路（x6〜7 が沈む壁、x2〜5 が奥）
Cells(28, 44, 108, 116); Cells(26, 27, 111, 112);   // E3 光が変わる部屋
Cells(35, 37, 117, 120); Cells(31, 41, 121, 124); // E3 の奥：崩れる壁の向こうの露台
Cells(2, 21, 134, 138); Cells(22, 22, 135, 136); // W4 回想の道
Cells(28, 47, 133, 140); Cells(26, 27, 135, 136); // E4 ショックと寂しさ
Log.Append("map plan: ").Append(MapPlanBuilder.BuildAll(plan, false)).Append("\n");
var walk = plan.walkArea;

// ---- 素材 ----
UnityEngine.Material lit = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
System.Func<string, UnityEngine.Sprite> Spr = p => { foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(p)) { var s = o as UnityEngine.Sprite; if (s != null) return s; } throw new System.Exception("no sprite " + p); };
System.Func<string, string, UnityEngine.Sprite> SprN = (p, n) => { foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(p)) { var s = o as UnityEngine.Sprite; if (s != null && s.name == n) return s; } throw new System.Exception("no sprite " + n); };
var lantern = Spr("Assets/Images/Mapchip/Ranpu.1.png");
var kabe1 = Spr("Assets/Images/Mapchip/Kabe.1.png");
var gearBig = Spr("Assets/Images/Mapchip/Haguruma.1.png");
var gearSmall = Spr("Assets/Images/Mapchip/Haguruma.2.png");
var board = Spr("Assets/Images/Mapchip/Object.1.png");
var stillTower = Spr("Assets/Images/UI/Still/tower_still_placeholder_lowangle.png");
var stillTest = Spr("Assets/Images/UI/Still/still_test_placeholder.png");
var noahFrames = new[]{ SprN("Assets/Images/Player/animation_noah_front.png", "animation_noah_front_0"), SprN("Assets/Images/Player/animation_noah_front.png", "animation_noah_front_1"), SprN("Assets/Images/Player/animation_noah_front.png", "animation_noah_front_2") };
var sigleSprite = Spr("Assets/Images/Map/Stage1_3/Karisozai/sigle_npc_placeholder.png");
var wallStyle = plan.wallStyle;
UnityEngine.Sprite faceSprite = (wallStyle.face as UnityEngine.Tilemaps.Tile).sprite;
UnityEngine.Sprite rimSprite = (wallStyle.rimDown as UnityEngine.Tilemaps.Tile).sprite;
System.Func<string, PropPreset> Pre = n => { var p = UnityEditor.AssetDatabase.LoadAssetAtPath<PropPreset>("Assets/Data/Map/小物/小物_" + n + ".asset"); if (p == null) throw new System.Exception("no preset " + n + "（先に mapprops_assets）"); return p; };
System.Func<string, float, float, UnityEngine.Transform, UnityEngine.GameObject> Put = (n, x, y, parent) => PropPlacer.Place(Pre(n), new UnityEngine.Vector2(x, y + dy), true, false, parent);
System.Func<string, SkyPreset> Sky = n => UnityEditor.AssetDatabase.LoadAssetAtPath<SkyPreset>("Assets/Resources/Presentation/Sky/Sky_" + n + ".asset");
System.Action<UnityEngine.Object, string, object> SetField = (obj, field, value) => {
  var f = obj.GetType().GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
  if (f == null) throw new System.Exception("no field " + field + " in " + obj.GetType().Name); f.SetValue(obj, value); UnityEditor.EditorUtility.SetDirty(obj); };

// ---- ルート ----
// 上の 2 段（W3・E3・W4・E4）は dy だけ上へずらして作る（W2 の見上げる空を広く取るため 11-29 に 14 マス上げた）
float dy = 0f;
var root = new UnityEngine.GameObject("演出の館（Test_Mapchip_Staging）"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
System.Func<UnityEngine.Transform, string, float, float, UnityEngine.GameObject> GO = (parent, n, x, y) => NewGO(parent, n, new UnityEngine.Vector3(x, y + dy, 0f));
System.Func<UnityEngine.Transform, string, float, float, float, float, UnityEngine.BoxCollider2D> Box = (parent, n, xMin, yMin, xMax, yMax) => {
  var g = NewGO(parent, n, new UnityEngine.Vector3((xMin + xMax) / 2f, (yMin + yMax) / 2f + dy, 0f));
  var b = g.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(xMax - xMin, yMax - yMin); return b; };
// 部屋の範囲（床のマス）から：カメラの範囲・色味・空
System.Func<UnityEngine.Transform, string, int, int, int, int, UnityEngine.Color, float, SkyPreset, SkyArea.ModeChoice, AreaTone> Room = (parent, n, x0, x1, y0, y1, toneColor, toneI, sky, mode) => {
  var cam = Box(parent, "カメラの範囲：" + n, x0 - 1f, y0 - 5f, x1 + 2f, y1 + 6f); var ca = cam.gameObject.AddComponent<CameraArea>(); SetProp(ca, "priority", 2);
  var tb = Box(parent, "部屋の色味：" + n, x0 - 0.5f, y0 - 0.5f, x1 + 1.5f, y1 + 1.5f); var tone = tb.gameObject.AddComponent<AreaTone>();
  SetProp(tone, "color", toneColor); SetProp(tone, "intensity", toneI); SetProp(tone, "priority", 2); SetProp(tone, "blendSeconds", 0.8f);
  if (sky != null) { var sb = Box(parent, "場所の空：" + n, x0 - 1f, y0 - 5f, x1 + 2f, y1 + 6f); var sa = sb.gameObject.AddComponent<SkyArea>();
    SetProp(sa, "sky", sky); SetProp(sa, "mode", (int)mode); SetProp(sa, "towerWall", true); SetProp(sa, "priority", 2); }
  return tone; };
System.Func<UnityEngine.Transform, string, float, float, GimmickState> Switch = (parent, n, x, y) => {
  var sw = GimmickMenu.BuildSwitch(); sw.name = n; sw.transform.SetParent(parent, false); sw.transform.position = new UnityEngine.Vector3(x, y + dy, 0f);
  var st = sw.GetComponent<GimmickState>(); SetProp(st, "displayName", n); return st; };
System.Func<GimmickState, GimmickCompare, GameCondition> Cond = (st, cmp) => { var gc = new GameCondition(); gc.gimmicks.Add(new GimmickCondition { target = st, compare = cmp }); return gc; };
System.Func<UnityEngine.Collider2D, GameCondition> AreaCond = c => { var gc = new GameCondition(); gc.area = c; return gc; };
System.Func<UnityEngine.Transform, string, GameCondition, bool, EventSequence, EventSequence, GimmickReaction> Reaction = (parent, n, cond, latch, onMet, onUnmet) => {
  var g = NewGO(parent, n, parent.position); var r = g.AddComponent<GimmickReaction>();
  SetField(r, "condition", cond); SetField(r, "latch", latch); SetField(r, "onMet", onMet); SetField(r, "onUnmet", onUnmet); SetField(r, "saveId", "Staging_" + n); return r; };
System.Func<UnityEngine.Transform, string, EventSequence> Seq = (parent, n) => { var g = NewGO(parent, "演出：" + n, parent.position); var s = g.AddComponent<EventSequence>(); SetProp(s, "lockPlayer", true); return s; };
System.Func<UnityEngine.Transform, string, float, float, float, bool, string, CameraShotPoint> Shot = (parent, n, x, y, zoom, outside, memo) => {
  var g = NewGO(parent, n, new UnityEngine.Vector3(x, y + dy, 0f)); var p = g.AddComponent<CameraShotPoint>(); p.EditorSet(zoom, outside, memo); return p; };
// 壁の面の絵を並べた「偽の壁」（w 列 × 面 rows 段＋上に縁）
System.Func<UnityEngine.Transform, string, int, int, int, int, UnityEngine.GameObject> FakeWall = (parent, n, x0, y0, w, rows) => {
  var g = NewGO(parent, n, new UnityEngine.Vector3(x0 + w / 2f, y0 + dy, 0f));
  for (int ix = 0; ix < w; ix++) for (int iy = 0; iy <= rows; iy++) {
    var c = NewGO(g.transform, "壁" + ix + "_" + iy, new UnityEngine.Vector3(x0 + ix + 0.5f, y0 + iy + 0.5f + dy, 0f));
    var sr = c.AddComponent<UnityEngine.SpriteRenderer>(); sr.sprite = iy < rows ? faceSprite : rimSprite; sr.sharedMaterial = lit; sr.color = wallStyle.tint; sr.sortingOrder = iy < rows ? 6 : 102; }
  return g; };
System.Func<string, float, float, float, float, UnityEngine.GameObject> Exclude = (n, xMin, yMin, xMax, yMax) =>
  MapLookMenu.AddFootprintRect(walk, "演出：" + n, new UnityEngine.Rect(xMin, yMin + dy, xMax - xMin, yMax - yMin), false);
var warm = new UnityEngine.Color(1f, 0.68f, 0.36f);

// ================= 回廊 =================
var hall = GO(root.transform, "回廊（x23〜25）", 24.5f, 80f).transform;
Room(hall, "回廊", 23, 25, 38, 140, new UnityEngine.Color(0.55f, 0.55f, 0.78f), 0.32f, Sky("黒"), SkyArea.ModeChoice.LookDown);
for (int i = 0; i < 13; i++) { var l = Put("ランタン（吊る・揺れる）", 23.15f, 42.5f + i * 8f, hall); }   // 左の壁ぎわに吊りランタンが続く（揺れる明かりで影が動く）

// ================= W1 暗い部屋（ランタン） =================
var w1 = GO(root.transform, "W1 暗い部屋（ランタンを持つ）", 13f, 60f).transform;
var w1tone = Room(w1, "暗い部屋", 4, 21, 56, 64, new UnityEngine.Color(0.32f, 0.38f, 0.6f), 0.06f, Sky("黒"), SkyArea.ModeChoice.LookDown);
LightRigEditor.CreateLanternArea("ランタンを持つ範囲（暗い部屋）", new UnityEngine.Rect(3.5f, 55.5f, 19.5f, 10f)).transform.SetParent(w1, true);
var w1rig = GO(w1, "光のセット（暗い部屋）", 13f, 60f);
var w1lights = w1rig.transform;
// 道筋に点々と置いたランタン（入口 → 奥へ）
foreach (var p in new[]{ new UnityEngine.Vector2(19.5f, 58.2f), new UnityEngine.Vector2(15.5f, 61.4f), new UnityEngine.Vector2(11.0f, 58.6f) }) Put("ランタン（置く）", p.x, p.y, w1lights);
// 奥の大きなランタン（灯すと部屋の形が見える）：絵は Ranpu.1 を大きく、明かりは初め消えている
var bigLantern = GO(w1lights, "奥の大きなランタン", 6.5f, 62.6f);
{ var sr = bigLantern.AddComponent<UnityEngine.SpriteRenderer>(); sr.sprite = lantern; sr.sharedMaterial = lit; sr.sortingOrder = 100; bigLantern.transform.localScale = new UnityEngine.Vector3(1.6f, 1.6f, 1f);
  var l = MapLookMenu.CreateLight("大きなランタンの明かり", new UnityEngine.Vector3(6.5f, 62.4f, 0f), warm, 0f, 11f, true); l.transform.SetParent(w1lights, true); l.GetComponent<UnityEngine.Rendering.Universal.Light2D>().enabled = false; }
var rig1 = w1rig.AddComponent<LightRig>(); rig1.EditorTone = w1tone; rig1.EditorSetSaveId("Staging_W1");
{ var s = rig1.EditorCapture("暗い"); s.changeTone = true; s.toneColor = new UnityEngine.Color(0.32f, 0.38f, 0.6f); s.toneIntensity = 0.06f;
  var s2 = rig1.EditorCapture("灯した"); s2.changeTone = true; s2.toneColor = new UnityEngine.Color(0.85f, 0.7f, 0.55f); s2.toneIntensity = 0.28f;
  foreach (var e in s2.lights) if (e.light.name.Contains("大きなランタン")) { e.intensity = 1.3f; e.color = warm; } }
var w1sw = Switch(w1, "奥の大きなランタン（灯す）", 7.5f, 61.2f); SetProp(w1sw, "saveId", "Staging_W1_Lantern");
SetProp(w1sw.GetComponent<GimmickSwitch>(), "action", 1);
{ var seq = Seq(w1, "大きなランタンを灯す");
  var shot = Shot(w1, "構図：部屋の全体（暗い部屋）", 12.5f, 61f, 0.75f, false, "灯ると部屋の形が見える");
  MapStagingMenu.Shots(seq.gameObject, false, 0f, MapStagingMenu.Shot(shot, 1.2f, 0.2f, PresentationCurve.Smooth, 0f));
  seq.gameObject.AddComponent<LightRigEventAction>().EditorSet(rig1, "灯した", LightRig.SwitchStyle.Smooth, 2.5f, true);
  MapStagingMenu.Wait(seq.gameObject, 1.0f);
  MapStagingMenu.Shots(seq.gameObject, true, 1.5f);
  Reaction(w1, "W1 大きなランタンを灯した", Cond(w1sw, GimmickCompare.On), true, seq, null); }

// ================= E1 青と黄の光の部屋 =================
var e1 = GO(root.transform, "E1 青と黄の光の部屋", 36f, 60f).transform;
var e1tone = Room(e1, "青と黄", 28, 44, 56, 64, new UnityEngine.Color(0.45f, 0.55f, 0.85f), 0.35f, Sky("黒"), SkyArea.ModeChoice.LookDown);
var e1rigGo = GO(e1, "光のセット（青と黄）", 36f, 60f);
{ var moon = MapLightSpriteMaker.CreateWindow("月の窓の光（青）", new UnityEngine.Vector3(33.5f, 61.5f, 0f), new UnityEngine.Color(0.55f, 0.7f, 1f), 1.0f, 2.6f); moon.transform.SetParent(e1rigGo.transform, true);
  var win = Put("窓", 33.5f, 66.5f, e1); }
Put("ランタン（置く）", 39.5f, 58.4f, e1rigGo.transform); Put("ランタン（置く）", 42.5f, 61.6f, e1rigGo.transform);
Put("ランタン（吊る・揺れる）", 30.5f, 66.2f, e1rigGo.transform); Put("ランタン（吊る・揺れる）", 41.5f, 66.2f, e1rigGo.transform);
Put("本棚", 37.5f, 64.05f, e1); Put("歯車（転がる）", 35.5f, 57.6f, e1);
var rig2 = e1rigGo.AddComponent<LightRig>(); rig2.EditorTone = e1tone; rig2.EditorSetSaveId("Staging_E1");
System.Action<string, float, UnityEngine.Color, float, UnityEngine.Color, UnityEngine.Color, float, bool> E1State = (n, moonI, moonC, warmI, warmC, toneC, toneI, onlyOne) => {
  var s = rig2.EditorCapture(n); s.changeTone = true; s.toneColor = toneC; s.toneIntensity = toneI; bool first = true;
  foreach (var e in s.lights) { bool isMoon = e.light.name.Contains("窓"); if (isMoon) { e.intensity = moonI; e.color = moonC; } else { e.intensity = onlyOne && !first ? 0f : warmI; e.color = warmC; first = false; } } };
E1State("青が主", 1.15f, new UnityEngine.Color(0.55f, 0.7f, 1f), 0.25f, warm, new UnityEngine.Color(0.45f, 0.55f, 0.85f), 0.35f, false);
E1State("黄が主", 0.15f, new UnityEngine.Color(0.55f, 0.7f, 1f), 1.2f, new UnityEngine.Color(1f, 0.68f, 0.35f), new UnityEngine.Color(0.9f, 0.72f, 0.5f), 0.35f, false);
E1State("半々", 0.8f, new UnityEngine.Color(0.6f, 0.72f, 1f), 0.8f, warm, new UnityEngine.Color(0.7f, 0.68f, 0.8f), 0.3f, false);
E1State("境目くっきり", 1.35f, new UnityEngine.Color(0.42f, 0.6f, 1f), 1.35f, new UnityEngine.Color(1f, 0.6f, 0.25f), new UnityEngine.Color(0.35f, 0.38f, 0.55f), 0.1f, false);
E1State("停電（ランタン 1 つ）", 0.45f, new UnityEngine.Color(0.45f, 0.58f, 0.95f), 0.7f, warm, new UnityEngine.Color(0.3f, 0.35f, 0.55f), 0.1f, true);
var e1sw = Switch(e1, "光の台座（調べるたびに次の光）", 36.5f, 57.2f); SetProp(e1sw, "stateCount", 5); SetProp(e1sw, "wrap", true); SetProp(e1sw, "saveId", "Staging_E1_Light");
{ var seq = Seq(e1, "光を切り替える"); SetProp(seq, "lockPlayer", false);
  var a = seq.gameObject.AddComponent<LightRigEventAction>(); a.EditorSet(rig2, "", LightRig.SwitchStyle.Smooth, 1.2f, false); a.EditorSetGimmick(e1sw);
  SetField(e1sw, "onChanged", seq); }

// ================= W2 天井の高い部屋（見上げる） =================
var w2 = GO(root.transform, "W2 天井の高い部屋（見上げる）", 13f, 80f).transform;
Room(w2, "天井の高い部屋", 4, 21, 74, 86, new UnityEngine.Color(0.78f, 0.74f, 0.86f), 0.4f, Sky("夕焼け"), SkyArea.ModeChoice.LookUp);
// 上の 6 段（y81〜86）を壁の面で覆う＝壁が 9 段の高さに見える。歩けない
var tall = new UnityEngine.GameObject("高い壁（手で塗る・壁の面）"); tall.transform.SetParent(gridRoot.transform, false);
var tallTm = tall.AddComponent<UnityEngine.Tilemaps.Tilemap>(); var tallR = tall.AddComponent<UnityEngine.Tilemaps.TilemapRenderer>(); tallR.sharedMaterial = lit; tallR.sortingOrder = 6; tallTm.color = wallStyle.tint;
for (int x = 4; x <= 21; x++) for (int y = 81; y <= 86; y++) tallTm.SetTile(new UnityEngine.Vector3Int(x, y, 0), wallStyle.face);
Exclude("高い壁（歩けない）", 3.5f, 80.6f, 22.5f, 87f);
// 高い所の大時計（ゆっくり回る）・歯車・吊りランタン・上から差す光
var clock = GO(w2, "大時計（ゆっくり回る）", 12.5f, 87.2f);
{ var sr = clock.AddComponent<UnityEngine.SpriteRenderer>(); sr.sprite = gearBig; sr.sharedMaterial = lit; sr.sortingOrder = 7; clock.transform.localScale = new UnityEngine.Vector3(5f, 5f, 1f);
  var m = clock.AddComponent<LoopMotion>(); m.EditorSet(LoopMotion.Kind.Rotate, -3f, 0f, 1f, false); }
foreach (var p in new[]{ new UnityEngine.Vector3(7.5f, 84.5f, 1.6f), new UnityEngine.Vector3(17.8f, 85.2f, 2.2f) })
{ var g = GO(w2, "高い所の歯車", p.x, p.y); var sr = g.AddComponent<UnityEngine.SpriteRenderer>(); sr.sprite = gearBig; sr.sharedMaterial = lit; sr.sortingOrder = 7; sr.color = new UnityEngine.Color(0.8f, 0.78f, 0.85f);
  g.transform.localScale = new UnityEngine.Vector3(p.z, p.z, 1f); var m = g.AddComponent<LoopMotion>(); m.EditorSet(LoopMotion.Kind.Rotate, p.x < 10f ? 6f : -4f, 0f, 1f, false); }
Put("ランタン（吊る・揺れる）", 8.5f, 83.4f, w2); Put("ランタン（吊る・揺れる）", 16.5f, 83.4f, w2);
{ var l = MapLightSpriteMaker.CreateWindow("上から差す光", new UnityEngine.Vector3(12.5f, 77.5f, 0f), new UnityEngine.Color(1f, 0.88f, 0.7f), 0.8f, 2.4f); l.transform.SetParent(w2, true); }
{ var enter = Box(w2, "入ったら見上げる（範囲）", 18.5f, 74f, 22.5f, 80f);
  var seq = Seq(w2, "見上げる");
  var top = Shot(w2, "構図：見上げる（大時計の上の空）", 12.5f, 93f, 0.72f, true, "大時計と、その上の空。範囲の外まで映す");
  MapStagingMenu.Shots(seq.gameObject, false, 0f, MapStagingMenu.Shot(top, 4.0f, 1.6f, PresentationCurve.Smooth, 0f));
  var still = seq.gameObject.AddComponent<StillShowEventAction>(); MapStagingMenu.Set(still, "sprite", stillTower); MapStagingMenu.Set(still, "motion", 2); MapStagingMenu.Set(still, "fadeSeconds", 1.5f); MapStagingMenu.Set(still, "holdCinemaBars", false);
  MapStagingMenu.Shots(seq.gameObject, true, 2.5f);
  Reaction(w2, "W2 見上げた", AreaCond(enter), true, seq, null); }

// ================= E2 蒸気機関（跳ね橋） =================
var e2 = GO(root.transform, "E2 蒸気機関の部屋（跳ね橋）", 37f, 78f).transform;
Room(e2, "蒸気機関", 28, 47, 74, 82, new UnityEngine.Color(0.85f, 0.66f, 0.55f), 0.42f, Sky("夕焼け"), SkyArea.ModeChoice.LookDown);
var e2sw = Switch(e2, "蒸気機関の弁（回す）", 30.5f, 76.2f); SetProp(e2sw.GetComponent<GimmickSwitch>(), "action", 1); SetProp(e2sw, "saveId", "Staging_E2_Valve");
var e2on = Cond(e2sw, GimmickCompare.On);
// 奥の壁の配管（つながるタイル）：弁の上から右へ
var pipes = new UnityEngine.GameObject("蒸気機関の配管（つながる）"); pipes.transform.SetParent(gridRoot.transform, false);
var pipeTm = pipes.AddComponent<UnityEngine.Tilemaps.Tilemap>(); var pipeR = pipes.AddComponent<UnityEngine.Tilemaps.TilemapRenderer>(); pipeR.sharedMaterial = lit; pipeR.sortingOrder = 5;
var pipeTile = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.TileBase>("Assets/Images/Mapchip/配管（つながる）.asset");
for (int x = 30; x <= 46; x++) pipeTm.SetTile(new UnityEngine.Vector3Int(x, 83, 0), pipeTile);
for (int y = 77; y <= 82; y++) pipeTm.SetTile(new UnityEngine.Vector3Int(30, y, 0), pipeTile);
var machine = GO(e2, "機関（霜 → 色が戻る）", 42f, 79f).transform;
var gearA = Put("歯車（立てる）", 42.6f, 80.6f, machine); var gearB = Put("歯車（立てる）", 44.4f, 79.4f, machine);
foreach (var g in new[]{ gearA, gearB }) { var spin = g.GetComponentInChildren<UnityEngine.SpriteRenderer>().gameObject; var m = spin.AddComponent<LoopMotion>(); m.EditorSet(LoopMotion.Kind.Rotate, g == gearA ? 40f : -55f, 0f, 2.5f, false); m.EditorConditions.Add(e2on); }
// ピストン（往復）
for (int i = 0; i < 2; i++) { var p = GO(machine, "ピストン" + (i + 1), 40.0f + i * 1.0f, 80.4f); var sr = p.AddComponent<UnityEngine.SpriteRenderer>(); sr.sprite = kabe1; sr.sharedMaterial = lit; sr.sortingOrder = 6; sr.color = new UnityEngine.Color(0.75f, 0.62f, 0.4f);
  p.transform.localScale = new UnityEngine.Vector3(0.7f, 1.2f, 1f); var m = p.AddComponent<LoopMotion>(); m.EditorSet(LoopMotion.Kind.Shuttle, 0.9f, 0.5f, 1.5f, true); m.EditorSetPhase(i * 0.5f); m.EditorConditions.Add(e2on); }
var steamA = Put("蒸気", 41.8f, 81.6f, machine); var steamB = Put("蒸気", 33.5f, 83.4f, machine);
{ var cr = machine.gameObject.AddComponent<ColorRestoreTarget>(); SetField(cr, "conditions", new System.Collections.Generic.List<GameCondition>{ e2on }); SetField(cr, "startWhenRestored", new UnityEngine.GameObject[]{ steamA, steamB }); }
{ var cr = pipes.AddComponent<ColorRestoreTarget>(); SetField(cr, "conditions", new System.Collections.Generic.List<GameCondition>{ e2on }); }
var flow = pipes.AddComponent<PipeFlow>(); { var st = GO(e2, "管を伝う光の始まり（弁）", 30.5f, 77.5f); SetField(flow, "startPoint", st.transform); SetField(flow, "conditions", new System.Collections.Generic.List<GameCondition>{ e2on }); SetField(flow, "interval", 2.2f); }
steamA.SetActive(false); steamB.SetActive(false);
// 床の裂け目（x37〜38・全部の段）と跳ね橋
var pit = GO(e2, "床の裂け目（暗い）", 38f, 78.5f);
{ var sr = pit.AddComponent<UnityEngine.SpriteRenderer>(); sr.sprite = kabe1; sr.sharedMaterial = lit; sr.sortingOrder = 4; sr.color = new UnityEngine.Color(0.02f, 0.02f, 0.04f); pit.transform.localScale = new UnityEngine.Vector3(2f, 9f, 1f); }
Exclude("裂け目（歩けない・下）", 37f, 73.6f, 39f, 77f);
Exclude("裂け目（歩けない・上）", 37f, 79.4f, 39f, 83f);
var lane = Exclude("裂け目（歩けない・橋の所）", 37f, 77f, 39f, 79.4f);
var bridge = GO(e2, "跳ね橋（上がっている）", 38f, 78.2f + 1.6f);
{ // 板 3 枚（仮の絵＝Kabe.1 を木の色に。跳ね橋の絵は素材のお願い MAP-31）
  for (int i = 0; i < 3; i++) { var plank = GO(bridge.transform, "板" + (i + 1), 38f, 78.2f + 1.6f + (i - 1) * 0.36f); var psr = plank.AddComponent<UnityEngine.SpriteRenderer>(); psr.sprite = kabe1; psr.sharedMaterial = lit; psr.sortingOrder = 5;
    psr.color = new UnityEngine.Color(0.62f - i * 0.04f, 0.44f - i * 0.03f, 0.26f); plank.transform.localScale = new UnityEngine.Vector3(2.7f, 0.32f, 1f); }
  bridge.transform.localScale = new UnityEngine.Vector3(1.15f, 1.15f, 1f);
  var mv = bridge.AddComponent<MapMover>(); mv.EditorSet("Staging_E2_Bridge", new UnityEngine.Vector2(0f, -1.6f), 0f, 1f / 1.15f, 1f, 2.2f);
  mv.EditorSetFeel(PresentationCurve.Smooth, 0.02f, 0.12f, true); mv.EditorSetDone(new UnityEngine.GameObject[0], new[]{ lane }); }
{ var seq = Seq(e2, "機関が動き出す");
  var shot = Shot(e2, "構図：跳ね橋と機関", 40f, 78.5f, 0.85f, false, "動き出す機関と、下りる跳ね橋");
  var pf = seq.gameObject.AddComponent<PipeFlowEventAction>(); SetField(pf, "flow", flow); SetField(pf, "count", 2);
  var sh = seq.gameObject.AddComponent<ShakeEventAction>(); MapStagingMenu.Set(sh, "strength", 0.06f); MapStagingMenu.Set(sh, "duration", 1.2f);
  MapStagingMenu.Shots(seq.gameObject, false, 0f, MapStagingMenu.Shot(shot, 1.4f, 0.3f, PresentationCurve.Smooth, 0f));
  seq.gameObject.AddComponent<MapMoverEventAction>().EditorSet(bridge.GetComponent<MapMover>(), false, true);
  MapStagingMenu.Wait(seq.gameObject, 0.6f);
  MapStagingMenu.Shots(seq.gameObject, true, 1.2f);
  Reaction(e2, "E2 機関が動き出した", e2on, true, seq, null); }
Put("ランタン（吊る・揺れる）", 33.5f, 84.4f, e2); Put("歯車（転がる）", 34.5f, 75.5f, e2); Put("歯車（転がる）", 35.2f, 76.3f, e2);

// ================= W3 動く壁の通路 =================
dy = 14f;
var w3 = GO(root.transform, "W3 動く壁の通路", 12f, 98f).transform;
Room(w3, "動く壁の通路", 2, 21, 96, 100, new UnityEngine.Color(0.62f, 0.6f, 0.75f), 0.3f, Sky("黒"), SkyArea.ModeChoice.LookDown);
var fake = FakeWall(w3, "沈む壁（x6〜7）", 6, 96, 2, 4);
var fakeEx = Exclude("沈む壁（歩けない）", 5.6f, 95.6f, 8.4f, 101f);
{ var mv = fake.AddComponent<MapMover>(); mv.EditorSet("Staging_W3_Wall", new UnityEngine.Vector2(0f, -3.5f), 0f, 1f, 0f, 3.2f);
  mv.EditorSetFeel(PresentationCurve.Linear, 0.04f, 0.1f, true); mv.EditorSetDone(new UnityEngine.GameObject[0], new[]{ fakeEx }); }
var lever = Switch(w3, "古いレバー（引く）", 19.5f, 97.2f); SetProp(lever.GetComponent<GimmickSwitch>(), "action", 1); SetProp(lever, "saveId", "Staging_W3_Lever");
{ var seq = Seq(w3, "道が現れる");
  var shot = Shot(w3, "構図：沈む壁", 9f, 98.5f, 1.0f, false, "壁が沈んで、奥の小部屋が見える");
  MapStagingMenu.Shots(seq.gameObject, false, 0f, MapStagingMenu.Shot(shot, 1.0f, 0.3f, PresentationCurve.Smooth, 0f));
  seq.gameObject.AddComponent<MapMoverEventAction>().EditorSet(fake.GetComponent<MapMover>(), false, true);
  MapStagingMenu.Wait(seq.gameObject, 0.8f);
  MapStagingMenu.Shots(seq.gameObject, true, 1.2f);
  Reaction(w3, "W3 壁が沈んだ", Cond(lever, GimmickCompare.On), true, seq, null); }
// 奥の小部屋：窓の光の中に「記憶のかけら」（近づくと光の粒になって消える）
{ var l = MapLightSpriteMaker.CreateWindow("小部屋の窓の光", new UnityEngine.Vector3(3.8f, 98.2f + dy, 0f), new UnityEngine.Color(1f, 0.92f, 0.78f), 0.85f, 1.4f); l.transform.SetParent(w3, true);
  Put("窓", 3.5f, 102.5f, w3);
  var frag = GO(w3, "記憶のかけら（消えていく物）", 3.6f, 98.0f); var sr = frag.AddComponent<UnityEngine.SpriteRenderer>(); sr.sprite = gearSmall; sr.sharedMaterial = lit; sr.sortingOrder = 100; sr.color = new UnityEngine.Color(1f, 0.9f, 0.7f); frag.transform.localScale = new UnityEngine.Vector3(0.45f, 0.45f, 1f);
  var fa = frag.AddComponent<FadeAway>(); fa.EditorSet(1.3f, 2.2f, new UnityEngine.Color(1f, 0.95f, 0.8f, 0.9f), 0.2f, false, "");
  var glow = MapLookMenu.CreateLight("かけらの光", new UnityEngine.Vector3(3.6f, 98.1f + dy, 0f), new UnityEngine.Color(1f, 0.85f, 0.6f), 0.7f, 1.6f, true); glow.transform.SetParent(frag.transform, true); glow.GetComponent<UnityEngine.Rendering.Universal.Light2D>().shadowsEnabled = false; }
Put("ランタン（吊る・揺れる）", 14.5f, 102.4f, w3);

// ================= E3 光が変わる部屋（停電・崩れる壁） =================
var e3 = GO(root.transform, "E3 光が変わる部屋", 36f, 98f).transform;
var e3tone = Room(e3, "光が変わる部屋", 28, 44, 94, 102, new UnityEngine.Color(0.7f, 0.7f, 0.82f), 0.32f, Sky("黒"), SkyArea.ModeChoice.LookDown);
Room(e3, "露台", 31, 41, 107, 110, new UnityEngine.Color(1f, 0.9f, 0.78f), 0.95f, Sky("夕焼け"), SkyArea.ModeChoice.LookDown);
var e3rigGo = GO(e3, "光のセット（光が変わる部屋）", 36f, 98f);
var ceiling = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var x in new[]{ 31.5f, 36.5f, 41.5f }) { var l = MapLookMenu.CreateLight("天井の灯り", new UnityEngine.Vector3(x, 99f + dy, 0f), new UnityEngine.Color(1f, 0.93f, 0.8f), 0.9f, 5f, false); l.transform.SetParent(e3rigGo.transform, true); ceiling.Add(l); }
{ var em = MapLookMenu.CreateLight("非常灯（赤）", new UnityEngine.Vector3(29.5f, 101.5f + dy, 0f), new UnityEngine.Color(1f, 0.18f, 0.12f), 0f, 9f, true); em.transform.SetParent(e3rigGo.transform, true); em.GetComponent<UnityEngine.Rendering.Universal.Light2D>().enabled = false;
  var outside = MapLightSpriteMaker.CreateWindow("崩れた壁から差す外の光", new UnityEngine.Vector3(36.5f, 99.5f + dy, 0f), new UnityEngine.Color(1f, 0.86f, 0.62f), 0f, 3.2f); outside.transform.SetParent(e3rigGo.transform, true); outside.GetComponent<UnityEngine.Rendering.Universal.Light2D>().enabled = false; }
var rig3 = e3rigGo.AddComponent<LightRig>(); rig3.EditorTone = e3tone; rig3.EditorSetSaveId("Staging_E3");
{ var s = rig3.EditorCapture("通常"); s.changeTone = true; s.toneColor = new UnityEngine.Color(0.7f, 0.7f, 0.82f); s.toneIntensity = 0.32f;
  var s2 = rig3.EditorCapture("停電"); s2.changeTone = true; s2.toneColor = new UnityEngine.Color(0.2f, 0.22f, 0.35f); s2.toneIntensity = 0.04f; foreach (var e in s2.lights) e.intensity = 0f;
  var s3 = rig3.EditorCapture("非常灯"); s3.changeTone = true; s3.toneColor = new UnityEngine.Color(0.5f, 0.2f, 0.2f); s3.toneIntensity = 0.08f; foreach (var e in s3.lights) e.intensity = e.light.name.Contains("非常灯") ? 1.4f : 0f;
  var s4 = rig3.EditorCapture("外の光"); s4.changeTone = true; s4.toneColor = new UnityEngine.Color(1f, 0.88f, 0.72f); s4.toneIntensity = 0.75f; foreach (var e in s4.lights) e.intensity = e.light.name.Contains("外の光") ? 1.3f : (e.light.name.Contains("非常灯") ? 0f : 0.4f); }
var panel = Switch(e3, "配電盤（停電 ↔ 戻す）", 29.5f, 95.2f); SetProp(panel, "saveId", "Staging_E3_Panel");
{ var off = Seq(e3, "停電 → 非常灯"); SetProp(off, "lockPlayer", false);
  off.gameObject.AddComponent<LightRigEventAction>().EditorSet(rig3, "停電", LightRig.SwitchStyle.Flicker, 1.4f, true);
  var sh = off.gameObject.AddComponent<ShakeEventAction>(); MapStagingMenu.Set(sh, "strength", 0.04f); MapStagingMenu.Set(sh, "duration", 0.3f);
  MapStagingMenu.Wait(off.gameObject, 1.0f);
  off.gameObject.AddComponent<LightRigEventAction>().EditorSet(rig3, "非常灯", LightRig.SwitchStyle.Smooth, 1.5f, false);
  var on = Seq(e3, "電気が戻る"); SetProp(on, "lockPlayer", false);
  on.gameObject.AddComponent<LightRigEventAction>().EditorSet(rig3, "通常", LightRig.SwitchStyle.Flicker, 1.2f, false);
  Reaction(e3, "E3 停電", Cond(panel, GimmickCompare.On), false, off, on); }
// 奥の壁（x35〜37・y103〜106）が急に崩れる：偽の壁＋歩けない形 → 崩れた後に がれき・外の光
var breakRoot = GO(e3, "崩れる壁（奥）", 36.5f, 104.5f);
var fakeBack = FakeWall(breakRoot.transform, "崩れる前の壁", 35, 103, 3, 3);
var backEx = Exclude("崩れる壁（歩けない）", 34.6f, 102.9f, 38.4f, 107.2f);
var rubble = GO(breakRoot.transform, "崩れた後（がれき）", 36.5f, 103.5f);
for (int i = 0; i < 7; i++) Put("がれき", 35.2f + (i % 4) * 0.7f, 103.3f + (i / 4) * 0.6f, rubble.transform);
Put("割れた板", 38.2f, 103.0f, rubble.transform);
var mb = breakRoot.AddComponent<MapBreak>(); mb.EditorSet("Staging_E3_Wall", new[]{ fakeBack, backEx }, new[]{ rubble }, kabe1, 1.4f);
rubble.SetActive(false);
{ var near = Box(e3, "奥へ進むと崩れる（範囲）", 32.5f, 99.5f, 40.5f, 102.6f);
  var seq = Seq(e3, "壁が崩れる → 外の光");
  var shot = Shot(e3, "構図：崩れる壁", 36.5f, 102.5f, 1.1f, false, "崩れる壁と、その向こうの露台");
  MapStagingMenu.Shots(seq.gameObject, false, 0f, MapStagingMenu.Shot(shot, 0.8f, 0.1f, PresentationCurve.Smooth, 0f));
  seq.gameObject.AddComponent<MapBreakEventAction>().EditorSet(mb, true);
  seq.gameObject.AddComponent<TimeFlowEventAction>().EditorSet(TimeFlowEventAction.Kind.Mute, 0.15f, 1f, false);
  seq.gameObject.AddComponent<LightRigEventAction>().EditorSet(rig3, "外の光", LightRig.SwitchStyle.Smooth, 3.0f, false);
  MapStagingMenu.Wait(seq.gameObject, 1.6f);
  seq.gameObject.AddComponent<TimeFlowEventAction>().EditorSet(TimeFlowEventAction.Kind.Unmute, 1.5f, 1f, false);
  MapStagingMenu.Shots(seq.gameObject, true, 1.4f);
  Reaction(e3, "E3 壁が崩れた", AreaCond(near), true, seq, null); }
Put("本棚", 33.5f, 102.05f, e3); Put("本棚", 40.5f, 102.05f, e3);

// ================= W4 回想の道 =================
var w4 = GO(root.transform, "W4 回想の道", 12f, 122f).transform;
Room(w4, "回想の道", 2, 21, 120, 124, new UnityEngine.Color(1f, 0.97f, 0.92f), 0.95f, Sky("白い空間"), SkyArea.ModeChoice.LookDown);
{ var w = Box(w4, "天候の範囲：回想の道の光の粒", 1.5f, 118f, 22.5f, 128f).gameObject.AddComponent<WeatherArea>();
  SetProp(w, "weather", UnityEditor.AssetDatabase.LoadAssetAtPath<WeatherPreset>("Assets/Resources/Presentation/Weather/Weather_光の粒.asset")); SetProp(w, "priority", 2); }
var reveal = GO(w4, "足元から現れる物（昔の部屋）", 12f, 122f);
{ var rv = reveal.AddComponent<MemoryReveal>(); rv.EditorSet(3.2f, 1.6f, 1.4f, true, 0.18f, 5f); }
foreach (var p in new[]{ new UnityEngine.Vector3(18.5f, 123.4f, 0), new UnityEngine.Vector3(13.5f, 120.8f, 1), new UnityEngine.Vector3(9.5f, 123.6f, 2), new UnityEngine.Vector3(5.5f, 121.2f, 3) })
{ string n = p.z == 0 ? "本棚" : p.z == 1 ? "ランタン（置く）" : p.z == 2 ? "割れた板" : "歯車（転がる）"; Put(n, p.x, p.y, reveal.transform); }
// 足元の石畳（壁のかけらを薄く並べる＝道が現れる）
for (int i = 0; i < 18; i++) { var s = GO(reveal.transform, "道の石" + i, 20.5f - i, 121.9f + ((i % 2) == 0 ? 0.15f : -0.15f)); var sr = s.AddComponent<UnityEngine.SpriteRenderer>(); sr.sprite = kabe1; sr.sharedMaterial = lit; sr.sortingOrder = 3; sr.color = new UnityEngine.Color(0.86f, 0.82f, 0.74f, 0.85f); s.transform.localScale = new UnityEngine.Vector3(0.9f, 0.7f, 1f); }
{ var g1 = MapStagingMenu.CreateGhost("記憶の影：ノア", new UnityEngine.Vector2(20.5f, 122.3f + dy), new[]{ UnityEngine.Vector2.zero, new UnityEngine.Vector2(-6f, 0.4f), new UnityEngine.Vector2(-12f, -0.2f), new UnityEngine.Vector2(-16f, 0.2f) }, noahFrames[0]);
  g1.transform.SetParent(w4, true); var gh = g1.GetComponentInChildren<MemoryGhost>(); SetField(gh, "walkFrames", noahFrames); SetField(gh, "speed", 1.0f);
  var g2 = MapStagingMenu.CreateGhost("記憶の影：シグル", new UnityEngine.Vector2(21.3f, 121.5f + dy), new[]{ UnityEngine.Vector2.zero, new UnityEngine.Vector2(-6f, 0.2f), new UnityEngine.Vector2(-12f, -0.4f), new UnityEngine.Vector2(-16f, -0.1f) }, sigleSprite);
  g2.transform.SetParent(w4, true); var gh2 = g2.GetComponentInChildren<MemoryGhost>(); SetField(gh2, "speed", 1.0f); }
{ var frag = GO(w4, "記憶のかけら（道の終わり）", 3.5f, 122.2f); var sr = frag.AddComponent<UnityEngine.SpriteRenderer>(); sr.sprite = lantern; sr.sharedMaterial = lit; sr.sortingOrder = 100; sr.color = new UnityEngine.Color(1f, 0.95f, 0.85f); frag.transform.localScale = new UnityEngine.Vector3(0.6f, 0.6f, 1f);
  var fa = frag.AddComponent<FadeAway>(); fa.EditorSet(1.4f, 2.6f, new UnityEngine.Color(1f, 0.97f, 0.88f, 0.9f), 0.25f, false, ""); }
{ var enter = Box(w4, "回想の道の中（範囲）", 1.5f, 119.5f, 21.8f, 125.5f);
  var inSeq = Seq(w4, "回想に入る"); SetProp(inSeq, "lockPlayer", false);
  var fb = inSeq.gameObject.AddComponent<FlashbackEnterEventAction>(); MapStagingMenu.Set(fb, "preset", PresentationDirector.Find<FlashbackPreset>("Flashback_回想")); MapStagingMenu.Set(fb, "seconds", 2.5f); MapStagingMenu.Set(fb, "waitUntilDone", false);
  var outSeq = Seq(w4, "回想から戻る"); SetProp(outSeq, "lockPlayer", false);
  var fo = outSeq.gameObject.AddComponent<FlashbackExitEventAction>(); MapStagingMenu.Set(fo, "seconds", 2.0f); MapStagingMenu.Set(fo, "waitUntilDone", false);
  Reaction(w4, "W4 回想の中", AreaCond(enter), false, inSeq, outSeq); }

// ================= E4 ショックと寂しさ =================
var e4 = GO(root.transform, "E4 ショックと寂しさの部屋", 37f, 122f).transform;
Room(e4, "ショックと寂しさ", 28, 47, 119, 126, new UnityEngine.Color(0.85f, 0.86f, 0.95f), 0.75f, Sky("白い空間"), SkyArea.ModeChoice.LookDown);
System.Func<string, float, MapStagingMenu.Kind, GimmickState> Station = (n, x, kind) => {
  var st = Switch(e4, n, x, 120.6f); SetProp(st, "resetAfter", 0.5f); SetProp(st, "save", false);
  var g = MapStagingMenu.Create(kind, new UnityEngine.Vector2(x, 123f + dy)); g.transform.SetParent(e4, true);
  var still = g.GetComponent<StillShowEventAction>(); if (still != null) MapStagingMenu.Set(still, "sprite", stillTest);
  Reaction(e4, "E4 " + n, Cond(st, GimmickCompare.On), false, g.GetComponent<EventSequence>(), null); return st; };
Station("台座「ショック」", 32.5f, MapStagingMenu.Kind.Shock);
var lonely = Station("台座「寂しさ」", 43.5f, MapStagingMenu.Kind.Lonely);
{ // 寂しさのあとは色調と天候を戻す（見本の部屋なので）
  var g = e4.Find("演出：寂しさ").gameObject;
  var mr = g.AddComponent<MoodResetEventAction>(); MapStagingMenu.Set(mr, "seconds", 3f);
  var wr = g.AddComponent<WeatherEventAction>(); MapStagingMenu.Set(wr, "mode", 2); MapStagingMenu.Set(wr, "seconds", 3f); }
Put("ランタン（置く）", 37.5f, 124.6f, e4);

UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
Log.Append("saved=").Append(UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene)).Append("\n");
var issues = new System.Collections.Generic.List<SceneChecker.Issue>(); SceneChecker.CheckScene(scene, issues);
foreach (var i in issues) if (i.level != SceneChecker.Level.Info) Log.Append("check ").Append(i.level).Append(": ").Append(i.message).Append("\n");
return Log.ToString();
