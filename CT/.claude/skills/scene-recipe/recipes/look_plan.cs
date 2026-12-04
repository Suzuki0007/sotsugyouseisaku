// 色と光の案（12-04）：序章と広間の色・光を、シーンごとに選んで切り替える。下の 3 行（SHORE・DARK・HALL）を書き換えて流す
// 12-04 ユーザーの指示「A を基本にして、暗い場面・事件の場面は B、回想は C に寄せるを試して。今の色も残しておいて」→ 同じ日「砂浜は月夜の感じにしたい。切り替えられる状態に」
// ・選べる物：浜辺＝"今"（曇った白・前の色）／"A"（白い朝もや）／"月夜"（月明かりの雪の浜）、闇＝"今"／"B"（青い夜と灯り）、広間＝"今"／"A"（乳白の塔）
// ・今の色は、今のプリセット（Mood_P5_喪失 など）をそのまま使う＝消さない・書き換えない。表の「今」の行がその値（シーンのレシピが入れる値と同じ）
// ・案のプリセットは新しく作る：Mood_案A_白い朝もや・同（戻った）・Light_案A_乳白の塔・Mood_案B_青い夜と灯り・Light_案B_闇・Mood_案C_夕暮れの残り火・Light_案C_残り火（C は回想用。まだ使う場面はない）。月夜は今ある Mood_P3_月夜の砂浜・Light_P3_月夜の砂浜・Sky_夜
// ・シーンのレシピ（prologue_1_shore・prologue_2_dark・hall_1_scene）を流し直すと「今」に戻る → そのあとこのレシピを流し直す
string SHORE = "月夜";   // 浜辺："今"／"A"／"月夜"
string DARK  = "B";      // 闇："今"／"B"
string HALL  = "A";      // 広間："今"／"A"
var Log = new System.Text.StringBuilder();

var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
System.Func<string, UnityEngine.Object> A = path => { var o = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path); if (o == null) throw new System.Exception("no asset " + path); return o; };
const string MoodDir = "Assets/Resources/Presentation/Mood/", LightDir = "Assets/Resources/Presentation/Light/";

// ---------------- 案のプリセットを作る（元のプリセットを写して値を変える。何度流しても同じ） ----------------
System.Func<string, string, UnityEditor.SerializedObject> Copy = (dir, pair) => {
  var parts = pair.Split('>'); string src = dir + parts[0] + ".asset", dst = dir + parts[1] + ".asset";
  if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(dst) == null) UnityEditor.AssetDatabase.CopyAsset(src, dst);
  return new UnityEditor.SerializedObject(A(dst)); };
System.Action<UnityEditor.SerializedObject, string, float> F = (so, n, v) => { var p = so.FindProperty("values." + n) ?? so.FindProperty(n); if (p == null) throw new System.Exception("no field " + n); p.floatValue = v; };
System.Action<UnityEditor.SerializedObject, string, string> C = (so, n, hex) => { var p = so.FindProperty("values." + n) ?? so.FindProperty(n); if (p == null) throw new System.Exception("no field " + n); UnityEngine.Color c; UnityEngine.ColorUtility.TryParseHtmlString("#" + hex, out c); p.colorValue = c; };

// A 白い朝もや：白が基本・影は淡い青・明るいところは淡い金。彩度は残す（白黒にしない）。光がにじむ
{ var so = Copy(MoodDir, "Mood_P5_喪失>Mood_案A_白い朝もや");
  F(so, "saturation", -2); F(so, "contrast", -4); F(so, "brightness", 0.1f); C(so, "colorFilter", "F6F7FA"); F(so, "temperature", -4);
  C(so, "shadowsColor", "6F84B0"); C(so, "highlightsColor", "94908A"); F(so, "splitBalance", 15); C(so, "shadowLiftColor", "8A98B4"); F(so, "shadowLift", 0.22f);   // 明るい所の色は灰色（808080）に近いほど弱い。強いとセピアになる（12-04 1 回目で茶色くなった）
  F(so, "vignette", 0.14f); F(so, "edgeFade", 0.04f); F(so, "bottomShade", 0.18f); C(so, "bottomShadeColor", "FFFFFF"); F(so, "bottomShadeHeight", 0.3f);
  F(so, "grain", 0.03f); F(so, "bloom", 0.38f); F(so, "bloomThreshold", 0.75f); so.ApplyModifiedPropertiesWithoutUndo(); }
// A（戻った）：直したあと。少し暖かく、色が濃く、にじむ
{ var so = Copy(MoodDir, "Mood_案A_白い朝もや>Mood_案A_白い朝もや（戻った）");
  F(so, "saturation", 4); F(so, "temperature", 6); C(so, "highlightsColor", "9A9080"); F(so, "bloom", 0.48f); F(so, "vignette", 0.1f); so.ApplyModifiedPropertiesWithoutUndo(); }
