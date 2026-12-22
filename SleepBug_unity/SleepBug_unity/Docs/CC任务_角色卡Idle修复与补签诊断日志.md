# CC 任务：修复「角色偶发卡 Idle」+「补签链路诊断日志」（全权模式，编译通过）

## 0. 总约束（两块都适用）

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 分工：你只改代码、保证编译通过并写工作记录；**不跑 Unity、不出包、不执行 git、不进 Play 截图、不真机验收**。
- 不顺手扩展：不动广告位配置、签到/榜单/音乐/潮涌井等其它模块，不改手感时长/倍率/概率等数值常量，不改任何 `.controller` / Prefab / 场景 / 素材 / 音效 / `.meta`。
- 编译：改完自行编译，要求 **0 error**；既有 warning 原样保留，不新增 warning。
- 工作记录：在 `Docs/工程工作记录.md` 末尾按既有格式追加一条（日期标题、涉及文件、改动要点、编译状态、未执行项）。
- 日志里不得打印 secret_key / 凭据 / token。

---

## A. 修复：偶发「点上浮角色卡住一直放 Idle」（主改 `JellyViewController.cs`）

### 背景（只读排查已定位，高置信主因）

Charge 中 `CancelPress()`（手指滑到/松在收集物）后，Animator CrossFade 回 Idle，过渡期间 `SyncPhaseFromAnimator()` 见当前状态仍是源状态 Charge，又把刚被 CancelPress 设成 Idle 的 `_phase` 写回 Charge；「保住 SetTrigger(Go) 后那一帧 Idle」的豁免无条件放过 Charge 且无超时回收，最终永久停在 `_phase=Charge` + Animator `Idle`，后续点击被 `CanAcceptClick()` 挡掉。切角色重建 Animator 复位全部标志才恢复。

相关文件：`Assets/Scripts/View/JellyViewController.cs`（主）；`Assets/Scripts/Core/InputHandler.cs`（仅在确有必要时配合）。

### 必改项（P0）

1. **取消回 Idle 防回写**：`CancelPress()` 路径进入回 Idle 过渡时，置一个「正在回 Idle」标志（如 `_cancellingToIdle`）；`SyncPhaseFromAnimator()` 在该标志期间，不得把 `inCharge/inUp` 回写成 Charge/Up；Animator 稳定在 Idle 后清除该标志。
2. **超时兜底**：给上述回 Idle 加约 0.3s 超时兜底——超时后 `_anim.Play("Idle", 0, 0)`、复位 `_phase=Idle` 并清相关过渡/挂起标志，避免永久失配。
3. **Charge 保护加期限**：进入 Charge 时记录时间 `_chargeArmedAt`；只在「过渡中 / 正在进入 Charge / 宽限期内」保留 Charge；Animator 已稳定 Idle 超过约 0.2s 即复位 Idle，并清 `_interruptBlend / _pendingCharge / _upStarted`；若手指仍按住，允许之后重试一次进入 Charge，不要直接永久拒绝。
4. **修 Up 取消被重启上浮**：`CancelPress()` 在 Up 态把 `_upStarted` 置 false 后，`SyncPhaseFromAnimator()` 不应再因 `inUp && !_upStarted` 调 `BeginRise()` 从旧 `_basePos` 重启整段上浮（避免回跳/重复入账）。

### 可选低风险项（P1，若改动简单则一并做；否则留待下轮并在台账注明）

5. **`InterruptToCharge()`**：从 Reaction/Up 打断进 Charge 时优先 `Play("Charge", 0, 0)`，或由第 2 条看门狗兜底；**不要改 7 个 `.controller` 资产**。
6. **清残留待蓄力**：`FireGoToCharge()` 静默 return、`ReleaseHold()` 松手时，若 Charge 未真正进入，清掉 `_pendingCharge`；补对应超时清理。
7. **诊断日志（可开关，默认不刷屏）**：在 `CanAcceptClick()` 拒绝、`BeginHold` 拒绝、`FireGoToCharge` 静默返回、`Sync` 清 `_interruptBlend`、`CancelPress` 处打关键状态日志；关键字 `[JellyReject]` `[JellyCancel]` `[JellyInterrupt]` `[JellyChargeGuard]`，字段含 phase/pendingCharge/holding/fingerDown/holdSuspended/upReplayPress/interruptBlend/upStarted 与 Animator 当前/下一状态、IsInTransition。

### 回归注意（不要改坏既有手感）

- 三档蓄力、短按 1 倍、Up 态短按重播、长按挂起接续、Reaction 点戳待机、挂起意图清理等既有行为保持不变。
- 宽限期/超时阈值取保守值，不要让正常短按被误判复位。

---

## B. 补签链路：只加诊断日志（不改业务、不改埋点口径）

### 背景

灰度号看完补签广告（reason=`signin-makeup`）后签到格未补上。DN 后台已确认 `AD_VIDEO_FINISH` 正常回传、retry 0；问题可能在广告 OnClose 交接、业务回调异常被 `finally` 完播埋点掩盖、或资格/存档分支。本轮**只补可观测性**，先真机看日志定位，不改发奖结果。

相关文件：`Assets/Scripts/Core/SleepBugAd.cs`、`Assets/Scripts/View/SignInPanel.cs`、`Assets/Scripts/Core/SignInService.cs`。

### 必做项

1. 在以下位置加诊断日志，打印 reason / isEnded / nonce / 阶段 / 失败原因（字符串）：
   - `SleepBugAd`：OnClose 收到回调、QueueResult 丢弃分支、`Complete` 票据不匹配/已消费拒绝分支、超时/失败分支；
   - `SignInPanel`：补签广告回调入口（ok/nonce）、取消补签分支、调 `TryMakeup` 前后；
   - `SignInService`：`BeginMakeupAttempt`、`TryMakeup` 各 fail 分支（时间异常/本轮已结束/没有可补签日期/资格或次数不足）、发奖成功分支。
2. 日志关键字约定：`[SleepBugAd]`、`[SignIn]`，与既有日志风格一致；灰度调试期默认输出。

### 明确禁止（本轮不做，留待真机日志与主 Agent 放行）

- **不改**完播埋点 `finally` 上报位置（`OnRewardedAdCompleted` 调用时机属口径调整，需投放侧确认）。
- **不改**广告实例生命周期、预热、超时阈值、单例复用/destroy。
- **不改**补签资格/次数/跨天判定、发奖与存档写回逻辑、音乐档落盘逻辑。
- **不新增** DN 自定义事件，不改动既有埋点事件名与 reason 常量。

---

## 交付

- 编译 0 error、无新增 warning；台账按格式追加 A/B 两块改动要点与未执行项。
- 回复里给：改了哪些文件:行号、每处改动目的、是否有遗留未做项、编译结果。
