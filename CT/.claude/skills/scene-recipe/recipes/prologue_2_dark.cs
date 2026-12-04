// 序章 闇（Prologue_Dark・E05）：塔に入ってすぐの真っ暗な小部屋。ほとんど見えない中でランタンを拾う → 闇の目が近づく → 壁が崩れて白い光 → 仮面の青年（シグル）「帰れ。」
// （この 1 行の間だけ音が澄む）→ シグルが扉 A を壊して先へ → 北の出口から広間（Stage1_Hall の南）へ。何度流しても同じ。保存する
// 先に prologue_0_assets・hall_0_assets（扉の絵）。会話は Scenario_Prologue.csv。広間の南の出口のつなぎは hall_1_scene
// 12-04 ユーザーの指示：画面全体を白黒にしない。闇の中でも光と粒子で美しさ・儚さを（壁のひびから漏れる白い光・光の中のちり）。シグルとの出会いを印象的に
// @helpers
const string ScenePath = "Assets/Scenes/Prologue_Dark.unity";
const string Id = "Prologue_Dark";
const int MW = 14, MH = 18;
var built = MapchipSceneBuilder.Create(ScenePath, Id, "序章の闇", MW, MH);
Log.Append(built.log).Append("\n");
var scene = built.scene; var room = built.room; var plan = built.plan;

// ---------------- 素材・小道具 ----------------
UnityEngine.Material lit = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
UnityEngine.Material unlit = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
System.Func<string, UnityEngine.Sprite> Spr = p => { foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(p)) { var s = o as UnityEngine.Sprite; if (s != null) return s; } throw new System.Exception("no sprite " + p); };
System.Func<string, UnityEngine.Sprite> K = n => Spr("Assets/Images/Mapchip/仮/" + n + ".png");
System.Func<string, UnityEngine.Object> A = path => { var o = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path); if (o == null) throw new System.Exception("no asset " + path); return o; };
System.Func<string, PropPreset> Pre = n => { var p = UnityEditor.AssetDatabase.LoadAssetAtPath<PropPreset>("Assets/Data/Map/小物/小物_" + n + ".asset"); if (p == null) throw new System.Exception("no preset " + n); return p; };
System.Func<string, SeData> Se = n => { foreach (var g in UnityEditor.AssetDatabase.FindAssets(n + " t:SeData")) { var p = UnityEditor.AssetDatabase.GUIDToAssetPath(g); if (System.IO.Path.GetFileNameWithoutExtension(p) == n) return UnityEditor.AssetDatabase.LoadAssetAtPath<SeData>(p); } throw new System.Exception("no se " + n); };
System.Func<string, FlagCondition> FC = f => new FlagCondition { flag = Flag(f), state = FlagCondition.State.On };
System.Func<string, FlagCondition> FCoff = f => new FlagCondition { flag = Flag(f), state = FlagCondition.State.Off };

// ---------------- 部屋の形（小さな部屋。北に扉 A＝広間へ） ----------------
{ var old = plan.transform.Find(PlanRoomTools.ContainerName); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject); }
plan.plan.ClearAllTiles(); plan.pilePlan.ClearAllTiles();
var r0 = PlanRoomTools.AddRoom(plan, "闇の小部屋", PlanRoom.Kind.Room, new UnityEngine.Vector2Int(2, 3), new UnityEngine.Vector2Int(10, 8), false);   // x2〜11・y3〜10
var exN = PlanRoomTools.CreateExit(r0, PlanRoom.Side.North, "North", "Stage1_Hall", "Stage1_Hall_South", false);
{ var d = r0.Doors[exN.DoorIndex]; d.offset = 4; d.width = 2; r0.Doors[exN.DoorIndex] = d; }   // x6〜7
exN.gameObject.name = "出口：北（扉 A → 広間の南）";
PlanRoomTools.Repaint(plan, false);

// ---------------- シーンの演出の既定（塔の中の暗がり。色はそのまま） ----------------
{ var so = new UnityEditor.SerializedObject(built.presentation);
  so.FindProperty("mood").objectReferenceValue = A("Assets/Resources/Presentation/Mood/Mood_P5_喪失.asset");
  so.FindProperty("lightPreset").objectReferenceValue = A("Assets/Resources/Presentation/Light/Light_塔の中の暗がり.asset");
  so.FindProperty("weather").objectReferenceValue = null;
  so.ApplyModifiedPropertiesWithoutUndo(); }
