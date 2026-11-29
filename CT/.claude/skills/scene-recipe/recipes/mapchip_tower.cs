// Test_Mapchip の北：マップチップで作る「塔の中」の見本（x29〜66・y28〜56）。見せ方と配置の道具の段階 9（11-29）。
//  ・機関室（下の階・見下ろす夕焼け）：浜辺の遺跡（部屋 B の奥の扉）から北へ入る。霜の付いた配管とバルブ → 「調律の台座」を調べると真鍮色が戻り、蒸気と管を伝う光が動き出す
//  ・書斎（真ん中・外は黒）：本棚の列の 1 か所が崩れて板が積もり、上に窓。窓の光とちり
//  ・記憶の部屋（上の階・白い空間）：崩れた天井から雪が降り込み、吹きだまり。物は鐘の光だけ
// 作り方はプランナーと同じ道具：マップの土台（設計図・塔の中）→ つながるタイル → 小物の置き場（PropPlacer）→ 部屋のテーマの範囲。
// mapprops_assets・mapplan_assets・mapchip_beach のあとに流す。ルート「塔の中（Test_Mapchip_Tower）」と「Grid（塔の中）」を消して作る（何度でも）
// @helpers
const string ScenePath = "Assets/Scenes/Test_Mapchip.unity";
var scene = OpenSceneSafe(ScenePath);
System.Func<string, UnityEngine.GameObject> FindRoot = n => { foreach (var g in scene.GetRootGameObjects()) if (g.name == n) return g; return null; };
foreach (var n in new[]{ "塔の中（Test_Mapchip_Tower）", "Grid（塔の中）" }) { var old = FindRoot(n); if (old != null) { UnityEngine.Object.DestroyImmediate(old); Log.Append("removed ").Append(n).Append("\n"); } }
if (FindRoot("浜辺と遺跡（Test_Mapchip_Beach）") == null) throw new System.Exception("先に mapchip_beach を流す");
UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);

// ---- マップの範囲を北まで広げる（66×56） ----
{ MapBounds mb = null; foreach (var g in scene.GetRootGameObjects()) { mb = g.GetComponentInChildren<MapBounds>(true); if (mb != null) break; }
  if (mb == null) throw new System.Exception("MapBounds がない（先に mapchip_test）");
  var sr = mb.GetComponent<UnityEngine.SpriteRenderer>(); const float TotalW = 66f, TotalH = 56f;
  mb.transform.position = new UnityEngine.Vector3(TotalW / 2f, TotalH / 2f, 0f);
  mb.transform.localScale = new UnityEngine.Vector3(TotalW / sr.sprite.bounds.size.x, TotalH / sr.sprite.bounds.size.y, 1f);
  mb.gameObject.name = "マップの範囲（見えない絵。シーン全体 66×56 マス）"; }

// ---- マップの土台（塔の中・壁の素材_塔の中＝面 3 段） ----
var plan = MapPlanMenu.Create("Grid（塔の中）", UnityEngine.Vector3.zero, false);
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(plan.gameObject, scene);
plan.placeKind = MapPlan.PlaceKind.Tower;
plan.wallStyle = UnityEditor.AssetDatabase.LoadAssetAtPath<WallStyle>("Assets/Data/Map/壁の素材_塔の中.asset");
plan.edgeRims = MapPlan.EdgeSides.None;
plan.erodePileEdge = true;
plan.pileColor = new UnityEngine.Color(0.95f, 0.97f, 1f, 1f);   // 積もる物＝雪（砂の絵を白く）
const string PlanDir = "Assets/Images/Mapchip/設計図/設計図_";
System.Func<string, PlanTile> PT = n => { var t = UnityEditor.AssetDatabase.LoadAssetAtPath<PlanTile>(PlanDir + n + ".asset"); if (t == null) throw new System.Exception("no plan tile " + n); return t; };
var pRoom = PT("部屋の床"); var pDoor = PT("扉"); var pPile = PT("積もる物");
System.Action<int, int, int, int, PlanTile> Cells = (x0, x1, y0, y1, t) => { for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) plan.plan.SetTile(new UnityEngine.Vector3Int(x, y, 0), t); };
// 機関室：床 x44〜58・y35〜42（奥の面 y43〜45・縁 y46、手前の面 y32〜34、その下に外壁が消える）
Cells(44, 58, 35, 42, pRoom);
// 浜辺からの通り道：x53〜54・y28〜34（一番下は扉＝浜辺の「つなぎ」と重なる）
Cells(53, 54, 29, 34, pRoom); Cells(53, 54, 28, 28, pDoor);
// 書斎：床 x30〜40・y37〜44（奥の面 y45〜47）、廊下 x41〜43・y39〜40 で機関室へ
Cells(30, 40, 37, 44, pRoom); Cells(41, 43, 39, 40, pRoom);
// 記憶の部屋：床 x50〜56・y48〜51（奥の面 y52〜54）、機関室の奥から階段 x52〜53・y43〜47
Cells(50, 56, 48, 51, pRoom); Cells(52, 53, 43, 47, pRoom);
// 雪の吹きだまり（記憶の部屋の奥の右）
for (int x = 53; x <= 56; x++) for (int y = 49; y <= 51; y++) if (x + y >= 102) plan.pilePlan.SetTile(new UnityEngine.Vector3Int(x, y, 0), pPile);
plan.walkArea = plan.transform.Find("歩ける範囲（設計図から）").GetComponent<WalkArea>();
Log.Append("map plan: ").Append(MapPlanBuilder.BuildAll(plan, false)).Append("\n");

