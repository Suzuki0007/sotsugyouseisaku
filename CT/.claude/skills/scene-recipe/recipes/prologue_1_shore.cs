// 序章 浜辺（Prologue_Shore・E01〜E04）：マップチップの外（海・白い浜・雪）に、墓標の列・行って帰った足あと・半分埋もれた歯車・塔の正面を置き、
// E01 小舟で着く（手紙の 1 枚絵と宛名の字幕）／着くたびに音が少しこもる／立ち止まると砂の模様／E03 塔を見上げる／E04 怪物から塔の扉へ逃げる → Prologue_Dark。何度流しても同じ。保存する
// 先に prologue_0_assets（仮の絵・フラグ）。会話は Scenario_Prologue.csv
// 12-04 ユーザーの指示：画面全体を白黒にしない。光と粒子をふんだんに使い、美しさと儚さを。寂しさ・儚さ・異質な島に着いたことをマップと演出で
// @helpers
const string ScenePath = "Assets/Scenes/Prologue_Shore.unity";
const string Id = "Prologue_Shore";
const int MW = 24, MH = 36;
var built = MapchipSceneBuilder.Create(ScenePath, Id, "序章の浜辺", MW, MH);
Log.Append(built.log).Append("\n");
var scene = built.scene; var room = built.room; var plan = built.plan;

// ---------------- 素材・小道具 ----------------
UnityEngine.Material lit = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
UnityEngine.Material unlit = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
System.Func<string, UnityEngine.Sprite> Spr = p => { foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(p)) { var s = o as UnityEngine.Sprite; if (s != null) return s; } throw new System.Exception("no sprite " + p); };
System.Func<string, UnityEngine.Sprite> K = n => Spr("Assets/Images/Mapchip/仮/" + n + ".png");
System.Func<string, UnityEngine.Sprite> Chip = n => Spr("Assets/Images/Mapchip/" + n + ".png");
System.Func<string, UnityEngine.Object> A = path => { var o = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path); if (o == null) throw new System.Exception("no asset " + path); return o; };
System.Func<string, PropPreset> Pre = n => { var p = UnityEditor.AssetDatabase.LoadAssetAtPath<PropPreset>("Assets/Data/Map/小物/小物_" + n + ".asset"); if (p == null) throw new System.Exception("no preset " + n); return p; };
System.Func<string, SeData> Se = n => { foreach (var g in UnityEditor.AssetDatabase.FindAssets(n + " t:SeData")) { var p = UnityEditor.AssetDatabase.GUIDToAssetPath(g); if (System.IO.Path.GetFileNameWithoutExtension(p) == n) return UnityEditor.AssetDatabase.LoadAssetAtPath<SeData>(p); } throw new System.Exception("no se " + n); };
System.Func<string, FlagCondition> FC = f => new FlagCondition { flag = Flag(f), state = FlagCondition.State.On };
System.Func<string, FlagCondition> FCoff = f => new FlagCondition { flag = Flag(f), state = FlagCondition.State.Off };
System.Func<string, GameCondition> FlagOn = f => { var gc = new GameCondition(); gc.flags.Add(FC(f)); return gc; };
const string PlanDir = "Assets/Images/Mapchip/設計図/設計図_";
System.Func<string, PlanTile> PT = n => (PlanTile)A(PlanDir + n + ".asset");
System.Func<int, int, float> Hash = (x, y) => { double v = System.Math.Sin(x * 12.9898 + y * 78.233) * 43758.5453; return (float)(v - System.Math.Floor(v)); };

// ---------------- 外の設計図（海・白い浜・道） ----------------
{ var old = plan.transform.Find(PlanRoomTools.ContainerName); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject); }
plan.plan.ClearAllTiles(); plan.pilePlan.ClearAllTiles();
plan.placeKind = MapPlan.PlaceKind.Outside;
plan.wallStyle = (WallStyle)A("Assets/Data/Map/壁の素材_石.asset");
plan.edgeRims = MapPlan.EdgeSides.Left | MapPlan.EdgeSides.Right | MapPlan.EdgeSides.Up;
plan.erodePileEdge = true;
plan.pileColor = new UnityEngine.Color(0.95f, 0.96f, 1.0f, 1f);   // 道に積もった雪
var pSea = PT("海"); var pGround = PT("外の地面"); var pPath = PT("道"); var pPile = PT("積もる物"); var pFrag = PT("壁のかけら");
// 海岸線（ゆるい入り江。小舟は真ん中の入り江に着く）
int[] coast = new int[MW];
for (int x = 0; x < MW; x++) coast[x] = x <= 3 ? 7 : x <= 8 ? 6 : x <= 15 ? 5 : x <= 19 ? 6 : 7;
const int Top = 29;   // 浜の一番奥（この上に塔の正面）
for (int x = 0; x < MW; x++) for (int y = 0; y <= Top; y++) plan.plan.SetTile(new UnityEngine.Vector3Int(x, y, 0), y < coast[x] ? pSea : pGround);
// 道は作らない（12-04 撮影：石の道は白い浜の上で暗い四角に見えた）。浜には足あとだけ
// 砂に半分埋もれた古い壁のかけら（何もない浜の目印）
foreach (var f in new[]{ new[]{ 2, 3, 24 }, new[]{ 19, 21, 21 }, new[]{ 20, 20, 11 } }) for (int x = f[0]; x <= f[1]; x++) plan.plan.SetTile(new UnityEngine.Vector3Int(x, f[2], 0), pFrag);
Log.Append("plan painted\n");

