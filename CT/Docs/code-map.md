# コード構成と問題点（開発者・Claude 向け）

**毎回は自動で読み込まない**（2026-11-12 から。機能ごとの説明は `.claude/rules/`）。コードを触る前に関係する節を読み、コードを変えたら、この表も更新すること。
ファイルの参照は `Assets/Script/` からの相対パス。行番号は目安。

---

## 1. アセットのフォルダ

| フォルダ | 中身 |
|---|---|
| `Tests/Scenarios/`（Assets の外） | （11-14 F1）**テストシナリオ**：1行1命令の手順（scene・advance・warp・key・reload・expect など）。`.claude/skills/unity-playtest/scripts/scenario.ps1` が流して合格／不合格を出す。op・stage1_2_rescue・timpani・title_newgame_continue・gameover_retry。書き方は `Docs/テストシナリオの書き方.md` |
| `Assets/Scenes/` | **Build Settings：`Title` → `Stage1_1` ⇄ `Stage1_2`、`SceneGameOver`**。ファイルだけ残っているもの：`Stage1` / `Stage2`（**古い作り**：プレイヤーをシーンに直接置く）、`SampleScene`、`kari/`（仮の Start / Clear）、`Tilemap/` |
| `Assets/Prefab/` | `Players/`（Player_Noah / Player_Sigle）、`Gimmicks/Sample/`（仕掛けのサンプルの部屋）、`Enemies/`（Enemy＝古い作り。新しい作りの Enemy_Base は `Resources/Enemies/`）、`Bullet/`、`UI/`（DialoguePanel、**DialogueSystem**） |
| `Assets/Resources/` | `Items/`（ItemData。**必ずここ**。`Items/Sample/` にサンプル）、`UI/`（ItemMenu・GameMenu のプレハブ。それぞれ Resources.Load で自動生成）、`PlaceNames.asset`（場所の表示名）、`Enemies/Enemy_Base.prefab`（新しい作りの敵の共通プレハブ。仲間を呼ぶときに実行中に読む）、`UI/BattleHud.prefab`（戦闘の画面表示）、`Barks/`（相棒の一言 BarkData。`Sample/` にサンプル 16 個＝使うはオフ）、`BarkSettings.asset`（一言の見た目・出し方）、`PartyHints.asset`・`PuzzleUI.asset`・`Notes/` |
| `Assets/Data/` | `Enemies/`（EnemyData・EnemyPattern・AttackData。`Sample/`〔`Attacks/`・`Patterns/`〕にサンプル）、`Characters/`（CharacterProfile：Noah / Sigle）、`Dialogue/`（シナリオの会話：`Scenario_OP.csv`〔OP〕・`Scenario_F1.csv`〔一層〕・`Scenario_F2.csv`〔二層〕と、取り込んだ DialogueData の `Scenario_OP/`・`Scenario_F1/`・`Scenario_F2/`）、`Flags/`（GameFlag。`Flag_OP_Done`＝OP を見た、`Flag_Sigle_Joined`＝シグルが仲間になった）、`Animation/Sample/`（SpriteAnimData）、`Effect/Sample/`（EffectData） |
| `Assets/Behavior/Enemy/` | Unity Behavior の敵 AI グラフ（`Behavior Graph.asset`）と独自ノード |
| `Assets/Images/`、`Assets/BGM/`、`Assets/SE/`、`Assets/Fonts/` | 素材 |
| `Assets/res_kari/` | 仮素材（マップタイル約2000枚、仮プレイヤー画像など） |
| `Assets/_Recovery/0.unity` | Unity のクラッシュ復旧で作られたシーン（不要なら削除してよい） |
| `Docs/` | プランナー向け手順書（通しの手順書は `プランナー向け作業手順書.md`）、この文書、プログラマー向けの引き継ぎ資料（`引き継ぎ_アイテム画面以降の変更.md`） |
| `.claude/` | Claude の作業環境。`skills/`（`unity-check`：再コンパイルとコンソールの要約・シーンチェック、`unity-playtest`：再生テストの準備と後片付け〔セーブのバックアップと復元〕・キー入力、`finish-task`：作業の締め・`scripts/changes.ps1`〔Fork 同梱の Git で変更の一覧と差分の要約。読むだけ〕）、`rules/`（機能ごとの説明。`paths:` で対象のファイルを触ったときに読み込まれる）、`settings.json`（確認なしで実行してよいコマンド）。スクリプトは PowerShell 5.1 用で ASCII のみ |

---

## 2. 起動とシーン開始時の流れ

0. 起動：`AutoSave.LoadOnStartup`（BeforeSceneLoad）が旧 `save.json` をスロット1へ移す。`GameSession.Init` がプレイ時間のカウンターを作る。
   - **セーブの枠（11-13）**：オートセーブ枠 `save_auto.json`（`Save.AutoSlot` = -1）と手動の枠 `save_1〜3.json`。**自動で書くのはいつもオートセーブ枠**（シーンに着いたとき・CheckPoint・イベントの部品「オートセーブ」）。手動の枠はセーブポイントの手動セーブ（`Save.SaveToSlot`）だけが書く。終了時・タイトルへ戻るとき・シーンを読み込んだときは**書かない**（古い再開位置で進み具合だけ書かれて、ロードで進めなくなる不具合があったため）
   - **Title**：`TitleMenu` でスロットを選ぶ → `GameSession.StartNewGame`（オートセーブ枠を空にして始める）か `Continue`（`Save.LoadSlot` → 記録した場所を `PlayerSpawnPoint.PendingSpawnPointId` / `PendingPosition` に）→ `InventoryManager.ReloadFromSave` → SceneFader でステージへ
   - エディタでステージから直接再生したときだけ、デバッグウィンドウで選んだスロットをここで読む（初期値は使わない）

ステージ（Stage1_1 / Stage1_2）の開始：
1. （Title で選んだスロットのデータが Save に入っている）
2. シーンの Awake：`InventoryManager`（なければ AfterSceneLoad で自動生成。セーブから所持品を復元）、`DialogueManager`、宝箱などがセーブを読む
3. `PlayerPartySpawner.Start`（`Spawner/Player/`）
   - `PlayerSpawnPoint.ConsumePendingPosition()`（つづきから・チェックポイント）→ `ConsumePending()`（出現位置ID）→ 既定の位置 の順で出現位置を決める
   - **着いた場所を「再開する場所」として記録し、`GameSession.AutoSaveOnArrival()`**（Commit ＋ オートセーブ枠へ WriteAsync。セーブを使っていなければファイルには書かない）
   - Noah / Sigle のプレハブを Instantiate
   - `PlayerRuntimeInitializer` で、シーンの参照（`PlayerSceneContext`：Tilemap・弾プール・カメラ・UI・SceneChange・AreaAttack・BulletDeleteArea）を渡す
   - カメラ・ライフ UI・攻撃・死亡時の SceneChange などを配線し、最後に `PlayerSwitchManager.InitializePlayers`
4. `EnemySpawner`（`ObjectSpawner` 派生）が敵を出し、Behavior Graph の `TargetPlayer` と `EnemyShooter` に現在のプレイヤーを渡す（キャラ切り替えにも追従）

操作キー：移動 WASD / 矢印、調べる・会話送り E、キャラ切り替え C、**相棒を待たせる／呼ぶ F**、射撃 マウス（Sigle）、弾消しエリア Q（Noah）、範囲攻撃 Space、タイミングゲージ攻撃 R（判定 Space）、**メニュー Tab**（アイテム・ロード・タイトルへ。Esc で閉じる）。

プレイヤーの操作を止める条件は `Common/InputBlock.cs`（`InputBlock.IsBlocked`）に一本化している。

---

## 3. スクリプト一覧

状態：◎ 今の作りの中心 ／ ○ 使用中 ／ △ 古い・使われていない ／ 🛠 エディタ専用

