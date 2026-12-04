---
paths:
  - "Assets/Script/Map/**"
  - "Assets/Images/Mapchip/**"
  - "Assets/Script/Gimmick/WalkArea*.cs"
  - "Assets/Script/Camera/**"
  - "Assets/Script/Enemy/Navigation/**"
  - "Assets/Script/Party/PartyRoute.cs"
---

# マップの範囲・部屋づくり（提案 D）

ユーザーと合意した設計（2026-11-13）。**1段階ずつ報告とコミットメッセージ**。

## 決めたこと（ユーザーの選択）
- 歩ける範囲の描き方：**別のマスク画像に白く塗る**（マップの絵と同じ大きさ。白＝歩ける、透明・黒＝歩けない。内側の輪郭は穴）。
- Stage1_1・Stage1_2 のカメラ：**マップの絵（MapBounds）に合わせる**（絵の外が映る問題を直す）。

## 段階
1. **範囲の一本化（完了）**：`Map/MapArea`（窓口）。
   - 歩ける範囲＝`WalkArea`（あれば。シーンに何個でも＝全部を合わせる）→ `MapBounds`（マップの絵）→ Tilemap（`PlayerSceneContext.PlayerLimitTilemap`）。
   - 映す範囲＝`MapBounds` → Tilemap（`CameraArea` がある所はそちらが先）。
   - 使う所：プレイヤー（`PlayerMapLimit`：MapBounds＋`WalkArea.Clamp`。変えていない）、カメラ（`FocusCamera`：Tilemap の前に `MapArea.TryGetViewRect`）、敵の移動（`Enemy.ClampToMap`＝`MapArea.Clamp`、**Paused の間は収めない**＝イベントで上から降らせる・画面外から入れるため）、敵と相棒の道（`NavMesh2D`：床の四角＝`MapArea.TryGetWalkRect`、WalkArea があれば床を 0.2 マスの升目で形どおりに・`WalkArea.Signature` が変わると作り直す）、相棒のまっすぐの道（`PartyRoute.IsClear`：0.25 マスごとに WalkArea の中か）。
   - `WalkArea`：多角形の全部の輪郭で偶奇判定（内側＝穴）、子に `WalkAreaExclude`（歩けない形）。`Clamp` は外・歩けない形の中から一番近い歩ける所へ（ふちの点を 0.01 内側へ押す）。
   - 影響：Stage1_1・Stage1_2 は WalkArea がないので、敵の移動と道の範囲が「Tilemap（とても広い）」→「マップの絵」に変わった（絵の外へ出ない）。カメラも絵の中で止まる。
2. **マスク画像から作る道具（完了）**：WalkArea の Inspector（`Gimmick/Editor/WalkAreaEditor`）。
   - 欄：マスク画像・合わせるマップの絵（空ならシーンの MapBounds の絵）・線の細かさ（0.1）・白とみなす明るさ（白さ×不透明さ 0.5）。
   - 「マスク画像から作る」（`WalkAreaMask.Build`）：マスクを「線の細かさの半分」くらいの升目で読み（RenderTexture に描いて読むので取り込み設定は関係ない）→ マーチングスクエアで輪郭（斜めの2点は別々の角）→ ダグラス・ポイカーで間引き → 小さすぎる輪郭は捨てる → 子「マスクから作った範囲」の PolygonCollider2D（輪郭ごとに path。内側は穴）。押し直すと作り直す（Undo できる）。
   - 「今の形をマスク画像に書き出す」（`WalkAreaMask.Export`）：表示されている子の形を白黒の PNG（横 最大 2048）に。マスク画像が空なら書き出した物を入れる。
   - 形を足すボタン（円・四角・歩けない円・歩けない四角。シーンビューの中心に作る）。
   - 確かめ：ティンパニ部屋で書き出し → 読み込みの往復が元の形と 99.7% 一致（ふち沿いの間引きの差だけ。点 53 個、26ms）。マスクに黒い円を塗ると穴になる。**シーン（Stage_1_Boss）は今の円・六角形のまま**（作り直していない）。
   - イベントで開け閉めする通路は、マスクとは別の子にする（書き出しも表示されている子だけ）。
