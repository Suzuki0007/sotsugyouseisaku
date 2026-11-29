// 小物の置き場のプリセット（Assets/Data/Map/小物/）を作る（アセットだけ。シーンは開かない）。何度流しても同じ（あれば値を合わせる。GUID は変わらない）
// @helpers
const string Dir = "Assets/Data/Map/小物/";
const string Chip = "Assets/Images/Mapchip/";
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Data/Map/小物")) UnityEditor.AssetDatabase.CreateFolder("Assets/Data/Map", "小物");
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Data/Map/組み物")) UnityEditor.AssetDatabase.CreateFolder("Assets/Data/Map", "組み物");
System.Func<string, UnityEngine.Sprite> Spr = n => {
  int c = n.IndexOf(':'); string file = c < 0 ? n : n.Substring(0, c), sub = c < 0 ? n : n.Substring(c + 1);
  foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(Chip + file + ".png")) { var s = o as UnityEngine.Sprite; if (s != null && s.name == sub) return s; }
  throw new System.Exception("no sprite " + n); };
System.Func<string, PropPreset> P = name => {
  var path = Dir + "小物_" + name + ".asset";
  var p = UnityEditor.AssetDatabase.LoadAssetAtPath<PropPreset>(path);
  if (p == null) { p = UnityEngine.ScriptableObject.CreateInstance<PropPreset>(); UnityEditor.AssetDatabase.CreateAsset(p, path); }
  Log.Append("preset ").Append(name).Append("\n"); return p; };

var warm = new UnityEngine.Color(1f, 0.66f, 0.36f);
{ var p = P("本棚"); p.sprite = Spr("Hontana.1"); p.kind = PropPreset.Kind.Standing; p.themes = "書斎"; p.memo = "奥の壁ぎわに並べる（壁は 3 段に）。1 か所だけ抜いて崩すと繰り返しが崩れる";
  p.randomFlip = false; p.scaleMin = 1f; p.scaleMax = 1f; p.shadeJitter = 0.08f; p.shadow = true; p.shadowStrength = 0.3f; p.footWidth = 0.9f; p.footHeight = 0.2f; p.hasLight = false; UnityEditor.EditorUtility.SetDirty(p); }
{ var p = P("割れた板"); p.sprite = Spr("Object.1"); p.kind = PropPreset.Kind.Standing; p.themes = "書斎,浜辺,機関室"; p.memo = "がれき・船の残骸・通れない所のふた";
  p.randomFlip = true; p.scaleMin = 0.8f; p.scaleMax = 1.1f; p.shadeJitter = 0.15f; p.shadow = true; p.shadowStrength = 0.3f; p.footWidth = 0.75f; p.footHeight = 0.35f; p.hasLight = false; UnityEditor.EditorUtility.SetDirty(p); }
{ var p = P("吊りランプ"); p.sprite = Spr("Ranpu.1"); p.kind = PropPreset.Kind.Wall; p.themes = "書斎,機関室,廊下"; p.memo = "壁の面に吊るす。暖かい明かり付き。廊下では同じ間隔で並べて歩く調子をつける";
  p.randomFlip = false; p.scaleMin = 1f; p.scaleMax = 1f; p.shadeJitter = 0f; p.shadow = false; p.hasLight = true; p.lightColor = warm; p.lightIntensity = 0.9f; p.lightRadius = 4f; p.lightOffset = new UnityEngine.Vector2(0f, -0.15f); UnityEditor.EditorUtility.SetDirty(p); }
{ var p = P("窓"); p.sprite = Spr("Mado.1"); p.kind = PropPreset.Kind.Wall; p.themes = "書斎,廊下"; p.memo = "奥の壁の面に貼る。下の床に「窓の光」を置き、「窓の光を空に合わせる」を付けると空の色が入る";
  p.randomFlip = false; p.scaleMin = 1f; p.scaleMax = 1f; p.shadeJitter = 0f; p.shadow = false; p.hasLight = false; UnityEditor.EditorUtility.SetDirty(p); }
{ var p = P("バルブの持ち手"); p.sprite = Spr("Haguruma.3"); p.kind = PropPreset.Kind.Flat; p.themes = "機関室,浜辺"; p.memo = "床に落ちた持ち手。配管のそばに";
  p.randomFlip = true; p.scaleMin = 0.45f; p.scaleMax = 0.75f; p.shadeJitter = 0.15f; p.shadow = true; p.shadowStrength = 0.22f; p.hasLight = false; p.scatterSpacing = 1.2f; UnityEditor.EditorUtility.SetDirty(p); }
{ var p = P("歯車（立てる）"); p.sprite = Spr("Haguruma.1"); p.kind = PropPreset.Kind.Standing; p.themes = "機関室,遺跡"; p.memo = "見せ場の大きな歯車。部屋に 1 か所";
  p.randomFlip = true; p.scaleMin = 1.6f; p.scaleMax = 2.4f; p.shadeJitter = 0.1f; p.shadow = true; p.shadowStrength = 0.32f; p.footWidth = 0.7f; p.footHeight = 0.4f; p.hasLight = false; UnityEditor.EditorUtility.SetDirty(p); }
{ var p = P("歯車（転がる）"); p.sprite = Spr("Haguruma.2"); p.kind = PropPreset.Kind.Flat; p.themes = "機関室,遺跡,浜辺"; p.memo = "床に転がる小さな歯車。まとめて置く所とまばらな所を作る";
  p.randomFlip = true; p.scaleMin = 0.4f; p.scaleMax = 0.9f; p.shadeJitter = 0.25f; p.shadow = true; p.shadowStrength = 0.22f; p.hasLight = false; p.scatterSpacing = 0.9f; UnityEditor.EditorUtility.SetDirty(p); }
{ var p = P("がれき"); p.sprite = Spr("Kabe.1"); p.kind = PropPreset.Kind.Flat; p.themes = "遺跡,書斎,機関室,浜辺"; p.memo = "壁のかけら（仮の絵＝Kabe.1 を小さく）。崩れた所・壁ぎわに Shift＋ドラッグで散らす";
  p.randomFlip = true; p.scaleMin = 0.16f; p.scaleMax = 0.36f; p.shadeJitter = 0.2f; p.shadow = true; p.shadowStrength = 0.25f; p.hasLight = false; p.scatterSpacing = 0.5f; p.color = new UnityEngine.Color(0.85f, 0.83f, 0.8f); UnityEditor.EditorUtility.SetDirty(p); }
{ var p = P("蒸気"); p.sprite = null; p.kind = PropPreset.Kind.Steam; p.themes = "機関室,廊下"; p.memo = "管の継ぎ目・バルブのそばに。ときどき噴く（条件・間隔は「蒸気」の部品）";
  p.shadow = false; p.hasLight = false; UnityEditor.EditorUtility.SetDirty(p); }
{ var p = P("手前の管"); p.sprite = Spr("Haikan.2:Haikan.2"); p.kind = PropPreset.Kind.Foreground; p.themes = "機関室,廊下"; p.memo = "画面の一番手前を横切る管（視差で動く・キャラが下に来ると薄くなる）。出入口の上には置かない";
  p.randomFlip = true; p.scaleMin = 2.2f; p.scaleMax = 2.2f; p.shadeJitter = 0f; p.shadow = false; p.hasLight = false; p.color = new UnityEngine.Color(0.55f, 0.5f, 0.45f); UnityEditor.EditorUtility.SetDirty(p); }
