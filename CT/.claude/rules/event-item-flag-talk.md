---
paths:
  - "Assets/Script/Event/**"
  - "Assets/Script/Item/**"
  - "Assets/Script/Flag/**"
  - "Assets/Script/Common/**"
  - "Assets/Script/Key/**"
  - "Assets/Script/Treasure/**"
  - "Assets/Resources/Items/**"
  - "Assets/Data/Flags/**"
---

# イベント・アイテム・フラグ・会話・プランナー用ツール（これらを触るとき）

手順書：`Docs/イベントの順番と待ち時間.md`、`Docs/アイテム連動イベントの作り方.md`、`Docs/フラグの使い方.md`、`Docs/プランナー用ツールの使い方.md`。

## イベント（`Assets/Script/Event/`）
- `EventSequence`：`Play Mode` = **順番に実行（初期値）**／すべて同時に実行。`Lock Player` で実行中はプレイヤーの入力を止める（`EventSequence.IsBusy`）。Actions が空なら同じオブジェクトの EventAction を上から順に使う。実行中の再生要求は無視。
- `EventAction`：`Execute` / `Run`（コルーチン。待つ部品がオーバーライド）/ `OnExit` / `Restore`（セーブからの復元。見た目だけ）。**12-03（作業台 段階 5・ユーザーの許可）**：`StartWithPrevious`（前と同時に始める。HideInInspector）。`EventSequence` は「前と同時」が続く部品を組にして同時に流し、全部終わってから次へ・`PlayFrom`（途中から）・`LastStarts`／`LastDurations`（時間の帯が使う）。何も設定しなければ前と同じ動き。成田さんの土台なので、さらに変えるときは方針を見せてから。
- 部品：Dialogue / Se / SetActive / SpriteChange / Anim（終わるまで待てる）/ Effect / Bgm系 / ItemGive / ItemTake / SetFlag / Wait、ほか各機能のイベントの部品（敵・仕掛け・2人・カメラ・一言）。
- 注意：順番に実行中に、自分（か親）を非表示にすると途中で止まる（シーンチェックで検出）。
- **Inspector（`EventSequenceEditor`、11-13）**：「流れ」＝部品を番号・日本語名・一言要約で並べる（▶ で部品の設定をその場で編集、↑↓・×、「＋ 部品を追加」は分類メニュー）。再生中は「今すぐ実行」「止める」・実行中の部品を緑に（`EventSequence.CurrentAction`）。名前・分類・要約は **`EventActionCatalog`**（エディタ）。**新しい EventAction を作ったら `EventActionCatalog` の表に1行足す**（なければクラス名・「その他」で出る）。要約は Label の付いた項目の値を3つまで（会話・待つ・効果音は専用）。`EventSequence.GetActions()` は public にした。
- **会話の部品は DialogueData を直接持てる**（`DialogueEventAction.dialogueData`「会話データ」。DialogueManager があるシーンだけ。空なら前の作り方＝`dialogue` の Dialogue）。新しく作るイベントは直接入れる（子の「会話」オブジェクトは要らない）。今あるイベントは前の形のまま動く。
- デバッグウィンドウの「イベント（その場で試す）」：シーンの EventSequence を名前で絞り込んで実行・止める。
- `ScreenFadeEventAction`（画面の暗転）：`ScreenCurtain`（シーンごとの Canvas、並び順 90 = 会話 100 より奥・HUD より手前）。`SceneFader`（全 UI より手前）とは別。
- 演出の部品（11-13）：`ShakeEventAction`（画面を揺らす。`Camera/CameraShake` が描画の間だけカメラをずらす＝FocusCamera とぶつからない・UI は揺れない）、`FaceDirectionEventAction`（キャラの向き。SpriteAnimator.SetDirection。止まっている間はそのまま）、`MoveObjectEventAction`（ずらした位置から／へ・目的の物へ〔動いていても追う。目的はノア／シグルも選べる＋ずらし＝その横に止まる〕。動かすもの＝物／ノア／シグル〔再生中に探す。待機・別行動のときに使う。一緒だとついてくる動きに戻される〕。Restore で最後の位置〔ノア・シグルは戻さない〕。「歩く動きをしない（乗り物に乗る）」＝小舟など）、`DarknessEventAction`（StageDarkness の暗さと視界の半径を同時に。Restore で最後の値。SetDarkness・SetRadius は続けて呼ぶと前の変化を止めるので自前で補間）。
- **シネマ演出**（11-25 kura_study）：`Camera/CinemaMode`（上下の帯・ズーム・字幕）＋部品「シネマ演出（上下の帯）」`CinemaEventAction`（始める／終える）・「字幕」`SubtitleEventAction`（DialogueData か文、キーで送る／秒数）。帯は 4:3 のマップの範囲の上下（並び順 97）。**全部の会話も DialogueManager の「シネマ演出で出す」（初期値オン）で帯と字幕になる**（`rules/dialogue.md`）。字幕のキー待ちは `CinemaMode.IsBusy`（InputBlock）。「始める」には「終える」を対に（シーンチェック `CheckCinema`）。会話の枠（DialogueEventAction）は下の帯に重なるので、シネマ中のセリフは字幕で。
- **声を合わせる**（12-04 kura_study）：`Se/Chorus`＋部品 `ChorusEventAction`（歌い出す／そろえる／やめる）。字幕の形に「こもった」（`SubtitleEventAction.Style.Muffled`）。
- **演出の部品**（11-26）：色調を変える・戻す、光を変える・戻す、天候を変える、回想に入る・戻る、1枚絵を出す・閉じる（`Assets/Script/Presentation/Events/`。窓口 `PresentationDirector`、`Restore` は使わずセーブのキーで戻す）。くわしくは `rules/presentation.md`。`InputBlock` に `StillView.IsBusy`（1枚絵のキー待ち）。
- **シーンごとのイベント**（Stage1_1 の OP・Stage1_2 の一層の序盤と出口・テストの注意）は `.claude/rules/scenes.md`。シーンにまとめて置くのは `scene-recipe` スキルのレシピで。
- **部品「オートセーブ」**（`Save/AutoSaveEventAction`、11-13）：オートセーブ枠に進み具合と再開位置（今の操作キャラの位置／指定した場所）を書く。**入口に戻れなくなるなど通り道が変わるイベントの最後に必ず置く**（置かないとロードで「シーンに着いた位置」から始まる）。置いた所：Stage1_2 の助けの場面の最後（`PartyModeEventAction` の次）・Stage1_1 `OP_はじめ` の最後・Stage_1_Boss `全部調律できたとき（会話）` の最後。レシピ `autosave_points` で足した（`stage1_2_events` で作り直すと消えるので、そのあとに実行し直す）。
- **場面 `SceneMoment`**（12-02、作業台 段階 3。新しく作るイベントはこれ）：きっかけ（着いた／範囲に入る／調べる／条件を満たした瞬間）＋条件＋一度だけ＋同じ物の EventSequence＋**終わってから**立てるフラグ＋オートセーブ。`Intaractable` を継ぐ（Update を作らない・条件は LateUpdate）。一度だけの記録は `Moment/<シーン>/<ID か階層>`（セーブのキー）。終わった場面は Start で `EventSequence.Restore`。ひな形 `SceneMomentTemplates`、点検 `MomentChecks`（SceneChecker の最後）。（12-04）「着いた時点で満たしていれば流す」`runIfMetOnArrive`（条件を満たしたときの場面で、着いた時点でもう満たしていたら流す＝別の部屋で直して戻ってきた・ロードで追跡からやり直す）。流す前にほかの流れ（`EventSequence.IsBusy`）が終わるまで待つ。一度だけでない「着いたとき」の場面は、着くたびに流れる（序章の「聞こえ方」）。今あるイベント（SceneStartEvent・ItemInteraction）はそのまま動く。
- `SceneStartEvent`：シーン開始時に GameCondition（Awake で1回だけ判定）を満たせば、1フレーム待って（プレイヤーの生成後）EventSequence を実行。「最初から暗転しておく」は Awake で幕を真っ暗に。
- `EventZone` の「1回だけ」はセーブされない（提案⑦で未着手）。

