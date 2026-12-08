# CC 任务：iPad 竖屏 P0 适配（纵向不超底）

## 背景与目标

工程：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，WebGL/微信小游戏，手机竖屏）。

用户反馈：iPad 竖屏下部分内容位置过靠下、超出屏幕底边被裁看不见；其余排版可接受。本期 P0 目标：**保证所有 UI 落在可见屏内、纵向不被裁切、不超底**；不做宽屏铺开、多列卡片、行宽重构。

已复核的根因：所有 Canvas 的 `CanvasScaler.matchWidthOrHeight=0.5`（宽高中性折中），在 iPad 更方的画幅下纵向被裁，按设计稿靠底定位的元素落出屏底。主 HUD 最底数字（设计稿 `BottomLabelY=782.7`）现状出界约 221px；改高度优先后距底约 75px，落屏内。

口径常量：`Assets/Scripts/View/UiSlices.cs` 中 `public static readonly Vector2 RefRes = new Vector2(750f, 844f*1.9231f)`；`D()/Ds()` 为设计稿像素换算，布局数值继续走 `D()`，不要手写死参考分辨率数字。

## 改动项（白名单）

### A. Scaler 口径统一 + 高度优先（主改动，必做）

把下列**运行时脚本**里挂的 CanvasScaler 统一：
- `referenceResolution = UiSlices.RefRes`
- `matchWidthOrHeight = 1f`（Match Height，高度优先；保证纵向按屏高缩放、不裁上下）

文件与当前行（以实际代码为准）：

| 文件 | 位置 | 现状 |
|---|---|---|
| `Assets/Scripts/View/DepthHUD.cs` | BuildCodeRoot 内 scaler（约 160-163） | RefRes, 0.5 |
| `Assets/Scripts/View/UiModalShell.cs` | BuildCodeRoot 内 scaler（约 155-158） | RefRes, 0.5 |
| `Assets/Scripts/View/TidePegPlay.cs` | scaler（约 92-95） | RefRes, 0.5 |
| `Assets/Scripts/View/SurfaceWonderView.cs` | scaler（约 67-70） | RefRes, 0.5 |
| `Assets/Scripts/View/BootstrapCover.cs` | scaler（约 144-147） | RefRes, 0.5 |
| `Assets/Scripts/View/BootstrapLoading.cs` | scaler（约 139-142） | RefRes, 0.5 |
| `Assets/Scripts/View/SleepBugDebugHud.cs` | scaler（约 56-59） | 写死 750×1624, 0.5 → 改 RefRes, 1 |
| `Assets/Scripts/View/TideWellPreview.cs` | BuildHud 内 scaler（约 1680-1683） | 写死 1080×1920, 0.5 → 改 RefRes, 1 |

编辑器烘焙工具 `Assets/Scripts/Editor/UiModalShellPrefabTool.cs` 内三处 `*_Edit` 预览画布（约 755-756、817-818、879-880）：`matchWidthOrHeight` 改 `1f`；其 `referenceResolution` 保留 1080×1920（仅作编辑器所见即所得调位基准，注释说明），不要改动其调位语义。

已烘焙 prefab 内序列化的 CanvasScaler：把 `m_MatchWidthOrHeight` 改为 1，`m_ReferenceResolution` 对齐 RefRes（750×1623.1）。涉及：
- `Assets/Resources/UI/Prefabs/DepthHUD.prefab`
- `Assets/Resources/UI/Prefabs/UiModalShell.prefab`
- `Assets/Resources/UI/Prefabs/BootstrapCover.prefab`
- `Assets/Resources/UI/Prefabs/SurfaceWonder.prefab`
- `Assets/UI/Edit/TidePlayHud_Edit.prefab`
- `Assets/UI/Edit/TidePickHud_Edit.prefab`

### B. 新增公共安全区组件（必做）

