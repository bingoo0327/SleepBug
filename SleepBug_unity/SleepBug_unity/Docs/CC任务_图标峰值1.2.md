# CC 任务：水滴图标脉冲峰值 1.8 → 1.2

## 背景

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3）。
- `Assets/Scripts/View/DepthHUD.cs` 宝箱水滴入账图标脉冲：`GainPulsePeak = 1.8f`，图标在 1.0 ↔ 1.8 来回缩放，现在放得太大。

## 改动要求（仅 DepthHUD.cs）

- `GainPulsePeak` 由 `1.8f` 改为 `1.2f`，图标在 **1.0 ↔ 1.2** 之间来回缩放。
- 其余一律不动：图标脉冲轮次（`GainPulseRounds = 10`）、数字跳加档位（`GainPulseCount = 20`、步长 +5/+10）、动画总时长（`AudioClip.length`）、结束归 1 兜底。

## 不改动项（禁区）

- 不改数字奖励数值、概率、音效素材/音量、报幕文案与样式、其他 Spawner/面板。
- 不动 `RewardBoxSpawner`、`SleepBugAd`、`SurfaceWonder`、`WonderDirector`、存档结构。
- 不打包导出、不 git 提交、不进 Play 截图；观感由用户在 Unity 内验收。

## 验收标准（缺一项不算完成）

- Unity 编译 **0 error**（存量 warning 保留，不新增 error）。
- 图标脉冲峰值为 1.2（1.0↔1.2）；轮次、数字档位、时长不变。
- 在 `Docs/工程工作记录.md` 末尾追加一条简短记录：日期（2026-12-12）+ 主题 + 涉及文件 + 要点 + 验证状态。
