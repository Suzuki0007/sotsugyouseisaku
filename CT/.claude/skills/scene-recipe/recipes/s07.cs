// S07「昔のあの子みたいだね」（奥地）：廊下でつながった 3 部屋を探索し、太鼓（回して締める）・鐘（落ちた舌を拾って付ける）・笛（つまった汚れをこする）を好きな順に直す → 奥の扉で声がそろう → 鐘の一言 → S08
// 先に s07_kari_assets・mapchip_sound_depth（仮の歌）
// @helpers
// @tiledmap
Hall("S07", "奥地", new[]{ new[]{3, 9, 10, 4}, new[]{13, 9, 5, 2}, new[]{18, 9, 10, 4}, new[]{28, 9, 5, 2}, new[]{33, 9, 12, 4} }, 2.6f, 7.1f, 45.4f, "喪失", 0.5f, 0.45f, 4.4f); Restores("温かい日常", "塔の中の暗がり");
foreach (var f in new[]{ "Flag_S07_Drum", "Flag_S07_Clapper", "Flag_S07_Bell", "Flag_S07_Flute" }) MakeFlag(f);
South(5); Walls(); Spawn(6f, 9.8f); SkyCog(8f, 17f, 5f, 4f); SkyCog(23f, 17.4f, 5.4f, -4f); SkyCog(39f, 17f, 6f, 3f);
const float DX = 39f; var gate = Door(DX);
// 部屋ごとの物
Prop("本棚", 4.4f, 13.02f); Prop("がれき", 11.6f, 9.6f); Prop("割れた板", 4f, 10f).transform.localScale = new UnityEngine.Vector3(0.7f, 0.7f, 1f); Prop("歯車（立てる）", 11.8f, 12.3f); Prop("本棚", 19.4f, 13.02f); Prop("本棚", 26.8f, 13.02f); Prop("作業机", 20f, 9.7f); Prop("がれき", 27f, 9.6f); Prop("がれき", 34f, 9.5f); Prop("水たまり", 42.4f, 9.8f); Prop("歯車（転がる）", 36f, 9.6f); Prop("本棚", 43.6f, 13.02f); Pipe("奥の壁の管", 38, 43, 15); Fog(24f, 10f, 1f); Fog(40f, 10f, 1f);
RT = 11; WLamp(15.5f, 0.5f).AddComponent<LightFlicker>(); WLamp(30.5f, 0.5f).AddComponent<LightFlicker>(); RT = 13;
var winA = Win(6.8f, 1.1f); var winB = Win(21.4f, 1.1f); var winC = Win(35.2f, 1.1f); // 窓の光は最初から差し込んだまま（仕掛けのごほうびに使わない）。ごほうびは壁のランプ
var rigD = Rig("太鼓の部屋のランプ", new[]{ WLamp(8.6f, 0.9f), WLamp(10.8f, 0.9f) }); var rigB = Rig("鐘の部屋のランプ", new[]{ WLamp(23.4f, 0.9f), WLamp(25.2f, 0.9f) }); var rigF = Rig("笛の部屋のランプ", new[]{ WLamp(37.3f, 0.9f), WLamp(40.7f, 0.9f) }); Held();
// 楽器：壊れた姿（暗い）と直った姿（明るい・光る）
System.Func<string, string, float, float, UnityEngine.GameObject[]> Inst = (n, art, x, y) => { var b = Pic(n + "（壊れている）", K(art), x, y, 98, 1.25f, null); b.GetComponent<UnityEngine.SpriteRenderer>().color = new UnityEngine.Color(0.42f, 0.42f, 0.48f); Block(n + "の足元", x, y - 0.1f, 1.2f, 0.6f); var f = Pic(n + "（直った）", K(art), x, y, 98, 1.25f, null); Lamp("歌の光", x, y + 0.5f, 1.2f, 4f, f.transform); f.SetActive(false); return new[]{ b, f }; };
var drum = Inst("太鼓の音楽生物", "kari_s07_creature_drum", 9f, 11.2f); var bell = Inst("鐘の音楽生物", "kari_s07_creature_bell", 24f, 11.2f); var flute = Inst("笛の音楽生物", "kari_s07_creature_flute", 35.6f, 11.4f);
// 太鼓：回して締める
Seq("太鼓を直す"); Face(0); Tremble(drum[0].transform, 1, 0.5f, 0.03f, 0.03f); Hand("最後のひと巻き", "[E] 長押しで ゆっくり締める", drum[0].transform); Se("SE-16_Peg/Se_peg_success_1"); Swap(new[]{ drum[1] }, new[]{ drum[0] }); Hop(drum[1].transform); Se("SE-22_Puzzle/Se_candle_light"); Light(rigD, true, 0.8f, true); SetF("Flag_S07_Drum"); EV.AddComponent<AutoSaveEventAction>(); var zDrum = Zone("太鼓", 9f, 10f, 2.4f, 1.6f, 0, "さわる"); Hide(zDrum);
// 鐘：舌を拾って付ける
var clap = GO("鐘の舌", 26.2f, 11.8f, null); Pic("絵", Chip("Haguruma.3"), 26.2f, 11.8f, 60, 0.5f, clap.transform).transform.localPosition = UnityEngine.Vector3.zero; Lamp("光", 26.2f, 11.8f, 0.9f, 1.6f, clap.transform).AddComponent<LightFlicker>();
Seq("鐘の舌を拾う"); Se("SE-08_ItemPickup/Se_item_pickup"); Tremble(bell[0].transform, 1, 0.5f, 0.03f, 0.03f); SetF("Flag_S07_Clapper"); EV.AddComponent<AutoSaveEventAction>(); var zClap = Zone("鐘の舌", 26.2f, 11.4f, 1.6f, 1.6f, 0, "ひろう"); Swap(new UnityEngine.GameObject[0], new[]{ clap, zClap });
Seq("鐘を直す"); Face(0); Hand("部品をはめる", "[E] 長押しで はめる", bell[0].transform); Se("SE-23_Bell/Se_bell_clocktower"); Swap(new[]{ bell[1] }, new[]{ bell[0] }); Hop(bell[1].transform); Se("SE-22_Puzzle/Se_candle_light"); Light(rigB, true, 0.8f, true); SetF("Flag_S07_Bell"); EV.AddComponent<AutoSaveEventAction>(); var fixBell = EV;
Seq("鐘を調べる（舌がない）"); Face(0); Tremble(bell[0].transform, 2, 0.5f, 0.02f, 0.04f); var zBell = Zone("鐘", 24f, 10f, 2.4f, 1.6f, 0, "さわる"); EV = fixBell; Hide(zBell);
// 笛：こする
Seq("笛を直す"); Face(0); Hand("こする", "[E] こする", flute[0].transform); Se("仮/Se_kari_one_note"); Swap(new[]{ flute[1] }, new[]{ flute[0] }); Hop(flute[1].transform); Se("SE-22_Puzzle/Se_candle_light"); Light(rigF, true, 0.8f, true); SetF("Flag_S07_Flute"); EV.AddComponent<AutoSaveEventAction>(); var zFlute = Zone("笛", 35.6f, 10.2f, 2.4f, 1.6f, 0, "さわる"); Hide(zFlute);
// 直した見た目を、ロードしても保つ
React("Flag_S07_Drum", new[]{ drum[1] }, new[]{ drum[0], zDrum }); React("Flag_S07_Clapper", new UnityEngine.GameObject[0], new[]{ clap, zClap }); React("Flag_S07_Bell", new[]{ bell[1] }, new[]{ bell[0], zBell }); React("Flag_S07_Flute", new[]{ flute[1] }, new[]{ flute[0], zFlute });
// 条件つきの調べる（上から順に、合った物を 1 つ）
System.Action<UnityEngine.GameObject, object[][]> Rules = (g, rows) => { var so = new UnityEditor.SerializedObject(g.GetComponent<ItemInteraction>()); var rs = so.FindProperty("rules"); rs.arraySize = rows.Length; for (int i = 0; i < rows.Length; i++) { var ru = rs.GetArrayElementAtIndex(i); var need = (string[])rows[i][1]; ru.FindPropertyRelative("label").stringValue = need.Length == 0 ? "まだ" : "そろった"; ru.FindPropertyRelative("sequence").objectReferenceValue = ((UnityEngine.GameObject)rows[i][0]).GetComponent<EventSequence>(); ru.FindPropertyRelative("markCompleted").boolValue = false; ru.FindPropertyRelative("consumeItems").boolValue = false; ru.FindPropertyRelative("conditions").arraySize = 0; var fc = ru.FindPropertyRelative("flagConditions"); fc.arraySize = need.Length; for (int k = 0; k < need.Length; k++) { fc.GetArrayElementAtIndex(k).FindPropertyRelative("flag").objectReferenceValue = Flag(need[k]); fc.GetArrayElementAtIndex(k).FindPropertyRelative("state").enumValueIndex = 0; } } so.ApplyModifiedPropertiesWithoutUndo(); };
var noClap = evRoot.Find("鐘を調べる（舌がない）").gameObject; Rules(zBell, new[]{ new object[]{ fixBell, new[]{ "Flag_S07_Clapper" } }, new object[]{ noClap, new string[0] } });
// 奥の扉：3 つそろうと、音楽生物が集まる
var defs = new[]{ new object[]{ "kari_creature_fixed", 36.6f, 11.6f }, new object[]{ "kari_harmonica_clean", 41.4f, 11.6f }, new object[]{ "kari_s07_creature_drum", 37f, 10f }, new object[]{ "kari_s07_creature_bell", 41f, 10f }, new object[]{ "kari_s07_creature_flute", 42.2f, 10.9f } }; var lights = new System.Collections.Generic.List<UnityEngine.Rendering.Universal.Light2D>(); var cr = new System.Collections.Generic.List<UnityEngine.GameObject>(); var song = new System.Collections.Generic.List<SeData>(); for (int i = 1; i <= 3; i++) song.Add((SeData)A("Assets/SE/仮/Se_kari_song_" + i + ".asset"));
foreach (var d in defs) { float x = (float)d[1], y = (float)d[2], fx = x < DX ? 30f : 47f; var g = Pic("集まる音楽生物", K((string)d[0]), x, y, 98, 1f, null); lights.Add(Lamp("歌の光", x, y + 0.5f, 0f, 2.2f, g.transform).GetComponent<UnityEngine.Rendering.Universal.Light2D>()); g.SetActive(false); cr.Add(g); }
var chorus = GO("声を合わせる（歌と光）", DX, 10f, null).AddComponent<Chorus>(); chorus.EditorSet(lights, song); UnityEditor.EditorUtility.SetDirty(chorus);
var sigle = Sigle(39f, 11.4f); sigle.GetComponent<UnityEngine.SpriteRenderer>().sprite = Spr("Assets/res_kari/kari_player/Sigle-behind.png"); var sigleS = Sigle(42.8f, 12f); sigleS.name = "シグル（見ている）"; sigleS.SetActive(false); var ring = GO("見る所：囲まれたノア", DX, 11f, null).transform;
System.Action<int> Sing = kind => { var a = EV.AddComponent<ChorusEventAction>(); SetProp(a, "chorus", chorus); SetProp(a, "kind", kind); };
Seq("声を合わせる"); Bars(1.05f, ring, 1.4f, true); Swap(new[]{ sigleS }, new[]{ sigle, flute[1] }); SFace(sigleS, 2); WalkTo(DX, 10.4f, 1f); Face(1); Wait(0.5f); Sing(0);
for (int i = 0; i < cr.Count; i++) { float x = (float)defs[i][1]; Show(cr[i]); var a = EV.AddComponent<MoveObjectEventAction>(); SetProp(a, "targetKind", 0); SetProp(a, "target", cr[i].transform); SetProp(a, "type", 0); SetProp(a, "offset", new UnityEngine.Vector2(x < DX ? -6f : 4.6f, 0f)); SetProp(a, "duration", 2.4f + i * 0.4f); SetProp(a, "ease", 2); SetProp(a, "waitUntilDone", false); }
Wait(2.2f); Face(2); Wait(1f); Face(3); Wait(1f); foreach (var c in cr) Hop(c.transform); Sing(1); Color(1f, 4f); Wait(2.6f);
Bars(1.3f, cr[3].transform, 1.4f, true); Hop(cr[3].transform); Say("昔のあの子みたいだねぇ、\nと鐘は笑った。"); Wait(1f); Bars(1.1f, ring, 1.4f, true); Face(3); Wait(0.6f); Say("「あの子」が誰なのか、\n誰も教えてくれなかった。");
SFace(sigleS, 1); Wait(1.4f); Se("SE-22_Puzzle/Se_door_open"); Shake(0.14f, 1.2f, false); Swap(new UnityEngine.GameObject[0], gate); SWalk(sigleS, -3.8f, 0.6f, 2.4f); SWalk(sigleS, 0f, 1.4f, 1.2f); Hide(sigleS); { var a = EV.AddComponent<ChorusEventAction>(); SetProp(a, "chorus", chorus); SetProp(a, "kind", 2); SetProp(a, "seconds", 2f); } EndBars(0.8f); SetF("Flag_Sigle_Joined"); SetDone(); var all = EV;
Seq("まだそろっていない"); SFace(sigle, 1); Wait(0.5f); Say("まだ、歌が足りない。"); SFace(sigle, 0); var zDoor = Zone("奥の扉", DX, 11.4f, 3.4f, 1.8f, 0, "さわる"); Rules(zDoor, new[]{ new object[]{ all, new[]{ "Flag_S07_Drum", "Flag_S07_Bell", "Flag_S07_Flute" } }, new object[]{ EV, new string[0] } }); EV = all; Hide(zDoor);
React("Flag_S07_Done", new UnityEngine.GameObject[0], new[]{ zDoor, gate[0], gate[1], sigle });
EV = room.transform.Find("着いたとき").gameObject; Open(2f);
DoorExit(DX, "S08");
Finish(); return Log.ToString();