// ---------------- シーンの演出の既定（白い浜・細かい雪・曇った白い空。色はそのまま） ----------------
{ var so = new UnityEditor.SerializedObject(built.presentation);
  so.FindProperty("mood").objectReferenceValue = A("Assets/Resources/Presentation/Mood/Mood_P5_喪失.asset");          // 彩度はそのまま・周辺の暗さと粒子だけ
  so.FindProperty("lightPreset").objectReferenceValue = A("Assets/Resources/Presentation/Light/Light_昼.asset");   // 色味は下の「場所の色味」（曇りの白い光）で決める
  so.FindProperty("weather").objectReferenceValue = A("Assets/Resources/Presentation/Weather/Weather_雪.asset");
  so.FindProperty("sky").objectReferenceValue = A("Assets/Resources/Presentation/Sky/Sky_白い空間.asset");
  so.FindProperty("skyView").enumValueIndex = (int)SkyViewMode.LookUp;
  so.FindProperty("towerWall").boolValue = false;
  so.ApplyModifiedPropertiesWithoutUndo(); }
// BGM はなし（波と風だけの静けさ。仮）
if (built.bgm != null) { var so = new UnityEditor.SerializedObject(built.bgm); so.FindProperty("defaultClip").objectReferenceValue = null; so.FindProperty("effectProfile").objectReferenceValue = null; so.ApplyModifiedPropertiesWithoutUndo(); }

// ---------------- 出現位置（波打ち際の少し上）・直接再生の位置 ----------------
var spawnPos = new UnityEngine.Vector3(12.0f, 8.6f, 0f);
built.spawn.position = spawnPos;
foreach (var n in new[]{ "Spawner/PlayerPartySpawner/NoahSpaenPoint", "Spawner/PlayerPartySpawner/SigleSpawnPoint" }) { var g = UnityEngine.GameObject.Find(n); if (g != null) g.transform.position = spawnPos; }

// ---------------- 入れ物 ----------------
var objs = NewGO(room.transform, "物", UnityEngine.Vector3.zero).transform;
var evRoot = NewGO(room.transform, "イベント（場面）", UnityEngine.Vector3.zero).transform;
System.Func<string, float, float, UnityEngine.Transform, UnityEngine.GameObject> GO = (n, x, y, parent) => NewGO(parent ?? objs, n, new UnityEngine.Vector3(x, y, 0f));
System.Func<UnityEngine.GameObject, UnityEngine.Sprite, int, UnityEngine.Material, UnityEngine.SpriteRenderer> SR = (g, s, order, mat) => { var r = g.AddComponent<UnityEngine.SpriteRenderer>(); r.sprite = s; r.sortingOrder = order; r.sharedMaterial = mat ?? lit; return r; };
System.Func<UnityEngine.GameObject, UnityEngine.Color, float, float, UnityEngine.Rendering.Universal.Light2D> PointLight = (g, col, intensity, radius) => {
  var l = g.AddComponent<UnityEngine.Rendering.Universal.Light2D>(); l.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point; l.color = col; l.intensity = intensity; l.pointLightOuterRadius = radius; l.pointLightInnerRadius = radius * 0.1f; l.falloffIntensity = 0.6f; return l; };
System.Func<string, float, float, UnityEngine.Transform, UnityEngine.GameObject> Put = (n, x, y, parent) => PropPlacer.Place(Pre(n), new UnityEngine.Vector2(x, y), false, false, parent ?? objs);

