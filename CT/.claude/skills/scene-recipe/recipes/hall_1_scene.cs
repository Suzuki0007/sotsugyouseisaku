// 広間（Stage1_Hall・E06／E12）：マップチップで部屋・出口 6 つ・鳴らない大きな楽器（歯車・管・3 つの穴）を組み、見上げる・直る（×3）・全部直る の場面と、仮の「直したことにする」台・試しの状態を置く。何度流しても同じ。保存する
// 先に hall_0_assets（仮の絵・フラグ）・scenes_kari_assets（音楽生物の仮の絵）・mapchip_sound_depth（仮の歌）
// @helpers
const string ScenePath = "Assets/Scenes/Stage1_Hall.unity";
const string Id = "Stage1_Hall";
const int MW = 24, MH = 50;   // 12-04：上は高い奥の壁と天井の闇（見上げる構図で映す）まで
var built = MapchipSceneBuilder.Create(ScenePath, Id, "広間", MW, MH);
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
System.Func<string, MoodPreset> Mood = n => (MoodPreset)A("Assets/Resources/Presentation/Mood/" + n + ".asset");
System.Func<string, LightPreset> LightP = n => (LightPreset)A("Assets/Resources/Presentation/Light/" + n + ".asset");
System.Func<string, RipplePreset> Ripple = n => (RipplePreset)A("Assets/Resources/Presentation/Ripple/" + n + ".asset");
System.Func<string, GameCondition> FlagOn = f => { var gc = new GameCondition(); gc.flags.Add(new FlagCondition { flag = Flag(f), state = FlagCondition.State.On }); return gc; };
System.Func<string, FlagCondition> FC = f => new FlagCondition { flag = Flag(f), state = FlagCondition.State.On };
System.Func<string, FlagCondition> FCoff = f => new FlagCondition { flag = Flag(f), state = FlagCondition.State.Off };
var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
System.Action<UnityEngine.Object, string, object> SetF = (o, f, v) => { o.GetType().GetField(f, BF).SetValue(o, v); UnityEditor.EditorUtility.SetDirty(o); };

// ---------------- 部屋の形（設計図を塗り直す） ----------------
{ var old = plan.transform.Find(PlanRoomTools.ContainerName); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject); }
plan.plan.ClearAllTiles(); plan.pilePlan.ClearAllTiles();
var hall = PlanRoomTools.AddRoom(plan, "広間", PlanRoom.Kind.Room, new UnityEngine.Vector2Int(4, 7), new UnityEngine.Vector2Int(16, 14), false);   // x4〜19・y7〜20（見せ場なので画面より大きい。奥の真ん中は吹き抜け）
var corridor = PlanRoomTools.AddNextTo(hall, PlanRoom.Side.South, "南の通路（扉 A から）", PlanRoom.Kind.Corridor, new UnityEngine.Vector2Int(4, 2), false);   // x11〜12・y3〜6
// 出口：行き先はまだつながない（南だけ序章の闇から入ってくる）。入っても何も起きないように「調べる・入る」を止める
System.Func<PlanRoom, PlanRoom.Side, string, int, int, string, ExitLink> Exit = (r, side, exitId, offset, width, label) => {
  var link = PlanRoomTools.CreateExit(r, side, exitId, "", "", false);
  var d = r.Doors[link.DoorIndex]; d.offset = offset; d.width = width; r.Doors[link.DoorIndex] = d;
  link.gameObject.name = "出口：" + label;
  return link; };
// 12-04：南だけ序章の闇（Prologue_Dark の北の扉 A）とつなぐ（下で「調べる・入る」を止める対象から外す）
ExitLink exS;
{ exS = PlanRoomTools.CreateExit(corridor, PlanRoom.Side.South, "South", "Prologue_Dark", "Prologue_Dark_North", false);
  var d = corridor.Doors[exS.DoorIndex]; d.offset = -1; d.width = 2; corridor.Doors[exS.DoorIndex] = d; exS.gameObject.name = "出口：南（扉 A → 序章の闇）"; }
var exW  = Exit(hall, PlanRoom.Side.West, "West", 4, 2, "西（書斎へ。まだつながっていない）");
var exE  = Exit(hall, PlanRoom.Side.East, "East", 4, 2, "東（水の部屋へ。まだつながっていない）");
var exNL = Exit(hall, PlanRoom.Side.North, "NorthLeft", 2, 2, "北の左（止まった歌の部屋へ。まだつながっていない）");
var exNR = Exit(hall, PlanRoom.Side.North, "Back", 12, 2, "北の右・奥の扉（調律の扉へ。閉じている）");
var exSW = Exit(hall, PlanRoom.Side.West, "Child", 1, 1, "南西の低い扉（子ども部屋へ。まだつながっていない）");
PlanRoomTools.Repaint(plan, false);
// 吹き抜け（奥の真ん中 x9〜15・y16〜20。床がなく、下の階の闇へ落ちている。巨大な楽器がここから生える）
{ var hole = (PlanTile)A("Assets/Images/Mapchip/設計図/設計図_穴.asset"); for (int x = 9; x <= 15; x++) for (int y = 16; y <= 20; y++) plan.plan.SetTile(new UnityEngine.Vector3Int(x, y, 0), hole); }
foreach (var l in new[]{ exW, exE, exNL, exNR, exSW }) { var it = l.GetComponent<ItemInteraction>(); if (it != null) it.enabled = false; }
Log.Append("rooms painted\n");

// ---------------- シーンの演出の既定 ----------------
// 12-04 ユーザーの指示：画面全体を白黒っぽくしない（マップの美しさが出ない）。色はそのままで、周辺の暗さと粒子・光で儚さを出す。
// 色が抜けているのは楽器だけ（ColorRestoreTarget）。全部直ると光がやわらかく（夜明けの色調＝少しにじむ光）
{ var so = new UnityEditor.SerializedObject(built.presentation);
  so.FindProperty("mood").objectReferenceValue = Mood("Mood_P5_喪失");          // 彩度はそのまま・周辺の暗さと粒子だけ
  so.FindProperty("lightPreset").objectReferenceValue = LightP("Light_塔の中の暗がり");
  so.FindProperty("weather").objectReferenceValue = A("Assets/Resources/Presentation/Weather/Weather_光の粒.asset");
  so.FindProperty("restoredMood").objectReferenceValue = Mood("Mood_P6_夜明け");
  so.FindProperty("restoredLight").objectReferenceValue = LightP("Light_塔の中の暗がり");
  so.ApplyModifiedPropertiesWithoutUndo(); }

// ---------------- 出現位置（南の通路の中）・直接再生の位置 ----------------
var spawnPos = new UnityEngine.Vector3(12.0f, 5.4f, 0f);
built.spawn.position = spawnPos;
foreach (var n in new[]{ "Spawner/PlayerPartySpawner/NoahSpaenPoint", "Spawner/PlayerPartySpawner/SigleSpawnPoint" }) { var g = UnityEngine.GameObject.Find(n); if (g != null) g.transform.position = spawnPos; }

// ---------------- 入れ物 ----------------
var objs = NewGO(room.transform, "物", UnityEngine.Vector3.zero).transform;
var evRoot = NewGO(room.transform, "イベント（場面）", UnityEngine.Vector3.zero).transform;
var reRoot = NewGO(room.transform, "見た目の切り替え（フラグ）", UnityEngine.Vector3.zero).transform;
System.Func<string, float, float, UnityEngine.Transform, UnityEngine.GameObject> GO = (n, x, y, parent) => NewGO(parent ?? objs, n, new UnityEngine.Vector3(x, y, 0f));
System.Func<UnityEngine.GameObject, UnityEngine.Sprite, int, UnityEngine.Material, UnityEngine.SpriteRenderer> SR = (g, s, order, mat) => { var r = g.AddComponent<UnityEngine.SpriteRenderer>(); r.sprite = s; r.sortingOrder = order; r.sharedMaterial = mat ?? lit; return r; };
System.Func<UnityEngine.GameObject, UnityEngine.Color, float, float, UnityEngine.Rendering.Universal.Light2D> PointLight = (g, col, intensity, radius) => {
  var l = g.AddComponent<UnityEngine.Rendering.Universal.Light2D>(); l.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point; l.color = col; l.intensity = intensity; l.pointLightOuterRadius = radius; l.pointLightInnerRadius = radius * 0.1f; l.falloffIntensity = 0.6f; return l; };
System.Func<string, float, float, UnityEngine.Transform, UnityEngine.GameObject> Put = (n, x, y, parent) => PropPlacer.Place(Pre(n), new UnityEngine.Vector2(x, y), false, false, parent ?? objs);
System.Action<string, GameCondition, UnityEngine.GameObject[], UnityEngine.GameObject[]> React = (n, cond, show, hide) => {
  var g = NewGO(reRoot, n, UnityEngine.Vector3.zero); var r = g.AddComponent<GimmickReaction>();
  SetF(r, "condition", cond); SetF(r, "latch", false);
  SetF(r, "showWhenMet", new System.Collections.Generic.List<UnityEngine.GameObject>(show ?? new UnityEngine.GameObject[0]));
  SetF(r, "hideWhenMet", new System.Collections.Generic.List<UnityEngine.GameObject>(hide ?? new UnityEngine.GameObject[0])); SetF(r, "saveId", ""); };