3. **部屋の型と点検（完了）**：
   - `Map/Room`（部屋の名前・ID・種類 `RoomKind`・部屋の絵〔空なら MapBounds の絵〕・メモ。動きはなし＝目印と点検）。
   - `Map/Editor/RoomMenu`：Hierarchy 右クリック > 部屋 > 普通の部屋／戦闘の部屋／謎解きの部屋。**部屋の絵（SpriteRenderer）を選んでから作るとその絵に合わせる**（なければシーンビューの真ん中に 16×12）。`RoomMenu.Build(kind, image, id)` はレシピからも使える。
     - 共通：Room・歩ける範囲（WalkArea。合わせる絵＝部屋の絵、仮の四角＝絵の 8 割。マスクから作り直す）・カメラの範囲（絵と同じ大きさ）・出現位置（`<ID>_Entrance`、絵の下のほう）・着いたとき（SceneStartEvent＋流れ〔待つ 0.3〕。**非表示**＝使うなら表示）。
     - 戦闘：戦闘エリア（絵の 6 割の四角。入ったら始まる・敵を全部倒すと勝ち・負け方なし・1回だけ `<ID>_Battle`・目的「敵を全部倒せ」）・やり直す位置（出現位置と同じ）・始まったとき／勝ったとき（待つ 0.5 → オートセーブ）／負けたとき。敵は「敵 > 敵を置く」で足して戦闘エリアの Enemies に入れる。
     - 謎解き：スイッチ2つ（`GimmickMenu.BuildSwitch`）→ 答え合わせ（`BuildPuzzle`、正解したとき＝待つ 0.3）→ 扉（`BuildDoor`、条件＝答え合わせの状態。開いたときの最後にオートセーブ）。
   - `Map/Editor/RoomChecks`（Inspector とシーンチェックで共通）：部屋の ID・歩ける範囲がある・範囲が部屋の絵の中・出現位置が範囲の中・カメラの範囲がある／画面（4:3）より小さい／歩ける範囲を覆っている・調べる物と出口（トリガーの範囲の 5×5 の点）が範囲から届く（**非表示の通路の先なら案内**）・戦闘エリアのやり直す位置・勝ったときの最後のオートセーブ・着いたときのイベントが空。
   - `Map/Editor/RoomEditor`：点検の一覧（✓ ℹ ⚠ ✖、「選ぶ」ボタン）・「カメラの範囲を部屋の絵に合わせる」・「歩ける範囲を選ぶ」。
   - シーンチェック `CheckRooms`：部屋の点検（出現位置の指摘は「歩ける範囲」の点検と重なるので出さない）と、部屋の外のカメラの範囲が画面より小さい。
   - 確かめ：新しいシーンで3種類を作って点検がすべて OK、出現位置を外へずらすとエラー、ティンパニ部屋のルートに Room を付けると案内2つ（左の出口＝非表示の通路の先、戦闘の勝ったときにオートセーブなし＝クリアは TimpaniRoom のイベント側にある）。**Stage_1_Boss には Room を付けていない**（付けるなら保存が要る）。
   - 注意：再生中に部屋を作っても WalkArea は形を読まない（Awake が子より先）。部屋はエディタで作る。
4. **ゲーム中の表示・届くかの確認・スキル・手順書（完了）**：
   - `Map/MapDebugView`：ゲーム画面に線（緑＝歩ける範囲・赤＝歩けない形・水色＝マップの範囲）。LineRenderer（URP 2D の Unlit のスプライトのシェーダー、並び順 400）。`WalkArea.Signature` かマップの範囲が変わると描き直す。`MapDebugView.Show`。形は `WalkArea.CollectOutlines`。
   - `Map/MapReach`：今いる場所から、調べる物（トリガーの範囲がある Intaractable）・出口（SceneChange）・出現位置へ、NavMesh2D（小さい体）で行けるか。対象の範囲のそばの床（`SamplePosition`、範囲の大きさ＋0.6）→ `IsReachable`。行けない理由（そばに床がない／今いる所が床でない／道がつながっていない）。`Check` / `Report`。
   - デバッグウィンドウ「マップの範囲（歩ける範囲・届くか）」：歩ける範囲を表示・敵と相棒の道を表示・歩ける範囲の決め方・「届くかの確認」（行けない物が上、選ぶ・ワープ）。
   - `event.ps1 -Reach` / `-ShowArea -Value 1`。
   - スキル `room-build`（部屋の型 → マスク → 中身 → 点検 → 再生で表示・届く・ロード）。
   - 確かめ：ティンパニ部屋で線が円と中央の形に重なる。届くか 11/12（左の出口だけ NG＝閉じた通路の先）→ 通路を表示すると 12/12（敵の道も作り直された）。
**D は全段階完了**。

## マップの見た目（`Map/Look/`、2026-11-25。ユーザーが選んだ提案 A・B・C・E）
- **A 明かり**：URP 2D の Light 2D（レンダラーは Renderer2D なので使える）。`LightFlicker`（明るさ・大きさをノイズでゆらす）。`MapLookMenu.CreateLight`（点・影あり・内側の半径 12%・falloff 0.6・影の濃さ 0.75）。壁の影は `MapLookMenu.BuildShadowCasters(Tilemap)`（横に続くマスを 1 つの四角に）・`AddCircle`（立っている物）。
  - Shadow Caster 2D の形：絵も当たり判定もない物に `AddComponent` すると Awake で 1×1 の四角（ShapeEditor）になる → 付けたあとで大きさを変える。円などは SerializedObject で `m_ShapePath` と `m_ShapePathHash`（前と違う値にすると作り直される）。形の元を選ぶ欄（`m_ShadowCastingSource`）は internal。
  - **エディタの一時カメラ（cam.Render）では点の明かりが写らなかった**（Global Light は写る）。明かりの見え方は再生して `capture` で撮る。一時カメラは try/finally で必ず消す（残るとゲームビューを覆う。`unity-check` の SKILL.md）。
