# Prologue_Shore の仕掛けの流れ（自動）

Tools > 手順書 > 仕掛けの流れ図を作り直す で作る。直接直さない。四角＝物（きっかけ）、丸＝フラグ、六角＝持ち物、平行四辺形＝仕掛けの状態。赤＝条件がそろわない。

## 注意
- なし

## 図
```mermaid
flowchart LR
  classDef ng fill:#fdd,stroke:#c00
  n224["着いたとき（使うなら表示する）<br/>（着いたとき）"]
  n225["立ち止まると浮かぶ模様（浜のどこでも）<br/>（StillnessPattern）"]
  f0(["Flag_Pro_PatternSeen"])
  n226["聞こえ方（着くたび。少しこもる）<br/>（SceneMoment）"]
  n227["E01 小舟で着く（着いたとき）<br/>（SceneMoment）"]
  f1(["Flag_Pro_Landed"])
  n228["E03 塔を見上げる（浜の奥へ来たとき）<br/>（SceneMoment）"]
  f2(["Flag_Pro_LookedUp"])
  n229["追跡（戦闘エリア。塔の扉まで逃げる）<br/>（戦闘）"]
  f3(["Flag_Pro_Escaped"])
  n230["E04 追跡（見上げたあと）<br/>（SceneMoment）"]
  n225 -->|ON| f0
  f1 -.->|OFF のとき| n227
  n227 -->|ON| f1
  f1 --> n228
  f2 -.->|OFF のとき| n228
  n228 -->|ON| f2
  n229 -->|ON| f3
  n229 --> mv229>"→ Prologue_Dark"]
  f2 --> n230
  f3 -.->|OFF のとき| n230
```

## 表
| 物 | きっかけ | 条件 | 結果 |
|---|---|---|---|
| 着いたとき（使うなら表示する） | 着いたとき | なし | （会話・演出だけ） |
| 立ち止まると浮かぶ模様（浜のどこでも） | StillnessPattern | なし | Flag_Pro_PatternSeen ON |
| 聞こえ方（着くたび。少しこもる） | SceneMoment | なし | （会話・演出だけ） |
| E01 小舟で着く（着いたとき） | SceneMoment | Flag_Pro_Landed が OFF | Flag_Pro_Landed ON |
| E03 塔を見上げる（浜の奥へ来たとき） | SceneMoment | Flag_Pro_Landed、Flag_Pro_LookedUp が OFF | Flag_Pro_LookedUp ON |
| 追跡（戦闘エリア。塔の扉まで逃げる） | 戦闘 | なし | Flag_Pro_Escaped ON、→ Prologue_Dark |
| E04 追跡（見上げたあと） | SceneMoment | Flag_Pro_LookedUp、Flag_Pro_Escaped が OFF | （会話・演出だけ） |
