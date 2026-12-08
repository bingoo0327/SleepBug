# CC 任务 · 图鉴列表间距再收窄至首屏 3.5 格（2026-12-07）

## 目标

上一轮后实机初始仍只看到 3 格，间距仍偏宽。**优先收窄行间距 spacing**（行高小幅配合），把生物/事件列表首屏调到约 3.5 格（3 整行 + 第 4 行露半截）。

工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

坐标口径：位移/尺寸走 `UiSlices.D(x)` / `UiSlices.Ds(w,h)`，不写死屏幕像素。

## 一、现状基线（已核对）

- `MorphShopPanel.cs`：`rowH = UiSlices.D(134f)`；`vlg.spacing = UiSlices.D(22f)`。
- `MorphShopListRowView.cs`：生物行 `SetRowHeight(UiSlices.D(134f))`；事件行 `minRow = UiSlices.D(134f)`，行高按 `contentH = D(38) + descH + D(6)` 自适应加高。
- 事件描述列宽 `D(174f)` 避让右侧 `D(110f)` 状态列，**保留不动**。
- 上一轮按静态视口 546 设计稿单位反推，但实机只见 3 格——需先查真实渲染行高是否被描述两行撑过 134。

## 二、改动要求

1. 先核对：列表视口当前真实可用设计稿高度；生物行、事件行在实机布局下的实际行高（名称+描述两行时是否超过 134 被撑高）。
2. **主调间距**：`vlg.spacing` 由 `D(22f)` 收窄到 `D(10f)~D(14f)` 区间；行高 `rowH`/`minRow` 可在 `D(128f)~D(134f)` 小幅配合下调。最终以首屏可见 ≈ 3.5 格为准，不要再压到过紧（避免回到 76/2）。
3. 描述两行的生物行、多行事件行不得被裁切或叠到下一行；事件描述换行宽度、状态列避让、折叠/展开逻辑保持上一轮口径不变。
4. 代码与 prefab 同步：`MorphShopListRow.prefab` 行高/LayoutElement、Name/Desc/Status 位置宽度对齐代码值；`MorphShopContent.prefab` 视口烘焙值如有牵连一并对齐。

## 三、允许改动的文件

- `Assets/Scripts/View/MorphShopPanel.cs`
- `Assets/Scripts/View/MorphShopListRowView.cs`
- `Assets/Resources/UI/Prefabs/MorphShopListRow.prefab`
- `Assets/Resources/UI/Prefabs/MorphShopContent.prefab`

## 四、验收

1. Unity 编译 **0 error**（`Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳新于被改源码，无新增 CS 报错；存量豁免 `TideWellPreview.cs` CS0162、CS0414×3）。
2. 在 `Docs/工程工作记录.md` 末尾追加一条（UTF-8，沿用现有格式）：

```
## 2026-12-07 图鉴列表间距再收窄至首屏 3.5 格
- 文件：MorphShopPanel.cs / MorphShopListRowView.cs / MorphShopListRow.prefab / MorphShopContent.prefab
- 要点：spacing 22→（实测定值）、行高 134→（实测定值）；优先压间距，按真实视口与渲染行高反推首屏约 3.5 格；描述两行不裁切，事件描述避让状态列口径保留
- 验证：编译 0 error；未进 Play，UI 由用户在游戏内验收
```

3. 不进 Play、不截图、不保存场景、不提交 git。

## 五、禁止

- 不改壳头部、试用横幅、Hint 位置；不改解锁/试用/广告逻辑、折叠展开交互与文案。
- 不改材质/shader/遮罩/图标资源与资源路径，不动调试面板，不换字体；不重构无关文件，命名不变。
