// S16「休む部屋と作業場」（Stage2_Rest。第二層。今はどこからもつながっていない）：Docs/シーン制作プラン_S05_S06_S16.md 段階 3。
// 眠るノア（遠くの足音・銃声はプレイヤーにだけ聞こえる。ノアは起きない）→ 水差し・吊りランプ・ちりが震えて目を覚ます → 音がこもる（ノアの耳）
// → 暗い廊下 → 扉の隙間の光を調べる → 1 枚絵（仮）・無音・色調「喪失」→ ノアがひとりでに歩き去り、カメラは残る → 暗転のまま止まる（12-01 ユーザーの指示）
// 台本（F2）では休む前に「少し出てくる」と出ていくのはカイロスなので、S15 の新しい 1 行は作らず、眠っている所から始める。部屋は小さく（7×6・廊下 5）
// 先に scenes_kari_assets を流しておく。何度流しても同じ（中身は作り直す）
// @helpers
const string ScenePath = "Assets/Scenes/Stage2_Rest.unity";
const string Id = "Stage2_Rest";
const int MW = 18, MH = 12;
var built = MapchipSceneBuilder.Create(ScenePath, Id, "休む部屋", MW, MH);
Log.Append(built.log).Append("\n");
var scene = built.scene; var room = built.room; var plan = built.plan;

// ---------------- フラグ ----------------
foreach (var f in new[]{
  new[]{ "Flag_2R_Woke", "休む部屋：揺れで目を覚ました" },
  new[]{ "Flag_2R_Done", "休む部屋：扉の向こうを見て、歩き去った（暗転のまま止まる）" } }) {
  string path = "Assets/Data/Flags/" + f[0] + ".asset"; var a = UnityEditor.AssetDatabase.LoadAssetAtPath<GameFlag>(path);
  if (a == null) { a = UnityEngine.ScriptableObject.CreateInstance<GameFlag>(); UnityEditor.AssetDatabase.CreateAsset(a, path); }
  SetProp(a, "id", f[0]); SetProp(a, "memo", f[1]); SetProp(a, "saved", true); }
UnityEditor.AssetDatabase.SaveAssets();

// ---------------- 設計図 ----------------
var pRoom = UnityEditor.AssetDatabase.LoadAssetAtPath<PlanTile>("Assets/Images/Mapchip/設計図/設計図_部屋の床.asset");
plan.plan.ClearAllTiles(); plan.pilePlan.ClearAllTiles();
System.Action<int, int, int, int, PlanTile> Cells = (x0, x1, y0, y1, t) => { for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) plan.plan.SetTile(new UnityEngine.Vector3Int(x, y, 0), t); };
Cells(2, 8, 3, 8, pRoom);         // 休む部屋（7×6）
Cells(9, 14, 5, 6, pRoom);        // 暗い廊下（幅 2・長さ 6。突き当たりが作業場の扉）
Log.Append("map plan: ").Append(MapPlanBuilder.BuildAll(plan, false)).Append("\n");

// ---------------- 素材 ----------------
UnityEngine.Material lit = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
UnityEngine.Material unlit = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
System.Func<string, UnityEngine.Sprite> Spr = p => { foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(p)) { var s = o as UnityEngine.Sprite; if (s != null) return s; } throw new System.Exception("no sprite " + p); };
System.Func<string, UnityEngine.Sprite> K = n => Spr("Assets/Images/Mapchip/仮/" + n + ".png");
System.Func<string, PropPreset> Pre = n => { var p = UnityEditor.AssetDatabase.LoadAssetAtPath<PropPreset>("Assets/Data/Map/小物/小物_" + n + ".asset"); if (p == null) throw new System.Exception("no preset " + n); return p; };
System.Func<string, UnityEngine.Object> A = path => { var o = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path); if (o == null) throw new System.Exception("no asset " + path); return o; };
System.Func<string, MoodPreset> Mood = n => (MoodPreset)A("Assets/Resources/Presentation/Mood/" + n + ".asset");
System.Func<string, LightPreset> LightP = n => (LightPreset)A("Assets/Resources/Presentation/Light/" + n + ".asset");
System.Func<string, RipplePreset> Ripple = n => (RipplePreset)A("Assets/Resources/Presentation/Ripple/" + n + ".asset");