System.Func<string[], GameCondition> All = fs => { var gc = new GameCondition(); foreach (var f in fs) gc.flags.Add(FC(f)); return gc; };

// =====================================================================
// 鳴らない大きな楽器（北の真ん中。中心 x12.5）
// =====================================================================
const float CX = 12.5f;
const float BaseY = 13.0f;   // 楽器の手前（柵）＝前後の境目。足元はここより下だけ
var inst = GO("鳴らない大きな楽器（塔の心臓）", CX, BaseY, null);
// 手前の部品は 1 つの Sorting Group（並び順 100＝キャラと同じ。前後は位置 y＝柵で決まる）
var front = GO("楽器の手前（胴・歯車・穴・柵）", CX, BaseY, inst.transform);
{ var sg = front.AddComponent<UnityEngine.Rendering.SortingGroup>(); sg.sortingOrder = 100; }
// 手前の操作台（吹き抜けの縁に立つ。3 つの穴がある。上の端は吹き抜けに少しかかる）
var core = GO("手前の操作台（全部直ると色が戻る）", CX, BaseY, front.transform);
{ var g = GO("胴（仮の絵）", CX, 13.6f, core.transform); SR(g, K("kari_hall_housing"), 0, lit); }
var consoleGears = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var p in new[]{ new object[]{ "左の歯車", 9.9f, 15.2f, "Haguruma.1", 1.6f }, new object[]{ "右の歯車", 15.1f, 15.2f, "Haguruma.1", 1.6f }, new object[]{ "左上の小さな歯車", 10.6f, 16.3f, "Haguruma.3", 1.0f }, new object[]{ "右上の小さな歯車", 14.4f, 16.3f, "Haguruma.3", 1.0f } }) {
  var g = GO((string)p[0] + "（1 つ直すと回る）", (float)p[1], (float)p[2], core.transform); SR(g, Chip((string)p[3]), 2, lit); float s = (float)p[4]; g.transform.localScale = new UnityEngine.Vector3(s, s, 1f); consoleGears.Add(g); }
// 柵（Saku.1 を横に）
for (int x = 9; x <= 15; x++) { var g = GO("柵 " + x, x + 0.5f, 13.05f, core.transform); SR(g, Chip("Saku.1"), 6, lit); }

// 吹き抜けから生える巨大な楽器（12-04 ユーザーの指示「縦にも巨大に。吹き抜けの下から天井付近へ」）
// 12-04 2 回目「もっと縦に長く」：22 → 32 マス（y14.6〜46.6）。高くした奥の壁の前を上り、天井の闇の手前で消える
// 下 7 マス＝並び順 99（操作台・キャラより奥。吹き抜けの闇から生える）／上 25 マス＝並び順 112（奥の壁の縁 110・111 より手前＝壁の前に立っている）
// 12-04 3 回目「直すたびに、楽器の部品や歯車が動き出す・光が灯る・色が戻る（下だけでなく楽器全体で）」：
// 楽器を 4 つの段に分け、直した数で下から順に目覚める（どの部屋から直しても同じ）。段ごとのフラグ Flag_Hall_Stage1〜3 は下の場面「楽器が目覚める」が立てる
//   段 1（1 つ直す）：下の色・大きな歯車・操作台の歯車・下の灯り・吹き抜けの蒸気
//   段 2（2 つ）：中の色・中の歯車・中の灯り・壁を上る管に光・管の口の蒸気
//   段 3（3 つ）：上の色・上の歯車・上の灯り・上の管の口の蒸気
//   鳴る（E12）：てっぺんの色・てっぺんの歯車・てっぺんの光・楽器の管を光が駆け上がる
var giantRoot = GO("巨大な楽器（吹き抜けの下から天井へ。直すたびに下の段から目覚める）", CX, 14.6f, inst.transform);
string[] stageFlag = { null, "Flag_Hall_Stage1", "Flag_Hall_Stage2", "Flag_Hall_Stage3", "Flag_Hall_Sung" };
System.Action<UnityEngine.GameObject, string, float> Restore = (g, flag, sec) => { var cr = g.AddComponent<ColorRestoreTarget>(); SetF(cr, "source", ColorRestoreTarget.Source.Condition); SetF(cr, "conditions", new System.Collections.Generic.List<GameCondition>{ FlagOn(flag) }); SetF(cr, "seconds", sec); };
System.Action<UnityEngine.GameObject, float, string> Turn = (g, speed, flag) => { var m = g.AddComponent<LoopMotion>(); m.EditorSet(LoopMotion.Kind.Rotate, speed, 1f, 2.5f, false); m.EditorConditions.Add(FlagOn(flag)); };
{ var g = GO("段 1 下（吹き抜けの闇から）", CX, 14.6f, giantRoot.transform); SR(g, K("kari_hall_giant_low"), 99, lit); Restore(g, stageFlag[1], 3.0f); }
{ var g = GO("段 2 中", CX, 21.6f, giantRoot.transform); SR(g, K("kari_hall_giant_mid"), 112, lit); Restore(g, stageFlag[2], 3.0f); }
{ var g = GO("段 3 上", CX, 31.6f, giantRoot.transform); SR(g, K("kari_hall_giant_upper"), 112, lit); Restore(g, stageFlag[3], 3.0f); }
{ var g = GO("てっぺん（天井の闇へ。鳴ると色が戻る）", CX, 39.6f, giantRoot.transform); SR(g, K("kari_hall_giant_top"), 112, lit); Restore(g, stageFlag[4], 4.0f); }
// 巨大な楽器の歯車（輪の座の上。その段が目覚めると色が戻って回り出す）。輪の高さは hall_0_assets の輪（px 520・1000・1480・1840）と合わせる
var ringGears = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var p in new[]{ new object[]{ "大きな歯車（段 1）", 22.72f, 2.4f, "Haguruma.2", 1, -14f }, new object[]{ "中の歯車（段 2）", 30.23f, 1.9f, "Haguruma.1", 2, 22f }, new object[]{ "上の歯車（段 3）", 37.73f, 1.5f, "Haguruma.1", 3, -30f }, new object[]{ "てっぺん近くの歯車（鳴ると）", 43.35f, 1.0f, "Haguruma.1", 4, 45f } }) {
  var g = GO((string)p[0], CX, (float)p[1], giantRoot.transform); SR(g, Chip((string)p[3]), 113, lit); float s = (float)p[2]; g.transform.localScale = new UnityEngine.Vector3(s, s, 1f);
  int st = (int)p[4]; Restore(g, stageFlag[st], 2.5f); Turn(g, (float)p[5], stageFlag[st]); ringGears.Add(g); }
var bigGear = ringGears[0];
// 段ごとの灯り（楽器の両脇の小さなランプ。その段が目覚めると灯る）・蒸気（管の口・吹き抜けの縁）
var stageRoot = GO("楽器が目覚める段（灯り・蒸気）", CX, 14.6f, inst.transform);
var stageLamps = new System.Collections.Generic.List<UnityEngine.GameObject>[5];
foreach (var s in new[]{ new object[]{ 1, new float[]{ 18.8f, 23.6f } }, new object[]{ 2, new float[]{ 26.4f, 29.2f } }, new object[]{ 3, new float[]{ 33.4f, 36.6f } } }) {
  int st = (int)s[0]; stageLamps[st] = new System.Collections.Generic.List<UnityEngine.GameObject>();
  foreach (float y in (float[])s[1]) foreach (int sgn in new[]{ -1, 1 }) {
    float half = UnityEngine.Mathf.Lerp(120f, 58f, (y - 14.6f) / 32f) / 64f;   // 楽器の幅（hall_0_assets の Half と同じ式）
    var lamp = GO("段 " + st + " の灯り", CX + sgn * (half + 0.15f), y, stageRoot.transform); var r = SR(lamp, K("kari_hall_top_light"), 115, unlit); lamp.transform.localScale = new UnityEngine.Vector3(0.45f, 0.45f, 1f);
    PointLight(lamp, new UnityEngine.Color(1f, 0.8f, 0.5f), 0.9f, 2.2f); var f = lamp.AddComponent<LightFlicker>(); SetF(f, "strength", 0.1f); SetF(f, "speed", 0.6f);
    lamp.SetActive(false); stageLamps[st].Add(lamp); } }
