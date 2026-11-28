// つながるタイル（配管・バルブ・手すり）を作り、パレット Mapchip の -8 段に置く（アセットだけ。シーンは開かない）。mapchip2_import のあとに流す。何度流しても同じ
// @helpers
// ・配管：横＝Haikan.2 の右のマス、曲がり＝Haikan.3（上と右）を反転して 4 向き（Haikan.2 の曲がりは縦の口が約 5px ずれるので使わない）。縦は横を -90 度回す（口の位置が Haikan.3 の上の口と合う向き）
// ・バルブ（2 マス）：左右のマスもつながるタイルにする（置いたときに隣の配管の絵が置き直されるように）。配管の「つながる相手」に入れる
// ・手すり：横にだけつながる。まん中＝Saku.1、右の端＝Saku.2、左の端は反転
const string Dir = "Assets/Images/Mapchip/";
System.Func<string, UnityEngine.Sprite> Spr = n => {
  int c = n.IndexOf(':'); string file = c < 0 ? n : n.Substring(0, c), sub = c < 0 ? n : n.Substring(c + 1);
  foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(Dir + file + ".png")) { var s = o as UnityEngine.Sprite; if (s != null && s.name == sub) return s; }
  throw new System.Exception("no sprite " + n + "（先に mapchip2_import を流す）"); };
System.Func<string, ConnectTile> Make = name => {
  var path = Dir + name + ".asset";
  var any = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
  if (any != null && !(any is ConnectTile)) { UnityEditor.AssetDatabase.DeleteAsset(path); Log.Append("replaced plain tile ").Append(name).Append("\n"); any = null; }
  var t = any as ConnectTile;
  if (t == null) { t = UnityEngine.ScriptableObject.CreateInstance<ConnectTile>(); UnityEditor.AssetDatabase.CreateAsset(t, path); }
  return t; };

var valveL = Make("配管_バルブ（左）"); valveL.straight = Spr("Haikan.1:Haikan.1_左"); valveL.horizontalOnly = true; valveL.cornerUpRight = null; valveL.endRight = null; valveL.endLeft = null;
var valveR = Make("配管_バルブ（右）"); valveR.straight = Spr("Haikan.1:Haikan.1_右"); valveR.horizontalOnly = true; valveR.cornerUpRight = null; valveR.endRight = null; valveR.endLeft = null;
var pipe = Make("配管（つながる）");
pipe.straight = Spr("Haikan.2:Haikan.2_まっすぐ"); pipe.straightVertical = null; pipe.cornerUpRight = Spr("Haikan.3");
pipe.endRight = null; pipe.endLeft = null; pipe.horizontalOnly = false;
pipe.connectsTo = new System.Collections.Generic.List<UnityEngine.Tilemaps.TileBase>{ valveL, valveR };
valveL.connectsTo = new System.Collections.Generic.List<UnityEngine.Tilemaps.TileBase>{ pipe, valveR };
valveR.connectsTo = new System.Collections.Generic.List<UnityEngine.Tilemaps.TileBase>{ pipe, valveL };
var rail = Make("手すり（つながる）");
rail.straight = Spr("Saku.1"); rail.endRight = Spr("Saku.2"); rail.endLeft = null; rail.cornerUpRight = null; rail.horizontalOnly = true;
foreach (var t in new ConnectTile[]{ valveL, valveR, pipe, rail }) UnityEditor.EditorUtility.SetDirty(t);
UnityEditor.AssetDatabase.SaveAssets();
Log.Append("connect tiles: 配管（つながる）・バルブ左右・手すり（つながる）\n");

// ---- パレットの -8 段 ----
var root = UnityEditor.PrefabUtility.LoadPrefabContents(Dir + "Mapchip.prefab");
var tm = root.GetComponentInChildren<UnityEngine.Tilemaps.Tilemap>();
for (int x = -1; x <= 8; x++) tm.SetTile(new UnityEngine.Vector3Int(x, -8, 0), null);
var row = new UnityEngine.Tilemaps.TileBase[]{ pipe, valveL, valveR, rail };
for (int i = 0; i < row.Length; i++) tm.SetTile(new UnityEngine.Vector3Int(-1 + i, -8, 0), row[i]);
tm.CompressBounds();
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, Dir + "Mapchip.prefab");
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
Log.Append("palette row -8 set\n");
return Log.ToString();
