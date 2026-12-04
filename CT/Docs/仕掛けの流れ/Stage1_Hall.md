# Stage1_Hall の仕掛けの流れ（自動）

Tools > 手順書 > 仕掛けの流れ図を作り直す で作る。直接直さない。四角＝物（きっかけ）、丸＝フラグ、六角＝持ち物、平行四辺形＝仕掛けの状態。赤＝条件がそろわない。

## 注意
- ℹ **E06 見上げる（着いたとき）**（SceneMoment）のあと、一度に 14 個の物が変わる・手に入る（流れ（フラグを立てる）・流れ（フラグを立てる）・流れ（フラグを立てる）・穴が灯る 1（左の穴（止まった歌の部屋））・穴が灯る 2（真ん中の穴（書斎））・穴が灯る 3（右の穴（水の部屋））・楽器が目覚める1（段 1・灯った穴 1）・楽器が目覚める2（段 1・灯った穴 2）・楽器が目覚める3（段 1・灯った穴 3）・楽器が目覚める12（段 2・灯った穴 1・2）・楽器が目覚める13（段 2・灯った穴 1・3）・楽器が目覚める23（段 2・灯った穴 2・3）・楽器が目覚める123（段 3・灯った穴 1・2・3）・E12 全部直る（楽器が一節鳴る））。手順が分かりにくくないか
- ℹ **穴が灯る 1（左の穴（止まった歌の部屋））**（SceneMoment）のあと、一度に 5 個の物が変わる・手に入る（楽器が目覚める1（段 1・灯った穴 1）・楽器が目覚める12（段 2・灯った穴 1・2）・楽器が目覚める13（段 2・灯った穴 1・3）・楽器が目覚める123（段 3・灯った穴 1・2・3）・E12 全部直る（楽器が一節鳴る））。手順が分かりにくくないか
- ℹ **穴が灯る 2（真ん中の穴（書斎））**（SceneMoment）のあと、一度に 5 個の物が変わる・手に入る（楽器が目覚める2（段 1・灯った穴 2）・楽器が目覚める12（段 2・灯った穴 1・2）・楽器が目覚める23（段 2・灯った穴 2・3）・楽器が目覚める123（段 3・灯った穴 1・2・3）・E12 全部直る（楽器が一節鳴る））。手順が分かりにくくないか
- ℹ **穴が灯る 3（右の穴（水の部屋））**（SceneMoment）のあと、一度に 5 個の物が変わる・手に入る（楽器が目覚める3（段 1・灯った穴 3）・楽器が目覚める13（段 2・灯った穴 1・3）・楽器が目覚める23（段 2・灯った穴 2・3）・楽器が目覚める123（段 3・灯った穴 1・2・3）・E12 全部直る（楽器が一節鳴る））。手順が分かりにくくないか