## アイテム連動（`Assets/Script/Item/`）
- `ItemData`（**`Assets/Resources/Items/` に置く必要あり**）、`InventoryManager`（シングルトン、シーンをまたぐ）、`ItemPickup`。
- `ItemInteraction`：きっかけ（調べる / エリアに入る）× ルール（アイテム条件 + フラグ条件、消費、完了）→ EventSequence。Otherwise / After Completed。
- `ItemPossessionSwitch`：所持状況で表示切り替え。
- 古い `Treasure`・`KeyItem`・`NoahData.hasKey` は ItemInteraction に寄せる予定（提案⑦、未着手）。

## フラグ（`Assets/Script/Flag/`）
- `GameFlag`（ScriptableObject、ID・メモ・セーブするか）、`GameFlags`（static。セーブする→`Flag/<id>`、しない→メモリ。`CaptureTemporary` / `RestoreTemporary`）。
- `FlagCondition`、`SetFlagEventAction`、`FlagSwitch`。`BgmFlags` は「セーブしないフラグ」に統合（同じ ID なら同じフラグ）。
- エディタ：Hierarchy 右クリック > フラグ、Tools > フラグ > フラグ一覧（再生中に切り替え可）。

## 会話
- `.claude/rules/dialogue.md`（仕組み）と `dialogue-csv` スキル（セリフを足す・直す）。