### プレイヤー・キャラクター
| ファイル | 役割 | 状態 |
|---|---|---|
| `ObjectBase/ObjectBase.cs` → `CharaBase/CharaBase.cs` | 共通の基底（中身は空の Start / Update） | ○ |
| `CharaBase/CharacterMovement.cs` | Rigidbody2D.MovePosition で移動。`LastDirection`（最後に動いた向き。見ていない間に動く像が使う）。`LimitNextPosition`（動く前に行き先を制限。PlayerMovement がマップの範囲に収める） | ◎ |
| `Player/PlayerMapLimit.cs` | マップの範囲（`MapBounds`）に収める。`ClampToMap`（体の大きさの分だけ内側。当たり判定が無効でも形から大きさを出す）を PlayerMovement が動く前に使い、LateUpdate でも念のため戻す（物理の位置も合わせる）。**LateUpdate の順番**：PlayerFollower（0）→ PlayerMapLimit（100）→ PlayerHistory（200）→ CharacterAnimLink（300）。`DefaultExecutionOrder` で決めている（順番が崩れると、ついてくる相棒が端で震える） | ◎ |
| `Player/PlayerMovement.cs` | 操作できるかのフラグを追加。操作できなくなったら向きと速さを消す。FixedUpdate で毎回速さを 0 にしてから動かす（押されて滑らない） | ◎ |
| `Player/PlayerInput.cs` | キー入力 → 操作中キャラの移動、Q で弾消し、**マウスの左クリックで射撃**（操作中のキャラに SigleShooter があれば。Update で直接読む。Target Camera が空ならメインカメラ。`OnShot` は Input System のイベント用に残しているが未使用） | ◎ |
| `Manager/PlayerSwitchManager.cs` | Noah / Sigle の切り替え（位置の入れ替え、追従、カメラ）、`Warp`。**2人の状態** `PartyMode`（一緒／待機／別行動。`SetMode`、`ModeChanged`・`Switched` イベント）：一緒のときだけ位置を入れ替え・相棒がついてくる（待機・別行動は `PlayerFollower.Hold`、カメラだけ移る）。一緒に戻ると相棒が合流（道があれば歩く）。**待て／ついてこい**（F キー、`ToggleWait`・`TrySetMode(..., requireRoute)`・`CanPartnerReach`・`WaitCommandLocked`）。体の当たり判定（`ApplyBodyCollision`：ついてきている間だけプレハブのまま＝シグルは無効）。体力の共有（一緒＝ノア → シグル、離れる＝別々）、`PartyHealth`（一緒＝シグル、離れる＝操作中のキャラ）、`HealthOf`。**相棒の合流**（11-13）：「シグルが仲間になったフラグ」（`sigleJoinedFlag`、空なら最初から2人）が立つまでシグルを非表示にしてノア1人（`PartnerAbsent` / `IsPartnerAbsent`。体力はノアの分、C・F・`SetMode` は効かない）。`GameFlags.OnChanged` を見て、フラグが立つとノアの位置にシグルを出して一緒にする | ◎ |
| `Party/PartyModeEventAction.cs` | イベントの部品「2人の状態を変える」（状態〔変えないも可〕・操作するキャラ・待て／ついてこいのキーを使えなくする）。まだセーブしない | ◎ |
| `Player/PlayerHistory.cs`（`SeedPolyline`：曲がり角のある道を歩いてきた履歴にする）、`Player/PlayerFollower.cs` | 位置の履歴と、操作していない側の追従（何フレーム前の位置か） | ◎ |
| `Player/PlayerMapLimit.cs` | （古い行。下の PlayerMapLimit の行が新しい）マップの絵（MapBounds）と歩ける範囲の中に収める | ◎ |
| `Player/PlayerRuntimeInitializer.cs`、`Player/PlayerSceneContext.cs` | 生成したプレイヤーにシーンの参照を渡す | ◎ |
| `Player/Player_Noah/NoahMovement.cs`、`NoahAnimation.cs` / `Player_Sigle/SigleMovement.cs`、`SigleAnimation.cs` | 古い向き切り替え（SpriteAnimator があれば何もしない） | △ |
| `Player/Player_Noah/NoahDead.cs` | 死亡 → 死亡アニメ → `SceneGameOver` へ。相棒（シグル）の体力も見て、どちらが倒れてもゲームオーバー（倒れたキャラの死亡アニメ。`SetPartner`） | ◎ |
| `Player/Player_Noah/NoahBulletDeleteAreaController.cs` | Q を押している間、弾消しエリアを出す（SE 付き） | ◎ |
| `Player/Player_Noah/NoahInventory.cs`、`Data/NoahData.cs` | 鍵フラグ（`hasKey`）の古い仕組み | △（KeyItem・Treasure が使う） |
| `Player/Player_Sigle/SigleShooter.cs` | Sigle の射撃（プール・SE・エフェクト） | ◎ |
| `Player/FocusPlayer.cs`、`Player_Noah/NoahMapLimit.cs`、`Player_Noah/NoahHistory.cs` | 古い仕組み（Stage1 / Stage2 で使われている） | △ |
| `CharaBase/CharacterSorting.cs` | Sigle の描画順を Noah との上下で切り替え | ○ |
| `Gimmick/WalkArea.cs`、`WalkAreaExclude.cs` | （11-13）歩ける範囲を円・四角・多角形の組み合わせで決める（子の Collider2D を形として読み、再生中は無効にする）。**シーンに何個置いてもよい（全部を合わせた範囲）**。多角形の輪郭が2つ以上なら内側は穴（偶奇判定）、子に `WalkAreaExclude`（歩けない形）を付けるとその形は抜ける（⋮「歩けない形を追加（円／四角）」）。`Clamp`（外・歩けない形の中なら一番近い歩ける所へ）・`Contains`・`TryGetBounds`・`TryRandomPoint`・`Signature`（形が変わったかの目印）・`ContainsPoint`／`ShapeCount`（エディタでも使える。シーンチェック用）。プレイヤー（`PlayerMapLimit.ClampToMap` の最後）・敵の移動・敵と相棒の道（`MapArea` 経由）が使う。Stage_1_Boss のティンパニ部屋で使用 | ◎ |
| 🛠`Gimmick/Editor/WalkAreaEditor.cs`、`WalkAreaMask.cs` | （11-13 D 段階2）WalkArea の Inspector：「マスク画像から作る」（白い所の輪郭をマーチングスクエアでなぞり、ダグラス・ポイカーで間引いて、子「マスクから作った範囲」の PolygonCollider2D に。内側の輪郭は穴）・「今の形をマスク画像に書き出す」（白黒 PNG）・形を足すボタン。WalkArea にマスク画像・合わせるマップの絵・線の細かさ・白とみなす明るさの欄と `BuildTester`（エディタ用の速い判定） | ◎ |
| 🛠`AssetTools/Editor/`（`AssetImportRules`・`AssetWalker`〔＋`AssetKey`〕・`AssetReplacer`〔＋`AssetReplaceWindow`〕・`AssetMapApplier`・`SoundListWindow`） | （11-15）**素材の取り込み**：音の一覧（Tools > 素材 > 音の一覧＝試聴・音量・聞こえ方・使っている所）、フォルダごとの取り込みの決まり（`Assets/Data/AssetTools/取り込み設定.tsv`、新しいファイルだけ）、プレハブ・データ・シーンの見回りの土台、仮素材の差し替え（Tools > 素材 > 仮素材を差し替える）、割り当て表（`Docs/素材の割り当て/*.tsv`）でまとめて入れる（Tools > 素材 > 割り当て表を試す／流す）。スキル `asset-intake`・`rules/asset-tools.md`・`Docs/素材の取り込み.md` | ◎ |
| 🛠`AssetTools/Editor/MapchipSeamFix.cs` | （11-25）**マップチップの継ぎ目（タイルの間の細い線）の対策**（Tools > Mapchip > Fix Seams・`MapchipSeamFix.Fix()`／`Describe()`）。`Assets/Images/Mapchip` の画像を Sprite・Point・圧縮なし・ミップなし・Clamp・Full Rect に（PPU・分け方・ピボットは変えない）、Sprite Packer Mode が無効なら V2 に、アトラス `Assets/Images/Atlas/Mapchip.spriteatlasv2`（フォルダごと・回転なし・詰めない・余白 4・余白をふちの色で埋める・Point・圧縮なし）を作り直してパック。何度押してもよい | ◎ |
| `Signal/`（`GameSignal`・`Signals`・`SendSignalEventAction`・`SignalListener`、🛠`Editor/SignalMenu`） | （11-14 C1）**合図**：出来事に名前（GameSignal アセット）を付けて送り（`Signals.Send`、部品「合図を出す」）、「合図を受けたら」（送り元の絞り込み・条件・回数・間隔・遅らせる → イベント・フラグ・一言）で受ける。最近の合図の記録（デバッグウィンドウ「合図」）。`rules/signals.md`・`Docs/合図の使い方.md` | ◎ |
| `Signal/StandardSignals.cs` | （11-14 C2）**標準の合図**：ID の一覧と、今ある static イベント（ペグ・ティンパニ・守り・すぐ効くアイテム・敵を倒した・オートセーブ）から合図を出す橋渡し。戦闘エリア（始まった・勝った・負けた）・ダメージ／体力が少ない（BarkWatcher）・ペグが進まない（TimpaniRoom）はその場所から出す。アセットは `Assets/Data/Signals/標準/`（Tools > 合図 > 標準の合図を作る）。一言のきっかけ「合図が来た」（BarkTrigger.Signal） | ◎ |
| `Map/Room.cs`、🛠`Map/Editor/RoomMenu.cs`・`RoomChecks.cs`・`RoomEditor.cs` | （11-13 D 段階3）**部屋**：`Room`（名前・ID・種類・部屋の絵・メモ。目印と点検）。Hierarchy 右クリック > 部屋 > 普通／戦闘／謎解きの部屋（選んだ絵に合わせて、歩ける範囲・カメラの範囲・出現位置・着いたとき〔非表示〕、戦闘エリア＋勝ったときのオートセーブ、スイッチ→答え合わせ→扉＋オートセーブを作る。`RoomMenu.Build`）。Inspector に点検の一覧（`RoomChecks`。シーンチェックの `CheckRooms` も同じ）と「カメラの範囲を部屋の絵に合わせる」 | ◎ |
| `Map/MapDebugView.cs`、`Map/MapReach.cs` | （11-13 D 段階4）デバッグ用：ゲーム画面に範囲の線（緑＝歩ける範囲・赤＝歩けない形・水色＝マップの範囲。`MapDebugView.Show`）／今いる場所から調べる物・出口・出現位置へ歩いて行けるか（NavMesh2D の小さい体。`MapReach.Check`・`Report`）。デバッグウィンドウ「マップの範囲」と `event.ps1 -ShowArea` / `-Reach` から使う | ◎ |
| `Map/MapArea.cs` | （11-13 D 段階1）**マップの範囲の窓口**。歩ける範囲＝WalkArea → マップの絵（`MapBounds`）→ Tilemap（`PlayerSceneContext`）、映す範囲＝マップの絵 → Tilemap。`TryGetViewRect`（カメラ）・`TryGetWalkRect`・`HasWalkShape`・`Contains`・`Clamp`。FocusCamera（CameraArea がない所）・Enemy の `ClampToMap`（止められている間は収めない）・NavMesh2D（床：WalkArea があればその形どおりに 0.2 マスの升目で作る）・PartyRoute（まっすぐの線が範囲の外を通らないか）が使う | ◎ |
| `Party/GuardGauge.cs` | （11-13）守り（弾消し）のゲージ。置いたシーンだけ、弾消しを出せる時間とリチャージを決める（空になると決めた量までたまるまで出せない）。画面の HP の下に「シグルの守り（Q）」のゲージ。`Use`（`NoahBulletDeleteAreaController` が呼ぶ）・`Refill`・`BoostRecharge`・`ResetGauge`・`Emptied`・`Ready`。Stage_1_Boss で使用 | ◎ |
| `Item/InstantPickup.cs` | （11-13）触れるとすぐ効くアイテム（回復／守りのゲージ）。持ち物に入らない・セーブしない。決めた時間で点滅して消える。`Spawn`・`Picked`・`Appeared`。プレハブ `Prefab/Gimmicks/Timpani/Item_Heal`・`Item_GuardBoost` | ◎ |
| `Timpani/TimpaniUnit.cs` | （11-13）ティンパニ1台。ペグが締まるたびに周りの弾を消し敵を止める、全部締まると敵をおとなしくする（`Kill`・絵の差し替え・♪・回復アイテム）。`Calmed`・`AttacksCleared` | ◎ |
| `Timpani/TimpaniRoom.cs` | （11-13）ティンパニの部屋全体。調律できた数で敵の段階を進めるフラグを立てる、全部でクリアのフラグ・`AllCalmed`・イベント | ◎ |
| （削除）`Timpani/TimpaniBarks.cs` | 11-14 C3 で削除。ティンパニ戦の一言は一言データ `Resources/Barks/Timpani/`（きっかけ「合図が来た」、条件 `Flag_Timpani_InBattle`） | − |
| `Timpani/TimpaniPeg.cs` | （11-13）ティンパニのペグ。調べるとリズムゲーム（縮む輪が中心の輪に重なるときに E）、決めた回数の成功で締まり GimmickState が ON。ゲームは止まらない・離れると中断・使えるキャラ（ノアだけ）。色と印（◆◇・♪）で進み具合。`Succeeded`・`Missed`・`Tightened`（static イベント）。（11-20）初めて始めるときのイベント（終わったらそのまま始まる）・説明を見たフラグ・遊んでいる間の案内の文（輪の下、`{n}`＝あと何回）・案内の文字（書斎の T2 で使用。空なら前と同じ）。プレハブ `Prefab/Gimmicks/Timpani/Peg.prefab` | ◎ |
| `Scene/SceneChangeEventAction.cs` | （11-13）イベントの部品「シーンを移る」（シーンの `SceneChange.ChangeScene` を呼ぶ。イベントの最後に置く）。Stage1_2 の正面の扉 → Stage_1_Boss | ◎ |
| `Camera/CameraShake.cs`、`ShakeEventAction.cs` | （11-13）画面を揺らす。描画の間だけカメラの位置をずらす（`RenderPipelineManager.begin/endCameraRendering`）ので、FocusCamera の追従とぶつからない。イベントの部品「画面を揺らす」 | ◎ |
| `StageDarkness/DarknessEventAction.cs` | （11-13）イベントの部品「暗さ・視界を変える」（暗さとプレイヤーの明かりの半径を同時に、時間をかけて。セーブから戻るときは最後の値） | ◎ |
| `Event/Actions/FaceDirectionEventAction.cs`、`MoveObjectEventAction.cs` | （11-13）イベントの部品「キャラの向きを変える」「物を動かす」（ずらした位置から／へ・目的の物へ〔動いていても追う〕。敵が降ってくる・岩がどく・弾が飛ぶ。動かすもの・向かう先にノア／シグルも選べる〔再生中に探す。待機・別行動のときに使う〕。12-04「向きを変えない（後ずさり）」：動かす間 `CharacterAnimLink.HoldFacing`。「歩く動きをしない（乗り物に乗る）」：`HoldIdle`。小舟など） | ◎ |
| `Party/Bark/Bark.cs`（11-13 の変更） | シグルが仲間になる前（`PlayerSwitchManager.IsPartnerAbsent`）は、自動の一言（`Fire`）だけ出さない。イベントから出す一言（`Play`・`PlayLines`）は出せる（Stage1_2 のノアの「逃げなきゃ！」） | ◎ |
| `Camera/MapCameraAspect.cs` | （11-13）マップを写すカメラを画面の中央の 4:3 にし（`Camera.rect`）、左右（上下）に帯（並び順 -1000 の Overlay Canvas）を出す。FocusCamera の付いたカメラにシーン読み込み時に自動で付く。比率・帯の色は Inspector。UI は画面全体（16:9）を使う | ◎ |
| `Map/Look/DropShadow2D.cs` | （11-25）**影を付ける**：絵（SpriteRenderer）と同じ形を黒く半透明にして右下にずらして描く（隠れた子＝シーンに保存しない、`[ExecuteAlways]` でエディタでも見える）。絵・反転が変わったら合わせる。濃さ・ずらす量・縦の長さ・並び順 | ◎ |
| `Map/Look/GroundTint.cs`・`Map/Look/CloudShadow.cs`、`Map/Look/Editor/MapOverlayMaker.cs` | （11-27）**地面の色むら**（並び順 2 の Tiled の絵。暗い所・暖かい明るい所のもやもや。強さ＝色の不透明さ）・**流れる雲の影**（並び順 120。LateUpdate で絵を動かし、くり返しの幅で回す・1/64 マスにそろえる）。`MapOverlayMaker`：Hierarchy 右クリック > マップの見た目 > 地面の色むら／流れる雲の影（MapBounds の範囲）、絵 `Assets/Images/MapLook/`（くり返してもつながる値のノイズ。Tools > マップの見た目 > 色むら・雲の影の絵を作り直す）、`CreateGroundTint`／`CreateCloudShadow` はレシピから | ◎ |
| `Map/Look/GroundFog.cs`、`Map/Look/Editor/MapAirMaker.cs` | （11-27）**床をはう霧**（ふちのぼけた霧の絵を sin で往復・濃さもゆらす、並び順 6、置いた場所で時間をずらす）・**光の中のちり**（Particle System：prewarm・Box・ノイズ・色のフェード・`Mat_Weather_Unlit`・並び順 105・粒の上限は範囲×3〔8〜60〕）。メニュー Hierarchy 右クリック > マップの見た目、絵 `Assets/Images/MapLook/床をはう霧.png`（PPU 32＝8×4 マス） | ◎ |
| `Map/Look/Editor/MapLightSpriteMaker.cs` | （11-27）**光だまり（絵の明かり）・窓の光（型抜き）**：Light 2D の Sprite（影なし）を作るメニュー（Hierarchy 右クリック > マップの見た目）と絵（`Assets/Images/MapLook/光だまり.png`・`窓の光.png`、128px・PPU 64＝Scale 1 で 2 マス）。`CreatePool`／`CreateWindow` はレシピから | ◎ |
| `Map/Look/AutoShade.cs`、`Map/Look/Editor/AutoShadeEditor.cs` | （11-25）**隅の影**：影用の Tilemap に付け、床・壁の Tilemap から、壁ぎわ（上・左右・縁の乗ったマス）を薄い影、角を濃い影で塗る（Inspector の「影を塗り直す」・`AutoShadeEditor.Rebuild`） | ◎ |
| `Map/Look/AreaTone.cs` | （11-25）**場所の色味**：四角（BoxCollider2D、再生中は当たり判定を切る）に操作中のキャラが入ると、全体の光の色・明るさをなめらかに変える（優先度・秒数）。出ると元の値。（11-26）反映は演出の窓口 `PresentationDirector` の「範囲」の層（シーンの既定の光より強く、部品「光を変える」・回想より弱い）。前の `AreaToneDriver` は消した。`StageDarkness` があるシーンでも働く（暗さはこの上に掛かる） | ◎ |
| `Map/Look/LightFlicker.cs` | （11-25）**明かりのゆらぎ**：Light 2D の明るさ・大きさをパーリンノイズでゆらす（たいまつ・水面のきらめき）。位置で種を変える。（11-26）`SetBaseIntensity`（場面の光 `SceneLight` が光のプリセットで強さを変えるとき、ゆらす元を変える） | ◎ |
| 🛠`Map/Look/Editor/MapLookMenu.cs` | （11-25）Hierarchy 右クリック > マップの見た目 > 明かり（ゆらぐ）／場所の色味。Tilemap の ⋮ > 壁の影（Shadow Caster 2D）を作り直す（塗ったマスを横にまとめた四角。絵も当たり判定もない物に付けると 1×1 の形ができるので引き伸ばす）。`CreateLight`・`BuildShadowCasters`・`AddBox`・`AddCircle`（形の点を m_ShapePath に入れる）はレシピからも使う。`AddFootprintRect`（WalkArea の子に歩けない四角）・`FindWalkAreaFor` は奥行きのある物が使う | ◎ |
| `Map/Plan/MapPlan.cs`・`PlanTile.cs`・`WallStyle.cs`、🛠`Map/Plan/Editor/MapPlanBuilder.cs`・`MapPlanEditor.cs` | （12-02 段階 2 で足した物：意味「水」（番号 9。床＋水の層「水（自動）」・歩ける・`BuildWaterSteps` が水の範囲に SceneFootstep〔範囲の中だけ・一歩ずつ〕を「水の足音（自動）」に）・「穴」（10。床も地面も置かない・上の縁の下に壁の面・歩けない）。水・穴は `Read` でまわりの意味〔部屋 → 道 → 地面〕を引き継ぐので壁ができない。`lookRules`・`decorPlan`・`waterLayer`・`decorSeed`。見た目の決まりがなく水・穴もない土台は前と同じ絵になる〔Stage1_4W・4E で確かめた〕）（11-29）**マップの土台（設計図）**：設計図の層に意味のマス（`PlanTile`／`PlanKind`：海・外の地面・道・部屋の床・扉・崩れ・壁のかけら・つなぎ・積もる物。番号は末尾に足す）を塗ると、`MapPlanLive`（tilemapTileChanged → delayCall）が見た目のタイル（海と砂・波打ち際・沖の影・床・壁の面・縁・崩れの低い壁・かけら・崖や道の縁・積もる物）を自動で置き直す（`BuildTiles`、自動の層は全部消して置く）。Inspector「まとめて作り直す」（`BuildAll`）で隅の影（AutoShade）・壁の影（`MapLookMenu.BuildShadowCasters`）・**歩ける範囲**（WalkArea の子「設計図から作った範囲」に歩ける四角＋歩けない四角。足の分 0.7・手前の面 0.61・左右の縁 0.45・波打ち際 0.55）。古いと黄色（`Signature`）。壁の絵と段数は `WallStyle`（`Assets/Data/Map/壁の素材_石`）。Hierarchy 右クリック > マップの見た目 > マップの土台を作る（`MapPlanMenu.Create`、層の決まりどおり）。設計図はゲーム中に隠す（Awake）。アセットはレシピ `mapplan_assets`（パレット `Assets/Images/Mapchip/設計図/設計図.prefab`） | ◎ |
| `Presentation/SkyArea.cs` | （11-29）**場所の空**：四角に入ると外の空（プリセット・空なら黒）と見え方（シーンのまま／見上げる／見下ろす）を変える。窓口の `TickAreas` が選んで `SkyView.SetArea`（既定 ＜ 場所 ＜ イベント。見え方が変わるときは薄くしてから切り替え）。セーブしない。Hierarchy 右クリック > 演出 > 場所の空 | ◎ |
| `Map/Look/PulseFx.cs`・`VisibleSound.cs`・`VibrateEventAction.cs` | （12-01 S05・S06・S16）**小さな揺れ**の土台（水面の輪・物の震え。自動）・**音の見える揺れ**（音のループに合わせて輪・震え・明かりのゆらぎ。止まる条件）・部品「**揺れで知らせる**」（選んだ物だけ震わせる・水面の輪・ちり） | ◎ |
| `Presentation/HearingFilter.cs`・`Presentation/Events/HearingEventAction.cs` | （12-01）**聞こえ方**：AudioListener の Lowpass で全体の音をこもらせる・澄ませる（セーブしない・シーンを読むと澄む）。部品「聞こえ方を変える」 | ◎ |
| `Presentation/Events/VoiceSubtitleEventAction.cs` | （12-04 序章・N5）部品「**声の字幕（聞こえ方つき）**」：届き方＝届かない（`<alpha>`＋字間で薄くにじむ。音はこもったまま）／届く（この 1 行の間だけ `HearingFilter` を澄ませ、終わったら前の値へ戻す）／ふつう。文は DialogueData か文字。`CinemaMode.ShowMovieSubtitle` を使う（CinemaMode・SubtitleEventAction は変えていない）。送り＝秒数（既定）かキー | ◎ |
| `Map/Look/StillnessPattern.cs` | （12-04 序章・N8）**立ち止まると浮かぶ模様**：操作中のキャラが範囲の中で止まっている秒数で、足元に子の SpriteRenderer の模様を薄く出す（ゆっくり回る・ふくらむ）。歩くと消える・入力が止まっている間は出さない。初めて濃くなりきったら立てるフラグ（寄り道）。毎フレームの確保なし | ◎ |
| `Gimmick/CollectSlotsView.cs` | （12-01）**集める物の枠**：フラグの数だけ画面の下に空いた枠、立つと埋まる（文字なし） | ◎ |
| `Event/Actions/CharacterVisibleEventAction.cs` | （12-01）部品「**キャラを隠す・見せる**」（ノア・シグルの絵だけ） | ◎ |
| `Map/Plan/PlanRoom.cs`、🛠`Map/Plan/Editor/PlanRoomEditor.cs`・`PlanRoomTools.cs` | （12-02 作業台 段階 1）**部屋の形**：設計図の子「部屋の形」に四角（左下・大きさ・種類〔部屋／通路／見せ場〕・角を落とす・扉）。`PlanRoomTools.Repaint`（前に自分が塗ったマスだけ消して塗り直す・扉は空いているマスだけ・出口の位置をそろえる）・`Rebuild`（マップの範囲〔MapBounds〕とカメラの範囲を塗ったマスに合わせて BuildAll）・`AddRoom`／`AddNextTo`・`MoveAttached`（辺を動かすとくっついた部屋を連鎖でずらす）・`CreateExit`・`LinkBothWays`（向こうを重ねて開き、戻りの出口〔こちら行き → 未接続 → 最初の部屋に作る〕と出現位置をそろえて保存）・`CreateRoomScene`（MapchipSceneBuilder＋部屋＋通路＋出口）。取っ手：辺＝Slider・真ん中＝FreeMoveHandle、離したら Rebuild。選んでいない部屋の枠と出口の行き先は DrawGizmo | ◎ |
| `Map/ExitLink.cs` | （12-02）**出口の印**：出口の ID・行き先（`[SceneName]`・`[SpawnPointId]`）・戻ってきたときの出現位置（`<シーン>_<出口 ID>`）・部屋の形と扉の番号。動くのは同じ物の ItemInteraction（エリアに入ったとき）→ SceneChangeEventAction（`PlanRoomTools.SyncExit` で行き先を入れる） | ◎ |
| 🛠`Common/Editor/SceneWorkbenchWindow.cs`・`SceneWorkbenchWindow.Paint.cs` | （12-02）**シーンの作業台**（Tools > シーンの作業台。partial）：部屋（新しいシーン・部屋の形の一覧と足す）・出口（一覧・作る・つなぐ・前の作り方の出口）・フラグ（作る・このシーンで立てる／見る所）・**塗る**（段階 2：見た目の決まりの切り替え → BuildAll、意味／飾りの筆をシーンビューに塗る〔`duringSceneGui`・AddDefaultControl・Shift で消す・太さ 1〜5・離したら意味なら `PlanRoomTools.Rebuild`〕・撒く／並びを変える／固定／消す）。ほかのタブは次の段階の案内 | ◎ |
| `Event/SceneMoment.cs`、🛠`Event/Editor/SceneMomentTemplates.cs`・`MomentChecks.cs`・`Common/Editor/SceneWorkbenchWindow.Moment.cs` | （12-04 広間で足した：「着いた時点で満たしていれば流す」`runIfMetOnArrive`〔条件を満たしたときの場面。ほかの部屋で直して戻ってきたとき〕・流す前にほかの流れ〔`EventSequence.IsBusy`〕が終わるのを待つ）（12-02 段階 3）**場面**（Add Component > イベント > 場面。`Intaractable`＋`IInteractPrompt` を継ぐ＝Update は土台。条件は LateUpdate）：きっかけ（着いた＝Start の次のフレーム／範囲に入る＝OnPlayerEnter／調べる＝Interact／条件を満たした瞬間）・条件・一度だけ（`Moment/<シーン>/<ID か階層>` か終わったら立てるフラグで終わったとみなす）・同じ物の EventSequence を流し、**終わってから**フラグ → 記録 → オートセーブ（`GameSession.AutoSaveAt`、操作中のキャラの位置）。終わった場面は Start で `EventSequence.Restore`。ひな形 8 こ＋マップ演出の型を場面にする（`CreateStaging`）・フラグは `FlagQuickTools.Create`。点検 `MomentChecks`（SceneChecker の最後）：場面の流れが空・範囲がない・条件が空・終わったフラグを流れでも立てる・着いたときの場面の条件が同じ・出現位置が入ると流れる範囲に重なる・前の作り方の着いたときの「1 回だけ」のフラグを途中で立てる・同じ物を 2 つの GimmickReaction が切り替える・部屋の形の大きさ。SceneChecker の「Intaractable に範囲がない」は場面を除く。FlowMap は場面の流れも読む | ◎ |
| `Talk/TalkPickEventAction.cs`、🛠`Event/Editor/ScriptStage.cs`・`Common/Editor/SceneWorkbenchWindow.Script.cs` | （12-03 段階 4）部品「**会話を選ぶ**」（候補＝会話・条件・優先度・一度だけ。条件を満たす物で優先度が最大〔同じなら上〕を `DialogueManager.StartDialogue` で出し、閉じるまで待つ。一度だけは `TalkPick/<シーン>/<ID か階層>/<番号>`）。**台本 ⇄ 場面**（`ScriptStage`）：会話の CSV の `#! 場面 ID きっかけ …`〜`#! 場面おわり` を読み（`ReadRows` は "" の中の改行をつなぐ・`DialogueCsv.Parse` を使う）、場面「場面：<ID>」の流れを作り直す（今の部品は消す）。会話の行＝DialogueEventAction、`#! <部品の日本語名|クラス名> 値 項目=値`＝どの部品も（`=` なしは上の項目から順。項目は Label・変数名・`Alias`〔表示→show・隠す→hide〕。値の型ごとに `SetValue`：物はシーンの名前・データはアセットの名前・並びは `|`）、`#! 会話を選ぶ`〜`#! 選ぶおわり`＋`#?` の候補。書き戻し `WriteBack`：場面の行だけを作り直す（初めの値と同じ項目は書かない・一番上の項目は値だけ・この場面の中の会話の行はそのまま・外の会話は `#! 会話 会話データ=ID`・改行は元のまま） | ◎ |
| （EventSequence・EventAction への追加）、🛠`Event/EventProcess/Editor/EventTimeBand.cs`・`EventSequenceEditor.cs` の行のボタン | （12-03 段階 5、ユーザーの許可で成田さんの土台に足した）`EventAction.StartWithPrevious`（HideInInspector の保存される欄。前と同時に始める）。`EventSequence`：順番に実行で「前と同時」が続く部品を組にして同時に `StartCoroutine`、全部終わってから次（何も設定しなければ前と同じ順番）・`PlayFrom(go, first, onlyCount)`（途中から・その数だけ）・`LastStarts`／`LastDurations`（最後に流したときの部品ごとの時刻と長さ）・`Stop` は同時の組のコルーチンも止める（`StopAllCoroutines`）。Inspector：行に「⇉同時」・再生中の「▶」「1」、一覧の下に **時間の帯**（見積もり＝秒らしい float の欄〔名前に second/duration・time、Label に「秒」〕・会話 1.8 秒×文、測った長さがあれば緑。右の端を引っぱると欄を書き換える） | ◎ |
| `Debug/TrialState.cs`、🛠`Common/Editor/SceneWorkbenchWindow.Trial.cs`・`PlayKeep.cs` | （12-03 段階 5）**試しの状態**（`Assets/Data/Debug/試しの状態/<シーン>.asset`：名前・ON にするフラグ・持ち物・立つ位置・色の戻り具合）。作業台が `SessionState`（`TrialState.PendingKey`）に入れて再生 → `BeforeSceneLoad` でフラグ（シーンの物の Awake より前）→ 隠れた `Applier` がキャラと持ち物の仕組みができてから持ち物・`Warp`・`SetRestoreAmount`（エディタだけ。`#if UNITY_EDITOR`）。「今の状態を足す」・速さ（`Time.timeScale`。再生を止めると 1）。**直した値を残す**（`PlayKeep`）：再生中に選んだ物のイベントの部品・Light2D・AreaTone・SkyArea・CameraShotPoint・LightFlicker・ColorRestoreTarget を `EditorJsonUtility`、絵の色、小物・光・構図の位置を `SessionState` に覚え、`EnteredEditMode` でシーンの同じ階層の物へ書き戻す（Undo・保存はしない） | ◎ |
| `Presentation/StagingPreset.cs`、🛠`Presentation/Editor/EditPreview.cs`・`Common/Editor/SceneWorkbenchWindow.Stage.cs` | （12-04 段階 6）作業台の「演出」：**場所の雰囲気**（`ApplyThemeToRoom`：部屋の形＋壁 1 マスに RoomThemeArea を作り `RoomThemeAreaEditor.Apply`。ルート「場所の雰囲気」。一覧で場所の色味の明るさ・色）・**光を置く**（`PlaceLight`：6 種。小物のランタン 2 つ・`MapLookMenu.CreateLight`・`MapLightSpriteMaker.CreatePool`／`CreateWindow`。ルート「光（置いた物）」）・シーン全体の光（ScenePresentation の lightPreset）・**編集中に見る**（`EditPreview`：シーンビューの真ん中の AreaTone〔優先度の大きい物〕→ ScenePresentation の既定の光 → 元、を Global Light 2D に仮に書く／構図の目印へ Main Camera を仮に動かす〔Pixel Perfect Camera を止める〕。`sceneSaving` で戻し `sceneSaved` でかけ直す・再生の前・シーンを替えたら戻す）・**演出の型**（`StagingPreset`：`Assets/Data/Map/演出の型/`、行は `ScriptStage.CommandLine`、足すのは `ScriptStage.AddFromLine`）・**強さ**（`ScaleStrength`：名前に second/duration/hold/wait/fade/move/strength/intensity/amount/power/magnitude/shake/amplitude を含む float〔0 でない〕を掛け算） | ◎ |
| 🛠`Common/Editor/TowerMap.cs`・`ScenarioDraft.cs`・`KariMaker.cs`・`AssetRequest.cs`・`SceneWorkbenchWindow.Map.cs` | （12-04 段階 7）**塔の地図**（`TowerMap.Build`：Build Settings の全シーンを重ねて開き〔保存しない〕、`Inspect`＝出口〔ExitLink・SceneChangeEventAction・SceneChange の sceneName〕・場面・前の作り方のイベント・仮の素材・`SceneChecker` のエラーと注意・`Tests/Scenarios` の `scene <名前>`。`Library/CT_TowerMap.json` と `Docs/塔の地図（自動）.md`〔Mermaid と表〕。作業台の「地図」タブで箱と線）・**仮の素材を探す**（`KariScan`：絵・テクスチャ・音・SeData のうち、パスに 仮／kari／placeholder／karisozai）・**確かめの下書き**（`ScenarioDraft`：場面ごとに warp〔範囲の真ん中＋0.6〕・E・advance all・終わったフラグ → autosave・reload → `Tests/Scenarios/_drafts/`。全部を流すときは入らない）・**仮の絵と音**（`KariMaker`：形 6 種の PNG〔PPU 64・足元〕と小物のプリセット、音 5 種の wav と SeData）・**素材のお願い**（`AssetRequest`：チェックリストと同じ列の TSV、`Docs/素材のお願い（自動）/`、確認キーに名前があれば印） | ◎ |
| `Map/Plan/MapLookRules.cs` | （12-02 段階 2）**見た目の決まり**（`Assets/Data/Map/見た目の決まり/`：塔の中・石）：壁の素材・床と地面の柄違い（重み。`Pick` は場所で決まる）・海・波打ち際・影・積もる物・水の絵と色・水の足音。MapPlan の `lookRules` に入れると `MapPlanBuilder.ApplyRules` が土台の欄に入れてから作る | ◎ |
| `Map/Props/DecorBrush.cs`、🛠`Map/Props/Editor/DecorScatter.cs` | （12-02 段階 2）**飾りの筆**（TileBase。`Assets/Data/Map/飾りの筆/`：散らかり・壁ぎわの家具・水たまり）：撒く小物と重み・1 マスの数・置く場所（どこでも／奥の壁ぎわ／真ん中寄り）・避ける距離・ずらす幅。`DecorScatter.Scatter`：MapPlan の `decorPlan`（なければ作る「設計図：飾り（ここに塗る）」）の塗ったマスに、`PropPlacer.Place` で置く（ルート「飾り（撒いた）」・`PlacedProp.scattered`）。出現位置・ItemInteraction・SceneChange・Intaractable から `avoid` の中は置かない。立つ物は 1 マス 1 つ、置くと出現位置から行ける床のマスが減るなら置かない（4 方向の BFS）。`Clear` は固定していない撒いた物と足元の当たり判定を消す。`decorSeed` で並びを変える | ◎ |
| 🛠`Flag/Editor/FlagQuickTools.cs` | （12-02）フラグをその場で作る（`Flag_<頭>_<名前>`、頭はシーンごとに EditorPrefs）・シーンで立てる（SetFlagEventAction）／見る所を集める。`GameFlagQuickDrawer`：GameFlag の欄が空なら横に「＋」（`FlagCreatePopup`）。Label の付いた欄は Label の描き方が先なので出ない | ◎ |
| 🛠`Map/Plan/Editor/MapchipSceneBuilder.cs` | （12-01）**マップチップのシーンの型**（Tools > マップ > マップチップのシーンを作る（塔の中））：Stage1_4 をコピーして塔の中の設計図・Pixel Perfect のカメラ・部屋の型・演出の既定・BGM・Build Settings。作ったシーン：Stage1_4W・Stage1_4E・Stage2_Rest | ◎ |
| `Map/Look/FarScenery.cs`・`Map/Look/Vista.cs` | （11-29 音と奥行き）**遠くの景色**（吹き抜け・窓の向こうの大きな物。かすみの色のシルエット・遠さの分だけカメラについてくる・1/64 にそろえる）と**見晴らし**（狭い通路 → 開けた所で 1 度だけ見せるイベント。セーブ `Vista/<シーン>/<ID>`。点検は MapStagingChecks） | ◎ |
| `Map/Look/ColorRestoreTarget.cs` | （11-29）**色が戻る物**：子の絵・Tilemap に霜の色をかけ、条件（仕掛け・フラグ）か「色の戻り具合」で本当の色へ戻す。戻ったら「戻ったら動き出す物」を表示。ロードは条件から即座に | ◎ |
| `Map/Look/PipeFlow.cs`、`Map/Look/PipeFlowEventAction.cs` | （11-29）**管を伝う光**：配管（ConnectTile）の道筋を始まりの場所から幅優先でたどり、光の帯を流す（再生中に光の絵を作る）。条件の間くり返す・部品「管に光を走らせる」 | ◎ |
| `Map/Look/ForegroundDecor.cs` | （11-29）**手前の飾り**：並び順 150、カメラの移動で逆へずれる（視差）、キャラが重なると薄く | ◎ |
| `Map/Look/SteamVent.cs` | （11-29）**蒸気**：ParticleSystem を間隔ごとに噴かせる（条件つき） | ◎ |
| `Map/Look/SkyTintLight.cs` | （11-29）**窓の光を空に合わせる**：Light 2D の色を今の空の地平線の色へ寄せる（`PresentationDirector.SkyHorizonColor`） | ◎ |
| `Map/Props/PropPreset.cs`・`PlacedProp.cs`、🛠`Map/Props/Editor/PropPlacer.cs`・`PropPaletteOverlay.cs` | （11-29）**小物の置き場**：プリセット（`Assets/Data/Map/小物/`。種類ごとに奥行き・影・明かり・蒸気・手前の飾りを付ける）、シーンビューの Overlay でクリックで置く・Shift＋ドラッグで散らす・組み物（`Assets/Data/Map/組み物/`）の保存と置く。メニュー：蒸気・手前の飾りにする・選んだ物を組み物にする。プリセットはレシピ `mapprops_assets` | ◎ |
| `Map/Props/RoomTheme.cs`・`RoomThemeArea.cs`、🛠`Map/Props/Editor/RoomThemeAreaEditor.cs` | （11-29）**部屋のテーマ**：物語・色味・外の空・霧・ちり・環境音・小物のテーマ名（`Assets/Data/Map/テーマ/` 5 つ）。範囲の「テーマをかける」で色味・場所の空・霧・ちりを子に作り、入ると環境音 | ◎ |
| 🛠`Map/Props/Editor/MapLookChecks.cs` | （11-29）**マップの点検**（シーンチェックの一部）：設計図の作り直し忘れ・塔の中の外の地面・開いた管の口・奥行きのない立つ物・出入口を隠す手前の飾り・1 画面の小物の多さ・影を落とす明かりの数。Tools > マップの見た目 > 白黒で撮る | ◎ |
| `Map/Plan/ConnectTile.cs` | （11-29）**つながるタイル**（TileBase）：上下左右の隣（自分か「つながる相手」）を見て、横・縦（横を -90 度回す）・曲がり（1 枚を反転で 4 向き）・端（右の端・左の端は反転）を選ぶ。横にだけつながる（手すり）。配管（つながる）・バルブ左右・手すり（つながる）＝レシピ `mapchip_connect_tiles` | ◎ |
| `Map/Look/DepthProp.cs`、🛠`Map/Look/Editor/DepthPropEditor.cs` | （11-25）**奥行きのある物**：物を足元の親（Sorting Group）でくるみ、親の位置＝前後の境目（当たり判定の上の端から 0.25 下）、足元の当たり判定＝見た目の幅 7 割 × 下半分（歩ける範囲の子）。Hierarchy 右クリック > マップの見た目 > 奥行きのある物にする（`DepthPropEditor.Wrap`）、Inspector「当たり判定と境目を作り直す」（`Rebuild`）、ギズモ（赤・青・黄）。シーンチェック `CheckDepthProps`。**前後を上下の位置で決めるのは `Assets/Settings/Renderer2D.asset` の Transparency Sort Mode＝Custom Axis（11-25 に Default から変えた）** | ◎ |
| `Camera/MapchipViewTester.cs` | （11-25）**マップチップの見え方を試すシーン（`Test_Mapchip`）だけで使う**。P＝Pixel Perfect Camera のオン・オフ、Z＝ズーム（Pixel Perfect のときは基準の解像度を変える）、左下に状態（OnGUI。試すとき専用なので IMGUI のまま）。ふつうのステージには置かない | ◎ |
| `Camera/FocusCamera.cs` | プレイヤーを追い、マップの範囲で止める（11-13 から `MapArea.TryGetViewRect`＝マップの絵 → Tilemap。前は Tilemap で、絵の外が映っていた）。**カメラの範囲**（`CameraArea`）の中ならその範囲で止める。`BeginBlend`（なめらかに移る。範囲が変わったとき・`SetTarget(t, true)`）、`LookAt`（決めた場所を映す）（謎解き段階4） | ◎ |
| `Camera/CameraArea.cs` | カメラの範囲（Is Trigger の BoxCollider2D。`Find` で位置を含む範囲〔優先度〕） | ◎ |
| `Camera/CameraLookEventAction.cs` | イベントの部品「カメラを向ける」（見せる場所・動く時間・見せる時間・戻す） | ◎ |
| `Camera/CameraWork.cs`・`CameraShotPoint.cs`・`CameraShotEventAction.cs` | （11-29 マップ演出）**カメラワーク**：マップのカメラに自動で付き、FocusCamera が位置を決めたあとで上書き（`DefaultExecutionOrder(1000)`。FocusCamera は変えない）。`MoveTo`（場所・追う物・寄り具合・範囲の外も映す・秒数・動き方）／`Return`／`Stop`。寄る・引く間は Pixel Perfect Camera を止めて戻す。**構図の目印**（シーンビューに 4:3 の枠）。部品「カメラワーク」（ショットを順に・着いたら揺らす・最後に戻す） | ◎ |
| `Presentation/TimeFlow.cs`・`Presentation/Events/TimeFlowEventAction.cs` | （11-29）**時間の流れ**（自動・DontDestroyOnLoad）：一瞬止める・スロー・元の速さ・音を消す／戻す（`AudioListener.volume`）。メニューなどが `timeScale` を変えている間は触らない（最後に書いた値と違えば待つ）。シーンを読むと元に戻す。部品「時間の流れを変える」 | ◎ |
| `Map/Look/LightRig.cs`・`LightRigEventAction.cs`、🛠`Map/Look/Editor/LightRigEditor.cs` | （11-29）**光のセット**：子の Light 2D と部屋の色味（AreaTone の `SetTone` → `PresentationDirector.RefreshAreaTone`）を状態として覚え、なめらか／ちらついてから／一瞬で切り替え。`LightRig/<シーン>/<ID>` にセーブ。Inspector「今の明かりを状態として保存」「状態を見る」。部品「光のセットを切り替える」（状態の名前か、仕掛けの値の番号）。メニュー：光のセット・ランタンを持つ範囲 | ◎ |
| `Map/Look/LanternArea.cs`・`HeldLantern.cs` | （11-29）**ランタンを持つ範囲**：操作中のキャラが入ると、`HeldLantern`（自動）が手元にランタンの絵と暖色の明かり（ゆらぎ）を出す。向きで持つ側・上を向くと後ろ | ◎ |
| `Map/Look/LoopMotion.cs` | （11-29）**回る・揺れる・往復**：回る・揺れる・往復・浮かぶ・脈打つ。動く条件の間だけ、なめらかに動き出す／止まる。小物のプリセットの「揺れる」（`swingAngle`）は吊り元の親に付ける | ◎ |
| `Map/Look/ChaseNoah.cs` | （12-04 kura_study）ノアを追いかける影。表示中、イベントが動いていない間だけノアの足もとへ向かう（速さ・離れたときの速さ・揺れ）。ふれたときのことは子の ItemInteraction（エリアに入ったとき）で。S04 |
| `Map/Look/MapMover.cs`・`MapMoverEventAction.cs` | （11-29）**動く物**：位置・回転・大きさ・濃さを始め → 終わり。条件か部品「動く物を動かす」。ガタガタ・画面の揺れ・砂ぼこり・音。終わったら表示／非表示（歩けない形を消すと通れる）。`Mover/<シーン>/<ID>` にセーブ | ◎ |
| `Map/Look/MapBreak.cs`・`MapBreakEventAction.cs` | （11-29）**壊れる物**：前ぶれ（震え・ちり・小さな揺れ）→ 割れる（破片・白い光〔ScreenCurtain〕・ヒットストップ・揺れ・砂ぼこり）→ 壊れる前を消し、壊れた後を出す。`Break/<シーン>/<ID>` にセーブ。部品「壊す」 | ◎ |
| `Map/Look/MapFx.cs` | （11-29）マップの小さな効果：砂ぼこり・ちり・光の粒を 1 回噴く（ParticleSystem が終わると自分で消える）。柔らかい丸の絵を実行中に作る | ◎ |
| `Map/Look/MemoryReveal.cs`・`MemoryGhost.cs`・`FadeAway.cs` | （11-29）回想・はかなさ：**足元から現れる物**（近づいた所から子の絵・Tilemap のマスが浮かび、離れると薄れる）・**記憶の影**（白く透けた影が道筋を歩き、着くと光の粒になる）・**消えていく物**（近づくか条件で光の粒になってほどける。セーブは選べる） | ◎ |
| 🛠`Map/Look/Editor/MapStagingMenu.cs`・`MapStagingChecks.cs` | （11-29）**マップ演出の型**（Hierarchy 右クリック > 演出 > マップ演出の型 > 11 こ。11-29 に「調律がそろう」「見晴らし」）と、動く物・壊れる物・構図の目印・記憶の影のメニュー。**点検**（マップの点検から呼ぶ：セーブの ID の重なり・壊れる物の空欄・状態の名前・空の構図・範囲の外を映したまま戻らない・通れるようにならない） | ◎ |
| 🛠`Debug/Editor/PlayFocusSwitch.cs` | （11-29）Claude の道具用：テストの間 Unity を前に出さない。ゲームビューを「Play Unfocused」にして再生後に最大化（`SetUnfocused`／`MaximizeIfWas`／`Restore`。元の値は EditorPrefs）、シナリオの実行役が前のウィンドウを覚えて撮影などで前に出たら返す（`RememberForeground`／`KeepForeground`。Windows の user32） | ◎ |
| `Talk/SpeechStyle.cs` | （11-29 音と字幕と奥行き）**話し方**：文の出し方（ふつう／にじむ／速く一気に／手書き）・1 字の間・浮かぶ秒数・字・前後の記号・色。`CharacterProfile.Speech`・`DialogueManager` の心の声の話し方（`(` で始まる文）・名前ごとの話し方から選ぶ（`SpeechOf`）。データ `Assets/Data/Characters/Speech/`、手書きの字 `Assets/Fonts/KleeOne/`（SIL OFL） | ◎ |
| `Talk/CinemaLookSettings.cs`、🛠`Talk/Editor/CinemaLookWindow.cs` | （11-27 kura_study）**シネマ演出の見た目**（全部のシーンで共通）：`Resources/CinemaLookSettings.asset`（黒帯の太さ 0.1・黒いぼかしの高さ 0.13 と濃さ 0.8・会話の枠の大きさ 0.8 と黒帯からの高さ 70）。DialogueManager は、この設定があれば自分の欄より先に使う。Tools > 会話 > シネマ演出の見た目：スライダー・再生中はすぐ反映（`DialogueManager.RefreshCinemaLook`・`CinemaMode.ApplyBarHeight`）・試しの会話を出す・初めの値に戻す | ◎ |
| `Map/Look/FootprintSettings.cs`、`Footprints.cs`、`FootprintMaker.cs` | （11-27 kura_study）**砂の上の足跡**。設定 `Resources/FootprintSettings.asset`（足跡が付くシーン・絵・色・残る／消える秒数など）。足跡が付くシーンで `Footprints` が自動で作られ、ノア・シグルに `FootprintMaker` を付ける。歩くアニメのコマの合図「footprint」（`SpriteAnimFrameEvent.message`、`SpriteAnimator.OnMessage`）で足元に置き、合図のないアニメは歩いた距離で。`InputBlock` の間は置かない。足跡は使い回し・時間で薄くして消す | ◎ |
| `Camera/CinemaStill.cs` | （11-25 kura_study）**一枚絵の帯**：画面全体の一枚絵（塔の全景スチル）に付けると、表示されたとたん帯が動かずに出ている（`CinemaMode.HoldForStill`）。消えたら会話・イベントが終わってから帯が引っ込む（`ReleaseStill`）。Stage1_1 の塔の全景スチルに付けた | ◎ |
| `Camera/CinemaMode.cs`、`CinemaEventAction.cs`、`SubtitleEventAction.cs` | （11-25 kura_study）**シネマ演出**（映画のような上下の黒い帯・カメラが寄る・下の帯の字幕）。CinemaMode は FocusCamera のカメラに必要なときに付く（`CinemaMode.Get`。シーンをまたがない）。帯は Overlay Canvas（並び順 97＝暗転の幕 90・手紙やスチル 95 より手前、会話の立ち絵 100 より奥、1920×1080・Match 0.5）で、`cam.rect`（MapCameraAspect の 4:3）の中の上下に出す。寄るのは `orthographicSize` を小さくするだけ（止まる範囲は FocusCamera がそのまま決める）、寄る先は `FocusCamera.LookAt` を Update で毎フレーム（動く物を追う）。`Begin`／`End`／`ShowSubtitle`／`HideSubtitle`／`WaitForAdvanceKey`。字幕のキー待ちの間と送った直後のフレーム、**帯が出ている・出る／引っ込む途中**（`BlocksPlay`）は `CinemaMode.IsBusy`（InputBlock → EnemyBlock。プレイヤーも敵も止まる）。部品「シネマ演出（上下の帯）」（始める／終える・帯の太さ・寄る強さ・寄る先〔今のまま／操作中／ノア／シグル／物〕・動く時間・待つ）、部品「字幕」（DialogueData か文＋話し手・キーで送る／秒数・最後に消す）。Restore はない（ロードで戻さない）。シーンチェック `CheckCinema`（「始める」のあとに「終える」がない・寄る物が空・字幕が空）。**会話からも使う**：`BeginForDialogue`（帯が出ていなければ出す）・`ReleaseForDialogue`（会話が出した帯だけ、`EventSequence.IsBusy`・`DialogueManager.IsBusy` が 0.25 秒続けて false になってから閉じる）・`DialogueText`（DialogueManager が1文字ずつ書く字幕）・`SetSpeaker`（左の名前の列）・`SetNextMark`（▼）・`SetKeyHint`（右下のキーの案内）。字幕は文字の大きさ固定（32）・名前の列 200＋本文の列（左寄せ。折り返しても本文の頭にそろう）。（11-26）帯の太さ 0.07、字幕の場所は帯と別の高さ（`SetTextLayout`：高さ 0.22・文字の後ろの黒いぼかし 0.8〔`BackdropTexture`〕）、字幕とぼかしは並び順 102 の入れ子の Canvas（立ち絵 100 より手前）。（11-26 後半）DialogueManager の「シネマ演出の文の出し方」が初期値「会話の枠」のときは、帯の中の字幕は使わず、会話の枠を 1240×200 にしてぼかしの上に置く（`LayoutPanel`・`ShowPanel`・`FadePanel`・`FadeBox`） | ◎ |
| `Camera/SubtitleStyle.cs`（11-27） | **映画の字幕の見た目**（`Resources/Presentation/SubtitleStyle.asset`、`PresentationPresetBuilder` が作る）：フォント〔NotoSansJP-Bold.ttf。実行中に動的なフォントのアセットを作る＝再生でアセットが書き換わらない・足りない字は会話のフォント。作ったフォントは再生をまたいで使い回す〔11-28。前は再生のたびに作って残していた〕〕・字の大きさ 56・字と行の間隔・色・高さ 0.2・1行の幅 0.78・縁取りと影（白い画面でも読めるように）。`CinemaMode.ShowMovieSubtitle`／`HideMovieSubtitle`（Viewport＝4:3 の中、並び順 102。帯の字幕とは別の文字）。部品「字幕」の「字幕の形」＝映画（新しく足すと `Reset` で映画、前からある部品は帯のまま） | ◎ |

