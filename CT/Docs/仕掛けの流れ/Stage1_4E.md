# Stage1_4E の仕掛けの流れ（自動）

Tools > 手順書 > 仕掛けの流れ図を作り直す で作る。直接直さない。四角＝物（きっかけ）、丸＝フラグ、六角＝持ち物、平行四辺形＝仕掛けの状態。赤＝条件がそろわない。

## 注意
- なし

## 図
```mermaid
flowchart LR
  classDef ng fill:#fdd,stroke:#c00
  n131["着いたとき（1 回だけ）<br/>（着いたとき）"]
  f0(["Flag_4E_Entered"])
  n132["ハーモニカの音楽生物<br/>（VisibleSound）"]
  f1(["Flag_4E_Washed"])
  n133["ハーモニカを調べる<br/>（調べる）"]
  f2(["Flag_TC_EastPipeOn"])
  n134["一度だけ光る（通路に入ったら）<br/>（入ると）"]
  f3(["Flag_4E_GlowSeen"])
  n135["西の出口（T字通路へ戻る）<br/>（入ると）"]
  n136["ハーモニカを洗う<br/>（GestureEventAction）"]
  n137["涙：洗ったら消える<br/>（見た目）"]
  n138["ハーモニカを調べる：洗ったら消す<br/>（見た目）"]
  f0 -.->|OFF のとき| n131
  n131 -->|ON| f0
  f1 --> n132
  f1 -.->|OFF のとき| n133
  n133 -->|ON| f1
  n133 -->|ON| f2
  f1 --> n134
  f3 -.->|OFF のとき| n134
  n134 -->|ON| f3
  n135 --> mv135>"→ Stage1_4"]
  f1 --> n137
  f1 --> n138
```

## 表
| 物 | きっかけ | 条件 | 結果 |
|---|---|---|---|
| 着いたとき（1 回だけ） | 着いたとき | Flag_4E_Entered が OFF | Flag_4E_Entered ON |
| ハーモニカの音楽生物 | VisibleSound | Flag_4E_Washed | （表示が変わる） |
| ハーモニカを調べる | 調べる | Flag_4E_Washed が OFF | Flag_4E_Washed ON、Flag_TC_EastPipeOn ON |
| 一度だけ光る（通路に入ったら） | 入ると | Flag_4E_Washed、Flag_4E_GlowSeen が OFF | Flag_4E_GlowSeen ON |
| 西の出口（T字通路へ戻る） | 入ると | なし | → Stage1_4 |
| ハーモニカを洗う | GestureEventAction | なし | （会話・演出だけ） |
| 涙：洗ったら消える | 見た目 | Flag_4E_Washed | （表示が変わる） |
| ハーモニカを調べる：洗ったら消す | 見た目 | Flag_4E_Washed | （表示が変わる） |