if (built.bgm != null) { var so = new UnityEditor.SerializedObject(built.bgm); so.FindProperty("defaultClip").objectReferenceValue = null; so.FindProperty("effectProfile").objectReferenceValue = null; so.ApplyModifiedPropertiesWithoutUndo(); }
// 真っ暗（足元だけ見える）
{ foreach (var old in UnityEngine.Object.FindObjectsByType<StageDarkness>(UnityEngine.FindObjectsInactive.Include)) UnityEngine.Object.DestroyImmediate(old.gameObject);
  var g = new UnityEngine.GameObject("暗さ（ステージを暗く。ランタンで広がる）"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, scene);
  var sd = g.AddComponent<StageDarkness>(); SetProp(sd, "darkness", 0.97f); SetProp(sd, "radius", 1.1f); SetProp(sd, "innerRadius", 0.0f); SetProp(sd, "lightColor", new UnityEngine.Color(1f, 0.85f, 0.65f)); }

// ---------------- 出現位置（南。浜の扉から入ってくる）・直接再生の位置 ----------------
var spawnPos = new UnityEngine.Vector3(7.0f, 4.0f, 0f);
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

// ---------------- 扉 A（北。シグルが壊す） ----------------
var doorA = GO("扉 A（閉じている。シグルが壊す）", 7.0f, 11.0f, objs); SR(doorA, K("kari_hall_door_closed"), 5, lit);
var doorBlock = GO("扉 A の前（歩けない。壊れるまで）", 7.0f, 11.3f, null);

// ---------------- 崩れる壁（西の奥）と、ひびから漏れる白い光 ----------------
var wall = GO("崩れる壁（ひびから白い光が漏れる）", 3.9f, 7.6f, objs); SR(wall, K("kari_pro_wall"), 100, lit);
var leak = GO("ひびから漏れる光", 3.9f, 8.8f, wall.transform); PointLight(leak, new UnityEngine.Color(0.92f, 0.96f, 1f), 0.5f, 1.3f); leak.AddComponent<LightFlicker>();
var whiteRoot = GO("壁の穴の白い光（崩れたあと）", 3.9f, 7.6f, objs);
{ var g = GO("白い光の絵", 3.9f, 7.2f, whiteRoot.transform); var r = SR(g, K("kari_pro_white"), 98, unlit); r.color = new UnityEngine.Color(1f, 1f, 1f, 0.85f); g.transform.localScale = new UnityEngine.Vector3(1.1f, 1.2f, 1f); }
{ var g = GO("白い光", 3.9f, 8.0f, whiteRoot.transform); PointLight(g, new UnityEngine.Color(0.95f, 0.97f, 1f), 1.6f, 6.5f); }
{ var g = MapLightSpriteMaker.CreateWindow("壁の穴から差す光の筋", new UnityEngine.Vector3(5.2f, 7.0f, 0f), new UnityEngine.Color(0.95f, 0.97f, 1f), 0.9f, 2.2f); g.transform.SetParent(whiteRoot.transform, true); }
{ var g = MapAirMaker.CreateDust("白い光の中のちり", new UnityEngine.Vector3(4.6f, 7.6f, 0f), new UnityEngine.Vector2(4f, 4f), new UnityEngine.Color(1f, 1f, 1f, 0.8f)); g.transform.SetParent(whiteRoot.transform, true); }
foreach (var p in new[]{ new[]{ 3.0f, 6.4f }, new[]{ 4.8f, 6.1f }, new[]{ 5.6f, 7.2f } }) { var g = Put("がれき", p[0], p[1], whiteRoot.transform); }
whiteRoot.SetActive(false);

// ---------------- 闇の中の光と空気（暗くても、何かがある気配） ----------------
var airRoot = GO("光と空気", 7f, 7f, objs).transform;
{ var g = MapAirMaker.CreateDust("闇の中のちり（青白い）", new UnityEngine.Vector3(7f, 7f, 0f), new UnityEngine.Vector2(9f, 7f), new UnityEngine.Color(0.7f, 0.8f, 1f, 0.5f)); g.transform.SetParent(airRoot, true); }
{ var g = MapAirMaker.CreateFog("床をはう霧", new UnityEngine.Vector3(7f, 4.6f, 0f), 0.7f, 0.2f); g.transform.SetParent(airRoot, true); }
{ var g = MapLookMenu.CreateLight("扉 A のすき間の灯り（奥の広間から）", new UnityEngine.Vector3(7.0f, 11.4f, 0f), new UnityEngine.Color(1f, 0.8f, 0.55f), 0.4f, 1.6f, true); g.transform.SetParent(airRoot, true); }
Put("本棚", 10.4f, 9.6f, null); Put("倒れた椅子", 10.2f, 4.4f, null); Put("歯車（転がる）", 9.0f, 6.2f, null);

