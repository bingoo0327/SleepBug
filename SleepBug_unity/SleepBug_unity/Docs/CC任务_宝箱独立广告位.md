# CC 任务：宝箱 BOX 接入独立激励广告位

## 一、目标目录
- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 改动很小，只动 2 个脚本；不改开奖概率、预制体、模型、材质。

## 二、背景（已定位，直接采信）
微信后台现有 4 个已开启激励广告位：
| 入口 | reason | 广告位 ID |
| --- | --- | --- |
| 玩法结算双倍奖励 | tide-double | adunit-d70df4a0b00105df |
| 看视频获取试用皮肤 | morph-trial | adunit-2963692b017f1836 |
| 体力恢复 | tide-stamina | adunit-a5b584e2ee1026fc |
| 飘浮宝箱（**新加**） | reward-box | **adunit-b23ac6ba9c2e84e2** |

当前宝箱 `RewardBoxSpawner` 开奖复用了试用皮肤位 `ReasonMorphTrial`。现把宝箱切到独立新位，不再共用 morph-trial。

## 三、要做的改动

### 1. `Assets/Scripts/Core/SleepBugAd.cs`
参照现有常量与映射口径新增宝箱位：
- 新增 reason 常量：`public const string ReasonRewardBox = "reward-box";`
- 新增广告位常量：`public const string AdUnitRewardBox = "adunit-b23ac6ba9c2e84e2";`（注释：飘浮宝箱）
- `TryGetAdUnitId` 的 switch 增加：
  ```
  case ReasonRewardBox:
      adUnitId = AdUnitRewardBox;
      return true;
  ```
- `HasAdUnit` 末尾补 `&& !string.IsNullOrEmpty(AdUnitRewardBox);`（与现有三个位同一口径）。
- 类头注释里"三个广告入口"更新为四个（结算双倍 / 皮肤试用 / 门帘体力 / 飘浮宝箱），措辞与现状一致即可。

### 2. `Assets/Scripts/View/RewardBoxSpawner.cs`
- 第 241 行附近：`SleepBugAd.ShowRewarded(SleepBugAd.ReasonMorphTrial, OnAdDone);`
  改为 `SleepBugAd.ShowRewarded(SleepBugAd.ReasonRewardBox, OnAdDone);`
- 其余命中、开奖概率、回收、计时逻辑一律不动。

## 四、明确不做（边界）
- 不动 morph-trial / tide-double / tide-stamina 三个现有位及其调用方（`MorphShopPanel`、`TideWellPreview`、`TideCurtainPanel`）。
- 不改宝箱开奖概率、奇观选池、水滴兜底、预制体、模型、材质。
- 不新增广告位常量之外的脚本；不进 Play、不截图、不提交 git、不打包。

## 五、验收标准
1. `dotnet build Assembly-CSharp.csproj --no-incremental -v:m -nologo` 0 error；存量豁免 warning（`TideWellPreview.cs` CS0649×7、`WxEditor` CS0414×1）不得新增。
2. `TryGetAdUnitId("reward-box")` 返回 `adunit-b23ac6ba9c2e84e2`；`HasAdUnit` 含新位非空校验；宝箱调用方用的是 `ReasonRewardBox`。
3. 在 `Docs/工程工作记录.md` 追加一条：日期 + 主题 + 涉及文件 + 要点 + 验证状态（编译 0 error、存量 warning、待实机验收宝箱广告填充）。
4. 简报写清改了哪两处、广告位映射结果；未通过项贴原始报错。
