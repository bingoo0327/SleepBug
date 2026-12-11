# CC 任务：结算页双按钮下划线等宽对称 + 中央水滴缩小

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景与根因
潮涌井结算页底部两个按钮：左「确定」、右「看广告双倍」。两条下划线当前算法不一致，导致一长一短、左右不对称：
- 「确定」下划线：宽 = 文字 preferredWidth × 1.5，高 `UiSlices.D(33f)`，偏移 `(0,-D(3))`。
- 「看广告双倍」下划线：宽 = 文字 preferredWidth（×1.0），高/偏移沿用 Prefab 初始值（高 22、偏移 3）。
两按钮文字字数不同（2 字 / 5 字），线宽随字数缩放，所以两条线宽窄不一。

## 目标
1. 两条下划线**等宽、等高、同偏移、左右对称**：线在各自标签底部居中（x=0），按钮本身已在 X=-170 / +170 对称排布，线等宽后整体居中对称。
2. 线宽不再随各按钮文字字数缩放，统一用固定设计值；宽高相对 52px 字号取中间平衡值。
3. 中央水滴图标与外圈光圈整体缩小一档。

## 允许改动的文件（仅此两个）
- `Assets/Scripts/View/TideWellPreview.cs`
- `Assets/Scripts/View/TideSettleHudView.cs`

## 具体改动

### 1. 两条下划线统一参数（起步值，实机由用户验收微调）
- 统一宽：设计 **210**；统一高：设计 **28**；底部偏移：**-3**（设计 px）；水平居中 x=0。
- 宽高统一走 `UiSlices.Ds(210f, 28f)`，偏移 `new Vector2(0f, -UiSlices.D(3f))`；不要一条用 `D()`、一条用原始像素，保证两条线数值与缩放口径完全一致。
- 保留 Underline 节点原有锚点/枢轴（anchorMin=anchorMax=(0.5,0)、pivot=(0.5,1)），不要改锚点与枢轴。

### 2. `TideWellPreview.cs` —— 运行布局覆盖路径
- `ApplySettleHudLayout`（约 2351 行）：
  - 确定按钮下划线：删掉 `preferredWidth × 1.5` 的宽计算，改为上面的统一固定宽高/偏移；取不到 Underline 节点时保持原兜底、不要压成 0。
  - 中央水滴 `Drop`：`sizeDelta` 由 `160×160` 改为 **`124×124`**；位置 `y=120` 不变。
  - 外圈光圈 `DropGlow`：`sizeDelta` 由 `280×280` 改为 **`216×216`**；位置 `y=120` 不变。
- `EnsureSettleAdIcon`（约 2431 行）：
  - 双倍按钮下划线：删掉按 `label.preferredWidth` 设宽的逻辑，改为与确定按钮**完全相同**的统一固定宽高/偏移。
- 建议在本文件提私有常量（如 `SettleUnderlineW=210f`、`SettleUnderlineH=28f`、`SettleUnderlineOffY=3f`）供两处复用，避免口径漂移。

### 3. `TideSettleHudView.cs` —— 纯代码兜底构建路径（BuildCode）
- 与上面保持完全一致：确定 / 双倍两条下划线同宽 `Ds(210,28)`、同偏移 `-D(3)`；`Drop` 124×124、`DropGlow` 216×216。
- 该文件内若用独立常量，注释标明「与 TideWellPreview 结算下划线/水滴尺寸必须一致」。

## 严禁
- 不改 Prefab 序列化值（运行时代码会覆盖）；不改动标题「结算」、两侧花边、分数文字、按钮位置/字号/颜色、字体、广告逻辑、音效、动画、存档。
- 不重构无关代码，不顺手扩展任务；不动生物/事件图鉴与其他界面。

## 验收
1. 两条下划线宽度、高度、偏移完全相同；左右按钮 X=-170/+170 不变；水滴与光圈已缩小。
2. `Assembly-CSharp.csproj` **0 error CS**；存量豁免：`TideWellPreview.cs` CS0162 / CS0414×3 / CS0649×7、`WxEditor` CS0414×1，不新增 warning。
3. 核对 Prefab `Resources/UI/Prefabs/TideSettleHud` 内 `Confirm/T/Underline`、`Double/T/Underline`、`Drop`、`DropGlow` 节点存在（仅核对，不改 Prefab）。
4. 在 `Docs/工程工作记录.md` 追加一条：2026-12-10 + 结算双按钮下划线等宽对称、水滴缩小 + 涉及文件 + 验证状态（编译 0 error）。
5. 不提交 git、不进 Play 截图、不打包；UI/真机观感由用户自行验收。
