# Prologue_Dark の仕掛けの流れ（自動）

Tools > 手順書 > 仕掛けの流れ図を作り直す で作る。直接直さない。四角＝物（きっかけ）、丸＝フラグ、六角＝持ち物、平行四辺形＝仕掛けの状態。赤＝条件がそろわない。

## 注意
- なし

## 図
```mermaid
flowchart LR
  classDef ng fill:#fdd,stroke:#c00
  n231["出口：北（扉 A → 広間の南）<br/>（入ると）"]
  n232["着いたとき（使うなら表示する）<br/>（着いたとき）"]
  n233["聞こえ方（着くたび。少しこもる）<br/>（SceneMoment）"]
  n234["E05 闇に入る（着いたとき）<br/>（SceneMoment）"]
  f0(["Flag_Pro_DarkArrived"])
  n235["ランタンを拾う（調べたとき）<br/>（SceneMoment）"]
  f1(["Flag_Pro_Lantern"])
  i2{{"Item_Lantern"}}
  n236["E05 出会い（ランタンを拾ったあと）<br/>（SceneMoment）"]
  f3(["Flag_Pro_SigleMet"])
  n237["崩れた壁の足元：壁が崩れたら歩ける<br/>（見た目）"]
  n231 --> mv231>"→ Stage1_Hall"]
  f0 -.->|OFF のとき| n234
  n234 -->|ON| f0
  f0 --> n235
  f1 -.->|OFF のとき| n235
  n235 -->|ON| f1
  n235 -->|手に入る| i2
  f1 --> n236
  n236 -->|ON| f3
  f3 --> n237
```

## 表
| 物 | きっかけ | 条件 | 結果 |
|---|---|---|---|
| 出口：北（扉 A → 広間の南） | 入ると | なし | → Stage1_Hall |
| 着いたとき（使うなら表示する） | 着いたとき | なし | （会話・演出だけ） |
| 聞こえ方（着くたび。少しこもる） | SceneMoment | なし | （会話・演出だけ） |
| E05 闇に入る（着いたとき） | SceneMoment | Flag_Pro_DarkArrived が OFF | Flag_Pro_DarkArrived ON |
| ランタンを拾う（調べたとき） | SceneMoment | Flag_Pro_DarkArrived、Flag_Pro_Lantern が OFF | Flag_Pro_Lantern ON、手に入る Item_Lantern |
| E05 出会い（ランタンを拾ったあと） | SceneMoment | Flag_Pro_Lantern | Flag_Pro_SigleMet ON |
| 崩れた壁の足元：壁が崩れたら歩ける | 見た目 | Flag_Pro_SigleMet | （表示が変わる） |
