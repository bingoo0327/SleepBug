# CC 任务：上浮/反应动画期间长按挂起，播完接续长按蓄力

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景与问题
主玩法点一下（短按）走 Charge 蓄力 → Up 上浮一段。真机反馈：**这段动画播放过程中如果用户按住（想长按蓄力），当前按压没有反应**——意图被吞，或被改成续接一段短按上浮 / 重开蓄力，长按意图丢失。

用户已拍板口径（三项，勿改）：
1. **三段动画统一挂起**：Charge 蓄力段、Up 上浮段、Reaction 点戳反应段（Idle2/Idle3）期间按下并保持，都挂起长按意图，等当前动画播完回到 Idle 后接续长按蓄力。
2. **动画播完才开始计蓄力**：挂起这段时间不计蓄力时长、不做蓄力形变、不冒海雪、不置 HoldAnim；蓄力计时/形变/蓄满判定一律从接续进入 Charge 这一刻起算。
3. **ChainRise 替换为长按挂起**：Up 中再按不再续接一段短按上浮，改为挂起长按。

## 现状代码位置（已核对，勿臆测别处）
- `Assets\Scripts\View\JellyViewController.cs`
  - `enum Phase { Idle, Charge, Up, Reaction }`；入口 `BeginHold(Vector3)` / `ReleaseHold()` / `TryClick` / `CancelPress()` / `TryPlayReaction()`。
  - `BeginHold`：Up 中走 `ChainRise`（续接短按一段）；Charge / 融合中走 `RestartPulse`（重开蓄力）；开头 0.25s `ChargeRestartLock` 忽略再点。
  - `CanAcceptClick()`：Reaction 态返回 false（按压被吞）；Up 全程可打断；Charge/融合过 0.25s 可重开。
  - 蓄力：`TickHold()`（海雪、`_holdCharged` 蓄满判定）、`TickHoldDeform()`（压缩/下沉/歪头形变）、`ReleaseHold()` 按 `_holdCharged` 决定 1 倍 / 3 倍。
  - 动画同步：`SyncPhaseFromAnimator()`；收尾 `FinishRise()` 回 Idle；反应动画由动画机自动回 Idle。
  - 重置路径：`Spawn()` / `PlayAmbientIdle()` / `RespawnEquipped()` / `CancelPress()` / `OnDestroy()`。
- `Assets\Scripts\Core\InputHandler.cs`
  - down 帧：`TryPlayReaction()` 反应失败后 `BeginHold()`，返回 true 置 `_jellyStarted=true`；up 帧 / 连续丢 3 帧松手调 `ReleaseHold()`；滑到收集物调 `CancelPress()`。
  - 面板打开（Settings/MorphShop/SignIn/Rank/SurfaceWonder/TideSession/Bootstrap 等）时整段输入直接 return。

## 改动要求

### 1. 新增「挂起长按」意图（Jelly 状态机层）
- 在 `BeginHold` 中：当当前 Phase 为 `Charge` / `Up` / `Reaction`（非 Idle）且手指按下时，**记录挂起意图**（按下标志 + 按下位置），不再走 `ChainRise`、不再走 `RestartPulse`，也不静默吞掉。
- 挂起期间：
  - 不推进蓄力计时（`_pressAt` / `_chargeFreezeAt` / `_holdCharged` 不参与挂起段）；
  - 不写蓄力形变（`TickHoldDeform` 在挂起态走回正分支，不压缩/下沉/歪头）；
  - 不冒海雪（`BeginHoldEmit` 不触发）；
  - 不置 `HoldParam` 为 true；
  - 本次挂起不产生位移、不收深度。
- 挂起期间若动画自然播完回到 Idle，且挂起标志仍有效（手指没松）：**自动接续正常 Idle 分支的按压流程**（等同这时才调用一次 `BeginHold` 的 Idle 路径：置 `_pendingCharge`、进 Charge，蓄力计时/形变/海雪/3 倍判定从接续这一刻起算）。接续触发点放在 `SyncPhaseFromAnimator` / `FinishRise` 回到 Idle 的时机，确保 Reaction 播完回 Idle 也能接续。

### 2. 挂起期间松手：清意图、不收深度
- 挂起态下 `ReleaseHold()`：清挂起标志，不接续、不收深度（返回 0），不产生上浮。
- 挂起期间滑到收集物（`CancelPress`）：一并清掉挂起意图。

### 3. 移除/停用 ChainRise 续接短按
- Up 段按压改走挂起；`ChainRise` 这条「续接一段短按上浮」路径在主玩法按压链路里停用（方法可保留仅供别处调用；若仅此处调用，按最小改动停用即可，不要连带清理无关代码）。
- Charge 段按压同样改走挂起，不再 `RestartPulse` 重开蓄力。

### 4. 输入层配合（InputHandler）
- down 帧按压被挂起（Jelly 仍持有本段手势）时，`_jellyStarted` 要置 true，保证 up 帧能走到 Jelly 清挂起意图，不残留挂起态。
- 挂起态在松手/丢帧兜底/滑收集物时都要被清掉，不跨段残留。
- 面板打开等输入屏蔽场景：不接续、不推进挂起。

### 5. 重置路径
- `Spawn` / `PlayAmbientIdle` / `RespawnEquipped` / `CancelPress` / `OnDestroy` 等重置路径，一并清掉挂起标志与相关临时量，避免上一局残留。

## 允许改的文件
- `Assets\Scripts\View\JellyViewController.cs`
- `Assets\Scripts\Core\InputHandler.cs`

除此之外不改其他脚本；如发现必须动的第三处，先在工作记录里写明原因，不要顺手改。

## 验收标准（缺一项不算完成）
1. Unity 编译 0 个 `error CS`；不引入新的编译警告（既有 8 条无关 warning 不增不减）。
2. 行为符合背景三项拍板口径：三段挂起、播完才计蓄力、ChainRise 替换为挂起。
3. 工作记录写入工程 `Docs\工程工作记录.md`：逐条写清「改了什么、在哪个路径、能否回滚」，并注明挂起接续的触发时机与松手/滑收集物的清理路径。
4. 不进 Play 截图、不做 UI 实机验收（由用户真机验）。

## 禁止项
- 不改音效、不改 AnimationClip / Animator Controller、不改任何 UI 布局字号间距配色。
- 不动榜单、云函数、存档结构、其他玩法脚本。
- 不重构无关代码、不改名公共接口、不挪动文件。
- 不换模型；默认 deepseek-flash。