## プランナー用ツール（`Assets/Script/Common/`）
- `[SceneName]` / `[SpawnPointId(nameof(sceneField))]`：string をドロップダウンに。`SceneLookup` が Build Settings と閉じたシーンのファイルから出現位置 ID を読む（プレハブ内のものは読めない）。
- `SceneChecker` / `SceneCheckWindow`（Tools > シーンチェック）：設定ミスの一覧（11-13：歩ける範囲・ティンパニの確認を追加。**歩ける範囲は全部の WalkArea を合わせて判定する**〔11-25 に直した：出現位置・ペグ。形がない WalkArea は1つずつエラー〕。11-14 F2：`CheckSignals`・`CheckAutoSave`〔PartyWarp／PartyMode の部品があって AutoSave／SceneChange がない EventSequence → 参考〕・`CheckStartPositions`〔出現位置・BattleArea のやり直す位置が壁＝トリガーでない動かない Collider2D〔WalkArea の形・Bullet・Enemies を除く。`Physics2D.SyncTransforms` してから `OverlapPointAll`〕・やり直す位置が WalkArea の外〕・`CheckSpawnTriggers`〔11-20：出現位置〔と直接再生の位置〕にノアが立ったとき、足元の当たり判定〔Player_Noah の CircleCollider2D〕が出口〔SceneChange〕・EventZone・「エリアに入ったとき」の ItemInteraction の範囲に重なる → 着いた瞬間に動く。Stage1_4 の不具合から〕・`CheckPrompts`〔ItemInteraction の案内の文が空・`InteractPromptView.labels` にも IInteractPrompt にもない調べる物〕、プロジェクト：`CheckSignalAssets`・`CheckDialogueAssets`〔`DialogueMaxChars` 40・`DialogueMaxLines` 10・話し手が空。dialogue-csv の -Lint と同じ目安〕）。確かめ方：新しいシーンを重ねて開き（保存しない）、わざと間違えた物を置いて `CheckScene`。**チェックを増やすときは `SceneChecker.CheckScene` / `CheckProject` に足す。**
- `FlowMap`（11-20、Tools > 手順書 > 仕掛けの流れ図を作り直す）：全シーンの「条件 → 結果」を `Docs/仕掛けの流れ/` に図と表で書き、どこからも ON にならないフラグ・詰みの候補・一度に変わる物が多い所を出す。**新しい条件・結果の部品（フラグや持ち物を読む／立てる欄）を作ったら、FlowMap の `ReadAction`（流れの部品）か `DirectFlag`（部品が直接持つフラグ。名前に joined・condition・require があれば読むだけ）で拾えるか確かめる**。受け口のフラグは `_例外.tsv`。
- `MapShot`（11-20、Tools > シーンチェック > 配置を撮影する）：マップ全体に範囲を重ねた PNG。種類の色は `Kind`（出口・入ると・調べる・戦闘・壁）。
- `QuickReferenceBuilder`（11-14 F3、Tools > 手順書 > 早見表を作り直す）：`Docs/早見表（自動）.md` をコードから作る。メニュー（`TypeCache` の MenuItem・CreateAssetMenu。プロジェクトのアセンブリだけ・validate は除く）、イベントの部品（`EventActionCatalog` の分類・名前）、コンポーネント（[Label] の項目がある MonoBehaviour、`Assets/Script/` のフォルダごと）、データ（CreateAssetMenu）、標準の合図。説明はソースの `/// <summary>` の1行目と、その下の行（「・」か文の終わりで区切る）、項目は Label と Tooltip（中の Serializable の型は1段だけ字下げ）。
- `DebugWindow`（Tools > デバッグ）：アイテム増減、フラグ、ワープ（`PlayerSwitchManager.Warp`）、シーン移動、回復、無敵（`Health.PlayerInvincible`）、再生開始時の状態（`DebugStartState`、EditorPrefs）、セーブ操作、敵、仕掛け、ティンパニ（TimpaniRoom があるときだけ）。
- `GameCondition`：フラグ・アイテム・操作キャラ・パーティーの体力・範囲・仕掛けの状態・2人の状態。`IsMet` / `AllMet` / `AnyMet`。
