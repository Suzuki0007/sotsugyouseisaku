---
name: scene-recipe
description: CT プロジェクトで、シーンにイベント・仕掛け・敵などをまとめて組み立てる（または作り直す）ときの手順。組み立ての C#（レシピ）を .claude/skills/scene-recipe/recipes/ に残し、scripts/run.ps1 で開いている Unity エディタに実行させる。シーンに物を置く・作り直す・既存のレシピの順番を知りたいときに使う。
---

# scene-recipe：シーンの組み立てをレシピで行う

シーンに物をまとめて置く作業（Stage1_2 の一層の序盤、ティンパニ部屋、OP など）は、手でつつかずに **C# のレシピ**で組み立てる。
レシピはリポジトリに残すので、別の会話でも同じ物を作り直せる（前は使い捨ての場所に置いていて、作り直しの順番がわからなくなっていた）。

## 使い方

```powershell
$r = ".claude/skills/scene-recipe/scripts/run.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -File $r -List                  # レシピの一覧（1行目のコメント）
powershell -NoProfile -ExecutionPolicy Bypass -File $r -Recipe stage1_2_door  # 実行
powershell -NoProfile -ExecutionPolicy Bypass -File $r -Recipe "a,b,c"        # 続けて実行（12-04。エディタの確かめ・フォントの退避は 1 回。1 つ失敗したら残りは流さない）
```

- 再生中・**開いているシーンに保存していない変更があるとき**は止まる（ユーザーの作業かもしれない。聞いてから）。
- レシピの中で `OpenScene` → 組み立て → `SaveScene` まで行う。**シーンを保存するので、実行する前にユーザーに「何のために保存するか」を伝える**（CLAUDE.md の約束）。
- 実行したら：参照（フラグ・会話・プレハブ）が入っているかを eval で確かめ、`unity-check -SceneCheck`、必要なら `unity-playtest`。

## 新しいレシピを書く

1. `recipes/<シーン>_<内容>.cs` を作る。**1行目は「// 何を作るか」のコメント**（一覧に出る）。
2. `// @helpers` の行を入れると、`recipes/_helpers.cs`（SetProp・SetList・NewGO・Flag・Dlg・MakeSeq・AddTalk・AddWait・OpenSceneSafe・Log）が前に付く。
3. **作り直せる形にする**：ルートのオブジェクトを探して消してから作る（何度実行しても同じ結果）。部品を足すだけのレシピは「もうあれば足さない」。
4. 最後に `return Log.ToString();` で、作った物・入れた参照を返す（確かめやすい）。
5. フラグ・会話などのアセットは、シーンを開いたあとで読み直す（シーンを開くと前に読んだ参照が外れることがあった：ティンパニの TimpaniRoom のクリアのフラグ）。

## 今あるレシピと順番（作り直すとき）

