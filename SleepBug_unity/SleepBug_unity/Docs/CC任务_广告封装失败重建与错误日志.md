# CC 任务：激励广告封装失败重建 + 错误信息落日志

## 背景
真机对照测试发现：宝箱水滴广告位（reward-box）能正常出广告；试用皮肤广告位（morph-trial）在连电脑的真机调试环境下拉不起来。
微信官方口径：激励视频组件某次自动拉取失败后，后续 `show()` 会一直被 reject，必须手动 `load()` 重新拉取；当前封装在 `OnError` / `Show` 失败后只回调 false，缓存的失败实例被复用，导致重试也起不来。

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许改动的文件（仅限）
- `Assets/Scripts/Core/SleepBugAd.cs`（`SleepBugAd` 静态类 + `SleepBugAdHost` 宿主）

## 需要做的改动
1. **失败后销毁重建该广告位实例**
   - 当前 `EnsureAd` 按 reason 缓存 `WXRewardedVideoAd`，失败实例被长期复用。
   - 在 `OnError` 回调、以及 `ShowWeChat` 里 `ad.Show` 失败回调中：把该 reason 从 `_ads` 缓存移除，并调用实例可用的销毁方法（`ad.Destroy()`，以 WeChatWASM 封装实际暴露的方法名为准），下次进入重新 `CreateRewardedVideoAd` 拉取。
   - 先核对本机 WeChatWASM SDK 封装里 `WXRewardedVideoAd` 实际暴露的方法/事件（是否有 `OnLoad` 委托、`load()` 方法、`Destroy()` 方法）；**只使用真实存在的 API**，不要调用不存在的接口。若 SDK 包装未提供 `OnLoad` 委托，则以"失败销毁重建"为主，不要强行加不存在的事件。

2. **补充广告就绪监听（若 SDK 支持）**
   - 若 `WXRewardedVideoAd` 提供 `OnLoad`（等价于官方 `RewardedVideoAd.onLoad`），注册监听并打一条就绪日志；不要求改 UI 按钮状态。

3. **错误信息落日志**
   - `OnError`：把 `err.errCode` 与 `err.errMsg` 一起写进 `Debug.LogWarning`（现有只打了 errMsg）。
   - `Show` 失败：把 `res.errMsg` 打日志（现有已有，保留并确认 errMsg 非空时可读）。

## 明确不许改动
- 四个 reason 常量与四个广告位 ID 一律不动（tide-double / morph-trial / tide-stamina / reward-box 及其 adunit-* 字符串）。
- `OnClose` 里 `isEnded` 判定逻辑不动。
- `SleepBugAd.ClearBusy()`、`Update()` 主线程回 UI 的排队机制不动。
- 成功后 `SleepBugTrack.OnRewardedAdCompleted(reason)` 的调用落点不动。
- 编辑器 / 非微信 / reason 未识别时的 stub 协程路径不动。
- 不改任何 View 层脚本、不改广告位 ID、不改 DN 埋点参数。
- 不要顺手重构无关代码，不要打包，不要执行 git 提交/推送。

## 验收标准
- 工程编译 0 error（在 Unity 可编译环境下确认；不需要进 Play 截图，UI/广告观感由主 Agent 安排实机验收）。
- 失败实例不会被长期复用：OnError / Show 失败后该位缓存被清理并可重建。
- 只改动 `SleepBugAd.cs`，无其他文件被修改。
- 在 `Docs/工程工作记录.md` 追加一条简短记录：日期（2026-12-12）+ 主题 + 涉及文件 + 要点 + 验证状态（编译 0 error，真机广告观感待实机验收）。

## 备注
- 真机调试通道掉线（ECONNRESET / 基础库 md5 校验错误 / subscribeHandler injected failed）属于工具连接环境问题，本次代码任务不处理。
- 广告位后台状态、DN 授权均不在本次范围。
