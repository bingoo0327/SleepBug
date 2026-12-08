# CC 任务：图鉴生物行图标放大 1.8 倍 + 微调位置

## 只改两个文件
1. `Assets/Scripts/View/MorphShopPanel.cs` → `BuildListRowHierarchy`（第 245 行起）
2. `Assets/Scripts/View/MorphShopListRowView.cs` → `BindBio` 与 `ApplyBioLayout`

**不许**改事件行（BindEvent / ApplyEventLayout）、不许改文案、字体、颜色、其它 UI、不改 shader 与材质、不改布局之外的任何逻辑。

## 参数（全部按设计单位 D/ Ds，保持现有写法）

### A. MorphShopPanel.BuildListRowHierarchy
- `rowH` 由 `UiSlices.D(108f)` 改为 `UiSlices.D(132f)`，其余 rowW 310 不变
- `iconRt`：尺寸由 `UiSlices.Ds(72f, 72f)` 改为 `UiSlices.Ds(108f, 108f)`；
  `anchoredPosition` 由 `(UiSlices.D(8f), 0f)` 改为 `(UiSlices.D(10f), UiSlices.D(6f))`（右移 2、上移 6）
- `faceRt` 的 `offsetMin/offsetMax` 由 `±UiSlices.D(6f)` 改为 `0`（图标撑满 108，视觉 60→108 即 1.8 倍）
- `textL` 由 `UiSlices.D(92f)` 改为 `UiSlices.D(118f)`
- Name：位置 `(textL, -UiSlices.D(14f))`，尺寸由 `UiSlices.Ds(120f, 28f)` 改为 `UiSlices.Ds(80f, 28f)`
- Desc：位置 `(textL, -UiSlices.D(46f))`，尺寸由 `UiSlices.Ds(118f, 48f)` 改为 `UiSlices.Ds(80f, 60f)`

### B. MorphShopListRowView
- `BindBio` 里 `SetRowHeight(UiSlices.D(108f))` 改为 `SetRowHeight(UiSlices.D(132f))`
- `ApplyBioLayout` 里的数值同步：
  - `left` = `UiSlices.D(118f)`
  - Name：`anchoredPosition` `(left, -UiSlices.D(14f))`，`sizeDelta` `UiSlices.Ds(80f, 28f)`
  - Desc：`anchoredPosition` `(left, -UiSlices.D(46f))`，`sizeDelta` `UiSlices.Ds(80f, 60f)`
  - 其余 status / action 的锚点与尺寸保持不变
- `ApplyCommon` 里 `iconFace.preserveAspect` 逻辑不动（闪卡材质走 ApplyHoloIcon）

## 验收
- Unity 编译 0 error；不进入 Play、不截图
- 汇报里给出改动前后的数值对照（行高、图标尺寸、文字列起点、name/desc 尺寸）
- 在 `Docs/工程工作记录.md` 的 `## 2026-12-03 图鉴图标改幻彩闪卡材质` 条目里补一行「后续微调：图标 60→108（×1.8），rowH 108→132，textL 92→118」，不要新起条目