// 蒸気（段が目覚めている間だけ、ときどき噴く）
System.Action<string, float, float, int> Steam = (n, x, y, st) => { var g = PropPlacer.CreateSteam(n, new UnityEngine.Vector2(x, y)); g.transform.SetParent(stageRoot.transform, true); var sv = g.GetComponent<SteamVent>(); SetF(sv, "conditions", new System.Collections.Generic.List<GameCondition>{ FlagOn(stageFlag[st]) }); SetF(sv, "interval", 4.5f); SetF(sv, "burst", 8); };
Steam("段 1 の蒸気（吹き抜けの左の縁）", 9.3f, 16.4f, 1); Steam("段 1 の蒸気（吹き抜けの右の縁）", 15.7f, 16.4f, 1);
Steam("段 2 の蒸気（外側の管の口・左）", CX - 2.94f, 27.4f, 2); Steam("段 2 の蒸気（外側の管の口・右）", CX + 2.94f, 27.4f, 2);
Steam("段 3 の蒸気（管の口・左）", CX - 2.44f, 32.7f, 3); Steam("段 3 の蒸気（管の口・右）", CX + 2.44f, 32.7f, 3);
Steam("段 3 の蒸気（内側の管の口・左）", CX - 1.94f, 38.0f, 3); Steam("段 3 の蒸気（内側の管の口・右）", CX + 1.94f, 38.0f, 3);
// 管（巨大な楽器の正面を上る 3 本。全部直ると下から上へ光が走る）
var pipeTile = (UnityEngine.Tilemaps.TileBase)A("Assets/Images/Mapchip/配管（つながる）.asset");
System.Func<string, int, UnityEngine.Transform, UnityEngine.Tilemaps.Tilemap> PipeMap = (n, order, parent) => {
  var g = new UnityEngine.GameObject(n); g.transform.SetParent(plan.transform, false);
  var tm = g.AddComponent<UnityEngine.Tilemaps.Tilemap>(); var r = g.AddComponent<UnityEngine.Tilemaps.TilemapRenderer>(); r.sharedMaterial = lit; r.sortingOrder = order; return tm; };
foreach (var n in new[]{ "楽器の管（縦に 4 本。壁を越えて闇へ）", "楽器の管（巨大な楽器を上る 3 本）", "床の管 1（左の穴 → 北の左の扉）", "床の管 2（真ん中の穴 → 西の扉）", "床の管 3（右の穴 → 東の扉）" }) { var old = plan.transform.Find(n); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject); }
var organ = PipeMap("楽器の管（巨大な楽器を上る 3 本）", 113, null);   // 吹き抜けの上（キャラは届かない）だけに置く
for (int x = 10; x <= 14; x++) organ.SetTile(new UnityEngine.Vector3Int(x, 17, 0), pipeTile);
foreach (var c in new[]{ new[]{10, 36}, new[]{12, 21}, new[]{14, 36} }) for (int y = 18; y <= c[1]; y++) organ.SetTile(new UnityEngine.Vector3Int(c[0], y, 0), pipeTile);
// てっぺんの光（全部直ると見える。天井の闇の中）
var topLight = GO("てっぺんの小さな光（全部直ると灯る）", CX, 45.0f, inst.transform);
{ SR(topLight, K("kari_hall_top_light"), 115, unlit); PointLight(topLight, new UnityEngine.Color(1f, 0.85f, 0.6f), 1.1f, 3.0f); topLight.AddComponent<LightFlicker>(); }
topLight.SetActive(false);
var organFlow = organ.gameObject.AddComponent<PipeFlow>();
{ var st = GO("管を伝う光の始まり（下の真ん中）", CX, 17.5f, inst.transform); SetF(organFlow, "startPoint", st.transform); SetF(organFlow, "conditions", new System.Collections.Generic.List<GameCondition>{ FlagOn("Flag_Hall_Sung") }); SetF(organFlow, "interval", 5.0f); SetF(organFlow, "speed", 5.0f); SetF(organFlow, "length", 2.2f); }
Restore(organ.gameObject, "Flag_Hall_Sung", 4.0f);
// 操作台の歯車は 1 つ直すと回り出す
for (int i = 0; i < consoleGears.Count; i++) Turn(consoleGears[i], (i % 2 == 0 ? 40f : -40f) * (i < 2 ? 1f : 0.5f), stageFlag[1]);

// ---- 光と空気（12-04 ユーザーの指示「ライティングや光の粒子をふんだんに。美しさ・儚さ」）----
var airRoot = GO("光と空気", CX, 14f, objs).transform;
System.Action<UnityEngine.GameObject> Under = g => g.transform.SetParent(airRoot, true);
// 吹き抜けの底からの青い光（下の階の闇の中で、楽器の根元をほのかに照らす）
Under(MapLookMenu.CreateLight("吹き抜けの底の青い光", new UnityEngine.Vector3(CX, 17.2f, 0f), new UnityEngine.Color(0.5f, 0.75f, 1f), 0.45f, 3.2f, true));
// 楽器の胴を横から照らす暖かい光（ランタンの側。冷たい青との対比で形を見せる）
Under(MapLookMenu.CreateLight("楽器を照らす暖かい光（左）", new UnityEngine.Vector3(8.6f, 19.5f, 0f), new UnityEngine.Color(1f, 0.78f, 0.5f), 0.8f, 5.0f, true));
Under(MapLookMenu.CreateLight("楽器を照らす暖かい光（右）", new UnityEngine.Vector3(16.4f, 22.5f, 0f), new UnityEngine.Color(1f, 0.8f, 0.55f), 0.6f, 4.5f, true));
// 天井の裂け目から差す光の筋（楽器の上半分に、斜めの窓の光）
Under(MapLightSpriteMaker.CreateWindow("天井から差す光（左上）", new UnityEngine.Vector3(10.2f, 26.5f, 0f), new UnityEngine.Color(0.85f, 0.9f, 1f), 0.75f, 2.4f));
Under(MapLightSpriteMaker.CreateWindow("天井から差す光（右）", new UnityEngine.Vector3(15.4f, 30.5f, 0f), new UnityEngine.Color(0.8f, 0.88f, 1f), 0.55f, 1.8f));
// 高い奥の壁の窓から差す光（高さを感じさせる。上ほど細く・冷たく）
Under(MapLightSpriteMaker.CreateWindow("高い窓から差す光（左）", new UnityEngine.Vector3(7.0f, 35.5f, 0f), new UnityEngine.Color(0.78f, 0.86f, 1f), 0.5f, 1.6f));
Under(MapLightSpriteMaker.CreateWindow("高い窓から差す光（右）", new UnityEngine.Vector3(17.6f, 39.0f, 0f), new UnityEngine.Color(0.75f, 0.84f, 1f), 0.4f, 1.3f));
Under(MapAirMaker.CreateDust("高い所の光のちり", new UnityEngine.Vector3(CX, 36.5f, 0f), new UnityEngine.Vector2(9f, 8f), new UnityEngine.Color(0.85f, 0.92f, 1f, 0.5f)));
// 操作台の前の光だまり（シグルが手を当てる所）
Under(MapLightSpriteMaker.CreatePool("操作台の前の光だまり", new UnityEngine.Vector3(CX, 12.0f, 0f), new UnityEngine.Color(0.95f, 0.88f, 0.75f), 0.8f, 3.2f));
// 光の中のちり（吹き抜け・光の筋・光だまり）と、吹き抜けからわき上がる霧
Under(MapAirMaker.CreateDust("吹き抜けのちり", new UnityEngine.Vector3(CX, 19.5f, 0f), new UnityEngine.Vector2(7f, 6f), new UnityEngine.Color(0.8f, 0.9f, 1f, 0.7f)));
Under(MapAirMaker.CreateDust("天井の光のちり", new UnityEngine.Vector3(11.5f, 27.5f, 0f), new UnityEngine.Vector2(5f, 6f), new UnityEngine.Color(1f, 0.95f, 0.85f, 0.6f)));
Under(MapAirMaker.CreateDust("光だまりのちり", new UnityEngine.Vector3(CX, 11.6f, 0f), new UnityEngine.Vector2(4f, 3f), new UnityEngine.Color(1f, 0.92f, 0.78f, 0.55f)));
// ---- 窓から差し込む光（12-04 ユーザーの指示「窓から光が差し込んでいる感じ」）----
// 高い奥の壁に縦長の窓 2 つ（外の淡い光）。窓から斜めに光の筋が床へ落ち（並び順 105＝キャラより手前のもや。入ると光の中に立つ）、
// 床に窓の形の光（型抜きの明かり）と光だまり、筋の中にちり。色は少し暖かい白（部屋の冷たい青との対比）
var winRoot = GO("窓から差し込む光", CX, 25f, objs).transform;
var beamCol = new UnityEngine.Color(1f, 0.94f, 0.8f);
foreach (var w in new[]{ new float[]{ 7.6f, 32.4f, 6.2f, 16.6f, 0.30f }, new float[]{ 17.0f, 29.6f, 17.8f, 15.4f, 0.26f } }) {
  float wx = w[0], wy = w[1], fx = w[2], fy = w[3], alpha = w[4];
  var win = GO("高い窓", wx, wy, winRoot); SR(win, K("kari_hall_window"), 6, unlit);
  { var g = GO("窓のまわりの明かり", wx, wy + 1.3f, win.transform); PointLight(g, new UnityEngine.Color(0.85f, 0.9f, 1f), 0.7f, 2.4f); }
  // 光の筋：窓の下の端（wy＋0.3）から床（fx, fy）へ
  var top = new UnityEngine.Vector2(wx, wy + 0.3f); var d = new UnityEngine.Vector2(fx, fy) - top; float len = d.magnitude;
  var beam = GO("光の筋（窓 → 床）", top.x, top.y, win.transform); var br = SR(beam, K("kari_hall_beam"), 105, unlit);
  br.color = new UnityEngine.Color(beamCol.r, beamCol.g, beamCol.b, alpha);
  beam.transform.rotation = UnityEngine.Quaternion.Euler(0f, 0f, UnityEngine.Mathf.Atan2(d.x, -d.y) * UnityEngine.Mathf.Rad2Deg);
  beam.transform.localScale = new UnityEngine.Vector3(1f, len / 8f, 1f);
  // 床に落ちた窓の形の光と、やわらかい光だまり
  var floorWin = MapLightSpriteMaker.CreateWindow("床に落ちた窓の光", new UnityEngine.Vector3(fx, fy, 0f), beamCol, 1.1f, 1.5f); floorWin.transform.SetParent(win.transform, true);
  var pool = MapLightSpriteMaker.CreatePool("窓の光だまり", new UnityEngine.Vector3(fx, fy + 0.2f, 0f), beamCol, 0.55f, 2.6f); pool.transform.SetParent(win.transform, true);
  { var f = floorWin.AddComponent<LightFlicker>(); SetF(f, "strength", 0.12f); SetF(f, "speed", 0.15f); SetF(f, "radiusStrength", 0f); }   // 雲が流れるような、ごくゆっくりの明るさのゆらぎ
  // 筋の中のちり（光の中でだけ見える）
  var dust = MapAirMaker.CreateDust("光の筋のちり", new UnityEngine.Vector3((top.x + fx) * 0.5f, (top.y + fy) * 0.5f - 2f, 0f), new UnityEngine.Vector2(2.2f, len * 0.6f), new UnityEngine.Color(1f, 0.96f, 0.86f, 0.75f)); dust.transform.SetParent(win.transform, true); }
