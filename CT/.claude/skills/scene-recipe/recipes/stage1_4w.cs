// S05「止まった歌の部屋」（Stage1_4W。T字通路の西の部屋）：Docs/シーン制作プラン_S05_S06_S16.md 段階 1。
// マップチップのシーンの型（MapchipSceneBuilder）で作り、設計図を塗って、中身（部品 3 つ・はめる・調律・歌う・シグル）を組む。何度流しても同じ（中身は作り直す）
// 先に scenes_kari_assets（仮の絵と音）・mapchip_sound_depth（仮の歌）を流しておく
// @helpers
const string ScenePath = "Assets/Scenes/Stage1_4W.unity";
const string Id = "Stage1_4W";
const int MW = 22, MH = 16;   // 12-01 ユーザーの指示「部屋や廊下が大きすぎる」→ 部屋は画面（約 14×11 マス）に収まる 12×9、通路は 5 マス
var built = MapchipSceneBuilder.Create(ScenePath, Id, "止まった歌の部屋", MW, MH);
Log.Append(built.log).Append("\n");
var scene = built.scene; var room = built.room; var plan = built.plan;

// ---------------- フラグ ----------------
foreach (var f in new[]{
  new[]{ "Flag_4W_Entered", "止まった歌の部屋：入った（シグルがついてきて壁にもたれた）" },
  new[]{ "Flag_4W_NeedParts", "止まった歌の部屋：音楽生物を調べて、部品が足りないと分かった（集める物の枠を出す）" },
  new[]{ "Flag_4W_Part1", "止まった歌の部屋：部品 1（本棚の歯車）を拾った" },
  new[]{ "Flag_4W_Part2", "止まった歌の部屋：部品 2（がれきの下のばね）を拾った" },
  new[]{ "Flag_4W_Part3", "止まった歌の部屋：部品 3（管のそばの鐘の舌）を拾った" },
  new[]{ "Flag_4W_Fixed", "止まった歌の部屋：音楽生物を直した（歌う・色が戻る）" },
  new[]{ "Flag_4W_SigleLeft", "止まった歌の部屋：直したあと、シグルが先に出ていった" } }) {
  string path = "Assets/Data/Flags/" + f[0] + ".asset"; var a = UnityEditor.AssetDatabase.LoadAssetAtPath<GameFlag>(path);
  if (a == null) { a = UnityEngine.ScriptableObject.CreateInstance<GameFlag>(); UnityEditor.AssetDatabase.CreateAsset(a, path); }
  SetProp(a, "id", f[0]); SetProp(a, "memo", f[1]); SetProp(a, "saved", true); }
UnityEditor.AssetDatabase.SaveAssets();

// ---------------- 設計図（塗り直す） ----------------
var pRoom = UnityEditor.AssetDatabase.LoadAssetAtPath<PlanTile>("Assets/Images/Mapchip/設計図/設計図_部屋の床.asset");
var pDoor = UnityEditor.AssetDatabase.LoadAssetAtPath<PlanTile>("Assets/Images/Mapchip/設計図/設計図_扉.asset");
plan.plan.ClearAllTiles(); plan.pilePlan.ClearAllTiles();
System.Action<int, int, int, int, PlanTile> Cells = (x0, x1, y0, y1, t) => { for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) plan.plan.SetTile(new UnityEngine.Vector3Int(x, y, 0), t); };
Cells(3, 14, 3, 11, pRoom);                                    // 丸く開けた部屋（12×9。画面に収まる）
foreach (var c in new[]{ new[]{3,3}, new[]{14,3}, new[]{3,11}, new[]{14,11} })
  plan.plan.SetTile(new UnityEngine.Vector3Int(c[0], c[1], 0), null);   // 角を落として丸く
Cells(15, 19, 5, 6, pRoom);                                   // 暗く狭い通路（幅 2・長さ 5）
Cells(20, 20, 5, 6, pDoor);                                   // 東の端＝T字通路への出口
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

