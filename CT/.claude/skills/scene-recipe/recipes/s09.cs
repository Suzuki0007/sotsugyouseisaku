// S09「シグルの左腕が止まる」（窓の回廊）：夕日の回廊を男の後ろについて歩く → ノアが窓を見ている間に、男の左腕が一瞬止まる（寄らない・音もない。見逃してよい）→ 男は先で待っている → 奥の扉で「第一章　おわり」
// @helpers
// @tiledmap
Hall("S09", "窓の回廊", new[]{ new[]{-4, 9, 24, 2}, new[]{20, 9, 6, 4} }, 0f, 7.1f, 26.4f, "通常", 0.5f, 0.45f, 4.4f);
Walls(); Block("来た道（戻れない）", 0.6f, 10f, 1f, 2.6f); RX = 3; RT = 11; Spawn(3f, 10.2f);
foreach (var x in new[]{ 3f, 7f, 11f, 15f }) Win(RX + x, 1.4f); foreach (var x in new[]{ 1f, 5f, 9f, 13f }) WLamp(RX + x, 0.8f); SkyCog(5f, 16.6f, 5f, 5f); SkyCog(13f, 17f, 6.4f, -3f); SkyCog(22.6f, 18.6f, 4f, 5f); Prop("がれき", RX + 8.4f, 10.5f); Prop("がれき", 25f, 9.6f); Prop("割れた板", 21.4f, 12f).transform.localScale = new UnityEngine.Vector3(0.7f, 0.7f, 1f);
RT = 13; WLamp(24.8f, 0.6f); Rect("奥へ続く暗がり", 23f, RT + 1.1f, 1.8f, 2.2f, new UnityEngine.Color(0.02f, 0.02f, 0.03f), 6, null);
var sigle = Sigle(RX + 5.8f, 10.2f); sigle.GetComponent<UnityEngine.SpriteRenderer>().sprite = Spr("Assets/res_kari/kari_player/Sigle2-right.png");
Held(); Open(2f);
Seq("腕が止まる"); SWalk(sigle, 3.2f, 0f, 2.6f); Face(0); Tremble(sigle.transform, 1, 0.4f, 0.015f, 0.015f); Wait(0.9f); SWalk(sigle, 4.6f, 0f, 3.4f); SFace(sigle, 2); Wait(0.6f); Face(3); Wait(0.5f); Say("置いていく、と言ったのに、\n男はそこで待っていた。"); Wait(0.6f); SWalk(sigle, 6.4f, 0f, 3.2f); SWalk(sigle, 0f, 3.2f, 2f); Hide(sigle);
var z = Zone("腕が止まる所", RX + 4f, 10.4f, 0.8f, 3f, 1, ""); Hide(z);
EV = room.transform.Find("着いたとき").gameObject; When(new[]{ new object[]{ "Flag_S09_Done", false } });
Seq("第一章おわり"); Fade(0, 3f); Say("第一章　おわり"); SetDone(); EV.AddComponent<AutoSaveEventAction>(); Wait(100000f); Zone("出口", 23f, RT - 0.1f, 1.6f, 1f, 1, "");
Seq("見たあとにロードしたとき（暗転のまま止まる）"); Fade(0, 0f); Wait(100000f); When(new[]{ new object[]{ "Flag_S09_Done", true } });
Finish(); return Log.ToString();