| シーン | 順番 | 注意 |
|---|---|---|
| 上陸（Stage1_0〜Stage1_2 入口、11-20） | `landing_0_assets`（フラグ・メモ・砂漠の怪物の EnemyData・スチルの取り込み設定。何度でも）→ `landing_1_stage1_0`（Stage1_0：OP_はじめ を作り直す・ルート「上陸（Stage1_0）」・演出の Canvas を消して作る。海の当たり判定をオフ・出現位置を小舟の上へ）→ `landing_2_stage1_1`（Stage1_1：ルート「上陸（Stage1_1）」・演出の Canvas を消して作る。F1_01 の範囲をオフ）→ `landing_3_stage1_2`（Stage1_2：着いたときの頭に扉を閉める〜OP_02k を差し込む。**`stage1_2_events` で作り直したら、そのあとにもう一度流す**） | 会話は先に `Scenario_Landing.csv` を取り込む。各レシピはそのシーンだけ（順番は自由） |
| Stage1_1 | `stage1_1_op` → `autosave_points` | ルート「OP」を消して作る |
| Stage1_2 | `stage1_2_events` → `stage1_2_door` → `autosave_points` → `audio_3_scenes` → `landing_3_stage1_2` | events は「Stage1_2_イベント」を消して作るので、扉・オートセーブ・音も消える。11-19 から助けの場面は合流せず扉A → 書斎（先に `shosai_0_assets` と会話の取り込みが要る） |
| Stage1_3（書斎） | `shosai_0_assets` → `shosai_1_scene` → `shosai_2_contents` | 0＝フラグ・アイテム・メモ・一言（何度でも）。1＝シーンがなければ Stage_1_Boss をコピーし、ルート「書斎（Stage1_3）」を消して作り直す。**1 のあとは必ず 2**。**中身（イベント・調べる物）だけ変えたときは 2 だけ流せる**（11-20〜。2 が `StripContents` で前の中身を外してから作る。最初から作ったときと部品の数が同じなのを確かめた）。座標は仮素材の README の中心ピクセル（本棚・譜面箱は 11-20 に変えた） |
| Title_Tiledmap（Tiledmap_Stage 用のタイトル） | `title_tiledmap` | 写しがあれば欄だけ直す |
| S01〜S09・S04_2・S04_3（Tiledmap_Stage。序章と第一章） | `s01`〜`s09`・`s04_2`・`s04_3`（共通の型 `_tiledmap`。`// @tiledmap`） | 何度でも。`s07` は先に `s07_kari_assets`・`mapchip_sound_depth`。`s02`（足跡）→ `s03`・`s04`。`s05`・`s06` は Stage1_4W・4E の写し（元は変えない） |
| Stage1_4（T字通路） | `corridor_0_assets` → `corridor_1_scene` → `corridor_2_contents` | 0＝フラグ（何度でも）。1＝シーンがなければ Stage1_3 をコピーし、ルート「T字通路（Stage1_4）」を消して作り直す。**1 のあとは必ず 2**。中身だけ変えたときは 2 だけ流せる。座標は 2160×1440 の左上ピクセル（指示書の配置表） |
| 音（全シーン・データ・プレハブ） | `audio_1_sedata` → `audio_2_assets` → `audio_3_scenes` → `audio_4_footstep_outdoor`（Stage1_1 の外の足音）。**11-15 から同じことを割り当て表 `Docs/素材の割り当て/2026-11-14_BGM_SE.tsv` で流せる**（`asset-intake` の `apply.ps1`。素材の入れ直しはこちらを使う） | 2026-11-14 の BGM・SE の素材。1＝SeData を作る（音量をそろえる）、2＝プレハブ・データの欄、3＝5 シーンの欄・BGM の条件（保存する）。何度実行しても同じ。**Stage1_2・Stage_1_Boss のイベントのレシピで作り直したら `audio_3_scenes` をもう一度**（演出の音・足した鐘やうなり声の部品が消えるため） |
| Stage_1_Boss | `stage1_3_1_room` → `2_pegs` → `3b_enemies` → `3c_bullet` → `4_link` → `4b_calmsprite` → `5_flow` → `autosave_points` | 1_room は「ティンパニ部屋」を消して作るので、**後の全部をやり直す**。`3a_enemydata` はアセット（EnemyData・行動・攻撃・フラグ）を作る/上書きするので、ふだんは実行しない。`6_barks`（11-14）は TimpaniBarks を一言データに移した一度きりのレシピ（スクリプトは削除済みなので、もう実行できない。`5_flow` は戦闘エリアの戦闘中フラグ `Flag_Timpani_InBattle` を入れる形に直した） |
| SceneGameOver | `gameover_keyboard` | |
| 序章（Prologue_Shore・Prologue_Dark、12-04） | `prologue_0_assets` → `prologue_1_shore` → `prologue_2_dark` | 0＝仮の絵 `kari_pro_*`・フラグ `Flag_Pro_*`（アセットだけ・何度でも）。1・2＝`MapchipSceneBuilder.Create` でシーンを作り（なければ Stage1_4 をコピー）中身を作り直して保存・Build Settings に足す。会話は先に `Scenario_Prologue.csv` を取り込む。2 は広間の扉の絵（`hall_0_assets`）を使う。保存の直後にシーンが「変更あり」に戻ることがある → 次のレシピの前に保存し直す |
| 広間（Stage1_Hall、12-04） | `hall_0_assets` → `hall_1_scene` | 0＝仮の絵（巨大な楽器 `kari_hall_giant_low/mid/upper/top`・門 `kari_hall_gate_leaf`・石段 `kari_hall_passage` など）・フラグ `Flag_Hall_*`。1＝部屋・吹き抜け・楽器・場面・仮の「直したことにする」台・試しの状態（`Assets/Data/Debug/試しの状態/Stage1_Hall.asset`）。南の出口は `Prologue_Dark` の北へ、ほかの出口は行き先なし（止めてある） |
| 色と光の案（序章 2 つ・広間、12-04） | 上の各シーンのレシピのあと `look_plan` | 案のプリセット（`Mood_案A/B/C_*`・`Light_案A/B/C_*`）を作り、3 シーンの色調・光・空・場所の色味・闇の壁の穴の光を、シーンごとに選んだ物に替える（先頭の `SHORE`＝今／A／月夜・`DARK`＝今／B・`HALL`＝今／A。「今」で元の色）。シーンのレシピを流し直したら、これも流し直す |
| Test_Mapchip（マップチップの見え方を試す・東に見本の「浜辺と遺跡」。11-25） | `mapchip_tiles` → `mapchip2_import` → `mapchip_connect_tiles` → `mapplan_assets` → `mapprops_assets` → `mapchip_test` → `mapchip_beach` → `mapchip_tower` → `mapchip_staging` →（`trace_props_assets`）→ `mapchip_sound_depth` | mapchip_sound_depth＝北の「音と奥行きの見本」（11-29。回廊の続きと R1 歌う音楽生物・R2 いない人の部屋・R3 見晴らし。設計図の y≧141 を消してから塗る＝何度でも。MapBounds を 66×176 に。**mapchip_staging を流したら必ずこれも**〔staging が y≧52 を消し、MapBounds を 66×146 に戻すため〕。仮の歌 `Assets/SE/仮/` をコードで作り、SceneBgm に条件つきのルール「調律の部屋（見本）」を足す）。trace_props_assets＝いない人の跡の仮の絵（コードで描く `Assets/Images/Mapchip/仮/`）と小物のプリセット 4 つ（アセットだけ・何度でも）。mapchip_staging＝北西の「演出の館」（11-29 マップ演出。回廊と 8 部屋。**塔の中の設計図に塗り足す**＝mapchip_tower を流したら必ずこれも。tower が MapBounds を 66×56 に戻すので、これが 66×146 にする。ルート「演出の館（Test_Mapchip_Staging）」と、Grid（塔の中）の子の Tilemap 2 つ・歩ける範囲の子の「演出：」で始まる歩けない形を消して作る。最初に自分の使う所〔x≦29 かつ y≧38、または y≧52〕の設計図のマスを消してから塗るので、**これだけ何度流しても同じ**〔11-29。部屋をこの外に置くと消えないので、置き場所を変えたら消す範囲も直す〕）。mapprops_assets＝小物のプリセット 12 個（ランタン 2 つを 11-29 に足した）・部屋のテーマ 5 つ（11-29。アセットだけ・何度でも）。mapchip_tower＝北の塔の中の見本（11-29 段階 9。機関室・書斎・記憶の部屋。設計図の塔の中・つながる配管・小物の置き場の処理・部屋のテーマ・調律の台座で色が戻る。MapBounds を 66×56 に広げる＝test を流し直したら tower も）。mapplan_assets＝設計図のマス 9 種・壁の素材「石」・パレット「設計図」（11-29。アセットだけ・何度でも）。beach は 11-29 から設計図を塗って `MapPlanBuilder.BuildAll`（壁・影・歩ける範囲を手で書かない）。mapchip2_import＝11-29 のチップ 11 枚の仕上げ（配管 2 枚を 1 マスずつにも切る・本棚と板は足元が基準・1 マスのタイル 11 個・パレットの -8・-9 段・Fix Seams。アセットだけ・何度でも。画像を Mapchip にコピーしてから）。tiles＝追加タイル（Kabe.2・Umi.2 の向き違い、ランダム反転の Rule Tile、影）とパレットの下の段（アセットだけ・何度でも）。test＝なければ Stage1_4 をコピー、ルート「マップチップの試し（Test_Mapchip）」と「Grid（Mapchip）」を消して作る。beach＝「浜辺と遺跡（Test_Mapchip_Beach）」と「Grid（浜辺と遺跡）」を消して作る（**test を流したら beach も**＝通り道・MapBounds がそろう）。Build Settings には入れない。値は `rules/scenes.md` |
| （アセット） | `portrait_and_title` | Sigle.asset・UI_TitleImage の取り込み設定・Title の背景 |

**レシピに入っていない、後から変えた値**（作り直すと戻る → 作り直したら入れ直す）：
- `3a_enemydata` のあとで調整したもの：`Attack_Timpani_Ring_Hard`（12 方向×2 回・0.8 秒あけ）・`Attack_Timpani_Spiral`（3 本×14 回）・`Attack_Timpani_Rock` の落とす数 5／0.3 秒／歩ける範囲全体／狙う割合 0.15／ずれ 1.5／間 1.8／アイテム 8%、行動の落石の回数（通常 1・激しい 2・もっと激しい 2、間隔 0.7・0.8・0.8）。値の一覧は `.claude/rules/timpani.md`。
- 手で直したシーンの物は、レシピに入っていない。手で変えたと聞いたら、作り直す前にユーザーに確かめる。

## よくある落とし穴
- `GameObject.Find` は表示されている物だけ。非表示の物は親から `transform.Find`。
- `[SerializeReference]` の行動（敵の行動パターン）は SerializedObject の `managedReferenceValue` で入れる。
- 会話は `DialogueCsv` で作った DialogueData を使う（`Assets/Data/Dialogue/<Scenario_xx>/<ID>.asset`）。会話を直すなら CSV を直して取り込み直す（`dialogue-csv` スキル）。
