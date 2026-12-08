# CC 任务：通用弹窗（UiModalShell）标题组整体下移

## 背景
SleepBug 微信小游戏（Unity 2022.3.62f3，WebGL/微信，手机竖屏）。潮涌井、图鉴、设置、商城、技能库等共用同一套模态外框 `UiModalShell`。

上一轮（2026-12-07「图鉴壳头上移与列表排布收紧」）把标题 + 两侧花边 + TabBar + 内容顶边整体上移了约 40 设计 px，当前反馈：**标题贴到弹窗顶部、太挤，下方留白偏多**。本次把这一整组**等比回拉下移 24 设计 px**，组内各元素相对间距保持现状不变（只做整体平移，不重排行距/间距）。

设计稿基准：390×844（`UiSlices.RefRes`，高度优先 match=1）。所有设计 px 走工程现有 `UiSlices.D / Ds` 换算，不要手算物理像素。

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许修改的精确文件清单（除此之外一律不动）
1. `Assets/Scripts/View/UiModalShell.cs`
2. `Assets/Resources/UI/Prefabs/UiModalShell.prefab`
3. `Assets/Resources/UI/Prefabs/ModalTitleBar.prefab`（先核对它是否独立烘焙了标题/花边 Y；若有同步下移，没有则注明未改）
4. `Docs/工程工作记录.md`（追加一条工作记录）

## 调整数值（设计稿 px，现状 → 目标）

| 元素 | 现状 | 目标 | Δ（下移） |
|---|---|---|---|
| 标题中心 `TitleCenterY` | 32 | 56 | +24 |
| 两侧花边 OrnL / OrnR（及镜像 OrnL (1) / OrnR (1)）中心 | 跟随标题 32 | 跟随标题 56 | +24 |
| TabBar 中心 `TabCenterY` | 78 | 102 | +24 |
| 内容顶边 `ContentTop`（无 Tab 页） | 78 | 102 | +24 |
| 内容顶边 `ContentTopWithTabs`（有 Tab 页） | 100 | 124 | +24 |
| Prefab 字段 `contentTopDesign` | 78 | 102 | +24 |
| Prefab 字段 `contentTopWithTabsDesign` | 100 | 124 | +24 |

**保持不动（本轮不改）：**
- `ContentBottom` / `contentBottomDesign` = 100；`FooterCenterY` / `footerCenterYDesign` = 780；`ContentPadX` / `contentPadXDesign` = 24。
- 底部留白、Footer 水滴与数量、列表行高/行间距、各 Content prefab 内部排布（图鉴 3.5 行口径、事件描述换行避让等上一轮成果全部保留）。
- 玩法、弹珠/垃圾/技能数值、文案、字号、字体、颜色、安全区适配逻辑一律不动。

## 落地要求
1. **两条路径必须同步**：
   - 代码构建兜底路径：`UiModalShell.cs` 内上述常量改为目标值。
   - Prefab 烘焙路径：`UiModalShell.prefab` 中 Title、OrnL、OrnR、OrnL (1)、OrnR (1)、TabBar 的 `m_AnchoredPosition.y`，以及 View 上的 `contentTopDesign` / `contentTopWithTabsDesign` 字段，按目标值同步。注意标题节点是顶部锚（anchor y=1、负偏移），下移 = 偏移 y 更负；花边/Tab 锚点体系先读清楚再改，别套错锚点。
   - 换算沿用 prefab 现有 `UiSlices.D` 系数（可由现有烘焙值反推 K），保证代码常量与 prefab 烘焙在同一设计 px 基准上对齐。
2. 改前先只读核对：当前 prefab 烘焙 Y 与代码常量是否一致；`ModalTitleBar.prefab` 是否复用同一标题/花边坐标。把核对到的现状数值写进工作记录。
3. 不要顺手扩展：不改任何无关脚本、不改资源、不重排内容区内部、不提交 git、不保存场景。

## 验收标准
- 编译 0 error（CS），0 新增 warning（存量豁免：`TideWellPreview.cs` CS0162 ×1、CS0414 ×3）。
- 代码常量与 prefab 烘焙值在设计 px 上一致；下移后标题顶缘与安全区顶部留有约 38 设计 px 余量，不再贴顶。
- 追加 `Docs/工程工作记录.md` 一条：日期（2026-12-08）+ 主题 + 涉及文件 + 改动要点（含现状→目标数值表）+ 验证状态。
- 不进 Play 截图、不跑实机；UI 观感由用户在游戏内实机验收。

## 截图（尽力而为，非必须，不阻塞改动）
若本机 Unity MCP（6400）当前在线且可进 Play：依次打开图鉴、设置、潮涌井三界面，各截一张竖屏图存到 `I:\NewWork2026\SleepBug\_shots\`（目录不存在则新建），文件名含 `shell_down` 前缀。MCP 不可用或 Editor 未运行则跳过，不要为截图阻塞代码改动。