Under(MapAirMaker.CreateFog("吹き抜けの霧", new UnityEngine.Vector3(CX, 17.2f, 0f), 1.0f, 0.35f));
Under(MapAirMaker.CreateFog("床をはう霧（左）", new UnityEngine.Vector3(6.5f, 9.0f, 0f), 0.7f, 0.18f));
Under(MapAirMaker.CreateFog("床をはう霧（右）", new UnityEngine.Vector3(17.5f, 10.0f, 0f), 0.7f, 0.18f));

// ---------------- 3 つの穴（左＝止まった歌・真ん中＝書斎・右＝水） ----------------
var sockets = new[]{
  new object[]{ 1, "左の穴（止まった歌の部屋）", 10.5f, "Flag_Hall_Fixed1", "Flag_Hall_Lit1", "床の管 1（左の穴 → 北の左の扉）", "Se_kari_song_1", new int[][]{ new[]{10,13}, new[]{10,12}, new[]{9,12}, new[]{8,12}, new[]{7,12}, new[]{7,13}, new[]{7,14}, new[]{7,15}, new[]{7,16}, new[]{7,17}, new[]{7,18}, new[]{7,19}, new[]{7,20} }, new UnityEngine.Vector2(7.5f, 20.5f) },
  new object[]{ 2, "真ん中の穴（書斎）", 12.5f, "Flag_Hall_Fixed2", "Flag_Hall_Lit2", "床の管 2（真ん中の穴 → 西の扉）", "Se_kari_song_2", new int[][]{ new[]{12,13}, new[]{12,12}, new[]{12,11}, new[]{11,11}, new[]{10,11}, new[]{9,11}, new[]{8,11}, new[]{7,11}, new[]{6,11}, new[]{5,11}, new[]{4,11} }, new UnityEngine.Vector2(4.5f, 11.5f) },
  new object[]{ 3, "右の穴（水の部屋）", 14.5f, "Flag_Hall_Fixed3", "Flag_Hall_Lit3", "床の管 3（右の穴 → 東の扉）", "Se_kari_song_3", new int[][]{ new[]{14,13}, new[]{14,12}, new[]{15,12}, new[]{16,12}, new[]{17,12}, new[]{18,12}, new[]{19,12} }, new UnityEngine.Vector2(19.5f, 12.5f) } };
var socketGroups = new UnityEngine.GameObject[4]; var socketFlows = new PipeFlow[4]; var socketDots = new UnityEngine.Transform[4];
foreach (var s in sockets) {
  int n = (int)s[0]; float sx = (float)s[2]; string litFlag = (string)s[4];
  var grp = GO((string)s[1], sx, BaseY, front.transform); socketGroups[n] = grp;
  var dark = GO("穴（暗い）", sx, 14.05f, grp.transform); SR(dark, K("kari_hall_socket_dark"), 4, null);
  var on = GO("穴（灯った）", sx, 14.05f, grp.transform); SR(on, K("kari_hall_socket_lit"), 5, unlit);
  { var lg = GO("穴の光", sx, 14.1f, on.transform); PointLight(lg, new UnityEngine.Color(1f, 0.82f, 0.55f), 0.8f, 1.8f); }
  on.SetActive(false); socketDots[n] = dark.transform;
  // 穴のそばの小さな歯車 2 つ（灯ると回る）
  for (int k = 0; k < 2; k++) { var g = GO("小さな歯車 " + (k + 1), sx + (k == 0 ? -0.62f : 0.62f), 14.55f, grp.transform); SR(g, Chip("Haguruma.3"), 3, null); g.transform.localScale = new UnityEngine.Vector3(0.6f, 0.6f, 1f);
    var m = g.AddComponent<LoopMotion>(); m.EditorSet(LoopMotion.Kind.Rotate, k == 0 ? 70f : -70f, 1f, 1.2f, false); m.EditorConditions.Add(FlagOn(litFlag)); }
  // 床の管（扉 → 穴。灯ると、ときどき光が走る）
  var tm = PipeMap((string)s[5], 2, null);
  foreach (var c in (int[][])s[7]) tm.SetTile(new UnityEngine.Vector3Int(c[0], c[1], 0), pipeTile);
  var flow = tm.gameObject.AddComponent<PipeFlow>(); socketFlows[n] = flow;
  { var v = (UnityEngine.Vector2)s[8]; var st = GO("床の管 " + n + " の光の始まり（扉の前）", v.x, v.y, inst.transform);
    SetF(flow, "startPoint", st.transform); SetF(flow, "conditions", new System.Collections.Generic.List<GameCondition>{ FlagOn(litFlag) }); SetF(flow, "interval", 6.0f); SetF(flow, "speed", 7.0f); }
  // 色が戻る：穴の組と床の管は、その穴が灯ったら
  foreach (var target in new UnityEngine.GameObject[]{ grp, tm.gameObject }) { var cr = target.AddComponent<ColorRestoreTarget>(); SetF(cr, "source", ColorRestoreTarget.Source.Condition); SetF(cr, "conditions", new System.Collections.Generic.List<GameCondition>{ FlagOn(litFlag) }); SetF(cr, "seconds", 2.5f); }
  // 歌（灯ったら、その場で歌う）
  { var lg = GO("歌の光（脈打つ）", sx, 14.6f, grp.transform); var l = PointLight(lg, new UnityEngine.Color(1f, 0.8f, 0.5f), 0f, 2.0f);
    var song = grp.AddComponent<WorldSong>(); song.EditorSet((SeData)A("Assets/SE/仮/" + (string)s[6] + ".asset"), WorldSong.Source.Condition, 0f, 10f, 0f, l); song.EditorConditions.Add(FlagOn(litFlag)); }
  React((string)s[1] + "：灯った", FlagOn(litFlag), new[]{ on }, null);
}
// 操作台の胴と歯車は、どれか 1 つ直して楽器の下の段が目覚めたら色が戻る（穴の組は上で穴ごとに戻る）
Restore(core, stageFlag[1], 3.0f);
// 段ごとの灯り：その段が目覚めたら灯っている（ロードしても）
for (int st = 1; st <= 3; st++) React("楽器の段 " + st + " の灯り：目覚めたら", FlagOn(stageFlag[st]), stageLamps[st].ToArray(), null);
React("てっぺんの光：楽器が鳴ったら", FlagOn("Flag_Hall_Sung"), new[]{ topLight }, null);

