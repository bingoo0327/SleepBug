# CC 任务 · 榜单采样基线未对齐排查（只读，#315）

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许读取的文件
- `Assets/Scripts/Core/RankBridge.cs`（主）
- `Assets/Scripts/Core/SleepBugSave.cs`（仅核对 CleanupTotal / TotalTrashMeets 口径与加载时机）
- `Assets/Scripts/Core/DeepSeaBootstrap.cs`（仅核对启动先后）

## 背景事实（主 Agent 已勘查，可直接采信）
- 本地存档 `%USERPROFILE%/AppData/LocalLow/DefaultCompany/深海助眠/save.json`：`droplet=7975`、`cleanupTotal=7975`，两者一致，无口径分裂。
- 榜单口径（`RankBridge.GetMyValues`）：
  - 水滴**总榜**取生涯 `CleanupTotal`；**日/周榜**走账本 `dropsGain`（CleanupTotal 增量采样）。
  - 清理**总榜**取生涯 `TotalTrashMeets()`；**日/周榜**走账本 `meetsGain`（TotalTrashMeets 增量采样）。
- 截图两条黄色 Warning（编辑器 Play 退出/采样时）：
  - `[RankBridge] 单次采样水滴增量异常，已裁剪 delta=7937 max=147`
  - `[RankBridge] 单次采样清理增量异常，已裁剪 delta=263 max=30`
- 护栏阈值：`MaxSampleDropsPerSecond=200`（maxDelta = ceil(elapsed*200)+50）、`MaxSampleMeetsPerSecond=50`（maxMeetsDelta = ceil(elapsed*50)+5）；单日上限 `MaxDailyDropsGain/MaxDailyMeetsGain=100000`。截图 max=147/30 对应约 0.5s 采样间隔（SampleInterval=0.5）。
- 启动顺序（DeepSeaBootstrap）：`SleepBugSave.Ensure()` 先于 `RankBridge.Ensure()`。

## 要排查的问题
存量存档在一次常规采样里，把**生涯累计总量**误判为「本次采样间隔内的增量」，导致历史存量被反作弊护栏裁到上限。需要定位：采样基线 `_lastCleanupTotal / _lastTrashMeets / _lastLedgerDay / _lastSampleRealtime` 在哪些入口没有和存档值对齐，从而让存量差值进入了增量分支。

## 排查清单（逐项给结论）
1. 梳理所有进入 `SampleNow(bool)` 的入口：`Start(boot)`、`Update` 0.5s 周期、`OnApplicationPause`（pause/resume）、`OnApplicationQuit`、面板打开（RankPanel）、`PushAll` 前；逐个说明在算 delta 前基线是否已对齐存档。
2. 核对 `ReconcileLedgerWithSave`：当 `save==null || save.Data==null` 时 520 行直接 return，不设置 603–606 的基线；确认后续 `SampleNow` 首帧是否会因此走到 `dayOrBaselineReset` 只建基线，还是被绕过进入 else 增量分支。
3. 核对 `ResetSampleBaseline`（508–513）置 -1/0 的时机，以及 `OnApplicationPause` resume 序列（ResetSampleBaseline → SampleNow → Reconcile → PushAll）的基线顺序是否存在倒置。
4. 确认 RankBridge 是否可能被二次 `Ensure` / 场景重载 / `DontDestroyOnLoad` 重建：重建后实例字段重置为 -1，而静态 `_i` 与账本保留，是否导致首帧基线异常。
5. 重点判断：`dayOrBaselineReset` 条件（`_lastLedgerDay != today || _lastCleanupTotal < 0`）在存量首帧为何没能拦截全量差值；`_lastCleanupTotal` 何时会变成一个远小于当前存档值的旧基线，使 `delta = cleanupTotal - _lastCleanupTotal` 接近全量。

## 本次交付物（只读，不改任何代码文件）
输出一份排查结论，包含：
- 根因：存量被当增量的具体代码路径与触发入口；
- 改动点清单：精确到 文件 / 方法 / 行号附近 / 现状行为 / 建议改法；
- 每个入口基线对齐是否正确的结论表；
- 风险与边界：修复后对总榜生涯口径、日/周账本、暂停恢复、退出写盘的影响。

## 验收标准
- 不写、不改、不删任何工程文件（本任务纯只读）。
- 根因结论必须能对应到具体代码行，不允许只给笼统推测。
- 列出的改动点必须是最小必要改动，不夹带重构。

## 禁止项
- 不放松 `MaxSampleDropsPerSecond` / `MaxSampleMeetsPerSecond` / 单日上限等反作弊护栏阈值。
- 不改总榜生涯口径（CleanupTotal / TotalTrashMeets 直取）。
- 不改动玩法水滴获取/消耗、其他音频链路、UI 排版。
- 不重构无关文件，不顺手扩展任务范围。
