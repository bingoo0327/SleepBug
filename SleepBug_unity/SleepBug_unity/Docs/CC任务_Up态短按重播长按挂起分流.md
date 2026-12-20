# CC 任务：Up 态按压分流——短按重播一段，长按挂起接续蓄力

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
上一轮把 `BeginHold` 在非 Idle 态一律改为挂起长按意图；重播一段 Up 的逻辑只挂在 `TryClick → ChainRise`，而真机按压走的是 `BeginHold`，导致 Up 态连点重播根本进不来，连续点击接不上 Up 动画。

用户已拍板口径：
1. **Up 态按下先重播一段 Up**（短按语义），位移沿用「当前位置重走一段、不叠加累计」。
2. **快松 = 短按**：按短按 1 倍距离收尾，不触发长按 3 倍。
3. **按住超过短按窗口 = 长按**：转入挂起，等当前动画播完回 Idle 后接续正常蓄力（沿用现有挂起接续逻辑）。
4. Charge 蓄力段、Reaction 反应段维持现状挂起，本轮不重播、不重开蓄力。

## 现状代码位置（已核对，勿臆测别处）
- `Assets\Scripts\View\JellyViewController.cs`
  - `BeginHold(Vector3)`：`_phase != Phase.Idle` 时整段走挂起（`_holdSuspended`/`_suspendScreenPos`/`_fingerDown` 等），Up 态也被挂起，没调 `ChainRise`。
  - `ChainRise(Vector3)`：Up 重播实现——起点=当前实例位置，`_riseFrom=_basePos=当前位置`，`_riseTo=当前位置+RiseMeters`，`_riseT=0` 重播曲线，`ReplayUpAnim()` 重播动画，`_longRise=false/_riseMul=1`，不补旧段、不累加。
  - 挂起接续：`TryResumeSuspendedPress()`（回 Idle 后 `ArmIdlePress` 接续）；`ClearSuspendedState()`/`ClearSuspendedPress()`；`ReleaseHold()` 挂起分支清意图返回 0。
  - 按压开工：`ArmIdlePress()`；蓄力计时 `_pressAt`/`_chargeFreezeAt`/`_holdCharged`；短按窗口参照现有 `HoldGrace`。
  - `TryClick(Vector3)`：Up 态已调 `ChainRise` 重播，保留该入口不动。
- `Assets\Scripts\Core\InputHandler.cs`：down 帧调 `BeginHold`，up 帧/丢帧兜底调 `ReleaseHold`，滑收集物调 `CancelPress`。本轮不改 InputHandler。

## 改动要求

### 1. BeginHold 的 Up 态分支：先重播，再按长短按分流
- 当 `_phase == Phase.Up && _upStarted`：
  1. 先调 `ChainRise(screenPos)` 重播一段（沿用现有位移口径，不叠加）；重播成功后置按压状态（`_fingerDown=true` 等，参照 `ArmIdlePress` 的按压标记，避免松手/丢帧兜底漏清）。
  2. **短按**：手指快松，`ReleaseHold` 按现有短按逻辑返回 1 倍米数（`_riseMul=1`，不进 3 倍）。
  3. **长按转挂起**：按住超过短按窗口（参照现有 `HoldGrace`/蓄力节奏，由你按手感定）仍未松，转入现有挂起流程：记 `_holdSuspended`/`_suspendScreenPos`，回 Idle 后由 `TryResumeSuspendedPress` 接续正常蓄力；挂起段不计蓄力形变、不冒海雪。
  4. 重播段内不另做蓄力压缩/下沉形变、不置 `HoldParam=true`；若已转挂起，按现有挂起分支规则走。

### 2. 其他非 Idle 态维持现状
- `Charge`/`_interruptBlend`：仍挂起，不重开蓄力、不重播；Reaction：仍不响应。
- 不要在本轮恢复 `RestartPulse` 调用。

### 3. 状态清理与边界
- 重播后若滑到收集物、`CancelPress`、重开角色/回待机/销毁等路径，按压与挂起标记一并清掉，不跨段残留。
- `ReleaseHold`：短按重播收尾返回短按米数；挂起分支维持返回 0、不收深度。
- 连点场景：每段 down/up 成对；上一次手指抬起后 `_fingerDown` 复位，下一次按下才能再次重播，不要被开头 `_fingerDown` 拦截误挡住正常连点。

### 4. 不改范围
- 不动 `TryClick`/`ChainRise` 现有位移与动画重播实现；不动挂起接续的总体流程。
- 不改音效、动画 clip、Animator Controller、UI 布局/字号/间距/配色；不动 InputHandler、榜单、云函数、存档结构与其他玩法脚本。

## 允许改的文件
- `Assets\Scripts\View\JellyViewController.cs`

如发现必须动的第二处，先在工作记录写明原因，不要顺手改。

## 验收标准（缺一项不算完成）
1. Unity 编译 0 个 `error CS`；不引入新的编译警告（既有无关 warning 不增不减）。
2. 行为符合口径：Up 态按下先重播一段；快松短按 1 倍；按住超窗口转挂起、播完接续蓄力；Charge/Reaction 不重播不重开。
3. 工作记录写入工程 `Docs\工程工作记录.md`：逐条写清「改了什么、在哪个路径、能否回滚」，并注明短按/长按分流窗口与重播位移口径。
4. 不进 Play 截图、不做 UI 实机验收（由用户真机验）。

## 禁止项
- 不重构无关代码、不改名公共接口、不挪动文件。
- 不新增音频素材、不改动画状态机。
- 不换模型；默认 deepseek-flash。