// ランタン（Ranpu.1。11-29 マップ演出）：置く・吊る（揺れる）。手に持つのは「ランタンを持つ範囲」
{ var p = P("ランタン（置く）"); p.sprite = Spr("Ranpu.1"); p.kind = PropPreset.Kind.Standing; p.themes = "暗い部屋,廊下,機関室,書斎"; p.memo = "床に置くランタン。暗い部屋の道筋に点々と置くと、行く先がわかる（光は小さく・暖かく）";
  p.randomFlip = false; p.scaleMin = 0.7f; p.scaleMax = 0.7f; p.shadeJitter = 0f; p.shadow = true; p.shadowStrength = 0.28f; p.footWidth = 0.6f; p.footHeight = 0.25f;
  p.hasLight = true; p.lightColor = new UnityEngine.Color(1f, 0.7f, 0.38f); p.lightIntensity = 1.0f; p.lightRadius = 3.2f; p.lightOffset = new UnityEngine.Vector2(0f, -0.1f); p.swingAngle = 0f; UnityEditor.EditorUtility.SetDirty(p); }
{ var p = P("ランタン（吊る・揺れる）"); p.sprite = Spr("Ranpu.1"); p.kind = PropPreset.Kind.Wall; p.themes = "暗い部屋,廊下,機関室,書斎"; p.memo = "吊り元を中心にゆっくり揺れるランタン（明かりも一緒に揺れて、影が動く）。高い所・廊下に";
  p.randomFlip = false; p.scaleMin = 1f; p.scaleMax = 1f; p.shadeJitter = 0f; p.shadow = false; p.hasLight = true; p.lightColor = warm; p.lightIntensity = 0.9f; p.lightRadius = 4f; p.lightOffset = new UnityEngine.Vector2(0f, -0.15f); p.swingAngle = 7f; UnityEditor.EditorUtility.SetDirty(p); }
