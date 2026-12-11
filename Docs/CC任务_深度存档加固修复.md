# CC 任务（全权修复）：深度进度存档重启回退加固

## 目标目录（cwd，必须显式指定）
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景（两轮只读复核已定位，直接据此修，不要重新发散排查）
真机表现：重进游戏后**水滴保留、深度/高度回退到起点 -90000m（StartDepth）**。
根因链路：某次 `save.json` 没被成功采用（读/解析失败或文件截断）→ `LoadOrCreate()` 走默认兜底，深度=StartDepth；水滴因有 `PlayerPrefs["sb_drops"]` 二级兜底+回写门控而保留；之后任意一次 `Flush`（boot/auto/pause/收水滴）把起点深度写回磁盘永久固化。

已排除：二次重置、HUD 取错实例、float 解析/校验把深度置起点、`ResetProgress` 误触发、`Migrate` 冲深度。

## 主改文件（只允许动这两个，其它一律不许碰）
- `Assets/Scripts/Core/SleepBugSave.cs`（主体）
- `Assets/Scripts/Core/DeepSeaBootstrap.cs`（仅在 Bind/门控衔接必须时小改，不要重构启动协程）

## 必须落地的改动

### 1. 去掉同一次启动内的二次读盘
- `Ensure()` 第 110 行附近：改为仅当 `!save.HasLoaded` 才 `LoadOrCreate()`；`Awake` 已读过的不要重读覆盖。

### 2. 读档三态 + 坏档保护（禁止用新档覆盖唯一副本）
- `TryReadFile()` / `LoadOrCreate()` 区分三种结果：文件不存在（新玩家，可 NewDefault）、文件存在但读取/解析失败（保护模式）、成功。
- **文件存在但失败**时：先尝试 `save.json.bak` 恢复并重写主档；`.bak` 也失败则把坏档改名为 `save.json.bad-<yyyyMMddHHmmss>` 保留，本局**禁止再覆盖主档**。
- 保护模式下运行深度不要被当成可信存档回写（配合第 3 条门控）。
- 保留现有旧校验和兼容（`ComputeChecksum/V8/V2/Legacy`）与 `LooksSane` 重签逻辑，不要删迁移。

### 3. 深度回写门控（对称水滴的 DropsHydrated）
- 新增 `DepthHydrated` 标记：仅在 `ApplySavedProgress` 成功从存档灌入后置位。
- `SyncFromRuntime()` 中：`DepthHydrated=false` 时**不回写** `_data.depthM/_data.totalRisenM/_data.clearCount`（水滴仍按现有 `DropsHydrated` 门控）。
- 避免加载失败/未恢复阶段把起点深度写进存档。

### 4. 原子写盘，杜绝半截 JSON
- `Flush()` / `WriteRaw()` 落盘改为：先写 `save.json.tmp`，成功后备份现有主档为 `save.json.bak`，再用临时文件替换主档；任一步失败保留旧档、打 Warning。
- 不要再直接 `File.WriteAllText(path, ...)` 覆盖主档。

### 5. 深度镜像兜底（与水滴 Prefs 兜底对称）
- 新增 PlayerPrefs 镜像键：`sb_depth`、`sb_risen`、`sb_clear`（命名风格对齐现有 `sb_drops`）。
- 每次 Flush 成功后同步写镜像；JSON 主档缺失/读失败时，从镜像兜底恢复深度/累计上浮/通关数（镜像仅作兜底，优先级低于 JSON 主档）。
- 镜像值同样做 Clamp/NaN/Infinity 防护。

### 6. 诊断日志（正式包也输出，不再只在 `#if UNITY_EDITOR`）
- 读档/写盘关键节点输出可在真机/开发者工具看到的日志：存档路径、`File.Exists`、文件长度、读档结果（Missing/Failed/Ok）、`Validate`/`LooksSane` 结论、load 后 `depthM`、Bind 后 `DriftSystem.Depth`、boot/auto 写入值。
- 日志级别正常用 `Debug.Log`，异常用 `Debug.LogWarning`；不要弹面板、不要阻塞流程。

## 可选加固（顺手做，不增加风险即可）
- `LooksSane` 增补深度有限性/区间告警（只告警，不触发整档重置）。
- `Clamp` 对 NaN/Infinity 做兜底（回落 StartDepth 或 0，按现有语义）。
- `OnApplicationFocus(false)` 也触发一次 Flush（与 pause 对称）。

## 硬约束 / 验收标准
- 只改上面列的两个文件；不许重构无关代码、不动玩法/数值/音频/美术/技能等级/体力/图鉴逻辑。
- 编译 **0 error CS**，**0 新增 warning CS**（存量豁免：`TideWellPreview.cs` CS0162/CS0414、CS0649；`WxEditor` CS0414，以改动前基线为准）。
- `SaveData` 新增字段要能被旧档反序列化（缺省走默认）；checksum 不要把 Prefs 镜像纳入（镜像不进 JSON）。
- 不保存场景、不进 Play、不跑烘焙/打包、不提交 git。
- 完成后在 `Docs/工程工作记录.md` 追加一条：日期、主题、涉及文件、改动要点、验证状态（编译结果 + 待实机验收项）。
- 回传：改了哪些文件/方法、根因对应哪几条、编译结果、遗留风险、需要实机观察的点。