UnityEngine.Material lit = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
System.Func<string, int, UnityEngine.Tilemaps.Tilemap> Layer = (n, order) => {
  var g = new UnityEngine.GameObject(n); g.transform.SetParent(plan.transform, false);
  var tm = g.AddComponent<UnityEngine.Tilemaps.Tilemap>(); var r = g.AddComponent<UnityEngine.Tilemaps.TilemapRenderer>(); r.sortingOrder = order; r.sharedMaterial = lit; return tm; };
System.Func<string, UnityEngine.Tilemaps.TileBase> Tile = n => { var t = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.TileBase>("Assets/Images/Mapchip/" + n + ".asset"); if (t == null) throw new System.Exception("no tile " + n); return t; };
var pipe = Tile("配管（つながる）"); var valveL = Tile("配管_バルブ（左）"); var valveR = Tile("配管_バルブ（右）"); var rail = Tile("手すり（つながる）"); var window = Tile("Mado.1_窓");

// ---- 機関室の配管（つながるタイル）：奥の壁の面を 2 本の束で走り、右端で床へ下りてボイラー（大歯車）へ ----
var pipes = Layer("機関室の配管（つながる）", 5);
System.Action<int, int, UnityEngine.Tilemaps.TileBase> PP = (x, y, t) => pipes.SetTile(new UnityEngine.Vector3Int(x, y, 0), t);
// 束は 1 段あけて 2 本（隣の段に並べると上下もつながってしまう）。左端で 2 本をつなぐ
for (int x = 46; x <= 57; x++) PP(x, 43, pipe);                          // 1 本目（下）
PP(50, 43, valveL); PP(51, 43, valveR);                                  // 見せ場のバルブ
for (int y = 39; y <= 42; y++) PP(57, y, pipe);                          // 右端で床へ下りてボイラーへ
for (int x = 46; x <= 56; x++) PP(x, 45, pipe);                          // 2 本目（上）
PP(46, 44, pipe);                                                        // 左端で上下をつなぐ
// 書斎の窓（奥の壁の面・崩れた本棚の上）
var deco = plan.transform.Find("飾り（手で塗る・並び順 5）").GetComponent<UnityEngine.Tilemaps.Tilemap>();
deco.SetTile(new UnityEngine.Vector3Int(35, 46, 0), window);
// 手すり（機関室の手前のふち。通り道の所は開ける）：常に手前の層
var front = plan.transform.Find("常に手前（手で塗る・並び順 150）").GetComponent<UnityEngine.Tilemaps.Tilemap>();
for (int x = 45; x <= 51; x++) front.SetTile(new UnityEngine.Vector3Int(x, 35, 0), rail);
for (int x = 56; x <= 57; x++) front.SetTile(new UnityEngine.Vector3Int(x, 35, 0), rail);

