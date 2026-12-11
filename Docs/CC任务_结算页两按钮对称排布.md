# CC任务：潮涌井结算页「确定 / 看广告双倍」两按钮对称排布

## 日期
2026-12-08

## 背景
潮涌井结算界面（TideSettleHud）底部两个操作按钮：左侧「确定」（Confirm）、右侧「看广告双倍」（Double）。现状两按钮不等宽、左右位置不对称，右侧看广告按钮贴到右边缘。要求两按钮对齐排好、左右对称舒服，字号与下划线一致。

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 现状坐标（参考分辨率 750×(844×K)，K=1.9231；锚点中心 pivot(0.5,0.5)，位置为相对根中心的 Unity px）
- Confirm：`anchoredPosition=(-180,-280)`，`sizeDelta=(280,120)`，文案「确定」
- Double：`anchoredPosition=(200,-280)`，`sizeDelta=(420,120)`，文案「看广告双倍」
- 两按钮字号均 52；下划线统一取 Double 文字 `preferredWidth`，高度 `UiSlices.D(22f)`、偏移 `UiSlices.D(3f)`（已一致，保留口径）

## 改动目标
1. **水平居中对称**：两按钮等宽、等高（高保持 120），中心以屏幕中线为轴镜像（X 坐标互为正负），Y 一致；左右留白相等、都不贴边，两按钮中间间距均匀。
2. **等宽口径**：两按钮容器统一同一宽度 W（按较长文案「看广告双倍」5 字、52 字号的 preferredWidth 留余量确定；不得让右按钮右边缘超过参考半宽 375，左右各留出不小于现有其它按钮边距的安全留白）。
3. **字号一致**：两标签字号保持 52，不改字号。
4. **下划线一致**：两道下划线等宽（取较长文案 preferredWidth）、等高 `D(22f)`、相对文字纵向偏移一致 `D(3f)`；标签均 `MiddleCenter`。
5. 右按钮（Double）不得再贴右边缘。

## 必须同步的三处（避免运行时被后写覆盖打架，值要一致）
- `Assets/Scripts/View/TideSettleHudView.cs` → `BuildCode(...)` 内 `MakeOpenBtn(...)` 两次调用的位置与尺寸（约 118–121 行）。
- `Assets/Scripts/View/TideWellPreview.cs` → `ApplySettleHudLayout(...)` 内两处 `PlaceSettleActionBtn(...)`（约 2222–2223 行）。
- `Assets/Scripts/View/TideWellPreview.cs` → `EnsureSettleAdIcon(...)` 内 Double 的 `anchoredPosition` / `sizeDelta`（约 2284–2285 行）。
三处最终采用同一组对称后的中心 X 与宽度 W；Y 维持 -280。

## 允许改动的文件
- `Assets/Scripts/View/TideSettleHudView.cs`
- `Assets/Scripts/View/TideWellPreview.cs`
- `Docs/工程工作记录.md`（末尾追加一条记录）

## 明确不要做
- 不动标题「结算」、两侧花边、中央水滴/光晕、分数、底角花边等其它元素的位置与尺寸。
- 不改按钮业务逻辑（确定回开始界面、看广告翻倍、禁用态、文字变色/「已双倍」文案），不改音效、音量、配色。
- 不动其它面板（潮涌开始帘、技能面板、三选一、退出确认等）的按钮布局。
- 不重构无关代码，不提交 git。

## 验收标准
1. 结算页两按钮等宽等高、中线镜像对称、左右留白一致不贴边、中间间距均匀；字号 52 一致；两道下划线等宽等高同偏移。
2. 编译 0 error（CS），无新增 warning CS；存量豁免 warning（`TideWellPreview.cs` CS0162、CS0414×3）维持原状。
3. `Docs/工程工作记录.md` 末尾追加：日期 + 主题 + 涉及文件 + 要点（对称坐标/宽度/字号/下划线口径）+ 验证状态。
4. 不进 Play 截图、不保存场景；实机观感由用户在游戏内验收。