// ---------------- ランタン（調べると拾う） ----------------
var lanternProp = Put("ランタン（置く）", 9.4f, 7.6f, null); lanternProp.name = "ランタン（置いてある。拾うと消える）";
{ var g = GO("ランタンのかすかな灯り", 9.4f, 7.9f, lanternProp.transform); PointLight(g, new UnityEngine.Color(1f, 0.75f, 0.45f), 0.6f, 1.4f); g.AddComponent<LightFlicker>(); }

// ---------------- 闇の目（3 組。浮かんで、近づいてくる） ----------------
var eyes = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var p in new[]{ new[]{ 2.8f, 9.6f }, new[]{ 11.2f, 8.6f }, new[]{ 10.8f, 3.6f } }) {
  var g = GO("闇の目", p[0], p[1], objs); var r = SR(g, K("kari_pro_eyes"), 120, unlit); r.color = new UnityEngine.Color(1f, 1f, 1f, 0.7f);
  var m = g.AddComponent<LoopMotion>(); m.EditorSet(LoopMotion.Kind.Float, 1.6f + p[0] * 0.05f, 0.08f, 0.7f, false); eyes.Add(g); }

// ---------------- 仮面の青年（シグル。プレイヤーのシグルの絵） ----------------
UnityEngine.SpriteRenderer sigleSrc;
{ var spawner = UnityEngine.Object.FindAnyObjectByType<PlayerPartySpawner>(); var sp = (UnityEngine.GameObject)new UnityEditor.SerializedObject(spawner).FindProperty("siglePrefab").objectReferenceValue; sigleSrc = sp.GetComponentInChildren<UnityEngine.SpriteRenderer>(); }
var sigle = GO("仮面の青年（シグル。壁の穴の光の中に立つ）", 3.9f, 6.8f, objs);
{ var r = SR(sigle, sigleSrc.sprite, 99, sigleSrc.sharedMaterial); r.sortingLayerID = sigleSrc.sortingLayerID; sigle.transform.localScale = sigleSrc.transform.lossyScale; }
sigle.SetActive(false);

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
System.Action<UnityEngine.GameObject, int> Face = (g, dir) => { var a = g.AddComponent<FaceDirectionEventAction>(); SetProp(a, "who", 0); SetProp(a, "direction", dir); };
System.Action<UnityEngine.GameObject, UnityEngine.Transform, int, UnityEngine.Vector2, float, bool> Move = (g, target, type, offset, sec, wait) => {
  var a = g.AddComponent<MoveObjectEventAction>(); SetProp(a, "targetKind", 0); SetProp(a, "target", target); SetProp(a, "type", type); SetProp(a, "offset", offset); SetProp(a, "duration", sec); SetProp(a, "ease", 2); SetProp(a, "waitUntilDone", wait); };
System.Action<UnityEngine.GameObject, float, float, float, bool> Dark = (g, d, rad, sec, wait) => { var a = g.AddComponent<DarknessEventAction>(); SetProp(a, "darkness", d); SetProp(a, "radius", rad); SetProp(a, "duration", sec); SetProp(a, "waitUntilDone", wait); };
System.Action<UnityEngine.GameObject, string, UnityEngine.Transform> Rip = (g, preset, at) => { var a = g.AddComponent<RippleEventAction>(); SetProp(a, "preset", A("Assets/Resources/Presentation/Ripple/" + preset + ".asset")); SetProp(a, "center", 0); SetProp(a, "target", at); };

// ---- 着くたびに：音が少しこもる ----
{ var m = Moment("聞こえ方（着くたび。少しこもる）", SceneMoment.Trigger.Arrive, null, "ノアの耳には、世界の音がいつも少し遠い（N5）。シーンを読むと聞こえ方は澄むので、着くたびにかけ直す");
  m.Once = false; m.AutoSave = false; SetProp(m.Sequence, "lockPlayer", false);
  { var a = m.gameObject.AddComponent<HearingEventAction>(); SetProp(a, "kind", 1); SetProp(a, "seconds", 0.1f); } }