- **奥行きのある物** `DepthProp`（＋`Editor/DepthPropEditor`。11-25 ユーザーの指示「丸い物に細かい判定は挙動がおかしくなるもと」「後ろに隠れる部分と当たり判定の関係を簡単に」）：物を足元の親（**Sorting Group**・並び順は子の絵から＝100）でくるむ。親の位置＝**前後の境目**（足元の当たり判定の上の端から `sortMargin` 0.25 下）。当たり判定＝子の絵を合わせた範囲の幅 `widthRatio` 0.7 × 下から `heightRatio` 0.5（`MapLookMenu.AddFootprintRect` で物のある WalkArea の子に BoxCollider2D＋WalkAreaExclude、`footprint` に覚える）。Hierarchy 右クリック > マップの見た目 > 奥行きのある物にする（複数選ぶと 1 つにまとめる。右クリックは選んだ数だけ呼ばれるので delayCall で 1 回に）。Inspector「当たり判定と境目を作り直す」。ギズモ：赤＝当たり判定・青＝境目・黄＝親の位置がずれている。シーンチェック `CheckDepthProps`（境目が近すぎる・位置のずれ・当たり判定がない／合っていない）。子の DropShadow2D の隠れた影は範囲に入れない。明かりをさえぎる形（AddCircle）は 8 角形。
  - **前後の決め方（11-25 に分かった）**：2D レンダラー `Assets/Settings/Renderer2D.asset` の Transparency Sort Mode が **Default** だった（プロジェクト設定の Custom Axis より 2D レンダラーが優先。カメラの transparencySortMode を変えても効かなかった）→ 同じ並び順の物どうしは前後が決まらず、その場で入れ替わっていた。**Custom Axis（0, 1, 0）に変えた**（ユーザーの判断）。変える前後で全ステージを撮って比べ、地図の絵の見え方は変わらなかった（配置図の道具の枠線の重なり順だけ）。ステージで並び順 100 はノアだけ（シグル 99・敵 90）。
  - 前回の「当たり判定の上の端＝前後の境目」は、キャラがちょうど境目に立って引き分けになり、向き（絵の切り替え）で入れ替わった → 境目を 0.25 下げた。
- **B 影を付ける** `DropShadow2D`：隠れた子（HideAndDontSave）に影の SpriteRenderer を作る（シーンに保存しない・OnDisable で消す）。並び順は既定 4（床の影）。
- **C 隅の影** `AutoShade`＋`AutoShadeEditor.Rebuild`：床のマスごとに、上が壁＝薄い、上と横（左右・同じマスに縁）＝濃い。マスはワールド座標経由で合わせる（Grid が違っても合う）。影の層は「床の上の砂」より下（砂に埋もれた床に影が出ないように）。
- **E 場所の色味** `AreaTone`：範囲は OnEnable で BoxCollider2D から Rect に（再生中は当たり判定を切る）。（11-26 から）演出の窓口 `PresentationDirector` が操作中のキャラの位置で優先度の大きい範囲を選び、光の「範囲」の層に入れる（`AreaToneDriver` は消した。`rules/presentation.md`）。最初の Global Light の値が「元」。`StageDarkness` があるシーンでも働く（暗さはこの上に掛かる）。
- **地面の色むら** `GroundTint`・**流れる雲の影** `CloudShadow`（11-27、`Docs/マップの見た目の向上プラン.md` 段階 3）：どちらも Tiled の SpriteRenderer（Sprite-Lit-Default・強さ＝色の不透明さ）。絵は `MapOverlayMaker` が作る（256px・くり返しの周期をもつ値のノイズ。色むら PPU 16＝16 マス、雲 PPU 8＝32 マス＝`CloudShadow.period`）。雲は絵を「範囲＋くり返しの幅×2」の大きさで並べ、LateUpdate で動かして幅で回す（すき間が出ない）。重さ（11-27、Test_Mapchip）：あり 処理 p50 2.71ms・ドローコール 150／なし 2.66ms・147。
  - 色むらの明るい側は不透明さ 0.3 倍（11-27 段階 4：0.7 だと暗い部屋で白いもやに見えた）。
