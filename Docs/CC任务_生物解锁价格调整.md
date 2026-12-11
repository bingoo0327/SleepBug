# CC 任务：调整 4 只生物解锁水滴价格

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 改动文件（仅此一个）
`Assets/Scripts/Core/MorphShop.cs` —— 只改 `Forms` 数组里各 `Form.Cost` 数值，其余字段（Id/Name/Desc/Prefab/Controller/动画/ScaleMul/UseGel/RequiresWonder）一律不动。

## 价格调整（单位：水滴）
| Id | 名称 | 原 Cost | 新 Cost |
|---|---|---|---|
| ShuiMu | 普通水母 | 0 | **0（不动）** |
| Zhangyu | 小章鱼 | 600 | **30000**（3 万） |
| Pangxie | 螃蟹 | 3600 | **100000**（10 万） |
| CannonJelly | 炮口水母 | 18000 | **180000**（18 万） |
| CrownJelly | 皇冠水母 | 44000 | **500000**（50 万） |

## 严禁
- 不改奇观前置 `RequiresWonder`、不改动购买/试用/拥有/装备逻辑、存档键、其他界面与音效。
- 不重构无关代码，不顺手扩展任务。

## 验收
1. 四个 Cost 分别为 30000 / 100000 / 180000 / 500000，ShuiMu 仍为 0。
2. `Assembly-CSharp.csproj` **0 error CS**；存量豁免：`TideWellPreview.cs` CS0162 / CS0414×3 / CS0649×7、`WxEditor` CS0414×1，不新增 warning。
3. 在 `Docs/工程工作记录.md` 追加一条：2026-12-10 + 4 只生物解锁水滴价格调整（小章鱼3万/螃蟹10万/炮口水母18万/皇冠50万）+ 涉及文件 + 验证状态（编译 0 error）。
4. 不提交 git、不进 Play 截图、不打包；数值以用户验收为准。
