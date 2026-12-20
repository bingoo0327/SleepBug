# CC 任务：宝箱发水滴 强化收获反馈（图标脉冲 + 数字累加滚动）

## 背景

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3）。
- 宝箱看完广告后按概率开奖：奇观解锁 / 小水滴 100（`SmallDrops`）/ 大水滴 200（`BigDrops`）。当前水滴入账（`RewardBoxSpawner.GrantDrops`）只播 Collect 音 + 一句报幕文字，底栏水滴仅有 0.6s 小脉冲和「+n」后缀，**收获反馈偏弱**。
- 现有可复用口径：
  - 水滴真实数量：`TrashSpawner.WaterDrops`；入账：`TrashSpawner.AddDrops(n)`。
  - HUD：`DepthHUD` 底栏水滴 chip（`_drops` 文本 / `_dropIcon` 图标）；现有 `OnCollected(n)` 设 `_pop/_popT`，`Refresh` 里数字加「+n」、文本按正弦小幅脉冲（`DepthHUD.cs` L751-759）；图标回弹参考 `IconPunch`（L305-323）；数字格式化 `FormatDropCount`（L784-791）。

## 目标

宝箱广告发水滴后，底栏水滴给出**重表现**的入账反馈：图标放大回弹脉冲 + 数字从旧值逐档向上累加滚动到新值，强化「拿到水滴」的收获感。

## 改动文件

- `Assets/Scripts/View/RewardBoxSpawner.cs`（`GrantDrops`：接入累加动画）。
- `Assets/Scripts/View/DepthHUD.cs`（新增水滴入账累加动画接入；保留现有垃圾收集脉冲）。

## 表现要求

1. **真实经济值一次性写入**：仍由 `trash.AddDrops(n)` 把水滴一次性加入存档；动画只作用于显示层，**不得改动真实水滴数量、概率、存档数值**。
2. **图标脉冲**：底栏水滴图标做 2~3 轮放大回弹，峰值约 1.25~1.3（比现有 1.18 更明显），回弹回 1；数字文本同步脉动。复用/扩展现有 `IconPunch` 的 unscaled 时间写法，不引入 DOTween/LeanTween。
3. **数字累加滚动**：从入账前旧值逐档向上累加到新值，每档 +5（100/200 量级；步长/步数可按数值自适应，控制在 8~15 档、总时长约 0.8~1.2s）；过程中按 `FormatDropCount` 格式化显示；最终停在真实新值，不能停在中间累加值。
4. **避免 Refresh 覆盖中间值**：`Refresh` 每帧目前用 `trash.WaterDrops` 直接覆盖 `_drops.text`。动画期间 HUD 需缓存当前动画显示值，`Refresh` 优先显示缓存值；动画结束清除缓存，回到真实值。不得让动画中间值被真实值瞬间冲掉。
5. **分支隔离**：奇观解锁分支（`GrantWonder` / `GrantWonderEntry`）**不触发**此水滴动画；垃圾正常收集走现有 `OnCollected` 脉冲，保持原样，不被新动画叠加或取代。

## 不改动项（禁区）

- 不改水滴奖励数值（100/200）、概率、广告位 ID、音效、报幕文案与样式、其他 Spawner/面板。
- 不动 `SleepBugAd`、`SurfaceWonder`、`WonderDirector`、存档结构。
- 不打包导出、不 git 提交、不进 Play 截图；动画观感由用户在 Unity 内验收。

## 验收标准（缺一项不算完成）

- Unity 编译 **0 error**（存量 warning 保留，不新增 error）。
- 宝箱发水滴后：图标脉冲 2~3 轮、数字逐档向上累加滚动到新值；动画期间不被真实值覆盖；奇观档不触发水滴动画；垃圾收集原有反馈不受影响。
- 在 `Docs/工程工作记录.md` 末尾追加一条简短记录：日期（2026-12-12）+ 主题 + 涉及文件 + 要点 + 验证状态。
