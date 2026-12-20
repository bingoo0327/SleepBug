# CC任务：头顶表情飘标世界尺寸翻倍

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
玩家反馈头顶反应表情飘标偏小，要求整体放大 100%（翻倍）。贴图资产侧颜文字占比已由主 Agent 放大填满；本次只调世界挂载尺寸常量。

## 允许改的精确文件
仅 `Assets\Scripts\View\JellyViewController.cs`

### 改动
- 常量 `AlertWorldSize`：由 `0.4f` 改为 `0.8f`（头顶飘标世界尺寸翻倍），注释同步说明。
- 摆放逻辑 `PlaceAlertMark()`、`AlertHeadMargin`、`AlertSpriteUnits`、`AlertLifetime`、表情池与显隐清理一律不动。

## 验收标准
- Unity 编译 **0 error**，不新增既有 warning。
- 飘标世界尺寸约为原来两倍；位置仍在头顶上方，不改动触发时机、概率、生命周期。
- 不进 Play 截图、不做 UI 实机验收（验收由用户真机进行）。

## 禁止项
- 不改贴图、不改表情池路径、不改反应音/达档音；不顺手重构无关代码。
- 不改 `AlertHeadMargin` 等其余飘标常量；不扩展到其他玩法。

## 回滚
仅一个常量值改动，可由版本控制还原。

## 工作记录
完成后在 `Docs\工程工作记录.md` 追加记录：改动常量、翻倍口径、编译结果。
