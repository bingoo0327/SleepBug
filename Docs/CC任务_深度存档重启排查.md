# CC 任务：排查「重进游戏深度回退到 9 万米起点，未按存档恢复」（只读，先出根因与改动清单）

## 目标目录（cwd，必须显式指定）
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 现象（用户反馈，待你核实根因）
每次重新进入游戏，主界面的深度/高度进度都会回到最原始的起点 **-90000m（9 万米，StartDepth）**，而不是延续上次存档里已经上浮到的位置。存档本应记录并恢复 `depthM / totalRisenM`。

## 已知代码线索（主 Agent 已定位，供你快速进入，不要跳过自行核实）
- `Assets/Scripts/Core/SleepBugSave.cs`
  - `SaveData.depthM`（默认 `DriftSystem.StartDepth`）、`totalRisenM`；落盘 `Application.persistentDataPath/save.json`，JSON + checksum。
  - `Ensure()` → `LoadOrCreate()` 读档；`Bind(drift, trash)` → `ApplyToRuntime()` → `drift.ApplySavedProgress(depthM, totalRisenM, clearCount)` 恢复运行时。
  - `OnDepthChanged` 把运行时 Depth/TotalRisen/ClearCount 回写 `_data`；`Flush(reason)` 落盘；`SyncFromRuntime()` 回写深度（仅在 `_trash.DropsHydrated` 后回写水滴）。
  - `LoadOrCreate`：校验失败但 `LooksSane` 为真会保留重签；否则 `NewDefault()` 重置。`LooksSane` 目前不校验深度范围。
  - `ResetProgress()` 是主动重置入口。
- `Assets/Scripts/Core/DriftSystem.cs`
  - 常量 `StartDepth=-90000f`、`EndDepth=0f`、`TotalSpan=90000f`。
  - `Awake()` 无条件 `Depth=StartDepth; TotalRisen=0f;`（第 35–39 行附近）。
  - `ApplySavedProgress(depth, totalRisen, clearCount)`：Clamp 后写 `Depth/TotalRisen` 并触发 `DepthChanged`。
  - `AddDepth` 上浮；到达水面后有回到 `StartDepth` 的循环逻辑（第 85、131 行附近）。
- `Assets/Scripts/Core/DeepSeaBootstrap.cs`（协程启动链）
  - 第 48 行 `SleepBugSave.Ensure()` 先读档。
  - 第 52 行 `AddComponent<DriftSystem>()`（其 Awake 重置起点）。
  - 第 77 行 `save.Bind(_drift, _trash)` 恢复；第 81 行 `_hud.Build()`；第 102 行 `save.Flush("boot")`。
- 其它可能相关：`Assets/Scripts/View/DepthHUD.cs`（深度显示订阅）、`Assets/Scripts/Core/DepthZoneSystem.cs`、`Assets/Scripts/View/BootstrapCover.cs`。

## 必须查清的问题（逐条给结论 + 文件:行号 + 证据）
1. **恢复时序**：`ApplySavedProgress` 是否真的在 `DriftSystem.Awake` 重置之后、HUD 取数之前生效？`Bind` 之后是否还有任何代码/协程/关卡重置/形态切换/场景重载把 `Depth` 重新刷回 `StartDepth`？
2. **启动即回写覆盖**：`DeepSeaBootstrap` 第 102 行 `Flush("boot")` 之前，`_trash.DropsHydrated` 是否已为真？`SyncFromRuntime` 回写时 `_drift.Depth` 是恢复值还是被重置的起点？会不会在旧档尚未灌完前就把起点写进 save.json、把旧进度覆盖掉？
3. **写入端是否真正持久化**：上浮过程中 `OnDepthChanged` → `_dirty`，自动存档 10s / 切后台 / 退出触发 `Flush`；在 **微信小游戏（WebGL/微信端）** 环境下 `persistentDataPath` 文件是否跨启动持久化？有没有异常被 `catch` 吞掉只打 Warning、导致根本没写成？
4. **校验/误重置**：深度字段参与 checksum；是否存在 `Validate` 失败 → `LooksSane` 误判为损坏 → `NewDefault()` 重置深度的路径？老档迁移（`Migrate`/版本号 v10）是否会把 depthM 冲掉？
5. **HUD 取值实例**：`DepthHUD` 显示的 Depth 是否来自被 `ApplySavedProgress` 恢复的同一个 `DriftSystem.Instance`，而不是另一个未恢复实例/缓存了起点值？
6. 主动重置入口 `ResetProgress()` 在正常启动流程里是否被误触发（设置页、调试入口、通关回底）。

## 本轮交付（只读，不改任何文件）
- 根因结论：到底是「没读进来 / 读进来后被覆盖 / 没写出去 / 写了但微信端读不到 / HUD 取错实例」中的哪一种或哪几种，附证据链与行号。
- 建议改动清单：精确到文件、方法、改什么；说明每处改动的目的与风险；哪些是必须改、哪些是可选加固。
- 不要下「应该能用」的结论；若证据不足以定位到唯一根因，明确列出还需在真机/编辑器里观察的点（例如补什么日志、看哪个值）。

## 硬约束
- 本轮 **只读 / 只搜**：禁止修改、新增、删除任何工程文件，禁止跑构建/打包，禁止提交 git。
- 不许顺手重构无关文件、不许改数值与玩法、不许动音频/美术资源。
- 完成后在结论里注明：涉及的文件路径、根因、建议改法、风险点。
