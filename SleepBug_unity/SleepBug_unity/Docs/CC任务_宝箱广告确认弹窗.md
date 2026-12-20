# CC 任务：宝箱（BOX）点击补「是否看广告」确认弹窗

## 背景与现状

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，微信小游戏）。
- 漂浮宝箱脚本：`Assets/Scripts/View/RewardBoxSpawner.cs`。
- 试用电视脚本：`Assets/Scripts/View/TrialBubbleSpawner.cs`，点击走 `MorphShopPanel.StartTrialFlow()`，先弹「看完广告可试用 15 分钟」确认窗，点「看广告」才调 `SleepBugAd.ShowRewarded("morph-trial", ...)`。确认窗实现参照 `MorphShopPanel.ShowTrialAdConfirm`（`Assets/Scripts/View/MorphShopPanel.cs` L715-768）：黑 92% 遮罩 + 取消/看广告文字按钮，遮罩点击=取消。
- **问题**：宝箱 `RewardBoxSpawner.TryTapAt` 命中后**直接** `SleepBugAd.ShowRewarded(ReasonRewardBox, OnAdDone)`，没有先问「是否看广告获取奖励」。玩家点上去就直接进广告，缺确认这一步。

## 目标

给宝箱点击补一层广告确认弹窗，交互口径对齐试用电视：**先问是否看广告，确认后才播广告开奖；取消则不开奖、回收宝箱。**

## 允许改动的文件

- 主改：`Assets/Scripts/View/RewardBoxSpawner.cs`。
- 参照（只读参考，不改）：`Assets/Scripts/View/MorphShopPanel.cs` 的确认窗构建方式；`Assets/Scripts/Core/SleepBugAd.cs` 封装。
- 除上述外**不许改任何其他文件**；不允许重构电视、体力、结算双倍等其他广告流程。

## 具体要求

1. **命中 → 先弹确认窗**（不要直接播广告）：
   - 命中后立即退出活体列表（沿用现有 `_active = false`），此期间不再命中、不占刷新名额；弹窗挂到当前可用 Canvas（参照 `MorphShopPanel.ResolveTrialOverlayParent` 的父节点解析思路；无可用 Canvas 时 `Debug.LogWarning` 兜底，不抛空引用）。
   - 弹窗样式对齐试用电视确认窗：黑 92% 遮罩、取消按钮 + 看广告按钮；遮罩点击 = 取消。
   - 文案针对**宝箱开奖**（奇观/水滴），不要写成试用皮肤。标题沿用现有 `ToastTitle = "奖励箱"`；正文大意「看完广告可开启奖励箱」。
2. **取消**（点遮罩 / 取消按钮）：关闭弹窗、回收宝箱（`Recycle()`）、不开奖、重新计时；解除点击占用，允许后续正常刷新。
3. **确认**：关闭弹窗后再调 `SleepBugAd.ShowRewarded(SleepBugAd.ReasonRewardBox, OnAdDone)`；看完（`ok=true`）才 `GrantReward()`，中途取消/失败不开奖；两种结局都回收并重新计时（沿用现有 `OnAdDone`/`Recycle` 逻辑）。
4. **防重入**：广告 `SleepBugAd.Busy` 期间不重复弹窗、不重复请求广告；弹窗已存在时不再叠加第二个。
5. **保持不变**（严禁改动）：
   - 开奖概率档位（`ChanceLegendary/Epic/Rare/BigDrops`、`BigDrops/SmallDrops/FallbackDrops`）与 `GrantReward` 开奖逻辑。
   - 宝箱刷新节奏（`IntervalMin/Max`、出生/漂移/下沉/回收参数、`TapRadiusPx`）。
   - 视觉模型、预制体、材质。
   - 广告位：宝箱用独立位 `adunit-b23ac6ba9c2e84e2`（`ReasonRewardBox`），**不要改回复用 `morph-trial`**；`SleepBugAd` 封装不动。

## 验收标准（缺一项不算完成）

- Unity 工程编译 **0 error**（存量 warning 可保留，不新增 error）。
- 确认弹窗的取消/确认两条路径都走通：取消不开奖、回收；确认播广告、看完开奖。
- 在 `Docs/工程工作记录.md` 末尾追加一条简短记录：日期（2026-12-12）+ 主题 + 涉及文件 + 要点 + 验证状态。
- **不要** git 提交、不要打包导出、不要进 Play 截图；UI 与真机表现由用户自己验收。

## 禁区

- 不顺手扩展任务、不重构无关文件、不改其他广告位流程。
- 不改开奖数值与刷新节奏。
- 不新增对第三方 SDK 的直接调用，广告一律走 `SleepBugAd`。
