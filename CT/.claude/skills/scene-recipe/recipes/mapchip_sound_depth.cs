// Test_Mapchip の北：音と字幕と奥行きの見本（11-29、Docs/音と字幕と奥行きのプラン.md 段階 2〜5）。演出の館の回廊を北へ延ばして 3 部屋：
//  東 R1「歌う音楽生物の部屋」（3 体を直すと、その場で歌う＋光が脈打つ。直すほど色の戻り具合が増え、部屋の曲の音程がそろう。3 体そろうと「調律がそろう」）
//  東 R2「いない人の部屋」（カップ 2・椅子と倒れた椅子・背比べの柱。台座で会話：心の声・シグル・カイロスの話し方）
//  西 R3「見晴らし」（暗く狭い通路 → 吹き抜け。1 度だけゆっくり引いて、遠くの止まった巨大な機関と頂上の灯りを見せる。3 体そろうと機関が動き出す）
// mapchip_staging のあとに流す（設計図の y≧141 を消してから塗る＝これだけ何度でも流せる。mapchip_staging を流し直したらこれも）。
// 先に trace_props_assets（跡の小物）を流す
// @helpers
const string ScenePath = "Assets/Scenes/Test_Mapchip.unity";
var scene = OpenSceneSafe(ScenePath);
System.Func<string, UnityEngine.GameObject> FindRoot = n => { foreach (var g in scene.GetRootGameObjects()) if (g.name == n) return g; return null; };
{ var old = FindRoot("音と奥行きの見本（Test_Mapchip_SoundDepth）"); if (old != null) { UnityEngine.Object.DestroyImmediate(old); Log.Append("removed old root\n"); } }
var gridRoot = FindRoot("Grid（塔の中）");
if (gridRoot == null) throw new System.Exception("先に mapchip_tower・mapchip_staging を流す");
if (FindRoot("演出の館（Test_Mapchip_Staging）") == null) throw new System.Exception("先に mapchip_staging を流す");
UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
var plan = gridRoot.GetComponent<MapPlan>();

// ---- マップの範囲を 66×176 に ----
{ MapBounds mb = null; foreach (var g in scene.GetRootGameObjects()) { mb = g.GetComponentInChildren<MapBounds>(true); if (mb != null) break; }
  var sr = mb.GetComponent<UnityEngine.SpriteRenderer>(); const float TotalW = 66f, TotalH = 176f;
  mb.transform.position = new UnityEngine.Vector3(TotalW / 2f, TotalH / 2f, 0f);
  mb.transform.localScale = new UnityEngine.Vector3(TotalW / sr.sprite.bounds.size.x, TotalH / sr.sprite.bounds.size.y, 1f);
  mb.gameObject.name = "マップの範囲（見えない絵。シーン全体 66×176 マス）"; }

// ---- 設計図（y≧141 を消してから塗る） ----
var pRoom = UnityEditor.AssetDatabase.LoadAssetAtPath<PlanTile>("Assets/Images/Mapchip/設計図/設計図_部屋の床.asset");
System.Action<int, int, int, int> Cells = (x0, x1, y0, y1) => { for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) plan.plan.SetTile(new UnityEngine.Vector3Int(x, y, 0), pRoom); };
System.Action<int, int, int, int> Hole = (x0, x1, y0, y1) => { for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) plan.plan.SetTile(new UnityEngine.Vector3Int(x, y, 0), null); };
{ int erased = 0; plan.plan.CompressBounds(); var cb = plan.plan.cellBounds;
  for (int x = cb.xMin; x < cb.xMax; x++) for (int y = cb.yMin; y < cb.yMax; y++) { if (y < 141) continue; var c = new UnityEngine.Vector3Int(x, y, 0); if (plan.plan.HasTile(c)) { plan.plan.SetTile(c, null); erased++; } }
  Log.Append("erased old cells: ").Append(erased).Append("\n"); }
