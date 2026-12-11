# CC 任务（全权修复）：关键状态 PlayerPrefs 镜像兜底（微信端防重复提示/进度丢失）

## 目标目录（cwd，必须显式指定）
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
微信包里 `save.json` 走 IDBFS/MEMFS，`weapp-adapter.js` 无 IndexedDB 实现，进程退出即丢；而 PlayerPrefs 走 `wx.setStorageSync` 进程退出仍在。水滴、深度已有镜像兜底，其余只存 JSON 的关键状态每次登录归零，表现为：解锁字幕/潮涌提示重复播报、图鉴计数/技能等级/体力回退。
本轮做**兜底路线**：给这些关键状态补 PlayerPrefs 镜像，恢复优先级为 **JSON 主档成功(Ok) > 镜像 > 默认**；JSON 缺失/失败/保护模式时用镜像兜底。不要去改微信 WebGL 适配层/IDBFS（根治留待后续）。

## 主改文件（只允许动这个，其它不许碰）
- `Assets/Scripts/Core/SleepBugSave.cs`
- 仅当启动绑定衔接必须时，才允许小碰 `Assets/Scripts/Core/DeepSeaBootstrap.cs`；不要重构启动协程。

## 要补镜像的字段（SaveData 内）
### A. 引导/解锁标记（0/1）
`guideDone`、`firstTrashToast`、`firstXiaToast`、`tideUnlockToast`、`rankUnlockToast`、`tideStartGuideDone`
### B. 图鉴/生涯计数
`trashBottle`、`trashCan`、`trashBag`、`trashDrift`、`xiaMeet`、`xiaRareMeet`、`cleanupTotal`
### C. 潮涌技能等级
`skBoost`、`skSplit`、`skMagnet`、`skBuoy`、`skDrop`、`skExplosion`
### D. 潮涌体力与广告计数
`tideStamina`、`tideStaminaAt`、`tideStaminaVideoUsed`、`tideStaminaVideoDay`

## 必须落地的改动

### 1. 镜像键与写入
- 沿用 `sb_` 前缀新增镜像键（参照现有 `sb_drops / sb_depth / sb_risen / sb_clear` 风格）。
- **镜像写入放在 `Flush` / `WriteRaw` 的 `_writeBlocked` 保护判断之前，无条件写 PlayerPrefs**：即使主档被保护不覆盖，镜像也要更新成当前可信值，作为最后兜底。写成功后 `PlayerPrefs.Save()`。
- 现有深度镜像（`PrefDepth/PrefRisen/PrefClear`）逻辑保留，不要破坏其 `_depthTrusted` 语义。

### 2. 恢复链路（独立方法，不混进深度镜像）
- 新增独立的 `RestorePrefsMirror(SaveData d)`：只在 JSON 主档 **Missing / Failed / 保护模式** 时调用，把镜像里有值的字段回填到 `d`；镜像无该键则保留默认/迁移值。
- **不要**把标记/计数恢复塞进现有 `TryRestoreMirror`（它的返回值控制 `_depthTrusted`，混入标记会误开深度回写）。
- JSON 为 **Ok**（含 `.bak` 恢复成功）时以 JSON 为准，不被镜像覆盖。

### 3. 老档一次性推断（latch，只推一次）
- 用 `sb_mark_migrated` 做一次性 latch；未迁移过才跑 `TryInferLegacyMarkersOnce(d)`：
  - 满足 `cleanupTotal>0 || droplet>0 || clearCount>0 || totalRisenM>10 || trashBottle/Can/Bag/Drift>0 || xiaMeet>0` 时，把 `guideDone / firstTrashToast / tideStartGuideDone` 置 1；
  - 满足 `cleanupTotal>=TideUnlockDrops || droplet>=TideUnlockDrops` 时，`tideUnlockToast=1`；
  - `firstXiaToast` 仅在 `xiaMeet>0` 时置 1（保守：微信端 xiaMeet 随 JSON 丢失时这张卡允许多播一次，接受一次性代价）。
- 所有读档路径（Ok / `.bak` 恢复 / Missing / 保护分支）统一执行：`TryInferLegacyMarkersOnce` → `RestorePrefsMirror` → 写镜像；有变化则 `_dirty=true`。

### 4. Mark* 方法与落盘
- 现有 `MarkFirstTrashToastDone / MarkFirstXiaToastDone / MarkTideUnlockToastDone / MarkRankUnlockToastDone / MarkTideStartGuideDone / MarkGuideDone`：置位后先 `_dirty=true` 再 `Flush`（若已是 1 则提前返回，维持现状）。
- 任何运行时回写这些字段的入口（图鉴收集、技能升级、体力消耗/恢复、广告计数）最终都要经 `_data` 走现有 `_dirty + Flush`，确保镜像同步。

### 5. 完整性判断与重置
- `LooksLikeCompleteJson`（或等价的 JSON 完整性校验）至少要求包含 `"version"` 字段，避免截断 JSON 被宽松解析成默认档。
- `ResetProgress()` 里清空本次新增的所有 `sb_` 镜像键（含 `sb_mark_migrated` 之外的业务镜像），并保持深度/水滴镜像一并清空；`sb_mark_migrated` 按其语义处理（重置后重新允许推断）。
- 镜像回填的值仍走现有 `Clamp`（等级 1–MaxLevel、体力 0–Max、计数非负、NaN/Inf 兜底）。

## 硬约束 / 验收标准
- 只改上面列的文件；不许重构无关代码、不动玩法/数值/音频/美术/UI 表现。
- 编译 **0 error CS**，**0 新增 warning CS**（存量豁免：`TideWellPreview.cs` CS0162/CS0414、CS0649；`WxEditor` CS0414，以改动前基线为准）。
- 新增字段必须能被旧档反序列化（缺省走默认）；镜像键不进 JSON、不参与 checksum。
- 不保存场景、不进 Play、不跑烘焙/打包、不提交 git。
- 完成后在 `Docs/工程工作记录.md` 追加一条：日期、主题、涉及文件、改动要点、验证状态（编译结果 + 待实机验收项）。
- 回传：改了哪些文件/方法、镜像字段清单、恢复优先级、编译结果、遗留风险、需要实机观察的点。