// ---------------- 物とイベントの入れ物 ----------------
var objs = NewGO(room.transform, "物", room.transform.position).transform;
var evRoot = NewGO(room.transform, "イベント（流れ）", room.transform.position).transform;
var reRoot = NewGO(room.transform, "見た目の切り替え", room.transform.position).transform;
System.Func<string, float, float, UnityEngine.Transform, UnityEngine.GameObject> GO = (n, x, y, parent) => NewGO(parent ?? objs, n, new UnityEngine.Vector3(x, y, 0f));
System.Func<string, float, float, UnityEngine.Transform, UnityEngine.GameObject> Put = (n, x, y, parent) => PropPlacer.Place(Pre(n), new UnityEngine.Vector2(x, y), false, false, parent ?? objs);
System.Func<UnityEngine.GameObject, UnityEngine.Sprite, int, UnityEngine.Material, UnityEngine.SpriteRenderer> SR = (g, s, order, mat) => { var r = g.AddComponent<UnityEngine.SpriteRenderer>(); r.sprite = s; r.sortingOrder = order; r.sharedMaterial = mat ?? lit; return r; };
System.Func<UnityEngine.GameObject, UnityEngine.Color, float, float, UnityEngine.Rendering.Universal.Light2D> PointLight = (g, col, intensity, radius) => {
  var l = g.AddComponent<UnityEngine.Rendering.Universal.Light2D>(); l.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point; l.color = col; l.intensity = intensity; l.pointLightOuterRadius = radius; l.pointLightInnerRadius = radius * 0.1f; l.falloffIntensity = 0.6f; return l; };
System.Func<UnityEngine.Transform, string, float, float, float, float, UnityEngine.BoxCollider2D> Box = (parent, n, cx, cy, w, h) => {
  var g = NewGO(parent, n, new UnityEngine.Vector3(cx, cy, 0f)); var b = g.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(w, h); return b; };
System.Func<string, GameCondition> FlagOn = f => { var gc = new GameCondition(); gc.flags.Add(new FlagCondition { flag = Flag(f), state = FlagCondition.State.On }); return gc; };

// 流れ・調べる・見た目の切り替え（T字通路のレシピと同じ形）
System.Func<string, bool, UnityEngine.GameObject> Seq = (n, lockP) => { var g = NewGO(evRoot, n, evRoot.position); MakeSeq(g, lockP); return g; };
System.Action<UnityEngine.GameObject, string, bool> SetF = (g, f, v) => { var a = g.AddComponent<SetFlagEventAction>(); a.AddFlagForEditor(Flag(f), v); };
System.Action<UnityEngine.GameObject, UnityEngine.GameObject[], UnityEngine.GameObject[]> Show = (g, show, hide) => { var a = g.AddComponent<SetActiveEventAction>(); SetList(a, "show", show ?? new UnityEngine.GameObject[0]); SetList(a, "hide", hide ?? new UnityEngine.GameObject[0]); };
System.Action<UnityEngine.GameObject, UnityEngine.Object> Se = (g, se) => { var a = g.AddComponent<SeEventAction>(); SetProp(a, "seOnEnter", se); };
System.Action<UnityEditor.SerializedObject, string, object[][]> CondF = (so, path, fl) => {
  var f = so.FindProperty(path + ".flags"); f.arraySize = fl == null ? 0 : fl.Length;
  for (int i = 0; fl != null && i < fl.Length; i++) { var e = f.GetArrayElementAtIndex(i); e.FindPropertyRelative("flag").objectReferenceValue = Flag((string)fl[i][0]); e.FindPropertyRelative("state").enumValueIndex = (bool)fl[i][1] ? 0 : 1; } };
System.Action<string, object[][], UnityEngine.GameObject[], UnityEngine.GameObject[]> React = (n, fl, show, hide) => {
  var g = NewGO(reRoot, n, reRoot.position); var r = g.AddComponent<GimmickReaction>(); var so = new UnityEditor.SerializedObject(r);
  CondF(so, "condition", fl); so.FindProperty("latch").boolValue = false;
  var s = so.FindProperty("showWhenMet"); s.arraySize = show == null ? 0 : show.Length; for (int i = 0; show != null && i < show.Length; i++) s.GetArrayElementAtIndex(i).objectReferenceValue = show[i];
  var h = so.FindProperty("hideWhenMet"); h.arraySize = hide == null ? 0 : hide.Length; for (int i = 0; hide != null && i < hide.Length; i++) h.GetArrayElementAtIndex(i).objectReferenceValue = hide[i];
  so.FindProperty("saveId").stringValue = ""; so.ApplyModifiedPropertiesWithoutUndo(); };
