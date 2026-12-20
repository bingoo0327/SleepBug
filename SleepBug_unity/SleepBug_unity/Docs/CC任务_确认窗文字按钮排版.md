# CC 任务：电视 / 宝箱「看广告」确认窗 文字与按钮排版调整

## 背景

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3）。
- 两个确认窗目前排版偏挤、按钮偏细：
  - 宝箱：`Assets/Scripts/View/RewardBoxSpawner.cs`（`ShowAdConfirm` / `MakeLabel` / `MakeConfirmButton`）。
  - 电视（试用皮肤）：`Assets/Scripts/View/MorphShopPanel.cs`（`ShowTrialAdConfirm` / `MakeLabel` / `MakeTrialAdButton`）。
- 两窗代码对称，本次**两窗同口径改**，不要只改一个。

## 改动要求

### 1. 顶部提示文字（Msg，两窗一致）

- 字号从基线 20 缩小一点点，落到 18（允许 ±1px 微调，以不换行、不贴边为准）。
- 字距拉开：复用项目现有字距补丁 `SurfaceWonderLetterSpacing`（`Assets/Scripts/View/SurfaceWonderView.cs` L187 起，`Ensure(Text, trackingEm, centerAlign)`）。Msg 为 MiddleCenter 居中，`centerAlign = true`；`trackingEm` 取 0.08～0.10 区间（参照奇观正文 0.12，本窗略收），由你按实际疏朗度定一个定值。
- 行距适当加大缓解两行拥挤：`msgText.lineSpacing` 从默认 1 调到 1.2 左右。
- 文字颜色、对齐、文案、换行规则、raycastTarget 不变。

### 2. 底部按钮（取消 / 看广告，两窗一致）

- 按钮文字字号从基线 18 放大一点，落到 20；保持加粗（现有 `FontStyle.Bold` + `UiFontBold` 映射口径不变）。
- 「看广告」按钮内图标与文字**左右交换**：
  - 现状：图标在左、文字在右（icon 锚左中 `anchor 0,0.5`，text 右移 `x=D(16)`）。
  - 目标：**文字在左、图标在右**。text 锚左中、icon 锚右中（`anchor 1,0.5` / `pivot 1,0.5`，右侧留与原左侧对称的偏移），图标仍 24×24、`preserveAspect`、白色、`raycastTarget=false`；整组在按钮内视觉居中。
  - 「取消」按钮纯文字，不挂图标。

## 不改动项（禁区）

- 不改确认窗文案、提示文字内容、按钮配色、点击音效、开奖/试用逻辑、广告位 ID、遮罩与全屏外扩。
- 不动其他 Spawner、`SleepBugAd`、`SurfaceWonder`、`WonderDirector` 及无关面板。
- 不打包导出、不 git 提交、不进 Play 截图；排版效果由用户在 Unity 内验收。

## 验收标准（缺一项不算完成）

- Unity 编译 **0 error**（存量 warning 保留，不新增 error）。
- 两窗 Msg 字号变小、字距行距放宽；按钮字加粗放大；看广告按钮字左图标右。
- 在 `Docs/工程工作记录.md` 末尾追加一条简短记录：日期（2026-12-12）+ 主题 + 涉及文件 + 要点 + 验证状态。
