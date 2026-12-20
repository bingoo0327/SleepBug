# CC 任务：上移过程中点水母本体，打断上浮并播反应待机（交 CC）

## 一、背景与目标

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 现状：连续点场景空白（非水母、非收集物、非 UI）水母上移；上移（Up）过程中若点到水母本体，`TryPlayReaction()` 只在 Idle 态生效，返回 false 后落到 `BeginHold` → `ChainRise` 续接一段上浮，点本体仍然继续上移。
- 目标：**Up 上浮过程中点到水母本体** → 立即打断当前上浮、位移停在当前位置，随机播放反应待机（Idle2 / Idle3）；本次手势不再续接蓄力/上浮。点场景空白维持现有连续点击上移，收集物与 UI 入口判定不变。

## 二、现状（已勘查，直接采信）

### 文件：`Assets/Scripts/Core/InputHandler.cs`
- `down` 分支：先 `HitsCollectable`（垃圾/小虾/气泡/奖励箱）；否则 `HitsJellyBody(_pressScreen)` 命中本体 → `_jelly.TryPlayReaction()`；未反应再 `_jelly.BeginHold(_pressScreen)` 进入蓄力。
- `HitsJellyBody` 用合并 Renderer 世界包围盒 + 相机射线判定，角色无 Collider，不要改 Prefab 加碰撞体。

### 文件：`Assets/Scripts/View/JellyViewController.cs`
- 相位 `Phase { Idle, Charge, Up, Reaction }`；`_phase` 记录当前态。
- 现有反应入口 `TryPlayReaction()`：仅 `_phase == Phase.Idle` 才执行；随机选 `ReactionStates = { "Idle2", "Idle3" }`，`HasState` 校验后 `CrossFadeInFixedTime`，播 `PlayReaction`，Idle3 额外 `ShowAlertMark` + `PlayUiAlert`。形态缺该态返回 false。
- 上浮状态量：`_upStarted`、`_riseFrom/_riseTo/_riseT/_riseDur`、`_longRise`、`_basePos`、`_riseMul`；挂起/长按量：`_holdSuspended`、`_suspendScreenPos`、`_holdResumePending`、`_upReplayPress`、`_upReplayScreenPos`、`_fingerDown`、`_holding`、`_pendingCharge`、`_chargeTier`。
- 停上浮/收尾可参照 `CancelPress()`、`ClearSuspendedState()`、`FinishRise()` 的清理项：海雪 `_snow.EndRise()`、蓄力粒子 `EndHoldParticles()`、音效 `StopAnimSfx()`、尾迹累计、`SetHold(false)`。
- 反应播完由 `SyncPhaseFromAnimator()` 识别 Idle2/Idle3 → 置 `Phase.Reaction`，回到 Idle 自然恢复；`CanAcceptClick()` 在 Reaction 态不响应上游点击。

## 三、落地要求

### 1. `JellyViewController.cs`：新增打断式反应入口

新增 `public bool TryPlayReactionInterrupt()`（命名可按现有风格调整）：
- `_instance == null` 或无 Animator/Controller → 返回 false。
- **当前 Idle**：直接复用现有 `TryPlayReaction()` 逻辑返回其结果。
- **当前 Charge / Up**（上浮或蓄力进行中）：
  1. 先选反应态：`ReactionStates` 随机取一条，`HasState` 校验；两条都不存在则返回 false，不打断、维持现状。
  2. 停上浮与蓄力：
     - `_basePos = _instance.transform.position`（当前位置作为新基准，不瞬移、不补完未走位移、不回退）；
     - 清 `_upStarted/_pendingCharge/_holding/_fingerDown/_upReplayPress/_upReplayScreenPos/_holdSuspended/_suspendScreenPos/_holdResumePending/_interruptBlend/_idleHandoff`；
     - 复位蓄力档位/形变/海雪/尾迹：`ResetChargeTier()`、`_holdDeformT=0`、`_holdSquash=0`、`_holdSink=0`、`_holdSinkT=0`、`_bubbleTrailAcc=0`；
     - `_snow?.EndRise()`、`EndHoldParticles()`、`SleepBugAudio.I?.StopAnimSfx()`、`SetHold(false)`。
  3. 切入反应：`_phase = Phase.Reaction`；`_anim.ResetTrigger(GoParam)`；`CrossFadeInFixedTime(state, ReactionBlend, 0, 0f)`；播 `PlayReaction(_form.Id)`；Idle3 走现有 `ShowAlertMark()` + `PlayUiAlert()`。
  4. 返回 true。
- 反应回 Idle 后恢复可点；**不要**在打断时续接挂起的长按意图。

### 2. `InputHandler.cs`：本体命中走打断入口

- `down` 分支：本体命中时调用新打断入口替换现有 `TryPlayReaction()`；返回 true 视为 `reacted`，本次手势不再 `BeginHold`、不置 `_jellyStarted`。
- 空白点按、收集物收集、UI/面板屏蔽逻辑维持现状不动。

## 四、边界与约束

- 本次只要求 **Up 上浮过程**点本体打断；Charge 蓄力中点本体的行为维持现状（不打断蓄力）。若验收后要 Charge 也打断，另立任务。
- 不改深度数值、三档蓄力倍率/时长、收集物命中、相机跟随、动画 clip 与 Controller、Prefab 美术。
- 不新造待机动画：现有每形态 3 条待机（Idle/Idle2/Idle3），反应只在 Idle2/Idle3 中随机。
- 不顺手重构无关文件；不进 Play、不出包、不截图、不上传发布、不 git 提交。
- 编译：`dotnet build Assembly-CSharp.csproj` 0 error；既有 warning 不新增。
- 完成后在工程台账 `Docs/工程工作记录.md` 追加本次小节：改动文件、新增方法签名、打断清理项、边界口径、编译结果。
