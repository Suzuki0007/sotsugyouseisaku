// 「いない人の跡」の小物（音と字幕と奥行きのプラン 段階 5、11-29）：仮の絵（コードで描く。Assets/Images/Mapchip/仮/kari_*.png）と
// 小物のプリセット（Assets/Data/Map/小物/小物_カップ・椅子・倒れた椅子・背比べの柱）。アセットだけ（シーンは開かない）。何度流しても同じ
// 本物の絵が届いたら、プリセットの「絵」を差し替える（素材のお願い MAP-40〜）
// @helpers
const string ImgDir = "Assets/Images/Mapchip/仮";
if (!UnityEditor.AssetDatabase.IsValidFolder(ImgDir)) UnityEditor.AssetDatabase.CreateFolder("Assets/Images/Mapchip", "仮");
// ---- 仮の絵を描く（64px＝1 マス） ----
System.Func<string, int, int, System.Action<UnityEngine.Color32[], int, int>, UnityEngine.Sprite> Draw = (name, w, h, paint) => {
  string path = ImgDir + "/" + name + ".png";
  var px = new UnityEngine.Color32[w * h];
  paint(px, w, h);
  var tex = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGBA32, false);
  tex.SetPixels32(px); tex.Apply();
  System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
  UnityEngine.Object.DestroyImmediate(tex);
  UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
  var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
  imp.textureType = UnityEditor.TextureImporterType.Sprite; imp.spriteImportMode = UnityEditor.SpriteImportMode.Single;
  imp.spritePixelsPerUnit = 64; imp.filterMode = UnityEngine.FilterMode.Point; imp.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false;
  var st = new UnityEditor.TextureImporterSettings(); imp.ReadTextureSettings(st); st.spriteAlignment = (int)UnityEngine.SpriteAlignment.BottomCenter; imp.SetTextureSettings(st);
  imp.SaveAndReimport();
  Log.Append("drew ").Append(path).Append("\n");
  return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(path); };
System.Action<UnityEngine.Color32[], int, int, int, int, int, UnityEngine.Color32> Rect = (px, w, x0, y0, x1, y1, c) => {
  for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (x >= 0 && x < w && y >= 0 && y < px.Length / w) px[y * w + x] = c; };
var wood = new UnityEngine.Color32(122, 86, 58, 255); var woodD = new UnityEngine.Color32(84, 58, 40, 255); var woodL = new UnityEngine.Color32(150, 110, 76, 255);
var cupC = new UnityEngine.Color32(214, 206, 190, 255); var cupD = new UnityEngine.Color32(150, 142, 130, 255); var stone = new UnityEngine.Color32(126, 122, 136, 255); var stoneD = new UnityEngine.Color32(92, 88, 102, 255); var scratch = new UnityEngine.Color32(60, 56, 66, 255);
// カップ（20×18。横に取っ手）
var cup = Draw("kari_cup", 20, 18, (px, w, h) => { Rect(px, w, 3, 0, 14, 1, cupD); Rect(px, w, 2, 2, 15, 15, cupC); Rect(px, w, 2, 15, 15, 16, cupD); Rect(px, w, 16, 5, 18, 6, cupC); Rect(px, w, 18, 6, 19, 11, cupC); Rect(px, w, 16, 11, 18, 12, cupC); Rect(px, w, 4, 12, 13, 14, new UnityEngine.Color32(70, 44, 30, 255)); });
// 椅子（36×60。背もたれが高い）
var chair = Draw("kari_chair", 36, 60, (px, w, h) => { Rect(px, w, 3, 0, 6, 26, woodD); Rect(px, w, 29, 0, 32, 26, woodD); Rect(px, w, 1, 24, 34, 30, wood); Rect(px, w, 1, 30, 34, 31, woodL); Rect(px, w, 3, 31, 7, 59, wood); Rect(px, w, 28, 31, 32, 59, wood); Rect(px, w, 7, 44, 28, 47, woodD); Rect(px, w, 7, 54, 28, 57, woodD); });
// 倒れた椅子（60×30。横倒し）
var fallen = Draw("kari_chair_fallen", 60, 30, (px, w, h) => { Rect(px, w, 0, 2, 32, 7, wood); Rect(px, w, 0, 7, 32, 8, woodL); Rect(px, w, 26, 0, 31, 28, woodD); Rect(px, w, 33, 3, 59, 6, wood); Rect(px, w, 33, 20, 59, 23, wood); Rect(px, w, 44, 6, 47, 20, woodD); Rect(px, w, 54, 6, 57, 20, woodD); });
// 背比べの傷のある柱（40×140。低い所に子どもの高さの横線と、少し上にもう 1 本）
var pillar = Draw("kari_pillar_marks", 40, 140, (px, w, h) => { Rect(px, w, 2, 0, 37, 139, stone); Rect(px, w, 2, 0, 5, 139, stoneD); Rect(px, w, 34, 0, 37, 139, stoneD); Rect(px, w, 0, 132, 39, 139, stoneD);
  foreach (int y in new[]{ 46, 52, 57, 61, 64 }) Rect(px, w, 10, y, 24, y, scratch); Rect(px, w, 14, 88, 30, 89, scratch); });