// ---------------- 塔の正面（浜の一番奥。扉は塔の真ん中の下） ----------------
var tower = GO("塔の正面（仮の絵。霧の中へ続く）", 12.0f, Top + 0.6f, null); SR(tower, K("kari_pro_tower"), 99, lit);
var towerTop = GO("塔のてっぺん（霧の上。小さな窓が灯っている）", 12.0f, 59.5f, null); SR(towerTop, K("kari_pro_tower_top"), 99, lit);
{ var g = GO("てっぺんの窓の灯り", 12.0f, 63.4f, towerTop.transform); PointLight(g, new UnityEngine.Color(1f, 0.8f, 0.5f), 1.2f, 3.2f); g.AddComponent<LightFlicker>(); }
{ var g = GO("塔の扉のすき間の灯り（かすか）", 12.0f, Top + 1.2f, null); PointLight(g, new UnityEngine.Color(1f, 0.78f, 0.5f), 0.45f, 2.6f); g.AddComponent<LightFlicker>(); }

// ---------------- 小舟（E01 で海から浜へ着く）と、舟の上のノア（演出の間だけ。プレイヤーのノアの絵） ----------------
var boat = GO("小舟（E01 で浜へ着く）", 12.0f, 0.6f, null);
{ var hull = GO("舟の絵（波に揺れる）", 12.0f, 0.6f, boat.transform); SR(hull, K("kari_pro_boat"), 5, lit); var m = hull.AddComponent<LoopMotion>(); m.EditorSet(LoopMotion.Kind.Float, 0.9f, 0.05f, 0.4f, false); }   // 揺れは子に（親を動かすので）
UnityEngine.SpriteRenderer noahSrc;
{ var spawner = UnityEngine.Object.FindAnyObjectByType<PlayerPartySpawner>(); var np = (UnityEngine.GameObject)new UnityEditor.SerializedObject(spawner).FindProperty("noahPrefab").objectReferenceValue; noahSrc = np.GetComponentInChildren<UnityEngine.SpriteRenderer>(); }
var noahBoat = GO("ノア（舟の上。演出の間だけ）", 12.0f, 1.1f, boat.transform);
{ var r = SR(noahBoat, noahSrc.sprite, 6, noahSrc.sharedMaterial); r.sortingLayerID = noahSrc.sortingLayerID; noahBoat.transform.localScale = noahSrc.transform.lossyScale; }

// ---------------- 墓標の列（名前の代わりに譜の印。誰が来るでもない） ----------------
var tombs = new System.Collections.Generic.List<UnityEngine.Transform>();
var tombRoot = GO("墓標の列", 6f, 16f, null).transform;
for (int i = 0; i < 9; i++) {
  float x = 2.6f + i * 0.95f + (Hash(i, 3) - 0.5f) * 0.3f; float y = 13.2f + i * 0.55f + (Hash(3, i) - 0.5f) * 0.3f;
  var g = GO("墓標 " + (i + 1), x, y, tombRoot); var r = SR(g, K("kari_pro_tomb"), 100, lit); g.transform.rotation = UnityEngine.Quaternion.Euler(0, 0, (Hash(i, 7) - 0.5f) * 10f);
  var sh = g.AddComponent<DropShadow2D>(); tombs.Add(g.transform); }
// 3 つの墓標に、まだ消えていない小さな灯り（誰かが来ていた跡）
foreach (int i in new[]{ 1, 4, 7 }) { var t = tombs[i]; var g = GO("墓標の灯り " + (i + 1), t.position.x + 0.3f, t.position.y + 0.15f, tombRoot); PointLight(g, new UnityEngine.Color(1f, 0.74f, 0.42f), 0.75f, 2.0f); var fl = g.AddComponent<LightFlicker>(); }
// 行って帰った足あと（波打ち際 → 墓標 → 波打ち際。帰りは少し横を通る）
var fpRoot = GO("行って帰った足あと", 12f, 12f, null).transform;
{ var a = new UnityEngine.Vector2(16.5f, 7.6f); var b = new UnityEngine.Vector2(7.2f, 16.4f); int n = 14;
  for (int k = 0; k < 2; k++) for (int i = 0; i < n; i++) { float t = (i + 0.5f) / n; var p = k == 0 ? UnityEngine.Vector2.Lerp(a, b, t) : UnityEngine.Vector2.Lerp(b, a, t) + new UnityEngine.Vector2(0.55f, -0.35f);
    var dir = k == 0 ? (b - a) : (a - b); float ang = UnityEngine.Mathf.Atan2(dir.y, dir.x) * UnityEngine.Mathf.Rad2Deg - 90f;
    var g = GO("足あと " + (k == 0 ? "行き " : "帰り ") + (i + 1), p.x, p.y, fpRoot); var r = SR(g, K("kari_pro_footprint"), 3, lit); r.color = new UnityEngine.Color(1f, 1f, 1f, k == 0 ? 0.55f : 0.8f); g.transform.rotation = UnityEngine.Quaternion.Euler(0, 0, ang); } }

