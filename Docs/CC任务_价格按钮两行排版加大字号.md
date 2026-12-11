# CC 任务：价格按钮改两行（数字一行 / 水滴一行），字号加大

## 背景与现象

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，C#）。
- 生物图鉴行右侧 Action 按钮上一轮把价格压成单行、字号 11（`500000 水滴` 单行）。用户反馈 **11 号偏小**，要求：**数字单独一行，「水滴」放到下面一行**，字号再大一点点，两行排版居中不错开。

## 当前落点（主 Agent 已定位）

- 纯代码构建：`Assets/Scripts/View/MorphShopPanel.cs` `BuildListRowHierarchy` ≈324–339：
  - Action `actionRt` 尺寸 `Ds(66f, 28f)`，右锚 `Vector2.zero`；
  - `actionLabel` 尺寸 `Ds(66f, 26f)`，字号设计值 `11`，`TextAnchor.MiddleCenter`；
  - 价格文案在 ≈447 行：`form.Cost <= 0 ? "领取" : form.Cost + " 水滴"`。
- Prefab 行兜底：`Assets/Scripts/View/MorphShopListRowView.cs` ≈371–387：Action `Ds(66,28)`、`actionLabel.fontSize = D(11)`、`horizontalOverflow=Overflow`、`verticalOverflow=Overflow`。

## 要求改动

### 1. 价格文案拆两行：上行数字，下行「水滴」

- 价格文案改为：数字一行、`水滴` 第二行（用换行符 `\n` 分隔），例如 `500000\n水滴`。
- Action label 对齐保持 `MiddleCenter`，两行整体垂直 + 水平居中，不错上错下、不偏左偏右。
- 短文案分支**保持单行**，不要拆两行：`装备` / `使用中` / `领取` / `遇见后解锁` / `奇迹` / `已拥有`。

### 2. 字号从 11 上调一档，数字单行放下

- 字号在 11 基础上加大（目标 13 左右，以第一行 6 位数字 `500000` 能在按钮宽度内单行放下、不挤不换行为准；第二行「水滴」两字自然居中）。
- 若两行文案在 28 高度内偏挤，可把 Action 按钮/label 高度适当加高（行高 124 内右侧空间充足，不要压到左侧名称/描述区）。
- 横向：数字行不换行（`horizontalOverflow=Overflow`）；纵向：允许显示两行。

### 3. 两处代码口径一致

- 纯代码构建 `MorphShopPanel.cs`：Action 尺寸、label 尺寸、字号、对齐、换行口径。
- Prefab 行兜底 `MorphShopListRowView.cs`：与上面一致，确保烘焙 Prefab 行也被代码校正到同一两行排版。

## 明确不许动

- 不改四只生物价格数值（`Zhangyu=30000`、`Pangxie=100000`、`CannonJelly=180000`、`CrownJelly=500000`），不改名称/描述/解锁前置/概率/技能数值。
- 不改名称、描述、状态 label 的字号/换行/颜色；不动事件图鉴行、分隔线、图标与其他界面。
- 不重构无关文件、不动存档键、不动音效/动画/美术资产；不提交 git、不进 Play、不截图、不出包。

## 验收标准

1. `dotnet build Assembly-CSharp.csproj --no-incremental -v:m -nologo`（工程根下）生成成功，**0 error**；warning 仅限存量豁免（`TideWellPreview.cs` CS0162/CS0414/CS0649、`WxEditor` CS0414 等），不得新增 warning。
2. `git diff` 复核改动仅限 `MorphShopPanel.cs` / `MorphShopListRowView.cs` 的 Action 按钮两行排版落点；价格、文案、其他行无变化。
3. 在 `Docs/工程工作记录.md` 追加一条记录（日期 2026-12-10、主题、涉及文件、要点、验证状态），沿用既有格式。
4. 两行观感与字号大小以用户游戏内验收为准；CC 不进 Play、不截图。
