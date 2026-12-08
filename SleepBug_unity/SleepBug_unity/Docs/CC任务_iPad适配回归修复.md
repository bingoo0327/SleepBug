# CC 任务：iPad 适配回归修复（UiSafeArea 根节点兼容 + 贴底元素复核）

## 背景与目标

工程：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，WebGL/微信小游戏，手机竖屏）。

上一轮 P0 适配做了两件事：① 8 个运行时 CanvasScaler 改 `referenceResolution=UiSlices.RefRes`、`matchWidthOrHeight=1`（高度优先）；② 新增公共安全区组件 `Assets/Scripts/View/UiSafeArea.cs`，挂到 8 个 Canvas 根。

用户验收反馈：**适配改动后 UI 出错**（手机模拟器上也能复现）。已复核：手机档宽高比 0.4621 与设计稿同比例，`match=0.5` 与 `match=1` 缩放系数相同（均 0.5200），因此手机上的回归与 match 无关，**最可疑是新加的 `UiSafeArea` 对根 RectTransform 的处理**。

口径常量：`Assets/Scripts/View/UiSlices.cs` 中 `RefRes = new Vector2(750f, 844f*1.9231f)`；`D()/Ds()` 为设计稿像素换算，布局数值走 `D()`，不要手写死参考分辨率。

## 已核对的疑点（诊断重点）

1. **根节点锚点形态不一致**：`UiSafeArea` 目前按"全屏 stretch 根"写安全区内缩 offset，但：
   - 6 个 prefab 根序列化出来是单点锚点 `anchorMin=anchorMax=(0,0)`、`sizeDelta=(0,0)`；
   - `DepthHUD.cs` 代码根 `BuildCodeRoot` 未做 StretchFull（`UiModalShell.cs` 代码根有 `StretchFull(rootRt)`，可对齐）。
   - 在非 stretch 根上直接写 `offsetMin/offsetMax`，会被 RectTransform 按"单点锚点 + sizeDelta 反解"，可能把根尺寸/位置算坏，进而导致子元素错位或裁切。
2. **贴底元素被挤出**：启动页忠告标题 / 适龄提示 / 版本号、主 HUD 底栏、弹窗 Footer 等是"顶部锚点 + 大 Y"贴底定位；安全区把根底部上移后，这些元素可能落到根底之外。

## 改动项（白名单）

### A. 修复 `UiSafeArea.cs` 根归一化（主改动，必做）

文件：`Assets/Scripts/View/UiSafeArea.cs`

在 `Apply()` 计算安全区 offset **之前**，先把挂载根归一化为全屏 stretch：
- `anchorMin = Vector2.zero`；`anchorMax = Vector2.one`；
- `pivot = (0.5, 0.5)`；`offsetMin = offsetMax = Vector2.zero`；
- 然后再按 `Screen.safeArea` 归一化边距写内缩 `offsetMin/offsetMax`（现有 left/bottom/right/top 计算保留）；
- safeArea 为全屏（无刘海/无圆角）时 offset 全 0 的分支保留；
- 保留现有 `_applying` 防递归、`OnEnable`/`OnRectTransformDimensionsChange`/`Update` 三时机刷新、`Ensure(GameObject)` 静态兜底；
- 只调根矩形，**不缩放子内容、不改任何子级锚点与布局**。

注意：归一化锚点只作用于挂 `UiSafeArea` 的根节点本身，不要遍历改子节点。

### B. 代码根补 StretchFull（加固，必做）

文件：`Assets/Scripts/View/DepthHUD.cs`

在 `BuildCodeRoot` 内 Canvas/Scaler/GraphicRaycaster/UiSafeArea 挂完后，像 `UiModalShell.cs` 那样取根 `RectTransform` 做一次 StretchFull（anchorMin=0,0 / anchorMax=1,1 / pivot=0.5,0.5 / offset 0），消除单点锚点根。其余代码构建根（UiModalShell/TidePegPlay/SurfaceWonderView/BootstrapCover/BootstrapLoading/SleepBugDebugHud/TideWellPreview）逐个核对：未 StretchFull 的一并补齐；已有的不动。

