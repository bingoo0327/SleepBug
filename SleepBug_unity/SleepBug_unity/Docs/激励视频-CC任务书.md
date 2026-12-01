# 激励视频接入 CC 任务书（潮涌井两处广告入口）

日期：2026-12-01
前置：`Docs\广告入口-CC任务书.md` 已完成并通过验收（两处入口 UI、确认窗、结算翻转均已上线，广告仍是 stub）。

## 一、目标

把两处广告入口从「点击即发放」的 stub 换成真实微信激励视频；广告没看完不发奖；编辑器/非微信平台保留可测的 stub 路径；同步把 39 号文档的体力口径改对。

## 二、新增 `Assets\Scripts\Core\SleepBugAd.cs`

统一封装，两个调用点都走它，不允许在 View 层直接调 `WX.*`。

API 约定：

```csharp
public static class SleepBugAd
{
    public const string RewardedAdUnitId = "adunit-0000000000000000"; // TODO 换成正式广告位
    public static bool HasAdUnit { get; }        // 占位值未替换时返回 false
    public static bool Busy { get; }             // 正在播，防重入
    public static void ShowRewarded(string reason, System.Action<bool> onDone);
}
```

行为要求：

1. 微信小游戏（`#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR`）：
   - 用 `WX.CreateRewardedVideoAd(...)` 建一次实例并缓存（`adUnitId` 取 `RewardedAdUnitId`）。
   - `OnClose`：`res.isEnded == true` → `onDone(true)`；`isEnded == false`（中途关掉）→ `onDone(false)`。
   - `OnError` / `Show` 的 fail 回调 → `Debug.LogWarning` + `onDone(false)`。
   - `Busy` 期间再次调用直接 `onDone(false)`，不重复 show。
   - **写代码前先读 SDK 真实签名**（`Assets` 内 WeChatWASM 包或 `Library/PackageCache` 里搜 `WXCreateRewardedVideoAd` / `WXRewardedVideoAd` / `OnClose`），按实际类型与回调字段写，不要照抄本文的猜测写法。
2. 编辑器与非微信平台（stub）：`Debug.Log("[SleepBugAd][Stub] reason=...")`，延迟约 0.35 秒回调 `onDone(true)`，保证 Play 里两处流程仍能跑通。
3. `HasAdUnit == false` 时也要能跑：走 stub 路径并打一行明确警告（避免打包后静默失败难查）。
4. 需要一个常驻宿主来跑协程（可仿 `CleanupRankBridge.Ensure()` 的 Hidden GameObject 模式，命名 `SleepBugAdHost`，`DontDestroyOnLoad`）。

## 三、改 `Assets\Scripts\View\TideCurtainPanel.cs` · `ConfirmAdConfirm`

现状：点「确定」→ 立刻 `TryGrantTideStaminaFromVideo()` + 提示。要改成：

1. 先 `DestroyAdConfirm()` 关掉确认窗，再 `SleepBugAd.ShowRewarded("tide-stamina", ok => ...)`。
2. `ok == true`：原来的发放逻辑照旧（满体力兜底提示保留）。
3. `ok == false`：不发体力，`SetStickyHint("需要看完整支广告才能恢复体力。", 2.5f)`，`RefreshLabels()`。
4. 播放期间点图标不重复弹窗（`SleepBugAd.Busy` 或本地标志均可）。
5. 删除 `// TODO: 接激励视频；当前 stub 直接发放` 与「stub 直接发放」日志。

## 四、改 `Assets\Scripts\View\TideWellPreview.cs` · `OnSettleDouble`

现状：点击 → 立刻 `GrantSettleBonus(base)` + 直接置双倍 + 翻转。要改成：

1. 点击先锁 `_settleDoubleBtn.interactable=false` 与 `confirm.interactable=false`、`_adPlaying=true`，然后 `SleepBugAd.ShowRewarded("tide-double", ok => ...)`。
2. `ok == true`：才执行 `GrantSettleBonus(_settleBaseScore)`、`_settleDoubled=true`、`_score=base*2`、标签「已双倍」转灰、`RefreshSideHud()`、起动 `CoFlipSettleScore`（这一段逻辑整体搬进回调，顺序不变）。
3. `ok == false`：不发放、不翻转；`_adPlaying=false`；恢复两个按钮 `interactable=true`；给一句提示（结算页没有 Hint 行的话用 `Debug.Log` + 控制台即可，不要新造 UI）。
4. 回调必须切回主线程后再碰 UI（若 SDK 回调在 JS 线程，用宿主协程/标志位贴回 Update 执行；按实际实现选，不要假设）。
5. 保留原有防重入（`_settleDoubled` / `_adPlaying` / `_leaving`）。

## 五、文档口径

`I:\NewWork2026\SleepBug\SleepBug_unity\项目文档\39-潮涌井3D玩法重做设计.md` 第 282 行「体力门控」整段改成：

> **体力门控**：`TideCurtainPanel` 进入扣 1 点，**上限 3、每 2 小时回 1**（`SleepBugSave.TideStaminaMax` / `TideStaminaSeconds`）。激励视频可 +1 点，两处入口：① 门帘「体力 x/3」右侧广告图标 → 确认窗 → 看完 +1；② 结算页「看广告双倍」→ 看完本局分数翻倍。视频次数不限，只受 3 点上限约束；日均 6 局时体力会成为节奏闸门，属预期设计。

只改这一段，不要顺手重写别的章节。

## 六、验收（把结果写进 `Docs\工程工作记录.md` 新条目）

1. Unity 编译 0 error（用 unityMCP）。
2. Editor Play：门帘点图标 → 确认 → 控制台出现 `[SleepBugAd][Stub]` → 体力 +1、提示正确；体力满时仍提示「体力已满。」且不弹广告。
3. Editor Play：结算点「看广告双倍」→ 出现 stub 日志 → 116 翻转、标签转灰、图标隐藏；期间「确定」不可点，结束后可点。
4. 强制 stub 返回 false（临时把 stub 回调改成 false 跑一遍，或加一个编辑器开关）验证：体力不增、分数不变、按钮恢复可点、无翻转残留。跑完把开关还原。
5. 全仓 grep：`stub 直接发放`、`TODO: 接激励视频` 残留 0；View 层无直接 `WX.` 调用。
6. 真机验证写清楚：本机没有微信开发者工具会话，**微信端真实播放未验证**，只验证了控制流与 stub 路径；`RewardedAdUnitId` 仍是占位值，替换后才可能真播。

## 七、硬约束

- 只改：新增 `SleepBugAd.cs`；`TideCurtainPanel.cs`；`TideWellPreview.cs`；`39-潮涌井3D玩法重做设计.md`；`工程工作记录.md`。
- 不动 Prefab / 场景 / 材质 / 贴图 / 其它脚本 / ProjectSettings。
- 沿用工程既有命名与注释风格；不引新依赖。
