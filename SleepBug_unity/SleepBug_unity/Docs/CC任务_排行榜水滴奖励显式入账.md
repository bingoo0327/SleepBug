# CC 任务：排行榜水滴账本——一次性奖励显式入账（方案 A）

## 背景
- Unity 2022.3.62f3，代码根 `Assets/Scripts/`。
- `Core/RankBridge.cs` 每 0.5s 采样 `cleanupTotal` 增量反推日/周账本 `dropsGain`，带速率护栏（`MaxSampleDropsPerSecond=200` 滴/秒 + 50 缓冲）。一次性大额奖励（如宝箱广告 +200）超过采样窗速率，被判"基线不连续"，被剔除出日/周账本；总榜读生涯总账 `CleanupTotal`，不受影响。
- 目标：**一次性奖励在发放时显式计入日/周账本，绕过速率护栏**；局内游玩收集仍走采样护栏，防改档能力保留。

## 允许改动文件
- `Assets/Scripts/Core/RankBridge.cs`（新增显式入账方法）。
- 奖励发放点：`View/RewardBoxSpawner.cs`、`Core/WonderDirector.cs`、`View/TideWellPreview.cs`、`Core/SleepBugSave.cs`（签到分支）；其余按需，不顺手扩展。

## 需求

### 1. RankBridge 新增显式入账方法
新增 `public void RecordDropGain(int amount, string reason)`：
- `amount <= 0` 直接返回；取今日账本条目（复用 `EnsureTodayEntry`），合法累加 `amount` 到 `entry.dropsGain`，受 `MaxDailyDropsGain` 单日上限裁剪（不超过当日已记 room）；更新 `entry.updatedAt`。
- **基线对齐（防重复记账，关键）**：入账后把采样基线对齐到当前总账——`_lastCleanupTotal` 与账本 `cleanupBaseline` 对齐到当前 `CleanupTotal`，保证下次采样不会把这笔显式入账再重复算进 `dropsGain`。参照现有 `ReconcileLedgerWithSave` / `SampleNow` 的基线处理口径。
- 不走速率护栏；置 `_ledgerDirty`；编辑器与真机都生效。
- `reason` 仅用于日志/埋点，不参与护栏判断。
- 方法在 `RankBridge.Ensure()` 就绪后可调；内部取 `SleepBugSave.I` 兜底，拿不到存档时安全返回。

### 2. 一次性奖励发放点调用 RecordDropGain
核对上下文后，在以下**一次性奖励**写入 `cleanupTotal` 的同时记一笔账本增量：
- `RewardBoxSpawner`：宝箱广告开奖水滴（约 588 行 `trash.AddDrops(n)`）。
- `WonderDirector`：奇观掉落水滴（约 125 行 `trash.AddDrops(drops)`）。
- `TideWellPreview.GrantSettleBonus`：结算奖励 / 广告翻倍（约 3829 行 `trash.AddDrops(n)`；`trash` 为空直接写存档的分支同样记一笔）。
- `SleepBugSave.GrantSignInDrops`：签到水滴（1071 行走 `trash.AddDrops` 分支；`trash` 为空直接写存档 `droplet + cleanupTotal` 的分支同样调一次 `RecordDropGain`）。

### 3. 保留采样护栏（不要动）
- 局内连续收集 / 得分仍走 `AddDrops` + 采样护栏，**不显式调 RecordDropGain**：
  - `TideWellPreview.CreditDrops`（局内实时得分，先核对其调用点：局内收集/得分保留采样；若被结算奖励复用则拆分）；
  - `TideWellPreview` 3491 `AddDrops(1)`、4685 `pay`；
  - `TidePegPlay.cs:571` `pay`；`XiaSwimmerField.cs:287` `Reward`。
- 调试入口 `SleepBugDebugHud.DebugAddDrops` 不改（仅调试包出现）。
- 判定原则：**单次、成笔发放的奖励 → 显式；局里边玩边得、小量多次 → 采样**。

### 4. 边界
- 不改 `cleanupTotal` 存档口径，不重复记账，不显式入账游玩收集。
- 深度 / 清理 / 潮涌指标逻辑一律不动；不改护栏常量口径；不动美术资源。

## 验收标准
1. `dotnet build Assembly-CSharp.csproj` 0 error，既有 warning 不新增。
2. 一次性奖励入账后，日/周账本 `dropsGain` 同步增加；再次采样不重复累加同一笔。
3. 工程台账 `Docs/工程工作记录.md` 追加本节：改动文件、要点、验证结果（编译 0 error / warning 数）。
4. 不进 Play、不出包、不截图、不 git 提交。
