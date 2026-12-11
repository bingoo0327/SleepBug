# CC 任务：接入三个正式激励广告位

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
微信后台已开通三个独立激励视频广告位。当前封装 `Assets/Scripts/Core/SleepBugAd.cs` 只有一个占位常量 `RewardedAdUnitId = "adunit-0000000000000000"`，三个业务场景共用单实例，正式 ID 未接入；当前微信包看广告不会真播。

## 广告位映射（reason → 正式 ID，严格按下表，不得错位）

| reason | 业务场景 | 后台广告位名称 | 广告位 ID |
|---|---|---|---|
| `tide-double` | 结算双倍奖励 | 玩法结算双倍奖励 | `adunit-d70df4a0b00105df` |
| `morph-trial` | 看视频试用皮肤 | 看视频获取试用皮肤 | `adunit-2963692b017f1836` |
| `tide-stamina` | 体力恢复 | 体力恢复 | `adunit-a5b584e2ee1026fc` |

## 允许修改的文件（仅限这一个）
- `Assets/Scripts/Core/SleepBugAd.cs`

## 改动要求
1. 移除占位常量 `adunit-0000000000000000`，按上表建立 `reason → adUnitId` 映射（常量或字典均可）。
2. 微信端为每个广告位创建并缓存**独立**的 `WXRewardedVideoAd` 实例（按位缓存，例如 `Dictionary<string, WXRewardedVideoAd>`），不再共用单个 `_ad`；同一 reason 重复请求复用已缓存实例。
3. 保留现有逻辑不变：busy 防重入、`OnClose.isEnded` 看完判定、SDK 回调贴回主线程再回 UI、编辑器 / 非微信 / 兜底走 0.35s stub 并返回 true。
4. reason 无法识别时：记警告日志并走 stub 兜底，不得抛异常、不得崩溃。
5. `HasAdUnit` 判断同步更新：三个位均为正式 ID 即视为已接入；不要再用占位值参与判断。
6. `OnDestroy` 中销毁并清空所有缓存实例。

## 不许做
- 不改三个 View 调用点（`TideWellPreview.cs` / `MorphShopPanel.cs` / `TideCurtainPanel.cs`）的 reason 字符串与业务逻辑；除非编译必须，否则不动。
- 不动存档、音效、UI 布局、打包配置；不顺手重构无关代码。
- 不提交 git。

## 验收标准
- 编译 0 error CS、0 新增 warning CS。存量豁免：`TideWellPreview.cs` CS0162、CS0414×3、CS0649×7；`WxEditor` CS0414×1。
- 不进 Play 截图、不做运行时 UI 验收（UI/实机由用户自己在游戏内验收）。
- 在工程工作记录 `SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md` 追加一条：日期 2026-12-10、主题「接入三个正式激励广告位」、涉及文件、要点、验证状态（编译通过 / 待实机验收）。