Cells(23, 25, 141, 172);                              // 回廊の続き
Cells(28, 46, 146, 154); Cells(26, 27, 149, 150);     // R1 歌う音楽生物の部屋
Cells(28, 40, 160, 167); Cells(26, 27, 162, 163);     // R2 いない人の部屋
Cells(15, 22, 150, 151);                              // R3 の手前：暗く狭い通路（2 マス）
Cells(2, 14, 148, 170); Hole(4, 12, 154, 168);        // R3 見晴らし（真ん中は吹き抜け。下の 3 段は奥の壁の面・上は外壁が下へ続くので、見える空きは y157〜164 くらい）
Log.Append("map plan: ").Append(MapPlanBuilder.BuildAll(plan, false)).Append("\n");

// ---- 素材 ----
UnityEngine.Material lit = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
UnityEngine.Material unlit = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
if (unlit == null) throw new System.Exception("no Sprite-Unlit-Default");
System.Func<string, UnityEngine.Sprite> Spr = p => { foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(p)) { var s = o as UnityEngine.Sprite; if (s != null) return s; } throw new System.Exception("no sprite " + p); };
var creatureSpr = Spr("Assets/Images/Enemy/Enemy_Timpani_Creature_calm_kari.png");
var gearBig = Spr("Assets/Images/Mapchip/Haguruma.1.png");
var gearSmall = Spr("Assets/Images/Mapchip/Haguruma.2.png");
var kabe1 = Spr("Assets/Images/Mapchip/Kabe.1.png");
var lanternSpr = Spr("Assets/Images/Mapchip/Ranpu.1.png");
System.Func<string, PropPreset> Pre = n => { var p = UnityEditor.AssetDatabase.LoadAssetAtPath<PropPreset>("Assets/Data/Map/小物/小物_" + n + ".asset"); if (p == null) throw new System.Exception("no preset " + n + "（先に mapprops_assets・trace_props_assets）"); return p; };
System.Func<string, float, float, UnityEngine.Transform, UnityEngine.GameObject> Put = (n, x, y, parent) => PropPlacer.Place(Pre(n), new UnityEngine.Vector2(x, y), false, false, parent);
System.Func<string, SkyPreset> Sky = n => UnityEditor.AssetDatabase.LoadAssetAtPath<SkyPreset>("Assets/Resources/Presentation/Sky/Sky_" + n + ".asset");
System.Action<UnityEngine.Object, string, object> SetField = (obj, field, value) => {
  var f = obj.GetType().GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
  if (f == null) throw new System.Exception("no field " + field + " in " + obj.GetType().Name); f.SetValue(obj, value); UnityEditor.EditorUtility.SetDirty(obj); };