// 柵の両端のランプ・管のそばのバルブ（飾り）
Put("ランタン（置く）", 8.4f, 12.75f, null); Put("ランタン（置く）", 16.6f, 12.75f, null);
Put("バルブの持ち手", 7.5f, 19.2f, null); Put("バルブの持ち手", 5.0f, 11.6f, null); Put("バルブの持ち手", 18.8f, 12.6f, null);
// 部屋の隅：本棚・がれき・倒れた椅子（使われなくなった広間）
Put("本棚", 5.2f, 18.6f, null); Put("がれき", 5.6f, 8.2f, null); Put("がれき", 18.2f, 16.6f, null); Put("倒れた椅子", 17.8f, 8.6f, null); Put("歯車（転がる）", 9.2f, 8.6f, null);
// 吹き抜けの縁のランタン（暖かい光。冷たい青との対比）
Put("ランタン（置く）", 8.4f, 16.4f, null); Put("ランタン（置く）", 16.6f, 16.4f, null);

// ---------------- 奥の扉（閉じた調律の扉。全部直ると開く） ----------------
// 12-04 ユーザーの指示「直し終わると壁が動き出し道が開く・音色で塔の仕掛けが作動・開いた道が光で照らされる」：
// 奥の扉は、奥の壁に組み込まれた門（左右 2 枚・1×5 マス）。E12 で楽器が鳴ると左右の壁の中へ滑って開き、奥に上の階へ上る明るい石段が現れる。
// 開いた所から暖かい光が広間へあふれ（光の筋）、楽器の前から門まで床に光の道が順に灯る
var doorClosed = GO("奥の門（閉じている）", 17.0f, 21.0f, objs);
var leafL = GO("門の左の扉", 16.5f, 21.0f, doorClosed.transform); SR(leafL, K("kari_hall_gate_leaf"), 7, lit);
var leafR = GO("門の右の扉", 17.5f, 21.0f, doorClosed.transform); { var r = SR(leafR, K("kari_hall_gate_leaf"), 7, lit); r.flipX = true; }
var doorOpen = GO("奥の門（開いている。扉は左右の壁の中）", 17.0f, 21.0f, objs);
{ var l = GO("門の左の扉（開いた）", 15.6f, 21.0f, doorOpen.transform); SR(l, K("kari_hall_gate_leaf"), 7, lit); var r2 = GO("門の右の扉（開いた）", 18.4f, 21.0f, doorOpen.transform); var r = SR(r2, K("kari_hall_gate_leaf"), 7, lit); r.flipX = true; }
var passage = GO("開いた先の道（上の階へ上る石段・明るい）", 17.0f, 21.0f, objs); SR(passage, K("kari_hall_passage"), 6, unlit);
{ var g = GO("石段の上からの光", 17.0f, 24.5f, passage.transform); PointLight(g, new UnityEngine.Color(1f, 0.86f, 0.62f), 1.4f, 4.5f); var f = g.AddComponent<LightFlicker>(); SetF(f, "strength", 0.08f); SetF(f, "speed", 0.4f); }
// 門からあふれる光の筋（門の上の端 → 広間の床）と、床に落ちる光
var gateBeam = GO("門からあふれる光", 17.0f, 24.6f, objs);
{ var top = new UnityEngine.Vector2(17.0f, 24.6f); var d = new UnityEngine.Vector2(16.2f, 15.6f) - top; float len = d.magnitude;
  var br = SR(gateBeam, K("kari_hall_beam"), 105, unlit); br.color = new UnityEngine.Color(1f, 0.9f, 0.7f, 0.42f);
  gateBeam.transform.rotation = UnityEngine.Quaternion.Euler(0f, 0f, UnityEngine.Mathf.Atan2(d.x, -d.y) * UnityEngine.Mathf.Rad2Deg); gateBeam.transform.localScale = new UnityEngine.Vector3(1.6f, len / 8f, 1f);
  var pool = MapLightSpriteMaker.CreatePool("門の前の光だまり", new UnityEngine.Vector3(16.6f, 17.6f, 0f), new UnityEngine.Color(1f, 0.86f, 0.62f), 1.0f, 3.4f); pool.transform.SetParent(gateBeam.transform, true);
  var dust = MapAirMaker.CreateDust("門の光のちり", new UnityEngine.Vector3(16.8f, 19.5f, 0f), new UnityEngine.Vector2(2.6f, 5f), new UnityEngine.Color(1f, 0.94f, 0.8f, 0.8f)); dust.transform.SetParent(gateBeam.transform, true); }
// 床の光の道（楽器の前 → 門。E12 で手前から順に灯る）
var lightPath = GO("床の光の道（楽器の前 → 門）", 17.0f, 15.0f, objs);
var pathDots = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var v in new[]{ new UnityEngine.Vector2(13.6f, 11.9f), new UnityEngine.Vector2(15.0f, 12.3f), new UnityEngine.Vector2(16.2f, 13.2f), new UnityEngine.Vector2(16.8f, 14.6f), new UnityEngine.Vector2(17.0f, 16.1f), new UnityEngine.Vector2(17.0f, 17.6f), new UnityEngine.Vector2(17.0f, 19.1f) }) {
  var p = MapLightSpriteMaker.CreatePool("光の道", new UnityEngine.Vector3(v.x, v.y, 0f), new UnityEngine.Color(1f, 0.88f, 0.66f), 0.9f, 1.1f); p.transform.SetParent(lightPath.transform, true); pathDots.Add(p); }
var gateShow = new UnityEngine.GameObject[]{ doorOpen, passage, gateBeam, lightPath };
foreach (var g in gateShow) g.SetActive(false);
var doorBlock = GO("奥の門の前（歩けない。開くまで）", 17.0f, 21.4f, null);
React("奥の門：全部直ったら開いている（光の道・あふれる光）", FlagOn("Flag_Hall_AllDone"), gateShow, new[]{ doorClosed, doorBlock });

// ---------------- 場所の色味（少しだけ冷たい。色は残す＝青一色にしない） ----------------
{ var g = GO("場所の色味：広間", 12f, 13.5f, objs); var b = g.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(16f, 14f);
  var t = g.AddComponent<AreaTone>(); SetProp(t, "color", new UnityEngine.Color(0.94f, 0.91f, 0.94f)); SetProp(t, "intensity", 0.55f); SetProp(t, "priority", 1); SetProp(t, "blendSeconds", 0.8f); }
// 楽器の前の、かすかな明かり（壊れていても、上から少し光が落ちる）
{ var g = GO("楽器を照らす上からの光", CX, 15.0f, objs); PointLight(g, new UnityEngine.Color(0.82f, 0.86f, 1f), 0.8f, 5.6f); }

// ---------------- シグル（NPC。プレイヤーのシグルの絵） ----------------
UnityEngine.SpriteRenderer sigleSrc;
{ var spawner = UnityEngine.Object.FindAnyObjectByType<PlayerPartySpawner>(); var sp = (UnityEngine.GameObject)new UnityEditor.SerializedObject(spawner).FindProperty("siglePrefab").objectReferenceValue; sigleSrc = sp.GetComponentInChildren<UnityEngine.SpriteRenderer>(); }
System.Func<string, float, float, UnityEngine.GameObject> SigleNpc = (n, x, y) => { var g = GO(n, x, y, null); var r = SR(g, sigleSrc.sprite, 99, sigleSrc.sharedMaterial); r.sortingLayerID = sigleSrc.sortingLayerID; g.transform.localScale = sigleSrc.transform.lossyScale; return g; };
var sigleTouch = SigleNpc("シグル（楽器に手を当てる。着く前）", 12.5f, 12.35f);
var sigleWait = SigleNpc("シグル（奥の扉の前で待つ）", 17.0f, 19.6f);
React("シグル：楽器に手を当てている（見上げる前）", All(new[]{ "Flag_Hall_Arrived" }), null, new[]{ sigleTouch });
sigleWait.SetActive(false);
{ var gc = new GameCondition(); gc.flags.Add(FC("Flag_Hall_Arrived")); gc.flags.Add(FCoff("Flag_Hall_AllDone")); React("シグル：奥の扉の前で待つ（見上げたあと〜全部直るまで）", gc, new[]{ sigleWait }, null); }

// ---------------- 集まってくる音楽生物（全部直ったあと） ----------------
var creatures = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var p in new[]{ new object[]{ 9.6f, 11.4f, -3.0f, 0f }, new object[]{ 15.4f, 11.6f, 3.2f, 0f }, new object[]{ 11.2f, 10.2f, 0f, -4.5f } }) {
  var g = GO("集まった音楽生物（仮）", (float)p[0], (float)p[1], objs); SR(g, K("kari_creature_fixed"), 98, lit); g.transform.localScale = new UnityEngine.Vector3(0.7f, 0.7f, 1f); g.SetActive(false);
  var f = g.AddComponent<LoopMotion>(); f.EditorSet(LoopMotion.Kind.Float, 1.2f, 0.06f, 0.5f, false); creatures.Add(g); }
React("音楽生物：全部直ったら集まっている", FlagOn("Flag_Hall_AllDone"), creatures.ToArray(), null);