// ---- ルート ----
var root = new UnityEngine.GameObject("塔の中（Test_Mapchip_Tower）"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
System.Func<UnityEngine.GameObject, string, float, float, float, float, UnityEngine.BoxCollider2D> Box = (parent, n, xMin, yMin, xMax, yMax) => {
  var g = NewGO(parent.transform, n, new UnityEngine.Vector3((xMin + xMax) / 2f, (yMin + yMax) / 2f, 0f));
  var b = g.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(xMax - xMin, yMax - yMin); return b; };
System.Func<string, RoomTheme> Theme = n => { var t = UnityEditor.AssetDatabase.LoadAssetAtPath<RoomTheme>("Assets/Data/Map/テーマ/テーマ_" + n + ".asset"); if (t == null) throw new System.Exception("no theme " + n + "（先に mapprops_assets）"); return t; };

// 部屋のテーマ（色味・空・霧・ちり）とカメラの範囲
var themes = NewGO(root.transform, "部屋のテーマ", UnityEngine.Vector3.zero);
System.Action<string, float, float, float, float> ThemeArea = (n, x0, y0, x1, y1) => {
  var b = Box(themes, "部屋のテーマ：" + n, x0, y0, x1, y1); var a = b.gameObject.AddComponent<RoomThemeArea>(); a.Theme = Theme(n);
  Log.Append(RoomThemeAreaEditor.Apply(a, false)).Append("\n"); };
ThemeArea("機関室", 43.5f, 28f, 59.5f, 47f);
ThemeArea("書斎", 29.5f, 31f, 43.5f, 49f);
ThemeArea("記憶の部屋", 49.5f, 47f, 57.5f, 56f);
var cams = NewGO(root.transform, "カメラの範囲", UnityEngine.Vector3.zero);
foreach (var c in new[]{ Box(cams, "カメラの範囲：機関室", 42.5f, 28f, 60f, 47.5f), Box(cams, "カメラの範囲：書斎（小さい部屋＝横は真ん中に止まる）", 29f, 31f, 42.5f, 49f), Box(cams, "カメラの範囲：記憶の部屋（小さい部屋）", 48.5f, 46f, 58f, 56f) })
  { var ca = c.gameObject.AddComponent<CameraArea>(); SetProp(ca, "priority", 1); }
// 記憶の部屋：崩れた天井から雪（天候の範囲）
{ var b = Box(root, "天候の範囲：記憶の部屋の雪", 49.5f, 47f, 57.5f, 56f); var w = b.gameObject.AddComponent<WeatherArea>();
  SetProp(w, "weather", UnityEditor.AssetDatabase.LoadAssetAtPath<WeatherPreset>("Assets/Resources/Presentation/Weather/Weather_雪.asset")); SetProp(w, "priority", 1); }

// ---- 小物（小物の置き場と同じ処理） ----
System.Func<string, PropPreset> Pre = n => { var p = UnityEditor.AssetDatabase.LoadAssetAtPath<PropPreset>("Assets/Data/Map/小物/小物_" + n + ".asset"); if (p == null) throw new System.Exception("no preset " + n); return p; };
var props = NewGO(root.transform, "小物", UnityEngine.Vector3.zero).transform;
var machine = NewGO(props, "機関室の小物（霜 → 色が戻る）", UnityEngine.Vector3.zero).transform;
var library = NewGO(props, "書斎の小物", UnityEngine.Vector3.zero).transform;
var memory = NewGO(props, "記憶の部屋の小物", UnityEngine.Vector3.zero).transform;
System.Func<string, float, float, UnityEngine.Transform, UnityEngine.GameObject> Put = (n, x, y, parent) => PropPlacer.Place(Pre(n), new UnityEngine.Vector2(x, y), true, false, parent);
// 機関室：ボイラー（大歯車）・転がる歯車・持ち手・ランプ 2・蒸気 2（色が戻ってから）・手前の管
Put("歯車（立てる）", 57.2f, 38.2f, machine);
Put("歯車（転がる）", 47.2f, 36.4f, machine); Put("歯車（転がる）", 48.1f, 37.3f, machine); Put("バルブの持ち手", 55.2f, 36.2f, machine);
Put("吊りランプ", 47.5f, 45.6f, machine); Put("吊りランプ", 55.5f, 45.6f, machine);
var steam1 = Put("蒸気", 51.5f, 44.6f, machine); var steam2 = Put("蒸気", 57.5f, 41.5f, machine);
Put("手前の管", 47.5f, 34.6f, props);   // 機関室の手前のふちを横切る（下に来るとキャラが透けて見える）
// 書斎：本棚の列（足元＝床の一番上 y44 の上の端の少し下）。x35〜36 の 1 か所は崩れて、割れた板とがれき
foreach (var x in new[]{ 31.5f, 33.5f, 37.5f, 39.5f }) Put("本棚", x, 44.05f, library);
Put("割れた板", 35.6f, 43.4f, library);
for (int i = 0; i < 4; i++) Put("がれき", 34.6f + i * 0.55f, 42.2f + (i % 2) * 0.35f, library);
{ var l = MapLookMenu.CreateLight("机のランプの明かり（書斎）", new UnityEngine.Vector2(32.5f, 40.5f), new UnityEngine.Color(1f, 0.66f, 0.36f), 0.8f, 4f, true); l.transform.SetParent(library, true); }
{ var l = MapLightSpriteMaker.CreateWindow("窓の光（書斎）", new UnityEngine.Vector3(35.5f, 41.8f, 0f), new UnityEngine.Color(0.85f, 0.92f, 1f), 0.7f, 1.6f); l.transform.SetParent(library, true); l.AddComponent<SkyTintLight>(); }
// 記憶の部屋：鐘の光だけ
{ var l = MapLightSpriteMaker.CreatePool("鐘の光（記憶の部屋）", new UnityEngine.Vector3(52.5f, 50.2f, 0f), new UnityEngine.Color(1f, 0.95f, 0.8f), 0.9f, 3f); l.transform.SetParent(memory, true); }

// ---- 調律の台座：調べると機関室の色が戻る（真鍮色・蒸気・管を伝う光） ----
var sw = GimmickMenu.BuildSwitch(); sw.name = "調律の台座（調べると色が戻る）"; sw.transform.SetParent(root.transform, false); sw.transform.position = new UnityEngine.Vector3(51f, 37f, 0f);
var state = sw.GetComponent<GimmickState>();
SetProp(state, "displayName", "機関室の調律");
System.Func<GameCondition> Cond = () => { var gc = new GameCondition(); gc.gimmicks.Add(new GimmickCondition { target = state, compare = GimmickCompare.On }); return gc; };
pipes.gameObject.AddComponent<ColorRestoreTarget>();
// 条件のリストは private の欄なので、リフレクションで入れる
System.Action<UnityEngine.Object, string, object> SetField = (obj, field, value) => {
  var f = obj.GetType().GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
  if (f == null) throw new System.Exception("no field " + field + " in " + obj.GetType().Name); f.SetValue(obj, value); UnityEditor.EditorUtility.SetDirty(obj); };
{ var cr = pipes.GetComponent<ColorRestoreTarget>();
  SetField(cr, "conditions", new System.Collections.Generic.List<GameCondition>{ Cond() });
  SetField(cr, "startWhenRestored", new UnityEngine.GameObject[]{ steam1, steam2 }); }
{ var cr2 = machine.gameObject.AddComponent<ColorRestoreTarget>(); SetField(cr2, "conditions", new System.Collections.Generic.List<GameCondition>{ Cond() }); }
{ var flow = pipes.gameObject.AddComponent<PipeFlow>(); var start = NewGO(root.transform, "管を伝う光の始まり（バルブ）", new UnityEngine.Vector3(50.9f, 44.5f, 0f));
  SetField(flow, "startPoint", start.transform); SetField(flow, "conditions", new System.Collections.Generic.List<GameCondition>{ Cond() }); SetField(flow, "interval", 2.6f); }
steam1.SetActive(false); steam2.SetActive(false);   // 戻ってから動き出す

UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
Log.Append("saved=").Append(UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene)).Append("\n");
var issues = new System.Collections.Generic.List<SceneChecker.Issue>(); SceneChecker.CheckScene(scene, issues);
foreach (var i in issues) if (i.level != SceneChecker.Level.Info || i.message.Contains("配管") || i.message.Contains("小物")) Log.Append("check ").Append(i.level).Append(": ").Append(i.message).Append("\n");
return Log.ToString();
