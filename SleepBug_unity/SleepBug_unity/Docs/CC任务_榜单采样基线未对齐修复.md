# CC 任务 · 修复榜单采样基线未对齐 / 存量被当增量入账（全权落地，#315）

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许修改的精确文件
- `Assets/Scripts/Core/RankBridge.cs`（仅本文件）

## 问题背景（主 Agent 与 CC 只读排查已确认）
- 本地存档 `%USERPROFILE%/AppData/LocalLow/DefaultCompany/深海助眠/save.json`：`droplet=7975`、`cleanupTotal=7975`，口径一致。
- 榜单口径：水滴/清理**总榜**直取生涯 `CleanupTotal` / `TotalTrashMeets()`；**日/周榜**走账本 `dropsGain` / `meetsGain`（采样增量）。
- 截图 Warning：
  - `单次采样水滴增量异常，已裁剪 delta=7937 max=147`
  - `单次采样清理增量异常，已裁剪 delta=263 max=30`
- 根因：
  1. `SampleNow` 在存档对象或 `Data` 不可读时，按 0 继续采样，留下当天 0 值基线；存档稍后恢复时，全量差值进入增量分支，被护栏裁小后**仍计入日账本**。
  2. 水滴/清理异常分支裁剪后仍执行 `entry.dropsGain += delta` / `entry.meetsGain += meetsDelta`，把无法解释的存量当成当天所得。
- 护栏阈值（**不得改动**）：`MaxSampleDropsPerSecond=200`、`MaxSampleMeetsPerSecond=50`、`MaxDailyDropsGain/MaxDailyMeetsGain=100000`。

## 最小改动清单（三处，缺一不可）

### 改动 1 · `SampleNow` 存档不可读时跳过采样（约 613–624）
- 现状：`save == null && forcePersist` 才 `Ensure`；随后仅在 `save != null && save.Data != null` 时取值，否则 `cleanupTotal/trashMeets` 保持 0 并继续往下采样。
- 要求：
  - 若 `save == null`，在 `forcePersist` 时按原逻辑 `Ensure()` 一次；`Ensure` 后仍必须检查 `save.Data == null`。
  - 拿不到有效存档（`save == null` 或 `save.Data == null`）时：**跳过本次采样**，不修改 `_lastCleanupTotal/_lastTrashMeets/_lastLedgerDay/_lastSampleRealtime` 任何基线字段，不写账本；直接 return（保留 forcePersist 应有的落盘语义，若原逻辑在跳过路径仍需 PersistLedger，则维持原样）。
  - 不得用 0 建立当天基线。

### 改动 2 · 水滴异常分支按「基线不连续」处理（约 664–669）
- 现状：`delta > maxDelta` 裁剪后仍 `entry.dropsGain += delta`。
- 要求：超限视为基线不连续，**本次不增加 `dropsGain`**；保留当日已合法记录的 `entry.dropsGain`，并把 `entry.cleanupBaseline` 重定位到 `cleanupTotal - entry.dropsGain`（Clamp 到 `[0, SleepBugSave.MaxCleanupTotal]`）；同步更新 `_lastCleanupTotal = cleanupTotal`、`_lastSampleRealtime`。日志与阈值保持原样。
- 不得把裁剪后的差值回填历史。

### 改动 3 · 清理异常分支同口径处理（约 712–717）
- 与改动 2 对应：`meetsDelta > maxMeetsDelta` 时本次不增加 `meetsGain`；保留已记录的 `entry.meetsGain`，`entry.meetsBaseline` 重定位到 `trashMeets - entry.meetsGain`（Clamp 到 `[0, MaxTotalTrashMeets]`）；同步 `_lastTrashMeets = trashMeets`、`_lastSampleRealtime`。日志与阈值保持原样。

## 验收标准
- 编译 0 error（`Assembly-CSharp.csproj`）；既有 CS0649 等保留 warning 原样保留，不新增 error/warning。
- 存档不可读时：不再以 0 写基线、不写账本。
- 存档跳变（存量被当增量）时：不回填历史、不虚增周榜；当日已合法增量保留。
- 总榜生涯口径不变：`GetMyValues` 仍直取 `CleanupTotal` / `TotalTrashMeets()`。
- CC 在工程 `Docs\工程工作记录.md` 追加本次改动记录（文件/方法/三处改动点/编译结果）。

## 禁止项
- 不放松上述反作弊护栏阈值，不改单日上限。
- 不改总榜生涯口径，不改动玩法水滴获取/消耗、其他音频链路、UI 排版。
- 不重构无关文件，不顺手扩展范围；`ReconcileLedgerWithSave` 的早退与恢复入口顺序本次不调整（非必要）。
- 不进 Play 截图、不做 UI 实机验收。