- **光だまり・窓の光**（11-27 段階 4）：`MapLightSpriteMaker`。Light 2D の `LightType.Sprite`＋`lightCookieSprite`、影なし。試し配置マップ：部屋 B の見せ場に光だまり（Scale 4・0.9）、部屋 A に窓の光（Scale 1.6・0.7・青白）、たいまつは見せ場のそば 1.3 以外を 0.7〜0.8 に。重さ：部屋 B で p50 2.80ms。
- **床をはう霧・光の中のちり**（11-27 段階 5）：`GroundFog`・`MapAirMaker`。試し配置マップ：遺跡に霧 5 枚、部屋 B の見せ場と部屋 A の窓にちり。重さ：部屋 B で p50 2.60ms・ドローコール 121。風で揺れる（頂点シェーダー）・海の動きは、揺らす絵・動くタイルの素材がそろってから（段階 6）。
  - 雲の絵の格子は 5（雲 1 つ 5〜7 マス）：はじめ 3 にしたら画面より大きく、画面全体が少し暗いだけに見えた。
- 見本：Test_Mapchip の「浜辺と遺跡」（たいまつ 4・水面のきらめき 3・夕方の浜辺 0.85・遺跡の中 0.42〔優先度 1〕・隅の影 94 マス・壁の影 9）。シナリオ `mapchip_beach` で色味の切り替えを確かめている。

## マップの土台（設計図。`Map/Plan/`、2026-11-29。`Docs/マップの見せ方と配置の道具のプラン.md` 段階 2）
- **意味を塗ると見た目は自動**：`MapPlan`（Grid のルートに付く）・`PlanTile`（`PlanKind`。セーブはしないが番号でアセットに残るので末尾に足す）・`WallStyle`。作る処理は `MapPlanBuilder`（エディタ）。
- 決まり（前に `mapchip_beach` に手で書いていた物を一般化）：
  - 部屋＝部屋の床・扉・崩れ。奥＝面 N 段（`WallStyle.faceRows`）＋縁、左右＝床と面の段に縁、手前＝縁＋面 N 段＋その下に薄い影。扉・崩れは開く。崩れの両隣は 1 段低い壁＋縁（`useCrumbleTiles` で Kabe.3）。縁は左右を先に A、下は空いていれば A・左右があれば B（角の L 字）。部屋どうし（廊下）が接する辺は壁を作らない。
  - 外の地面・海が何もない所と接する辺は `edgeRims` の向きだけ縁（マスの上）。道は何もない側の**外のマス**に縁（幅を狭くしない）。つなぎは、道が続いている向きの反対（ほかの範囲へ開く辺）には縁を付けず、歩ける範囲を `exitOverlap` はみ出させる。
  - 歩ける範囲：陸のマスを四角にまとめて「歩ける」、壁・縁・海・かけらを「歩けない」四角（`WalkAreaExclude`）。横の海の帯は、上の段の隣が陸なら波打ち際の帯の高さまで伸ばす（段差の角）。
- **確かめ（11-29）**：`mapchip_beach` を設計図から作り直し、前のタイルと 1 マスずつ比べて同じ（通り道の床の下の砂 4 マスだけ多い）・歩ける範囲を 0.05 マスごとに比べて違いは段差の角などの 0.1 マス以下の帯だけ・シナリオ `mapchip_beach` 34 件合格・基準画像の違い 0.1%。一時シーンで、塗る → 次の更新で見た目が付く・まとめて作り直す・Grid を (200,0) にずらしても同じ。
- 塗ったときの自動は全体を作り直す（数千マスまでは一瞬）。Undo・Redo のあとも作り直す。再生中は動かない。
- `MapPlanMenu.Create(name, pos, undo, makeWalkArea)`：レシピで部屋の型の歩ける範囲を使うときは `makeWalkArea=false` にして `walkArea` を入れる（空の WalkArea を残さない）。

