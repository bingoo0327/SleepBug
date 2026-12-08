# CC 任务 · 图鉴列表行距微调至 3.5 行 + 事件描述换行避让状态列（2026-12-07）

## 目标

两处：① 生物图鉴与事件图鉴列表，当前首屏约露出 3 行，**小幅收窄**行高/间距到首屏约 3.5 行（3 整行 + 第 4 行露半截），留下滑余地，不要一次压太狠；② 事件图鉴的长描述当前一行铺通栏，压住右侧「遇见次数」状态文字，需把描述列收窄、在约 10~16 个汉字处自然换行，右侧给状态列留出固定空位。

工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

坐标口径：位移/尺寸一律走 `UiSlices.D(x)` / `UiSlices.Ds(w,h)`，不要写死屏幕像素。

## 一、现状基线（已核对，先读代码与 prefab 确认再改）

- `MorphShopPanel.cs`：`rowH = UiSlices.D(136f)`；`vlg.spacing = UiSlices.D(24f)`。
- `MorphShopListRow.prefab`：行高烘焙 `261.5416`（= D(136)×K）。
- 事件行 `ApplyEventLayout` / `RefreshEventDesc`：
  - 右侧 `statusRoot` 宽 `Ds(110f,28f)`，右缘 `-D(12f)`，垂直居中。
  - `descText` 宽度按 `root.width - left(D14) - rightPad(D14)` ≈ 通栏 282，**未给右侧 110 状态列留位**，长描述压到状态字。
  - 折叠阈值 `CollapseMaxChars = 36`（点按展开/收起），这是折叠字数，与列宽换行是两回事，**保留折叠逻辑不动**。

## 二、改动要求

### 2.1 行距小幅收窄（生物 + 事件）

1. 先读出列表视口当前实际设计稿高度 H；目标可见 ≈ 3.5 行，单行节拍（行高 + 间距）≈ H / 3.5。
2. 现状节拍 136 + 24 = 160，按上面反推结果**小幅下调**（行高、间距都可动一点），落到 3.5 行左右即可；不要回到之前 76/2 那种过紧程度。事件行沿用同一套行高下限与间距。
3. 行内元素不得被裁切/压扁：图标尺寸与左缘列不变；名称、介绍左缘同列；右侧按钮/状态垂直居中。

### 2.2 事件描述收窄换行、避让状态列

1. 描述列右缘止步于状态列左侧，留约 `D(12f)` 间隙：
   - 描述宽 ≈ 行宽 `D(310f)` − 左 `D(14f)` − 状态列 `D(110f)` − 间隙 `D(12f)`（≈ D(174f)，约容纳 12 号汉字 13~14 个，落在用户要求的 10~16 字区间）。
2. `descText` 保持 `HorizontalWrapMode.Wrap`，超宽自然折行；不要为凑单行把字号缩小或关掉换行。
3. 名称列 `nameText` 宽度同步收窄，不侵入右侧状态列；名称过长时同样折行或省略，不压状态字。
4. 描述换行后行数增加，事件行高按内容自适应加高（现有 `contentH = D(38) + descH + D(6)` 口径保留），不要把多行描述塞回单行。
5. 代码与 prefab 两边数值同步：`MorphShopListRow.prefab` 行高/LayoutElement、Name/Desc/Status 的位置与宽度对齐代码值；`MorphShopContent.prefab` 视口烘焙值如有牵连一并对齐。

## 三、允许改动的文件

- `Assets/Scripts/View/MorphShopPanel.cs`
- `Assets/Scripts/View/MorphShopListRowView.cs`
- `Assets/Resources/UI/Prefabs/MorphShopListRow.prefab`
- `Assets/Resources/UI/Prefabs/MorphShopContent.prefab`

## 四、验收

1. Unity 编译 **0 error**（`Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳新于被改源码，无新增 CS 报错；存量豁免 `TideWellPreview.cs` CS0162、CS0414×3）。
2. 在 `Docs/工程工作记录.md` 末尾追加一条（UTF-8，沿用现有格式）：

```
## 2026-12-07 图鉴列表行距微调至3.5行 + 事件描述避让状态列换行
- 文件：MorphShopPanel.cs / MorphShopListRowView.cs / MorphShopListRow.prefab / MorphShopContent.prefab
- 要点：行高 136→（实测定值）、间距 24→（实测定值），按视口高度反推首屏约 3.5 行；事件描述列收窄至避让右侧状态列（约 10~16 字换行），Name 列同步收窄；折叠展开逻辑保留
- 验证：编译 0 error；未进 Play，UI 由用户在游戏内验收
```

3. 不进 Play、不截图、不保存场景、不提交 git。

## 五、禁止

- 不改壳头部（标题/花边/Tab/ContentRoot 位置）、不改试用横幅与 Hint 位置。
- 不改解锁/试用/广告逻辑、不改折叠展开/收起交互与文案内容。
- 不改材质/shader/遮罩/图标资源与资源路径，不动调试面板，不换字体；不重构无关文件，命名保持不变。
