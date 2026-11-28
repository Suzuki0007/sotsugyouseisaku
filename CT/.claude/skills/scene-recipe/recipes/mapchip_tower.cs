// Test_Mapchip の北：確かめ用の小さな「塔の中」3 部屋（x30〜64・y31〜48。浜辺のカメラの範囲 y0〜28 の外）。マップの土台（設計図）の「塔の中」・壁の素材「塔の中」（面 3 段）・場所の空・小さい部屋のカメラ。
// mapplan_assets・mapchip_beach のあとに流す。ルート「塔の中（Test_Mapchip_Tower）」と「Grid（塔の中）」を消して作る（何度でも）。浜辺からの通り道はまだない（ワープで入る。本番の見本は段階 9 で作り直す）
// @helpers
const string ScenePath = "Assets/Scenes/Test_Mapchip.unity";
var scene = OpenSceneSafe(ScenePath);
System.Func<string, UnityEngine.GameObject> FindRoot = n => { foreach (var g in scene.GetRootGameObjects()) if (g.name == n) return g; return null; };
foreach (var n in new[]{ "塔の中（Test_Mapchip_Tower）", "Grid（塔の中）" }) { var old = FindRoot(n); if (old != null) { UnityEngine.Object.DestroyImmediate(old); Log.Append("removed ").Append(n).Append("\n"); } }
if (FindRoot("浜辺と遺跡（Test_Mapchip_Beach）") == null) throw new System.Exception("先に mapchip_beach を流す");

// ---- マップの土台（塔の中）----
var plan = MapPlanMenu.Create("Grid（塔の中）", UnityEngine.Vector3.zero, false);
UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(plan.gameObject, scene);
plan.placeKind = MapPlan.PlaceKind.Tower;
plan.wallStyle = UnityEditor.AssetDatabase.LoadAssetAtPath<WallStyle>("Assets/Data/Map/壁の素材_塔の中.asset");
if (plan.wallStyle == null) throw new System.Exception("先に mapplan_assets を流す");
plan.edgeRims = MapPlan.EdgeSides.None;
const string PlanDir = "Assets/Images/Mapchip/設計図/設計図_";
System.Func<string, PlanTile> PT = n => { var t = UnityEditor.AssetDatabase.LoadAssetAtPath<PlanTile>(PlanDir + n + ".asset"); if (t == null) throw new System.Exception("no plan tile " + n); return t; };
var pRoom = PT("部屋の床"); var pCrumble = PT("崩れ");
System.Action<int, int, int, int> RoomCells = (x0, x1, y0, y1) => { for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) plan.plan.SetTile(new UnityEngine.Vector3Int(x, y, 0), pRoom); };
// 部屋 T1（閉じた部屋・黒）x30〜39・床 y36〜42 → 奥の壁 y43〜45・縁 y46、手前の面 y33〜35、その下に外壁が消える
RoomCells(30, 39, 36, 42);
// 廊下 T1↔T2 x40〜43・y38〜39
RoomCells(40, 43, 38, 39);
// 部屋 T2（吹き抜け・見下ろす空）x44〜55・y35〜43。手前の辺の一部が崩れている
RoomCells(44, 55, 35, 43);
plan.plan.SetTile(new UnityEngine.Vector3Int(50, 35, 0), pCrumble); plan.plan.SetTile(new UnityEngine.Vector3Int(51, 35, 0), pCrumble);
// 廊下 T2↔T3 x56〜57・y38〜39、部屋 T3（記憶の部屋・白い空間）x58〜63・y37〜41
RoomCells(56, 57, 38, 39);
RoomCells(58, 63, 37, 41);
Log.Append("map plan: ").Append(MapPlanBuilder.BuildAll(plan, false)).Append("\n");