### 攻撃・弾・敵
| ファイル | 役割 | 状態 |
|---|---|---|
| `Attack/AttackController.cs` | キーで攻撃を始める基底。操作しているキャラの攻撃だけを出す | ◎ |
| `Attack/Player/AreaAttackController.cs`、`Attack/AreaAttack.cs` | Space：Noah の周りに範囲攻撃（数フレーム判定）。攻撃の種類（範囲／ゲージ＋判定）つきで `DamageUtility.Apply`。同じ攻撃で同じ Health には1回だけ（本体と部位の二重ヒットを防ぐ）。ターゲットレイヤー（敵）に加え、レイヤーに関係なく `DamageReceiver` の付いた物（スイッチ・爆弾など）にも当たる | ◎ |
| `Attack/Player/TimingGaugeAttackController.cs`、`UI/AttackArcGauge/TimingGaugeUI.cs` | R：ゲージ → Space で判定 → 倍率つきで範囲攻撃（判定待ちの間は `TimingGaugeUI.IsJudging` が true で、通常の Space 攻撃は出ない。会話・イベント中はゲージが止まる） | ◎ |
| `Bullet/BulletBase.cs`、`Bullet/Player/PlayerBullet.cs`、`Bullet/Enemy/EnemyBullet.cs` | 弾（寿命・命中・エフェクト）。味方（敵の弾→Enemies、プレイヤーの弾→Player）と、イベントなどのトリガー範囲は通り抜ける。壁・相手・弾どうし・弾消しエリア・`DamageReceiver` の付いた物には当たる。`BulletBase.Configure`（1発だけ速さ・ダメージを変える）、`EnemyBullet.SetRules`（すり抜けるキャラ・弾消しで消せるか。取り出すたびに戻す） | ◎ |
| `Bullet/BulletDeleteArea.cs` | 敵の弾を消すエリア | ◎ |
| `Pool/BulletPoolBase.cs`、`Pool/Bullet/*` | UnityEngine.Pool による弾プール（初期300、最大1000） | ◎ |
| `Enemy/EnemyShooter.cs`、`Enemy/EnemyDead.cs`、`Enemy/EnemyMovement.cs`（空） | 古い作りの敵の射撃・死亡。EnemyShooter は狙う相手（操作中のキャラ）と弾のプールを自分で探す（スポナーなしでも撃てる）。`EnemyBlock` の間は撃たない | ○ |
| `Enemy/Enemy.cs`、`Enemy/EnemyData.cs` | **新しい作りの敵**（段階1〜2）。EnemyData（体力・速さ・大きさ・体当たり・見た目・倒されたとき・**行動パターン**・**受けるダメージの効き方** `DamageRule`〔種類 `DamageKindFilter`・キャラ `CharacterFilter`・ゲージ判定 × 倍率〕）を反映、Rigidbody2D（Dynamic）で移動、`MoveTo` で NavMesh2D の経路に沿って進む、`SetOverrideVelocity`（突進）、`Facing`、`PlayAction`、マップの範囲内、体当たり、プレイヤーに触れている向きへは進まない（押し出さない）、`Paused`、`Enemy.All`。**ひるみ**（段階5）：`AddStagger`（本体の OnDamagedInfo と部位から。EnemyData の staggerRules で倍率）→ たまると `Stagger`（行動をやめ、`Staggered` の間止まる）。攻撃中でキャンセルできないときは `staggerPending` で待ち、終わったらひるむ。`Stopped`＝Paused か Staggered。部位：`NotifyPartBroken` / `IsPartBroken` / `DisableAttack` / `IsAttackDisabled`。効き方は `Health.DamageFilter` に設定。**倒したとき**（段階6）：EnemyData の「倒されたあと」（`DefeatStyle`：消える／倒れた姿で残る〔死亡アニメの最後・色・当たり判定なし〕／おとなしくなる〔Idle・体の当たり判定は残す〕）と `drops`（`EnemyDrop`：確率・個数・すぐ持ち物へ）、置いた敵ごとの「倒したときのイベント」「フラグ」「倒した後に調べたとき」（`DefeatedTalk`）「倒したことをセーブする」（`Enemy/<シーン>/<ID か階層パス>`、Awake の最後で `RestoreDefeat`）「戻ったときの姿」（`DefeatReturn`）。`Kill()` は効き方と無敵を無視して倒す。共通プレハブは `Resources/Enemies/Enemy_Base.prefab`（Enemy + EnemyBrain）。（11-20）`PauseFor` を非表示の敵にかけたら表示されたときに数え始める | ◎ |
| `Enemy/Pattern/EnemyPattern.cs`、`EnemyActions.cs`、`PatternRunner.cs`、`EnemyBrain.cs` | **行動パターン**（段階2〜3）。EnemyPattern（SO）＝段階（選び方・次の段階へ進む条件〔体力・時間・GameCondition〕・入ったときの演出）× 行動の部品（`[SerializeReference]`：待つ／近づく／離れる／巡回／ランダムに歩く／**追いかける（見失ったら最後に見た場所を探す・距離で速さが変わる）**／攻撃する／**仲間を呼ぶ**。どの行動にも距離と**見え方**（`CanSeeTarget`：壁＝動かない当たり判定で視線が切れる）の条件。`[EnemyActionMenu]` で追加メニューに出る。移動は敵の体があるときだけ）。**PatternRunner**（共通の実行部分）：行動の選択、`Wait`／`MoveUntil`（止められている間は数えない）、`Interrupt`、`SetPhase`、`RunAttack`、呼んだ仲間の管理、`IgnoreEnemyBlock`。EnemyBrain（共通プレハブに付く）＝ PatternRunner ＋ 巡回ポイント・動き出す距離・パターンの差し替え・選んだときの Gizmo（行動の距離＝オレンジ、見える距離＝水色、ラベルつき）。`PatternRunner.ForceAttack`（段階7）：今の行動をやめて攻撃を割り込ませる（パターンが動いていなければその場で1回）。デバッグウィンドウの「攻撃」から使う | ◎ |
| `Enemy/Battle/BattleArea.cs`、`BattleControlEventAction.cs` | **戦闘エリア**（段階4）。始まり方（エリア・イベントの部品・シーン開始）×勝ち方（全滅・生き残る・ゴール・フラグ）×負け方（捕まる・時間切れ）×負けたとき（**やり直す**〔始まったときに `Save.Commit` とセーブしないフラグの写し（`GameFlags.CaptureTemporary`）→ 負けたら「負けたとき」のイベントを待って `Save.DiscardPending`・`GameFlags.RestoreTemporary`・`InventoryManager.ReloadFromSave` → 同じシーンを SceneFader で読み込み直し（`PlayerSpawnPoint.PendingPosition` ＝やり直す位置）→ 読み込み後、同じ戦闘エリアがプレイヤーの出現を待って始め直し、敵を少し止める〕・ダメージ・ゲームオーバー・イベントだけ）。始まるまで参加者を止める、戦闘中フラグ、勝ったあとの敵、1回だけセーブ（`Battle/<シーン>/<ID>`）。`BattleArea.AnyActive` の間は SavePoint でセーブ不可。時間は EnemyBlock の間は進まない。**ウェーブ**（段階6）：`BattleWave`（置いた敵〔始まるまで隠す〕・新しく出す敵 `WaveSpawn`・出てくるまでの秒数・メッセージ）。前のウェーブを全部倒すと次へ、「敵を全部倒す」は全ウェーブ後。参加者は `participants`（参加する敵＋ウェーブの敵）。イベントの部品「戦闘エリアを操作」（始める・勝ち・やめる）。（11-20）`IsRunningWith(enemy)`＝その敵が始まっている戦闘に参加しているか（EnemyCommandEventAction の「止める」を戻すときに見る） | ◎ |
| `Enemy/Parts/EnemyPart.cs` | **部位**（段階5）。敵の子（Collider2D トリガー＋DamageReceiver）。`DamageReceiver.Handler` で受ける：部位の効き方 → 部位の体力（壊れる）→ 本体へ倍率をかけて渡す（`noStagger`）→ ひるみは部位で数える。種類（弱点・装甲・ふつう）で `Priority`（範囲攻撃で同時に当たったら部位を先に＝`DamageUtility.SortByPriority`）。壊れたとき：消える／絵・段階を変える・攻撃を使えなくする・独立（`Enemy.Spawn`）・イベント。見える条件（GameCondition）と目印・見えている間だけ効く | ◎ |
| `Enemy/Defeat/DroppedItem.cs`、`Enemy/Defeat/DefeatedTalk.cs` | **倒したとき・倒した後**（段階6）。DroppedItem：落ちたアイテム（`Drop(item, 数, 位置)`。アイコンの絵・ふわふわ動く・0.3 秒後からプレイヤーが触れると拾う。セーブしない＝シーンを出ると消える）。DefeatedTalk：倒れた／おとなしくなった敵の子に付く Intaractable（`Attach`。調べると Enemy の「倒した後に調べたとき」を実行） | ◎ |
| `Enemy/Battle/EnemyGroup.cs` | **敵のグループ**（段階6）。メンバー全部／○体倒したらイベント・フラグ・1回だけ（セーブ `Group/<シーン>/<ID か階層パス>`、戻ったら Restore）。**撃破の順番**：順番でない敵は 無敵（バリア＝TelegraphView の円）／体力 1 で止めて○秒で全回復／攻撃したら全員回復（メンバーの `DamageFilter` を包んで体力 1 未満にしない）。次に倒す敵に目印（下向きの扇形）。Hierarchy 右クリック > 敵 > グループ（選んだ順にメンバー） | ◎ |
| `Enemy/EnemyLook.cs`、🛠`Enemy/Editor/EnemyLookRuleDrawer.cs` | **見た目の変化**（段階5）。Enemy が自動で付ける。EnemyData の `lookRules`（きっかけ：体力・攻撃を受けた〔秒〕・部位が壊れた・段階・ひるみ・止められている・条件 → アニメ差し替え・色・点滅・エフェクト・SE。下の行ほど優先）。命令で止めたときの色（`Enemy.PausedTint`）もここでかける | ◎ |
| `Enemy/Battle/BattleHud.cs`、🛠`Enemy/Editor/BattleHudBuilder.cs` | 戦闘の画面表示（上の帯：目的・残り時間・残りの敵、残りわずかで赤／真ん中：始まり・勝ち・負けのメッセージ。unscaled で消える）。`Resources/UI/BattleHud.prefab` から必要なときに作り、シーンをまたぐ。帯は出した戦闘エリアだけが消せる（owner）。Tools > 敵 > 戦闘の画面表示のプレハブを作る | ◎ |
| `Enemy/AttackEmitter.cs` | **攻撃の発生源（見えない敵）**（段階3）。PatternRunner の、体のない版。動く条件（GameCondition。範囲など）・最初から動く・`SetStopped`／`StopFor`。ダメージエリアの一時的な発生源にも使う | ◎ |
| `Enemy/EnemyEgg.cs` | 「仲間を呼ぶ」の卵（時間でかえる。体力があり壊せる。Enemies のタグ・レイヤー） | ◎ |
| `Enemy/Gimmick/`（`EnemyCommandEventAction`、`EnemyDamageEventAction`、`DamageAreaEventAction`、`AttackSwitch`。AttackSwitch は作動したときに仕掛けの状態も変えられる〔謎解き段階1〕） | **ギミック連動**（段階3）。イベントの部品「敵に命令」（止める・○秒止める・動かす・行動をやめさせる・段階を変える・倒す・消す。Restore はずっと続く命令だけ）、「敵にダメージ」、「ダメージエリアを出す」（一時的な AttackEmitter で AttackData を出す。イベント中も止まらない）。AttackSwitch：DamageReceiver の OnHit を条件（DamageRule）で絞って EventSequence を実行、1回だけならセーブ（`Switch/<シーン>/<ID か階層パス>`） | ◎ |
| `Enemy/Attack/AttackData.cs`、`AttackShape.cs`、`AttackExecution.cs`、`TelegraphView.cs` | **攻撃**（段階2）。（11-13）「上から落ちる」の**ばらまき**：`dropCount` が 2 以上なら `AttackExecution.Rain` が `dropInterval` おきに `DropScatter`（歩ける範囲全体／敵の周り／プレイヤーの周り）へ落とす。`dropAimChance` の割合だけプレイヤーの近く（`dropAimJitter`）、影どうし `dropMinSpacing` 以上（今出ている影を static で全部の敵と共有）。1つずつの影・落下・当たる・揺れ・出す物は `OneDrop`（runner のコルーチン。`Cleanup` で止める）。AttackData（SO）＝予告（時間・表示・色・満ちる・点滅・順番・Unlit）→ 起点（敵／プレイヤー〔予告時・追う〕）・向き・形（円／長方形／扇形／リング、`AttackShape` が判定と表示のメッシュを両方作る）・壁で止める → 発動（一瞬／出し続ける〔回転〕／弾〔狙い・全方位・うず巻き・ばらまき。速さ・ダメージ・すり抜け・弾消し〕／**上から落ちる**／**下から突き出る**〔残す・当たり判定があれば壁〕／**設置して起爆**〔`PlacedBomb`〕）・突進（プレイヤーをすり抜け、壁で気絶）・当たる相手・効かないキャラ → 後隙。当てる処理は `AttackHits`（タグのない DamageReceiver はギミックとしていつも当てる。自分の子には当てない）。TelegraphView は使い回し（DontDestroyOnLoad のプール。`ShowShape` / `ShowCircle` で AttackData なしでも出せる）。`AttackExecution` は PatternRunner を相手に動く（体がなければ突進・アニメはしない） | ◎ |
| `Enemy/EnemyBlock.cs` | 敵を止める判定（`InputBlock.IsBlocked` + デバッグの「敵を止める」）。条件を足すときはここだけ | ◎ |
| `Enemy/Navigation/NavMesh2D.cs`、`EnemyNavArea.cs` | 2D ナビメッシュ（自動生成・シーンごと）。標準の NavMesh API を -90° 回して XY に重ね、動かない 2D コライダーを `CreateMesh` で取り出して壁にする。大きさ（小中大）ごとに別のナビメッシュ。壁の変化を 0.5 秒ごとに見て作り直す。シーンを出るときにデータと設定を消す。デバッグ表示（線のメッシュ）。EnemyNavArea：敵だけ入れない／通りにくい | ◎ |
| 🛠`Enemy/Editor/EnemyBaseBuilder.cs`、`EnemySampleBuilder.cs`、`EnemyPatternEditor.cs`、`AttackDataEditor.cs`、`AttackPreviewAnchor.cs`、`EnemyListWindow.cs` | Tools > 敵 > 共通プレハブとサンプルを作る／サンプルを作る（攻撃13・行動パターン11・敵のデータ11・部位ボスのプレハブ `Prefab/Enemies/Enemy_Sample_部位ボス`、段階6・7：倒れて残る・おとなしくなる、`Sample_順番に倒すグループ`・`Sample_スポナー` のプレハブ）、Hierarchy 右クリック > 敵 > 敵を置く／敵の通行設定エリア／攻撃の発生源（見えない敵）／攻撃で作動するスイッチ／戦闘エリア／部位を追加／グループ（全滅・撃破の順番）。共通プレハブは **`Resources/Enemies/Enemy_Base`**（`Enemy.Spawn` が実行中に読む）。行動パターンの Inspector（段階の折りたたみ・「＋」で行動の種類を選ぶ ReorderableList）、攻撃の Inspector（設定で使わない項目を隠す。**形のプレビュー**：Inspector の下に図、Scene ビューには最後に選んだ敵〔`AttackPreviewAnchor`〕の位置に形と弾の方向）。**敵の一覧**（`EnemyListWindow`、Tools > 敵 > 敵の一覧：全 EnemyData を表で編集・並べ替え・検索・新しく作る） | ◎ |
| `Damage/DamageInfo.cs`、`Damage/DamageReceiver.cs` | 攻撃の情報（量・種類 `DamageKind`・攻撃者・キャラ・位置・ゲージ判定）、`PlayerCharacters`（ノア／シグルの判定・パーティーの体力）。DamageReceiver（攻撃を受ける部品：部位・ギミック用、倍率、OnHit）と `DamageUtility.Apply / HitKey`（範囲攻撃・弾・体当たりはここを通す） | ◎ |
| `Behavior/Enemy/EnemyShotAction.cs` | Behavior Graph の「一定時間撃つ」ノード | ◎ |
| `Behavior/Enemy/AbcdefuckAction.cs`、`SampleAction.cs` | 練習用ノード（どのグラフからも使われていない） | △ **削除推奨**（下記） |
| `Spawner/ObjectSpawner.cs`、`Spawner/SpawnedObject.cs`、`Spawner/Enemy/EnemySpawner.cs` | 一定間隔で再出現（プレハブを出す古い作り。今もそのまま使える） | ◎ |
| `Spawner/Enemy/EnemyDataSpawner.cs` | **敵のスポナー（新しい作り）**（段階7）。敵のデータを何種類でも（順番／重みつきランダム）、同時にいる数・合計・1回に出す数・最初と次までの秒数・出る場所（複数・ばらつき・プレイヤーから離す距離）・条件（GameCondition）・条件を外れたら消す・予告の丸・全部倒したらイベントとフラグ。`Enemy.Spawn` で出す。EnemyBlock の間は時間が進まない。Hierarchy 右クリック > 敵 > スポナー | ◎ |
| `Spawner/Player/PlayerPartySpawner.cs`、`PlayerSpawnPoint.cs` | プレイヤーの生成と出現位置。出現位置に Sigle 用の位置があれば、Sigle はそこに出てノアの後ろへ歩いて付いていく（`PlayerHistory.SeedPath`） | ◎ |
| `Health/Health.cs` | 体力、`SetDeadSilently`（イベントを出さずに 0 にする。倒した記録から戻すとき）、`OnDied` / `OnDamaged` / `OnHealed` / **`OnDamagedInfo`**（攻撃の情報つき）/ **`OnBlocked`**（効かなかった）、`DamageFilter`（受ける前に量を変える。0 以下なら OnBlocked だけ出して終わり）、`LastDamage`、`Damage(int)` と `Damage(DamageInfo)`、`SetMaxHealth`、`OwnHealth` / `SetHealthSilently`（体力のセーブ用）、`Invincible` / `PlayerInvincible`、**体力の共有**（`ShareWith`：受けたダメージ・回復を共有先へ回し、自分のイベントも出す。2人の状態が「一緒」のときノア → シグルを `PlayerSwitchManager` が設定、離れたら共有しない） | ◎ |