// ---- E05 の始め：扉が閉まり、真っ暗（着いたとき） ----
{ var m = Moment("E05 闇に入る（着いたとき）", SceneMoment.Trigger.Arrive, "Flag_Pro_DarkArrived", "E05：塔の扉が背後で閉まる。真っ暗で、足元しか見えない。遠くの足音と、闇の中の目");
  m.Condition.flags.Add(FCoff("Flag_Pro_DarkArrived")); m.Delay = 0.2f; var g = m.gameObject;
  SeA(g, "Se_Door_Close");
  Shake(g, 0.03f, 0.4f);
  AddWait(g, 1.2f);
  SeA(g, "Se_kari_far_steps");
  Face(g, 0);
  AddWait(g, 1.0f); }

// ---- ランタンを拾う（調べたとき） ----
{ var m = Moment("ランタンを拾う（調べたとき）", SceneMoment.Trigger.Interact, "Flag_Pro_Lantern", "暗い中、かすかに灯っているランタンを拾う → 明かりが広がる");
  m.Condition.flags.Add(FC("Flag_Pro_DarkArrived")); m.Condition.flags.Add(FCoff("Flag_Pro_Lantern")); m.PromptText = "拾う"; var g = m.gameObject;
  g.transform.position = new UnityEngine.Vector3(9.4f, 7.4f, 0f); var c = g.AddComponent<UnityEngine.CircleCollider2D>(); c.isTrigger = true; c.radius = 0.9f;
  SeA(g, "Se_lantern_pickup");
  { var a = g.AddComponent<ItemGiveEventAction>(); SetProp(a, "item", A("Assets/Resources/Items/Item_Lantern.asset")); SetProp(a, "count", 1); }
  Show(g, null, new[]{ lanternProp });
  Dark(g, 0.9f, 3.0f, 1.4f, false);
  AddWait(g, 0.6f); }

// ---- E05 出会い：目が近づく → 壁が崩れて白い光 → 仮面の青年「帰れ。」→ 扉 A を壊して先へ ----
var ptWall = Pt("構図：崩れる壁", 5.0f, 7.2f, 1.2f, false, "ひびから白い光が漏れる壁。ノアを囲む目");
var ptSigle = Pt("構図：光の中の青年", 4.4f, 7.4f, 1.45f, false, "白い光の中に立つ仮面の青年。顔は見えない。ノアは初めてその人を見る");
var ptDoorA = Pt("構図：扉 A", 7.0f, 9.6f, 1.1f, false, "青年が扉 A を壊し、振り返らずに先へ");
{ var m = Moment("E05 出会い（ランタンを拾ったあと）", SceneMoment.Trigger.ConditionMet, "Flag_Pro_SigleMet", "E05：明かりに寄ってくる闇の目 → 地鳴り → 壁が崩れて白い光 → 目は散る → 光の中の仮面の青年「帰れ。」（この 1 行だけ音が澄む）→ 青年は扉 A を壊して先へ。ノアは何も言わない");
  m.RunIfMetOnArrive = true; m.Delay = 1.2f; m.Condition.flags.Add(FC("Flag_Pro_Lantern")); var g = m.gameObject;
  // 目が近づく（明かりのすぐ外まで）
  SeA(g, "Se_monster_steps_loop");
  for (int i = 0; i < eyes.Count; i++) { var toward = ((UnityEngine.Vector2)(new UnityEngine.Vector3(8.6f, 7.0f, 0f) - eyes[i].transform.position)) * 0.55f; Move(g, eyes[i].transform, 1, toward, 3.2f, i == eyes.Count - 1); }
  AddWait(g, 0.6f);
  // 地鳴り → 壁が崩れる
  SeA(g, "Se_rumble_short");
  Shake(g, 0.05f, 0.8f);
  MapStagingMenu.Shots(g, false, 0f, Sh(ptWall, 1.0f, 0.6f));
  SeA(g, "Se_wall_break");
  Shake(g, 0.12f, 0.9f);
  Show(g, new[]{ whiteRoot, sigle }, new[]{ wall });
  Rip(g, "Ripple_色が戻る", whiteRoot.transform);
  Dark(g, 0.6f, 3.4f, 0.4f, false);
  // 目は光から逃げて消える
  for (int i = 0; i < eyes.Count; i++) { var away = ((UnityEngine.Vector2)(eyes[i].transform.position - new UnityEngine.Vector3(3.9f, 7.6f, 0f))).normalized * 3f; Move(g, eyes[i].transform, 1, away, 0.9f, false); }
  AddWait(g, 0.9f);
  Show(g, null, eyes.ToArray());
  // 光の中の青年
  { var a = g.AddComponent<FaceDirectionEventAction>(); SetProp(a, "who", 0); SetProp(a, "direction", 2); }   // ノアは左（壁）を向く
  MapStagingMenu.Shots(g, false, 0f, Sh(ptSigle, 2.4f, 0.8f));
  SeA(g, "Se_kiiin");
  { var a = g.AddComponent<VoiceSubtitleEventAction>(); SetProp(a, "reach", 1); SetProp(a, "dialogueData", Dlg("Scenario_Prologue", "PRO_05_Return")); SetProp(a, "advance", 1); SetProp(a, "seconds", 2.8f); SetProp(a, "backSeconds", 1.6f); }
  AddWait(g, 1.2f);
  // 扉 A を壊して先へ（振り返らない）
  Move(g, sigle.transform, 1, new UnityEngine.Vector2(3.1f, 3.4f), 2.2f, true);
  MapStagingMenu.Shots(g, false, 0f, Sh(ptDoorA, 1.2f, 0.2f));
  SeA(g, "Se_door_force_open");
  Shake(g, 0.08f, 0.6f);
  Show(g, null, new[]{ doorA, doorBlock });
  AddWait(g, 0.5f);
  Move(g, sigle.transform, 1, new UnityEngine.Vector2(0f, 2.0f), 1.4f, true);
  Show(g, null, new[]{ sigle });
  AddWait(g, 0.8f);
  MapStagingMenu.Shots(g, true, 1.6f); }