// ---- 仮の歌（オルゴールのような 4 音。90 BPM・1 小節＝2.667 秒をくり返す。Assets/SE/仮/kari_song_*.wav） ----
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/SE/仮")) UnityEditor.AssetDatabase.CreateFolder("Assets/SE", "仮");
const float SongBpm = 90f;
System.Func<string, float[], SeData> Song = (name, notes) => {
  string wav = "Assets/SE/仮/" + name + ".wav";
  int rate = 44100; float beat = 60f / SongBpm; int len = (int)(rate * beat * notes.Length);
  var data = new short[len];
  for (int n = 0; n < notes.Length; n++) {
    int start = (int)(rate * beat * n);
    for (int i = 0; i < (int)(rate * beat * 1.6f); i++) {
      int k = (start + i) % len; float t = i / (float)rate;
      float v = (UnityEngine.Mathf.Sin(2f * UnityEngine.Mathf.PI * notes[n] * t) + 0.35f * UnityEngine.Mathf.Sin(4f * UnityEngine.Mathf.PI * notes[n] * t)) * UnityEngine.Mathf.Exp(-t * 3.2f) * 0.32f;
      data[k] = (short)UnityEngine.Mathf.Clamp(data[k] + v * 32000f, -32000f, 32000f); } }
  using (var fs = new System.IO.FileStream(wav, System.IO.FileMode.Create)) using (var bw = new System.IO.BinaryWriter(fs)) {
    bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); bw.Write(36 + len * 2); bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(rate); bw.Write(rate * 2); bw.Write((short)2); bw.Write((short)16);
    bw.Write(System.Text.Encoding.ASCII.GetBytes("data")); bw.Write(len * 2); foreach (var s in data) bw.Write(s); }
  UnityEditor.AssetDatabase.ImportAsset(wav, UnityEditor.ImportAssetOptions.ForceUpdate);
  var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>(wav);
  string sePath = "Assets/SE/仮/Se_" + name + ".asset";
  var se = UnityEditor.AssetDatabase.LoadAssetAtPath<SeData>(sePath);
  if (se == null) { se = UnityEngine.ScriptableObject.CreateInstance<SeData>(); UnityEditor.AssetDatabase.CreateAsset(se, sePath); }
  var so = new UnityEditor.SerializedObject(se);
  var clips = so.FindProperty("clips"); clips.arraySize = 1; clips.GetArrayElementAtIndex(0).objectReferenceValue = clip;
  so.FindProperty("volume").floatValue = 0.7f; so.FindProperty("loop").boolValue = true; so.FindProperty("spatialBlend").floatValue = 0f;
  so.FindProperty("pitchMin").floatValue = 1f; so.FindProperty("pitchMax").floatValue = 1f;
  so.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(se);
  Log.Append("song ").Append(sePath).Append("\n");
  return se; };
float C5 = 523.25f, D5 = 587.33f, E5 = 659.25f, G5 = 783.99f, A5 = 880f, C6 = 1046.5f;
var songs = new[]{ Song("kari_song_1", new[]{ C5, E5, G5, E5 }), Song("kari_song_2", new[]{ G5, A5, G5, E5 }), Song("kari_song_3", new[]{ E5, D5, C5, C6 }) };
UnityEditor.AssetDatabase.SaveAssets();
// 素材チェックリストは SE-29（音楽生物の歌）・MAP-44（遠くの機関）。確認キーなし（試しのシーンだけで使う）

