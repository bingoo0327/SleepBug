# CC 任务：签到调试面板补「跨天 / 满轮下一轮」模拟按钮

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，WebGL）

## 背景
调试 HUD（`#if SLEEPBUG_DEV` 包裹，正式包不带）现有三个签到测试入口：
- 重置本轮签到 `DebugResetCycle()`
- 切到第 1 轮 / 第 2 轮 `DebugSetCycle(n)`

缺：受真实时间限制，编辑器里看不到「跨天之后（明天 Day2、临近满轮 Day7）」和「7 天签满进入下一轮」的界面状态。需要在调试面板补这几个模拟入口。

## 允许修改的文件（仅此两个）
- `Assets/Scripts/Core/SignInService.cs`
- `Assets/Scripts/View/SleepBugDebugHud.cs`

## 一、SignInService 新增调试方法（仿现有 `DebugSetCycle` 口径）

现有口径（务必沿用）：直接改 `save.SignInState` 字段 → `Refresh(save, null, emitEvents:false)` 不触发埋点 → `save.MarkSignInDirty()` → `save.Flush("debug-signin-xxx")`。**不发奖、不调 MorphShop / MusicService 解锁、不触发任何 signin_* 埋点、不写正式 Track。**

### 1. `public static void DebugPreviewDay(int dayIndex)`
把本轮构造为「前 `dayIndex-1` 天已签、第 `dayIndex` 天待签」，`dayIndex` 取值 2..7。
- `cycleStartDay` = 今天往前推 `dayIndex-1` 天（用现有 `AddDays` / `BeijingDayKey` 口径，北京时间 yyyyMMdd）。
- `claimedMask` 置前 `dayIndex-1` 位（bit0=D1 …）；为前 `dayIndex-1` 天补 `claimHistory` 记录（`source="daily"`，`rewardType/amount` 走 `SignInRewardConfig.ResolveTier` 取值但**不发奖**，`claimedDay` 用对应历史日期）。
- `lastSignDay` = 今天；`consecutiveDays = dayIndex-1`；`broken = 0`；补签字段 `makeupUsed/makeupAttemptDay/makeupAttemptCount` 复位；`blockedCycleStartDay = 0`。
- 面板要能渲染出：Day1…Day(dayIndex-1) 已签样式、Day dayIndex 待签样式、连签数正确。
- 注意核对面板最终快照（GetSnapshot / RefreshAll）使用的日期口径：不能只在内部 `Refresh` 传 `overrideToday`，要保证模拟出的 Day N 状态能被面板最终读取并渲染出来。

### 2. `public static void DebugPreviewNextCycle()`
模拟「本轮 7 天签满 → 进入下一轮」：
- 先把本轮 D1…D7 全部签满：`claimedMask = FullMask`，`claimHistory` 补全 7 条 daily 记录（不发奖）。
- 再进入新周期：`cycleIndex = 原 cycleIndex + 1`、`maxCycleIndex` 同步取大、`cycleStartDay = TodayKey()`、`claimedMask = 0`、`todayClaimed = 0`、`consecutiveDays = 0`、补签/异常/冻结字段复位。
- 面板渲染出新周期 Day1 待签样式。

## 二、SleepBugDebugHud 新增按钮
在现有三个签到按钮下方，沿用现有 `MakeButton` 与 `y` 游标、列宽布局（不要手算其他控件坐标）：
- 「模拟明天 Day2」→ `DebugPreviewDay(2)`
- 「模拟 Day7」→ `DebugPreviewDay(7)`
- 「模拟满轮下一轮」→ `DebugPreviewNextCycle()`

点击处理沿用现有 `DebugSetSignInCycle` 写法：调用对应服务方法后，若 `SignInPanel.IsOpen` 为真则 `SignInPanel.Open()` 重开刷新，`Debug.Log` 一条调试日志。

## 不许做
- 不改 `SignInPanel.cs` / `SignInContentView.cs` / `SignInCellView.cs` / `SignInState.cs` 等其他文件；不改存档字段结构。
- 不发奖、不解锁、不写正式埋点；这些方法仅 `SLEEPBUG_DEV` 调试态可见，正式包编译后不存在。
- 不改 `.meta`、场景、ProjectSettings、Packages；不提交 git、不进 Play、不截图、不打包。
- 不顺手重构无关代码、不调整现有按钮文案与布局。

## 验收标准
- 编译 0 error CS、0 新增 warning CS（存量豁免：TideWellPreview/RankBridge 既有告警）。
- 「模拟明天 Day2」「模拟 Day7」「模拟满轮下一轮」点击后面板状态与上述预期一致（实机由用户进 Play 验收）。
- 不产生正式发奖与 signin_* 埋点。

## 工作记录
完成后在 `Docs/工程工作记录.md` 追加一条：日期 2026-12-19，主题「签到调试面板补跨天/满轮模拟按钮」，列出涉及文件、新增方法与按钮、编译通过待实机验收。只追加该文件，勿碰同目录其它工作记录。