### イベント・アイテム・フラグ・会話・セーブ（プランナー向けの中心）
詳しくは CLAUDE.md の「主な仕組み」と各 Docs。

| フォルダ | 主なファイル |
|---|---|
| `Event/` | `EventProcess/EventSequence.cs`、`EventAction.cs`、`EventZone.cs`、`Actions/`（SetActive / SpriteChange / Wait / **ScreenFade**＝画面の暗転。会話の画面〔並び順 100〕より奥の黒い幕 `ScreenCurtain`〔90、シーンごと〕なので、暗いまま会話できる）、**`SceneStartEvent.cs`**（シーンが始まったときに条件〔GameCondition〕を満たせば EventSequence を実行。「最初から暗転しておく」。OP で使用） |
| `Item/` | `ItemData.cs`、`ItemPickup.cs`、`Interaction/`（ItemInteraction / ItemCondition / ItemPossessionSwitch / ItemGive / ItemTake） |
| `Flag/` | `GameFlag.cs`、`GameFlags.cs`、`FlagCondition.cs`、`SetFlagEventAction.cs`、`FlagSwitch.cs` |
| `Talk/` | `DialogueManager.cs`（11-13：送りは E・Space・Enter、枠の右下の下にキーの説明 `showKeyHint`。**11-25 kura_study：「シネマ演出で出す」`useCinema`〔初期値オン＝全部の会話〕で、枠の代わりに上下の帯・下の帯の字幕〔名前はキャラの色で文の前。1文字ずつ・文字送りの音はそのまま。▼〕・カメラが少し寄る。マップのカメラがないシーンは今までの枠。帯が出きってから `cinemaTextDelay`〔0.5 秒〕後に最初の文、文字は `cinemaCharFade`〔0.25 秒〕で1文字ずつ浮かび上がる〔`FadeInChars`：TMP の頂点の色の透明度〕。立ち絵は `cinemaShowPortraits`〔初期値オフ〕のときだけ。隠した立ち絵の一覧は `Docs/シネマ演出で隠した立ち絵.md`**）、`Dialogue.cs`、`DialogueData.cs`、`DialogueEventAction.cs`（11-13：「会話データ」に DialogueData を直接入れられる。空なら前の作り方＝Dialogue）、`CharacterProfile.cs`、`Expression.cs`、🛠`Editor/DialogueCsv.cs` |
| `Save/` | `Save.cs`（スロット・仮置き・確定・書き込み。`AutoSlot`＝オートセーブ枠、`Write` はいつもオートセーブ枠へ、手動は `SaveToSlot`）、`AutoSave.cs`（旧ファイルの引き継ぎ・エディタでの直接再生。**終了時・シーン読み込み時の書き込みはやめた**）、`GameSession.cs`（はじめから・つづきから・タイトルへ・プレイ時間・再開場所の記録・`AutoSaveAt`／`AutoSaveOnArrival`・`AutoSaved` イベント）、`AutoSaveEventAction.cs`（イベントの部品「オートセーブ」：今の位置か指定した場所を再開位置にしてオートセーブ枠へ書く）、`AutoSaveIndicator.cs`（オートセーブしたとき右上に「オートセーブしました」。自動生成）、`SaveSlotInfo.cs`（Meta キーとスロットの概要）、`PlayTimeCounter.cs` |
| `Title/` | `TitleMenu.cs`（タイトル画面）、`SaveSlotButton.cs`（スロット1つ分の表示。オートセーブ枠は「オートセーブ」）、`ReturnToTitleButton.cs`（ボタンからタイトルへ）、🛠`Editor/TitleSceneBuilder.cs`（Title.unity を作る） |
| `UI/GameMenu/`（メニューに「メモ」：`noteButton`、`NoteBook.OpenList`）  | `GameMenu.cs`（Tab のメニュー：アイテム・ロード・タイトルへ、セーブポイントからのセーブの流れ、メッセージ）、🛠`Editor/GameMenuBuilder.cs`（`Resources/UI/GameMenu.prefab` を作る） |
| `UI/Common/` | `SaveSlotPanel.cs`（セーブデータ選択画面。NewGame / Continue / Load / Save。一番上にオートセーブ枠の行を実行中に複製して足す〔セーブのときは出さない・はじめからはこの行だけ〕。`AnySaveExists`）、`MenuKeyboardNav.cs`（ボタンの並びをキーボードで選ぶ：最初のボタンを選ぶ・↑↓で回る・外れたらキーで戻す・選ばれた色。SceneGameOver の Canvas に付けた）、`ConfirmDialog.cs`（はい／いいえ。左右移動は2つの間だけ）、`UISubmitKeys.cs`（UI の決定に Space を足す・キー操作で選択が動いたら選択の SE。起動時に自動生成）、`UISound.cs` / `UISoundSettings.cs`（UI の効果音。`Resources/UISounds.asset`）、`UIButtonSound.cs`（ボタンに付けると押したときに鳴る）、🛠`Editor/UISoundGenerator.cs`（仮の電子音を `Assets/SE/UI/` に作る）、`PlaceNameTable.cs`（場所の表示名、`Resources/PlaceNames.asset`）、🛠`Editor/MenuUIBuilder.cs`（メニュー系 UI を作る共通処理）、`FontFallback.cs`（12-04。**文字の予備**：ふだんの文字のデータ `NotoSansJP-Regular SDF` を静的にし、ない文字は起動のたびに同じ .ttf・同じ設定で作る保存しない予備〔DontSave〕で描く＝遊んでもフォントのファイルが変わらない。設定 `Resources/UI/FontFallback.asset`）、🛠`Editor/FontFallbackEditor.cs`（再生していないときも予備を付ける・文字のデータを保存する直前に予備を外す〔`FontFallbackSaveGuard`〕・Tools > 素材 > 文字のデータに文字を足す〔会話の CSV・シーン・データ・スクリプトの日本語のうち足りない物を足して保存〕） |
| `SavePoint/` | `SavePoint.cs`（調べるとセーブ。Intaractable。戦闘エリアの戦闘中はセーブできない）、🛠`Editor/SavePointCreator.cs`（Hierarchy 右クリック > セーブポイント） |
| `Common/InputBlock.cs` | プレイヤーの操作を止める判定（会話・暗転・アイテム画面・イベント・メニュー・謎解きの画面・シネマ演出の字幕・1枚絵のキー待ち） |
| `Intaract/Intaractable.cs` | 「調べる」の基底（範囲に入って E）。範囲の中のプレイヤーを覚え、**操作中のキャラだけ**を player にする（ついてくる相棒・待たせている相棒には反応しない。キャラを切り替えると入れ直す）。`OnPlayerEnter` / `OnPlayerExit` も操作中のキャラだけ（謎解き段階3） |
| `Intaract/InteractPrompt.cs` | **キーの案内**（11-13）：`IInteractPrompt`（`PromptVisible`・`PromptLabel`）と `InteractPromptView`（自動生成・シーンをまたぐ。操作中のキャラが範囲にいる調べる物のうち一番近い物の上に「[E] 調べる」など。入力停止中は出さない）。IInteractPrompt を持つ物（ItemInteraction〔調べたとき・実行できるルールがあるときだけ・文は Inspector〕、GimmickInteractable〔使えるキャラだけ・`CanPrompt`〕、NotePickup「読む」、TimpaniPeg「締める」）はその判断、持たない物は種類ごとの文（ItemPickup「拾う」・SavePoint「セーブ」・Dialogue／DefeatedTalk「話す」・Treasure「開ける」・KeyItem）で、Intaractable の player をリフレクションで見る |
| `Manager/InventoryManager.cs` | 所持品（シングルトン、シーンをまたぐ、セーブ） |
| `Key/KeyItem.cs`、`Treasure/Treasure.cs` | 古い鍵・宝箱（NoahData.hasKey を使う）。ItemInteraction で同じことができる | △（シーンで使用中） |
| `CheckPoint/CheckPoint.cs` | 触れると再開する位置を記録して Commit + Write（Write はオートセーブ枠へ） | ○（**どのシーンにも置かれていない**） |
| `Scene/SceneChange.cs`、`Scene/SceneFader.cs` | 暗転つきシーン遷移（SceneFader は自動生成・シーンをまたぐ。`FadeThrough`：シーンを変えずに暗転→処理→明転） | ◎ |
| `UI/ItemMenu/ItemMenuUI.cs`、`ItemSlotUI.cs` | アイテム画面（Resources から自動生成）。メニュー画面から `OpenFromMenu` で開く（GameMenu がないときだけ Tab で直接開く） | ◎ |
| `UI/Life/LifeUIController.cs` | ハートの表示（Stage1_1・Stage1_2 の `Canvas/LifeUI` は画面の左上に固定。11-13）。`PlayerCharacters.PartyHealth`（一緒＝シグルの体力、離れる＝操作中のキャラ）を見る。最大の体力の数だけハートを出す（足りなければ複製）。色で区別（一緒・ノア・シグル） | ◎ |