// ---- 部屋のテーマ（Assets/Data/Map/テーマ/） ----
if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Data/Map/テーマ")) UnityEditor.AssetDatabase.CreateFolder("Assets/Data/Map", "テーマ");
System.Func<string, RoomTheme> T = name => {
  var path = "Assets/Data/Map/テーマ/テーマ_" + name + ".asset";
  var t = UnityEditor.AssetDatabase.LoadAssetAtPath<RoomTheme>(path);
  if (t == null) { t = UnityEngine.ScriptableObject.CreateInstance<RoomTheme>(); UnityEditor.AssetDatabase.CreateAsset(t, path); }
  Log.Append("theme ").Append(name).Append("\n"); return t; };
System.Func<string, SkyPreset> Sky = n => UnityEditor.AssetDatabase.LoadAssetAtPath<SkyPreset>("Assets/Resources/Presentation/Sky/Sky_" + n + ".asset");
{ var t = T("浜辺"); t.story = "塔のふもとの浜辺。夕方の暖かい光。船の板や歯車が打ち上げられ、半分埋もれた管が塔へ伸びている"; t.propTheme = "浜辺"; t.height = RoomTheme.Height.Outside;
  t.toneColor = new UnityEngine.Color(1f, 0.86f, 0.72f); t.toneIntensity = 0.85f; t.sky = null; t.skyMode = SkyArea.ModeChoice.Scene; t.fogCount = 0; t.dust = false; UnityEditor.EditorUtility.SetDirty(t); }
{ var t = T("遺跡"); t.story = "砂に半分埋もれた遺跡。崩れて砂が入り込み、青く冷たい影"; t.propTheme = "遺跡"; t.height = RoomTheme.Height.Outside;
  t.toneColor = new UnityEngine.Color(0.55f, 0.62f, 0.88f); t.toneIntensity = 0.42f; t.sky = null; t.skyMode = SkyArea.ModeChoice.Scene; t.fogCount = 2; t.fogStrength = 0.24f; t.dust = false; UnityEditor.EditorUtility.SetDirty(t); }
{ var t = T("機関室"); t.story = "塔の下の階。止まった機械と管が眠る部屋。さびと暖かい炉の名残り。調律すると真鍮色が戻り、蒸気と管の光が動き出す"; t.propTheme = "機関室"; t.height = RoomTheme.Height.Low;
  t.toneColor = new UnityEngine.Color(0.85f, 0.66f, 0.55f); t.toneIntensity = 0.45f; t.sky = Sky("夕焼け"); t.skyMode = SkyArea.ModeChoice.LookDown; t.fogCount = 3; t.fogStrength = 0.24f; t.dust = true; t.dustColor = new UnityEngine.Color(1f, 0.8f, 0.6f, 0.65f); UnityEditor.EditorUtility.SetDirty(t); }
{ var t = T("書斎"); t.story = "カイロスの書斎。楽譜と本で埋まっていたが、今は本棚が 1 つ崩れている。閉じた部屋なので外は黒"; t.propTheme = "書斎"; t.height = RoomTheme.Height.Middle;
  t.toneColor = new UnityEngine.Color(0.66f, 0.68f, 0.86f); t.toneIntensity = 0.5f; t.sky = Sky("黒"); t.skyMode = SkyArea.ModeChoice.LookDown; t.fogCount = 1; t.fogStrength = 0.18f; t.dust = true; t.dustColor = new UnityEngine.Color(0.9f, 0.95f, 1f, 0.7f); UnityEditor.EditorUtility.SetDirty(t); }
{ var t = T("記憶の部屋"); t.story = "塔の上の階。崩れた天井から雪が降り込み、白い空間に浮かぶ部屋。物は鐘の光だけ"; t.propTheme = "記憶の部屋"; t.height = RoomTheme.Height.High;
  t.toneColor = new UnityEngine.Color(0.92f, 0.94f, 1f); t.toneIntensity = 0.9f; t.sky = Sky("白い空間"); t.skyMode = SkyArea.ModeChoice.LookDown; t.fogCount = 2; t.fogStrength = 0.15f; t.dust = true; t.dustColor = new UnityEngine.Color(1f, 1f, 1f, 0.8f); UnityEditor.EditorUtility.SetDirty(t); }
UnityEditor.AssetDatabase.SaveAssets();
return Log.ToString();
