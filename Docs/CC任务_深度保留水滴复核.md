# CC 任务（第二轮 · 只读复核）：水滴保留但深度回退起点，钉到具体行

## 目标目录（cwd，必须显式指定）
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 新增关键现象（上一轮排查后用户真机反馈，优先据此复核）
- 出问题的测试手机**重进游戏后水滴数量是保留的**（进游戏就有挺多水滴），**只有深度/高度回退到起点 -90000m（StartDepth）**。
- 推论：不是整个 `save.json` 没持久化/没读到（否则水滴也会回 0）；问题集中在**深度这一段的恢复或回写**，与水滴链路表现不一致。

## 上一轮已排除/已确认（不要重复推翻，除非有新证据）
- 恢复时序：`DeepSeaBootstrap.cs:48 Ensure 读档 → :52 AddComponent<DriftSystem>（Awake 重置起点）→ :77 save.Bind → ApplyToRuntime → DriftSystem.ApplySavedProgress → :81 _hud.Build() → :102 save.Flush("boot")`。
- HUD 取错实例、`ResetProgress` 被误触发：已排除。
- 编辑器内磁盘 `save.json` 校验匹配、深度可恢复；`LooksSane` 不校验深度；`Clamp` 会把越界深度夹回 StartDepth。

## 本轮必须逐条查清（给文件:行号 + 证据 + 调用顺序）
1. **水滴链路 vs 深度链路的差异**：水滴是怎么从存档灌进运行时的（`TrashSpawner.ApplySavedDrops` / `DropsHydrated` 门控 / `NotifyDroplets`），深度是怎么灌的（`ApplySavedProgress`）。为什么水滴能保住、深度没保住？两条链路在「灌入时机、回写门控、是否被二次重置」上分别差在哪。
2. **深度是否被二次重置**：在 `save.Bind`（恢复深度）之后、`Flush("boot")` 之前/之后，是否还有任何代码把 `DriftSystem.Depth` 重新设回 `StartDepth`（协程、`Update` 自动漂移、形态切换、`ZoneChanged`、通关回底、`DebugSetDepth`、`ApplySavedProgress` 被再次调用等）。把所有写 `Depth` 的入口按启动时序列出来。
3. **boot 回写覆盖**：`Flush("boot")` → `SyncFromRuntime()` 回写 `_data.depthM = _drift.Depth`。确认此刻 `_drift.Depth` 到底是存档恢复值还是起点；`DropsHydrated` 门控只挡水滴、不挡深度回写，是否导致深度在尚未真正恢复前就被回写成起点并落盘。
4. **float 深度反序列化/校验**：`depthM/totalRisenM` 是 float，`droplet` 是 int。检查 `JsonUtility` 反序列化 float 是否可能得到 0/NaN/被 Clamp 夹回起点；checksum 对 float 位的校验是否会把「深度字段有值但位不一致」判成损坏档而走兜底。`Validate/LooksSane/Clamp/Migrate` 对深度的处理逐一核实。
5. **`Ensure()` 重复读盘**：上一轮提到 `Ensure()` 第 110 行 `LoadOrCreate()` 未判 `HasLoaded`，同一启动内可能读两次盘；结合水滴/深度差异，确认第二次读盘失败或覆盖是否只影响深度。
6. 若证据指向微信端文件桥/持久化（而非代码），明确写出「还需真机看哪个日志/哪个值」，不要硬下结论。

## 本轮交付（只读，不改任何文件）
- 收窄后的最可能根因（按可能性排序），每条附证据链与行号。
- 明确指出：是「恢复前被重置 → boot 覆盖写回」，还是「float 解析/校验把深度置成起点」，还是「微信端读盘问题」。
- 对应最小改动清单（文件/方法/改法/风险），区分必须改与可选加固；不要重构无关代码。

## 硬约束
- 只读/只搜：禁止修改、新增、删除任何工程文件，禁止构建/打包，禁止提交 git。
- 不动音频、美术、数值与玩法；不扩大排查范围到其它系统。
- 结论必须基于代码证据，不写「应该能用」。
