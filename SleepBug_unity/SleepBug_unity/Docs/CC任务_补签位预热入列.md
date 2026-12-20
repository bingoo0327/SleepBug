# CC 任务：补签广告位纳入启动预热

## 一、背景

微信小游戏五个激励视频位：
- tide-double 结算双倍、morph-trial 皮肤试用、tide-stamina 体力恢复、reward-box 飘浮宝箱、signin-makeup 签到补签。

启动预热协程 `DeepSeaBootstrap.CoPreloadCommonAds()` 目前只预热了前四个，**漏了补签位 `signin-makeup`**。导致补签广告要等用户点补签时才首次拉取，加载等待偏久。

## 二、改动位置（精确文件）

- `Assets/Scripts/Core/DeepSeaBootstrap.cs`
  - 方法 `CoPreloadCommonAds()`，现有四行：
    ```
    SleepBugAd.Preload(SleepBugAd.ReasonTideDouble);
    SleepBugAd.Preload(SleepBugAd.ReasonTideStamina);
    SleepBugAd.Preload(SleepBugAd.ReasonMorphTrial);
    SleepBugAd.Preload(SleepBugAd.ReasonRewardBox);
    ```
  - 追加一行预热补签位：
    ```
    SleepBugAd.Preload(SleepBugAd.ReasonSignInMakeup);
    ```
  - 常量 `SleepBugAd.ReasonSignInMakeup = "signin-makeup"` 已存在，广告位 ID `AdUnitSignInMakeup` 已配置，无需新增常量或位 ID。

## 三、约束（不许扩展）

- 只改 `DeepSeaBootstrap.cs` 的预热协程，补一行 `ReasonSignInMakeup` 预热；
- 不改广告封装 `SleepBugAd.cs` 的实例缓存/销毁/超时逻辑；
- 不改其他面板、埋点、排行、签到、音乐业务逻辑；
- 不重构无关代码；不调整预热顺序之外的任何参数。

## 四、验收

- `dotnet build Assembly-CSharp.csproj`（或工程现行编译方式）**0 error**，既有 warning 不新增；
- 启动预热应覆盖五个广告位：tide-double / tide-stamina / morph-trial / reward-box / signin-makeup；
- **不进 Play、不出包、不 git 提交**；画面与真机效果由用户自行验收；
- 在 `Docs/工程工作记录.md` 追加本次改动记录（改了什么、文件、能否回滚）。

## 五、回滚

删除 `CoPreloadCommonAds` 中新增的 `ReasonSignInMakeup` 预热行即可还原。
