// S08「博士の記録」（書斎。Stage1_3 の簡単版）：北の壁ぎわに太鼓 4 台・真ん中に机・北西に出口。机の記録を読む → 光った太鼓を順に 4 回たたくだけ（楽譜の謎・鍵・暗号・リズムはなし）→ 男が子どもの絵に目をとめ、遅れて歩き出す → S09
// @helpers
// @tiledmap
Hall("S08", "書斎", new[]{ new[]{2, 9, 15, 5} }, 1.6f, 7.1f, 17.4f, "通常", 0.55f, 0.45f, 4.4f); RT = 14; RC = 9.5f; Restores("温かい日常", "塔の中の暗がり");
South(14); Walls(); Spawn(15f, 9.8f); var gate = Door(3.6f); const string KZ = "Assets/Images/Map/Stage1_3/Karisozai/";
Prop("本棚", 16f, 14.02f); Prop("がれき", 3.4f, 9.5f); Prop("割れた板", 16f, 12.4f).transform.localScale = new UnityEngine.Vector3(0.6f, 0.6f, 1f); Win(9.5f, 1f); Held(); WLamp(6.6f, 0.9f); WLamp(12.4f, 0.9f); SkyCog(5f, 18.4f, 4.4f, 4f); SkyCog(14f, 18.6f, 5f, -4f);
var desk = Prop("作業机", 9.5f, 10.4f); Block("机の足元", 9.5f, 10.3f, 1.8f, 0.6f); Pic("書きかけの楽譜", Spr(KZ + "score_on_desk.png"), 9.5f, 10.9f, 105, 0.6f, null); Lamp("机の灯り", 9.5f, 11f, 0.9f, 3f, null); Prop("カップ", 8.9f, 10.9f);
var draw = Pic("子どもの絵", Spr(KZ + "floor_marks.png"), 4.8f, 10.4f, 6, 0.5f, null);
var still = Cog("壁の歯車（止まっている）", 2, 14.2f, 16.2f, 1.5f, 0f, 6, new UnityEngine.Color(0.62f, 0.58f, 0.62f)); var turn = Cog("壁の歯車（回る）", 2, 14.2f, 16.2f, 1.5f, 30f, 6, new UnityEngine.Color(1f, 0.86f, 0.66f)); turn.SetActive(false);
var sigle = Sigle(5.8f, 12f); var see = GO("見る所：書斎", 7f, 11.6f, null).transform;
// 太鼓 4 台（左ほど大きい）
float[] xs = { 7f, 9.3f, 11.4f, 13.3f }, sz = { 1.3f, 1.15f, 1f, 0.85f }; var drums = new UnityEngine.GameObject[4]; var rigs = new LightRig[4]; var zones = new UnityEngine.GameObject[4];
for (int i = 0; i < 4; i++) { drums[i] = Pic("太鼓 " + (i + 1), Drum(), xs[i], 12.7f, 60, sz[i], null); Block("太鼓の足元 " + (i + 1), xs[i], 13f, 1.3f, 1f); rigs[i] = Rig("太鼓の光 " + (i + 1), new[]{ Lamp("光", xs[i], 13.2f, 1.3f, 2.6f, null) }); }
Look("子どもの絵", 4.8f, 10f, 1.6f, 1.4f, new[]{ "つないだ手だけ、\n何度も塗り直してある。" });
for (int i = 3; i >= 0; i--) { Seq("太鼓 " + (i + 1) + " をたたく"); Face(0); Se("SE-16_Peg/Se_peg_success_" + UnityEngine.Mathf.Min(3, i + 1)); Hop(drums[i].transform); Light(rigs[i], false, 0.6f, false);
  if (i < 3) { Light(rigs[i + 1], true, 0.6f, false); Tremble(drums[i + 1].transform, 1, 0.3f, 0.03f, 0.03f); Show(zones[i + 1]); }
  else { Bars(1.05f, see, 1.4f, true); Swap(new[]{ turn }, new[]{ still }); Color(0.45f, 3f); Wait(1.2f); SFace(sigle, 2); Wait(1.4f); SFace(sigle, 1); Wait(1.2f); SFace(sigle, 0); Se("SE-22_Puzzle/Se_door_open"); Swap(new UnityEngine.GameObject[0], gate); SWalk(sigle, -2.2f, 1f, 1.8f); SWalk(sigle, 0f, 1.6f, 1.2f); Hide(sigle); EndBars(0.8f); SetDone(); EV.AddComponent<AutoSaveEventAction>(); }
  zones[i] = Zone("太鼓" + (i + 1), xs[i], 12f, 1.6f, 1.2f, 0, "たたく"); Hide(zones[i]); zones[i].SetActive(false); }
Seq("博士の記録"); Face(0); Say("『塔の子らは、歌を覚えた。\nきょうも、二人で歌っていた』"); Light(rigs[0], true, 0.8f, true); Tremble(drums[0].transform, 2, 0.4f, 0.03f, 0.03f); Show(zones[0]); var z = Zone("博士の記録", 9.5f, 9.6f, 2.6f, 1.4f, 0, "読む"); Hide(z);
EV = room.transform.Find("着いたとき").gameObject; Open(2f);
React("Flag_S08_Done", new[]{ turn }, new[]{ z, zones[0], zones[1], zones[2], zones[3], gate[0], gate[1], sigle, still }); DoorExit(3.6f, "S09");
Finish(); return Log.ToString();