新增 `Assets/Scripts/View/UiSafeArea.cs`：
- 挂在全屏 Canvas 根 RectTransform 上；`OnEnable`、`OnRectTransformDimensionsChange`、以及屏幕尺寸/方向变化时刷新。
- 读取 `Screen.safeArea`，把自身 RectTransform 的 `offsetMin/offsetMax` 约束到安全矩形相对边距；safeArea 为全屏（无刘海）时 offset 全 0，不改变现状。
- 只裁根矩形到安全区，**不缩放子内容、不改子级锚点与布局**。
- 不引入新外部依赖；沿用工程现有命名风格与注释规范。

在 A 列各运行时 Canvas 根 `canvasGo` 构建完成、`AddComponent<GraphicRaycaster>()` 之后，挂 `AddComponent<UiSafeArea>()`：DepthHUD、UiModalShell、TidePegPlay、SurfaceWonderView、BootstrapCover、BootstrapLoading、SleepBugDebugHud、TideWellPreview。

### C. 底部元素复核（保守，非必要不改）

match=1 后静态复核下列最靠底元素在 iPad 竖屏（768×1024、820×1180、1024×1366）下的距底余量：
- 主 HUD 底栏三入口/数字（DepthHUD `BottomCenterY=738.8`、`BottomLabelY=782.7`）
- 弹窗 Footer（UiModalShell `FooterCenterY=780`）
- 启动页底部建议块（BootstrapCover `AdviceTitleCenterY=706.9`、`AdviceTopY=726`、`AgeHintCenterY=660`）
- Loading 进度条/提示（BootstrapLoading `BarCenterY=685.8`、`TipCenterY=706.9`）

原则：按设计稿 844 高估算，距底余量 ≥40 设计稿像素的**保留原定位不动**；仅对估算余量不足、可能贴底/超底的元素，改为底边锚定（anchorMin/Max y=0 + 固定底边距，边距走 `D()`）。**列表/商城/设置内部行布局本次不重构**。拿不准的不要改，在回报里列出待实机验收。

### D. 文本防溢出（保守，默认不动）

不全局改字号、不改换行策略。仅当某个固定短文案单行标题/数值在 iPad 宽度下明确会挤不下时，才局部开 BestFit（`resizeTextForBestFit=true` + 最小/最大字号区间）；长描述维持现有 Wrap。拿不准的保持现状，列入待实机验收。

## 明确禁止（不许顺手扩展）

- 不做宽屏铺开、多列/双列网格、卡片加宽、行宽跟随容器、横向布局组重排。
- 不改世界相机视野、垃圾/气泡/雪粒出生边界与漂移参数。
- 不做 Legacy Text → TMP 迁移。
- 不改玩法逻辑、音效、存档、动画、角色形态、广告链路。
- 不进 Play 模式、不截图、不提交 git、不删除/移动用户文件。

## 验收标准（缺一项不算完成）

1. 编译 **0 error CS**、**0 新增 warning CS**。存量豁免 warning 以当前基线为准：`TideWellPreview.cs` 的 CS0162、CS0414×3；不得新增其它 warning。
2. 回读确认：上述 8 个运行时脚本 scaler 均为 `RefRes + match=1`；prefab 序列化 match=1；`UiSafeArea` 已挂到各 Canvas 根。
3. 编译产物 `Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳新于被改源码。
4. 不进 Play、不截图、不提交 git。
5. 在 `Docs/工程工作记录.md`（UTF-8 BOM，追加式）追加一条记录：日期 `2026-12-07`、标题、涉及文件、要点、验证状态；格式沿用现有条目（`### 日期（CC 执行）` / `#### 标题` / `- 涉及文件：` / `- 要点：` / `- 验证状态：`）。

## 回报格式

- 改了什么、在哪个路径；A/B/C/D 各项目落点清单。
- 编译结果（error/warning 条数）、dll 时间戳。
- 哪些元素按原则保留未改、哪些列入待实机验收。
- 如有报错贴原始报错原文。