// A の塔の中：乳白色の光（今の「塔の中の暗がり」0.3 より明るい）
{ var so = Copy(LightDir, "Light_塔の中の暗がり>Light_案A_乳白の塔"); C(so, "color", "E4E3E6"); F(so, "intensity", 0.6f); so.ApplyModifiedPropertiesWithoutUndo(); }
// B 青い夜と灯り：藍の影・ランタンの橙が効く。暗い場面・事件の場面
{ var so = Copy(MoodDir, "Mood_P5_喪失>Mood_案B_青い夜と灯り");
  F(so, "saturation", -4); C(so, "colorFilter", "D3DDFF"); C(so, "shadowsColor", "2A44B8"); C(so, "highlightsColor", "8A8C98"); F(so, "splitBalance", 35);
  C(so, "shadowLiftColor", "101A3D"); F(so, "shadowLift", 0.45f); F(so, "vignette", 0.38f); F(so, "grain", 0.05f); F(so, "bloom", 0.28f); F(so, "bloomThreshold", 0.8f); so.ApplyModifiedPropertiesWithoutUndo(); }
{ var so = Copy(LightDir, "Light_塔の中の暗がり>Light_案B_闇"); C(so, "color", "6A7CC0"); F(so, "intensity", 0.24f); so.ApplyModifiedPropertiesWithoutUndo(); }
// C 夕暮れの残り火：西日の金と紫の影。回想（まだ使う場面はない。回想のプリセットに入れて使う）
{ var so = Copy(MoodDir, "Mood_P4_回想ぬくもり>Mood_案C_夕暮れの残り火");
  F(so, "saturation", 2); F(so, "temperature", 18); C(so, "colorFilter", "FFF1E2"); C(so, "shadowsColor", "6B5B96"); C(so, "highlightsColor", "A88E70"); F(so, "splitBalance", 15);
  C(so, "shadowLiftColor", "3A2E55"); F(so, "shadowLift", 0.35f); F(so, "vignette", 0.28f); F(so, "grain", 0.1f); F(so, "bloom", 0.4f); F(so, "bloomThreshold", 0.75f); so.ApplyModifiedPropertiesWithoutUndo(); }
{ var so = Copy(LightDir, "Light_夕日>Light_案C_残り火"); C(so, "color", "FFB57A"); F(so, "intensity", 0.75f); so.ApplyModifiedPropertiesWithoutUndo(); }
// 月夜の浜：雪が月の光で光る夜。藍の影・暗め・月の光はにじむ（Mood_P3_月夜の砂浜を写して暗く・青く）
{ var so = Copy(MoodDir, "Mood_P3_月夜の砂浜>Mood_月夜の雪の浜");
  F(so, "brightness", -0.03f); C(so, "colorFilter", "CCD7FF"); C(so, "shadowsColor", "203A9C"); C(so, "highlightsColor", "8C94A8"); F(so, "splitBalance", 35);
  F(so, "vignette", 0.38f); F(so, "bloom", 0.35f); F(so, "bloomThreshold", 0.7f); F(so, "keepOriginal", 0.4f); F(so, "remapStrength", 0.4f); so.ApplyModifiedPropertiesWithoutUndo(); }   // 12-04：暗く青くしすぎると青一色になる（1 回目）。明るい月夜に
UnityEditor.AssetDatabase.SaveAssets();
Log.Append("presets ready\n");


