// S06「水の部屋」（Stage1_4E。T字通路の東の部屋）：Docs/シーン制作プラン_S05_S06_S16.md 段階 2。
// 暗い洗い場で、ハーモニカの音楽生物が泣いている（泣き声はプレイヤーにだけ聞こえる。ノアは水たまりの震えで気づく）→ こする（繰り返し 6 回）→ 汚れが少しずつ抜ける → 泣き止む → 「(、、、)」
// → 直しきらずに出る（出口の手前で、後ろで一度だけ光る）。部屋は小さく（洗い場 9×7・通路 4。12-01 ユーザーの指示「部屋や廊下が大きすぎる」）
// 先に scenes_kari_assets を流しておく。何度流しても同じ（中身は作り直す）
// @helpers
const string ScenePath = "Assets/Scenes/Stage1_4E.unity";
const string Id = "Stage1_4E";
const int MW = 18, MH = 12;
var built = MapchipSceneBuilder.Create(ScenePath, Id, "水の部屋", MW, MH);
Log.Append(built.log).Append("\n");
var scene = built.scene; var room = built.room; var plan = built.plan;

// ---------------- フラグ ----------------
foreach (var f in new[]{
  new[]{ "Flag_4E_Entered", "水の部屋：入った" },
  new[]{ "Flag_4E_Washed", "水の部屋：ハーモニカの音楽生物を洗った（泣き止んだ）" },
  new[]{ "Flag_4E_GlowSeen", "水の部屋：出口の手前で、後ろで一度だけ光るのを見た" } }) {
  string path = "Assets/Data/Flags/" + f[0] + ".asset"; var a = UnityEditor.AssetDatabase.LoadAssetAtPath<GameFlag>(path);
  if (a == null) { a = UnityEngine.ScriptableObject.CreateInstance<GameFlag>(); UnityEditor.AssetDatabase.CreateAsset(a, path); }
  SetProp(a, "id", f[0]); SetProp(a, "memo", f[1]); SetProp(a, "saved", true); }
UnityEditor.AssetDatabase.SaveAssets();

// ---------------- 設計図 ----------------
var pRoom = UnityEditor.AssetDatabase.LoadAssetAtPath<PlanTile>("Assets/Images/Mapchip/設計図/設計図_部屋の床.asset");
var pDoor = UnityEditor.AssetDatabase.LoadAssetAtPath<PlanTile>("Assets/Images/Mapchip/設計図/設計図_扉.asset");
plan.plan.ClearAllTiles(); plan.pilePlan.ClearAllTiles();
System.Action<int, int, int, int, PlanTile> Cells = (x0, x1, y0, y1, t) => { for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) plan.plan.SetTile(new UnityEngine.Vector3Int(x, y, 0), t); };
Cells(1, 1, 4, 5, pDoor);         // 西の端＝T字通路への出口
Cells(2, 5, 4, 5, pRoom);         // 細い通路（4 マス）
Cells(6, 14, 2, 8, pRoom);        // 洗い場（9×7）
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

// ---------------- シーンの演出の既定（冷たい青。色は戻らない＝救いきらない） ----------------
{ var so = new UnityEditor.SerializedObject(built.presentation);
  so.FindProperty("mood").objectReferenceValue = Mood("Mood_夜・一人");
  so.FindProperty("lightPreset").objectReferenceValue = LightP("Light_塔の中の暗がり");
  so.ApplyModifiedPropertiesWithoutUndo(); }

// ---------------- 出現位置（西の通路の端） ----------------
var spawnPos = new UnityEngine.Vector3(3.4f, 5.2f, 0f);   // 足元 y4.6。出口（x1.0〜1.6）に足が触れない
built.spawn.position = spawnPos;
foreach (var n in new[]{ "Spawner/PlayerPartySpawner/NoahSpaenPoint", "Spawner/PlayerPartySpawner/SigleSpawnPoint" }) { var g = UnityEngine.GameObject.Find(n); if (g != null) g.transform.position = spawnPos; }