// ---- ルート・小道具 ----
var root = new UnityEngine.GameObject("音と奥行きの見本（Test_Mapchip_SoundDepth）"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
System.Func<UnityEngine.Transform, string, float, float, UnityEngine.GameObject> GO = (parent, n, x, y) => NewGO(parent, n, new UnityEngine.Vector3(x, y, 0f));
System.Func<UnityEngine.Transform, string, float, float, float, float, UnityEngine.BoxCollider2D> Box = (parent, n, xMin, yMin, xMax, yMax) => {
  var g = NewGO(parent, n, new UnityEngine.Vector3((xMin + xMax) / 2f, (yMin + yMax) / 2f, 0f));
  var b = g.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(xMax - xMin, yMax - yMin); return b; };
System.Func<UnityEngine.Transform, string, int, int, int, int, UnityEngine.Color, float, SkyPreset, UnityEngine.BoxCollider2D> Room = (parent, n, x0, x1, y0, y1, toneColor, toneI, sky) => {
  var cam = Box(parent, "カメラの範囲：" + n, x0 - 1f, y0 - 5f, x1 + 2f, y1 + 6f); var ca = cam.gameObject.AddComponent<CameraArea>(); SetProp(ca, "priority", 2);
  var tb = Box(parent, "部屋の色味：" + n, x0 - 0.5f, y0 - 0.5f, x1 + 1.5f, y1 + 1.5f); var tone = tb.gameObject.AddComponent<AreaTone>();
  SetProp(tone, "color", toneColor); SetProp(tone, "intensity", toneI); SetProp(tone, "priority", 2); SetProp(tone, "blendSeconds", 0.8f);
  if (sky != null) { var sb = Box(parent, "場所の空：" + n, x0 - 1f, y0 - 5f, x1 + 2f, y1 + 6f); var sa = sb.gameObject.AddComponent<SkyArea>();
    SetProp(sa, "sky", sky); SetProp(sa, "mode", (int)SkyArea.ModeChoice.LookDown); SetProp(sa, "towerWall", true); SetProp(sa, "priority", 2); }
  return tb; };
System.Func<UnityEngine.Transform, string, float, float, string, GimmickState> Switch = (parent, n, x, y, id) => {
  var sw = GimmickMenu.BuildSwitch(); sw.name = n; sw.transform.SetParent(parent, false); sw.transform.position = new UnityEngine.Vector3(x, y, 0f);
  var st = sw.GetComponent<GimmickState>(); SetProp(st, "displayName", n); SetProp(st, "saveId", id); return st; };
System.Func<GimmickState[], GameCondition> CondAll = sts => { var gc = new GameCondition(); foreach (var st in sts) gc.gimmicks.Add(new GimmickCondition { target = st, compare = GimmickCompare.On }); return gc; };
System.Func<UnityEngine.Transform, string, GameCondition, bool, EventSequence, EventSequence, GimmickReaction> Reaction = (parent, n, cond, latch, onMet, onUnmet) => {
  var g = NewGO(parent, n, parent.position); var r = g.AddComponent<GimmickReaction>();
  SetField(r, "condition", cond); SetField(r, "latch", latch); SetField(r, "onMet", onMet); SetField(r, "onUnmet", onUnmet); SetField(r, "saveId", "SoundDepth_" + n); return r; };
System.Func<UnityEngine.Transform, string, bool, EventSequence> Seq = (parent, n, lockP) => { var g = NewGO(parent, "演出：" + n, parent.position); var s = g.AddComponent<EventSequence>(); SetProp(s, "lockPlayer", lockP); return s; };

// ================= 回廊の続き =================
var hall = GO(root.transform, "回廊の続き（x23〜25・y141〜172）", 24.5f, 156f).transform;
Room(hall, "回廊の続き", 23, 25, 141, 172, new UnityEngine.Color(0.55f, 0.55f, 0.78f), 0.32f, Sky("黒"));
for (int i = 0; i < 4; i++) Put("ランタン（吊る・揺れる）", 23.15f, 144.5f + i * 8f, hall);

// ================= R1 歌う音楽生物の部屋 =================
var r1 = GO(root.transform, "R1 歌う音楽生物の部屋", 37f, 150f).transform;
var r1Tone = Room(r1, "歌う音楽生物", 28, 46, 146, 154, new UnityEngine.Color(0.7f, 0.66f, 0.86f), 0.4f, Sky("黒"));
// 部屋の中だけ、曲を「調律（ずれ → そろう）」のエフェクトにする（BGM の条件つきのルール。曲は同じなので流れ続ける）
var tuneProfile = UnityEditor.AssetDatabase.LoadAssetAtPath<BgmEffectProfile>("Assets/Data/Audio/Bgm_調律（ずれ → そろう）.asset");
{ var area = Box(r1, "曲の範囲：調律の部屋", 27.5f, 145.5f, 47.5f, 155.5f); var ac = area.gameObject.AddComponent<BgmConditionArea>();
  SceneBgm sceneBgm = null; foreach (var g in scene.GetRootGameObjects()) { sceneBgm = g.GetComponentInChildren<SceneBgm>(true); if (sceneBgm != null) break; }
  var so = new UnityEditor.SerializedObject(sceneBgm); var rules = so.FindProperty("rules");
  int idx = -1; for (int i = 0; i < rules.arraySize; i++) if (rules.GetArrayElementAtIndex(i).FindPropertyRelative("label").stringValue == "調律の部屋（見本）") idx = i;
  if (idx < 0) { idx = rules.arraySize; rules.arraySize++; }
  var rule = rules.GetArrayElementAtIndex(idx);
  rule.FindPropertyRelative("label").stringValue = "調律の部屋（見本）";
  rule.FindPropertyRelative("condition").objectReferenceValue = ac;
  rule.FindPropertyRelative("clip").objectReferenceValue = so.FindProperty("defaultClip").objectReferenceValue;
  rule.FindPropertyRelative("volume").floatValue = so.FindProperty("defaultVolume").floatValue;
  rule.FindPropertyRelative("priority").intValue = 1; rule.FindPropertyRelative("fadeTime").floatValue = 1f;
  rule.FindPropertyRelative("effectProfile").objectReferenceValue = tuneProfile; rule.FindPropertyRelative("latch").boolValue = false;
  so.ApplyModifiedPropertiesWithoutUndo(); Log.Append("bgm rule idx ").Append(idx).Append("\n"); }
var fixedStates = new GimmickState[3];
float[] cx = { 32f, 37f, 42f };
for (int i = 0; i < 3; i++) {
  var c = GO(r1, "音楽生物" + (i + 1), cx[i], 152.2f);
  var body = GO(c.transform, "絵", cx[i], 152.2f); var sr = body.AddComponent<UnityEngine.SpriteRenderer>(); sr.sprite = creatureSpr; sr.sharedMaterial = lit; sr.sortingOrder = 98;
  float h = creatureSpr.bounds.size.y; body.transform.localScale = UnityEngine.Vector3.one * (1.6f / UnityEngine.Mathf.Max(0.01f, h));
  var lg = GO(c.transform, "脈打つ光", cx[i], 152.8f); var l = lg.AddComponent<UnityEngine.Rendering.Universal.Light2D>(); l.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
  l.color = new UnityEngine.Color(1f, 0.82f, 0.55f); l.intensity = 0f; l.pointLightOuterRadius = 2.6f; l.pointLightInnerRadius = 0.3f;
  var st = Switch(r1, "音楽生物" + (i + 1) + "を直す", cx[i], 149.4f, "SoundDepth_Fix" + (i + 1)); SetProp(st.GetComponent<GimmickSwitch>(), "action", 1);
  fixedStates[i] = st;
  var song = c.AddComponent<WorldSong>(); song.EditorSet(songs[i], WorldSong.Source.Condition, 0f, 7f, SongBpm, l); song.EditorConditions.Add(CondAll(new[]{ st }));
  // 直すと色の戻り具合 +0.34（3 体で 1 近く。曲の音程も少しずつそろう）
  var seq = Seq(c.transform, "音楽生物" + (i + 1) + "を直した", false);
  var cr = seq.gameObject.AddComponent<ColorRestoreEventAction>(); SetProp(cr, "mode", (int)ColorRestoreEventAction.Mode.Add); SetProp(cr, "amount", 0.34f); SetProp(cr, "seconds", 2f);
  Reaction(r1, "R1 直した" + (i + 1), CondAll(new[]{ st }), true, seq, null); }
var allFixed = CondAll(fixedStates);
{ var tune = MapStagingMenu.Create(MapStagingMenu.Kind.Tune, new UnityEngine.Vector2(37f, 150f)); tune.transform.SetParent(r1, true);
  Reaction(r1, "R1 3 体そろった（調律がそろう）", allFixed, true, tune.GetComponent<EventSequence>(), null); }

// ================= R2 いない人の部屋（跡＋話し方の会話） =================
var r2 = GO(root.transform, "R2 いない人の部屋", 34f, 163f).transform;
Room(r2, "いない人の部屋", 28, 40, 160, 167, new UnityEngine.Color(0.86f, 0.74f, 0.6f), 0.42f, Sky("黒"));
var traces = GO(r2, "いない人の跡（調べられない）", 34f, 164f).transform;
Put("椅子", 32.0f, 163.4f, traces); Put("倒れた椅子", 35.4f, 163.2f, traces);
Put("カップ", 33.3f, 164.6f, traces); Put("カップ", 33.9f, 164.5f, traces);
Put("背比べの柱", 38.8f, 165.2f, traces);
Put("ランタン（置く）", 30.0f, 165.0f, r2);
{ foreach (var old in new[]{ "Assets/Data/Map/組み物/いない人の跡（ひとそろい）.prefab", "Assets/Data/Map/組み物/いない人の跡（ひとそろい） 1.prefab" }) if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(old) != null) UnityEditor.AssetDatabase.DeleteAsset(old);   // 流し直しで「 1」が増えないように
  string stampPath = PropPlacer.SaveStamp(new[]{ traces.gameObject }, "いない人の跡（ひとそろい）"); Log.Append("stamp ").Append(stampPath).Append("\n"); }
