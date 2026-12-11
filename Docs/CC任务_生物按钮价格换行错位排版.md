# CC 任务：修生物图鉴按钮「价格换行错位」排版

## 背景与现象

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，C#）。
- 生物图鉴行右侧操作按钮（Action）显示价格，如 `100000 水滴` / `180000 水滴` / `500000 水滴`。
- 用户实测：按钮里价格数字太长，**最后一个 0 被挤到第二行掉到下方**，文字上下错开、不好看。价格数值本身没问题，纯排版问题。

## 根因（主 Agent 已定位）

- 纯代码构建行：`Assets/Scripts/View/MorphShopPanel.cs` `BuildListRowHierarchy` ≈324–339：
  - Action 按钮 `actionRt` 尺寸 `Ds(52f, 28f)`，右锚 `(-D(6f), 0)`；
  - `actionLabel` 尺寸 `Ds(52f, 26f)`，字号设计值 `16`，`TextAnchor.MiddleCenter`；
  - `MakeLabel` 里 `t.horizontalOverflow = HorizontalWrapMode.Wrap`（≈993 行），文本允许换行。
- 行 Prefab 兜底：`Assets/Scripts/View/MorphShopListRowView.cs` ≈371–381：Action 固定 `Ds(52f, 28f)`、`actionLabel.fontSize = D(16)`。
- 结论：52 宽装不下最长价格文案，Wrap 换行导致末位数字掉到第二行。

## 要求改动

### 1. Action 按钮/label 加宽 + 字号小幅下调，保证单行

- 评估行内右侧可用宽度（不要压到左侧名称/描述区：名称/描述 `textL=D(92)`、宽 `D(152)`），把 Action 按钮与 label 宽度加到能**单行**放下最长文案 `500000 水滴`。
- 价格字号可在现有 16 基础上**小幅下调一档**（按实际单行适配取值，如 13–14，以能单行放下最长价格为准）；短文案（装备 / 使用中 / 领取 / 遇见后解锁 / 奇迹）观感保持不变。
- 文字水平 + 垂直居中，单行内不上下错开、不偏左偏右。

### 2. Action label 关闭自动换行

- Action 按钮的价格/状态 label：`horizontalOverflow = HorizontalWrapMode.Overflow`（不再 Wrap 掉行）；`verticalOverflow` 保持 `VerticalWrapMode.Overflow`。
- 仅对 Action label 做此调整，不要改动名称/描述/状态 label 的换行与对齐。

### 3. 两处代码口径必须一致

- 纯代码构建：`MorphShopPanel.cs` `BuildListRowHierarchy`（Action 尺寸、label 尺寸、字号、overflow）。
- Prefab 行兜底：`MorphShopListRowView.cs` ≈371–381 的 Action 尺寸/字号兜底，与上面保持一致；确保烘焙 Prefab 行也被代码兜底校正到同一布局。
- 若 Action 宽度调整后，右侧锚点位置需相应微调（右锚偏移），保证按钮靠右、与行内其他元素对齐。

## 明确不许动

- 不改四只生物价格数值（`Zhangyu=30000`、`Pangxie=100000`、`CannonJelly=180000`、`CrownJelly=500000`），不改名称/描述/解锁前置/概率/技能数值。
- 不改名称、描述、状态 label 的字号/换行/颜色；不动事件图鉴行、分隔线、图标与其他界面。
- 不重构无关文件、不动存档键、不动音效/动画/美术资产；不提交 git、不进 Play、不截图、不出包。

## 验收标准

1. `dotnet build Assembly-CSharp.csproj --no-incremental -v:m -nologo`（工程根下）生成成功，**0 error**；warning 仅限存量豁免（`TideWellPreview.cs` CS0162/CS0414/CS0649、`WxEditor` CS0414 等），不得新增 warning。
2. `git diff` 复核改动仅限 `MorphShopPanel.cs` / `MorphShopListRowView.cs` 的 Action 按钮排版落点；价格、文案、其他行无变化。
3. 在 `Docs/工程工作记录.md` 追加一条记录（日期 2026-12-10、主题、涉及文件、要点、验证状态），沿用既有格式。
4. UI 观感与单行效果以用户游戏内验收为准；CC 不进 Play、不截图。