// ---------------- 暗さ：場所の色味（ほとんど真っ暗）＋ノアはランタンを持つ ----------------
{ var t = Box(objs, "場所の色味：通路", 3.5f, 5f, 4.4f, 2.4f).gameObject.AddComponent<AreaTone>(); SetProp(t, "color", new UnityEngine.Color(0.5f, 0.6f, 0.85f)); SetProp(t, "intensity", 0.08f); SetProp(t, "priority", 2); SetProp(t, "blendSeconds", 0.8f); }
{ var t = Box(objs, "場所の色味：洗い場（冷たい青）", 10.5f, 5.5f, 9.6f, 7.6f).gameObject.AddComponent<AreaTone>(); SetProp(t, "color", new UnityEngine.Color(0.55f, 0.66f, 0.92f)); SetProp(t, "intensity", 0.12f); SetProp(t, "priority", 1); SetProp(t, "blendSeconds", 0.8f); }
{ var b = Box(objs, "ランタンを持つ範囲（部屋全体）", 8f, 5.5f, 14f, 8f); var la = b.gameObject.AddComponent<LanternArea>(); SetProp(la, "sprite", Spr("Assets/Images/Mapchip/Ranpu.1.png")); SetProp(la, "radius", 3.0f); }

// ---------------- 物：便器 2・洗面台・水たまり 3・手前の管 ----------------
Put("便器", 7.3f, 7.7f, null); Put("便器", 8.7f, 7.7f, null);
Put("洗面台", 12.4f, 7.7f, null);
var puddles = new System.Collections.Generic.List<UnityEngine.Transform>();
foreach (var p in new[]{ new[]{8.6f, 3.6f}, new[]{10.9f, 5.0f}, new[]{12.6f, 3.2f} }) { var g = Put("水たまり", p[0], p[1], null); var ring = GO("輪の中心", p[0], p[1] + 0.2f, g.transform); puddles.Add(ring.transform); }
Put("手前の管", 10.2f, 2.1f, null);
var lamp = Put("ランタン（吊る・揺れる）", 10.6f, 8.9f, null);
var lampLights = new System.Collections.Generic.List<UnityEngine.Rendering.Universal.Light2D>(lamp.GetComponentsInChildren<UnityEngine.Rendering.Universal.Light2D>(true));
foreach (var l in lampLights) { l.intensity = 0.35f; l.pointLightOuterRadius = 2.2f; }

// ---------------- ハーモニカの音楽生物（洗面台の陰）と涙 ----------------
const float HX = 14.1f, HY = 7.0f;   // 洗面台の脇の奥（ノアが手前から近づいて重ならない）
var harm = GO("ハーモニカの音楽生物", HX, HY, null);
var harmBody = GO("絵", HX, HY, harm.transform); SR(harmBody, K("kari_harmonica_clean"), 100, lit);
{ var cr = harmBody.AddComponent<ColorRestoreTarget>(); SetProp(cr, "source", 2); SetProp(cr, "valueName", "4E_こすった"); SetProp(cr, "valueMax", 6f);
  SetProp(cr, "frozenColor", new UnityEngine.Color(0.52f, 0.56f, 0.32f)); SetProp(cr, "seconds", 0.6f); }
var tears = GO("涙", HX, HY, harm.transform);
{ var t1 = GO("涙 1", HX - 0.22f, HY + 0.26f, tears.transform); SR(t1, K("kari_drop"), 101, lit).color = new UnityEngine.Color(0.7f, 0.85f, 1f, 0.9f);
  var t2 = GO("涙 2", HX + 0.2f, HY + 0.24f, tears.transform); SR(t2, K("kari_drop"), 101, lit).color = new UnityEngine.Color(0.7f, 0.85f, 1f, 0.9f); }
React("涙：洗ったら消える", new[]{ new object[]{ "Flag_4E_Washed", true } }, null, new[]{ tears });