System.Action<UnityEngine.GameObject, string, int, object[][], string> Inter = (g, saveId, trigger, rules, prompt) => {
  if (g.GetComponent<UnityEngine.Collider2D>() == null) { var b0 = g.AddComponent<UnityEngine.BoxCollider2D>(); b0.isTrigger = true; } var it = g.AddComponent<ItemInteraction>(); var so = new UnityEditor.SerializedObject(it);
  so.FindProperty("trigger").enumValueIndex = trigger; so.FindProperty("saveId").stringValue = saveId; so.FindProperty("saveCompleted").boolValue = false;
  if (!string.IsNullOrEmpty(prompt)) so.FindProperty("promptLabel").stringValue = prompt;
  var rs = so.FindProperty("rules"); rs.arraySize = rules.Length;
  for (int i = 0; i < rules.Length; i++) {
    var r = rs.GetArrayElementAtIndex(i); r.FindPropertyRelative("label").stringValue = (string)rules[i][0];
    r.FindPropertyRelative("sequence").objectReferenceValue = ((UnityEngine.GameObject)rules[i][1]).GetComponent<EventSequence>();
    r.FindPropertyRelative("markCompleted").boolValue = false; r.FindPropertyRelative("consumeItems").boolValue = false;
    var fl = (object[][])rules[i][2]; var fc = r.FindPropertyRelative("flagConditions"); fc.arraySize = fl == null ? 0 : fl.Length;
    for (int k = 0; fl != null && k < fl.Length; k++) { var e = fc.GetArrayElementAtIndex(k); e.FindPropertyRelative("flag").objectReferenceValue = Flag((string)fl[k][0]); e.FindPropertyRelative("state").enumValueIndex = (bool)fl[k][1] ? 0 : 1; }
    r.FindPropertyRelative("conditions").arraySize = 0; }
  so.ApplyModifiedPropertiesWithoutUndo(); };
System.Action<UnityEngine.GameObject, float, float> Range = (g, w, h) => { var b = g.GetComponent<UnityEngine.BoxCollider2D>(); if (b == null) b = g.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.offset = UnityEngine.Vector2.zero; b.size = new UnityEngine.Vector2(w, h); };
System.Func<string, float, float, float, bool, string, CameraShotPoint> ShotPt = (n, x, y, zoom, outside, memo) => { var g = NewGO(evRoot, n, new UnityEngine.Vector3(x, y, 0f)); var p = g.AddComponent<CameraShotPoint>(); p.EditorSet(zoom, outside, memo); return p; };

// ---------------- シーンの演出の既定（夜の温かい部屋。扉の向こうを見ると「喪失」） ----------------
{ var so = new UnityEditor.SerializedObject(built.presentation);
  so.FindProperty("mood").objectReferenceValue = Mood("Mood_温かい日常");
  so.FindProperty("lightPreset").objectReferenceValue = LightP("Light_夜");
  so.ApplyModifiedPropertiesWithoutUndo(); }
// BGM：眠りの場面は曲なし（足音・銃声・揺れだけ）
{ var so = new UnityEditor.SerializedObject(built.bgm); so.FindProperty("defaultClip").objectReferenceValue = null; so.FindProperty("effectProfile").objectReferenceValue = null; so.ApplyModifiedPropertiesWithoutUndo(); }

// ---------------- 出現位置（ベッドの脇。眠っている間は絵を隠す） ----------------
var spawnPos = new UnityEngine.Vector3(5.0f, 5.6f, 0f);
built.spawn.position = spawnPos;
foreach (var n in new[]{ "Spawner/PlayerPartySpawner/NoahSpaenPoint", "Spawner/PlayerPartySpawner/SigleSpawnPoint" }) { var g = UnityEngine.GameObject.Find(n); if (g != null) g.transform.position = spawnPos; }

