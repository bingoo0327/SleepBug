# CC 任务：水滴图标脉冲次数减半（20 → 约 10），数字跳加档位不变

## 背景

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3）。
- `Assets/Scripts/View/DepthHUD.cs` 现有宝箱水滴入账动画：常量 `GainPulseCount = 20` **同时**用于两处——
  1. 图标脉冲次数（`GainPulseScale` 里 `Abs(Sin(k·π·GainPulseCount))`）；
  2. 数字逐档跳加档位（`GainDisplayValue` 步数上限、`ResolveGainStep` 步长分母）。
- 用户要求：**只把水滴图标的缩放脉冲次数减弱 50%**（20 下 → 10 下左右）；**数字跳加的节奏/档位保持现状不变**。

## 改动要求（仅 DepthHUD.cs）

1. **把图标脉冲次数与数字档位解耦**：
   - 保留 `GainPulseCount = 20`，继续只用于数字跳加档位（`GainDisplayValue`、`ResolveGainStep`），数字步长 +5 / +10、档数不变。
   - 新增图标轮次常量，命名参照现有风格，如 `GainPulseRounds = 10`（=20 × 0.5），注释写明是图标脉冲来回次数。
2. `GainPulseScale(float k)` 里的正弦次数改用 `GainPulseRounds`（不再用 `GainPulseCount`）；峰值仍 `GainPulsePeak = 1.8`，k=0 / k=1 回到 1.0 的曲线口径不变。
3. 数字侧：`GainDisplayValue` 步数、`ResolveGainStep` 步长计算**仍按 `GainPulseCount = 20`**，不要跟着减半；数字仍是从旧值逐档跳到新值。
4. 动画总时长仍取滴答音 `AudioClip.length`（`ResolveDropTickLength`），不改时长；图标结束 `localScale` 归 1 的兜底保留。

## 不改动项（禁区）

- 不改数字奖励数值、概率、音效素材/音量、报幕文案与样式、其他 Spawner/面板。
- 不动 `RewardBoxSpawner`、`SleepBugAd`、`SurfaceWonder`、`WonderDirector`、存档结构。
- 不打包导出、不 git 提交、不进 Play 截图；脉冲观感由用户在 Unity 内验收。

## 验收标准（缺一项不算完成）

- Unity 编译 **0 error**（存量 warning 保留，不新增 error）。
- 图标脉冲次数减半到约 10 次；数字跳加仍为 20 档、步长 +5/+10 不变；峰值 1.8、时长对齐音效。
- 在 `Docs/工程工作记录.md` 末尾追加一条简短记录：日期（2026-12-12）+ 主题 + 涉及文件 + 要点 + 验证状态。
