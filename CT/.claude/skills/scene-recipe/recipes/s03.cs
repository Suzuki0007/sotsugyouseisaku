// S03「塔を見上げる」：2 人の足跡（大きい足跡は途中でぷつりと終わる）→ 立ち止まる → 塔の全景（下から頂上へ。頂上で少し止まる）→ S04。操作なし
// @helpers
// @tiledmap
const int MW = 22, MH = 18;
Begin("S03", "塔の前の砂地", MW, MH, true, "白い廃墟", "昼", "雪");
Cells("外の地面", 0, MW - 1, 0, MH - 1); Spawn(11f, 4f);
{ var rnd = new System.Random(8); System.Action<string, float, float, float, float> Print = (n, x, y, rot, a) => { if (rnd.NextDouble() < 0.22) return; var g = Pic("足跡", K("kari_s02_print_" + n + "_" + (1 + rnd.Next(3))), x, y, 4, 1f, null); g.transform.rotation = UnityEngine.Quaternion.Euler(0f, 0f, rot); g.GetComponent<UnityEngine.SpriteRenderer>().color = new UnityEngine.Color(1f, 1f, 1f, a); };
  for (int i = 0; i < 6; i++) Print("kairos", 9.7f + (i % 2 == 0 ? -0.24f : 0.24f), 3.4f + i * 0.95f, i % 2 == 0 ? 9f : -9f, 0.9f - i * 0.1f);
  for (int i = 0; i < 30; i++) Print("sigle", 12f + (i % 2 == 0 ? -0.08f : 0.08f), 3f + i * 0.42f, 0f, 0.75f); }
foreach (var p in new[]{ new[]{4.4f, 12.6f, 3.6f, 40f}, new[]{18f, 13.4f, 4.6f, 200f} }) { var g = Pic("大きな歯車", Chip("Haguruma.1"), p[0], p[1], 60, p[2], null); g.transform.rotation = UnityEngine.Quaternion.Euler(0f, 0f, p[3]); }
Prop("がれき", 16.4f, 10.6f); Prop("割れた板", 5.8f, 9.4f);
Open(0f); Bars(1.25f, null, 0f, true); Fade(1, 2f); Move(null, 0f, 4f, 4.5f, true); Face(2); Wait(1.2f); Se("SE-05_Rumble/Se_rumble_long"); Shake(0.16f, 2.4f, false); Back(0f, -0.4f, 0.5f); Wait(1.6f); Face(0); Wait(0.8f);
{ var a = EV.AddComponent<StillShowEventAction>(); SetProp(a, "sprite", Spr("Assets/Images/UI/Still/tower_still_placeholder_lowangle.png")); SetProp(a, "fadeSeconds", 2f); SetProp(a, "closeMode", 2); SetProp(a, "motion", (int)StillView.Motion.LookUp); SetProp(a, "motionSeconds", 9f); SetProp(a, "scaleFrom", 2f); SetProp(a, "scaleTo", 2f); SetProp(a, "panFrom", -1f); SetProp(a, "panTo", 1f); SetProp(a, "holdCinemaBars", true); SetProp(a, "waitUntilDone", true); }
// 頂上まで上がったら少し止める（鐘。言葉はなし）→ そのまま切り替える
Wait(7.2f); Se("SE-23_Bell/Se_bell_clocktower"); Wait(2.8f); Fade(0, 0.3f); { var a = EV.AddComponent<StillCloseEventAction>(); SetProp(a, "seconds", 1.2f); SetProp(a, "waitUntilDone", true); } GoNext("S04", 0f);
Finish(); return Log.ToString();