// ---------------- シーンごとの表 ----------------
// 1 行＝{ シーン, 選ぶ名前, 色調, 光, 空（null＝変えない）, 戻った色調, 戻った光, 場所の色味の物, 色, 強さ }。「今」の行は、シーンのレシピが入れている値
var W = new UnityEngine.Color(1f, 1f, 1f);
var rows = new[]{
  new { scene = "Prologue_Shore", key = "今",   mood = "Mood_P5_喪失",          light = "Light_昼",           sky = "Sky_白い空間", rMood = (string)null, rLight = (string)null, tone = "場所の色味：曇った白い浜", toneC = new UnityEngine.Color(0.96f, 0.97f, 1.0f), toneI = 1.0f },
  new { scene = "Prologue_Shore", key = "A",    mood = "Mood_案A_白い朝もや",    light = "Light_昼",           sky = "Sky_白い空間", rMood = (string)null, rLight = (string)null, tone = "場所の色味：曇った白い浜", toneC = new UnityEngine.Color(0.98f, 0.98f, 1.0f), toneI = 1.0f },
  // 月夜：雪が月の光で光る明るい夜。影は藍、ろうそくと墓標の灯りの橙が効く
  new { scene = "Prologue_Shore", key = "月夜", mood = "Mood_月夜の雪の浜",      light = "Light_P3_月夜の砂浜", sky = "Sky_夜",      rMood = (string)null, rLight = (string)null, tone = "場所の色味：曇った白い浜", toneC = new UnityEngine.Color(0.64f, 0.74f, 1.0f), toneI = 0.6f },
  new { scene = "Prologue_Dark",  key = "今",   mood = "Mood_P5_喪失",          light = "Light_塔の中の暗がり", sky = (string)null, rMood = (string)null, rLight = (string)null, tone = (string)null, toneC = W, toneI = 0f },
  new { scene = "Prologue_Dark",  key = "B",    mood = "Mood_案B_青い夜と灯り",  light = "Light_案B_闇",        sky = (string)null, rMood = (string)null, rLight = (string)null, tone = (string)null, toneC = W, toneI = 0f },
  new { scene = "Stage1_Hall",    key = "今",   mood = "Mood_P5_喪失",          light = "Light_塔の中の暗がり", sky = (string)null, rMood = "Mood_P6_夜明け", rLight = "Light_塔の中の暗がり", tone = "場所の色味：広間", toneC = new UnityEngine.Color(0.94f, 0.91f, 0.94f), toneI = 0.55f },
  new { scene = "Stage1_Hall",    key = "A",    mood = "Mood_案A_白い朝もや",    light = "Light_案A_乳白の塔",   sky = (string)null, rMood = "Mood_案A_白い朝もや（戻った）", rLight = "Light_案A_乳白の塔", tone = "場所の色味：広間", toneC = new UnityEngine.Color(1.0f, 0.97f, 0.92f), toneI = 0.82f },
};
// 光と絵の色：{ シーン, 物の名前, 今の色, 案の色 }（闇の壁の穴の光：B で白 → 青白）
var tints = new[]{
  new { scene = "Prologue_Dark", name = "白い光", now = new UnityEngine.Color(0.95f, 0.97f, 1f), plan = new UnityEngine.Color(0.82f, 0.89f, 1f) },
  new { scene = "Prologue_Dark", name = "ひびから漏れる光", now = new UnityEngine.Color(0.92f, 0.96f, 1f), plan = new UnityEngine.Color(0.8f, 0.88f, 1f) },
  new { scene = "Prologue_Dark", name = "白い光の絵", now = new UnityEngine.Color(1f, 1f, 1f, 0.85f), plan = new UnityEngine.Color(0.86f, 0.92f, 1f, 0.85f) },
};
var choice = new System.Collections.Generic.Dictionary<string, string>{ { "Prologue_Shore", SHORE }, { "Prologue_Dark", DARK }, { "Stage1_Hall", HALL } };

var before = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path;
foreach (var kv in choice) {
  var row = System.Array.Find(rows, r => r.scene == kv.Key && r.key == kv.Value);
  if (row == null) throw new System.Exception(kv.Key + " に「" + kv.Value + "」はない（選べる物は表の key）");
  var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/" + kv.Key + ".unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
  ScenePresentation sp = null; foreach (var r in scene.GetRootGameObjects()) { sp = r.GetComponentInChildren<ScenePresentation>(true); if (sp != null) break; }
  if (sp == null) { Log.Append("[WARN] no ScenePresentation in ").Append(kv.Key).Append("\n"); continue; }
  var so = new UnityEditor.SerializedObject(sp);
  so.FindProperty("mood").objectReferenceValue = A(MoodDir + row.mood + ".asset");
  so.FindProperty("lightPreset").objectReferenceValue = A(LightDir + row.light + ".asset");
  if (row.sky != null) so.FindProperty("sky").objectReferenceValue = A("Assets/Resources/Presentation/Sky/" + row.sky + ".asset");
  if (row.rMood != null) so.FindProperty("restoredMood").objectReferenceValue = A(MoodDir + row.rMood + ".asset");
  if (row.rLight != null) so.FindProperty("restoredLight").objectReferenceValue = A(LightDir + row.rLight + ".asset");
  so.ApplyModifiedPropertiesWithoutUndo();
  var all = new System.Collections.Generic.List<UnityEngine.Transform>(); foreach (var r in scene.GetRootGameObjects()) all.AddRange(r.GetComponentsInChildren<UnityEngine.Transform>(true));
  int n = 0; bool plan = kv.Value != "今";
  if (row.tone != null) foreach (var tr in all) if (tr.name == row.tone) { var aso = new UnityEditor.SerializedObject(tr.GetComponent<AreaTone>()); aso.FindProperty("color").colorValue = row.toneC; aso.FindProperty("intensity").floatValue = row.toneI; aso.ApplyModifiedPropertiesWithoutUndo(); n++; }
  foreach (var t in tints) if (t.scene == kv.Key) foreach (var tr in all) if (tr.name == t.name) {
    var lt = tr.GetComponent<UnityEngine.Rendering.Universal.Light2D>(); if (lt != null) { lt.color = plan ? t.plan : t.now; UnityEditor.EditorUtility.SetDirty(lt); n++; }
    var sr = tr.GetComponent<UnityEngine.SpriteRenderer>(); if (sr != null) { sr.color = plan ? t.plan : t.now; UnityEditor.EditorUtility.SetDirty(sr); n++; } }
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
  Log.Append(kv.Key).Append(" -> ").Append(kv.Value).Append(" (mood ").Append(row.mood).Append(", light ").Append(row.light).Append(", objects ").Append(n).Append(") saved=").Append(UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene)).Append("\n");
}
if (!string.IsNullOrEmpty(before)) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(before, UnityEditor.SceneManagement.OpenSceneMode.Single);
return Log.ToString();