### 演出（音・エフェクト・アニメ・明るさ）
| フォルダ | 内容 | 手順書 |
|---|---|---|
| `Bgm/` | `BgmManager`（クロスフェード、エフェクト）、`SceneBgm`（条件つきルール）、`Conditions/`（Area / Flag / Health）、`Effects/`（進行度か**色の戻り具合**〔11-29、`BgmEffectProfile` の「何で変えるか」〕で音を変える。こもり・揺れ・やまびこ・響き・**音程のゆれ**〔11-29、調律のずれ〕。見本 `Assets/Data/Audio/Bgm_調律（ずれ → そろう）`） | なし |
| `Se/` | `SeManager`（SeData で再生、ループ、追従）、`SePlayer`、`FootstepSe`（ノア・シグルのプレハブに付いている。鳴らし方＝一歩ずつ〔11-14 から〕／歩いている間ループ）、`SceneFootstep`（11-14。足音の設定＝このシーン・範囲の中だけ足音を替える。外のマップ Stage1_1 は砂の録音のループ。🛠`SceneFootstepMenu`）、`HealthSe`（11-14 ノア・シグルのプレハブに付けた。体力を共有しているとき1回の攻撃で鳴るのは当たったキャラの音だけ）、`SeEventAction`、🛠`SeDataCreator`、`WorldSong`（11-29「その場で歌う」：条件か色の戻り具合で歌い出す・近づくと聞こえる・近い 2 つまで・BGM の小節の頭から・近いと BGM を少し下げる・歌に合わせて光が脈打つ。`SeManager.SetVolumeScale`／`IsPlaying` と `BgmManager.SetDuck`／`CurrentTime` を足した）。素材の置き場所・入れた先は `rules/audio.md` | なし |
| `Se/Chorus.cs`、`ChorusEventAction.cs` | （12-04 kura_study）**声を合わせる**：何体かの歌（SeData）と光（Light 2D）を、ばらばら → 同じ拍に。部品は歌い出す・そろえる・やめる。セーブしない。S12 で使う |
| `Effect/` | `EffectManager`、`EffectData`、`EffectTrigger`（コードなしで出す）、`EffectEventAction`、🛠エディタ一式 | `Effect/README_エフェクトの使い方.md` |
| `SpriteAnimation/` | `SpriteAnimator` + `SpriteAnimData`（新方式）、`SpriteFrameBlend`（11-19。コマの間を混ぜ・水面の高さを合わせて上下・水のゆらぎ。シェーダー `Assets/Shaders/SpriteFrameBlendWave.shader`〔CT/Sprite Frame Blend Wave。明かりなし。「シーンの明るさに合わせる」で Global Light 2D の色×強さを掛ける〕＋`Mat_SpriteFrameBlendWave`。Stage1_0 の波）、`CharacterAnimLink`（移動・体力で自動切り替え）、`AnimEventAction`、🛠エディタ一式。`SpriteAnimation.cs`（Animator 版）は古い | `SpriteAnimation/README_アニメーションの使い方.md` |
| `StageDarkness/` | `StageDarkness`（ステージを暗くしてプレイヤーの周りだけ明るく）、`LightSource`。（11-26）再生中は全体の光を自分で書かず、暗さと暗い所の色を `PresentationDirector.ReportDarkness` に渡す（窓口が光の層の上に掛ける。光の層がないときは前と同じ値） | なし |
| `Presentation/`（11-26） | **演出の基盤**（指示書 CT_presentation_mood_light_weather_still）。`PresentationDirector`（窓口。再生で自動・DontDestroyOnLoad。色調・光・天候の層〔既定＜範囲＜イベント＜回想、天候は既定＜イベント＜範囲＜回想〕を重ね、今の見た目から次へなめらかに。色調＝実行中に作る Volume〔ColorAdjustments・WhiteBalance・SplitToning・Vignette・FilmGrain・Bloom〕、加工がないときはカメラのポストプロセスを切る。光＝Global Light 2D と `SceneLight`。品質「軽い」で粒子・にじみを外し天候の粒を半分。セーブ `Presentation/<シーン>/Mood・Light・Weather`＝イベントの層の名前〔回想は記録しない〕。`Set〜`／`Clear〜`／`SetBase`／`EnterFlashback`／`ExitFlashback`／`Describe`。S4 の時代プリセットはここから呼ぶ）、`PresentationTypes`、プリセット `MoodPreset`・`LightPreset`・`WeatherPreset`・`FlashbackPreset`（**`Assets/Resources/Presentation/` に置く**＝セーブから名前で探す）、`ScenePresentation`（シーンの演出の既定・フラグの条件）、`SceneLight`（場面の光・グループ）、`WeatherView`（天候の粒。カメラについてくる・World 空間・はね・かすみ・環境音）、`WeatherArea`（天候の範囲）、`FlagFade`（フラグでなめらかに出す）、`StillView`（1枚絵の画面。並び順 95・`IsBusy` は InputBlock）、色調の塗り替え（11-26。Color Lookup に実行中に作る対応表。`MoodPreset` の塗り替えの欄・`RemapStop`・`RemapMode`。光のプリセット「青い夜」・`LightPreset.playerGlow`・`PresentationMenu.BuildBlueYellowLight`）、`DialogueMoodLayer`（11-26。色調の「会話画面にもかける」：立ち絵に `CT/UI Mood`〔`Assets/Shaders/UIMood.shader`・`Resources/Presentation/Materials/Mat_UI_Mood` の複製〕、文字は CanvasRenderer の色（マテリアルは複製しない）、会話中だけ並び順 101 に粒子と周辺の暗さ。対象は `DialogueManager.GetMoodTargets`・`CinemaMode.GetMoodTexts`）、試し用の `PresentationStation`（演出の台座：調べるたびに次のプリセット・回想・暗さ・全部戻す。GimmickInteractable）・`PresentationStatusView`（右上に今の状態。エディタと Development Build だけ）、部品 `Events/`（色調を変える・戻す、光を変える・戻す、天候を変える、回想に入る・戻る、1枚絵を出す・閉じる）、🛠`Editor/PresentationPresetBuilder`（Tools > 演出 > 最初のプリセットを作る）・`PresentationMenu`（Hierarchy 右クリック > 演出）。コマ落ちは `SpriteAnimator.GlobalStepFps`。**11-27 手の動作・波紋**：`Gesture/GesturePreset`・`GestureView`（画面下の案内と輪）・部品「手の動作を待つ」`GestureEventAction`（IsBusy → InputBlock）、`PresentationValues`（名前つきの数値）・`PresentationValueBinder`「演出の数値で動かす」・部品「演出の数値を変える」、`Ripple/RipplePreset`・`RippleView`・`RippleSystem`（残す ID はセーブ `Ripple/<シーン>/list`）・`RippleSpot`「残る波紋（フラグで）」・部品「波紋を広げる」「波紋を消す」、部品「色の戻り具合を変える」`ColorRestoreEventAction`（窓口の `SetRestoreAmount`・`ScenePresentation` の色が戻ったときの色調・光） | `Docs/演出の作り方.md` |
| `Presentation/ScreenLensLayer`（11-27） | **画面のレンズの層**（窓口が自動で付ける）。色調のプリセットの「画面の縁」（4:3 の端を帯の色へぼかす＝9 分割の絵・角の丸み、上下のグラデーション）を、カメラの `pixelRect` に合わせた Screen Space - Overlay の Canvas（並び順 -10＝帯 -1000 の上・HUD 0 の下）に UI の絵で重ねる。`PresentationDirector.ApplyMood` から `Apply`、シーンごとに `SetCamera`。段階 2 の光漏れ（左右の帯・角の焼け・縦の筋。揺れと一瞬光る。`CT/UI Screen` で重ね、範囲は RectMask2D で切る）。段階 4 のレンズフレア（太陽 `LensSun` の画面の位置に白い光・中心を通る線の上のゴースト 6・全体のかぶり。色調の `flare` を掛ける） |
| `Presentation/SkyPreset`・`SkyView`・`Events/SkyEventAction`（11-27） | **塔の外の空**：空のプリセット（`Resources/Presentation/Sky/` に 7 つ）、窓口が付ける `SkyView`（カメラの子に空の絵。見上げる＝空・雲・星／見下ろす＝かすみ越しの地面・下の雲・下へ続く外壁。既定＜イベントの層、イベントの層をセーブ `Presentation/<シーン>/Sky`）。`ScenePresentation` の「外側の空」「外側の見え方」「外壁を下へ続ける」。部品「空を変える」 |
| `Presentation/ScreenFrameSettings`・`Events/ScreenFrameEventAction`（11-27） | **いつもかける画面の縁**：色調に関係なく、マップのシーンにいつも縁のぼかし・上下のグラデーション・ビネットをかける（`Resources/Presentation/ScreenFrame`）。窓口が色調の値に強い方で重ねる（`PresentationDirector.WithFrame`）。シーンの「いつもの画面の縁を使う」、部品「いつもの画面の縁」（セーブ `Presentation/<シーン>/Frame`） |
| `Presentation/LensSun`（11-27） | **太陽（レンズフレア）**：置いた場所を太陽にして ScreenLensLayer にフレアを出させる（強さ・色・光の大きさ・ゴーストの強さ・白いかぶりと色・画面の外でも出る距離）。static の一覧（`Current`＝強い方）。Hierarchy 右クリック > 演出 > 太陽（レンズフレア）（`PresentationMenu`） |
| `Shaders/UIScreen.shader`（11-27） | `CT/UI Screen`：UI の絵を「スクリーン」で重ねる（光を足す）。マテリアル `Resources/Presentation/Materials/Mat_UI_Screen`（`PresentationPresetBuilder` が作る）。光漏れ・フレアが使う |