// ---------------- 場所の色味 ----------------
{ var t = Box(objs, "場所の色味：休む部屋（ランプの温かさ）", 5.5f, 6f, 7.6f, 6.6f).gameObject.AddComponent<AreaTone>(); SetProp(t, "color", new UnityEngine.Color(0.85f, 0.72f, 0.6f)); SetProp(t, "intensity", 0.4f); SetProp(t, "priority", 1); SetProp(t, "blendSeconds", 0.8f); }
{ var t = Box(objs, "場所の色味：暗い廊下", 12f, 6f, 6.4f, 2.4f).gameObject.AddComponent<AreaTone>(); SetProp(t, "color", new UnityEngine.Color(0.45f, 0.48f, 0.66f)); SetProp(t, "intensity", 0.12f); SetProp(t, "priority", 2); SetProp(t, "blendSeconds", 0.8f); }

// ---------------- 休む部屋：ベッド・眠るノア・毛布・小さな机と水差し・吊りランプ・窓 ----------------
var bed = Put("ベッド", 3.3f, 6.4f, null);
var sleeping = GO("眠るノア（起きるまで）", 3.3f, 7.45f, bed.transform);   // 頭が毛布の上に出る（毛布の上の端 7.5）
{ SR(sleeping, K("kari_noah_sleeping"), 122, lit); }
var blanket = GO("毛布（ゆっくり上下＝寝息）", 3.3f, 6.5f, bed.transform);
{ SR(blanket, K("kari_blanket"), 121, lit); var m = blanket.AddComponent<LoopMotion>(); m.EditorSet(LoopMotion.Kind.Shuttle, 0.03f, 0f, 3.2f, true); }
var table = Put("小さな机", 5.0f, 7.4f, null);
var jug = GO("水差し（揺れで水面が震える）", 5.0f, 7.95f, table.transform); SR(jug, K("kari_jug"), 115, lit);
var jugSurface = GO("水差しの水面", 5.0f, 8.32f, jug.transform);
var lamp = Put("ランタン（吊る・揺れる）", 7.2f, 8.9f, null);
Put("窓", 4.4f, 9.6f, null);
{ var g = GO("窓の月明かり", 4.4f, 8.2f, objs); PointLight(g, new UnityEngine.Color(0.62f, 0.72f, 1f), 0.45f, 3.0f); }
// 床のちり（揺れるたびに天井から落ちる）
var dustGo = GO("天井のちり（揺れで落ちる）", 5.5f, 8.6f, objs);
var dust = dustGo.AddComponent<UnityEngine.ParticleSystem>();
{ dust.Stop(true, UnityEngine.ParticleSystemStopBehavior.StopEmittingAndClear);
  var main = dust.main; main.playOnAwake = false; main.loop = false; main.startLifetime = 1.6f; main.startSpeed = 0f; main.startSize = 0.06f; main.gravityModifier = 0.12f; main.simulationSpace = UnityEngine.ParticleSystemSimulationSpace.World; main.startColor = new UnityEngine.Color(0.9f, 0.85f, 0.75f, 0.8f); main.maxParticles = 200;
  var em = dust.emission; em.rateOverTime = 0f;
  var sh = dust.shape; sh.enabled = true; sh.shapeType = UnityEngine.ParticleSystemShapeType.Box; sh.scale = new UnityEngine.Vector3(6f, 0.2f, 0f);
  var pr = dustGo.GetComponent<UnityEngine.ParticleSystemRenderer>(); pr.sharedMaterial = (UnityEngine.Material)A("Assets/Resources/Presentation/Materials/Mat_Weather_Unlit.mat"); pr.sortingOrder = 140; }

// ---------------- 廊下の突き当たり：作業場の扉と、隙間から漏れる光 ----------------
var door = GO("作業場の扉（閉じている）", 14.75f, 6.1f, objs);
{ var r = SR(door, Spr("Assets/Images/Mapchip/Kabe.1.png"), 100, lit); r.color = new UnityEngine.Color(0.42f, 0.3f, 0.22f); door.transform.localScale = new UnityEngine.Vector3(0.35f, 2.0f, 1f); }
{ var g = GO("扉の隙間の光", 14.5f, 6.0f, objs); var l = PointLight(g, new UnityEngine.Color(1f, 0.82f, 0.55f), 0.9f, 1.8f); g.AddComponent<LightFlicker>(); }