// ---------------- 砂に半分埋もれた歯車と管（異質な島。浜辺にあるはずのない物） ----------------
var alien = GO("砂に埋もれた歯車と管（この島の異質さ）", 18f, 14f, null).transform;
foreach (var p in new[]{ new object[]{ "大きな歯車（半分埋もれる）", 18.6f, 14.2f, "Haguruma.2", 2.4f, 18f }, new object[]{ "歯車（傾いて刺さる）", 16.4f, 18.8f, "Haguruma.1", 1.4f, -32f }, new object[]{ "小さな歯車", 5.2f, 9.4f, "Haguruma.3", 1.0f, 12f }, new object[]{ "歯車（波打ち際）", 20.6f, 8.2f, "Haguruma.1", 1.1f, 40f } }) {
  var g = GO((string)p[0], (float)p[1], (float)p[2], alien); var r = SR(g, Chip((string)p[3]), 3, lit); r.color = new UnityEngine.Color(0.86f, 0.84f, 0.82f); float s = (float)p[4]; g.transform.localScale = new UnityEngine.Vector3(s, s, 1f); g.transform.rotation = UnityEngine.Quaternion.Euler(0, 0, (float)p[5]); }
// 管（浜から突き出る。雪の中に、金属の口）
var pipeTile = (UnityEngine.Tilemaps.TileBase)A("Assets/Images/Mapchip/配管（つながる）.asset");
{ var old = plan.transform.Find("浜に突き出た管"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
  var g = new UnityEngine.GameObject("浜に突き出た管"); g.transform.SetParent(plan.transform, false); var tm = g.AddComponent<UnityEngine.Tilemaps.Tilemap>(); var tr = g.AddComponent<UnityEngine.Tilemaps.TilemapRenderer>(); tr.sharedMaterial = lit; tr.sortingOrder = 3; tm.color = new UnityEngine.Color(0.86f, 0.84f, 0.82f);
  foreach (var c in new[]{ new[]{ 15, 11 }, new[]{ 16, 11 }, new[]{ 17, 11 }, new[]{ 17, 12 }, new[]{ 4, 21 }, new[]{ 5, 21 }, new[]{ 5, 22 }, new[]{ 19, 25 }, new[]{ 20, 25 } }) tm.SetTile(new UnityEngine.Vector3Int(c[0], c[1], 0), pipeTile); }
Put("がれき", 20.4f, 18.2f, null); Put("がれき", 3.2f, 26.6f, null); Put("歯車（転がる）", 14.6f, 22.4f, null);

// ---------------- 光と空気（12-04 ユーザーの指示：光と粒子をふんだんに） ----------------
var airRoot = GO("光と空気", 12f, 14f, objs).transform;
System.Action<UnityEngine.GameObject> Under = g => g.transform.SetParent(airRoot, true);
// 海の上の霧と、沖の冷たい光（海が白く溶けていく）
// 海のもや（沖ほど白く溶ける。海の水色を和らげる）
{ var g = GO("海のもや（沖ほど白く）", MW / 2f, -0.5f, airRoot); var r = SR(g, K("kari_pro_mist"), 1, lit); r.color = new UnityEngine.Color(1f, 1f, 1f, 0.75f); g.transform.localScale = new UnityEngine.Vector3(MW + 2f, 8.0f, 1f); r.drawMode = UnityEngine.SpriteDrawMode.Simple; }
foreach (var fx in new[]{ 3f, 9f, 15f, 21f }) Under(MapAirMaker.CreateFog("海の霧 " + fx, new UnityEngine.Vector3(fx, 3.0f + (fx % 2f), 0f), 1.1f, 0.55f));
// 場所の色味：曇った白い光（浜全体。青一色にしない＝わずかに冷たいだけ）
{ var g = GO("場所の色味：曇った白い浜", 12f, 15f, objs); var b = g.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(MW, Top + 2);
  var t = g.AddComponent<AreaTone>(); SetProp(t, "color", new UnityEngine.Color(0.96f, 0.97f, 1.0f)); SetProp(t, "intensity", 1.0f); SetProp(t, "priority", 1); SetProp(t, "blendSeconds", 0.5f); }
Under(MapAirMaker.CreateFog("浜をはう霧（墓標の足元）", new UnityEngine.Vector3(6.5f, 15.5f, 0f), 0.8f, 0.22f));
Under(MapAirMaker.CreateFog("浜をはう霧（塔の前）", new UnityEngine.Vector3(12f, 26.5f, 0f), 0.9f, 0.25f));
Under(MapLookMenu.CreateLight("沖の冷たい光", new UnityEngine.Vector3(12f, 1.5f, 0f), new UnityEngine.Color(0.7f, 0.82f, 1f), 0.55f, 7.0f, false));
// 雲の切れ間から差す光（浜の真ん中・墓標の列）
Under(MapLightSpriteMaker.CreatePool("雲の切れ間の光（浜の真ん中）", new UnityEngine.Vector3(12.5f, 12.5f, 0f), new UnityEngine.Color(1f, 0.96f, 0.88f), 0.6f, 4.2f));
Under(MapLightSpriteMaker.CreatePool("雲の切れ間の光（墓標）", new UnityEngine.Vector3(6.2f, 16.2f, 0f), new UnityEngine.Color(0.95f, 0.95f, 1f), 0.5f, 3.4f));
// 光の中のちり（雪の中で光る細かい粒）
Under(MapAirMaker.CreateDust("切れ間の光の粒（浜）", new UnityEngine.Vector3(12.5f, 12.5f, 0f), new UnityEngine.Vector2(5f, 4f), new UnityEngine.Color(1f, 0.97f, 0.9f, 0.7f)));
Under(MapAirMaker.CreateDust("切れ間の光の粒（墓標）", new UnityEngine.Vector3(6.2f, 16.4f, 0f), new UnityEngine.Vector2(4f, 4f), new UnityEngine.Color(0.95f, 0.95f, 1f, 0.6f)));
Under(MapAirMaker.CreateDust("塔の扉の前の粒", new UnityEngine.Vector3(12f, 28f, 0f), new UnityEngine.Vector2(4f, 2.5f), new UnityEngine.Color(1f, 0.9f, 0.75f, 0.55f)));

// ---------------- 立ち止まると浮かぶ模様（N8。遠くの振動が、止まっている間だけ足元の砂に見える） ----------------
{ var g = GO("立ち止まると浮かぶ模様（浜のどこでも）", 12f, 18f, objs); var b = g.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(22f, 20f);
  var pat = GO("模様の絵", 12f, 18f, g.transform); var r = SR(pat, K("kari_pro_pattern"), 3, unlit); r.color = new UnityEngine.Color(0.85f, 0.92f, 1f, 1f); pat.transform.localScale = new UnityEngine.Vector3(1.2f, 0.8f, 1f);
  var sp = g.AddComponent<StillnessPattern>(); SetProp(sp, "area", b); SetProp(sp, "pattern", r); SetProp(sp, "seenFlag", Flag("Flag_Pro_PatternSeen")); SetProp(sp, "waitSeconds", 1.0f); SetProp(sp, "fullSeconds", 3.0f); SetProp(sp, "maxAlpha", 0.55f); }

// ---------------- 怪物（黒い影。目だけ白い。E04 まで隠す） ----------------
var enemyPrefab = UnityEngine.Resources.Load<UnityEngine.GameObject>("Enemies/Enemy_Base");
var enemyGo = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(enemyPrefab, scene);
enemyGo.name = "黒い怪物（波打ち際から追ってくる。攻撃では倒れない）";
enemyGo.transform.SetParent(room.transform, true); enemyGo.transform.position = new UnityEngine.Vector3(12.0f, 13.0f, 0f);
var enemy = enemyGo.GetComponent<Enemy>(); SetProp(enemy, "data", A("Assets/Data/Enemies/EnemyData_Stage1_1_DesertChaser.asset")); SetProp(enemy, "saveDefeat", false);
foreach (var r in enemyGo.GetComponentsInChildren<UnityEngine.SpriteRenderer>(true)) r.color = new UnityEngine.Color(0.1f, 0.1f, 0.14f, 1f);
{ var eyes = NewGO(enemyGo.transform, "目（白く光る）", enemyGo.transform.position + new UnityEngine.Vector3(0f, 0.55f, 0f)); var r = SR(eyes, K("kari_pro_eyes"), 101, unlit); PointLight(eyes, new UnityEngine.Color(0.85f, 0.9f, 1f), 0.5f, 1.4f); }
enemyGo.SetActive(false);

// =====================================================================
// 場面
// =====================================================================
System.Func<string, SceneMoment.Trigger, string, string, SceneMoment> Moment = (n, trig, doneFlag, memo) => {
  var g = NewGO(evRoot, n, UnityEngine.Vector3.zero); MakeSeq(g, true); var m = g.AddComponent<SceneMoment>();
  m.TriggerKind = trig; m.Once = true; m.AutoSave = true; m.Memo = memo; if (doneFlag != null) m.DoneFlag = Flag(doneFlag);
  SetProp(m, "saveId", "Pro_" + n.Split('（')[0].Replace(" ", "")); return m; };
System.Func<string, float, float, float, bool, string, CameraShotPoint> Pt = (n, x, y, zoom, outside, memo) => { var g = NewGO(evRoot, n, new UnityEngine.Vector3(x, y, 0f)); var p = g.AddComponent<CameraShotPoint>(); p.EditorSet(zoom, outside, memo); return p; };
System.Func<CameraShotPoint, float, float, CameraShotEventAction.Shot> Sh = (p, move, hold) => MapStagingMenu.Shot(p, move, hold, PresentationCurve.Smooth, 0f);
System.Action<UnityEngine.GameObject, UnityEngine.GameObject[], UnityEngine.GameObject[]> Show = (g, show, hide) => { var a = g.AddComponent<SetActiveEventAction>(); SetList(a, "show", show ?? new UnityEngine.GameObject[0]); SetList(a, "hide", hide ?? new UnityEngine.GameObject[0]); };
System.Action<UnityEngine.GameObject, string> SeA = (g, se) => { var a = g.AddComponent<SeEventAction>(); SetProp(a, "seOnEnter", Se(se)); SetProp(a, "playAtThisPosition", false); };
System.Action<UnityEngine.GameObject, float, float> Shake = (g, str, dur) => { var a = g.AddComponent<ShakeEventAction>(); SetProp(a, "strength", str); SetProp(a, "duration", dur); SetProp(a, "waitUntilDone", false); };
System.Action<UnityEngine.GameObject, int, float> Fade = (g, type, dur) => { var a = g.AddComponent<ScreenFadeEventAction>(); SetProp(a, "type", type); SetProp(a, "duration", dur); };
System.Action<UnityEngine.GameObject, bool> NoahVisible = (g, v) => { var a = g.AddComponent<CharacterVisibleEventAction>(); SetProp(a, "who", 0); SetProp(a, "visible", v); };
System.Action<UnityEngine.GameObject, int> Face = (g, dir) => { var a = g.AddComponent<FaceDirectionEventAction>(); SetProp(a, "who", 0); SetProp(a, "direction", dir); };
System.Action<UnityEngine.GameObject, int, float> Hearing = (g, kind, sec) => { var a = g.AddComponent<HearingEventAction>(); SetProp(a, "kind", kind); SetProp(a, "seconds", sec); };
var lineAddressee = Dlg("Scenario_Prologue", "PRO_01_Addressee");

// ---- 着くたびに：音が少しこもる（ノアの聞こえ方。シーンを読むと澄むので、着くたびにかけ直す） ----
{ var m = Moment("聞こえ方（着くたび。少しこもる）", SceneMoment.Trigger.Arrive, null, "ノアの耳には、世界の音がいつも少し遠い（N5）。シーンを読むと聞こえ方は澄むので、着くたびにかけ直す");
  m.Once = false; m.AutoSave = false; SetProp(m.Sequence, "lockPlayer", false);
  Hearing(m.gameObject, 1, 0.1f); }

// ---- E01 小舟で着く（手紙の 1 枚絵と宛名の字幕 → 霧の海 → 浜へ） ----
var ptSea = Pt("構図：霧の海と小舟", 12.0f, 4.6f, 1.05f, false, "霧の海を、小舟がゆっくり浜へ近づく。浜の奥に墓標の列がかすかに見える");
var ptShore = Pt("構図：白い浜（引き）", 11.0f, 13.0f, 0.75f, false, "雪の降る白い浜。墓標の列、足あと、埋もれた歯車。奥に塔の足元");
{ var m = Moment("E01 小舟で着く（着いたとき）", SceneMoment.Trigger.Arrive, "Flag_Pro_Landed", "E01：暗い中で手紙を開く（空の 7 小節の譜面・宛名だけ字幕）→ 霧の海 → 小舟が白い浜に着く。ノアは何も言わない");
  m.StartDark = true; m.Delay = 0.3f; m.Condition.flags.Add(FCoff("Flag_Pro_Landed")); var g = m.gameObject;
  NoahVisible(g, false);
  Hearing(g, 1, 0.1f);
  AddWait(g, 0.8f);
  SeA(g, "Se_page_turn");
  { var a = g.AddComponent<StillShowEventAction>(); SetProp(a, "sprite", K("kari_pro_letter")); SetProp(a, "fadeSeconds", 1.8f); SetProp(a, "closeMode", 2); SetProp(a, "holdCinemaBars", false); SetProp(a, "waitUntilDone", true); }
  AddWait(g, 1.2f);
  { var a = g.AddComponent<VoiceSubtitleEventAction>(); SetProp(a, "reach", 2); SetProp(a, "dialogueData", lineAddressee); SetProp(a, "advance", 1); SetProp(a, "seconds", 3.4f); }
  AddWait(g, 0.6f);
  { var a = g.AddComponent<StillCloseEventAction>(); SetProp(a, "seconds", 1.6f); SetProp(a, "waitUntilDone", true); }
  MapStagingMenu.Shots(g, false, 0f, Sh(ptSea, 0.1f, 0.2f));
  Fade(g, 1, 2.4f);
  AddWait(g, 1.0f);
  { var a = g.AddComponent<MoveObjectEventAction>(); SetProp(a, "targetKind", 0); SetProp(a, "target", boat.transform); SetProp(a, "type", 1); SetProp(a, "offset", new UnityEngine.Vector2(0f, 4.4f)); SetProp(a, "duration", 6.5f); SetProp(a, "ease", 2); SetProp(a, "waitUntilDone", false); }
  MapStagingMenu.Shots(g, false, 0f, Sh(ptSea, 0.1f, 1.2f), Sh(ptShore, 5.2f, 2.2f));
  // 舟の上のノアと入れ替える（短い暗転の中で）
  Fade(g, 0, 0.6f);
  Show(g, null, new[]{ noahBoat });
  NoahVisible(g, true);
  Face(g, 0);
  MapStagingMenu.Shots(g, true, 0.1f);
  Fade(g, 1, 1.2f);
  AddWait(g, 0.4f); }

// ---- E03 塔を見上げる（浜の奥へ来たとき） ----
var ptDoor = Pt("構図：塔の扉", 12.0f, 27.4f, 1.0f, false, "雪の積もった黒い塔の、閉じた大きな扉");
var ptTop = Pt("構図：塔のてっぺん（霧の上）", 12.0f, 61.0f, 0.72f, true, "霧を抜けた先に、てっぺんの小さな窓がひとつだけ灯っている。範囲の外まで映す");
{ var m = Moment("E03 塔を見上げる（浜の奥へ来たとき）", SceneMoment.Trigger.EnterArea, "Flag_Pro_LookedUp", "E03：塔の足元で見上げる。霧の上のてっぺんに、灯りがひとつ。遠くで鐘");
  m.Condition.flags.Add(FC("Flag_Pro_Landed")); m.Condition.flags.Add(FCoff("Flag_Pro_LookedUp")); var g = m.gameObject;
  g.transform.position = new UnityEngine.Vector3(12f, 23.0f, 0f); var b = g.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(22f, 1.4f);
  Face(g, 0);
  AddWait(g, 0.4f);
  MapStagingMenu.Shots(g, false, 0f, Sh(ptDoor, 1.8f, 0.8f), Sh(ptTop, 6.0f, 0.4f));
  SeA(g, "Se_bell_clocktower");
  AddWait(g, 2.6f);
  MapStagingMenu.Shots(g, true, 3.0f); }

// ---- E04 追跡（見上げたあと。ロードしてもここから） ----
var restartMark = GO("目印_やり直す位置（見上げた所）", 12.0f, 22.0f, evRoot);
var goal = GO("追跡のゴール（塔の扉）", 12.0f, 28.9f, evRoot); var gcol = goal.AddComponent<UnityEngine.BoxCollider2D>(); gcol.isTrigger = true; gcol.size = new UnityEngine.Vector2(3.0f, 2.2f);
var battleGo = GO("追跡（戦闘エリア。塔の扉まで逃げる）", 12.0f, 20.0f, evRoot);
{ var b = battleGo.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(0.1f, 0.1f); }
var battle = battleGo.AddComponent<BattleArea>();
SetProp(battle, "start", 1); SetList(battle, "enemies", new UnityEngine.Object[]{ enemy }); SetProp(battle, "holdUntilStart", true);
SetProp(battle, "win", 3); SetProp(battle, "goal", gcol); SetProp(battle, "lose", 1); SetProp(battle, "catchDistance", 0.9f); SetProp(battle, "loseResult", 0); SetProp(battle, "restartGrace", 2.0f); SetProp(battle, "restartPoint", restartMark.transform);
SetProp(battle, "objective", "塔の扉へ"); SetProp(battle, "startMessage", ""); SetProp(battle, "loseMessage", ""); SetProp(battle, "winMessage", "");
SetProp(battle, "endEnemies", 1); SetProp(battle, "once", false); SetProp(battle, "saveId", "Pro_ShoreChase");
var win = GO("勝ったとき（塔の扉に入る → Prologue_Dark）", 12.0f, 29.3f, battleGo.transform);
MakeSeq(win, true);
{ var a = win.AddComponent<SetFlagEventAction>(); a.AddFlagForEditor(Flag("Flag_Pro_Escaped"), true); }
SeA(win, "Se_door_force_open");
{ var a = win.AddComponent<SceneChangeEventAction>(); SetProp(a, "sceneName", "Prologue_Dark"); SetProp(a, "spawnPointId", "Prologue_Dark_Entrance"); }
SetProp(battle, "onWin", win.GetComponent<EventSequence>());
{ var m = Moment("E04 追跡（見上げたあと）", SceneMoment.Trigger.ConditionMet, null, "E04：地鳴り → 振り向くと波打ち際から黒い影（目だけ白い）→ 塔の扉まで逃げる。捕まったら見上げた所からやり直し。ロードしてもここから");
  m.Once = false; m.AutoSave = false; m.RunIfMetOnArrive = true; m.Delay = 0.3f;
  m.Condition.flags.Add(FC("Flag_Pro_LookedUp")); m.Condition.flags.Add(FCoff("Flag_Pro_Escaped")); var g = m.gameObject;
  SeA(g, "Se_rumble_long");
  Shake(g, 0.08f, 1.4f);
  AddWait(g, 1.0f);
  Face(g, 1);
  Show(g, new[]{ enemyGo }, null);
  { var a = g.AddComponent<EnemyCommandEventAction>(); SetList(a, "enemies", new UnityEngine.Object[]{ enemy }); SetProp(a, "command", 0); SetProp(a, "tintWhenStopped", false); }
  { var a = g.AddComponent<MoveObjectEventAction>(); SetProp(a, "targetKind", 0); SetProp(a, "target", enemyGo.transform); SetProp(a, "type", 0); SetProp(a, "offset", new UnityEngine.Vector2(0f, -5f)); SetProp(a, "duration", 1.4f); SetProp(a, "ease", 2); SetProp(a, "waitUntilDone", false); }
  { var a = g.AddComponent<CameraLookEventAction>(); SetProp(a, "target", enemyGo.transform); SetProp(a, "moveTime", 0.6f); SetProp(a, "holdTime", 0.8f); SetProp(a, "returnAfter", false); }
  SeA(g, "Se_monster_roar");
  { var a = g.AddComponent<CameraLookEventAction>(); SetProp(a, "target", restartMark.transform); SetProp(a, "moveTime", 0.4f); SetProp(a, "holdTime", 0f); SetProp(a, "returnAfter", true); }
  { var a = g.AddComponent<BattleControlEventAction>(); SetProp(a, "battle", battle); SetProp(a, "command", 0); } }

// ---------------- 設計図から作り直す → 白い浜の色 → 保存 ----------------
Log.Append("map plan: ").Append(MapPlanBuilder.BuildAll(plan, false)).Append("\n");
plan.baseLayer.color = new UnityEngine.Color(0.93f, 0.94f, 0.98f, 1f);   // 白い浜（砂を白く。海も少し白く霞む）
UnityEditor.EditorUtility.SetDirty(plan.baseLayer);
// 墓標・大きな歯車の足元は歩けない
var walk = plan.walkArea;
System.Action<string, float, float, float, float> Block = (n, cx, cy, w, h) => { var g = NewGO(walk.transform, n, new UnityEngine.Vector3(cx, cy, 0f)); var b = g.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(w, h); g.AddComponent<WalkAreaExclude>(); };
foreach (var t in tombs) Block("墓標の足元 " + t.name, t.position.x, t.position.y + 0.15f, 0.6f, 0.3f);
Block("大きな歯車の足元", 18.6f, 14.2f, 2.6f, 1.2f);

UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
Log.Append("saved=").Append(UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene)).Append("\n");
// Build Settings に入れる（序章の 2 シーン）
{ var list = new System.Collections.Generic.List<UnityEditor.EditorBuildSettingsScene>(UnityEditor.EditorBuildSettings.scenes); if (!list.Exists(s => s.path == ScenePath)) { list.Add(new UnityEditor.EditorBuildSettingsScene(ScenePath, true)); UnityEditor.EditorBuildSettings.scenes = list.ToArray(); UnityEditor.AssetDatabase.SaveAssets(); Log.Append("added to build settings\n"); } }
foreach (var c in RoomChecks.Check(room.GetComponent<Room>())) if (c.level != RoomChecks.Level.Ok) Log.Append("check ").Append(c.level).Append(": ").Append(c.text).Append("\n");
return Log.ToString();