## 図
```mermaid
flowchart LR
  classDef ng fill:#fdd,stroke:#c00
  n144["出口：西（書斎へ。まだつながっていない）<br/>（入ると）"]
  n145["出口：東（水の部屋へ。まだつながっていない）<br/>（入ると）"]
  n146["出口：北の左（止まった歌の部屋へ。まだつながっていない）<br/>（入ると）"]
  n147["出口：北の右・奥の扉（調律の扉へ。閉じている）<br/>（入ると）"]
  n148["出口：南西の低い扉（子ども部屋へ。まだつながっていない）<br/>（入ると）"]
  n149["出口：南（扉 A → 序章の闇）<br/>（入ると）"]
  n150["楽器の管（巨大な楽器を上る 3 本）<br/>（PipeFlow）"]
  f0(["Flag_Hall_Sung"])
  n151["楽器の管（巨大な楽器を上る 3 本）<br/>（ColorRestoreTarget）"]
  n152["床の管 1（左の穴 → 北の左の扉）<br/>（PipeFlow）"]
  f1(["Flag_Hall_Lit1"])
  n153["床の管 1（左の穴 → 北の左の扉）<br/>（ColorRestoreTarget）"]
  n154["床の管 2（真ん中の穴 → 西の扉）<br/>（PipeFlow）"]
  f2(["Flag_Hall_Lit2"])
  n155["床の管 2（真ん中の穴 → 西の扉）<br/>（ColorRestoreTarget）"]
  n156["床の管 3（右の穴 → 東の扉）<br/>（PipeFlow）"]
  f3(["Flag_Hall_Lit3"])
  n157["床の管 3（右の穴 → 東の扉）<br/>（ColorRestoreTarget）"]
  n158["奥の壁を上る管（左）<br/>（PipeFlow）"]
  f4(["Flag_Hall_Stage2"])
  n159["奥の壁を上る管（右）<br/>（PipeFlow）"]
  n160["着いたとき（使うなら表示する）<br/>（着いたとき）"]
  n161["手前の操作台（全部直ると色が戻る）<br/>（ColorRestoreTarget）"]
  f5(["Flag_Hall_Stage1"])
  n162["左の歯車（1 つ直すと回る）<br/>（LoopMotion）"]
  n163["右の歯車（1 つ直すと回る）<br/>（LoopMotion）"]
  n164["左上の小さな歯車（1 つ直すと回る）<br/>（LoopMotion）"]
  n165["右上の小さな歯車（1 つ直すと回る）<br/>（LoopMotion）"]
  n166["左の穴（止まった歌の部屋）<br/>（ColorRestoreTarget）"]
  n167["左の穴（止まった歌の部屋）<br/>（WorldSong）"]
  n168["小さな歯車 1<br/>（LoopMotion）"]
  n169["小さな歯車 2<br/>（LoopMotion）"]
  n170["真ん中の穴（書斎）<br/>（ColorRestoreTarget）"]
  n171["真ん中の穴（書斎）<br/>（WorldSong）"]
  n172["小さな歯車 1<br/>（LoopMotion）"]
  n173["小さな歯車 2<br/>（LoopMotion）"]
  n174["右の穴（水の部屋）<br/>（ColorRestoreTarget）"]
  n175["右の穴（水の部屋）<br/>（WorldSong）"]
  n176["小さな歯車 1<br/>（LoopMotion）"]
  n177["小さな歯車 2<br/>（LoopMotion）"]
  n178["段 1 下（吹き抜けの闇から）<br/>（ColorRestoreTarget）"]
  n179["段 2 中<br/>（ColorRestoreTarget）"]
  n180["段 3 上<br/>（ColorRestoreTarget）"]
  f6(["Flag_Hall_Stage3"])
  n181["てっぺん（天井の闇へ。鳴ると色が戻る）<br/>（ColorRestoreTarget）"]
  n182["大きな歯車（段 1）<br/>（ColorRestoreTarget）"]
  n183["大きな歯車（段 1）<br/>（LoopMotion）"]
  n184["中の歯車（段 2）<br/>（ColorRestoreTarget）"]
  n185["中の歯車（段 2）<br/>（LoopMotion）"]
  n186["上の歯車（段 3）<br/>（ColorRestoreTarget）"]
  n187["上の歯車（段 3）<br/>（LoopMotion）"]
  n188["てっぺん近くの歯車（鳴ると）<br/>（ColorRestoreTarget）"]
  n189["てっぺん近くの歯車（鳴ると）<br/>（LoopMotion）"]
  n190["段 1 の蒸気（吹き抜けの左の縁）<br/>（SteamVent）"]
  n191["段 1 の蒸気（吹き抜けの右の縁）<br/>（SteamVent）"]
  n192["段 2 の蒸気（外側の管の口・左）<br/>（SteamVent）"]
  n193["段 2 の蒸気（外側の管の口・右）<br/>（SteamVent）"]
  n194["段 3 の蒸気（管の口・左）<br/>（SteamVent）"]
  n195["段 3 の蒸気（管の口・右）<br/>（SteamVent）"]
  n196["段 3 の蒸気（内側の管の口・左）<br/>（SteamVent）"]
  n197["段 3 の蒸気（内側の管の口・右）<br/>（SteamVent）"]
  n198["流れ（フラグを立てる）<br/>（SceneMoment）"]
  f7(["Flag_Hall_Fixed1"])
  f8(["Flag_Hall_Arrived"])
  n199["流れ（フラグを立てる）<br/>（SceneMoment）"]
  f9(["Flag_Hall_Fixed2"])
  n200["流れ（フラグを立てる）<br/>（SceneMoment）"]
  f10(["Flag_Hall_Fixed3"])
  n201["E06 見上げる（着いたとき）<br/>（SceneMoment）"]
  n202["穴が灯る 1（左の穴（止まった歌の部屋））<br/>（SceneMoment）"]
  n203["穴が灯る 2（真ん中の穴（書斎））<br/>（SceneMoment）"]
  n204["穴が灯る 3（右の穴（水の部屋））<br/>（SceneMoment）"]
  n205["楽器が目覚める1（段 1・灯った穴 1）<br/>（SceneMoment）"]
  n206["楽器が目覚める2（段 1・灯った穴 2）<br/>（SceneMoment）"]
  n207["楽器が目覚める3（段 1・灯った穴 3）<br/>（SceneMoment）"]
  n208["楽器が目覚める12（段 2・灯った穴 1・2）<br/>（SceneMoment）"]
  n209["楽器が目覚める13（段 2・灯った穴 1・3）<br/>（SceneMoment）"]
  n210["楽器が目覚める23（段 2・灯った穴 2・3）<br/>（SceneMoment）"]
  n211["楽器が目覚める123（段 3・灯った穴 1・2・3）<br/>（SceneMoment）"]
  n212["E12 全部直る（楽器が一節鳴る）<br/>（SceneMoment）"]
  f11(["Flag_Hall_AllDone"])
  n213["左の穴（止まった歌の部屋）：灯った<br/>（見た目）"]
  n214["真ん中の穴（書斎）：灯った<br/>（見た目）"]
  n215["右の穴（水の部屋）：灯った<br/>（見た目）"]
  n216["楽器の段 1 の灯り：目覚めたら<br/>（見た目）"]
  n217["楽器の段 2 の灯り：目覚めたら<br/>（見た目）"]
  n218["楽器の段 3 の灯り：目覚めたら<br/>（見た目）"]
  n219["てっぺんの光：楽器が鳴ったら<br/>（見た目）"]
  n220["奥の門：全部直ったら開いている（光の道・あふれる光）<br/>（見た目）"]
  n221["シグル：楽器に手を当てている（見上げる前）<br/>（見た目）"]
  n222["シグル：奥の扉の前で待つ（見上げたあと〜全部直るまで）<br/>（見た目）"]
  n223["音楽生物：全部直ったら集まっている<br/>（見た目）"]
  n149 --> mv149>"→ Prologue_Dark"]
  f0 --> n150
  f0 --> n151
  f1 --> n152
  f1 --> n153
  f2 --> n154
  f2 --> n155
  f3 --> n156
  f3 --> n157
  f4 --> n158
  f4 --> n159
  f5 --> n161
  f5 --> n162
  f5 --> n163
  f5 --> n164
  f5 --> n165
  f1 --> n166
  f1 --> n167
  f1 --> n168
  f1 --> n169
  f2 --> n170
  f2 --> n171
  f2 --> n172
  f2 --> n173
  f3 --> n174
  f3 --> n175
  f3 --> n176
  f3 --> n177
  f5 --> n178
  f4 --> n179
  f6 --> n180
  f0 --> n181
  f5 --> n182
  f5 --> n183
  f4 --> n184
  f4 --> n185
  f6 --> n186
  f6 --> n187
  f0 --> n188
  f0 --> n189
  f5 --> n190
  f5 --> n191
  f4 --> n192
  f4 --> n193
  f6 --> n194
  f6 --> n195
  f6 --> n196
  f6 --> n197
  f7 -.->|OFF のとき| n198
  f8 --> n198
  n198 -->|ON| f7
  f9 -.->|OFF のとき| n199
  f8 --> n199
  n199 -->|ON| f9
  f10 -.->|OFF のとき| n200
  f8 --> n200
  n200 -->|ON| f10
  f8 -.->|OFF のとき| n201
  n201 -->|ON| f8
  f8 --> n202
  f7 --> n202
  n202 -->|ON| f1
  f8 --> n203
  f9 --> n203
  n203 -->|ON| f2
  f8 --> n204
  f10 --> n204
  n204 -->|ON| f3
  f8 --> n205
  f1 --> n205
  f5 -.->|OFF のとき| n205
  n205 -->|ON| f5
  f8 --> n206
  f2 --> n206
  f5 -.->|OFF のとき| n206
  n206 -->|ON| f5
  f8 --> n207
  f3 --> n207
  f5 -.->|OFF のとき| n207
  n207 -->|ON| f5
  f8 --> n208
  f1 --> n208
  f2 --> n208
  f4 -.->|OFF のとき| n208
  f5 --> n208
  n208 -->|ON| f4
  f8 --> n209
  f1 --> n209
  f3 --> n209
  f4 -.->|OFF のとき| n209
  f5 --> n209
  n209 -->|ON| f4
  f8 --> n210
  f2 --> n210
  f3 --> n210
  f4 -.->|OFF のとき| n210
  f5 --> n210
  n210 -->|ON| f4
  f8 --> n211
  f1 --> n211
  f2 --> n211
  f3 --> n211
  f6 -.->|OFF のとき| n211
  f4 --> n211
  n211 -->|ON| f6
  f8 --> n212
  f1 --> n212
  f2 --> n212
  f3 --> n212
  f6 --> n212
  n212 -->|ON| f11
  n212 -->|ON| f0
  f1 --> n213
  f2 --> n214
  f3 --> n215
  f5 --> n216
  f4 --> n217
  f6 --> n218
  f0 --> n219
  f11 --> n220
  f8 --> n221
  f8 --> n222
  f11 -.->|OFF のとき| n222
  f11 --> n223
```