### C. 贴底元素复核（保守，实测出屏才改）

先诊断下列界面最靠底元素在手机（390×844）与 iPad 竖屏（768×1024、820×1180、1024×1366）下是否落在屏内、有无被安全区挤出：
- 启动页 `BootstrapCover`：AdviceTitle / AdviceBody / AgeHint / AgeBadge / Version；
- 主 HUD `DepthHUD`：底栏三入口与数字标签；
- 弹窗 `UiModalShell`：Footer 水滴图标与数量文字；
- Loading `BootstrapLoading`：进度条与提示文字。

原则：距底余量足够的**保留原定位不动**；仅对实测/静态估算出屏或贴底不足（<40 设计稿 px）的元素，改为底边锚定（anchorMin/Max y=0 + 固定底边距，边距走 `D()`）或适度上移。拿不准的不改，列入回报"待实机验收"。**列表/商城/设置内部行布局本次不重构。**

## 诊断方式

- 优先尝试用工程内置 `com.coplaydev.unity-mcp`（Unity 菜单 Window → MCP for Unity，Bridge 需在运行）连接当前 Editor，进 Play 采集各 ScreenSpaceOverlay Canvas 根的：节点名、`anchorMin/anchorMax`、`pivot`、`sizeDelta`、`offsetMin/offsetMax`、`rect.size`、`canvas.scaleFactor`，以及 C 列贴底元素的屏幕坐标与是否在屏内；对比 A 修复前后根 rect 与子元素位置差异。
- 若 MCP 桥接连不上，不要卡在连接上：退化为静态复核 `UiSafeArea` 与各根锚点/定位，按 A/B 口径修复，并在回报里注明"MCP 不可用、未做运行时实况采集"。
- 运行时若需临时开关组件验证，只作用于 Play 运行时对象，**不写回任何资产/场景文件**，结束不保存场景。

## 明确禁止（不许顺手扩展）

- 不做宽屏铺开、多列/双列网格、卡片加宽、行宽跟随容器、横向布局组重排。
- 不改世界相机视野、垃圾/气泡/雪粒出生边界与漂移参数。
- 不做 Legacy Text → TMP 迁移；不改字号与换行策略（C 列局部 BestFit 仍按上一轮口径保守处理）。
- 不改玩法逻辑、音效、存档、动画、角色形态、广告链路。
- 不提交 git，不删除/移动用户文件，不改动白名单之外的脚本与 prefab。

## 验收标准（缺一项不算完成）

1. 编译 **0 error CS**、**0 新增 warning CS**。存量豁免 warning 以当前基线为准：`TideWellPreview.cs` 的 CS0162、CS0414×3；不得新增其它 warning。
2. 回读确认：`UiSafeArea.Apply` 先归一根 stretch 再写安全区 offset；DepthHUD 及其余代码根已 StretchFull；C 列哪些保留未改、哪些微调、哪些待实机验收，清单清楚。
3. 编译产物 `Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳新于被改源码。
4. 不提交 git；不要求截图交付（UI 验收由用户在游戏内自行完成）。
5. 在 `Docs/工程工作记录.md`（UTF-8 BOM，追加式）追加一条记录：日期 `2026-12-07`、标题、涉及文件、要点、验证状态；格式沿用现有条目（`### 日期（CC 执行）` / `#### 标题` / `- 涉及文件：` / `- 要点：` / `- 验证状态：`）。
   - **认准文件名 `工程工作记录.md`**；同目录另有 `深海弹珠工作记录.md`，严禁写入或截断该文件。

## 回报格式

- 改了什么、在哪个路径；A/B/C 各项目落点清单。
- 诊断方式：MCP 是否连上、采集到的根 RectTransform 实况要点；连不上则注明退化静态复核。
- 编译结果（error/warning 条数）、dll 时间戳。
- 贴底元素复核结论：保留未改 / 已微调 / 待实机验收 三类清单。
- 如有报错贴原始报错原文。
