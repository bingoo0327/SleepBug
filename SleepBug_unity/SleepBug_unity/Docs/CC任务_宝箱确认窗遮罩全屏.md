# CC 任务：宝箱广告确认窗黑色遮罩全屏外扩（修上下漏空）

## 背景与根因

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`。
- 反馈：宝箱「是否看广告」确认窗弹出时，底下黑色遮罩**上下有漏空**，背景海面/物体从顶部刘海一带和底部 Home 指示条一带透出来，需要遮罩全屏遮挡。
- 排查结论（已对照既有已修遮罩）：
  - HUD 根 Canvas 挂了 `UiSafeArea`，根矩形被裁进安全区；确认窗挂到该根 Canvas 下。
  - `Assets/Scripts/View/RewardBoxSpawner.cs` 的 `ShowAdConfirm`：根 Overlay 与 `Dim` 节点都只调了本地 `Stretch(rt)`（anchorMin=0,0 / anchorMax=1,1 / offset=0），**铺满父安全区矩形就结束了**，没有调用 `UiSafeArea.StretchToScreen(rt)` 把遮罩锚点外扩到物理屏幕，所以安全区外的上下两条漏背景。
  - 同类已修遮罩参照：`Assets/Scripts/View/TidePickHudView.cs` L47-58、`Assets/Scripts/View/SurfaceWonderView.cs` L106——Dim 节点先 stretch，再 `UiSafeArea.StretchToScreen(dimRt)` 外扩到物理屏幕。

## 目标

宝箱广告确认窗的黑色遮罩**铺满整块物理屏幕**，上下不再漏出背景；文字与按钮仍保持屏幕居中，布局不变。

## 允许改动的文件

- 主改：`Assets/Scripts/View/RewardBoxSpawner.cs`。
- 同类核对：`Assets/Scripts/View/MorphShopPanel.cs` 的试用广告确认窗（`ShowTrialAdConfirm`）若其 Dim 同样只 stretch、缺 `StretchToScreen`，一并按相同口径补齐，保持两窗遮罩一致；若已正确外扩则不动。
- 除此之外不改其他文件。

## 具体要求

1. `RewardBoxSpawner.ShowAdConfirm` 的 `Dim` 节点：在现有 `Stretch(dimRt)` 之后，补 `UiSafeArea.StretchToScreen(dimRt)`（对齐 TidePickHudView L58）。
2. 遮罩保持 `raycastTarget = true`，全屏拦截点击（点遮罩=取消，沿用现有 `CancelAdConfirm`）；不要让点击穿到水母/底栏。
3. 根 Overlay 节点、文字 `Msg`、取消/看广告按钮的锚点、位置、尺寸、文案、配色、音效**一律不动**；只修遮罩外扩。
4. 若核对 `MorphShopPanel` 试用确认窗缺同样的外扩，用同一方法补齐其 Dim 节点，不改其文案/按钮布局。

## 验收标准（缺一项不算完成）

- Unity 工程编译 **0 error**（存量 warning 保留，不新增 error）。
- 确认窗遮罩铺满物理整屏，上下无背景漏出；居中文字与两按钮位置不变。
- 在 `Docs/工程工作记录.md` 末尾追加一条简短记录：日期（2026-12-12）+ 主题 + 涉及文件 + 要点 + 验证状态。

## 禁区

- 不改确认窗文案、按钮布局/配色/音效、开奖逻辑、广告位。
- 不动其他 Spawner、`SleepBugAd`、`SurfaceWonder`、`WonderDirector`。
- 不打包导出、不 git 提交、不进 Play 截图；遮罩全屏效果由用户在 Unity 验收。