## 表
| 物 | きっかけ | 条件 | 結果 |
|---|---|---|---|
| 出口：西（書斎へ。まだつながっていない） | 入ると | なし | （会話・演出だけ） |
| 出口：東（水の部屋へ。まだつながっていない） | 入ると | なし | （会話・演出だけ） |
| 出口：北の左（止まった歌の部屋へ。まだつながっていない） | 入ると | なし | （会話・演出だけ） |
| 出口：北の右・奥の扉（調律の扉へ。閉じている） | 入ると | なし | （会話・演出だけ） |
| 出口：南西の低い扉（子ども部屋へ。まだつながっていない） | 入ると | なし | （会話・演出だけ） |
| 出口：南（扉 A → 序章の闇） | 入ると | なし | → Prologue_Dark |
| 楽器の管（巨大な楽器を上る 3 本） | PipeFlow | Flag_Hall_Sung | （表示が変わる） |
| 楽器の管（巨大な楽器を上る 3 本） | ColorRestoreTarget | Flag_Hall_Sung | （表示が変わる） |
| 床の管 1（左の穴 → 北の左の扉） | PipeFlow | Flag_Hall_Lit1 | （表示が変わる） |
| 床の管 1（左の穴 → 北の左の扉） | ColorRestoreTarget | Flag_Hall_Lit1 | （表示が変わる） |
| 床の管 2（真ん中の穴 → 西の扉） | PipeFlow | Flag_Hall_Lit2 | （表示が変わる） |
| 床の管 2（真ん中の穴 → 西の扉） | ColorRestoreTarget | Flag_Hall_Lit2 | （表示が変わる） |
| 床の管 3（右の穴 → 東の扉） | PipeFlow | Flag_Hall_Lit3 | （表示が変わる） |
| 床の管 3（右の穴 → 東の扉） | ColorRestoreTarget | Flag_Hall_Lit3 | （表示が変わる） |
| 奥の壁を上る管（左） | PipeFlow | Flag_Hall_Stage2 | （表示が変わる） |
| 奥の壁を上る管（右） | PipeFlow | Flag_Hall_Stage2 | （表示が変わる） |
| 着いたとき（使うなら表示する） | 着いたとき | なし | （会話・演出だけ） |
| 手前の操作台（全部直ると色が戻る） | ColorRestoreTarget | Flag_Hall_Stage1 | （表示が変わる） |
| 左の歯車（1 つ直すと回る） | LoopMotion | Flag_Hall_Stage1 | （表示が変わる） |
| 右の歯車（1 つ直すと回る） | LoopMotion | Flag_Hall_Stage1 | （表示が変わる） |
| 左上の小さな歯車（1 つ直すと回る） | LoopMotion | Flag_Hall_Stage1 | （表示が変わる） |
| 右上の小さな歯車（1 つ直すと回る） | LoopMotion | Flag_Hall_Stage1 | （表示が変わる） |
| 左の穴（止まった歌の部屋） | ColorRestoreTarget | Flag_Hall_Lit1 | （表示が変わる） |
| 左の穴（止まった歌の部屋） | WorldSong | Flag_Hall_Lit1 | （表示が変わる） |
| 小さな歯車 1 | LoopMotion | Flag_Hall_Lit1 | （表示が変わる） |
| 小さな歯車 2 | LoopMotion | Flag_Hall_Lit1 | （表示が変わる） |
| 真ん中の穴（書斎） | ColorRestoreTarget | Flag_Hall_Lit2 | （表示が変わる） |
| 真ん中の穴（書斎） | WorldSong | Flag_Hall_Lit2 | （表示が変わる） |
| 小さな歯車 1 | LoopMotion | Flag_Hall_Lit2 | （表示が変わる） |
| 小さな歯車 2 | LoopMotion | Flag_Hall_Lit2 | （表示が変わる） |
| 右の穴（水の部屋） | ColorRestoreTarget | Flag_Hall_Lit3 | （表示が変わる） |
| 右の穴（水の部屋） | WorldSong | Flag_Hall_Lit3 | （表示が変わる） |
| 小さな歯車 1 | LoopMotion | Flag_Hall_Lit3 | （表示が変わる） |
| 小さな歯車 2 | LoopMotion | Flag_Hall_Lit3 | （表示が変わる） |
| 段 1 下（吹き抜けの闇から） | ColorRestoreTarget | Flag_Hall_Stage1 | （表示が変わる） |
| 段 2 中 | ColorRestoreTarget | Flag_Hall_Stage2 | （表示が変わる） |
| 段 3 上 | ColorRestoreTarget | Flag_Hall_Stage3 | （表示が変わる） |
| てっぺん（天井の闇へ。鳴ると色が戻る） | ColorRestoreTarget | Flag_Hall_Sung | （表示が変わる） |
| 大きな歯車（段 1） | ColorRestoreTarget | Flag_Hall_Stage1 | （表示が変わる） |
| 大きな歯車（段 1） | LoopMotion | Flag_Hall_Stage1 | （表示が変わる） |
| 中の歯車（段 2） | ColorRestoreTarget | Flag_Hall_Stage2 | （表示が変わる） |
| 中の歯車（段 2） | LoopMotion | Flag_Hall_Stage2 | （表示が変わる） |
| 上の歯車（段 3） | ColorRestoreTarget | Flag_Hall_Stage3 | （表示が変わる） |
| 上の歯車（段 3） | LoopMotion | Flag_Hall_Stage3 | （表示が変わる） |
| てっぺん近くの歯車（鳴ると） | ColorRestoreTarget | Flag_Hall_Sung | （表示が変わる） |
| てっぺん近くの歯車（鳴ると） | LoopMotion | Flag_Hall_Sung | （表示が変わる） |
| 段 1 の蒸気（吹き抜けの左の縁） | SteamVent | Flag_Hall_Stage1 | （表示が変わる） |
| 段 1 の蒸気（吹き抜けの右の縁） | SteamVent | Flag_Hall_Stage1 | （表示が変わる） |
| 段 2 の蒸気（外側の管の口・左） | SteamVent | Flag_Hall_Stage2 | （表示が変わる） |
| 段 2 の蒸気（外側の管の口・右） | SteamVent | Flag_Hall_Stage2 | （表示が変わる） |
| 段 3 の蒸気（管の口・左） | SteamVent | Flag_Hall_Stage3 | （表示が変わる） |
| 段 3 の蒸気（管の口・右） | SteamVent | Flag_Hall_Stage3 | （表示が変わる） |
| 段 3 の蒸気（内側の管の口・左） | SteamVent | Flag_Hall_Stage3 | （表示が変わる） |
| 段 3 の蒸気（内側の管の口・右） | SteamVent | Flag_Hall_Stage3 | （表示が変わる） |
| 流れ（フラグを立てる） | SceneMoment | Flag_Hall_Fixed1 が OFF、Flag_Hall_Arrived | Flag_Hall_Fixed1 ON |
| 流れ（フラグを立てる） | SceneMoment | Flag_Hall_Fixed2 が OFF、Flag_Hall_Arrived | Flag_Hall_Fixed2 ON |
| 流れ（フラグを立てる） | SceneMoment | Flag_Hall_Fixed3 が OFF、Flag_Hall_Arrived | Flag_Hall_Fixed3 ON |
| E06 見上げる（着いたとき） | SceneMoment | Flag_Hall_Arrived が OFF | Flag_Hall_Arrived ON |
| 穴が灯る 1（左の穴（止まった歌の部屋）） | SceneMoment | Flag_Hall_Arrived、Flag_Hall_Fixed1 | Flag_Hall_Lit1 ON |
| 穴が灯る 2（真ん中の穴（書斎）） | SceneMoment | Flag_Hall_Arrived、Flag_Hall_Fixed2 | Flag_Hall_Lit2 ON |
| 穴が灯る 3（右の穴（水の部屋）） | SceneMoment | Flag_Hall_Arrived、Flag_Hall_Fixed3 | Flag_Hall_Lit3 ON |
| 楽器が目覚める1（段 1・灯った穴 1） | SceneMoment | Flag_Hall_Arrived、Flag_Hall_Lit1、Flag_Hall_Stage1 が OFF | Flag_Hall_Stage1 ON |
| 楽器が目覚める2（段 1・灯った穴 2） | SceneMoment | Flag_Hall_Arrived、Flag_Hall_Lit2、Flag_Hall_Stage1 が OFF | Flag_Hall_Stage1 ON |
| 楽器が目覚める3（段 1・灯った穴 3） | SceneMoment | Flag_Hall_Arrived、Flag_Hall_Lit3、Flag_Hall_Stage1 が OFF | Flag_Hall_Stage1 ON |
| 楽器が目覚める12（段 2・灯った穴 1・2） | SceneMoment | Flag_Hall_Arrived、Flag_Hall_Lit1、Flag_Hall_Lit2、Flag_Hall_Stage2 が OFF、Flag_Hall_Stage1 | Flag_Hall_Stage2 ON |
| 楽器が目覚める13（段 2・灯った穴 1・3） | SceneMoment | Flag_Hall_Arrived、Flag_Hall_Lit1、Flag_Hall_Lit3、Flag_Hall_Stage2 が OFF、Flag_Hall_Stage1 | Flag_Hall_Stage2 ON |
| 楽器が目覚める23（段 2・灯った穴 2・3） | SceneMoment | Flag_Hall_Arrived、Flag_Hall_Lit2、Flag_Hall_Lit3、Flag_Hall_Stage2 が OFF、Flag_Hall_Stage1 | Flag_Hall_Stage2 ON |
| 楽器が目覚める123（段 3・灯った穴 1・2・3） | SceneMoment | Flag_Hall_Arrived、Flag_Hall_Lit1、Flag_Hall_Lit2、Flag_Hall_Lit3、Flag_Hall_Stage3 が OFF、Flag_Hall_Stage2 | Flag_Hall_Stage3 ON |
| E12 全部直る（楽器が一節鳴る） | SceneMoment | Flag_Hall_Arrived、Flag_Hall_Lit1、Flag_Hall_Lit2、Flag_Hall_Lit3、Flag_Hall_Stage3 | Flag_Hall_AllDone ON、Flag_Hall_Sung ON |
| 左の穴（止まった歌の部屋）：灯った | 見た目 | Flag_Hall_Lit1 | （表示が変わる） |
| 真ん中の穴（書斎）：灯った | 見た目 | Flag_Hall_Lit2 | （表示が変わる） |
| 右の穴（水の部屋）：灯った | 見た目 | Flag_Hall_Lit3 | （表示が変わる） |
| 楽器の段 1 の灯り：目覚めたら | 見た目 | Flag_Hall_Stage1 | （表示が変わる） |
| 楽器の段 2 の灯り：目覚めたら | 見た目 | Flag_Hall_Stage2 | （表示が変わる） |
| 楽器の段 3 の灯り：目覚めたら | 見た目 | Flag_Hall_Stage3 | （表示が変わる） |
| てっぺんの光：楽器が鳴ったら | 見た目 | Flag_Hall_Sung | （表示が変わる） |
| 奥の門：全部直ったら開いている（光の道・あふれる光） | 見た目 | Flag_Hall_AllDone | （表示が変わる） |
| シグル：楽器に手を当てている（見上げる前） | 見た目 | Flag_Hall_Arrived | （表示が変わる） |
| シグル：奥の扉の前で待つ（見上げたあと〜全部直るまで） | 見た目 | Flag_Hall_Arrived、Flag_Hall_AllDone が OFF | （表示が変わる） |
| 音楽生物：全部直ったら集まっている | 見た目 | Flag_Hall_AllDone | （表示が変わる） |
