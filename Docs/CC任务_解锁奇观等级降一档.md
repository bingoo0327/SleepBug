# CC 任务：四只解锁生物对应的奇观等级降一档（L5 → L4）

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
四只付费生物（小章鱼/螃蟹/炮口水母/皇冠水母）当前对应的解锁奇观在目录里都是 **L5 传说**，抽中权重最低（WeightOf L5=1），太难解锁。本轮把这四条奇观等级降一档到 **L4**（WeightOf L4=5），带内命中概率约提升 5 倍。

## 改动文件（仅此一个）
`Assets/Scripts/Core/WonderCodex.cs` —— 只改下面 4 条 `Entry` 的 `Level` 字段，由 `5` 改为 `4`；`Id / Title / ZoneIndex / UnlocksForm / Desc` 一律不动。

| 奇观 Id | Title | UnlocksForm | 原 Level | 新 Level |
|---|---|---|---|---|
| `wonder_sl_coral` | 璀璨珊瑚礁 | Zhangyu | 5 | **4** |
| `wonder_dn_irongang` | 沉船·铁钢一号 | Pangxie | 5 | **4** |
| `wonder_tw_pirate` | 沉船上的大蟹 | CannonJelly | 5 | **4** |
| `wonder_ut_volcano` | 海底火山轮廓 | CrownJelly | 5 | **4** |

## 不要动的映射表 / 逻辑
- 不改 `WeightOf`、`DropRewardOf`、`LevelAlpha` 等权重/奖励/透明度查表。
- 不改其他 75 条奇观的等级，不改生物价格、解锁/试用/装备逻辑、存档键、其他界面与音效。
- 不重构无关代码，不顺手扩展任务。

## 已知连带（等级体系自然结果，本轮不额外处理）
- 这四条遇见奖励水滴随等级走：L5=300 → L4=100（`DropRewardOf`）。
- 剪影透明度 L5=0.38 → L4=0.42（`LevelAlpha`，差异很小）。
- 商店/图鉴按等级排序的位置相应变化。

## 验收
1. 上述四条 `Level = 4`，其余奇观等级不变；`UnlocksForm` 映射保持原样。
2. `Assembly-CSharp.csproj` **0 error CS**；存量豁免：`TideWellPreview.cs` CS0162 / CS0414×3 / CS0649×7、`WxEditor` CS0414×1，不新增 warning。
3. 在 `Docs/工程工作记录.md` 追加一条：2026-12-10 + 四只解锁生物奇观等级 L5→L4（降一档，权重1→5）+ 涉及文件 + 验证状态（编译 0 error）。
4. 不提交 git、不进 Play 截图、不打包；数值以用户验收为准。