// 話し方の見本の会話（仮の文。調べるたびに流れる）
DialogueData talk;
{ string dir = "Assets/Data/Dialogue/Sample"; if (!UnityEditor.AssetDatabase.IsValidFolder(dir)) UnityEditor.AssetDatabase.CreateFolder("Assets/Data/Dialogue", "Sample");
  string path = dir + "/Sample_話し方.asset"; talk = UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueData>(path);
  if (talk == null) { talk = UnityEngine.ScriptableObject.CreateInstance<DialogueData>(); UnityEditor.AssetDatabase.CreateAsset(talk, path); }
  var noah = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterProfile>("Assets/Data/Characters/Noah.asset");
  var sigle = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterProfile>("Assets/Data/Characters/Sigle.asset");
  System.Func<CharacterProfile, string, string, DialogueData.Line> L = (ch, nm, tx) => { var l = new DialogueData.Line(); l.character = ch; l.speakerName = nm; l.text = tx; return l; };
  SetField(talk, "lines", new[]{
    L(noah, "", "(、、誰かが、ここで暮らしてたんだ。)"),
    L(sigle, "", "見てる暇があるなら、さっさと行け。"),
    L(null, "カイロス", "親愛なる調律師へ。塔で待っている。"),
    L(noah, "", "師匠の字だ、、") });
  UnityEditor.EditorUtility.SetDirty(talk); UnityEditor.AssetDatabase.SaveAssets(); }
{ var st = Switch(r2, "話し方の見本（会話）", 30.5f, 161.4f, "SoundDepth_Talk");
  var seq = Seq(r2, "話し方の見本の会話", true); AddTalk(seq.gameObject, talk);
  Reaction(r2, "R2 会話（オン）", CondAll(new[]{ st }), false, seq, seq); }