- **つながるタイル** `ConnectTile`（11-29 段階 3、`Map/Plan/`）：上下左右の隣（自分か「つながる相手」）で絵を選ぶ。曲がりは「上と右」1 枚を反転で 4 向き（`Matrix4x4.Scale(±1, ±1)`）、縦は横を **-90 度**回す（口の位置が Haikan.3 の上の口〔x24〜38〕と合う向き。+90 だと 2px ずれる）。T 字は多い向きのまっすぐ。端は右の端・左の端（空なら右の端を反転）。`RefreshTile` で上下左右も置き直すので、**隣に置く物（バルブ）もつながるタイルにする**（普通の Tile だと置いても隣の管が置き直されない）。アセットはレシピ `mapchip_connect_tiles`（配管（つながる）・バルブ左右・手すり（つながる）、パレット -8 段）。
- **塔の中**（11-29 段階 4）：`MapPlan.placeKind = Tower`。手前の壁の面の下が何も塗っていないマスなら、`BuildDrops` が「下へ続く外壁（自動）」（ルートの子。横に続くマスを 1 本の Tiled の SpriteRenderer、`dropRows` 段・下ほど暗く薄く `DropAlpha`、並び順 -40、Lit）。面の下の影は塗ってあるマスにだけ（宙に落とさない＝外の浜辺でも結果は同じ）。`WallStyle.tint` を壁の面・縁の層の Tilemap の色に（石は白＝変わらない）。壁の素材 `壁の素材_塔の中`（面 3 段・(0.78,0.77,0.86)）。小さい部屋のカメラは `FocusCamera` が前から範囲の真ん中に止める（コードは変えていない）。見本 `mapchip_tower`（Test_Mapchip の北 x30〜64・y31〜48。**MapBounds を 66×50 に広げる**＝mapchip_test を流し直したら mapchip_tower も）。
- **段階 5〜9 の部品（11-29、`Docs/マップの見せ方と配置の道具のプラン.md`）**：
  - `Map/Look/ColorRestoreTarget`（色が戻る物）：Awake で子の SpriteRenderer（DontSave の隠れた影は除く）と Tilemap の色を覚え、霜の色をかけた色から戻す。条件は 0.2 秒ごと（`GameCondition.AllMet`）か `PresentationDirector.RestoreAmount`。Start で今の状態に即座に合わせる（ロード）。戻りきったら `startWhenRestored` を表示。
  - `Map/Look/PipeFlow`（管を伝う光）：Start で Tilemap の ConnectTile のマスを「始まりの場所」に一番近いマスから幅優先で距離を数え、マスごとに光の SpriteRenderer（再生中に作る。`Mat_Weather_Unlit`・Tilemap の並び順＋1）。LateUpdate で波（最大 8・配列で確保なし）の先からの距離で明るさ。`PipeFlowEventAction`「管に光を走らせる」。
  - `Map/Look/ForegroundDecor`（手前の飾り・並び順 150）：置いた位置からカメラの移動×ずれの強さだけ逆へ。操作中のキャラが絵の範囲（左右 0.6・上下 1.2 広げる）に入ると薄く。**`Bounds.Expand` は大きさを足す（半分ずつ広がる）**ので 2 倍で渡す。
  - `Map/Look/SteamVent`（蒸気）：ParticleSystem を間隔ごとに `Emit`。乱数は位置から（`GetInstanceID` は 6000.5 で使えない）。作るのは `PropPlacer.CreateSteam`（粒の絵＝床をはう霧の絵、Lit、並び順 101）。
  - `Map/Look/SkyTintLight`（窓の光を空に合わせる）：`PresentationDirector.SkyHorizonColor`（`SkyView.HorizonColor`）へ寄せる。
  - `Map/Props/`：`PropPreset`（小物のプリセット。`Assets/Data/Map/小物/`）・`PlacedProp`（置いた印）・`RoomTheme`（`Assets/Data/Map/テーマ/`）・`RoomThemeArea`（「テーマをかける」で子「テーマ（自動）」に AreaTone・SkyArea・霧・ちり。空欄＋シーンのままなら SkyArea を作らない。環境音は SeManager）。エディタ：`PropPlacer`（`Place`・`SaveStamp`・`PlaceStamp`・`CreateSteam`・メニュー）、`PropPaletteOverlay`（シーンビューの Overlay「小物の置き場」と `duringSceneGui` のクリック・Shift＋ドラッグ）、`RoomThemeAreaEditor.Apply`、`MapLookChecks`（`SceneChecker.CheckScene` の最後から呼ぶ・`GrayShot`）。
  - **`DepthPropEditor.Rebuild` の足元の当たり判定の名前に位置を入れた**（11-29。同じ名前の物が 2 つ以上あると、名前で探して前の物の当たり判定を消していた＝本棚 4 つのうち 3 つに当たり判定がなかった）。
  - 見本：Test_Mapchip の北「塔の中」（レシピ `mapchip_tower`。MapBounds 66×56・機関室 x44〜58・y35〜42／書斎 x30〜40・y37〜44／記憶の部屋 x50〜56・y48〜51、浜辺の部屋 B の奥の扉 x53〜54 から北へ）。シナリオ `mapchip_tower`（18 件）。重さ：機関室（色が戻ったあと）処理 p50 2.41ms・ドローコール 115、浜辺の外 2.52ms・56（`PerfLog` の `mapchip_tower_machine`・`mapchip_beach_outside`）。
  - シナリオで道筋つきの `GameObject.Find("a/b/c")` は**非表示の物も見つける**（途中から Transform.Find になる）。表示を確かめるなら `.activeSelf`。
- 波打ち際は設計図（MapPlan）が付けるので、つながるタイルにはしていない。床・砂の柄違いを混ぜるのは、柄違いの絵が届いてから。

