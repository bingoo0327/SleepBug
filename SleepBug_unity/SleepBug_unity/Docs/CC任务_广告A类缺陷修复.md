# CC 任务：广告 A 类缺陷修复（超时兜底 + 预热 + 回调隔离 + 可见反馈）

## 一、背景

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 只读排查结论见 `Docs/CC任务_只读排查结算广告点击无效延迟.md` 与工程台账排查节。本任务落地其中 **A 类代码确定缺陷**。
- 微信激励视频统一封装在 `Assets/Scripts/Core/SleepBugAd.cs`（静态 `SleepBugAd` + 宿主 `SleepBugAdHost`）；五个入口：tide-double / tide-stamina / morph-trial / reward-box / signin-makeup。

## 二、落地项

### 1. 忙锁超时兜底（防永久锁死）
- 微信端一次请求启动计时协程（`WaitForSecondsRealtime`）：
  - **加载超时 10s**：Show 后 10s 内未收到 OnClose/OnError，视为加载/展示失败，按失败复位；
  - **前台播放兜底 120s**：即便已展示，120s 仍无 OnClose 也强制兜底复位，防回调丢失永久挂锁。
- 回调正常到达（OnClose/OnError/Show fail）后立即取消对应计时协程。
- 超时复位必须：释放 `SleepBugAd.ClearBusy()`、清 Host 当前请求态（`_current/_currentReason/_completed/_pendingNonce`），并以 `ok=false` 走既有 `Complete`/回调路径；日志带 reason 与超时类型。
- 编辑器/stub 分支不挂超时，保持 0.35s stub 行为。

### 2. 广告位预热（减少点击后冷启动等待）
- `SleepBugAd` 新增 `public static void Preload(string reason)`：
  - 仅微信端（`#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR`）调用 Host 提前 `EnsureAd` 创建实例并等素材 OnLoad；编辑器/非微信直接忽略。
  - 预热只创建/拉取，不触发 Show、不弹广告、不写奖励埋点。
  - 预热失败静默，不报错不弹窗；下次 Show 按现有 OnError/失败重建逻辑正常拉取。
- 接入时机（由 CC 按现有生命周期选最早且稳定、不阻塞首屏的时机）：
  - 主界面/主 HUD 就绪后预热常用位：tide-double、tide-stamina、morph-trial、reward-box；
  - 进入潮涌井玩法时预热 tide-double。
- 不要在 Awake/构造函数里同步阻塞预热。

### 3. Host 回调按 nonce 隔离
- 沿用 `SleepBugAd.ShowInternal` 已生成的 nonce；Host 记录本次 `_pendingNonce`，`QueueResult` 时校验 nonce 与当前请求匹配，迟到/重复的旧回调一律忽略。
- 与 `SleepBugAd.Complete` 的票据（`_activeConsumed/_activeNonce/_activeReason`）校验对齐，杜绝旧回调结束新请求。

### 4. 可见反馈与静默回收修复
- 暴露查询：`SleepBugAd.Busy`（已有）外，按需提供是否加载中/当前 reason；入口据此把按钮置灰或显示"广告加载中"。
- 结算双倍 `TideWellPreview.OnSettleDouble`：失败回调除现有日志外，补一条可见提示（沿用面板现有提示/ toast 口径，不要新造 UI 体系）。
- 宝箱 `RewardBoxSpawner`（约 415–425）：确认看广告时若遇忙锁，**不得直接回收宝箱**，保留入口并提示稍后再试；修复静默回收不给奖的路径。
- 其余入口（体力/试用/补签）在 busy 静默 return 处，若现有已有提示则保留；没有的统一以按钮置灰/简短提示为准，不强制新增弹窗。

## 三、约束与验收

- 不改广告位 ID、不改奖励发放规则、不改 stub 时长；不动微信 SDK 调用方式以外的业务玩法数值。
- 不新造美术资源；复用现有提示/按钮样式口径。
- 不顺手重构无关文件；不进 Play、不出包、不截图、不上传发布、不 git 提交。
- 编译：`dotnet build Assembly-CSharp.csproj` 0 error；既有 warning 不新增。
- 完成后在工程台账 `Docs/工程工作记录.md` 追加本次小节：改动文件、超时数值、预热接入点、nonce 隔离做法、反馈/宝箱修复点、编译结果。