// ================= R3 見晴らし（暗く狭い通路 → 吹き抜け） =================
var r3 = GO(root.transform, "R3 見晴らし", 8f, 159f).transform;
Room(r3, "見晴らし", 2, 14, 148, 170, new UnityEngine.Color(0.55f, 0.6f, 0.82f), 0.46f, Sky("黒"));
var nar = GO(r3, "暗く狭い通路（2 マス）", 18.5f, 151f).transform;
{ var tb = Box(nar, "部屋の色味：暗く狭い通路", 14.6f, 149.5f, 22.9f, 152.5f); var tone = tb.gameObject.AddComponent<AreaTone>();
  SetProp(tone, "color", new UnityEngine.Color(0.45f, 0.45f, 0.62f)); SetProp(tone, "intensity", 0.16f); SetProp(tone, "priority", 3); SetProp(tone, "blendSeconds", 0.8f); }
Put("ランタン（置く）", 21.2f, 151.6f, nar); Put("ランタン（置く）", 17.4f, 151.6f, nar);
// 遠くの景色：止まった巨大な機関（吹き抜けの中。3 体そろうと動き出す）と昔の音楽生物の骨、頂上の灯り
// 並び順は「下へ続く外壁（-40）」より前・床と壁より後ろ（-35）
// 基準の場所＝吹き抜けの見える空きの真ん中。遠さは 0.25（カメラが部屋の端にいても吹き抜けから大きく出ない）
var farRef = GO(r3, "遠くの景色の基準（吹き抜けの真ん中）", 8.5f, 160.8f);
var far = GO(r3, "遠くの景色：止まった巨大な機関", 8.5f, 160.8f);
{ var fs = far.AddComponent<FarScenery>(); fs.EditorSet(0.25f, new UnityEngine.Color(0.38f, 0.42f, 0.62f), 0.9f, 0.45f, 0.95f, -35); fs.EditorSetReference(farRef.transform);
  System.Func<string, UnityEngine.Sprite, float, float, float, float, int, UnityEngine.GameObject> Part = (n, s, x, y, scale, rot, order) => {
    var g = GO(far.transform, n, x, y); var r = g.AddComponent<UnityEngine.SpriteRenderer>(); r.sprite = s; r.sharedMaterial = unlit; r.sortingOrder = order;   // 遠くの物は部屋の明かりを受けない（かすみの色がそのまま出る）
    g.transform.localScale = UnityEngine.Vector3.one * scale; g.transform.rotation = UnityEngine.Quaternion.Euler(0f, 0f, rot); return g; };
  var g1 = Part("大きな歯車", gearBig, 7.0f, 161.6f, 4.2f, 0f, 2); var g2 = Part("小さな歯車", gearSmall, 10.4f, 159.9f, 2.8f, 0f, 3);
  foreach (var g in new[]{ g1, g2 }) { var m = g.AddComponent<LoopMotion>(); m.EditorSet(LoopMotion.Kind.Rotate, g == g1 ? 10f : -16f, 0f, 4f, false); m.EditorConditions.Add(allFixed); }
  for (int i = 0; i < 5; i++) Part("骨" + (i + 1), kabe1, 5.4f + i * 1.1f, 158.4f + (i % 2) * 0.25f, 0.4f, 70f - i * 9f, 1).transform.localScale = new UnityEngine.Vector3(0.24f, 1.9f - i * 0.18f, 1f);
  Part("軸", kabe1, 8.7f, 160.8f, 1f, 0f, 0).transform.localScale = new UnityEngine.Vector3(0.5f, 5.5f, 1f); }
