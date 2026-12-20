# CC 只读排查任务：潮涌井结算「看广告」点击无响应 / 延迟很久才播（不改代码）

## 一、背景

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 真机反馈：潮涌井玩法结算时点「看广告」（双倍 / 补球），有时点击完全没效果，有时要等很久才播放广告。
- **本次只做只读排查与方案输出，不改任何业务代码、不编译出包。**

## 二、已定位链路（直接采信，再核对）

### 广告封装 `Assets/Scripts/Core/SleepBugAd.cs`
- 静态忙锁 `_busy`；`ShowInternal` 开头 `if (_busy)` 直接回 false 忽略重复请求。
- 票据 `_activeNonce/_activeReason/_activeConsumed`，`Complete()` 做票据匹配与一次性消费。
- 宿主 `SleepBugAdHost`：`_ads` 按 reason 缓存 `WXRewardedVideoAd`；`OnClose`（isEnded）/ `OnError`（销毁实例 + QueueResult(false)）/ `Show` fail（销毁 + QueueResult(false)）三条回调复位。
- 编辑器/非微信走 `CoStub` 0.35s；**微信端未见广告超时兜底**。

### 调用点
- 潮涌井双倍：`View/TideWellPreview.cs` `OnSettleDouble()`（约 3672 行）→ `ShowRewarded("tide-double")`；本地标记 `_adPlaying`，回调失败复位、成功进 `GrantSettleBonus` + 翻转协程。
- 潮涌井补球：`OnSettleVideoPlus()` / `OnAimVideoPlus()`（注意：这两个当前是**直接加球、未走广告**，核对是否与双倍按钮混淆）。
- 体力：`View/TideCurtainPanel.cs` `ConfirmAdConfirm()`（约 541 行）→ `ShowRewarded("tide-stamina")`。
- 其余：`View/MorphShopPanel.cs`（morph-trial）、`View/RewardBoxSpawner.cs`（reward-box）、`View/SignInPanel.cs`（signin-makeup）。

## 三、排查要求（逐条给出结论 + 文件:行号证据）

1. **忙锁死锁路径**：核对 `_busy` / Host `_completed` 在哪些回调下复位；列出「回调丢失后无法复位」的可能路径（如广告加载中切后台、断网、OnError 未触发、Show success 但未填充、宿主被销毁/重载）。判断是否存在永久锁死导致后续所有广告被 `if (_busy)` 忽略。
2. **超时兜底缺失**：确认是否有「请求后 N 秒未收到 OnClose/OnError 就强制复位并按失败回调」的机制；若没有，说明影响面（四个入口共用同一把锁）。
3. **预热缺失**：核对 `EnsureAd` 是懒加载还是进入玩法/主界面就预热；首次点击才 Create 拉素材是否就是「等很久才播」的主因；给出可预热的时机（进入潮涌井、打开结算面板、主界面启动）与风险。
4. **按钮静默前置条件**：逐个列出 `OnSettleDouble` / 体力确认 / 试用 / 宝箱 / 补签入口在什么条件下静默 return 或不弹广告（如 `_videoBonusUsed>=VideoBonusMax`、`_ballsLeft<=0`、`_ballsQuota>=BallsMax`、`_timeUp`、`SleepBugAd.Busy`、`UiModalHost.IsBusy`、体力已满、`_leaving` 等）；这些条件下用户是否有可见反馈（按钮置灰/提示文案），还是点了没反应。
5. **实例缓存与销毁**：核对 `multiton=true`、`DisposeAd` 按实例引用相等销毁、OnError/Show fail 后重建逻辑是否正确；是否存在旧实例复用导致 Show 一直 reject。
6. **区分归因**：把问题分成三类——(a) 代码确定可修缺陷；(b) 微信 SDK 侧填充/加载特性；(c) 后台广告位配置（ID、资质、频次、填充）。每条给出判断依据。

## 四、交付物

在工程台账 `Docs/工程工作记录.md` 追加一节「广告点击问题只读排查结论」：
- 根因清单（分级 a/b/c，每条附 文件:行号 与现象对应）；
- 修复建议（超时兜底的时机与默认时长、预热时机、静默条件补可见反馈、实例重建），只写建议不动代码；
- 建议下一步需要的真机/工具控制台日志关键字（`[SleepBugAd] OnLoad/OnClose/OnError/Show 成功/Show 失败/busy`）。