## マップ演出（カメラ・動く物・光のできごと。11-29、`Docs/マップ演出のプラン.md`・手順書 `Docs/マップ演出の作り方.md`）
- **カメラワーク** `Camera/CameraWork`（`CameraWork.Get()` がマップのカメラに付ける）：FocusCamera の LateUpdate のあと（`DefaultExecutionOrder(1000)`）に位置と orthographicSize を上書き。**FocusCamera は変えていない**（成田さんのコード）。戻すときは FocusCamera が毎フレーム書く位置へ寄せる。寄る・引く間は Pixel Perfect Camera を止める（Test_Mapchip は PPC がオンで、止めないと大きさが変わらなかった）。**PPC は止めるとカメラの写す範囲（`cam.rect`）を画面全体に戻す**ので、止める前の範囲を覚えて書き戻す（12-04：広間で 4:3 の枠が消えて画面が横に広がり、カメラの止まる端が変わって、戻し終わりに 3 マスほどカクッと跳んでいた）。カメラの動きを確かめるときは、毎フレームの位置・大きさ・`cam.aspect` を記録して跳びを探す（テスト用の記録の部品を `Assets/__ClaudeTest/` に置く。シナリオの片付けで消えるので毎回置き直す）。
- **1 枚絵の「シネマの帯を出したまま」（StillShow の `holdCinemaBars`）とカメラワークを同じイベントで使わない**：CinemaMode も orthographicSize を戻すのでぶつかり、帯が引っ込むまで（数秒）`CinemaMode.IsBusy` で調べられなくなった（11-29、E2 の弁が E で動かなかった原因）。マップ演出の型と演出の館の 1 枚絵はオフ。
- セーブのキー：`LightRig/<シーン>/<ID>`（状態の名前）・`Mover/<シーン>/<ID>`・`Break/<シーン>/<ID>`・`FadeAway/<シーン>/<ID>`（セーブするときだけ）。どれも Start でセーブ（＋条件）から形を決める＝ロードしても動いた・壊れた・灯したまま。部品の Restore は使わない。
- 歩ける範囲を変えるのは **WalkAreaExclude（歩ける範囲の子）の表示・非表示**（動く物の「終わったら非表示」、壊れる物の「壊れる前」）。WalkArea は Awake で形を読むが、表示の切り替えは効く。
- 壊れる物は**自分を「壊れる前」に入れない**（破片のコルーチンが止まる。シーンチェックがエラー）。親に付ける。
- 光のセットの部屋の色味：`AreaTone.SetTone` → `PresentationDirector.RefreshAreaTone`（今その範囲の中なら範囲の層を作り直す）。
- 見本：Test_Mapchip の「演出の館」（レシピ `mapchip_staging`。書斎の西の壁 x26〜29・y40〜41 から回廊 x23〜25・y38〜140、W1/E1 y56〜64、W2/E2 y74〜86、W3/E3 y108〜124、W4/E4 y133〜140。MapBounds 66×146。**塔の中の設計図に塗り足す**ので mapchip_tower のあとに流す）。シナリオ `mapchip_staging`（43 件）。
- シナリオの注意：1 枚絵は出た次のフレームからキーを数える → `close still` を使う（11-29 に足した命令）。
- `WalkArea.ActiveShapes()` はリストを使い回す（11-29。演出の館で形が約 190 になり、毎フレーム約 4KB の確保になっていた → 1.2KB/フレーム〔残りは試し用の OnGUI〕）。受け取ったリストを使い終わる前に別の WalkArea の関数を呼ばない。
- **音と奥行き（11-29、`Docs/音と字幕と奥行きのプラン.md` 段階 4・5）**：`Map/Look/FarScenery`「遠くの景色」（Awake で置いた位置を anchor に、LateUpdate で `(カメラ − 基準の場所)×遠さ` だけずらす・1/64 にそろえる。基準の場所が空なら anchor。子の絵の色に「白→かすみの色」×(1−暗さ) を**掛ける**＝明るくはできないので暗い背景の前で沈んだシルエットにする。**子の絵は Sprite-Unlit-Default**〔Lit だと暗い部屋で真っ黒〕。並び順は「下へ続く外壁」-40 より前・床より後ろ＝-35。11-29 に、置いた位置を基準にすると、プレイヤーが吹き抜けの手前にいる間は床の下へずれて見えなかった → 基準の場所を足し、狭い吹き抜けでは遠さ 0.25）・`Map/Look/Vista`「見晴らし」（Is Trigger に操作中のキャラが入ると 1 度だけ EventSequence。セーブ `Vista/<シーン>/<ID>`。手前の通路の四角は点検で幅を見る目印）。型「見晴らし」`MapStagingMenu.CreateVista`。点検（`MapStagingChecks`）：見せるイベントが空・当たり判定が Trigger でない・通路の幅が 3 マス超・1 つの Room に 2 つ以上・遠くの景色に絵がない。いない人の跡の小物（`trace_props_assets`：仮の絵をコードで描く `Assets/Images/Mapchip/仮/kari_*`・プリセット 4 つ）と組み物 `いない人の跡（ひとそろい）`。見本：Test_Mapchip の北（レシピ `mapchip_sound_depth`。**mapchip_staging のあと**。設計図の y≧141 を消してから塗る・MapBounds 66×176。回廊の続き y141〜172、R1 x28〜46・y146〜154、R2 x28〜40・y160〜167、R3 x2〜14・y148〜170〔吹き抜け x4〜12・y154〜168。下の 3 段は奥の壁の面・上は下へ続く外壁なので、見える空きは y157〜164 くらい＝吹き抜けは 10 マス以上ないと中がほとんど見えない〕＋狭い通路 x15〜22・y150〜151。SceneBgm に条件つきのルール「調律の部屋（見本）」＝範囲の中だけ調律のエフェクト）。シナリオ `sound_depth`。
- レシピ `mapchip_staging` は自分の使う所（x≦29 かつ y≧38、または y≧52）の設計図のマスを消してから塗る＝単独で何度でも流せる。

