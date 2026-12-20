# CC 任务：确认窗 字距再加 50% + 按钮/图标整体放大 20%

## 背景

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3）。
- 上一轮已把两窗确认窗调整为：Msg 字号 18、`lineSpacing=1.2`、字距 `trackingEm=0.09f`；按钮文字字号 20、图标 24×24、按钮框 120×44，看广告按钮为**字左图标右**。
- 本次在上述基线上继续放大，**两窗同口径**：
  - 宝箱：`Assets/Scripts/View/RewardBoxSpawner.cs`（`ShowAdConfirm` / `MakeConfirmButton`）。
  - 电视：`Assets/Scripts/View/MorphShopPanel.cs`（`ShowTrialAdConfirm` / `MakeTrialAdButton`）。

## 改动要求

### 1. 提示文字字距再加 50%

- `SurfaceWonderLetterSpacing.Ensure(msgText, trackingEm, true)` 里的 `trackingEm` 由 0.09f → **0.135f**（0.09 × 1.5）。
- `lineSpacing` 保持 1.2 不变；字号仍 18、颜色/对齐/文案不变。

### 2. 按钮整体放大 20%（取消、看广告两按钮一致）

以现有基线 ×1.2，保持内部视觉比例：

| 项 | 基线 | 放大后（×1.2） |
|---|---|---|
| 按钮文字字号 | 20 | 24 |
| 广告图标尺寸 | 24×24 | 28.8×28.8（取整 29 或保留小数均可，以等比为准） |
| 按钮框 sizeDelta | 120×44 | 144×52.8 |
| 文字/图标水平内缩偏移 | D(16) / D(17) | 同步 ×1.2：D(19.2) / D(20.4) |

- 看广告按钮保持**文字在左、图标在右**；图标仍 `preserveAspect`、白色、`raycastTarget=false`。
- 取消按钮纯文字，跟随放大。
- 两按钮水平位置（左右分列、间距）可随框宽适当外移，避免在屏内拥挤；由你按 750 参考宽口径落地。

## 不改动项（禁区）

- 不改文案、提示文字内容、按钮配色、对齐、点击音效、开奖/试用逻辑、广告位、遮罩与全屏外扩。
- 不动其他 Spawner、`SleepBugAd`、`SurfaceWonder`、`WonderDirector` 及无关面板。
- 不打包导出、不 git 提交、不进 Play 截图；观感由用户在 Unity 内验收。

## 验收标准（缺一项不算完成）

- Unity 编译 **0 error**（存量 warning 保留，不新增 error）。
- 两窗 Msg 字距比上一档再宽 50%；按钮文字、图标、按钮框均放大约 20%，内部比例不变。
- 在 `Docs/工程工作记录.md` 末尾追加一条简短记录：日期（2026-12-12）+ 主题 + 涉及文件 + 要点 + 验证状态。