// =====================================================================
// 場面
// =====================================================================
System.Func<string, SceneMoment.Trigger, GameCondition, string, string, SceneMoment> Moment = (n, trig, cond, doneFlag, memo) => {
  var g = NewGO(evRoot, n, UnityEngine.Vector3.zero); MakeSeq(g, true); var m = g.AddComponent<SceneMoment>();
  m.TriggerKind = trig; m.Once = true; m.AutoSave = true; m.Memo = memo; if (doneFlag != null) m.DoneFlag = Flag(doneFlag);
  foreach (var f in cond.flags) m.Condition.flags.Add(f); SetProp(m, "saveId", "Hall_" + n.Split('（')[0]); return m; };
System.Func<string, float, float, float, bool, string, CameraShotPoint> Pt = (n, x, y, zoom, outside, memo) => { var g = NewGO(evRoot, n, new UnityEngine.Vector3(x, y, 0f)); var p = g.AddComponent<CameraShotPoint>(); p.EditorSet(zoom, outside, memo); return p; };
System.Func<CameraShotPoint, float, float, CameraShotEventAction.Shot> Sh = (p, move, hold) => MapStagingMenu.Shot(p, move, hold, PresentationCurve.Smooth, 0f);
System.Action<UnityEngine.GameObject, UnityEngine.GameObject[], UnityEngine.GameObject[]> Show = (g, show, hide) => { var a = g.AddComponent<SetActiveEventAction>(); SetList(a, "show", show ?? new UnityEngine.GameObject[0]); SetList(a, "hide", hide ?? new UnityEngine.GameObject[0]); };
System.Action<UnityEngine.GameObject, string> SetFlagA = (g, f) => { var a = g.AddComponent<SetFlagEventAction>(); a.AddFlagForEditor(Flag(f), true); };
System.Action<UnityEngine.GameObject, string> Se = (g, se) => { var a = g.AddComponent<SeEventAction>(); SetProp(a, "seOnEnter", A("Assets/SE/仮/" + se + ".asset")); };
System.Action<UnityEngine.GameObject, UnityEngine.Transform, int, UnityEngine.Vector2, float, bool> Move = (g, target, type, offset, sec, wait) => {
  var a = g.AddComponent<MoveObjectEventAction>(); SetProp(a, "targetKind", 0); SetProp(a, "target", target); SetProp(a, "type", type); SetProp(a, "offset", offset); SetProp(a, "duration", sec); SetProp(a, "ease", 2); SetProp(a, "waitUntilDone", wait); };
System.Action<UnityEngine.GameObject, float, float> Shake = (g, str, dur) => { var a = g.AddComponent<ShakeEventAction>(); SetProp(a, "strength", str); SetProp(a, "duration", dur); SetProp(a, "waitUntilDone", false); };
System.Action<UnityEngine.GameObject, string, UnityEngine.Transform> Rip = (g, preset, at) => { var a = g.AddComponent<RippleEventAction>(); SetProp(a, "preset", Ripple(preset)); SetProp(a, "center", 0); SetProp(a, "target", at); };
System.Action<UnityEngine.GameObject, PipeFlow, int, bool> Flow = (g, f, count, wait) => { var a = g.AddComponent<PipeFlowEventAction>(); SetProp(a, "flow", f); SetProp(a, "count", count); SetProp(a, "waitUntilDone", wait); };

// ---- E06 見上げる（着いたとき・1 回だけ） ----
var ptBase = Pt("構図：楽器の足元", CX, 13.6f, 1.15f, false, "柵の前のシグルと、暗い 3 つの穴");
var ptUp = Pt("構図：見上げる（巨大な楽器のてっぺんの闇）", CX, 38.0f, 0.72f, true, "吹き抜けの闇から生えた楽器が、高い奥の壁の前を上り、天井の闇へ消えていく。範囲の外まで映す");
var ptWide = Pt("構図：引き（広間全体と 3 つの扉・管）", 12.0f, 15.0f, 0.6f, true, "吹き抜けの楽器・手前の操作台の 3 つの穴から 3 つの扉へ伸びる管・奥の扉");
{ var m = Moment("E06 見上げる（着いたとき）", SceneMoment.Trigger.Arrive, All(new string[0]), "Flag_Hall_Arrived", "E06：広間。鳴らない大きな楽器を見上げる。3 つの暗い穴から、3 つの扉へ管が伸びている。シグルが楽器に手を当て、何も言わず奥の扉の前へ");
  m.Condition.flags.Add(FCoff("Flag_Hall_Arrived")); m.Delay = 0.4f; var g = m.gameObject;
  { var a = g.AddComponent<FaceDirectionEventAction>(); SetProp(a, "who", 0); SetProp(a, "direction", 0); }   // ノアは上を向く
  AddWait(g, 0.6f);
  MapStagingMenu.Shots(g, false, 0f, Sh(ptBase, 2.2f, 1.0f), Sh(ptUp, 4.2f, 1.8f), Sh(ptWide, 3.0f, 1.2f));
  // シグルは手を離し、奥の扉の前へ（カメラは引いたまま）
  Move(g, sigleTouch.transform, 1, new UnityEngine.Vector2(4.5f, 0f), 2.0f, true);
  Move(g, sigleTouch.transform, 1, new UnityEngine.Vector2(0f, 7.25f), 2.8f, true);
  // 入れ替えは流れでしない（ロードの Restore で「待つシグル」が出たままになる）。同じ位置に着くので、終わって Arrived が立つと見た目の切り替え（GimmickReaction）が入れ替える
  AddWait(g, 0.6f);
  MapStagingMenu.Shots(g, true, 2.0f); }

// ---- E07〜E09 の結果：穴が 1 つ灯る（×3。直して戻ってきたとき／その場で直したとき） ----
var ptSocket = new CameraShotPoint[4]; var ptDoor = new CameraShotPoint[4];
foreach (var s in sockets) {
  int n = (int)s[0]; float sx = (float)s[2]; var v = (UnityEngine.Vector2)s[8];
  ptDoor[n] = Pt("構図：管の始まり（" + n + "）", v.x, v.y - 0.5f, 1.0f, false, "直した部屋の扉の前。ここから光が走る");
  ptSocket[n] = Pt("構図：穴（" + n + "）", sx, 14.0f, 1.25f, false, "灯る穴と回り出す歯車");
  var gc = new GameCondition(); gc.flags.Add(FC("Flag_Hall_Arrived")); gc.flags.Add(FC((string)s[3]));
  var m = Moment("穴が灯る " + n + "（" + (string)s[1] + "）", SceneMoment.Trigger.ConditionMet, gc, null, "E07〜E09 の結果：直した部屋の扉から楽器の穴へ、管を光が走り、穴が灯って歯車が回り、その部屋の歌が一節鳴る");
  m.RunIfMetOnArrive = true; m.Delay = 0.5f; var g = m.gameObject;
  MapStagingMenu.Shots(g, false, 0f, Sh(ptDoor[n], 1.4f, 0.3f));
  Flow(g, socketFlows[n], 1, false);
  MapStagingMenu.Shots(g, false, 0f, Sh(ptSocket[n], 1.6f, 0.1f));
  Se(g, "Se_kari_snap");
  SetFlagA(g, (string)s[4]);
  Rip(g, "Ripple_色が戻る", socketDots[n]);
  Shake(g, 0.03f, 0.5f);
  AddWait(g, 2.6f);   // 歌が一節鳴るのを聞く
  MapStagingMenu.Shots(g, true, 1.6f); }

// ---- 楽器が目覚める（穴が灯るたび。直した数で下の段から：1 つ＝下・2 つ＝中・3 つ＝上）----
// どの順で直しても同じになるよう、灯った穴の組み合わせごとに 1 つずつ場面を置く（同じ段の場面は、先に流れた 1 つだけ。段のフラグが立つとほかは流れない）。
// 穴が灯る場面が終わってから流れる（場面は、ほかの流れが終わるまで待つ）
var ptStage = new CameraShotPoint[4];
ptStage[1] = Pt("構図：楽器の下の段が目覚める", CX, 19.6f, 0.9f, false, "大きな歯車が回り出し、下の色が戻り、両脇の灯りと吹き抜けの蒸気");
ptStage[2] = Pt("構図：楽器の中の段が目覚める", CX, 28.4f, 0.82f, true, "中の歯車・中の灯り・管の口の蒸気・壁の管を上る光");
ptStage[3] = Pt("構図：楽器の上の段が目覚める", CX, 35.6f, 0.78f, true, "上の歯車・上の灯り。上は天井の闇（てっぺんはまだ暗い）");
string[] litF = { null, "Flag_Hall_Lit1", "Flag_Hall_Lit2", "Flag_Hall_Lit3" };
foreach (var combo in new[]{ new[]{ 1 }, new[]{ 2 }, new[]{ 3 }, new[]{ 1, 2 }, new[]{ 1, 3 }, new[]{ 2, 3 }, new[]{ 1, 2, 3 } }) {
  int st = combo.Length; string key = string.Join("", System.Array.ConvertAll(combo, c => c.ToString()));
  var gc = new GameCondition(); gc.flags.Add(FC("Flag_Hall_Arrived")); foreach (int c in combo) gc.flags.Add(FC(litF[c]));
  gc.flags.Add(FCoff(stageFlag[st])); if (st > 1) gc.flags.Add(FC(stageFlag[st - 1]));
  var m = Moment("楽器が目覚める" + key + "（段 " + st + "・灯った穴 " + string.Join("・", System.Array.ConvertAll(combo, c => c.ToString())) + "）", SceneMoment.Trigger.ConditionMet, gc, null,
    "直した数で楽器が下の段から目覚める（段 " + st + "）：カメラがその段へ上がる → 揺れ → 歯車が回り出し・色が戻り・灯りが灯り・蒸気が噴く");
  m.RunIfMetOnArrive = true; m.Delay = 0.4f; var g = m.gameObject;
  MapStagingMenu.Shots(g, false, 0f, Sh(ptStage[st], 2.0f, 0.2f));
  Shake(g, 0.03f + 0.01f * st, 1.0f);
  Se(g, "Se_kari_snap");
  SetFlagA(g, stageFlag[st]);   // 色が戻る・歯車が回る・灯り・蒸気・（段 2）壁の管の光
  Rip(g, "Ripple_光が灯る", ringGears[st - 1].transform);
  AddWait(g, 2.6f);
  MapStagingMenu.Shots(g, true, 1.8f); }

