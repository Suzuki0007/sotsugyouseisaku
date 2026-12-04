// S04_2「1-2 と同じ廊下」（Stage1_2 の Room_1_Rouka と同じ形：28×6、下の入口は右寄り、その真上が正面の扉、左端の奥が扉A）
// 入る → 扉が閉まって真っ暗 → ランタン → 影とがれきが降る → 左へ逃げる（捕まるとランタンの後から）→ 左端でシグルが助ける → 扉A を壊して先へ → S04_3。S05・S06 を直して戻ると、正面の扉が開いて S07（奥地）へ
// 先に s04（影の絵）
// @helpers
// @tiledmap
Hall("S04_2", "塔の廊下", new[]{ new[]{0, 9, 28, 6} }, -0.4f, 7.9f, 28.4f, "喪失", 0.5f, 0.97f, 1f); RT = 15; RC = 14f;
foreach (var f in new[]{ "Flag_S04_2_Lantern", "Flag_S04_2_Open" }) MakeFlag(f);
South(21); Walls(); Spawn(22f, 9.9f); SpawnAt("S04_2_Restart", 21.6f, 12.4f); SpawnAt("S04_2_FromHall", 2.2f, 12.2f);
var gateA = Door(2f); var front = Door(22f);
// 置く物（壁ぎわ）
Win(8f, 0.8f); Win(14f, 0.8f); foreach (var x in new[]{ 5f, 11.2f, 17.4f }) Prop("本棚", x, 15.02f); Prop("がれき", 9.6f, 9.6f); Prop("割れた板", 12.8f, 9.7f).transform.localScale = new UnityEngine.Vector3(0.7f, 0.7f, 1f); Prop("倒れた椅子", 16.2f, 14.2f); Prop("歯車（立てる）", 6.6f, 14.2f); Prop("がれき", 18.6f, 9.5f); Prop("歯車（転がる）", 4.4f, 9.8f); Pipe("奥の壁の管（左）", 3, 20, 17); Pipe("奥の壁の管（右）", 23, 26, 17); var glow = PipeGlow("管の光", 3, 20, 17, 4); SkyCog(6f, 19.4f, 4f, 4f); SkyCog(20f, 19.2f, 5f, -4f);
var lp1 = WLamp(20f, 1f); var lp2 = WLamp(24.4f, 1f); var lp3 = WLamp(3.8f, 0.8f); var rigR = Rig("右の灯り", new[]{ lp1, lp2 }); var rigL = Rig("左の灯り", new[]{ lp3, WLamp(9.6f, 0.8f), WLamp(16f, 0.9f) }); var held = Held(); held.SetActive(false);
var lantern = Prop("ランタン（置く）", 22f, 13.4f); { var l = Lamp("小さな光", 22f, 13.6f, 0.9f, 2f, lantern.transform); l.AddComponent<LightFlicker>(); }
var laneL = Block("暗闇の壁（左）", 20.4f, 12f, 0.5f, 6.4f); var laneR = Block("暗闇の壁（右）", 23.6f, 12f, 0.5f, 6.4f);
var rubble = GO("入口をふさぐがれき", 22f, 9.4f, null); for (int i = 0; i < 6; i++) { var p = Prop("がれき", 20.8f + i * 0.48f, 9.2f + (i % 2) * 0.35f); p.transform.SetParent(rubble.transform, true); } rubble.SetActive(false);
// 影
var chaser = Pic("黒い影", K("kari_s04_shadow"), 25.6f, 11.2f, 120, 1.3f, null); chaser.GetComponent<UnityEngine.SpriteRenderer>().sharedMaterial = unlit; foreach (var sx in new[]{ -0.32f, 0.32f }) Rect("目", 25.6f + sx, 11.7f, 0.16f, 0.1f, new UnityEngine.Color(1f, 0.97f, 0.85f), 121, chaser.transform).transform.localScale = new UnityEngine.Vector3(0.14f, 0.09f, 1f);
Seq("捕まった → ランタンの後から"); Hear(HearingEventAction.Kind.Deep, 0.3f); Fade(0, 0.8f); Wait(0.6f); { var a = EV.AddComponent<SceneChangeEventAction>(); SetProp(a, "sceneName", "S04_2"); SetProp(a, "spawnPointId", "S04_2_Restart"); }
var touch = Zone("影にふれた", 25.6f, 11.2f, 1.3f, 1.6f, 1, ""); touch.transform.SetParent(chaser.transform, true); { var rb = touch.AddComponent<UnityEngine.Rigidbody2D>(); rb.bodyType = UnityEngine.RigidbodyType2D.Kinematic; }
chaser.AddComponent<ChaseNoah>(); chaser.SetActive(false);
var sigle = Sigle(8.4f, 11.4f); sigle.SetActive(false); var sigle2 = Sigle(22f, 12.8f); sigle2.name = "シグル（正面の扉で待つ）"; sigle2.GetComponent<UnityEngine.SpriteRenderer>().sprite = Spr("Assets/res_kari/kari_player/Sigle-behind.png"); sigle2.SetActive(false);
var white = Rect("白い光", RC, 12f, 60f, 40f, UnityEngine.Color.white, 300, null); white.SetActive(false);
var markLeft = GO("見る所：左", 12f, 12.4f, null).transform; var mid = GO("見る所：追い詰められた所", 4f, 12.2f, null).transform; var lookFront = GO("見る所：正面の扉", 22f, 13.2f, null).transform; var lookLan = GO("見る所：ランタン", 22f, 12.6f, null).transform;
// ---- 着いたとき（はじめて）：扉が閉まる → 真っ暗 → ランタンの小さな光 ----
EV = room.transform.Find("着いたとき").gameObject; When(new[]{ new object[]{ "Flag_S04_2_Lantern", false }, new object[]{ "Flag_S04_2_Done", false } });
Open(0f); Bars(1.2f, null, 0f, true); Se("SE-06_Door/Se_door_force_open"); Shake(0.3f, 1.2f, true); Fade(1, 2f); Face(1); Wait(0.8f); Back(0f, 0.4f, 0.5f); Wait(0.6f); Face(0); Bars(1.2f, lookLan, 1.4f, true); Wait(0.8f); EndBars(0.8f);
// ---- 逃げ込むところ（左端）：助けの場面 ----
Seq("追い詰められる → 助けられる"); Bars(1.15f, mid, 0.8f, true); WalkTo(1.8f, 11.4f, 0.8f); Face(3); Wait(0.6f); Back(-0.3f, 0f, 0.4f); Mute(true); Wait(0.8f); Mute(false);
Se("SE-04_Bang/Se_bang_sigul_attack"); Swap(new[]{ white }, new[]{ chaser }); Shake(0.4f, 1f, true); Hear(HearingEventAction.Kind.Muffled, 0f); Dark(0.5f, 4f, 0f); Light(rigL, true, 0.4f, false); Swap(new[]{ sigle }, new[]{ white }); SWalk(sigle, -3.6f, 0f, 2.2f); SFace(sigle, 2); Wait(0.6f);
Hear(HearingEventAction.Kind.Clear, 1.2f); Say("帰れ、と聞こえた。"); Wait(0.3f); Back(-0.25f, 0f, 0.4f); Wait(0.6f); Say("はじめて届いた、\n誰かの声だった。"); Hear(HearingEventAction.Kind.Slight, 3f);
SWalk(sigle, -2.8f, 1.8f, 1.8f); Wait(0.9f); SFace(sigle, 0); Se("SE-22_Puzzle/Se_wall_break"); Shake(0.35f, 0.8f, false); Swap(new UnityEngine.GameObject[0], gateA); Wait(0.8f); Say("男は、なくした記憶を\n探しているという。"); SWalk(sigle, 0f, 1.4f, 1.2f); Hide(sigle); Say("探すものは違っても、\n道は同じだった。"); EndBars(0.8f); SetDone(); EV.AddComponent<AutoSaveEventAction>();
var goal = Zone("逃げ込む所", 1.3f, 12f, 2.4f, 5.6f, 1, ""); Hide(goal); goal.SetActive(false);
// ---- ランタン：影とがれきが降ってくる → 左へ ----
Seq("ランタンを拾う"); Se("SE-07_Lantern/Se_lantern_pickup"); var pickSeq = EV; Dark(0.85f, 3.4f, 1.2f); Light(rigR, true, 1f, true); Wait(0.8f); Shake(0.2f, 0.8f, true); Face(3); Wait(0.4f);
Se("SE-03_Dosun/Se_dosun_monster_fall"); Swap(new[]{ rubble, chaser }, new UnityEngine.GameObject[0]); foreach (var g in new[]{ rubble, chaser }) { var a = EV.AddComponent<MoveObjectEventAction>(); SetProp(a, "targetKind", 0); SetProp(a, "target", g.transform); SetProp(a, "type", 0); SetProp(a, "offset", new UnityEngine.Vector2(0f, 8f)); SetProp(a, "duration", 0.35f); SetProp(a, "ease", 1); SetProp(a, "waitUntilDone", g == chaser); }
Se("SE-20_Monster/Se_monster_roar"); Shake(0.35f, 0.7f, false); Back(-0.4f, 0f, 0.35f); Wait(0.4f); Bars(1f, markLeft, 0.9f, true); Wait(0.5f); Bars(1f, null, 0.7f, true); Face(2); EndBars(0.4f); SetF("Flag_S04_2_Lantern"); EV.AddComponent<AutoSaveEventAction>();
var pick = Zone("ランタン", 22f, 13.2f, 2.2f, 2f, 0, "ひろう"); EV = pickSeq; Swap(new[]{ goal, held }, new[]{ lantern, laneL, laneR, pick });
// ---- 捕まったあと：影が出たところから ----
Seq("着いたとき（逃げるところから）"); When(new[]{ new object[]{ "Flag_S04_2_Lantern", true }, new object[]{ "Flag_S04_2_Done", false } }); Fade(0, 0f); Swap(new[]{ rubble, chaser, goal, held }, new[]{ lantern, laneL, laneR, pick }); Dark(0.85f, 3.4f, 0f); Light(rigR, true, 0f, false); Face(2); Fade(1, 1f);
// ---- 助けられたあと（S05・S06 がまだ） ----
System.Action Calm = () => { Fade(0, 0f); Swap(new[]{ rubble, held }, new[]{ lantern, laneL, laneR, pick, gateA[0], gateA[1] }); Dark(0.4f, 4.4f, 0f); Light(rigR, true, 0f, false); Light(rigL, true, 0f, false); Fade(1, 1.2f); };
Seq("着いたとき（助けられたあと・左がまだ）"); When(new[]{ new object[]{ "Flag_S04_2_Done", true }, new object[]{ "Flag_TC_WestPipeOn", false } }); Calm();
Seq("着いたとき（助けられたあと・右がまだ）"); When(new[]{ new object[]{ "Flag_S04_2_Done", true }, new object[]{ "Flag_TC_WestPipeOn", true }, new object[]{ "Flag_TC_EastPipeOn", false } }); Calm();
// ---- 2 つ直して戻った：正面の扉が開く ----
Seq("着いたとき（正面の扉が開く）"); When(new[]{ new object[]{ "Flag_S04_2_Done", true }, new object[]{ "Flag_TC_WestPipeOn", true }, new object[]{ "Flag_TC_EastPipeOn", true }, new object[]{ "Flag_S04_2_Open", false } }); Calm(); Show(sigle2); Wait(0.4f); Bars(1f, markLeft, 1.6f, true); foreach (var p in glow) { Show(p); Se("SE-22_Puzzle/Se_candle_light"); Wait(0.35f); } Bars(1f, lookFront, 1.6f, true); Wait(0.6f); Se("SE-22_Puzzle/Se_door_open"); Shake(0.2f, 1.4f, false); Swap(new UnityEngine.GameObject[0], front); Wait(1f); SWalk(sigle2, 0f, 2f, 1.8f); Hide(sigle2); Wait(0.5f); Bars(1f, null, 1.6f, true); EndBars(0.6f); SetF("Flag_S04_2_Open"); EV.AddComponent<AutoSaveEventAction>();
Seq("着いたとき（正面の扉は開いている）"); When(new[]{ new object[]{ "Flag_S04_2_Open", true } }); Calm(); Swap(glow, front);
// 何度入り直しても・ロードしても同じ：ランタンは拾ったまま、開いた扉は開いたまま
React("Flag_S04_2_Lantern", new[]{ held }, new[]{ lantern, laneL, laneR, pick }); React("Flag_S04_2_Done", new[]{ rubble }, new[]{ gateA[0], gateA[1] });
// ---- 出口 ----
DoorExit(2f, "S04_3"); Seq("出口 → S07"); Fade(0, 1.2f); { var a = EV.AddComponent<SceneChangeEventAction>(); SetProp(a, "sceneName", "S07"); SetProp(a, "spawnPointId", "S07_Entrance"); } Zone("出口（奥地）", 22f, RT - 0.1f, 1.6f, 1f, 1, "");
Finish(); return Log.ToString();