### プランナー用ツール・その他
| ファイル | 役割 |
|---|---|
| 🛠`Common/Editor/`（SceneChecker / SceneCheckWindow / DebugWindow / SceneLookup / PickerDrawers）、`Common/Attributes/PickerAttributes.cs` | ③④⑤（デバッグウィンドウに「イベント（その場で試す）」〔EventSequence を名前で絞り込んで実行・止める、11-13〕、「敵」：止める・経路の表示・倒す・**攻撃を出させる**・スポナー／グループの状態。シーンチェックに敵・敵の通行設定エリア・倒した記録のキーの重なり・グループ・ウェーブ・スポナー。11-14：合図・オートセーブの置き忘れ・出現位置／やり直す位置が壁や範囲の外・キーの案内が出ない物・会話の長さ〔F2〕。11-20：出現位置・直接再生の位置でノアの足元が出口・入ると動く範囲に重なる〔`CheckSpawnTriggers`〕。`QuickReferenceBuilder`〔F3〕：Tools > 手順書 > 早見表を作り直す → `Docs/早見表（自動）.md`〔メニュー・イベントの部品・コンポーネントの項目と Tooltip・データ・標準の合図をコードから〕） |
| 🛠`Common/Editor/FlowMap.cs` | 仕掛けの流れ図（11-20。Tools > 手順書 > 仕掛けの流れ図を作り直す・`FlowMap.Build()`）。Build Settings の全シーンを重ねて開き（保存しない）、MonoBehaviour の保存される欄を反射でたどって「条件（FlagCondition・ItemCondition〔notHave は届く判定に使わない〕・GimmickCondition）→ EventSequence の中身（SetFlag・ItemGive／Take・Gimmick・Note・SceneChange）」をつなぎ、`Docs/仕掛けの流れ/<シーン>.md`（Mermaid と表）と README に書く。点検：どこからも ON にならないフラグ・条件がそろわない物（そろう物がなくなるまで繰り返す近似。シーンの順番は見ない）・一度に変わる物が多い所（5 以上。見た目だけの物は数えず、同じ親のスイッチは1つ）。例外は `Docs/仕掛けの流れ/_例外.tsv` |
| 🛠`Common/Editor/MapShot.cs` | 配置の撮影（11-20。Tools > シーンチェック > 配置を撮影する・`MapShot.Capture(パス, 1マスの px)`、`room-build/scripts/mapshot.ps1`）。MapBounds の絵（なければ絵の全部）の範囲を一時カメラで撮り、WalkArea の外を暗く・1 マスの線・Collider2D の範囲を種類の色で重ね、出現位置にノアの足元の丸を描いて PNG（`Temp/MapShot/`）。出現位置の座標（左上基準・中心基準）も返す |
| `Common/Attributes/LabelAttribute.cs`（`[SerializeReference]` の部品はクラス名を変えるとデータが消える。変えるときは `[MovedFrom]`）、🛠`Common/Editor/LabelDrawer.cs` | `[Label("日本語")]`：Inspector の項目名（InspectorName は enum の値にしか効かないため）。`[Label("名前", min)]` / `[Label("名前", min, max)]` で最小値・スライダー。リストには付けない |
| `Common/GameCondition.cs` | 条件のまとめ（フラグ・アイテム〔既存の FlagCondition / ItemCondition をそのまま中に持つ〕・操作中のキャラ・パーティーの体力・プレイヤーがいる範囲・**仕掛けの状態** `gimmicks`・**2人の状態** `party`）。`IsMet` / `AllMet` / `AnyMet` |
| `Gimmick/GimmickState.cs` | **仕掛けの状態**（謎解き段階1）。**時間で戻る**（段階2：戻るまでの秒数・残り時間の音・戻ったときの音、`RemainingTime`。InputBlock の間は進まない、入り直したら最初から）。ON/OFF か 0〜n の段階、最後の次は最初へ、変わったときのイベント、`Changed` イベント、セーブ（`Gimmick/<シーン>/<ID か階層パス>`、固定は `/Locked`）、`Set`（固定中は force のときだけ）/`TurnOn`/`TurnOff`/`Toggle`/`Advance`/`ResetValue`/`SetLocked`、`All` |
| `Gimmick/GimmickCondition.cs` | 仕掛けの状態の条件（ON・OFF・値・以上・以下）。`GameCondition.gimmicks` の要素 |
| `Gimmick/GimmickReaction.cs` | **条件で動く物**（扉・橋）。**Moves**（段階2：置いた位置から offset だけ、動く時間をかけてずらす。Rigidbody2D があれば position も）。条件で Show/Hide When Met を毎フレーム決める、満たした／満たさなくなったときのイベント、一度満たしたらずっと（`Reaction/<シーン>/<ID>`）。条件が空なら満たさない |
| `Gimmick/PuzzleCheck.cs` | **答え合わせ**。入力（GimmickState）を 全部 ON／決めた順番（間違えたら戻す。読み込み時は最初から）／決めた組み合わせ。いつ確かめるか（変わるたび／イベントで）。正解で自分の GimmickState を ON・固定、入力を固定。（11-20）答え合わせをする条件（GameCondition。満たさない間の入力は無視）・入力を叩く扱い（数えたらすぐ OFF に戻す＝同じ入力を何回でも）・進み具合を書く GimmickState（ランプ用）。入力の Changed には重なりを除いて1回だけ登録。書斎（Stage1_3）の太鼓で使用 |
| `Gimmick/GimmickSwitch.cs`、`CharacterRestriction.cs` | **調べるスイッチ**（Intaractable）。切り替え・ON・OFF・次へ、使えるキャラ（両方・ノアだけ・シグルだけ）、使える条件、使えないとき・条件を満たさないとき・固定のときのイベント。範囲の中の操作中のキャラだけが調べられる |
| `Gimmick/FloorSwitch.cs` | **床スイッチ**（謎解き段階2）。乗っている間だけ ON は、読み込み後 2 回目の FixedUpdate で、セーブの値でなく今乗っているかに合わせる（固定中は変えない）。Is Trigger の範囲に乗った物（ノア・シグル・押せる箱・敵。中心が範囲の中）を FixedUpdate で数え、必要な数以上で押される。乗っている間だけ／一度で ON／乗るたびに切り替え |
| `Gimmick/PushBlock.cs`、`GimmickHole.cs`、`PushBlockResetEventAction.cs` | **押せる箱と穴**。箱：Kinematic、操作中のキャラが上下左右に「押し始めるまで」歩き続けると 1 マス（行き先を OverlapBox で確かめ、壁・箱・キャラ・敵があれば動かない。埋まっていない穴なら落ちて埋める）。押せるキャラ、位置と落ちたかをセーブ（`Block/<シーン>/<ID>`）、`ResetToHome`・`All`。穴：当たり判定で通れない、埋まると消える（GimmickState の ON）。イベントの部品「押せる箱を元に戻す」 |
| `Gimmick/ItemSocket.cs` | **置き台**。アイテムをはめる（消費する／見せるだけ）、取り外せる、はめた物の絵（大きさを合わせる）、使えるキャラ |
| `Gimmick/GimmickVisual.cs` | **状態で見た目を変える**。状態の値ごとに絵・色・表示する物・有効にする部品（燭台の火と LightSource など） |
| `Party/PartyRejoinArea.cs` | 合流の範囲（2人がそろうと一緒に戻す・イベント・待て／ついてこいを使えるように・1回だけ `Rejoin/<シーン>/<ID>`） |
| `Party/PartyWarpEventAction.cs` | イベントの部品「キャラを移す」（ノア・シグル・操作中・相棒を移す場所へ。暗転つき） |
| `Party/PartyPersistence.cs` | 2人の状態のセーブ（`Save.BeforeCommit` で `Party/Mode`・`Current`・`Scene`・`PartnerX/Y`・`WaitLocked`・**`NoahHP`・`SigleHP`**）と復元（`PlayerPartySpawner` から。状態は同じシーンのときだけ、体力はどのシーンでも。体力の記録が 0 以下・なしなら満タン） |
| `Party/PartyRoute.cs` | 相棒が合流する道（まっすぐ CircleCast で行けるか。通り抜けられる壁は無視 → ナビメッシュの回り道 → なければ来られない） |
| `Party/CharacterBarrier.cs` | キャラによって通れる壁（通れるキャラの当たり判定と IgnoreCollision。0.5 秒ごとにかけ直す）。一緒のときに通れるキャラが入ると相棒を待機に。通れないキャラが触れると目印 |
| `Party/BreakableWall.cs` | 壊せる壁（DamageReceiver。攻撃したキャラ・種類・ゲージ判定・回数。壊れると当たり判定を切り、絵を消す／差し替える。GimmickState の ON でセーブ） |
| `Party/ConditionalVisible.cs` | 条件で見える物（GameCondition。SpriteRenderer・Tilemap の濃さをふわっと変える、当たり判定を見えている間だけ／見えていない間だけ） |
| `Party/LiftPoint.cs` | 持ち上げる場所（GimmickInteractable。移るキャラ・行き先・相棒の手伝いが要るか。弧を描いて移り、手伝った相棒は待機、移ったキャラを操作） |
| `Party/PartyHint.cs`、`PartyHintView.cs`、`PartyHintSettings.cs` | 相棒の目印（使えないキャラで近づくと「シグル」「ノア」の札。仕掛けが毎フレーム `Request`、`PartyHintView` が札を出し消し。設定は `Resources/PartyHints.asset`） |
| `Party/Bark/`（`BarkData`・`Bark`・`BarkView`・`BarkWatcher`・`BarkSettings`・`BarkEventAction`・`BarkArea`） | **相棒の一言**（謎解き段階6）。BarkData（SO、`Resources/Barks/`）：使う・きっかけ `BarkTrigger`（18 種。番号は末尾に足す）・秒数・体力の割合・倒した敵・条件（GameCondition）・優先度・確率・回数（何度でも／シーンで1回／ゲームで1回＝`Bark/<名前>` でセーブ）・次に出せるまで・出すまでの間・候補（`BarkVariant`＝行 `BarkLine` のリスト。2行以上で掛け合い。話すキャラ `BarkSpeaker`）。`Bark`（static）：`Fire(trigger, BarkContext)`（条件・待ち時間・確率で絞り、優先度の高いものを選ぶ。出している一言より高ければ割り込む）、`Play`・`PlayLines`（イベント・範囲）、`CanPlay`・`WhyNot`・`ResetHistory`・`Muted`・`Log`・`Reload`。`BarkView`：吹き出し（TMP のワールド文字・1つだけ・掛け合いは順番・画面の外は画面の下に名前つき・会話/メニュー/謎解きの画面/暗転でやめる。自動の一言は InputBlock の間は 4 秒まで待つ）。`BarkWatcher`（シーンごとに自動生成）：2人の状態（待たせた・呼び戻した・離れ離れ・合流。着いて 1.5 秒は出さない）・切り替え・ダメージ／体力・`Enemy.Defeated`・待たせている時間・止まっている時間・シーンに着いた。ほかのきっかけは GimmickInteractable（`Refuse`・`RefuseCharacter`）・PushBlock・PartyHintView（目印が出た）・PlayerSwitchManager（来られない）・PuzzleCheck／CodeLock（正解・間違い）から。BarkSettings（`Resources/BarkSettings.asset`）：一言どうしの間・秒数・見た目。BarkEventAction：イベントの部品「一言」（データか文・終わるまで待つ）。BarkArea：一言の範囲 |
| 🛠`Party/Bark/Editor/`（`BarkMenu`・`BarkListWindow`・`BarkCsv`） | Hierarchy 右クリック > 仕掛け > 2人 > 一言の範囲、Tools > 仕掛け > 相棒の一言 > 一言の一覧（表で編集・探す・きっかけで絞る。再生中は出せない理由・▶ で出す・出さない・記録を消す・最近出した一言）／新しい一言を作る／一言の設定を作る／CSVから取り込む（`Resources/Barks/<CSV名>/`、同じ名前は上書き）／CSVのひな形／すべてCSVに書き出す。CSV の読み書きは `DialogueCsv` の internal の関数を使う |
| 🛠`Party/Editor/PartyMenu.cs` | Hierarchy 右クリック > 仕掛け > 2人 > 狭い通路／壊せる壁／条件で見える物／持ち上げる場所、Tools > 仕掛け > 相棒の目印の設定を作る |
| `Gimmick/UI/PuzzleUI.cs`、`PuzzleUISettings.cs` | **謎解きの画面**（段階5。必要なときに作る uGUI〔DontDestroyOnLoad、並び順 550〕）。`OpenCode`（番号錠：←→ 桁・↑↓ 変える）、`OpenChoice`（リストから選ぶ。絵つき）、`OpenText`（文章。TMP のページ）。`IsOpen` / `IsBusy`（InputBlock）。見た目は `Resources/PuzzleUI.asset` |
| `Gimmick/CodeLock.cs` | **番号錠**（使える文字・答え・前の入力を覚える。正解で GimmickState を ON・固定） |
| `Gimmick/Note/`（`NoteData`・`NoteBook`・`NotePickup`・`NoteEventAction`） | **メモ**。NoteData は `Resources/Notes/`。持っているかは `Note/<ID>`。`NoteBook.OpenList`（メニューの「メモ」：一覧 → 読む → 一覧へ戻る） |
| `Gimmick/ExamineSequence.cs` | **調べるたびに変わる**（N 回目のイベント・最後まで行ったら・回数を GimmickState に出す・`Examine/<シーン>/<ID>`） |
| `Gimmick/Death/`（`InstantDeath`・`DeathTrap`・`DeathEventAction`・`RetryPoint`） | **即死とやり直し**。RetryPoint：入ると Save.Commit・やり直す位置・一時フラグの写し（static。シーンをまたがない）。InstantDeath：演出を待って、やり直す＝仮置きを捨てる・フラグと所持品を戻す・同じシーンを読み直してやり直す位置から（記録がなければセーブの再開位置）／ゲームオーバー＝今の体力を 0 に |
| `Gimmick/GimmickInteractable.cs` | 調べる仕掛けの共通の土台（Intaractable を継承。範囲の中の操作中のキャラだけ、相棒が出たときに操作中のキャラを入れ直す、断るときの反応）。GimmickSwitch・ItemSocket が継承 |
| `Gimmick/GimmickEventAction.cs` | イベントの部品「仕掛けを操作」（ON・OFF・切り替え・次へ・値・戻す・固定・固定を外す・答え合わせ・入力を戻す。固定されていても変える） |
| 🛠`Gimmick/Editor/PuzzleMenu.cs` | Hierarchy 右クリック > 仕掛け > 謎解き > 番号錠／メモ／調べるたびに変わる／即死の罠／やり直す位置、Tools > 仕掛け > 謎解きの画面の設定を作る、Tools > メニュー画面 > メニューに「メモ」を足す（プレハブを作り直さずにボタンを足す） |
| 🛠`Gimmick/Editor/GimmickListWindow.cs` | **仕掛けの一覧**（Tools > 仕掛け > 仕掛けの一覧。段階7）：シーンの GimmickState ごとに種類・使えるキャラ（部品の user / passable / breaker）・段階・最初／今の値・つながっている先（`GimmickWiring.Collect`）。つながっていない物はオレンジ（壊せる壁・穴は除く）。2人の仕掛け・演出の部品の一覧。再生中は切り替え・戻す |
| 🛠`Gimmick/Editor/GimmickSampleBuilder.cs`、`Gimmick/GimmickSampleMemo.cs` | **サンプルの部屋**（Tools > 仕掛け > サンプルの部屋を作る。段階7）：`Assets/Prefab/Gimmicks/Sample/` に壁つきの部屋のプレハブ 6 つ（押せる箱と床スイッチ・燭台の順番・番号錠とメモ〔`Resources/Notes/Note_Sample_金庫の番号`〕・同時押し・狭い通路とお互いの扉・像の部屋）。GimmickMenu の `BuildSwitch` / `BuildDoor` / `BuildPuzzle` / `BuildFloor` / `BuildBlock` / `BuildBrazier` を使う。GimmickSampleMemo は部屋の説明（Inspector 用・ゲームでは何もしない） |
| 🛠`Gimmick/Editor/GimmickWiring.cs`、`GimmickMenu.cs` | 配線の表示（シーンの全 MonoBehaviour の GimmickState への参照を矢印で。選んだ物につながる線だけ／Tools > 仕掛け > 配線をいつも全部表示）。Hierarchy 右クリック > 仕掛け > …（選んだスイッチを条件・入力に入れる。`FirstCallThisClick` で複数選択でも 1 回） |
| 🛠`Flag/Editor/`、`Item/Interaction/Editor/`、`UI/ItemMenu/Editor/`、`Event/EventProcess/Editor/` | ひな形・一覧・Inspector。（11-13）`EventSequenceEditor`＝「流れ」（部品を番号・日本語名・一言要約で並べ、▶ でその場で編集・↑↓・×・＋ 部品を追加〔分類メニュー〕）、再生中の「今すぐ実行」「止める」・実行中の部品を緑（`EventSequence.CurrentAction`）。`EventActionCatalog`＝部品の日本語名・分類・要約（新しい EventAction は表に1行足す） |
| `Singleton/Singleton.cs` | `Singleton<T>`（`persistAcrossScenes` でシーンをまたぐ） |
| `Fps/Fps.cs` | 60fps 固定（各シーンに配置） |
| `Debug/CircleDebugRenderer.cs` | 円のデバッグ表示 |
| `Debug/PerfMonitor.cs` | （11-13）性能の計測。エディタと Development Build だけで自動で作られる（シーンをまたぐ）。画面右上に FPS・処理時間（PlayerLoop − 60fps の待ち）・スクリプトの時間・メモリ・1フレームの確保・ドローコール（F3 で切り替え、PlayerPrefs `Debug_PerfOverlay`）。`BeginRecord`／`EndRecord`（毎フレームの値を記録して中央値・p95・スパイクなどを1行に）・`Snapshot`／`CollectNow`（メモリと読み込まれている物の数）。Claude の `unity-playtest/scripts/perf.ps1` が使い、結果は `PerfLog/perf.csv`・`leak.csv`。**エディタでは GC の確保にエディタの分も入る**（ゲームの分だけは perf.ps1 がプロファイラの PlayerLoop で測る） |
| `Debug/Editor/ScenarioRunner.cs`（11-28） | **テストシナリオの実行役**（エディタ専用・Claude の道具）。`unity-playtest/scripts/scenario.ps1` がシナリオの残りの行と C# の式（ラムダ）を 1 回の eval で渡し、`EditorApplication.update` で 1 行ずつ進め、結果を `%TEMP%\ct_scenario_<名前>.txt` に書く。エラーは `Application.logMessageReceivedThreaded` で数える。`expect looks`（192×108 に縮めて `Tests/Baselines/<名前>.png` と比べる・違う所を赤くした画像）。前の実行役は `scenario_legacy.ps1`。12-04：区切り `mark`（セーブの中身をリフレクションで読んで書く。`Save.cs` は変えない）と `resume`（`-From`。オートセーブ枠に写して `GameSession.Continue`）、速く進める `-Speed`／`speed`（`Time.timeScale` は 1 か自分の値のときだけ書く・`key` の間は等速）、前から落ちている行（`Tests/known_failures.tsv`）は KNOWN で数えない。`wait 秒` は `-Speed` でも本当の秒数。カメラの跳びの見張り `camera watch`／`expect camera-smooth`（1 フレームの動きの最大と縦横比の変わり方。warp のあとの最初の大きな動き・暗転の間・カメラが変わったときは数えない） |
| `StateMachine/`（StateMachine / IState / State）、`ComponentBase/ComponentBase.cs` | △ どこからも使われていない |
| `kari/player/`（kari_player / kari_player2 / kari_player_test） | △ 仮プレイヤー。シーンでは未使用（StageDarkness がプレイヤー探しの予備に kari_player_test を参照） |

