# Stage1_4W の仕掛けの流れ（自動）

Tools > 手順書 > 仕掛けの流れ図を作り直す で作る。直接直さない。四角＝物（きっかけ）、丸＝フラグ、六角＝持ち物、平行四辺形＝仕掛けの状態。赤＝条件がそろわない。

## 注意
- なし

## 図
```mermaid
flowchart LR
  classDef ng fill:#fdd,stroke:#c00
  n113["奥の壁の管（つながる。直すと光が走る）<br/>（ColorRestoreTarget）"]
  f0(["Flag_4W_Fixed"])
  n114["奥の壁の管（つながる。直すと光が走る）<br/>（PipeFlow）"]
  n115["着いたとき（1 回だけ：シグルがついてきてもたれる）<br/>（着いたとき）"]
  f1(["Flag_4W_Entered"])
  n116["音楽生物<br/>（WorldSong）"]
  n117["部品 1：本棚の歯車を調べる<br/>（調べる）"]
  f2(["Flag_4W_Part1"])
  n118["部品 2：がれきの下のばねを調べる<br/>（調べる）"]
  f3(["Flag_4W_Part2"])
  n119["部品 3：管のそばの鐘の舌を調べる<br/>（調べる）"]
  f4(["Flag_4W_Part3"])
  n120["集める物の枠（部品 3 つ）<br/>（CollectSlotsView）"]
  f5(["Flag_4W_NeedParts"])
  n121["見晴らし（部屋に出た所）<br/>（Vista）"]
  n122["音楽生物を調べる（台座の前）<br/>（調べる）"]
  f6(["Flag_TC_WestPipeOn"])
  f7(["Flag_4W_SigleLeft"])
  n123["音楽生物を調べる（台座の前） #2<br/>（調べる）"]
  n124["東の出口（T字通路へ戻る）<br/>（入ると）"]
  n125["部品 1：本棚の歯車：拾ったら消える<br/>（見た目）"]
  n126["部品 2：がれきの下のばね：拾ったら消える<br/>（見た目）"]
  n127["部品 3：管のそばの鐘の舌：拾ったら消える<br/>（見た目）"]
  n128["シグル：入ってから、出ていくまで<br/>（見た目）"]
  n129["音楽生物：直った姿<br/>（見た目）"]
  n130["音楽生物を調べる：直したら消す<br/>（見た目）"]
  f0 --> n113
  f0 --> n114
  f1 -.->|OFF のとき| n115
  n115 -->|ON| f1
  f0 --> n116
  f2 -.->|OFF のとき| n117
  n117 -->|ON| f2
  f3 -.->|OFF のとき| n118
  n118 -->|ON| f3
  f4 -.->|OFF のとき| n119
  n119 -->|ON| f4
  n120 -->|ON| f5
  f2 --> n122
  f3 --> n122
  f4 --> n122
  f0 -.->|OFF のとき| n122
  n122 -->|ON| f0
  n122 -->|ON| f6
  n122 -->|ON| f7
  f0 -.->|OFF のとき| n123
  n123 -->|ON| f5
  n124 --> mv124>"→ Stage1_4"]
  f2 --> n125
  f3 --> n126
  f4 --> n127
  f1 --> n128
  f7 -.->|OFF のとき| n128
  f0 --> n129
  f0 --> n130
```

## 表
| 物 | きっかけ | 条件 | 結果 |
|---|---|---|---|
| 奥の壁の管（つながる。直すと光が走る） | ColorRestoreTarget | Flag_4W_Fixed | （表示が変わる） |
| 奥の壁の管（つながる。直すと光が走る） | PipeFlow | Flag_4W_Fixed | （表示が変わる） |
| 着いたとき（1 回だけ：シグルがついてきてもたれる） | 着いたとき | Flag_4W_Entered が OFF | Flag_4W_Entered ON |
| 音楽生物 | WorldSong | Flag_4W_Fixed | （表示が変わる） |
| 部品 1：本棚の歯車を調べる | 調べる | Flag_4W_Part1 が OFF | Flag_4W_Part1 ON |
| 部品 2：がれきの下のばねを調べる | 調べる | Flag_4W_Part2 が OFF | Flag_4W_Part2 ON |
| 部品 3：管のそばの鐘の舌を調べる | 調べる | Flag_4W_Part3 が OFF | Flag_4W_Part3 ON |
| 集める物の枠（部品 3 つ） | CollectSlotsView | なし | Flag_4W_NeedParts ON |
| 見晴らし（部屋に出た所） | Vista | なし | （会話・演出だけ） |
| 音楽生物を調べる（台座の前） | 調べる | Flag_4W_Part1、Flag_4W_Part2、Flag_4W_Part3、Flag_4W_Fixed が OFF | Flag_4W_Fixed ON、Flag_TC_WestPipeOn ON、Flag_4W_SigleLeft ON |
| 音楽生物を調べる（台座の前） #2 | 調べる | Flag_4W_Fixed が OFF | Flag_4W_NeedParts ON |
| 東の出口（T字通路へ戻る） | 入ると | なし | → Stage1_4 |
| 部品 1：本棚の歯車：拾ったら消える | 見た目 | Flag_4W_Part1 | （表示が変わる） |
| 部品 2：がれきの下のばね：拾ったら消える | 見た目 | Flag_4W_Part2 | （表示が変わる） |
| 部品 3：管のそばの鐘の舌：拾ったら消える | 見た目 | Flag_4W_Part3 | （表示が変わる） |
| シグル：入ってから、出ていくまで | 見た目 | Flag_4W_Entered、Flag_4W_SigleLeft が OFF | （表示が変わる） |
| 音楽生物：直った姿 | 見た目 | Flag_4W_Fixed | （表示が変わる） |
| 音楽生物を調べる：直したら消す | 見た目 | Flag_4W_Fixed | （表示が変わる） |
