# CC 任务：事件图鉴描述行距加大（lineSpacing 1.3）

## 背景
图鉴「事件图鉴」页（垃圾 / 瓶子 / 小虾 / 奇观条目，`MorphShopPanel` → `MorphShopListRowView`）描述文字**两行之间上下间距仍偏挤**，需要加大行距（lineSpacing，行距乘数）。上一轮已给事件行 descText 加了水平字距（`DescTrackingEm = 0.10f`，左上对齐），本轮只动行距，不动水平字距。

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 现状（已核实）
- `Assets/Scripts/View/MorphShopListRowView.cs`
  - 事件行 `BindEvent(...)` → `RefreshEventDesc()`：`descText`（legacy `UnityEngine.UI.Text`，字号 `UiSlices.D(12)`，UpperLeft，Wrap / Overflow）。
  - `RefreshEventDesc()` 已设 `supportRichText / horizontalOverflow / verticalOverflow / alignment`，**未显式设 `lineSpacing`**（走默认 1）。
  - 行高按 `descText.preferredHeight` 自适应：`descH = max(D(28), preferredHeight + D(2))`，再算 `rowH`；行距加大后 `preferredHeight` 会随之增大、行高自动加高，不要写死描述高度。
  - 生物行 `BindBio(...)` 共用同一 `descText`，行距保持默认，不加。

## 允许改的文件（仅 `MorphShopListRowView.cs`）
1. 新增常量：`const float DescLineSpacing = 1.3f;`（事件行描述行距乘数，1 = 标准行距；1.3 ≈ 行距 +30%）。与现有 `DescTrackingEm` 放一起。
2. 在 `RefreshEventDesc()` 写 `descText.text` 之后，给事件行赋值：
   `descText.lineSpacing = DescLineSpacing;`
   （放在设置 overflow / alignment 那段即可，与字距挂载互不影响。）
3. 生物行 `BindBio(...)` 不设行距、不改其字号 / 颜色 / 布局。

## 严禁改动
- 不动水平字距 `DescTrackingEm`、字距组件 `SurfaceWonderLetterSpacing` 及其报幕行为；
- 不改字号、颜色、对齐、文案、换行规则、锚点、右侧状态列布局；不手改 Prefab；
- 不动存档、广告、音效、动画、图鉴解锁逻辑；不重构无关代码、不引入 TMP。

## 验收标准（缺一项不算完成）
1. 事件行 descText `lineSpacing = 1.3`，两行上下间距明显加大；生物行行距保持默认 1；行高随内容自适应、不裁字、不与标题 / 右侧状态列重叠。
2. `Assembly-CSharp.csproj` 0 error CS；存量豁免 `TideWellPreview.cs` CS0162/CS0414×3/CS0649×7、`WxEditor` CS0414×1，不新增 warning。
3. `Docs/工程工作记录.md` 追加：2026-12-10 + 事件图鉴描述行距加大到 1.3 + 涉及文件 + 验证状态（编译 0 error）。
4. 不提交 git、不进 Play 截图。

## 备注
1.3 为起步值；实机若仍挤可再上调 1.35~1.4；若行高过大导致条目间距松散或描述贴到右侧「遇见 ×N」列则下调。注意观察两行描述是否还与标题（名称）垂直间距过近。