---

## 4. 問題点（未修正）

優先度：**高** = 遊ぶと気づく不具合 ／ **中** = 条件次第で不具合・提出前に直したい ／ **低** = 整理・品質

**2026-11-08 に全項目を再確認済み**（コードの検索、エディタでのシーンチェック〔Build Settings の4シーン〕・参照の空き・Missing Script・プレハブの構成の確認、再コンパイル）。再生しての確認はしていない。🆕 = この再確認で新しく見つけたもの。
- 再コンパイル：エラー・警告なし。Missing Script：4シーン・全プレハブともなし。

### 不具合・不具合の可能性
| 優先度 | 場所 | 内容 |
|---|---|---|
| 低 | テストシナリオ `stage2_rest` の 6 行目 | 🆕（12-03、作業台 段階 5 のあとに全部流したとき・未調査）「眠っている間は立ち姿を隠す」の確かめ（着いて 1 秒後）が 2 回続けて不合格。直接再生して見ると、着いたときのイベントは流れていて立ち姿も隠れている（時間の揺れで確かめが早すぎると見ている）。もう 1 回目は 35 行目（暗転のまま止まる）も落ちたが、流し直すと合格。EventSequence の「前と同時」は今のシーンでは使っていない。直すなら 6 行目を `expect within 3 …` にする |
| 中 | Stage1_3 `着いたとき（シグルが扉を殴る → ロック）`・Stage_1_Boss `着いたとき（戦闘前の会話）` | 🆕（12-02、作業台 段階 3 の点検 `MomentChecks` で見つけた・未修正）着いたときのイベント（SceneStartEvent）の「1 回だけ」のフラグ（`Flag_Shosai_DoorsLocked`・`Flag_Timpani_IntroSeen`）を、流れの**途中**で立てている。流れの途中でセーブ・ロードされると、続き（ロック・戦闘前の会話の後半）が二度と流れないおそれ。直すなら、フラグを立てる部品を流れの最後へ（各シーンのレシピ）、または場面（SceneMoment）に置き換える |
| 低 | テストを続けて流したときのコンソール | 🆕（11-29）`More than one global light on layer ... for light blend style index 0` のエラーが 12 件、1 回だけ出た。`presentation_test` が終わって次のテスト（shosai）のシーンを開くまでの間＝**エディタでシーンを切り替えている途中**（再生中ではない。シナリオはすべて合格）。どのシーンのファイルも Global Light は 1 つ、プレハブには 0。`presentation_test` だけ・`presentation_test`→`full_run` で流し直して出なかった。ゲームには影響なし。また出たら、そのときの前後のテストを記録する。**12-01：エディタで 2 つ目のシーンを重ねて開いたとき（OpenSceneMode.Additive。Claude が T字通路を調べたとき）にも同じエラーが出た**＝シーンが一瞬 2 つ開いている間に Global Light が 2 つになるのが原因と考えられる（害はない） |
| 低 🆕 | シナリオの命令 `wait scene <名前>` | 12-01：`wait scene Stage1_4` が `Stage1_4W` にいる間にも通った（名前の頭が同じシーンで、移る前に合格になる）。左右の部屋のシナリオは `expect within 秒 SceneManager.GetActiveScene().name == "Stage1_4"` で書いた。実行役（`ScenarioRunner`）は直していない |
| 中 🆕 | レシピ `landing_2_stage1_1`（scene-recipe） | 11-27 の kura_study「塔を見上げる演出」で、Stage1_1 の「着いたとき（塔の全景スチル…）」はシーンを直接直して部品「1枚絵を出す」（見上げる 9 秒）・「1枚絵を閉じる」に変わった。**レシピは前の作り（スチルの表示・非表示、待ち 1.5 秒）のまま**なので、流し直すと見上げる演出が消える。レシピを流す前に、レシピを今のシーンに合わせる（11-28 にマージして確認） |
| 中 🆕 | `Assets/Scenes/Stage1_2.unity` の DialogueManajer（シーンに直接組んだ会話の仕組み） | 11-29：話し方（心の声・カイロス）をプレハブ DialogueSystem には入れたが、Stage1_2 はシーンに直接あるので入っていない（シーンの保存が自動の確認で止められた）。Stage1_2 だけ心の声がにじまない。シーンを開いて DialogueManajer の「心の声の話し方」に `Speech_心の声`、「名前ごとの話し方」にカイロス → `Speech_カイロス` を入れて保存する |
| 中 🆕 | シナリオ `title_newgame_continue`（Stage1_0 の出現位置） | 2026-11-28、前の実行役でも新しい実行役でも 3 件不合格：はじめからで Stage1_0 に着いたノアが、船の上（出現位置 `Start_Boat` -115.58, 17.99）ではなく (-115.2, 12.4)、OP のあと・つづきからでは (-115.2, 21.6) にいる。シナリオが古い（上陸の作り直しで位置が変わった）のか、出現位置の不具合かは調べていない（関係のない不合格の決まり） |
| 低 | 🆕 `Player/PlayerFollower.cs`・`PlayerHistory.cs`・`CharaBase/CharacterSorting.cs`（成田さん。2026-11-14 に再生で再現） | **シグルがノアにぴったり重なって隠れることがある**（ユーザーが報告した「1-3 の戦闘でシグルが消える」は別の原因＝Stage_1_Boss を直接再生すると合流のフラグが OFF でシグルが最初からいない。仕様どおり。最初から遊ぶと起きない）。原因：シグルは「ノアの位置の記録の 10 件前」に付いていくが、記録はどんなに小さな動きでも1件増える。ノアが円い歩ける範囲の縁に押し当てて縁に沿ってずれる・音楽生物（Dynamic）に触れて押される間は、1 フレームに 0.001 マスほどの記録が積もり、シグルがノアに 0.001〜0.03 マスまで重なる。シグルの方が少しでも上にいると `CharacterSorting` が描く順番を 99（ノアの 100 の奥）にするので、完全に隠れる。四角い範囲の端では位置が変わらず記録が増えないので、ほかのシーンでは起きにくい。再現：Stage_1_Boss で戦闘を始め、右へ歩き続けて右下のティンパニの縁に押し当てる（間隔 0.033・順番 99）。**そもそも普通に歩いているときの間隔も 0.3〜0.55 マス**（10 フレーム分）で、どのシーンでもシグルの体の大部分はノアと重なっている |
| 低 | 🆕 テストシナリオの `expect no-error` は、再生を始めた**後**のエラーしか数えない（11-25 に気づいた・未修正） | `scenario.ps1` が再生を始めてからエラーの数の基準を取るため、シーンに着いた瞬間のエラー（11-25 の Test_Mapchip では MapBounds がなくて 5 件、エラーで一時停止して何も動かなかった）を見逃す。直接再生のシナリオでは `expect eval !UnityEditor.EditorApplication.isPaused` を足して補っている（`mapchip_test.txt`）。直すなら基準を再生の前に取る |
| 低 | 🆕 マップチップの絵の足りない所（11-25、素材の側） | `Umi.2` の砂の部分が `Suna.1` より明るく、波打ち際の上に色の境目が帯のように見える。波打ち際・壁の縁の角のチップがない（1 方向の絵を回して使っているので、角がつながらない）。候補の一覧は `Docs/マップチップの置き方.md` の 4 章 |
| 低 | 🆕 プレイヤーの初期化は MapBounds（マップの絵）を必ず要る（11-25） | `PlayerSceneContext` に MapBounds がないとエラー 5 件（Console の Error Pause がオンなら一時停止）。タイルだけのマップでも、マップと同じ大きさの見えない絵に MapBounds を付けて置く（Test_Mapchip の「マップの範囲（見えない絵）」）。`MapShot`（配置の撮影）も MapBounds で範囲を決める |
| 低 | 🆕 Stage1_0・Stage1_1 の `SavePoint`（-115.4, 10.6。丸い仮の絵）（11-20 上陸で気づいた） | Stage1_0 では海の中にあり、海の上の小舟の場面で小舟のそばに見える。Stage1_1 でも入口の近くにある。コピー元の残りか（触っていない。消すか動かすかはユーザーが決める） |
| 低 | 🆕 上陸の仮の物（11-20） | 砂漠の怪物の見た目は Stage1_2 の化け物と同じ仮（キャラのような絵）。手紙の紙・塔のスチル・Stage1_2 の入口の扉（書斎の扉A の絵を使い回し）は仮。音（音叉の震え＝キーーーン、振動（中）＝地響き短、（大）＝地響き長＋うなり声）は今ある素材の仮。Stage1_0 の歩ける範囲は仮の四角（マスク画像から作り直す）。小舟で岸へ進む間、ノアは歩くアニメになる（部品「物を動かす」でノアを動かすと歩くアニメ） |
| 低 | 🆕 Stage1_0 の海の当たり判定（`Grid/soto_yuka` の BoxCollider2D 3つ）をオフにした（11-20） | 小舟が海の上を進めるように。代わりに歩ける範囲（WalkArea）で海に入れない。消してはいないので、戻すならオンにする（ただし海の上の小舟の場面でノアが押し出される） |
| 中 | 🆕 Stage_1_Boss へつながる道がない（11-20） | 書斎の仕様で合流をボスの前へ移したため、Stage1_2 の正面の扉（合流が条件）は使われない。書斎 → T字通路（Stage1_4）まではつながったが、その左右の部屋・扉を開ける大なぞ・合流地点がまだない。ボスは直接再生（`timpani.txt`）でだけ確かめられる |
| 低 | 🆕 `ScenarioRunner` の `capture`（12-04） | Windows のユーザー名が日本語の PC で、シナリオの `capture` の画像が保存されなかった（原因は未確認。ゲーム画面が隠れていたせいの可能性もある）。`unity command capture game_view` で英数字だけの場所へなら撮れる。ゲーム画面が隠れていると字幕が水色の四角に写る |
| 低 | 🆕 S07 の床（12-04） | 大扉の手前の床に細い黒い線が見える（床チップ Yuka.1 の端の溝が、左右反転で 2 本並ぶため。不具合ではない） |
| 中 | 🆕 フォルダの名前 `Tiledmap_Stage` → `babel_Stage`（12-04、kura_study） | フォルダは `babel_Stage` になったが、`GameSession.TiledmapFolder`（`/Tiledmap_Stage/`）・レシピ `_tiledmap.cs`・`s05`・`s06`・`title_tiledmap` の書き出し先・`mapshot.ps1` の説明が古い名前のまま。**S01〜S09 からタイトルへ戻ると、専用の `Title_Tiledmap` ではなく元の `Title` へ戻る**、レシピを流すと古いフォルダにシーンができるおそれ。Build Settings の道は 12-04 のマージで直した（S01 が一覧から抜けていたのも足した） |
| 低 | 🆕 シナリオ `title_newgame_continue`（12-04） | Stage1_0 の開始位置が 11-20 に動いたのに、テストの座標が 11-19 のままなので 3 件不合格（動作の不具合ではない） |
| 低 | 🆕 `room-build/mapshot.ps1`（12-04） | `Assets/Scenes/` の直下しか探さないので、`Tiledmap_Stage/` のシーンは撮れない |
| 低 | 🆕 Stage1_2 の追跡で、化け物の足音（moveLoopSe）が鳴っているかの確認がよく不合格になっていた（11-20、未調査） | 追跡が始まった直後は鳴っておらず、待つと化け物が止まった状態（Paused）になっていた（捕まってやり直しになったのか、動いていないのかは未確認）。ユーザーの指示で調査は保留。シナリオ `stage1_2_rescue` は「足音が設定されているか」の確認に変えた（鳴るかは耳で） |
| 低 | 🆕 T字通路の仮の物（11-20） | シグル（NPC）の後ろ向きの絵がない（北向きも正面の絵）。左右の出口は一言だけ（部屋がない）。`Flag_TC_WestPipeOn`／`EastPipeOn` を立てる所がない。ランプ2つのときの扉・シグルの反応は未定義。歩ける範囲は仮の四角 |
| 低 | 🆕 非表示の物の GimmickState はセーブから読まれない（11-20 書斎で気づいた） | GimmickState の Awake は表示されたときに走るので、最初から非表示の物の状態を条件（GimmickCondition）に使うと、表示されるまで最初の値のまま。条件に使う状態は表示したままの物に置くか、フラグにする（書斎の T2 調律はフラグにした） |
| 低 | 🆕 MoveObjectEventAction の「ずらす量」の既定値が (0, 8) | 「目印へ動かす」でも足されるので、レシピ・Inspector で目印へ動かすときは 0 にする（書斎で上へ 8 マス飛んだ） |
| 低 | 🆕 Stage1_2 の F1_04〜F1_08b の会話・正面の扉 | 11-20 の流れの変更で使われなくなった（台本の見直し待ち。消すかはユーザーが決める） |
| 低 | 🆕 Stage_1_Boss の音楽生物（`Enemy_Base`、Dynamic・半径 0.49） | ノアが触れたまま止まると、少しずつ押し出される（上の不具合のきっかけの1つ）。動かない敵なら Kinematic にするか、プレイヤーとの押し合いをなくすとよい |
| 低 | 🆕 `Attack/Player/TimingGaugeAttackController.cs`・`UI/AttackArcGauge/TimingGaugeUI.cs`（成田さん） | タイミングゲージ攻撃の**成功・失敗の音を鳴らす欄がない**（素材 SE-09 success / fail はある）。今の Attack Se はゲージを出した瞬間に鳴る欄なので空のまま。判定のところ（パーフェクト・グッド・ミス）に SE の欄を足す必要がある |
| 低 | 🆕 音の素材（2026-11-14） | 音量の差：音楽生物の攻撃（SE-18）が他より約 10dB 大きい（SeData の音量で 0.34〜0.38 に下げた）。仕掛けのスイッチ（SE-22_switch、RMS -36dB）・床スイッチ・箱を押す・守りの始まり（-28dB）がかなり小さい（音量 1 でも小さいので、素材側で上げてほしい）。追跡の曲 BGM-04 は 5 分（注文は 1 分前後のループ）。BGM-09 は mp3（ループするならつなぎ目に隙間が出やすい） |
| 中 | `Bgm/Effects/BgmProgress.cs` | 進行度（static）が `SubsystemRegistration` でリセットされない（ドメインリロード無効のエディタで前回の値が残る）。セーブもされず、はじめから・つづきからでも戻らない（11-29：調律で曲を変えるときは、プロファイルの「何で変えるか」を「色の戻り具合」にすれば避けられる。進行度そのものは直していない） |
| 中 | `StageDarkness/StageDarkness.cs` FindTarget | 明かりの追従先を `FindWithTag("Player")` の最初の1人で決めるため、キャラ切り替えで操作キャラに付いていかないことがある |
| 中 | **古い作りの敵**の移動（`Behavior/Enemy/Behavior Graph.asset` の SetPositionToTarget、`Prefab/Enemies/Enemy.prefab`） | 「6秒撃つ → 3秒かけてプレイヤーの位置へ移動」の繰り返し。移動は transform を直接動かし、Rigidbody2D は Static なので**壁をすり抜け、プレイヤーと重なる**。会話・イベント中も移動は続く（撃つのは止まるようにした）。同じ動きの新しい敵（サンプル「撃つ」）はできたが、**Stage1_2 のスポナーはまだ古い Enemy.prefab**（置き換えはシーンの変更が要るので未実施） |
| 低 | 🆕 敵の攻撃のノックバック | 攻撃が当たってもプレイヤーは押し戻されない（プレイヤーの移動が MovePosition で毎フレーム位置を決めるため、速度を足しても消える）。必要ならプレイヤー側に「押し戻される」処理を足す |
| 低 | `AttackData` の「弾を撃つ」 | 速さ・ダメージ・すり抜けるキャラ・弾消しで消せるかは攻撃ごとに変えられるようになった（段階3）。**弾の見た目**はシーンの EnemyBulletPool の弾のプレハブのまま（攻撃ごとに変えるには、プールを分けるなどが必要）。「当たる相手：敵」も弾には効かない（敵の弾は Enemies を通り抜ける） |
| 低 | 🆕 装甲の部位（`EnemyPart`） | 装甲の当たり判定が本体の当たり判定を覆っていないと、弾がはみ出た本体に当たって装甲を通らずに効く（範囲攻撃は部位を先に当てるので大丈夫）。手順書に「覆う大きさにする」と書いた |
| 低 | 置いた爆弾（`PlacedBomb`） | 「触れたら爆発」はシグル（操作していない側）が触れても爆発する。ついてくるシグルが踏んで、すぐ爆発することがある（確認中に起きた） |
| 低 | 敵のスポナー（`Spawner/Enemy/EnemySpawner.cs`） | 1つのスポナーで同時に出せるのは1体だけ。Stage1_1 のスポナーは非アクティブ（敵が出ない）。（スポナーなしでも敵は動くようになった） |
| 低 | 🆕 `Enemy/Enemy.cs` の体当たり | プレイヤーに無敵時間がないため、体当たりのダメージは敵ごとの間隔（既定 1 秒）だけで決まる。敵が多いと連続で受ける。プレイヤー側の無敵時間を足すかは未定 |

