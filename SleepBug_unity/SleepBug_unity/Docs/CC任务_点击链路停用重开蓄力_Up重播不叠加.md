# CC 任务：点击链路停用「重开蓄力」，Up 段改为重播一段且不叠加累计

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
主玩法短按走 Charge→Up。上一轮已把按压链路（`BeginHold`）在非 Idle 态改为挂起长按；但点击链路 `TryClick` 仍保留两条旧逻辑：Up 段调 `ChainRise` 续接上浮、Charge/融合段调 `RestartPulse` 重开蓄力。真机反馈连续点击会出现一段接一段往上叠的上浮观感。用户拍板本轮口径：

1. **Charge 蓄力段再点击：去掉「重开蓄力」**，不再 `RestartPulse`；本次点击忽略，等回到 Idle 再响应。
2. **Up 上浮段再点击：重播一段 Up**，以当前实时位置为起点重走完整一段曲线，**不叠加累计**：不补旧段剩余位移、不把多段距离累加，重复点击不会出现旧版一段叠一段往上飞的情况。
3. **Reaction 反应段**：沿用现状，点击不响应。

## 现状代码位置（已核对，勿臆测别处）
- `Assets\Scripts\View\JellyViewController.cs`
  - `TryClick(Vector3)`：Up+`_upStarted` → `ChainRise`；Charge/`_interruptBlend` → `RestartPulse`；Idle → 置 `_pendingCharge`。
  - `RestartPulse()`：Charge 段重开蓄力（融合回 Charge、重播 Charge 动画/音效）。
  - `ChainRise()`：Up 段以当前位置为起点续接一段短按上浮；`ReplayUpAnim()` 重播 Up 第 0 帧。
  - 按压链路 `BeginHold` 上一轮已改为非 Idle 挂起（`_holdSuspended` 等），**本轮不要改动挂起逻辑**。
  - 外部调用：`TryClick()` 无其他脚本调用；`TapPulse()`/`CanPlayPulse()`/`TryBeginHold()` 为保留接口，维持转发关系不删。

## 改动要求

### 1. 停用 Charge 段「重开蓄力」
- `TryClick` 中 `_phase == Phase.Charge || _interruptBlend` 分支：不再调 `RestartPulse`，本次点击直接忽略（返回 false 或不产生任何蓄力/动画/音效/位移）。
- `RestartPulse` 方法体可保留（避免反射/旧引用报错），但 `TryClick` 不再调用；如确认无其他调用，按最小改动保留方法即可，不要连带清理无关代码。
- 同步收敛 `CanAcceptClick()`：Charge/融合段不再对点击放行（避免 0.25s lock 后又被视作可点）；Reaction 段维持 false。Up 段放行是为了重播。

### 2. Up 段重播一段，不叠加累计
- Up 中再点走重播（现有 `ChainRise` 路径校准即可），规则：
  1. **起点重置为当前实时位置**：`_basePos`、`_riseFrom` 都取当前实例位置；`_riseTo = 当前位置 + Vector3.up * RiseMeters`（短按 1 倍，`_longRise=false`、`_riseMul=1`，不触发长按 3 倍）。
  2. **曲线从头重播**：`_riseT=0`、`_riseDur=RiseDuration`、`_bubbleTrailAcc=0`；动画机 `ReplayUpAnim()` 从 Up 第 0 帧重播；Up 音效/海雪按现有重播方式触发，不与上一段叠成爆音。
  3. **不补旧段、不累计多段**：不保留上一段 `_riseFrom/_riseTo` 的未走完位移；每次重播只走当前这一段，不把前一段剩余距离补算进来；重复点击不得让总高度呈现多段叠加的累积上浮。
  4. 朝向（`_riseYawFrom/_riseYawTo`）维持现有短按 ±30° 随机规则。

### 3. 不改动的范围
- 按压挂起链路（`BeginHold`/`TryResumeSuspendedPress`/`ClearSuspendedState`/`ClearSuspendedPress`/`ReleaseHold` 挂起分支）保持上一轮现状。
- 不动音效、动画 clip、Animator Controller、UI 布局/字号/间距/配色。
- 不动 `InputHandler.cs`、榜单、云函数、存档结构与其他玩法脚本。

## 允许改的文件
- `Assets\Scripts\View\JellyViewController.cs`

如发现必须动的第二处，先在工作记录写明原因，不要顺手改。

## 验收标准（缺一项不算完成）
1. Unity 编译 0 个 `error CS`；不引入新的编译警告（既有无关 warning 不增不减）。
2. 行为符合三项口径：Charge 段点击不重开蓄力；Up 段重播一段、起点当前位置、不补旧段不累计；Reaction 不响应。
3. 工作记录写入工程 `Docs\工程工作记录.md`：逐条写清「改了什么、在哪个路径、能否回滚」，并注明重播位移口径（起点/目标/不叠加）。
4. 不进 Play 截图、不做 UI 实机验收（由用户真机验）。

## 禁止项
- 不重构无关代码、不改名公共接口、不挪动文件。
- 不新增音频素材、不改动画状态机。
- 不换模型；默认 deepseek-flash。
