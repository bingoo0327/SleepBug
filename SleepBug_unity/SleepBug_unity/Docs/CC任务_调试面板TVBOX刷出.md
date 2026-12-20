# CC 任务：开启调试面板 + 面板内补「试用电视 / 奖励箱」手动刷出按钮

## 背景与现状

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，微信小游戏）。
- 调试面板：`Assets/Scripts/View/SleepBugDebugHud.cs`。仅在定义脚本宏 `SLEEPBUG_DEV` 时由 `Assets/Scripts/Core/DeepSeaBootstrap.cs` 挂载（见 L78、L92-96、L114-116）；当前工程该宏未注入，编辑器 Play 看不到调试面板。左上角「调试」按钮与 F1 展开逻辑已存在。
- 两个漂浮物 Spawner：
  - 试用电视：`Assets/Scripts/View/TrialBubbleSpawner.cs`（内部 `Spawn(Camera cam)` 私有，无公开强制刷出入口）。
  - 奖励箱：`Assets/Scripts/View/RewardBoxSpawner.cs`（内部 `Spawn(Camera cam)` 私有，无公开强制刷出入口）。
- 面板现有调试触发均走 `FindObjectOfType` 取 Spawner 再调其方法（参照 `EnsureTrash` / `EnsureXia`）。

## 目标

1. 在当前编辑器会话开启调试面板（注入 `SLEEPBUG_DEV` 宏），让 `SleepBugDebugHud` 被挂载、左上角「调试」按钮与 F1 可展开。
2. 调试面板新增两个按钮：**「刷出试用电视」**、**「刷出奖励箱」**，强制触发对应 Spawner 刷出一只，绕过刷新间隔 / 冷却 / 同屏限制；不打断正在进行的广告或试用。

## 允许改动的文件

- `Assets/Scripts/View/TrialBubbleSpawner.cs`
- `Assets/Scripts/View/RewardBoxSpawner.cs`
- `Assets/Scripts/View/SleepBugDebugHud.cs`
- 必要时 `Assets/Scripts/Editor/SleepBugBuild.cs`：补一个可复用的「注入 / 移除 SLEEPBUG_DEV」开关方法（参照其中现有私有 `EnsureScriptingDefine`）；**不得破坏 `BuildWeChatMinigame` 正式包不注入该宏的现状**。
- 除此之外不许改任何其他文件；不重构无关逻辑。

## 具体要求

### 1. 两个 Spawner 各加公开强制刷出方法

方法名统一为 `DebugForceSpawn()`：

- 内部调现有私有 `Spawn(Camera.main)`；若场上已有活体，先 `Recycle()` 回收再刷。
- **试用电视**：若 `MorphShop.IsTrialActive` 为真（试用进行中），本次不重复刷，仅 `Debug.Log` 提示即可，**不得打断当前试用**。
- **奖励箱**：若 `SleepBugAd.Busy` 为真（广告播放中），本次不重复刷，仅 `Debug.Log` 提示即可，**不得打断当前广告**。
- 绕过刷新间隔 / 随机冷却；**不要改动**自动刷新节奏、开奖概率、漂移 / 下沉 / 回收参数、`TapRadiusPx`、模型与预制体、材质。

### 2. 调试面板补两个按钮

- `SleepBugDebugHud` 新增字段 `_trialBubble`（`TrialBubbleSpawner`）、`_rewardBox`（`RewardBoxSpawner`），并加 `Ensure` 方法用 `FindObjectOfType` 按需获取（写法参照 `EnsureTrash` / `EnsureXia`）。
- 面板内新增一组小标题「漂浮广告物」，下方两个按钮：
  - 「刷出试用电视」→ 取到 `_trialBubble` 后调 `DebugForceSpawn()`；
  - 「刷出奖励箱」→ 取到 `_rewardBox` 后调 `DebugForceSpawn()`。
- 按钮点击播 `SleepBugAudio.I?.Ui()`；找不到对应 Spawner 时 `Debug.LogWarning` 兜底，不抛空引用。
- 按钮排布 / 样式沿用面板现有 `MakeButton` 口径，塞进现有可滚动 Content。

### 3. 开启调试面板（注入宏）

- 在**当前编辑器会话** WebGL 平台的 Scripting Define Symbols 注入 `SLEEPBUG_DEV`（参照 `SleepBugBuild.EnsureScriptingDefine(BuildTargetGroup.WebGL, "SLEEPBUG_DEV")`），使 `DeepSeaBootstrap` 挂载 `SleepBugDebugHud`。
- 正式包构建 `BuildWeChatMinigame` 仍**不得**注入该宏（保持现状：正式包左上角不出现调试面板）；不要把调试入口做成正式包可见。

## 验收标准（缺一项不算完成）

- Unity 工程编译 **0 error**（存量 warning 可保留，不新增 error）。
- 两个强制刷出按钮路径可用：命中刷出；占用中（试用进行中 / 广告播放中）不重复刷且不打断。
- 在 `Docs/工程工作记录.md` 末尾追加一条简短记录：日期（2026-12-12）+ 主题 + 涉及文件 + 要点 + 验证状态。
- **不要** git 提交、不要打包导出、不要进 Play 截图；面板布局、按钮手感与刷出表现由用户在 Unity 里验收。

## 禁区

- 不顺手扩展任务、不重构无关文件、不改其他广告位与玩法数值。
- 不改 Spawner 的自动刷新节奏、概率、漂移 / 回收参数与视觉资产。
- 不新增对第三方 SDK 的直接调用，广告一律走 `SleepBugAd`。