| 低 | 🆕 Physics 2D の衝突設定 | Bullet と Bullet の衝突が無効になっているので、弾どうしはぶつからない（`BulletBase` などのコメント「弾どうしは今まで通り当たる」と食い違う） |
| 低 | **古い作りの敵**を倒したとき（`Enemy/EnemyDead.cs`） | 消えるだけで、イベント・フラグ・ドロップ・セーブにつなげられない（新しい作りの敵は段階6で対応済み） |
| 低 | 🆕 落ちたアイテム（`Enemy/Defeat/DroppedItem.cs`） | セーブしないので、拾わずにシーンを出ると消える（手順書に「大事な物はすぐ持ち物に入れる／イベントで渡す」と書いた） |
| 低 | 🆕 「仲間を呼ぶ」・ウェーブで新しく出した敵（`Enemy.Spawn`） | 階層のパスが毎回同じでないため、倒したことのセーブ・グループのメンバーには使えない（ウェーブの「新しく出す敵」はセーブしない） |
| 低 | 🆕 `Prefab/Enemies/Enemy.prefab` | 見た目が仮（シグルの画像 `Sigle-front_0`）。SpriteAnimator がないので死亡アニメ（Dead）は流れない。`Behavior Graph.asset` の EnemyShot ノードに、コードから消えた `shootInterval` の値が残っている（害はない） |
| 低 | `CheckPoint/CheckPoint.cs` | どのシーンにも置かれていない（自動セーブ用。手動セーブはセーブポイント）。イベントの区切りのオートセーブは部品「オートセーブ」で置ける |
| 中 | 🆕 ゲームオーバーのリトライ（11-13） | リトライは「シーンに着いた位置」から始まるが、進み具合はメモリに残る。入口に戻れなくなるイベント（Stage1_2 のガレキなど）のあとで倒れると、入口側から始まって進めなくなるおそれがある（Stage1_2 は今は倒れる場面がないので起きない）。そうした場面を作るときは、リトライの位置もオートセーブの位置にするなどの対応が要る |
| 低 | 🆕 キーの案内（`InteractPromptView`） | 調べる範囲が小さい物は、範囲の端に触れたときだけ出る（Stage1_2 のランタンは円の半径 1、ノアの体の当たり判定が届く所でだけ出る）。範囲を広げるかはシーンごとに調整 |
| 低 | Stage1_1 / Stage1_2 の `SavePoint` | 位置と見た目は仮（入口の右・青い丸）。Stage1_1 は入口がマップ下端にあり、再開位置を下にずらすとマップ外になるので左にずらしている |
| 低 | `UI/GameMenu/GameMenu.cs` | ゲームオーバー画面・タイトルでは開かない（プレイヤーがいるシーンだけ）。ゲームパッド操作は未対応（キーボード・マウスのみ） |
| 低 | `Scenes/Stage1.unity`、`Stage2.unity`、`SampleScene.unity` | Build Settings から外した古いシーン（ファイルは残っている）。Stage1 / Stage2 は開くと「Creating missing Rigidbody2D / PlayerMovement」が出る。不要なら削除してよい |
| 低 | `Title/TitleMenu.cs` | 再開場所のない旧セーブ（引き継いだスロット1）は「場所不明」と表示され、つづきからは最初のステージ（First Scene）から始まる |
| 低 | `Health` を使うクラス（`NoahDead`、`EnemyDead`） | Awake で Health がなければ Log だけ出し、OnEnable で NullReferenceException |
| 低 | `Spawner/Player/PlayerPartySpawner.cs` Awake | 参照が足りなくてもエラーを出すだけで、Start に進んで NullReferenceException |
| 低 | `Behavior/Enemy/EnemyShotAction.cs` | `EnemyShooter` がないと Log のあと OnUpdate で NullReferenceException |
| 低 | `Spawner/Player/PlayerPartySpawner.cs` の `Sigle Spawn Point`（既定の出現位置） | 使われていない（Sigle は既定ではノアと同じ位置に出る）。Stage1_2 では Noah の既定位置から 5.8 離れた場所が入っている。出現位置ごとの Sigle の位置は `PlayerSpawnPoint` で設定できる |
| 低 | `Player/PlayerInput.cs` Update | プレイヤー生成前（最初の数フレーム）に「CurrentPlayerがnullです」を毎フレーム LogError |
| 低 | `Prefab/Players/Player_Sigle.prefab` の SigleShooter | Shot Se が空（射撃の音が鳴らない。撃ったときのエフェクトは仮で Fx_Sample_Muzzle）。音が決まったら入れる |
| 低 | `CharaBase/CharacterSorting.cs` | `SetPlayer` が Start より後に呼ばれると `spriteRenderer` が null のまま |
| 低 | `Player/PlayerFollower.cs`、`PlayerHistory.cs` | 追従の距離が「フレーム数」なので、fps が変わると距離が変わる。`RemoveAt(0)` を毎フレーム（1000件のリスト） |
| 低 | `Player/PlayerFollower.cs` | Rigidbody2D を使っているのに transform.position を直接書き換えている（物理と位置がずれることがある。PlayerMapLimit は 11-13 に物理の位置も合わせるようにした） |
| 低 | `StateMachine/StateMachine.cs` Update | 状態が変わったフレームしか `Current.Update` を呼ばない（括弧の位置の誤り）。今は未使用 |
| 低 | `Data/NoahData.cs` / `NoahInventory.GetKey(null)` | `hasKey` はセーブされない。ItemData なしで鍵を拾うと、シーン遷移後に鍵が消える |
| 低 | 🆕 `Gimmick/Note/NoteData.cs:41` | 警告 CS0414「`memo` は代入されているが使われていない」（2026-11-12 の再コンパイルで確認。メモ欄として Inspector 用なら `#pragma warning disable 0414` か、どこかで読む） |
| 低 | 🆕 毎フレームの小さな確保（11-13 の計測で確認。ティンパニ戦で合計 約 1.3〜1.7KB/フレーム、ほぼ全フレーム） | 多い順に `GetComponent` が null を返す所（エディタだけで確保される `GetComponentNullErrorMessage`。`TryGetComponent` にすると消える）、`Enemy.LateUpdate`、`InteractPromptView.LateUpdate`、`PlayerMapLimit.LateUpdate`、`BattleArea.Update`、`EnemyBrain` のコルーチン。60fps は保てていて（処理 約 2ms）今は困っていないが、GC の引っかかりの元になる。直すかは計測しながら（性能の段階4） |
| 低 | 🆕 `Fps/Fps.cs`、`ObjectBase/ObjectBase.cs`、`CharaBase/CharaBase.cs`（鈴木さん） | 中身のない `Update()`・`Start()` が残っている。ObjectBase・CharaBase は基底クラスなので、自分で Update を持たない子（CharacterSorting・NoahInventory・NoahDead など）でも毎フレーム空の Update が呼ばれる（perf-review の US01。1 回は小さいがキャラの数だけ増える） |
| 低 | 🆕 `Images/UI/UI_TitleImage.PNG`、`Images/Player/playermotion_idle(192).png` の .meta | 機種別の設定に最大サイズ 4096／8192 がある（既定は 2048。perf-review の AS01）。PC で効いているかを確かめて、要らなければ下げる |
| 低 | 🆕 ドメインリロードの点検（Project Auditor の UDR、11-13） | ゲームのコードも解析できるようになって、static をリセットしていない疑いは 40 件（UDR0005 の 12 件を外したあと。主なもの：`Camera/CameraShake`・`Enemy/Battle/BattleArea` など（UDR0002 11 件）、`Bgm/Effects/BgmProgress`（既知）・`Bgm/BgmManager`・`Party/PartyHintView`・`Scene/SceneFader` など（UDR0001 9 件）、`Flag/FlagSwitch.cs:56` の static なイベントの登録の解除がない（UDR0004）、`Save/GameSession`・`UI/GameMenu` に RuntimeInitializeOnLoadMethod が複数（UDR0005。このプロジェクトの書き方なので auditor-ignore.md で外した））。私（uh）の `InteractPrompt`・`PartyHintView` も入っている。機械の判定なので、OnDestroy で null に戻している物などは誤検出。1 件ずつ確かめる（一覧は `PerfLog/auditor_issues.tsv` の reload） |
| 低 | 🆕 Project Auditor のルールのパッケージ 1.0.3 | ドメインリロードの点検（UDR）がふだんのコンパイルにも入り、コンソールに警告が約 60 件出る（エディタのコードの分も含む）。新しい版（2.0.0 以降）はふだんのコンパイルから外したが、Unity 6.5 のエディタの Project Auditor 本体と合わずコンパイルエラーになる（6.6 以降向け） |
| 低 | 🆕 `ProjectSettings/Physics2DSettings.asset` | 2D の衝突の組み合わせ（Layer Collision Matrix）がほぼ全部オンのまま（perf-review の PH10）。当たる必要のないレイヤーの組を切ると判定が軽くなる。今は 60fps に余裕があるので急がない |

### 提出前に整理したいもの
| 場所 | 内容 |
|---|---|
| `Behavior/Enemy/AbcdefuckAction.cs` | **クラス名とノードの文言に不適切な語が含まれている**（卒業制作として提出・公開する前に削除推奨。どのグラフでも未使用） |
| `Behavior/Enemy/SampleAction.cs` | 練習用ノード（未使用。ブラックボードの値を書き換えて戻さない） |
| `Intaract/Intaractable.cs:58` | Debug.Log「調べられるまする」（誤字、範囲に入るたびに出る） |
| 不要な using | `PlayerFollower` の `using Unity.AppUI.Redux` は 11-13 にコメントアウト済み（エディタだけのパッケージで、ビルドのコンパイルが失敗していた。成田さんに確認のうえ行ごと消してよい）、`PlayerInput` / `NoahDead`（Unity.VisualScripting）、`AbcdefuckAction`（RuleTile） |
| 使われていないクラス | `StateMachine/*`、`ComponentBase`、`FocusPlayer`、`SpriteAnimation`（Animator 版）、`kari/player/*`、`BgmProgressDebug`、`SePlayer`（シーン・プレハブに未配置） |
| `Player_Noah/NoahBulletDeleteAreaController.cs` | ヘッダーの説明が「ノアのアニメーションクラス」になっている |
| `Attack/AreaAttack.cs` | 命中のたびに Debug.Log。Health がない相手（壁など）に当たるたびにも Log |
| `Bullet/BulletDeleteArea.cs` | `deleteRadius` は Gizmo の表示にしか使っておらず、実際の範囲は Collider の大きさ |
| `Debug.Log` 全般 | 本番ビルド向けに整理が必要（エディタ拡張を除いて約40か所。LogWarning / LogError は別） |
| `Assets/_Recovery/0.unity` | 復旧シーンの残り |
| Visual Scripting | 再生を始めるたびに「90 node options failed to load」（Regenerate Nodes）が出る（11-08 の段階1の確認で再現）。使っていなければ害はない |

### シーンの設定
| 場所 | 内容 |
|---|---|
| Stage1_0 / Stage1_1 / Stage1_2 / Stage_1_Boss / SampleScene の `MapEntity/OB_TRbox`（と、使っていない `Event`〔EventZone が空〕） | 宝箱の Id が空（シーンチェックでエラー。ほかの宝箱と開いた記録が混ざる） |
| 🆕 シグルのアニメ（`Data/Animation/Sample/Anim_Sample_Sigle`） | 待機（Idle）しかなく、歩くと絵が止まったまま滑る。ノアも歩き・待機とも仮の絵（res_kari）。素材の一覧は `Docs/素材チェックリスト.xlsx` |
| 🆕 音の欄で残っている物（2026-11-14 に素材を入れたあと） | ノアのタイミングゲージの成功・失敗（欄がない）、宝箱（古い仕組み）、敵の部位が壊れた・スポナー・やり直す位置の音、Stage1_1 の BGM（砂漠、BGM_Stage1 のまま）。二層の曲（BGM-07〜09）は入れただけ。一覧は `Docs/素材チェックリスト.xlsx` |
| 🆕 Stage_1_Boss の `Event`（Stage1_1 のコピーの残り） | EventZone の中身が空・Is Trigger の Collider2D がない（シーンチェックでエラー。何も起きないので害はない。不要なら消してよい） |
| 同じ3シーンの `Event`（ルート） | 中身が空の EventZone / EventSequence。Is Trigger の Collider2D もない（シーンチェックでエラー・注意が出るが、動作上の害はない。不要なら消す） |
| 🆕 Stage1_1 の `Event/DialogueEventZone` | 入ると古い会話（非表示の `OB_Text` の Dialogue）を出す EventZone が、マップの右側（-106.8, 17.3）に残っている。OP とは別。要らなければ消す |
| 🆕 Stage_1_Boss の音楽生物・弾・アイテム | 絵は仮（紫の丸い生き物・調律後の水色の絵・丸い弾・ハート・青い菱形）。音は空欄。左の出口の先（台本 F1_13 の階段・二層）のシーンはまだない |
| 🆕 Stage_1_Boss（ティンパニ部屋。作りかけ） | Stage1_1 のコピーが元なので、使わない物（`soto_*`・`OB_*`・`Event`・古い `EnemySpawner` など）が非表示で残っている。`SavePoint` は部屋の外にあったので非表示にした。`Grid/room_timpani_yuka_0`（床だけの絵）が `soto_yuka`（部屋全体の絵）の下に少しずれて重なっている。左の出入口は歩ける範囲の外 |
| 🆕 Stage1_2 の追跡の敵（`Stage1_2_イベント/塔の化け物`） | 見た目が仮（敵の共通プレハブの絵＝シグルに似た絵）。敵の画像ができたら `EnemyData_Stage1_2_Chaser` の Sprite / Animation に入れる。ランタンも仮の丸（`見た目（仮）`） |
| 🆕 シグルのアニメのデータ（`Anim_Sample_Sigle`） | 「Walk」の動きがないので、歩いても立ち姿のまま動く（ついてくるとき・Stage1_2 の助けの場面で歩いてくるとき）。ノアのデータには Walk がある |
| 🆕 Stage1_2 のガレキ・シグルの攻撃 | 仮の絵（四角を並べたガレキ、プレイヤーの弾の絵）。絵ができたら差し替える |
| 🆕 Stage1_2 で非表示にした物 | アイテムのサンプル一式（`ItemInteractionSample`）・`Itm_Key`・`OB_TRbox`・古い `EnemySpawner`・`Event/DialogueEventZone` は話の邪魔なので非表示（消してはいない）。壁の明かり `Light`〜`Light (2)` は最初非表示でランタンを拾うと点く。StageDarkness の値（0.813・半径 2 → 0.97・半径 1）とカメラの背景色（灰 → 黒）も変えた |
| Stage1_2 | 会話 UI がシーンの Canvas に直接組まれている（他のシーンは DialogueSystem.prefab）。揃えるなら置き換え |
| 🆕 序章（`Prologue_Shore` → `Prologue_Dark` → 広間 `Stage1_Hall`。12-04） | Title の「はじめから」はまだ Stage1_0 へ行く（序章はどこからも入れない。つなぎ替えは構成案が決まってから）。広間の南以外の出口は先のシーンがないので閉じている。絵（塔・舟・墓・目・模様・手紙）はコードで描いた仮、BGM なし |
| Stage1_1 / Stage1_2 の `OtherSystem/SceneChange`、SceneGameOver の SceneChange | 遷移先が空（シーンチェックで「参考」）。死亡時・リトライでコードから `ChangeScene` を呼ぶためのもので、問題なし |

### 設計上の注意（不具合ではない）
- 🆕（11-26）色調（ポストプロセス）はマップのカメラ全体にかかるので、世界の中に出している物（調べる案内「[E] 調べる」・敵の攻撃の予告・相棒の目印など）の色も変わる。会話・メニュー・HUD（Overlay の Canvas）は変わらない。外したい物が出たら、別のカメラに分けるか Overlay の UI に移す。
- 🆕（11-26）試し用のシーン `Test_Presentation` は Stage1_0 のコピーなので、シーンチェックに Stage1_0 から来た指摘（`OB_TRbox` の Id が空・使っていない `Event`）が出る（害はない）。Build Settings にないので、シナリオの `reload` は使えない。
- ItemPickup / ItemInteraction / KeyItem は、ID が空だと階層パスでセーブする → 名前や親を変えると記録がリセットされる。
- `EventZone` の「1回だけ」はセーブされない（シーンに戻ると再発動）。
- 最後のセーブ以降に手に入れたものは、タイトルに戻る・終了すると失われる（セーブはシーンに着いたとき・チェックポイント）。
- 倒れたときは、その時点までの進行を確定してからゲームオーバーへ移る（倒れても拾ったものは残る）。
- 出口のそばの出現位置へワープすると、そのまま遷移する。
- **ノアとシグルの体どうしは当たらない**（すり抜ける。`PlayerSwitchManager.IgnorePartnerCollision` が `Physics2D.IgnoreCollision` を ApplyFollow のたびにかけ直す。2026-11-12）。プレイヤーは物理の速さを使わない（`PlayerMovement.FixedUpdate` が毎回 0 にしてから `MovePosition`。操作できなくなったら向きも消す）。プレイヤーに速さで動きを付ける処理（ノックバックなど）を作るときは、ここを変える必要がある。
- シグルの体の当たり判定は、プレハブ（Player_Sigle.prefab）では無効。ついてきている間だけプレハブのまま、操作中・待機中・別行動のときは `PlayerSwitchManager.ApplyBodyCollision` が有効にする（謎解き段階3）。プレハブの設定を変えるときはここも見る。

---

## 5. 解決済み（参考。2026-11-12 に CLAUDE.md から移した）
- （2026-11-14）エディタの品質レベルが Very Low（テクスチャ半分）で、ビルド（Ultra）と条件が違った → 品質レベルを「軽い」（元の Very Low）と「標準」（元の Ultra。全解像度・垂直同期オン）の2つにし、エディタ・すべての機種の既定を「標準」に。ほかの4つは消した。perf.ps1 の基準の値を測り直した。
- （2026-11-14）足音が鳴らない（FootstepSe が Stage1_2 の動かない `Player` にしか付いていなかった）→ ノア・シグルのプレハブに FootstepSe（`Se_Walk_sabaku`／ついてくるとき `Se_Walk_sabaku_follow`＝音量 0.5）、動かない `Player` は消した。素材が9秒の録音だったので「歩いている間ループ」の鳴らし方を足した。
- （2026-11-14）BGM が読み込み時に全部展開されてメモリを使っていた（`BGM_Stage1.mp3` 約 42MB・`PMH_Atmos_HospitalHall_01.wav` 約 16MB。ファイルの大きさ 47MB は WAV の元の形式で、メモリの量ではない）→ 2つとも Streaming・品質 70%。再生中のメモリは 1 曲 約 0.2MB。フェードの切り替え・続きから再生も確かめた。
- （2026-11-13）ついてくる相棒の絵が震える（シグルが先頭のとき目立つ）→ ①マップの端：動く前に範囲内に収める（`CharacterMovement.LimitNextPosition` → `PlayerMapLimit.ClampToMap`）、LateUpdate の順番を `DefaultExecutionOrder` で固定（相棒が写す履歴が「外」と「戻した位置」を交互に記録していた）。②シグルのプレハブの Interpolate をオン（物理 50 回/秒・描画 60 回/秒で 6 フレームに 1 回止まっていた）。
- （2026-11-12）離れているときに切り替えると前のキャラが歩き続ける → `PlayerMovement.SetControlEnabled(false)` で向きと速さを消す。
- （2026-11-12）2人が押し合い、押された方が滑り続ける・一緒でシグルを操作するとついてくるノアとぶつかって押し出される → 2人の体はすり抜ける（`PlayerSwitchManager.IgnorePartnerCollision`）、プレイヤーは毎回速さを 0 に（`PlayerMovement.FixedUpdate`）。
- `Save.Read()` 未呼び出し → 起動時に読み込み（AutoSave）。
- `EnemySpawner` のシーン遷移時の MissingReferenceException → ObjectSpawner で防止。
- Stage1_1 / SampleScene に DialogueManager がない → DialogueSystem.prefab を配置。
- デバッグの無敵がシーン遷移で切れる → `Health.PlayerInvincible`。
- Space キーの重複（範囲攻撃とゲージ判定）→ 判定待ちの間は通常攻撃を出さない（`TimingGaugeUI.IsJudging`）。
- タイミングゲージが最初の1回目に出ない／会話・イベント中も進む → 修正。
- `AreaAttack` の倍率の切り捨て → 四捨五入（最低1）。
- 弾がトリガー範囲や味方に当たって消える → 通り抜ける。
- `BulletPoolBase` が上限超えの弾の GameObject を消さない／`PlayerBulletPool` が弾にプールを渡しておらず弾が増え続ける → 修正。
- 出現位置の Sigle 用の位置が効かない → 効くように（そこから歩いて付いてくる）。
- 「続きから」がない・セーブが1つ・再開位置を記録しない → タイトル画面とスロット3つ（再開位置・プレイ時間・保存日時つき）。
- 会話フォントの文字が四角になる → `Resources/UI/FontFallback.asset` の「ふだんの文字のデータ」「元のフォント」が入っているか（12-04 から文字のデータは静的・ない文字は予備で描く）。
- シグルが撃てない（SigleShooter なし・OnShot 未接続・Target Camera が空）→ プレハブに SigleShooter、`PlayerInput.Update` で左クリックを直接読む、カメラが空ならメインカメラ。
- シグルに Health がない（ダメージなし・BGM の HP 条件が効かない）→ **2人で体力を共有**（`Health.ShareWith`）。謎解き段階0で「一緒＝シグルの体力を共有、離れる＝別々」に変更。
- シグル操作中も Space / R でノアの攻撃が出る → 操作中のキャラだけが攻撃する（謎解き段階0）。
- `Stage1` / `Stage2` / `SampleScene` が Build Settings に入っていた → 外した。ゲームオーバー画面のリトライ先・SceneChange の SampleScene 参照も修正。