// ---- 小物のプリセット ----
const string Dir = "Assets/Data/Map/小物/";
System.Func<string, PropPreset> P = name => { var path = Dir + "小物_" + name + ".asset"; var p = UnityEditor.AssetDatabase.LoadAssetAtPath<PropPreset>(path);
  if (p == null) { p = UnityEngine.ScriptableObject.CreateInstance<PropPreset>(); UnityEditor.AssetDatabase.CreateAsset(p, path); } return p; };
{ var p = P("カップ"); p.sprite = cup; p.kind = PropPreset.Kind.Flat; p.themes = "書斎,いない人の跡"; p.memo = "いない人の跡：2 つ並べる（1 つは手をつけていない）。机の上・床に。調べられない（説明しない）。最後の場面でもう一度 2 つ並べる";
  p.randomFlip = false; p.scaleMin = 1f; p.scaleMax = 1f; p.shadeJitter = 0.05f; p.shadow = true; p.shadowStrength = 0.2f; p.hasLight = false; p.color = UnityEngine.Color.white; UnityEditor.EditorUtility.SetDirty(p); }
{ var p = P("椅子"); p.sprite = chair; p.kind = PropPreset.Kind.Standing; p.themes = "書斎,いない人の跡"; p.memo = "いない人の跡：2 つ向かい合わせ。片方を倒れた椅子にすると、急に誰かがいなくなった感じ";
  p.randomFlip = true; p.scaleMin = 1f; p.scaleMax = 1f; p.shadeJitter = 0.06f; p.shadow = true; p.shadowStrength = 0.28f; p.footWidth = 0.8f; p.footHeight = 0.3f; p.hasLight = false; p.color = UnityEngine.Color.white; UnityEditor.EditorUtility.SetDirty(p); }
{ var p = P("倒れた椅子"); p.sprite = fallen; p.kind = PropPreset.Kind.Flat; p.themes = "書斎,いない人の跡"; p.memo = "いない人の跡：椅子の片方だけ倒す。直さない（説明しない）";
  p.randomFlip = true; p.scaleMin = 1f; p.scaleMax = 1f; p.shadeJitter = 0.06f; p.shadow = true; p.shadowStrength = 0.22f; p.hasLight = false; p.color = UnityEngine.Color.white; UnityEditor.EditorUtility.SetDirty(p); }
{ var p = P("背比べの柱"); p.sprite = pillar; p.kind = PropPreset.Kind.Standing; p.themes = "書斎,いない人の跡"; p.memo = "いない人の跡：子どもの高さに何本も横の傷、少し上にもう 1 本（アリスの匂わせ）。説明しない。シグルの部屋（S22）の近くがよい";
  p.randomFlip = false; p.scaleMin = 1f; p.scaleMax = 1f; p.shadeJitter = 0f; p.shadow = true; p.shadowStrength = 0.3f; p.footWidth = 0.9f; p.footHeight = 0.2f; p.hasLight = false; p.color = UnityEngine.Color.white; UnityEditor.EditorUtility.SetDirty(p); }
UnityEditor.AssetDatabase.SaveAssets();
// 素材チェックリストは MAP-40〜43（確認キーなし＝手で確かめる。仮の絵は試しのシーンだけで使うので、自動の点検〔Build Settings のシーン〕では見つけられない）
return Log.ToString();
