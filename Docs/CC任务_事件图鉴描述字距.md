# CC 任务：事件图鉴描述字距拉开（左上对齐字距补丁）

## 背景
图鉴「事件图鉴」页（垃圾 / 瓶子 / 小虾 / 奇观条目列表，`MorphShopPanel` → `MorphShopListRowView`）每条描述文字当前字距偏密，需要把水平字距拉开一点。报幕弹窗（SurfaceWonder）已用 `SurfaceWonderLetterSpacing`（BaseMeshEffect 逐字平移）做过字距，但那套是按 **MiddleCenter 居中对齐**做行内补偿的；图鉴描述 `descText` 是 **UpperLeft 左上对齐**，直接复用会整体右偏，需要给组件补一个左上对齐模式。

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 现状（已核实）
- `Assets/Scripts/View/MorphShopListRowView.cs`
  - 事件行字段 `descText`（Text），字号 `UiSlices.D(12)`，对齐 `TextAnchor.UpperLeft`，`HorizontalWrapMode.Wrap` / `VerticalWrapMode.Overflow`。
  - 事件行 `BindEvent(...)` → `RefreshEventDesc()` 写 `descText.text`；生物行 `BindBio(...)` 不挂字距。
  - 行可能被复用做事件 / 生物切换，挂载必须幂等。
- `Assets/Scripts/View/SurfaceWonderView.cs`
  - `SurfaceWonderLetterSpacing : BaseMeshEffect`，常量 `trackingEm`，静态 `Ensure(Text body)` 硬编码 `trackingEm = BodyTrackingEm(0.12f)`；`ModifyMesh` 内逐字右移 `k*spacing`，并做居中补偿 `shiftAll = -(n-1)*spacing*0.5f`。
  - 报幕 `bodyText` 为 MiddleCenter，行为不能变。

## 允许改的文件（仅限这两个脚本）

### 1. `Assets/Scripts/View/SurfaceWonderView.cs`
扩展 `SurfaceWonderLetterSpacing`，保持报幕现有行为不变：
- 增加字段 `public bool centerAlign = true;`（默认 true = 原居中补偿行为）。
- 增加重载 `public static void Ensure(Text body, float trackingEm, bool centerAlign)`：
  - `body == null` 返回；已存在组件则复用（不重复 AddComponent）；
  - 给已有/新组件设置 `trackingEm` 与 `centerAlign`。
- 保留原 `Ensure(Text body)` 单参版本，内部转调 `Ensure(body, BodyTrackingEm, true)`，报幕调用点不改。
- `ModifyMesh` 调整：
  - `centerAlign == true`：维持现有居中补偿 `shiftAll = -(n-1)*spacing*0.5f`；
  - `centerAlign == false`（左上对齐）：**不做整行补偿**，`shiftAll = 0`，逐字仅右移 `k*spacing`，行首字保持在原位。
  - 其余逻辑（换行判定、quad 遍历、空格/换行不产 quad、`trackingEm <= 0` 早退）保持不变。

### 2. `Assets/Scripts/View/MorphShopListRowView.cs`
- 新增字距常量：`const float DescTrackingEm = 0.10f;`（事件行描述字距，相对字号 em；12px 字号下约 1.2px，调大更疏、调小更密）。
- 在事件行 `RefreshEventDesc()` 写完 `descText.text` 之后（或 `BindEvent` 内），对 `descText` 调：
  `SurfaceWonderLetterSpacing.Ensure(descText, DescTrackingEm, false);`（左上模式）。
- 生物行 `BindBio(...)` 开头：若 `descText` 上挂有 `SurfaceWonderLetterSpacing`，销毁该组件（防止行复用残留导致生物行被加上字距）：
  `var fx = descText != null ? descText.GetComponent<SurfaceWonderLetterSpacing>() : null; if (fx != null) Destroy(fx);`
- 标题 `nameText`、右侧状态 `statusText` 不加字距。

## 严禁改动
- 不改字号、颜色、对齐、文案、换行规则、行高 / 布局 / 锚点；不动报幕弹窗的标题与正文现有行为。
- 不手改 Prefab；不动生物图鉴行的图标与操作按钮；不动存档、广告、音效、动画、队列逻辑。
- 不重构无关代码；不新增 TextMeshPro。

## 验收标准（缺一项不算完成）
1. 事件行 `descText` 左上对齐、带 0.10em 字距；报幕 `bodyText` 居中补偿与 0.12em 不变；生物行不带字距。
2. 编译 `Assembly-CSharp.csproj`：0 error CS；存量豁免 `TideWellPreview.cs` CS0162/CS0414×3/CS0649×7、`WxEditor` CS0414×1，不得新增 warning。
3. 在 `Docs/工程工作记录.md` 追加：日期（2026-12-10）+ 主题（事件图鉴描述字距拉开）+ 涉及文件 + 要点 + 验证状态（编译 0 error）。
4. 不提交 git、不进 Play 截图；UI/真机观感由用户自行验收。

## 备注
0.10em 为起步值；若实机仍偏密可再上调到 0.12~0.14em，若文字右扩贴到右侧状态列或折行异常则下调。注意图鉴描述行宽有限，字距加大后留意末行不要顶到右侧「遇见 ×N」状态列。