// ---------------- 設計図から作り直す → 歩けない所 → 保存 ----------------
Log.Append("map plan: ").Append(MapPlanBuilder.BuildAll(plan, false)).Append("\n");
var walk = plan.walkArea;
System.Action<string, float, float, float, float, UnityEngine.GameObject> Block = (n, cx, cy, w, h, holder) => {
  var g = holder ?? NewGO(walk.transform, n, new UnityEngine.Vector3(cx, cy, 0f));
  if (holder != null) { g.transform.SetParent(walk.transform, true); g.transform.position = new UnityEngine.Vector3(cx, cy, 0f); }
  var b = g.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(w, h); g.AddComponent<WalkAreaExclude>(); };
Block("", 7.0f, 11.0f, 2.2f, 1.6f, doorBlock);
Block("崩れる壁の足元（崩れるまで）", 3.9f, 7.9f, 3.0f, 0.8f, null);
// 崩れる壁の足元は、壁が消えたら歩ける（壁の表示に合わせる）
{ var wb = walk.transform.Find("崩れる壁の足元（崩れるまで）").gameObject; var r = NewGO(evRoot, "崩れた壁の足元：壁が崩れたら歩ける", UnityEngine.Vector3.zero).AddComponent<GimmickReaction>();
  var gc = new GameCondition(); gc.flags.Add(FC("Flag_Pro_SigleMet"));
  var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
  System.Action<string, object> SetF = (f, v) => r.GetType().GetField(f, BF).SetValue(r, v);
  SetF("condition", gc); SetF("latch", false); SetF("showWhenMet", new System.Collections.Generic.List<UnityEngine.GameObject>()); SetF("hideWhenMet", new System.Collections.Generic.List<UnityEngine.GameObject>{ wb }); SetF("saveId", ""); UnityEditor.EditorUtility.SetDirty(r); }

UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
Log.Append("saved=").Append(UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene)).Append("\n");
{ var list = new System.Collections.Generic.List<UnityEditor.EditorBuildSettingsScene>(UnityEditor.EditorBuildSettings.scenes); if (!list.Exists(s => s.path == ScenePath)) { list.Add(new UnityEditor.EditorBuildSettingsScene(ScenePath, true)); UnityEditor.EditorBuildSettings.scenes = list.ToArray(); UnityEditor.AssetDatabase.SaveAssets(); Log.Append("added to build settings\n"); } }
foreach (var c in RoomChecks.Check(room.GetComponent<Room>())) if (c.level != RoomChecks.Level.Ok) Log.Append("check ").Append(c.level).Append(": ").Append(c.text).Append("\n");
return Log.ToString();