// ---------------- シーンの演出の既定（色が抜けた灰色 → 直すと色が戻る） ----------------
{ var so = new UnityEditor.SerializedObject(built.presentation);
  so.FindProperty("mood").objectReferenceValue = Mood("Mood_喪失");
  so.FindProperty("lightPreset").objectReferenceValue = LightP("Light_塔の中の暗がり");
  so.FindProperty("restoredMood").objectReferenceValue = Mood("Mood_通常");
  so.FindProperty("restoredLight").objectReferenceValue = LightP("Light_塔の中の暗がり");
  so.ApplyModifiedPropertiesWithoutUndo(); }

// ---------------- 出現位置（東の通路の端）・直接再生の位置 ----------------
var spawnPos = new UnityEngine.Vector3(18.6f, 6.2f, 0f);   // 足元は 0.6 下＝y5.6（通路の歩ける所 y5〜6.4 の中）。出口（x28.4〜）に足が触れない
built.spawn.position = spawnPos;
foreach (var n in new[]{ "Spawner/PlayerPartySpawner/NoahSpaenPoint", "Spawner/PlayerPartySpawner/SigleSpawnPoint" }) { var g = UnityEngine.GameObject.Find(n); if (g != null) g.transform.position = spawnPos; }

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

// ---------------- 場所の色味（通路は暗く、部屋は少し明るい） ----------------
{ var t = Box(objs, "場所の色味：暗く狭い通路", 17.5f, 6f, 5.6f, 2.4f).gameObject.AddComponent<AreaTone>(); SetProp(t, "color", new UnityEngine.Color(0.5f, 0.52f, 0.7f)); SetProp(t, "intensity", 0.14f); SetProp(t, "priority", 2); SetProp(t, "blendSeconds", 0.8f); }
{ var t = Box(objs, "場所の色味：部屋", 8.5f, 7f, 12.6f, 9.6f).gameObject.AddComponent<AreaTone>(); SetProp(t, "color", new UnityEngine.Color(0.62f, 0.62f, 0.78f)); SetProp(t, "intensity", 0.42f); SetProp(t, "priority", 1); SetProp(t, "blendSeconds", 0.8f); }

// ---------------- 通路：吊りランタン 2 つ（暖かい小さな明かりで、行く先を細く照らす） ----------------
Put("ランタン（吊る・揺れる）", 18.4f, 7.4f, null); Put("ランタン（吊る・揺れる）", 16.0f, 7.4f, null);

// ---------------- 主役：台座の上の音楽生物と、崩れた天井から落ちる光だまり ----------------
const float CX = 8.5f, CY = 7.0f;
var pedestal = Put("台座", CX, CY, null); pedestal.name = "台座（音楽生物）";
var creature = GO("音楽生物", CX, CY + 0.5f, pedestal.transform);
var crBroken = GO("壊れた姿", CX, CY + 0.5f, creature.transform); var crBrokenSr = SR(crBroken, K("kari_creature_broken"), 120, lit);
var crFixed = GO("直った姿", CX, CY + 0.5f, creature.transform); SR(crFixed, K("kari_creature_fixed"), 120, lit); crFixed.SetActive(false);
// 息づかい（壊れていても、かすかに明滅する光）
{ var g = GO("息づかい（かすかな光）", CX, CY + 1.0f, creature.transform); var l = PointLight(g, new UnityEngine.Color(0.85f, 0.9f, 1f), 0.35f, 1.3f); g.AddComponent<LightFlicker>(); }
// 光だまり（床の薄い光の絵＋上から落ちる光）
{ var g = GO("光だまり（床）", CX, CY - 0.6f, objs); var r = SR(g, K("kari_light_pool"), 2, unlit); g.transform.localScale = new UnityEngine.Vector3(1.4f, 1.4f, 1f); r.color = new UnityEngine.Color(1f, 0.95f, 0.85f, 0.85f);
  var lg = GO("光だまり（崩れた天井からの光）", CX, CY + 0.6f, objs); PointLight(lg, new UnityEngine.Color(0.92f, 0.94f, 1f), 0.9f, 3.6f); }
// 崩れた天井のかけら（台座のまわりに散らす）
foreach (var p in new[]{ new[]{6.6f, 6.0f}, new[]{10.6f, 6.4f}, new[]{7.4f, 9.2f}, new[]{11.2f, 8.6f}, new[]{5.8f, 8.0f} }) Put("がれき", p[0], p[1], null);
// 部屋の奥：本棚 2 つ・歯車
var shelf1 = Put("本棚", 4.6f, 10.3f, null); Put("本棚", 6.8f, 10.3f, null);
Put("歯車（転がる）", 11.6f, 4.4f, null); Put("歯車（転がる）", 4.8f, 4.8f, null);