## マップチップのシーンの型と小さな揺れ（12-01）
- `Map/Plan/Editor/MapchipSceneBuilder`（Tools > マップ > マップチップのシーンを作る（塔の中）・`Create(path, id, 名前, w, h)`／`BuildAndSave(result)`）。部屋の型の WalkArea を設計図の `walkArea` に渡す（仮の四角は消す）。出現位置は `<ID>_Entrance`。同じ名前のシーンがあれば中身だけ作り直す（設計図の Grid は残す）。
- `Map/Look/PulseFx`（自動。水面の輪＝実行中に作る 64px の輪を横長に広げる・物の震え＝localPosition を戻す。確保なし〔輪は使い回し〕）・`VisibleSound`「音の見える揺れ」・`VibrateEventAction`「揺れで知らせる」。`ColorRestoreTarget` のきっかけに「演出の数値」（`Source.Value`＝番号 2）。`Gimmick/CollectSlotsView`「集める物の枠」（Screen Space Overlay・並び順 20・カメラの pixelRect の下の真ん中）。`Event/Actions/CharacterVisibleEventAction`「キャラを隠す・見せる」。

## 立ち止まると浮かぶ模様（12-04 序章・N8）
- `Map/Look/StillnessPattern`：範囲（BoxCollider2D は Awake で Rect にして切る）の中で操作中のキャラが止まる（1 フレームの動き 0.004 未満・`InputBlock.IsBlocked` でない）と、止まった所の足元に子の模様を置き、浮かぶまでの秒数のあと濃くなる。歩くとすぐ薄れる。初めて濃くなりきったらフラグ（寄り道）。模様の絵は Unlit で（暗い場所でも見える）。見本：`Prologue_Shore`（浜全体・`kari_pro_pattern`）。

## シーンの作業台（12-02〜、`Docs/プランナーがシーンを作る道具のプラン.md`・手順書 `Docs/シーンの作業台の使い方.md`）
- **段階 1（完了）**：`SceneWorkbenchWindow`（Tools > シーンの作業台）・`PlanRoom`（設計図の子「部屋の形」）・`ExitLink`（出口の印）・`FlagQuickTools`（フラグの「＋」）。
- **段階 2（完了）**：「塗る」タブ（`SceneWorkbenchWindow.Paint.cs`）・`MapLookRules`（見た目の決まり）・意味「水」「穴」（`PlanKind` 9・10）・`DecorBrush`／`DecorScatter`（飾りの筆と撒く）。アセットはレシピ `workbench_2_assets`。
- **段階 3（完了）**：「場面」タブ（`SceneWorkbenchWindow.Moment.cs`）・場面 `SceneMoment`・ひな形 `SceneMomentTemplates`・点検 `MomentChecks`（仕組みは `rules/event-item-flag-talk.md`）。プランの E7「外れたら戻す」は、**GimmickReaction は「一度満たしたらずっと」がオフなら前から戻していた**ので作らず、「同じ物を 2 つの GimmickReaction が切り替える」の点検にした。
- **段階 4（完了）**：「台本」タブ（`SceneWorkbenchWindow.Script.cs`）・`ScriptStage`（台本 ⇄ 場面）・部品「会話を選ぶ」`TalkPickEventAction`（仕組みは `rules/dialogue.md`・code-map）。
- **段階 5（完了）**：流れの改良（`EventSequence`・`EventAction` に「前と同時」・途中から・長さの記録。成田さんのコード）・時間の帯（`EventTimeBand`）・「試す」タブ（`SceneWorkbenchWindow.Trial.cs`：試しの状態 `TrialState`・速さ・直した値を残す `PlayKeep`）。
- **段階 6（完了）**：「演出」タブ（`SceneWorkbenchWindow.Stage.cs`）：部屋にテーマ（`ApplyThemeToRoom`）・光を置く（`PlaceLight`）・編集中に見る（`EditPreview`。`rules/presentation.md`）・演出の型（`StagingPreset`）と強さ（`ScaleStrength`）。
- **段階 7（シーン作成以外は完了。12-04）**：「地図」タブ（`TowerMap`）・「試す」の確かめの下書き（`ScenarioDraft`。下書きは `Tests/Scenarios/_drafts/`）・「素材」タブ（`KariMaker`・`AssetRequest`・`KariScan`）。**見本 S07 はまだ**（ユーザーの指示「シーン作成以外すすめて」。シーン構成案を考え直しているため）。
- **作業台の確かめで作るテスト用のシーンは `Assets/__WorkbenchTest/` に**（`Assets/__ClaudeTest/` はテストシナリオの片付けで消える）。Build Settings から外して `SaveAssets()`、`Flag_WB_*` のフラグも消す。
  - 水・穴は `MapPlanBuilder.Read` で**まわりの意味を引き継ぐ**（部屋の中に塗っても壁ができない）。見た目は水＝「水（自動）」の層（並び順 2）、穴＝床なし＋上の縁の下に壁の面。歩ける範囲は穴だけ除く。
  - 部屋の形の `Repaint` は、手で塗った意味（水・穴など）を上書きしない（空・扉・部屋の床のマスだけ塗る）。
  - `WalkArea.Contains`・`SceneFootstep.At` はエディタ（再生していない）では古い形・空のことがある → 確かめは歩ける範囲の子の四角を見るか、再生して。
  - 撒く量の目安：12×9 の部屋に散らかり 0.15 で 15 前後。0.35 だとシーンチェックの「1 画面に小物が多い」（24）を超えた。