// ---- 場所の空・カメラの範囲・場所の色味・明かり ----
var root = new UnityEngine.GameObject("塔の中（Test_Mapchip_Tower）"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
System.Func<UnityEngine.GameObject, string, float, float, float, float, UnityEngine.BoxCollider2D> Box = (parent, n, xMin, yMin, xMax, yMax) => {
  var g = NewGO(parent.transform, n, new UnityEngine.Vector3((xMin + xMax) / 2f, (yMin + yMax) / 2f, 0f));
  var b = g.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(xMax - xMin, yMax - yMin); return b; };
System.Func<string, SkyPreset> Sky = n => { var s = UnityEditor.AssetDatabase.LoadAssetAtPath<SkyPreset>("Assets/Resources/Presentation/Sky/" + n + ".asset"); if (s == null) throw new System.Exception("no sky " + n); return s; };
var skies = NewGO(root.transform, "場所の空", UnityEngine.Vector3.zero);
// 範囲は部屋＋壁＋外壁が映る所。廊下は次の部屋の空にする
Box(skies, "場所の空：T1 閉じた部屋（黒）", 28f, 29f, 40f, 49f).gameObject.AddComponent<SkyArea>().Setup(Sky("Sky_黒"), SkyArea.ModeChoice.LookDown, false, 1, 1.2f);
Box(skies, "場所の空：T2 吹き抜け（見下ろす青空）", 40f, 29f, 56f, 49f).gameObject.AddComponent<SkyArea>().Setup(Sky("Sky_青空"), SkyArea.ModeChoice.LookDown, false, 1, 1.2f);
Box(skies, "場所の空：T3 記憶の部屋（白い空間）", 56f, 29f, 66f, 49f).gameObject.AddComponent<SkyArea>().Setup(Sky("Sky_白い空間"), SkyArea.ModeChoice.LookDown, false, 1, 1.2f);
// カメラの範囲：T1 と T3 は部屋ぴったり（画面より小さい＝真ん中に止まり、まわりに外が見える）。T2 は少し広め
var cams = NewGO(root.transform, "カメラの範囲", UnityEngine.Vector3.zero);
foreach (var c in new[]{ Box(cams, "カメラの範囲：T1（小さい部屋＝真ん中に止まる）", 29.5f, 31f, 40.5f, 47.5f), Box(cams, "カメラの範囲：T2", 40f, 30f, 56.5f, 47.5f), Box(cams, "カメラの範囲：T3（小さい部屋＝真ん中に止まる）", 56.5f, 33f, 64.5f, 45.5f) })
  { var ca = c.gameObject.AddComponent<CameraArea>(); SetProp(ca, "priority", 1); }
// 場所の色味（塔の中は暗く冷たく）・ランプの明かり
var look = NewGO(root.transform, "見た目（色味・明かり）", UnityEngine.Vector3.zero);
{ var b = Box(look, "場所の色味：塔の中", 28f, 29f, 66f, 49f); var t = b.gameObject.AddComponent<AreaTone>(); SetProp(t, "color", new UnityEngine.Color(0.62f, 0.66f, 0.85f)); SetProp(t, "intensity", 0.5f); SetProp(t, "priority", 1); }
var lamp = new UnityEngine.Color(1f, 0.66f, 0.36f);
foreach (var p in new[]{ new UnityEngine.Vector4(34.5f, 41.5f, 1.1f, 4.5f), new UnityEngine.Vector4(49.5f, 41.5f, 1.0f, 5f), new UnityEngine.Vector4(60.5f, 40f, 0.6f, 3.5f) }) {
  var l = MapLookMenu.CreateLight("ランプの明かり", new UnityEngine.Vector2(p.x, p.y), lamp, p.z, p.w, true); l.transform.SetParent(look.transform, true); }

// ---- マップの範囲（MapBounds）を北の塔の中まで広げる（mapchip_test が 66×28 で作る。プレイヤーはこの外へ出られない）----
{ MapBounds mb = null; foreach (var g in scene.GetRootGameObjects()) { mb = g.GetComponentInChildren<MapBounds>(true); if (mb != null) break; }
  if (mb == null) throw new System.Exception("MapBounds がない（先に mapchip_test）");
  var sr = mb.GetComponent<UnityEngine.SpriteRenderer>();
  const float TotalW = 66f, TotalH = 50f;
  mb.transform.position = new UnityEngine.Vector3(TotalW / 2f, TotalH / 2f, 0f);
  mb.transform.localScale = new UnityEngine.Vector3(TotalW / sr.sprite.bounds.size.x, TotalH / sr.sprite.bounds.size.y, 1f);
  mb.gameObject.name = "マップの範囲（見えない絵。シーン全体 66×50 マス）";
  Log.Append("map bounds=").Append(sr.bounds.min).Append("〜").Append(sr.bounds.max).Append("\n"); }

UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
Log.Append("saved=").Append(UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene)).Append("\n");
return Log.ToString();
