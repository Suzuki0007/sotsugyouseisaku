// S04「入口でシグルと出会う」（外）：塔の入口に男が立っている → 男は何も言わず、先に中へ入る → ノアも入る → S04_2。影の絵（kari_s04_shadow）もここで作る
// @helpers
// @tiledmap
const int MW = 20, MH = 34;
Begin("S04", "塔への道", MW, MH, true, "白い廃墟", "昼", "雪");
Cells("外の地面", 0, MW - 1, 0, MH - 1);
{ int w = 128, h = 160; var px = new UnityEngine.Color32[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float u = (x - 63.5f) / 62f, v = (y - 74f) / 80f; float d = UnityEngine.Mathf.Sqrt(u * u + v * v) + 0.06f * UnityEngine.Mathf.Sin(x * 0.17f + y * 0.09f); px[y * w + x] = new UnityEngine.Color(0.02f, 0.02f, 0.04f, UnityEngine.Mathf.Clamp01((1f - d) * 2.4f) * 0.94f); } SavePng("kari_s04_shadow", w, h, px); }
Spawn(10f, 5f);
// 塔の扉（北川さんの Kabe.1）と、道の両わきのがれき
for (int x = 0; x < MW; x++) for (int y = 0; y < 5; y++) { if ((x == 9 || x == 10) && y < 3) continue; Pic("塔の壁", Chip("Kabe.1"), x + 0.5f, 29.5f + y, 4, 1f, null); }
Rect("塔の入口（暗い）", 10f, 30.5f, 2f, 3f, new UnityEngine.Color(0.05f, 0.05f, 0.08f), 5, null);
Block("塔の壁（左）", 4.4f, 30.5f, 9f, 3.4f); Block("塔の壁（右）", 15.6f, 30.5f, 9f, 3.4f); Block("入口の奥", 10f, 32f, 2.4f, 3f);
Block("道の左", 2.6f, 15f, 5.2f, 32f); Block("道の右", 17.4f, 15f, 5.2f, 32f);
foreach (var p in new[]{ new[]{4f, 10f, 4.4f, 20f}, new[]{16.4f, 13f, 3.4f, 200f}, new[]{3.4f, 19f, 5f, 80f}, new[]{16.6f, 23f, 4.6f, 130f}, new[]{4f, 27f, 3f, 40f} }) { var g = Pic("大きな歯車", Chip("Haguruma.1"), p[0], p[1], 60, p[2], null); g.transform.rotation = UnityEngine.Quaternion.Euler(0f, 0f, p[3]); }
foreach (var p in new[]{ new[]{4f, 9f}, new[]{16f, 12f}, new[]{3.6f, 17f}, new[]{16.4f, 20f}, new[]{4.2f, 25f}, new[]{15.8f, 27f} }) Prop("がれき", p[0], p[1]);
var sigle = Sigle(10f, 26.6f); sigle.GetComponent<UnityEngine.SpriteRenderer>().sprite = Spr("Assets/res_kari/kari_player/Sigle-behind.png"); var see = GO("見る所：入口の男", 10f, 26.4f, null).transform;
EV = room.transform.Find("着いたとき").gameObject; Open(2f);
// 近づく → 男は振り返りかけて、やめる → 先に中へ
Seq("入口でシグルと出会う"); Bars(1.2f, see, 1.4f, true); Face(0); Wait(0.8f); SFace(sigle, 1); Wait(1.2f); Say("……"); Back(0f, -0.35f, 0.5f); SFace(sigle, 0); Wait(0.6f); SWalk(sigle, 0f, 3.2f, 2.4f); Hide(sigle); Wait(0.8f); EndBars(0.8f);
var meet = Zone("出会う所", 10f, 22f, 10f, 1f, 1, ""); Hide(meet);
Exit(10f, 29.9f, 2.6f, 0.8f, "S04_2");
Finish(); return Log.ToString();
