# CC任务：头顶表情飘标停留时间拉长

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
头顶反应表情飘标当前停留 1.0 秒，玩家希望停留更久、能看清颜文字。贴图颜色已由主 Agent 改为灰蓝冷白，本次只调停留时长常量。

## 允许改的精确文件
仅 `Assets\Scripts\View\JellyViewController.cs`

### 改动
- 常量 `AlertLifetime`：由 `1.0f` 改为 `1.8f`（飘标显示时长拉长到约 1.8 秒），注释同步说明。
- `AlertWorldSize`、`AlertHeadMargin`、`AlertSpriteUnits`、`PlaceAlertMark()`、表情池与显隐触发逻辑一律不动。

## 验收标准
- Unity 编译 **0 error**，不新增既有 warning。
- 飘标在屏幕上停留约 1.8 秒后自动隐藏；触发时机、概率、位置、尺寸不变。
- 不进 Play 截图、不做 UI 实机验收（验收由用户真机进行）。

## 禁止项
- 不改贴图、不改表情池路径、不改反应音/达档音；不顺手重构无关代码。
- 不扩展到其他玩法或其他飘标常量。

## 回滚
仅一个常量值改动，可由版本控制还原。

## 工作记录
完成后在 `Docs\工程工作记录.md` 追加记录：改动常量、时长口径、编译结果。