// 泣き声（プレイヤーにだけ聞こえる）→ 水たまりが震える・ランプがゆらぐ・本人と涙が震える。洗うと止む
{ var vs = harm.AddComponent<VisibleSound>();
  var stops = new System.Collections.Generic.List<GameCondition>{ FlagOn("Flag_4E_Washed") };
  vs.EditorSet((SeData)A("Assets/SE/仮/Se_kari_cry_harmonica.asset"), 10f, 4f, new System.Collections.Generic.List<float>{ 0.3f, 1.6f, 2.9f }, puddles,
    new System.Collections.Generic.List<UnityEngine.Transform>{ harmBody.transform, tears.transform }, lampLights, stops); }
// 水滴（音なしの小さな輪。天井の管から落ちる）
{ var drip = GO("水滴（天井の管から）", 10.5f, 4.5f, objs); var vs = drip.AddComponent<VisibleSound>();
  vs.EditorSet(null, 1f, 2.3f, new System.Collections.Generic.List<float>{ 0.4f, 1.5f }, new System.Collections.Generic.List<UnityEngine.Transform>{ puddles[0], puddles[2] },
    new System.Collections.Generic.List<UnityEngine.Transform>(), new System.Collections.Generic.List<UnityEngine.Rendering.Universal.Light2D>(), new System.Collections.Generic.List<GameCondition>());
  SetProp(vs, "ringRadius", 0.3f); }

// ---------------- 手の動作「こする」（繰り返し 6 回） ----------------
var gesturePath = "Assets/Resources/Presentation/Gesture/Gesture_こする.asset";
var gesture = UnityEditor.AssetDatabase.LoadAssetAtPath<GesturePreset>(gesturePath);
if (gesture == null) { gesture = UnityEngine.ScriptableObject.CreateInstance<GesturePreset>(); UnityEditor.AssetDatabase.CreateAsset(gesture, gesturePath); }
{ var so = new UnityEditor.SerializedObject(gesture);
  so.FindProperty("memo").stringValue = "S06：ハーモニカの音楽生物を手でこすって洗う（繰り返し）";
  so.FindProperty("kind").enumValueIndex = (int)GesturePreset.Kind.Repeat; so.FindProperty("key").enumValueIndex = 0;
  so.FindProperty("count").intValue = 6; so.FindProperty("repeatInterval").floatValue = 0.4f;
  so.FindProperty("look").enumValueIndex = (int)GesturePreset.Look.None; so.FindProperty("prompt").stringValue = "[E] 何度も押して こする"; so.FindProperty("shake").floatValue = 0.03f;
  so.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(gesture); UnityEditor.AssetDatabase.SaveAssets(); }

// ---------------- 着いたとき（1 回だけ）：右を向いて、少し待つだけ（部屋に語らせる） ----------------
var arrive = room.transform.Find("着いたとき（使うなら表示する）").gameObject; arrive.name = "着いたとき（1 回だけ）"; arrive.SetActive(true);
foreach (var c in arrive.GetComponents<EventAction>()) UnityEngine.Object.DestroyImmediate(c);
{ var st = arrive.GetComponent<SceneStartEvent>(); var so = new UnityEditor.SerializedObject(st); CondF(so, "condition", new[]{ new object[]{ "Flag_4E_Entered", false } }); so.FindProperty("delay").floatValue = 0.4f; so.ApplyModifiedPropertiesWithoutUndo(); }
{ var a = arrive.AddComponent<FaceDirectionEventAction>(); SetProp(a, "who", 0); SetProp(a, "direction", 3); }
AddWait(arrive, 0.8f);
SetF(arrive, "Flag_4E_Entered", true);
arrive.AddComponent<AutoSaveEventAction>();