var top = GO(r3, "遠くの景色：頂上の灯り", 10.6f, 163.6f);
{ var fs = top.AddComponent<FarScenery>(); fs.EditorSet(0.35f, new UnityEngine.Color(1f, 0.85f, 0.55f), 0f, 0f, 1f, -34); fs.EditorSetReference(farRef.transform);
  var g = GO(top.transform, "灯り", 10.6f, 163.6f); var r = g.AddComponent<UnityEngine.SpriteRenderer>(); r.sprite = lanternSpr; r.sharedMaterial = unlit; g.transform.localScale = UnityEngine.Vector3.one * 0.4f;
  var lg = GO(top.transform, "灯りの光", 10.6f, 163.6f); var l = lg.AddComponent<UnityEngine.Rendering.Universal.Light2D>(); l.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
  l.color = new UnityEngine.Color(1f, 0.8f, 0.5f); l.intensity = 1.1f; l.pointLightOuterRadius = 1.6f; l.pointLightInnerRadius = 0.1f; }
// 見晴らし（入口で 1 度だけゆっくり引く）
{ var v = MapStagingMenu.CreateVista(new UnityEngine.Vector2(13.0f, 150.5f)); v.transform.SetParent(r3, true); v.name = "見晴らし（吹き抜けに出た所）";
  var corr = v.transform.Find("手前の通路（狭く・暗く）"); corr.position = new UnityEngine.Vector3(18.8f, 150.95f, 0f); corr.GetComponent<UnityEngine.BoxCollider2D>().size = new UnityEngine.Vector2(8f, 2f);
  v.GetComponent<UnityEngine.BoxCollider2D>().size = new UnityEngine.Vector2(2.4f, 3f);
  var shot = v.GetComponentInChildren<CameraShotPoint>(true); shot.transform.position = new UnityEngine.Vector3(8.5f, 160.5f, 0f);
  SetProp(v.GetComponent<Vista>(), "saveId", "SoundDepth_Vista"); }
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return Log.ToString();
