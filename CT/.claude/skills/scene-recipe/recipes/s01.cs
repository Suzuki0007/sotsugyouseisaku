// S01「霧の海の小舟と手紙」：水音と小さな灯り → 手紙（動かさない 1 枚の絵）→ 遠くの鐘（ノアには届かない）で灯りがゆれて消える → S02。操作なし
// 海は北川さんの Umi、小舟は sunahama_hune。手紙だけ仮の絵（差出人はにじみ）
// @helpers
// @tiledmap
const int MW = 20, MH = 26;
Begin("S01", "霧の海", MW, MH, true, "白い廃墟", "昼", "雪");
// 仮の手紙（文字は読めない線。差出人はにじみ）
{ int w = 160, h = 168, H0 = 56; var px = new UnityEngine.Color32[w * h]; var paper = new UnityEngine.Color32(238, 232, 216, 255); var edge = new UnityEngine.Color32(196, 186, 164, 255); var ink = new UnityEngine.Color32(108, 100, 104, 255);
  for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = (y < H0 ? new UnityEngine.Color32(0, 0, 0, 0) : (x < 2 || y < H0 + 2 || x >= w - 2 || y >= h - 2 || x == w / 2) ? edge : paper);
  for (int l = 0; l < 5; l++) for (int x = 16; x < 144 - l * 9 % 30; x++) if ((x * 7 + l * 13) % 11 < 8) px[(H0 + 92 - l * 13) * w + x] = ink;
  for (int y = 10; y < 30; y++) for (int x = 92; x < 146; x++) { float d = UnityEngine.Mathf.Pow((x - 119) / 26f, 2) + UnityEngine.Mathf.Pow((y - 20) / 9f, 2); if (d < 1f) px[(H0 + y) * w + x] = UnityEngine.Color32.Lerp(new UnityEngine.Color32(120, 116, 132, 255), paper, d); }
  var tex = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGBA32, false); tex.SetPixels32(px); tex.Apply(); string path = "Assets/Images/Mapchip/仮/kari_s01_letter.png";
  System.IO.File.WriteAllBytes(path, UnityEngine.ImageConversion.EncodeToPNG(tex)); UnityEngine.Object.DestroyImmediate(tex); UnityEditor.AssetDatabase.ImportAsset(path, UnityEditor.ImportAssetOptions.ForceUpdate);
  var imp = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path); imp.textureType = UnityEditor.TextureImporterType.Sprite; imp.spriteImportMode = UnityEditor.SpriteImportMode.Single; imp.spritePixelsPerUnit = 64; imp.filterMode = UnityEngine.FilterMode.Point; imp.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false; imp.SaveAndReimport(); }


{ var go = new UnityEngine.GameObject("海（Umi）"); go.transform.SetParent(plan.transform, false); var tm = go.AddComponent<UnityEngine.Tilemaps.Tilemap>(); var tr = go.AddComponent<UnityEngine.Tilemaps.TilemapRenderer>(); tr.sharedMaterial = lit; tr.sortingOrder = 0;
  var sea = (UnityEngine.Tilemaps.TileBase)A("Assets/Images/Mapchip/Umi_ランダム反転.asset"); for (int x = 0; x < MW; x++) for (int y = 0; y < MH; y++) tm.SetTile(new UnityEngine.Vector3Int(x, y, 0), sea); }
Rect("白いかすみ", MW / 2f, MH / 2f, MW, MH, new UnityEngine.Color(0.94f, 0.96f, 1f, 0.62f), 3, null);
const float CX = 10f, Y0 = 7f, DRIFT = 11f, SEC = 30f;
var boat = Pic("小舟", Spr("Assets/Images/Map/sunahama_hune.png"), CX - 0.2f, Y0 - 0.1f, 50, 1f, null);
{ var g = Pic("小さな灯り", Chip("Ranpu.1"), CX - 0.05f, Y0 + 1.05f, 51, 0.6f, boat.transform); Lamp("光", CX - 0.05f, Y0 + 1.05f, 0.5f, 1.4f, g.transform); }
Spawn(CX, Y0);
{ var g = NewGO(plan.walkArea.transform, "小舟の通り道", V(CX, Y0 + DRIFT / 2f)); var b = g.AddComponent<UnityEngine.BoxCollider2D>(); b.isTrigger = true; b.size = new UnityEngine.Vector2(3f, DRIFT + 4f); }

var lampRig = Rig("小舟の灯り", new[]{ boat.transform.Find("小さな灯り/光").gameObject });
Open(0f); Hear(HearingEventAction.Kind.Muffled, 0f); Bars(1f, null, 0f, true); Light(lampRig, true, 0.1f, false);
Move(boat.transform, 0f, DRIFT, SEC, false); Move(null, 0f, DRIFT, SEC, false); { var ms = EV.GetComponents<MoveObjectEventAction>(); SetProp(ms[ms.Length - 1], "keepIdle", true); } Fade(1, 3.5f); Se("仮/Se_kari_water_step"); Wait(2f);
Bars(1.4f, null, 4f, false); Se("仮/Se_kari_water_step"); Wait(3f); Say("ノアの世界に、音はない。"); Se("仮/Se_kari_water_step"); Wait(1f);
// 手紙：Stage1_0 の冒頭と同じ中身（今朝届いた父カイロスの手紙「塔で待っている」→ 何年も前に消えた → 鐘が鳴れば願いが叶う島・帰ってきた人はいない）
Se("SE-24_PageTurn/Se_page_turn"); { var a = EV.AddComponent<StillShowEventAction>(); SetProp(a, "sprite", K("kari_s01_letter")); SetProp(a, "fadeSeconds", 1.5f); SetProp(a, "closeMode", 2); SetProp(a, "motion", (int)StillView.Motion.None); SetProp(a, "scaleFrom", 0.8f); SetProp(a, "scaleTo", 0.8f); SetProp(a, "fit", (int)StillView.Fit.Contain); SetProp(a, "holdCinemaBars", true); SetProp(a, "waitUntilDone", true); }
Say("『塔で待っている』"); Say("何年も前に消えた、\n父からの手紙だった。");
Se("SE-24_PageTurn/Se_page_turn"); { var a = EV.AddComponent<StillCloseEventAction>(); SetProp(a, "seconds", 1.5f); SetProp(a, "waitUntilDone", true); } Wait(0.6f); Say("鐘が鳴れば、\n願いが叶うという島。"); Say("帰ってきた人は、いない。");
// 遠くの鐘：ノアは顔を上げない。灯りだけがゆれて、消える
Wait(1f); Se("SE-23_Bell/Se_bell_clocktower"); Light(lampRig, false, 1.8f, true); Wait(2.6f); Face(1); Wait(0.8f); Face(0); Wait(1.2f); GoNext("S02", 2.5f);
Finish(); return Log.ToString();