// ---- E12 全部直る：楽器が初めて一節鳴る ----
var ptCore = Pt("構図：楽器全体", CX, 17.0f, 0.85f, false, "灯った 3 つの穴と、吹き抜けの楽器の止まった大きな歯車");
var ptTop = Pt("構図：てっぺんの小さな光", CX, 42.5f, 0.72f, true, "管を駆け上がった光の先に、小さな光。範囲の外まで映す");
var ptGather = Pt("構図：集まる音楽生物と、奥の扉", 13.6f, 14.6f, 0.7f, true, "楽器を囲む音楽生物と、奥の扉を開けて先へ行くシグル");
var ptGate = Pt("構図：奥の門が開く", 17.0f, 22.0f, 0.85f, true, "音色で門が左右の壁へ滑って開き、奥の石段の光があふれる");
var ptPath = Pt("構図：床の光の道（楽器の前 → 門）", 15.4f, 16.2f, 0.75f, true, "楽器の前から開いた門まで、床に光の道が順に灯る");
{ var gc = All(new[]{ "Flag_Hall_Arrived", "Flag_Hall_Lit1", "Flag_Hall_Lit2", "Flag_Hall_Lit3", "Flag_Hall_Stage3" });   // 上の段が目覚めたあと
  var m = Moment("E12 全部直る（楽器が一節鳴る）", SceneMoment.Trigger.ConditionMet, gc, "Flag_Hall_AllDone", "E12：3 つの穴が灯る → 一瞬の無音 → 光が管を下から上へ駆け上がり、楽器が初めて一節鳴る（直した 3 体の歌がそろう）→ てっぺんの小さな光 → 音楽生物が集まる → シグルが奥の扉を開けて先へ。合流のフラグはまだ立てない");
  m.RunIfMetOnArrive = true; m.Delay = 0.8f; var g = m.gameObject;
  MapStagingMenu.Shots(g, false, 0f, Sh(ptCore, 1.8f, 0.6f));
  g.AddComponent<TimeFlowEventAction>().EditorSet(TimeFlowEventAction.Kind.Mute, 0.3f, 1f, true);
  AddWait(g, 1.4f);   // 静けさ
  SetFlagA(g, "Flag_Hall_Sung");   // 色が戻る・歯車が回る・てっぺんの光
  Flow(g, organFlow, 2, false);
  Se(g, "Se_kari_one_note");
  Shake(g, 0.06f, 1.6f);
  Rip(g, "Ripple_色が戻る", bigGear.transform);
  g.AddComponent<TimeFlowEventAction>().EditorSet(TimeFlowEventAction.Kind.Unmute, 2.5f, 1f, false);
  AddWait(g, 1.2f);
  MapStagingMenu.Shots(g, false, 0f, Sh(ptTop, 3.6f, 2.2f));
  // 集まってくる（3 つの扉の方から）
  MapStagingMenu.Shots(g, false, 0f, Sh(ptGather, 2.8f, 0.2f));
  Show(g, creatures.ToArray(), null);
  for (int i = 0; i < creatures.Count; i++) { var off = i == 0 ? new UnityEngine.Vector2(-3.5f, 0f) : i == 1 ? new UnityEngine.Vector2(3.5f, 0f) : new UnityEngine.Vector2(0f, -4.0f); Move(g, creatures[i].transform, 0, off, 2.6f, i == creatures.Count - 1); }
  AddWait(g, 1.0f);
  // 音色で塔の仕掛けが動き、奥の門が開く → 開いた道からあふれる光 → 床の光の道が手前から順に灯る
  MapStagingMenu.Shots(g, false, 0f, Sh(ptGate, 2.2f, 0.3f));
  Se(g, "Se_kari_one_note");
  Flow(g, organFlow, 1, false);
  Shake(g, 0.08f, 2.6f);
  Show(g, new[]{ passage }, null);   // 隙間の奥に石段の光
  Move(g, leafL.transform, 1, new UnityEngine.Vector2(-0.9f, 0f), 2.6f, false);
  Move(g, leafR.transform, 1, new UnityEngine.Vector2(0.9f, 0f), 2.6f, true);
  Show(g, new[]{ doorOpen }, new[]{ doorClosed, doorBlock });
  Se(g, "Se_kari_snap");
  Show(g, new[]{ gateBeam }, null);
  Rip(g, "Ripple_光が灯る", passage.transform);
  AddWait(g, 0.8f);
  MapStagingMenu.Shots(g, false, 0f, Sh(ptPath, 1.8f, 0.2f));
  Show(g, null, pathDots.ToArray());   // 一つずつ灯すため、いったん全部消してから道を出す（ロードの見た目は全部灯ったまま）
  Show(g, new[]{ lightPath }, null);
  foreach (var d in pathDots) { Show(g, new[]{ d }, null); AddWait(g, 0.25f); }
  AddWait(g, 1.0f);
  Move(g, sigleWait.transform, 1, new UnityEngine.Vector2(0f, 2.6f), 2.4f, true);
  Show(g, null, new[]{ sigleWait });
  AddWait(g, 0.8f);
  MapStagingMenu.Shots(g, true, 2.2f); }

// ---------------- 仮：「直したことにする」台（3 部屋がつながるまでの確かめ用。あとでまとめて消す） ----------------
var tmpRoot = GO("（仮）直したことにする台（部屋がつながったら消す）", 0f, 0f, null);
foreach (var p in new[]{ new object[]{ 1, "止まった歌の部屋", 8.0f }, new object[]{ 2, "書斎", 9.6f }, new object[]{ 3, "水の部屋", 15.4f } }) {
  int n = (int)p[0]; float x = (float)p[2];
  var g = Put("台座", x, 8.0f, tmpRoot.transform); g.name = "（仮）" + (string)p[1] + "を直したことにする";
  var seqGo = NewGO(g.transform, "流れ（フラグを立てる）", g.transform.position); MakeSeq(seqGo, false); var a = seqGo.AddComponent<SetFlagEventAction>(); a.AddFlagForEditor(Flag("Flag_Hall_Fixed" + n), true);
  var m = seqGo.AddComponent<SceneMoment>(); m.TriggerKind = SceneMoment.Trigger.Interact; m.Once = true; m.AutoSave = false; m.PromptText = "（仮）" + (string)p[1] + "を直したことにする";
  m.Condition.flags.Add(FCoff("Flag_Hall_Fixed" + n)); m.Condition.flags.Add(FC("Flag_Hall_Arrived")); SetProp(m, "saveId", "Hall_TmpFix" + n);
  var b = seqGo.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(1.2f, 1.0f); seqGo.transform.position = new UnityEngine.Vector3(x, 7.6f, 0f); }