// ---------------- 奥の壁の管（直すと光が走って、通路から T字通路へ） ----------------
{ var old = plan.transform.Find("奥の壁の管（つながる。直すと光が走る）"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject); }
var pipeGo = new UnityEngine.GameObject("奥の壁の管（つながる。直すと光が走る）"); pipeGo.transform.SetParent(plan.transform, false);
var pipeTm = pipeGo.AddComponent<UnityEngine.Tilemaps.Tilemap>(); var pipeR = pipeGo.AddComponent<UnityEngine.Tilemaps.TilemapRenderer>(); pipeR.sharedMaterial = lit; pipeR.sortingOrder = 5;
var pipeTile = (UnityEngine.Tilemaps.TileBase)A("Assets/Images/Mapchip/配管（つながる）.asset");
for (int x = 5; x <= 15; x++) pipeTm.SetTile(new UnityEngine.Vector3Int(x, 13, 0), pipeTile);
for (int y = 8; y <= 12; y++) pipeTm.SetTile(new UnityEngine.Vector3Int(15, y, 0), pipeTile);
for (int x = 16; x <= 20; x++) pipeTm.SetTile(new UnityEngine.Vector3Int(x, 8, 0), pipeTile);
{ var cr = pipeGo.AddComponent<ColorRestoreTarget>(); SetProp(cr, "source", 0); var so = new UnityEditor.SerializedObject(cr); so.ApplyModifiedPropertiesWithoutUndo();
  var f = cr.GetType().GetField("conditions", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); f.SetValue(cr, new System.Collections.Generic.List<GameCondition>{ FlagOn("Flag_4W_Fixed") }); UnityEditor.EditorUtility.SetDirty(cr); }
