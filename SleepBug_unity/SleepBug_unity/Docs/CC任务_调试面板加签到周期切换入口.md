# CC 任务：调试面板加签到周期切换入口（预览第 1/2 轮 7 天档位，交 CC）

## 一、背景与目标

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 内测调试包（`SLEEPBUG_DEV`）只能看到第 1 轮签到格子，测不到第 2 轮 7 天档位（第 2 轮 D3 流水鸟鸣、D7 深海魔方）。
- 目标：在调试面板加一键切周期入口，把签到状态切到指定周期，预览该周期 7 天格子与奖励文案；**调试路径不发奖、不解锁形态、不写正式埋点**，永久账本保留。

## 二、现状（已勘查，直接采信）

### 周期状态 `Assets/Scripts/Core/SignInState.cs`
- 关键字段：`cycleIndex`（周期号，从 1 起，只增不减）、`maxCycleIndex`、`cycleStartDay`（本轮起始北京日 yyyyMMdd）、`claimedMask`（bit0=D1…bit6=D7）、`todayClaimed`、`consecutiveDays`、`broken`、`makeupUsed`、`makeupAttemptDay/Count`、`lastSignDay`、`mofangClaimed`、`mofangGranted`、`claimHistory`。

### 周期推进与奖励解析 `Assets/Scripts/Core/SignInService.cs` / `SignInRewardConfig.cs`
- `Refresh()`：`DiffDays(cycleStartDay, today) >= 7` 时周期号 +1、本轮掩码/补签/连续天数清零。
- `ResolveTier(day, cycleIndex)` 按周期解析档位：
  - 周期 1：D3 古筝流水（guzheng）、D7 小海龟（Turtle）。
  - 周期 2：D3 流水鸟鸣（streambird）、D7 深海魔方（Mofang）。
  - 周期 3+：D3 水滴 ×175、D7 水滴 ×300 兜底。
- 现有调试方法 `DebugResetCycle()`：清空本轮领取态，保留永久账本（mofangClaimed/mofangGranted）、周期号、时钟样本与完整性标记，不触发解锁引导/广告。可参照其范式。

### 调试面板 `Assets/Scripts/View/SleepBugDebugHud.cs`
- 现有「重置本轮签到」按钮回调 `DebugResetSignInCycle()`：调 `SignInService.DebugResetCycle()`，若 `SignInPanel.IsOpen` 则 `SignInPanel.Open()` 复用 OnShown→`RefreshAll()` 刷新；播音效 `SleepBugAudio.I?.Ui()`。
- 面板仅 `#if SLEEPBUG_DEV` 挂载，按钮无需额外宏包裹。

## 三、落地要求

### 1. `SignInService.cs` 新增调试方法

`public static void DebugSetCycle(int cycleIndex)`：
- 取 `ResolveSave(null)`，空存档直接返回；`st = save.SignInState`，空则返回。
- 保留：`mofangClaimed`、`mofangGranted`、`claimHistory`（永久领取记录）、时钟样本（bootTimeline/lastKnownDay/lastKnownUtcMs）、完整性标记、timeAnomaly。
- 写入：`cycleIndex = Mathf.Max(1, cycleIndex)`；`maxCycleIndex = Mathf.Max(maxCycleIndex, cycleIndex)`；`cycleStartDay = TodayKey()`；清空 `claimedMask=0`、`todayClaimed=0`、`consecutiveDays=0`、`broken=0`、`makeupUsed=0`、`makeupAttemptDay=0`、`makeupAttemptCount=0`、`lastSignDay=0`、`blockedCycleStartDay=0`。
- 调用 `Refresh(save, null, emitEvents: false)` 落盘，`save.MarkSignInDirty()`，`save.Flush("debug-signin-cycle")`。
- **不触发任何 `signin_*` / `music_*` 埋点，不发奖、不调 MorphShop/MusicService 解锁。**

### 2. `SleepBugDebugHud.cs` 调试面板新增按钮

位置：紧挨现有「重置本轮签到」按钮。
- 「切到第 1 轮」→ `SignInService.DebugSetCycle(1)`。
- 「切到第 2 轮」→ `SignInService.DebugSetCycle(2)`。
- 回调范式对齐 `DebugResetSignInCycle`：播音效；`SignInPanel.IsOpen` 时 `SignInPanel.Open()` 刷新；`Debug.Log` 记录切到第几轮。
- 若面板宽度不够，可两键并排（参照面板其他双列按钮 156/156 宽）。

## 四、约束与验收

- 不改正式逻辑：`Refresh` 周期推进、`ResolveTier`、`TryClaimToday`、`TryMakeup`、永久账本与补偿 `ReconcileOnBoot` 一律不动。
- 不改 `SignInPanel` 正式交互、不动素材/meta/预制体；不顺手重构无关文件。
- 不进 Play、不出包、不截图、不上传发布、不 git 提交。
- 编译：`dotnet build Assembly-CSharp.csproj` 0 error；既有 warning 不新增。
- 完成后在工程台账 `Docs/工程工作记录.md` 追加本次小节：改动文件、新增方法签名、按钮位置、埋点/发奖口径、编译结果。