// ---------------- 設計図から作り直す → 楽器の足元・奥の扉の前を歩けなくする → 保存 ----------------
Log.Append("map plan: ").Append(MapPlanBuilder.BuildAll(plan, false)).Append("\n");
// ---------------- 高い奥の壁と天井の闇（12-04 2 回目「天井付近まで」。3/4 の見下ろしで天井の高さを見せる） ----------------
// 設計図の奥の壁（面 3 段＋縁）の上に、壁の面を y45 まで積む（設計図を作り直しても消えない別の層）。上は天井の闇へ溶ける
{ var st = plan.wallStyle; int top = 0;
  for (int x = 4; x <= 19; x++) for (int y = 20; y <= 32; y++) { var c = new UnityEngine.Vector3Int(x, y, 0); if (plan.faceLayer.HasTile(c) || plan.rimLayerA.HasTile(c) || plan.rimLayerB.HasTile(c)) top = System.Math.Max(top, y); }
  const int WallTop = 45;
  foreach (var n in new[]{ "高い奥の壁（吹き抜けの上）", "高い奥の壁の縁", "奥の壁を上る管", "奥の壁を上る管（左）", "奥の壁を上る管（右）" }) { var old = plan.transform.Find(n); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject); }
  var face = PipeMap("高い奥の壁（吹き抜けの上）", 4, null); face.color = st.tint;
  var rim = PipeMap("高い奥の壁の縁", 110, null); rim.color = st.tint;
  for (int y = top + 1; y <= WallTop; y++) { for (int x = 4; x <= 19; x++) face.SetTile(new UnityEngine.Vector3Int(x, y, 0), st.face);
    rim.SetTile(new UnityEngine.Vector3Int(4, y, 0), st.rimLeft); rim.SetTile(new UnityEngine.Vector3Int(19, y, 0), st.rimRight); }
  // 壁を上る管（左右の端。高さの目安になる）
  // 左右で別の層（管を伝う光は 1 つの層に 1 つ）。楽器の中の段が目覚めると、下から上へ光が走る
  foreach (var side in new[]{ new int[]{ 6, 31, 6, 8 }, new int[]{ 18, 34, 16, 18 } }) {
    var wp = PipeMap(side[0] < 12 ? "奥の壁を上る管（左）" : "奥の壁を上る管（右）", 5, null);
    for (int y = top + 1; y <= 40; y++) wp.SetTile(new UnityEngine.Vector3Int(side[0], y, 0), pipeTile);
    for (int x = side[2]; x <= side[3]; x++) wp.SetTile(new UnityEngine.Vector3Int(x, side[1], 0), pipeTile);
    var wf = wp.gameObject.AddComponent<PipeFlow>(); var st0 = GO("壁の管を伝う光の始まり（" + (side[0] < 12 ? "左" : "右") + "下）", side[0] + 0.5f, top + 1.5f, objs);
    SetF(wf, "startPoint", st0.transform); SetF(wf, "conditions", new System.Collections.Generic.List<GameCondition>{ FlagOn("Flag_Hall_Stage2") }); SetF(wf, "interval", side[0] < 12 ? 4.0f : 4.7f); SetF(wf, "speed", 6.0f); SetF(wf, "length", 1.8f); }
  // 天井の闇（下は透明 → 上は黒。楽器のてっぺん・壁の上を闇に溶かす）。てっぺんの光（115）はこの上に出る
  var ceil = GO("天井の闇（楽器のてっぺんを溶かす）", 12f, 37.0f, objs); var csr = SR(ceil, K("kari_hall_dark_fade"), 114, unlit); csr.color = UnityEngine.Color.black; ceil.transform.localScale = new UnityEngine.Vector3(18f, 9.5f, 1f);  Log.Append("tall wall: rows ").Append(top + 1).Append("-").Append(WallTop).Append("\n");
  // マップの範囲・カメラの範囲を上へ（設計図の作り直しは奥の壁の縁＋2 までに合わせるので、ここで高い壁の上まで広げ直す。
  // 設計図を手で「作り直す」と戻る → このレシピを流し直す）
  { float yTop = WallTop + 2f;
    foreach (var mb in UnityEngine.Object.FindObjectsByType<MapBounds>()) { var sr = mb.GetComponent<UnityEngine.SpriteRenderer>(); if (sr == null || sr.sprite == null) continue;
      var b = sr.bounds; float y0 = b.min.y; float h = yTop - y0; var ss = sr.sprite.bounds.size; var ps = mb.transform.parent != null ? mb.transform.parent.lossyScale : UnityEngine.Vector3.one;
      mb.transform.position = new UnityEngine.Vector3(b.center.x, y0 + h * 0.5f, mb.transform.position.z);
      mb.transform.localScale = new UnityEngine.Vector3(mb.transform.localScale.x, h / ss.y / ps.y, 1f); Log.Append("map bounds y ").Append(y0).Append("-").Append(yTop).Append("\n"); }
    var camT = room.transform.Find("カメラの範囲"); var box = camT != null ? camT.GetComponent<UnityEngine.BoxCollider2D>() : null;
    if (box != null) { var b = box.bounds; float y0 = b.min.y; float h = yTop - y0; var s = camT.lossyScale;
      camT.position = new UnityEngine.Vector3(b.center.x, y0 + h * 0.5f, camT.position.z); box.offset = UnityEngine.Vector2.zero; box.size = new UnityEngine.Vector2(b.size.x / s.x, h / s.y); Log.Append("camera area y ").Append(y0).Append("-").Append(yTop).Append("\n"); } } }
var walk = plan.walkArea;
System.Action<string, float, float, float, float, UnityEngine.GameObject> Block = (n, cx, cy, w, h, holder) => {
  var g = holder ?? NewGO(walk.transform, n, new UnityEngine.Vector3(cx, cy, 0f));
  if (holder != null) { g.transform.SetParent(walk.transform, true); g.transform.position = new UnityEngine.Vector3(cx, cy, 0f); }
  var b = g.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(w, h); g.AddComponent<WalkAreaExclude>(); };
Block("手前の操作台の足元（歩けない）", CX, 14.7f, 7.2f, 2.6f, null);   // 吹き抜け（穴）は設計図が歩けなくする
Block("", 17.0f, 21.4f, 2.0f, 1.2f, doorBlock);
// 仮の台の足元
foreach (UnityEngine.Transform t in tmpRoot.transform) Block("（仮）台の足元 " + t.name, t.position.x, t.position.y + 0.25f, 0.9f, 0.5f, null);

// ---------------- 試しの状態（作業台の「試す」タブから選ぶ） ----------------
{ string dir = "Assets/Data/Debug/試しの状態"; if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Data/Debug")) UnityEditor.AssetDatabase.CreateFolder("Assets/Data", "Debug"); if (!UnityEditor.AssetDatabase.IsValidFolder(dir)) UnityEditor.AssetDatabase.CreateFolder("Assets/Data/Debug", "試しの状態");
  string path = dir + "/" + Id + ".asset"; var ts = UnityEditor.AssetDatabase.LoadAssetAtPath<TrialState>(path);
  if (ts == null) { ts = UnityEngine.ScriptableObject.CreateInstance<TrialState>(); UnityEditor.AssetDatabase.CreateAsset(ts, path); }
  ts.sceneName = Id; ts.entries.Clear();
  System.Action<string, string, string[], float, float> E = (name, memo, flags, x, y) => { var e = new TrialState.Entry { name = name, memo = memo, usePosition = x > 0f, position = new UnityEngine.Vector2(x, y) }; foreach (var f in flags) e.flagsOn.Add(Flag(f)); ts.entries.Add(e); };
  E("1 着いたとき（見上げる）", "E06 の見上げる演出から", new string[0], 0f, 0f);
  E("2 1 つ直して戻ってきた（左）", "止まった歌の部屋を直して戻ってきた → 左の穴が灯る演出", new[]{ "Flag_Hall_Arrived", "Flag_Hall_Fixed1" }, 0f, 0f);
  E("3 2 つめを直して戻ってきた（真ん中）", "左はもう灯っている（楽器の下の段も目覚めている）。書斎を直して戻ってきた → 真ん中が灯る → 中の段が目覚める", new[]{ "Flag_Hall_Arrived", "Flag_Hall_Fixed1", "Flag_Hall_Lit1", "Flag_Hall_Stage1", "Flag_Hall_Fixed2" }, 0f, 0f);
  E("4 3 つめを直して戻ってきた（全部直る）", "2 つ灯っている（中の段まで目覚めている）。水の部屋を直して戻ってきた → 右が灯る → 上の段が目覚める → 全部直る演出", new[]{ "Flag_Hall_Arrived", "Flag_Hall_Fixed1", "Flag_Hall_Lit1", "Flag_Hall_Fixed2", "Flag_Hall_Lit2", "Flag_Hall_Stage1", "Flag_Hall_Stage2", "Flag_Hall_Fixed3" }, 0f, 0f);
  E("5 全部直ったあと（ロードの見た目）", "全部直ったあとの見た目（色・歯車・灯り・蒸気・てっぺんの光・開いた扉・集まった音楽生物）", new[]{ "Flag_Hall_Arrived", "Flag_Hall_Fixed1", "Flag_Hall_Lit1", "Flag_Hall_Fixed2", "Flag_Hall_Lit2", "Flag_Hall_Fixed3", "Flag_Hall_Lit3", "Flag_Hall_Stage1", "Flag_Hall_Stage2", "Flag_Hall_Stage3", "Flag_Hall_Sung", "Flag_Hall_AllDone" }, 0f, 0f);
  UnityEditor.EditorUtility.SetDirty(ts); UnityEditor.AssetDatabase.SaveAssets(); Log.Append("trial states: ").Append(ts.entries.Count).Append("\n"); }

UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
Log.Append("saved=").Append(UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene)).Append("\n");
foreach (var c in RoomChecks.Check(room.GetComponent<Room>())) if (c.level != RoomChecks.Level.Ok) Log.Append("check ").Append(c.level).Append(": ").Append(c.text).Append("\n");
return Log.ToString();