// ---------------- 構図 ----------------
var shotBed = ShotPt("構図：眠るノア（定点）", 4.2f, 6.6f, 1.25f, false, "ベッドと水差し・ランプが一緒に入る");
var shotDoor = ShotPt("構図：扉の前に残る", 13.0f, 6.0f, 1.0f, false, "ノアが画面の左へ出ていくのを、扉の前から見送る");

// ---------------- 眠り → 揺れで目を覚ます（1 回だけ） ----------------
var arrive = room.transform.Find("着いたとき（使うなら表示する）").gameObject; arrive.name = "着いたとき（眠り → 揺れで目を覚ます）"; arrive.SetActive(true);
foreach (var c in arrive.GetComponents<EventAction>()) UnityEngine.Object.DestroyImmediate(c);
{ var st = arrive.GetComponent<SceneStartEvent>(); var so = new UnityEditor.SerializedObject(st); CondF(so, "condition", new[]{ new object[]{ "Flag_2R_Woke", false } }); so.FindProperty("delay").floatValue = 0f; so.FindProperty("startDark").boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); }
{ var a = arrive.AddComponent<ScreenFadeEventAction>(); SetProp(a, "type", 0); SetProp(a, "duration", 0f); SetProp(a, "waitUntilDone", true); }
arrive.AddComponent<CharacterVisibleEventAction>().EditorSet(CharacterVisibleEventAction.Who.Noah, false);
arrive.AddComponent<HearingEventAction>().EditorSet(HearingEventAction.Kind.Clear, 0f, false);
MapStagingMenu.Shots(arrive, false, 0f, MapStagingMenu.Shot(shotBed, 0.01f, 0f, PresentationCurve.Linear, 0f));
AddWait(arrive, 1.0f);
{ var a = arrive.AddComponent<ScreenFadeEventAction>(); SetProp(a, "type", 1); SetProp(a, "duration", 3.0f); SetProp(a, "waitUntilDone", true); }
AddWait(arrive, 1.6f);
Se(arrive, A("Assets/SE/仮/Se_kari_far_steps.asset"));      // 遠くの足音（プレイヤーにだけ聞こえる）
AddWait(arrive, 2.6f);
Se(arrive, A("Assets/SE/SE-04_Bang/Se_bang_sigul_attack.asset"));   // 銃声。ノアは起きない
AddWait(arrive, 2.0f);
{ var v = arrive.AddComponent<VibrateEventAction>();
  v.EditorSet(new System.Collections.Generic.List<UnityEngine.Transform>{ jug.transform, lamp.transform, blanket.transform },
    new System.Collections.Generic.List<UnityEngine.Transform>{ jugSurface.transform },
    new System.Collections.Generic.List<UnityEngine.ParticleSystem>{ dust }, 4, 0.8f, 0.015f, 0.05f); }
arrive.AddComponent<HearingEventAction>().EditorSet(HearingEventAction.Kind.Muffled, 1.2f, false);   // ここからノアの耳
AddWait(arrive, 0.8f);
Show(arrive, null, new[]{ sleeping });
arrive.AddComponent<CharacterVisibleEventAction>().EditorSet(CharacterVisibleEventAction.Who.Noah, true);
{ var a = arrive.AddComponent<FaceDirectionEventAction>(); SetProp(a, "who", 0); SetProp(a, "direction", 3); }
AddWait(arrive, 0.6f);
MapStagingMenu.Shots(arrive, true, 1.6f);
SetF(arrive, "Flag_2R_Woke", true);
// 起きたあと（ロード・入り直し）：眠るノアは隠したまま、こもった音
React("眠るノア：起きたら消える", new[]{ new object[]{ "Flag_2R_Woke", true } }, null, new[]{ sleeping });

