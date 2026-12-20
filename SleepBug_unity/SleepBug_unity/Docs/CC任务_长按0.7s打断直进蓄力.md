# CC 任务 · 长按 0.7s 打断当前动画直进蓄力（全权落地，#316）

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许修改的精确文件
- `Assets/Scripts/View/JellyViewController.cs`（仅本文件）
- 必要时 `Assets/Scripts/Core/InputHandler.cs`（仅当打断触发必须从输入层补信号；优先不动）

## 背景：现有状态机与问题
主玩法按压状态在 `JellyViewController`，`InputHandler` 只分发 down/held/up。

**按下 `BeginHold(screenPos)` 三个分支**：
1. `Phase.Up && _upStarted`：`ChainRise` 重播一段 Up，置 `_upReplayPress=true`、`_pressAt=Time.time`；
2. `Phase != Idle`（Charge/Reaction 等）：置 `_holdSuspended=true` 挂起；
3. `Phase.Idle`：`ArmIdlePress` 直接进蓄力。

**现有挂起/接续逻辑**：
- `TickHold()`：`_upReplayPress` 时按住超过 `UpReplayTapWindow=HoldGrace=0.2s` 就 `SuspendUpReplayPress()` 转挂起；挂起后等当前动画**自然播完**回 Idle，`FinishRise → TryResumeSuspendedPress → ArmIdlePress` 才接续蓄力；期间不计时、不形变、不冒海雪。
- `_holdSuspended` 同样等动画自然播完回 Idle 再接续。

**用户不满意的点**：连点过程中插入长按，要等上一段动画播完才接蓄力，等待/打断时间长，节奏拖、跟手差。

## 目标行为（用户原话口径）
连点过程中再按一下，**按住满 0.7 秒**判定为长按；一旦判定长按，**立即打断当前正在播放的动画**，切到蓄力（Charge），不再等上一段播完。蓄力三档计时从打断进 Charge 这一刻重新起算，缩短玩家操作被打断/等待的时间。

## 最小改动清单（按现有状态机落地，CC 可择优实现）

### 1. 新增长按打断阈值常量
- 在 `HoldGrace / UpReplayTapWindow` 附近新增 `public const float HoldInterruptSec = 0.7f;`（0.7 秒判定长按）。
- 保留现有 0.2s 短按窗口用于区分短按/长按；不要把 `HoldGrace` 直接改成 0.7s。

### 2. Up 重播态：满 0.7s 直接打断进 Charge，不再转挂起等播完
- 现状 `TickHold()` 中 `_upReplayPress` 分支：超 `UpReplayTapWindow` 调 `SuspendUpReplayPress()` 转挂起。
- 改为：按住达到 `HoldInterruptSec` 时，直接打断当前重播的 Up，进入 Charge（可复用 `RestartPulse` 思路：当前实例位置记为新起点 `_basePos`、`EndRise/EndHoldParticles`、`StopAnimSfx`、`CrossFadeInFixedTime("Charge", RestartBlend, 0, 0f)`）；进入 Charge 后从这一刻起算三档。
- 打断前若短于 0.7s 松手，仍走原短按收尾，不打断。

### 3. 挂起态（`_holdSuspended`）：满 0.7s 直接打断当前动画进 Charge
- 现状 `_holdSuspended` 等动画自然播完回 Idle 再接续。
- 改为：挂起期间按住达到 `HoldInterruptSec` 时，直接打断当前正在播的动画进 Charge，不等自然播完；进 Charge 后重置蓄力计时/形变/海雪/档位。

### 4. 进 Charge 时重置蓄力状态
- 打断进 Charge 时沿用 `ResetHoldTimingOnChargeEntry` 的语义：`_pressAt=Time.time`、`ResetChargeTier()`、`_holdEmitting/_holdDeformT/_holdSquash/_holdSink/_holdSinkT` 归零，避免把打断前 Up/反应/挂起阶段的时间计入档位。
- 三档判定（1/2/3s）仍从进 Charge 这一刻起算，档位时长/倍率/嘟音规则不变。

## 必须保留的既有分流（#309/#310/#311，不得回退）
- **Charge 态本身就在蓄力**：玩家在 Charge 中再按，不重开蓄力、不打断自己；`ChargeRestartLock=0.25s` 忽略再点的语义保留。
- **短按（< 0.7s）松手**：仍按原短按 1 倍收尾，行为不变。
- **面板/弹窗屏蔽输入**：`SettingsPanel/MorphShopPanel/SignInPanel/RankPanel/SurfaceWonder/TideSession/BootstrapCover/BootstrapLoading` 打开时，仍丢弃挂起意图（`ClearSuspendedPress`），不接续、不打断当前动画。
- 挂起意图被清掉后，不残留 `_pressAt`/档位/形变状态。

## 验收标准
- 编译 0 error（`Assembly-CSharp.csproj`）；既有 CS0649 等保留 warning 原样，不新增 error/warning。
- Up 中长按满 0.7s：立即打断当前 Up 进蓄力，不等 Up 播完；挂起场景同理。
- 短按松手、Charge 中连点不重开、面板屏蔽丢弃挂起，三项行为与现状一致。
- 进 Charge 后三档从这一刻起算，不把打断前时间计入档位。
- CC 在工程 `Docs\工程工作记录.md` 追加本次改动记录（文件/方法/改动点/编译结果）。

## 禁止项
- 不改三档时长（1/2/3s）、倍率（1/2/3/4）、嘟音音高与素材文件。
- 不改总榜/存档口径、不改玩法水滴获取消耗。
- 不动 UI 排版、其他音频链路；不重构无关文件，不顺手扩展范围。
- 不进 Play 截图、不做 UI 实机验收。
