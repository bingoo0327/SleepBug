# CC 任务：本轮改动只读静态复核 + 编译复验（不改代码）

## 0. 背景与边界

刚出的微信测试包对应工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`。上一轮由 CC 改了两块：
- A 角色偶发卡 Idle 状态机修复（`Assets/Scripts/View/JellyViewController.cs`）；
- B 补签链路诊断日志（`Assets/Scripts/Core/SleepBugAd.cs`、`Assets/Scripts/View/SignInPanel.cs`、`Assets/Scripts/Core/SignInService.cs`）。

本轮你**只做只读静态复核与编译复验，找出问题清单，不改任何代码、不写文件、不重构**。

### 硬约束
- 不跑 Unity / 不进 Play / 不上真机 / 不出包 / 不执行 git；可跑 `dotnet build` 做编译复验。
- 复核范围仅限：
  - `Assets/Scripts/View/JellyViewController.cs`
  - `Assets/Scripts/Core/SleepBugAd.cs`
  - `Assets/Scripts/View/SignInPanel.cs`
  - `Assets/Scripts/Core/SignInService.cs`
  - 必要时只读引用 `Assets/Scripts/Core/InputHandler.cs`（不改）。
- 不顺手重构无关文件；不动 `.controller` / Prefab / 场景 / 素材 / 音效 / `.meta`；不调整数值常量、广告位配置、埋点事件名与 reason。

## 1. 复核要点

### A. 角色卡 Idle 修复（JellyViewController.cs）

1. **标志位闭环**：新增的 `_cancellingToIdle/_cancellingToIdleAt/_chargeArmedAt/_chargeIdleSince/_pendingChargeAt/_chargeRetryUsed`（以及同类新增守卫字段），逐条核对：每条置位路径是否都有对应清除或超时回收；是否存在某条路径置位后既不清、也无超时，导致 `_phase` 永久卡在 Charge/Up、或 `CanAcceptClick()` 永久拒绝。
2. **超时兜底自洽**：回 Idle 0.3s 兜底、Charge 0.2s 宽限、`_pendingCharge` 0.4s 超时，阈值与复位动作是否自洽；超时复位是否把过渡/挂起/重播标志清干净；`_chargeRetryUsed`（仍按住可重试一次）在下次按下、切角色、正常起跳后是否被正确重置，避免重试机会被一次性耗尽。
3. **既有手感回归**：短按 1 倍、三档长按蓄力、Up 态短按重播、长按挂起接续、Reaction 点戳待机、挂起意图清理等既有行为是否被破坏；Up 态取消改为「以当前位置为新基准」后，是否还会回跳、重复入账或位移异常；`InterruptToCharge` 改 `Play("Charge",0,0)` 硬切后，是否残留旧 trigger（Go/Holding）或漏清过渡标志。
4. **切角色复位**：`BindAnimator` / `Spawn` / `RespawnEquipped` 路径是否把**所有新增字段**一并复位，不能只清旧字段。
5. **诊断日志**：`DiagLog`（默认开启）在正式 release 包是否会逐帧/高频刷屏；日志取值有无空引用、枚举越界；日志内容是否泄露凭据/token。
6. **基础健壮性**：空引用、未初始化字段、数组/列表越界；Animator 状态名硬拼写（"Idle"/"Charge" 等）是否与控制器实际状态一致。

### B. 补签诊断日志（SleepBugAd / SignInPanel / SignInService）

1. **凭据泄露**：日志不得打印 secret_key、token、AppID 之外的敏感凭据；核对 nonce/requestId/openid 等字段是否只用于调试可接受，并在清单里标注。
2. **业务零改动核对**：逐条确认新增日志**未改变任何分支走向、返回值、存档写入、发奖、资格判定、埋点调用**；未移动完播埋点的 `finally` 位置；未新增或改名 DN 事件；未改广告实例生命周期、预热、超时阈值。
3. **覆盖完整性**：OnClose、QueueResult 丢弃、Complete 拒绝、面板回调出入口、`BeginMakeupAttempt`/`TryMakeup` 各 fail 与成功分支是否都有日志；有无新增日志分支吞掉异常或掩盖原错误。
4. **release 隔离**：诊断日志是否有开关/宏控制，避免正式包控制台刷屏；开关命名与 A 块 `DiagLog` 风格是否一致。

### C. 通用

- 编译复验：分别 `dotnet build Assembly-CSharp.csproj --no-incremental` 与 `dotnet build Assembly-CSharp-Editor.csproj --no-incremental`，报 error 数与 warning 数，说明是否较既有 9 条 warning 新增。
- 新增 public 成员是否确有必要公开；命名/风格是否与既有代码一致。

## 2. 输出格式

按严重度分组列清单：
- **P0 必须改**：会导致卡死/死锁、错发奖或漏发奖、凭据泄露、编译错误、状态永久残留。
- **P1 建议改**：边界隐患、回归风险、可能在特定手势下复现的状态错位。
- **P2 可缓**：健壮性、可读性、开关/命名优化。

每条给：`文件:行号`、问题描述、触发路径（什么手势/什么时序）、建议改法。最后单列「已复核未发现问题」的模块，以及编译结果（error/warning 计数）。

**只出清单，不改代码。**