// ---------------- 洗う ----------------
var shotNear = ShotPt("構図：ハーモニカとノア", HX - 0.9f, HY - 0.2f, 1.45f, false, "ノアの背中ごしに、泣いている音楽生物");
var everyRub = Seq("こするたび（音）", false); Se(everyRub, A("Assets/SE/仮/Se_kari_rub.asset"));
var sWash = Seq("ハーモニカを洗う", true);
{ var a = sWash.AddComponent<FaceDirectionEventAction>(); SetProp(a, "who", 0); SetProp(a, "direction", 3); }
MapStagingMenu.Shots(sWash, false, 0f, MapStagingMenu.Shot(shotNear, 1.0f, 0.2f, PresentationCurve.Smooth, 0f));
{ var a = sWash.AddComponent<GestureEventAction>(); SetProp(a, "preset", gesture); SetProp(a, "countValue", "4E_こすった"); SetProp(a, "everyCount", everyRub.GetComponent<EventSequence>());
  var so = new UnityEditor.SerializedObject(a); var st = so.FindProperty("shakeTargets"); st.arraySize = 1; st.GetArrayElementAtIndex(0).objectReferenceValue = harmBody.transform; so.ApplyModifiedPropertiesWithoutUndo(); }
{ var a = sWash.AddComponent<PresentationValueEventAction>(); SetProp(a, "valueName", "4E_こすった"); SetProp(a, "mode", 1); SetProp(a, "value", 6f); SetProp(a, "save", true); }
SetF(sWash, "Flag_4E_Washed", true);          // 泣き声と揺れがゆっくり止む
AddWait(sWash, 2.0f);
Se(sWash, A("Assets/SE/仮/Se_kari_one_note.asset"));
AddWait(sWash, 1.2f);
AddTalk(sWash, Dlg("Scenario_F1", "F1_4E_Noah"));
SetF(sWash, "Flag_TC_EastPipeOn", true);
MapStagingMenu.Shots(sWash, true, 1.8f);
sWash.AddComponent<AutoSaveEventAction>();
{ var exa = GO("ハーモニカを調べる", HX - 0.5f, HY - 0.8f, null);
  Inter(exa, "4E_Harmonica", 0, new[]{ new object[]{ "まだ洗っていない", sWash, new[]{ new object[]{ "Flag_4E_Washed", false } } } }, "調べる");
  Range(exa, 1.6f, 1.0f);
  React("ハーモニカを調べる：洗ったら消す", new[]{ new object[]{ "Flag_4E_Washed", true } }, null, new[]{ exa }); }

// ---------------- 去るとき：出口の手前で、後ろで一度だけ光る ----------------
{ var g = GO("一度だけ光る（通路に入ったら）", 4.6f, 5.0f, null);
  var s = Seq("後ろで一度だけ光る", false);
  { var a = s.AddComponent<RippleEventAction>(); SetProp(a, "preset", Ripple("Ripple_小さな光")); SetProp(a, "center", 0); SetProp(a, "target", harm.transform); }
  SetF(s, "Flag_4E_GlowSeen", true);
  Inter(g, "4E_Glow", 1, new[]{ new object[]{ "洗ったあと・まだ見ていない", s, new[]{ new object[]{ "Flag_4E_Washed", true }, new object[]{ "Flag_4E_GlowSeen", false } } } }, null);
  Range(g, 0.6f, 2.0f); }

// ---------------- 出口（西の端 → T字通路の東の出口の前） ----------------
{ var g = GO("西の出口（T字通路へ戻る）", 1.3f, 5f, null); var s = Seq("西の出口：T字通路へ", true);
  var a = s.AddComponent<SceneChangeEventAction>(); SetProp(a, "sceneName", "Stage1_4"); SetProp(a, "spawnPointId", "FromEastRoom");
  Inter(g, "4E_Exit", 1, new[]{ new object[]{ "いつでも", s, null } }, null); Range(g, 0.6f, 2.0f); }

var bs = MapchipSceneBuilder.BuildAndSave(built);
Log.Append("rebuilt: ").Append(bs).Append("\n");
foreach (var c in RoomChecks.Check(room.GetComponent<Room>())) if (c.level != RoomChecks.Level.Ok) Log.Append("check ").Append(c.level).Append(": ").Append(c.text).Append("\n");
return Log.ToString();