- 部屋の形は**自分が塗ったマス（`Painted`）だけ**を消して塗り直す（手で塗ったマスは残す）。扉は空いているマスだけ（隣の部屋の床の上には塗らない）。
- 辺を引っぱるとくっついた部屋を連鎖でずらす（`MoveAttached`）。真ん中の取っ手で動かすときはずらさない（離すため）。
- `Rebuild` はマップの範囲（MapBounds の絵の大きさ）と Room の「カメラの範囲」を、塗ったマス全体＋左右 2・上 壁の段＋2・下 下へ続く外壁＋壁の段＋1 に合わせる。
- 出口の中身は前と同じ（ItemInteraction のエリアに入ったとき → SceneChangeEventAction）。**SceneChange（成田さん）は変えていない**。戻ってきたときの出現位置の ID は `<シーン>_<出口 ID>`、位置は扉の内側 2 マス（南の扉は 2.4、横の扉は +0.2 上）。
- `LinkBothWays` は向こうのシーンを重ねて開いて保存する（作業台はユーザーに確かめてから）。テストで使うときは `Assets/__ClaudeTest/` に作り、Build Settings から外して `AssetDatabase.SaveAssets()` まで（しないと EditorBuildSettings.asset に残る）。
- GameFlag の欄の描き方（`GameFlagQuickDrawer`）の中で `EditorGUI.PropertyField` を呼ぶと自分がまた呼ばれる → `ObjectField` で描く。

## 部屋と廊下の大きさ（12-01 ユーザーの指示「部屋や廊下が大きすぎる傾向があるので気を付けて」）
- 画面に映るのは約 **14×11 マス**（縦 10.8 マス・4:3）。**ふつうの部屋は画面に収まる大きさ（10〜12×7〜9 マス）**を基本にし、それより大きくするのは「広さそのもの」が見せ場の所だけ（見晴らし・吹き抜けなど）。
- **廊下・通路は短く**（つなぎの通路は 3〜6 マス。幅 2）。長い通路は、その間に何かが起きる（揺れ・光・会話）ときだけ。
- 迷ったら小さく作る（物がまばらで広い部屋は、寂しさではなく「空っぽ」に見える）。11-29 の演出の館・音と奥行きの見本は大きめなので、これから作る本番の部屋の手本にしない。

## 注意
- `FocusCamera`・`PlayerMapLimit`・`MapBounds`・`PlayerSceneContext` は成田さんのコード。範囲を聞く先を変える数行だけにして、コミットメッセージで説明する。
- WalkArea は Awake で子の形を読む。再生中に子を足しても読まない（表示・非表示の切り替えは効く）。テストで歩けない形を足すときは、親を非表示で作って子を足してから WalkArea を付けて表示する。
- 確かめ方：`NavMesh2D.Instance.SamplePosition(点, 0.05, Small)` で床があるか、`IsReachable`、`CalculatePath` の曲がり角。`MapArea.TryGetViewRect` と Tilemap の範囲を比べる。