// ---------------- 扉の向こうを見る → 歩き去る → 暗転のまま止まる ----------------
var sSee = Seq("扉の向こう（1 枚絵・喪失・歩き去る）", true);
{ var a = sSee.AddComponent<FaceDirectionEventAction>(); SetProp(a, "who", 0); SetProp(a, "direction", 3); }
AddWait(sSee, 0.6f);
sSee.AddComponent<TimeFlowEventAction>().EditorSet(TimeFlowEventAction.Kind.Mute, 0.4f, 1f, true);
{ var a = sSee.AddComponent<StillShowEventAction>(); SetProp(a, "sprite", Spr("Assets/Images/UI/Still/still_test_placeholder.png")); SetProp(a, "fadeSeconds", 1.2f);
  SetProp(a, "motion", (int)StillView.Motion.ZoomIn); SetProp(a, "motionSeconds", 6f); SetProp(a, "closeMode", 1); SetProp(a, "showSeconds", 4.5f); SetProp(a, "closeSeconds", 1.5f);
  SetProp(a, "holdCinemaBars", false); SetProp(a, "waitUntilDone", false); }
{ var a = sSee.AddComponent<MoodChangeEventAction>(); SetProp(a, "preset", Mood("Mood_喪失")); SetProp(a, "seconds", 4.0f); }
AddWait(sSee, 6.2f);
MapStagingMenu.Shots(sSee, false, 0f, MapStagingMenu.Shot(shotDoor, 0.6f, 0f, PresentationCurve.Smooth, 0f));
{ var a = sSee.AddComponent<FaceDirectionEventAction>(); SetProp(a, "who", 0); SetProp(a, "direction", 2); }
AddWait(sSee, 0.8f);
{ var a = sSee.AddComponent<MoveObjectEventAction>(); SetProp(a, "targetKind", 1); SetProp(a, "type", 1); SetProp(a, "offset", new UnityEngine.Vector2(-7.5f, 0f)); SetProp(a, "duration", 5.5f); SetProp(a, "ease", 0); SetProp(a, "waitUntilDone", false); }
AddWait(sSee, 3.4f);
{ var a = sSee.AddComponent<ScreenFadeEventAction>(); SetProp(a, "type", 0); SetProp(a, "duration", 2.6f); SetProp(a, "waitUntilDone", true); }
SetF(sSee, "Flag_2R_Done", true);
sSee.AddComponent<AutoSaveEventAction>();
AddWait(sSee, 100000f);   // 暗転のまま止まる（12-01 ユーザーの指示）
{ var exa = GO("扉を調べる", 14.0f, 5.6f, null);
  Inter(exa, "2R_Door", 0, new[]{ new object[]{ "起きたあと・まだ見ていない", sSee, new[]{ new object[]{ "Flag_2R_Woke", true }, new object[]{ "Flag_2R_Done", false } } } }, "調べる");
  Range(exa, 1.0f, 1.6f); }

// ---------------- 見たあとにロードしたら：暗転のまま止まる ----------------
{ var g = GO("見たあと（ロード）：暗転のまま", 5f, 5f, evRoot); var st = g.AddComponent<SceneStartEvent>(); MakeSeq(g, true);
  var so = new UnityEditor.SerializedObject(st); CondF(so, "condition", new[]{ new object[]{ "Flag_2R_Done", true } }); so.FindProperty("startDark").boolValue = true; so.ApplyModifiedPropertiesWithoutUndo();
  var seqField = st.GetType().GetField("sequence", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
  if (seqField != null) { seqField.SetValue(st, g.GetComponent<EventSequence>()); UnityEditor.EditorUtility.SetDirty(st); }
  { var a = g.AddComponent<ScreenFadeEventAction>(); SetProp(a, "type", 0); SetProp(a, "duration", 0f); SetProp(a, "waitUntilDone", true); }
  AddWait(g, 100000f); }
// 起きたあとにロード（扉を見る前）：音はこもったまま
{ var g = GO("起きたあと（ロード）：こもった音", 5f, 5f, evRoot); var st = g.AddComponent<SceneStartEvent>(); MakeSeq(g, false);
  var so = new UnityEditor.SerializedObject(st); CondF(so, "condition", new[]{ new object[]{ "Flag_2R_Woke", true }, new object[]{ "Flag_2R_Done", false } }); so.ApplyModifiedPropertiesWithoutUndo();
  var seqField = st.GetType().GetField("sequence", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
  if (seqField != null) { seqField.SetValue(st, g.GetComponent<EventSequence>()); UnityEditor.EditorUtility.SetDirty(st); }
  g.AddComponent<HearingEventAction>().EditorSet(HearingEventAction.Kind.Muffled, 0f, false); }

var bs = MapchipSceneBuilder.BuildAndSave(built);
Log.Append("rebuilt: ").Append(bs).Append("\n");
foreach (var c in RoomChecks.Check(room.GetComponent<Room>())) if (c.level != RoomChecks.Level.Ok) Log.Append("check ").Append(c.level).Append(": ").Append(c.text).Append("\n");
return Log.ToString();