var flow = pipeGo.AddComponent<PipeFlow>();
{ var st = GO("管を伝う光の始まり（音楽生物の真上）", CX, 13f, objs); var f = flow.GetType().GetField("startPoint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); f.SetValue(flow, st.transform);
  var c = flow.GetType().GetField("conditions", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); c.SetValue(flow, new System.Collections.Generic.List<GameCondition>{ FlagOn("Flag_4W_Fixed") });
  var iv = flow.GetType().GetField("interval", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); iv.SetValue(flow, 3.0f); UnityEditor.EditorUtility.SetDirty(flow); }

// ---------------- 歌（直したら、その場で歌う。光が脈打つ） ----------------
{ var lg = GO("歌の光（脈打つ）", CX, CY + 1.2f, creature.transform); var l = PointLight(lg, new UnityEngine.Color(1f, 0.82f, 0.55f), 0f, 2.4f);
  var song = creature.AddComponent<WorldSong>(); song.EditorSet((SeData)A("Assets/SE/仮/Se_kari_song_1.asset"), WorldSong.Source.Condition, 0f, 8f, 0f, l);
  song.EditorConditions.Add(FlagOn("Flag_4W_Fixed")); }

// ---------------- 部品 3 つ（弱く光る。拾うと枠が埋まる） ----------------
var parts = new[]{
  new object[]{ "部品 1：本棚の歯車", "kari_part_gear", 4.6f, 11.15f, 4.6f, 9.6f, "Flag_4W_Part1" },
  new object[]{ "部品 2：がれきの下のばね", "kari_part_spring", 12.8f, 4.6f, 12.8f, 4.9f, "Flag_4W_Part2" },
  new object[]{ "部品 3：管のそばの鐘の舌", "kari_part_clapper", 12.4f, 10.6f, 12.4f, 10.4f, "Flag_4W_Part3" } };
var partIcons = new System.Collections.Generic.List<UnityEngine.Sprite>();
var partFlags = new System.Collections.Generic.List<GameFlag>();
var snap = A("Assets/SE/仮/Se_kari_snap.asset");
foreach (var p in parts) {
  string n = (string)p[0]; var g = GO(n, (float)p[2], (float)p[3], null); SR(g, K((string)p[1]), 101, lit);
  var lg = GO("弱い光", (float)p[2], (float)p[3] + 0.2f, g.transform); PointLight(lg, new UnityEngine.Color(1f, 0.85f, 0.6f), 0.55f, 0.9f); lg.AddComponent<LightFlicker>();
  if ((string)p[6] == "Flag_4W_Part2") { Put("がれき", 12.4f, 4.4f, null); Put("がれき", 13.3f, 4.7f, null); }
  var s = Seq(n + "を拾う", true); Se(s, snap); SetF(s, (string)p[6], true); Show(s, null, new[]{ g });
  var exa = GO(n + "を調べる", (float)p[4], (float)p[5], null);
  Inter(exa, "4W_" + (string)p[6], 0, new[]{ new object[]{ "まだ拾っていない", s, new[]{ new object[]{ (string)p[6], false } } } }, "拾う");
  Range(exa, 1.4f, 1.0f);
  React(n + "：拾ったら消える", new[]{ new object[]{ (string)p[6], true } }, null, new[]{ g, exa });
  partIcons.Add(K((string)p[1])); partFlags.Add(Flag((string)p[6])); }
{ var g = GO("集める物の枠（部品 3 つ）", CX, CY, objs); var v = g.AddComponent<CollectSlotsView>(); v.EditorSet(partFlags, partIcons, Flag("Flag_4W_NeedParts")); }

// ---------------- 手の動作「部品をはめる」（長押し） ----------------
var gesturePath = "Assets/Resources/Presentation/Gesture/Gesture_部品をはめる.asset";
var gesture = UnityEditor.AssetDatabase.LoadAssetAtPath<GesturePreset>(gesturePath);
if (gesture == null) { gesture = UnityEngine.ScriptableObject.CreateInstance<GesturePreset>(); UnityEditor.AssetDatabase.CreateAsset(gesture, gesturePath); }
{ var so = new UnityEditor.SerializedObject(gesture);
  so.FindProperty("memo").stringValue = "S05：壊れた音楽生物に部品をはめる（遊び方の紹介。長押し）";
  so.FindProperty("kind").enumValueIndex = (int)GesturePreset.Kind.Hold; so.FindProperty("key").enumValueIndex = 0;
  so.FindProperty("seconds").floatValue = 2.4f; so.FindProperty("release").enumValueIndex = (int)GesturePreset.Release.Return; so.FindProperty("returnSeconds").floatValue = 3f;
  so.FindProperty("look").enumValueIndex = (int)GesturePreset.Look.Ring; so.FindProperty("prompt").stringValue = "[E] 長押しで はめる"; so.FindProperty("shake").floatValue = 0.04f;
  so.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(gesture); UnityEditor.AssetDatabase.SaveAssets(); }

// ---------------- シグル（NPC。入口の壁にもたれる） ----------------
var sigle = GO("シグル（NPC。入口の壁にもたれる）", 16.4f, 5.45f, null);
{ // 絵はプレイヤーのシグルと同じ（11-20 ユーザーの指示。仮素材 sigle_npc_placeholder は使わない）
  var spawner = UnityEngine.Object.FindAnyObjectByType<PlayerPartySpawner>(); var sp = (UnityEngine.GameObject)new UnityEditor.SerializedObject(spawner).FindProperty("siglePrefab").objectReferenceValue; var psr = sp.GetComponentInChildren<UnityEngine.SpriteRenderer>();
  var r = SR(sigle, psr.sprite, 99, psr.sharedMaterial); r.sortingLayerID = psr.sortingLayerID; sigle.transform.localScale = psr.transform.lossyScale; sigle.transform.rotation = UnityEngine.Quaternion.Euler(0f, 0f, -6f); }   // 通路の手前の壁にもたれる（ノアの通り道をあける）
sigle.SetActive(false);   // はじめは隠す（見た目の切り替えは、条件を外れても元に戻さないので、出す所でだけ出す）
React("シグル：入ってから、出ていくまで", new[]{ new object[]{ "Flag_4W_Entered", true }, new object[]{ "Flag_4W_SigleLeft", false } }, new[]{ sigle }, null);

// ---------------- 直したあとの見た目（ロードしても） ----------------
React("音楽生物：直った姿", new[]{ new object[]{ "Flag_4W_Fixed", true } }, new[]{ crFixed }, new[]{ crBroken });

// ---------------- 着いたとき（1 回だけ）：シグルがついてきて壁にもたれる → 「、、お前がやれ。」 ----------------
var arrive = room.transform.Find("着いたとき（使うなら表示する）").gameObject; arrive.name = "着いたとき（1 回だけ：シグルがついてきてもたれる）"; arrive.SetActive(true);
foreach (var c in arrive.GetComponents<EventAction>()) UnityEngine.Object.DestroyImmediate(c);
{ var st = arrive.GetComponent<SceneStartEvent>(); var so = new UnityEditor.SerializedObject(st); CondF(so, "condition", new[]{ new object[]{ "Flag_4W_Entered", false } }); so.FindProperty("delay").floatValue = 0.5f; so.ApplyModifiedPropertiesWithoutUndo(); }
{ var a = arrive.AddComponent<FaceDirectionEventAction>(); SetProp(a, "who", 0); SetProp(a, "direction", 2); }
Show(arrive, new[]{ sigle }, null);   // 入ったフラグは最後に立てる（途中でセーブ・ロードしても、もう一度最初から流れる）
{ var a = arrive.AddComponent<MoveObjectEventAction>(); SetProp(a, "targetKind", 0); SetProp(a, "target", sigle.transform); SetProp(a, "type", 0); SetProp(a, "offset", new UnityEngine.Vector2(4.6f, -0.6f)); SetProp(a, "duration", 2.6f); SetProp(a, "ease", 2); SetProp(a, "waitUntilDone", true); }
{ var a = arrive.AddComponent<FaceDirectionEventAction>(); SetProp(a, "who", 0); SetProp(a, "direction", 3); }
AddWait(arrive, 0.4f);
AddTalk(arrive, Dlg("Scenario_F1", "F1_4W_Sigle"));
{ var a = arrive.AddComponent<FaceDirectionEventAction>(); SetProp(a, "who", 0); SetProp(a, "direction", 2); }
SetF(arrive, "Flag_4W_Entered", true);
arrive.AddComponent<AutoSaveEventAction>();

// ---------------- 見晴らし（狭い通路を抜けて部屋に出たとき 1 度だけ引く） ----------------
{ var v = MapStagingMenu.CreateVista(new UnityEngine.Vector2(15.0f, 6f)); v.transform.SetParent(objs, true); v.name = "見晴らし（部屋に出た所）";
  var corr = v.transform.Find("手前の通路（狭く・暗く）"); corr.position = new UnityEngine.Vector3(17.5f, 6f, 0f); corr.GetComponent<UnityEngine.BoxCollider2D>().size = new UnityEngine.Vector2(5.2f, 2f);
  v.GetComponent<UnityEngine.BoxCollider2D>().size = new UnityEngine.Vector2(1.6f, 2.4f);
  var shot = v.GetComponentInChildren<CameraShotPoint>(true); shot.transform.position = new UnityEngine.Vector3(CX, CY + 1.2f, 0f); shot.EditorSet(0.9f, false, "部屋全体と、光だまりの音楽生物");
  SetProp(v.GetComponent<Vista>(), "saveId", "4W_Vista"); }

// ---------------- 音楽生物を調べる：部品が足りない／そろった → はめる・調律 ----------------
var shotNear = ShotPt("構図：音楽生物に寄る", CX, CY + 0.6f, 1.5f, false, "はめる手元");
var shotWide = ShotPt("構図：引き（部屋と管）", CX + 2.5f, CY + 1.5f, 0.84f, false, "色が戻った部屋全体と、入口のシグル");
var sNeed = Seq("音楽生物：部品が足りない（枠を出す）", true);
{ var a = sNeed.AddComponent<RippleEventAction>(); SetProp(a, "preset", Ripple("Ripple_小さな光")); SetProp(a, "center", 0); SetProp(a, "target", creature.transform); }
SetF(sNeed, "Flag_4W_NeedParts", true); AddWait(sNeed, 0.6f);
var sFix = Seq("音楽生物：部品をはめて調律する", true);
MapStagingMenu.Shots(sFix, false, 0f, MapStagingMenu.Shot(shotNear, 0.9f, 0.1f, PresentationCurve.Smooth, 0f));
{ var a = sFix.AddComponent<GestureEventAction>(); SetProp(a, "preset", gesture); SetProp(a, "progressValue", "4W_はめる");
  var so = new UnityEditor.SerializedObject(a); var st = so.FindProperty("shakeTargets"); st.arraySize = 1; st.GetArrayElementAtIndex(0).objectReferenceValue = creature.transform; so.ApplyModifiedPropertiesWithoutUndo(); }
Se(sFix, snap);
sFix.AddComponent<TimeFlowEventAction>().EditorSet(TimeFlowEventAction.Kind.Mute, 0.15f, 1f, true);
AddWait(sFix, 0.7f);
Show(sFix, new[]{ crFixed }, new[]{ crBroken });
{ var a = sFix.AddComponent<RippleEventAction>(); SetProp(a, "preset", Ripple("Ripple_色が戻る")); SetProp(a, "center", 0); SetProp(a, "target", creature.transform); }
{ var a = sFix.AddComponent<ColorRestoreEventAction>(); SetProp(a, "mode", 1); SetProp(a, "amount", 1f); SetProp(a, "seconds", 3.5f); }
SetF(sFix, "Flag_4W_Fixed", true); SetF(sFix, "Flag_TC_WestPipeOn", true);
{ var a = sFix.AddComponent<PipeFlowEventAction>(); SetProp(a, "flow", flow); SetProp(a, "count", 2); }
AddWait(sFix, 1.4f);
sFix.AddComponent<TimeFlowEventAction>().EditorSet(TimeFlowEventAction.Kind.Unmute, 2.5f, 1f, false);
MapStagingMenu.Shots(sFix, false, 0f, MapStagingMenu.Shot(shotWide, 2.6f, 1.8f, PresentationCurve.Linear, 0f));
// シグルは何も言わずに出ていく（カメラは引いたまま）
{ var a = sFix.AddComponent<MoveObjectEventAction>(); SetProp(a, "targetKind", 0); SetProp(a, "target", sigle.transform); SetProp(a, "type", 1); SetProp(a, "offset", new UnityEngine.Vector2(5.0f, -0.6f)); SetProp(a, "duration", 3.6f); SetProp(a, "ease", 0); SetProp(a, "waitUntilDone", true); }
SetF(sFix, "Flag_4W_SigleLeft", true); Show(sFix, null, new[]{ sigle });
MapStagingMenu.Shots(sFix, true, 2.0f);
sFix.AddComponent<AutoSaveEventAction>();
{ var exa = GO("音楽生物を調べる（台座の前）", CX, CY - 0.9f, null);
  var full = new[]{ new object[]{ "Flag_4W_Part1", true }, new object[]{ "Flag_4W_Part2", true }, new object[]{ "Flag_4W_Part3", true }, new object[]{ "Flag_4W_Fixed", false } };
  Inter(exa, "4W_Creature", 0, new[]{ new object[]{ "部品がそろった", sFix, full }, new object[]{ "まだ足りない", sNeed, new[]{ new object[]{ "Flag_4W_Fixed", false } } } }, "調べる");
  Range(exa, 2.2f, 1.2f);
  React("音楽生物を調べる：直したら消す", new[]{ new object[]{ "Flag_4W_Fixed", true } }, null, new[]{ exa }); }

// ---------------- 出口（東の端 → T字通路の西の出口の前） ----------------
{ var g = GO("東の出口（T字通路へ戻る）", 20.6f, 6f, null); var s = Seq("東の出口：T字通路へ", true);
  var a = s.AddComponent<SceneChangeEventAction>(); SetProp(a, "sceneName", "Stage1_4"); SetProp(a, "spawnPointId", "FromWestRoom");
  Inter(g, "4W_Exit", 1, new[]{ new object[]{ "いつでも", s, null } }, null); Range(g, 0.6f, 2.0f); }

var bs = MapchipSceneBuilder.BuildAndSave(built);
Log.Append("rebuilt: ").Append(bs).Append("\n");
foreach (var c in RoomChecks.Check(room.GetComponent<Room>())) if (c.level != RoomChecks.Level.Ok) Log.Append("check ").Append(c.level).Append(": ").Append(c.text).Append("\n");
return Log.ToString();
