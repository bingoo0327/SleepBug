# iPad 竖屏 UI 适配方案（SleepBug）

> 状态：方案待拍板，尚未改代码。
> 平台：Unity 2022.3.62f3 / WebGL / 微信小游戏，手机竖屏；本期 iPad **仅做竖屏**。
> 核心问题：iPad 竖屏下**部分内容位置过靠下、超出屏幕底边被裁，看不见**；其余排版基本可接受。本期只做"保证所有 UI 落在可见屏内、不超底、不被裁切"，宽屏铺开/多列排版暂不做。
> 分工：本方案由主 Agent 梳理；落地代码交 Claude Code 执行，主 Agent 回读复核与验收。

---

## 1. 背景与问题

用户用 iPad 打开后反馈：有些内容超出屏幕底部看不见，其余排版还好；判断是之前 UI 缩放/位置设置导致，把元素位置定得过于靠下。本轮摸底工程 UI 现状、定位纵向超底根因，给出对症的最小改动方案。

口径（已确认）：

| 项 | 结论 |
|---|---|
| iPad 方向 | 只做竖屏（横屏后续另议） |
| 问题表现 | 部分元素过靠下，超出屏幕底边被裁、看不见 |
| 本期范围 | 仅保证纵向不超底、不裁上下；宽屏铺开/多列后置 |

---

## 2. 实测现状（代码证据）

### 2.1 缩放基准

- 换算基准（`Assets/Scripts/View/UiSlices.cs`）：设计稿 390×844，系数 `K=1.9231`，参考分辨率 `RefRes = 750 × (844×K) ≈ 750×1624`；`D()/Ds()` 把设计稿像素线性换算到参考分辨率。
- 运行时挂 CanvasScaler 的脚本（均 `ScaleWithScreenSize`、`matchWidthOrHeight=0.5`）：

  | 脚本 | 参考分辨率 | match |
  |---|---|---|
  | DepthHUD.cs:159-162 | RefRes | 0.5 |
  | UiModalShell.cs:155-158 | RefRes | 0.5 |
  | TidePegPlay.cs:92-95 | RefRes | 0.5 |
  | SurfaceWonderView.cs:67-70 | RefRes | 0.5 |
  | BootstrapCover.cs:144-147 | RefRes | 0.5 |
  | BootstrapLoading.cs:139-142 | RefRes | 0.5 |
  | SleepBugDebugHud.cs:56-59 | 写死 750×1624 | 0.5 |
  | TideWellPreview.cs:1663-1666 | **写死 1080×1920** | 0.5 |

- Prefab 内也有序列化 CanvasScaler（DepthHUD.prefab:1113 等，750×1623.1、match 0.5），运行时代码会覆写；属于烘焙产物。
- **口径不统一**：潮涌井用 1080×1920，调试面板单独写死，其余走 RefRes。

### 2.2 文本组件

- 全工程使用 Legacy `UnityEngine.UI.Text`，未使用 TextMeshPro。
- 文本工厂 `DepthHUD.NewText`（DepthHUD.cs:691-717）：字号固定 `fontSize=size`，无 BestFit；`horizontalOverflow=Overflow`、`verticalOverflow=Overflow`（714-715），即**不换行、不裁剪，挤不下直接画出容器**。
- 其余面板文本溢出设置：

  | 脚本:行 | 横向 | 纵向 | 说明 |
  |---|---|---|---|
  | DepthHUD.cs:714-715 | Overflow | Overflow | 主 HUD 文本工厂 |
  | BootstrapCover.cs:220-221 | Wrap | Overflow | 启动页提示 |
  | BootstrapCover.cs:385-386 | Overflow | Overflow | 启动页另一文本 |
  | BootstrapLoading.cs:238-239 | Overflow | Overflow | Loading |
  | MorphShopListRowView.cs:179-180 | Wrap | Overflow | 商城描述行 |
  | MorphShopListRowView.cs:328-329 | Wrap | Truncate | 商城描述行（截断） |
  | MorphShopPanel.cs:984-985 | Wrap | Overflow | 商城文本 |
  | SettingsPanel.cs:316-317 | Wrap | Overflow | 设置文本 |
  | SurfaceWonderView.cs:163-164 | Wrap | Overflow | 奇观提示 |
  | TideCurtainPanel.cs:625-626 / 809-810 | Wrap | Overflow | 幕帘面板 |
  | TidePegPlay.cs:607-608 | Wrap | Overflow | 潮涌玩法 |
  | SleepBugDebugHud.cs:655-656 / 790-791 | Wrap | Overflow | 调试面板 |

- 字体：全局思源宋体 SC Heavy（单字重），禁止改回雅黑/苹方/SimHei（版权与 WebGL 内嵌侵权，见 DepthHUD.cs:724-731 注释）。

### 2.3 布局写法

- 主 HUD 大量中心锚点 `(0.5,0.5)` + 固定 `sizeDelta`，左右按钮按设计稿固定水平偏移定位：
  - 底栏三入口 `MakeBottomEntry`（DepthHUD.cs:475-516）：左/中/右分别用左锚点、中心锚点、右锚点 + 固定 `D(designCenterX)` 偏移；标签容器固定宽 96（529 行）。
  - 深度数字容器宽 340（380 行）；里程碑标题/描述容器固定宽 342（610/615/623 行）。
- 商城列表（MorphShopPanel.cs:218-277）：列表宽固定 310（225 行），列表行宽固定 310、行高固定 124（266-277 行），单列 `VerticalLayoutGroup`，无网格/多列逻辑。
- 设置面板（SettingsPanel.cs:119/275/281）：标题/行/滑条固定宽 300/340/310。
- 弹窗壳 `UiModalShell`：`ContentRoot` 已 Stretch 全宽、左右 `ContentPadX=24` 边距（253-256 行），内容区宽度会跟随父级；但内部标题、花边、Tab、列表仍写死宽度与位置。

### 2.4 安全区与世界相机

- 全工程**未做** `Screen.safeArea` 处理（无安全区适配）。
- 主相机正交：`orthographic=1`、`orthographicSize=5`；背景/气泡/雪粒按 `cam.aspect` 算半宽延展（DeepBackdrop.cs:73、BubbleSystem.cs:336、MarineSnow.cs:129）。
- 垃圾生成边界 TrashSpawner 仍沿用历史诊断出的口径问题（正交相机下误用透视 FOV 公式），宽屏下两侧出生范围需一并复核。

---

## 3. 超框根因（数值复核）

参考分辨率 750×1624，宽高比 0.4618。代表设备画幅：

| 设备 | 逻辑分辨率 | 宽高比 |
|---|---|---|
| 手机基准 | 390×844 | 0.4621（与基准吻合） |
| iPad 竖屏 | 768×1024 | 0.7500 |
| iPad Air/Pro 竖屏 | 820×1180 / 834×1194 | ≈0.696 |
| iPad Pro 12.9 竖屏 | 1024×1366 | 0.7500 |

CanvasScaler `ScaleWithScreenSize` 下：`widthScale=屏宽/参考宽`，`heightScale=屏高/参考高`，`scale=Lerp(widthScale, heightScale, match)`。

以 iPad 768×1024、当前 `match=0.5` 实测计算：

| 口径 | widthScale | heightScale | scale | 显示参考宽 | 显示参考高 | 结果 |
|---|---|---|---|---|---|---|
| match=0.5（现状） | 1.0240 | 0.6305 | 0.8273 | 620.5 | **1343.5 > 1024** | 纵向裁掉约 319px，横向两侧各留约 74px |
| match=1（高度优先） | 1.0240 | 0.6305 | 0.6305 | 472.9 | 1024（正好） | 纵向完整不裁，横向两侧各留约 147.6px |
| match=0（宽度优先） | 1.0240 | 0.6305 | 1.0240 | 768（正好） | 1663.5 > 1024 | 纵向裁掉约 639px，不可取 |

**实测（最靠底的主 HUD 底栏数字 `BottomLabelY=782.7` 设计稿，参考 y≈1505.2px）**：

| 口径 | 标签中心屏幕 y | 相对屏高 1024 | 结论 |
|---|---|---|---|
| match=0.5（现状） | 1245.2 | **出界约 221px** | 标签及其下方内容被屏底裁掉，看不见 |
| match=1（高度优先） | 949.1 | 距底约 74.9px | 落在屏内，余量充足 |

**根因归纳**：

1. **Scaler 折中轴在方屏上裁底（主因）**：`match=0.5` 把宽度、高度缩放折中，iPad 更方的画幅下纵向被裁，按设计稿底部定位的元素被推出可见底边。
2. **底部元素按设计稿 844 高"距顶固定 Y"定位**：底栏图标/数字、启动页建议块、弹窗 Footer 等都以顶部为锚、向下固定偏移；一旦纵向被裁，这些靠下元素整体落出屏底，而不是自动贴回安全底边。
3. **无安全区**：圆角/状态栏/Home 条可能再压到底边 UI。
4. **次要（本期顺手处理明显溢出，不做宽屏重构）**：文本 `Overflow` 不换行、容器宽度写死、边角中心固定偏移——这些影响横向排版与个别文字溢出，不是"超底看不见"的主因。

> Scaler 只负责"等比、不裁切"；本期目标是纵向完整落屏内。横向铺开、多列排版属后续阶段，不在本期范围。

---

## 4. 适配策略（推荐）

### 4.1 Scaler 改高度优先，保证纵向不裁（P0，主改动）

- 所有 Canvas（运行时代码 + 对应 Prefab）参考分辨率统一为 `UiSlices.RefRes`；潮涌井 1080×1920、调试面板写死值并入 RefRes，消除双口径。
- `matchWidthOrHeight` 由 `0.5` 改为 **`1`（Match Height，高度优先）**：竖屏按屏高等比缩放，参考高 1624 正好映射到屏高，纵向主流程完整不裁切；这是解决"底部内容出界看不见"的主改动。
- 宽度方向在 iPad 会有富余，本期**不做**横向铺开，保持现有版式居中即可。

### 4.2 底部元素改为贴安全底边定位（P0，加固）

- 主 HUD 底栏三入口/数字、弹窗 Footer、启动页底部建议块等，由"顶部锚定 + 固定距顶 Y"逐步改为**底边锚定 + 距底边距**（anchorMin/Max y=0 + 底部边距），这样不同屏高都贴回安全底边，不会因纵向缩放落出屏外。
- 边距沿用 `D()` 换算；若个别元素在 match=1 下已落屏内且余量充足，可保留原距顶定位，仅在实测超底时再改底边锚定，避免过度改动。

### 4.3 安全区（P0）

- 运行时读取 `Screen.safeArea`，把各 Canvas 根内容约束到安全矩形；竖屏主要避让顶部状态栏与底部 Home 条/圆角。
- 抽一个公共 SafeArea 适配组件挂到各 Canvas 根，避免在每个面板重复写。

### 4.4 文本防溢出（P0 顺手处理，不做排版重构）

- 单行标题/数值：若实测在 iPad 上挤不下，开 BestFit（`resizeTextForBestFit=true`，设最小/最大字号区间）或容器加宽；长描述 `Wrap` + `ContentSizeFitter` 纵向撑高。
- 仅处理实测溢出的文本，不全局改字号/换行策略。

### 4.5 世界相机与背景（P1，本期不强制）

- 正交相机按 `aspect` 复核可见范围；确认背景/气泡/雪粒在 iPad 宽屏两侧不露空。
- 一并复核 TrashSpawner 出生边界在正交相机下的口径（历史诊断项）。

### 4.6 宽屏铺开 / 多列 / TMP（后续阶段）

- 列表分档多列、行宽跟随容器、布局组横向分配等宽屏铺开改造，以及 Legacy `Text` → TextMeshPro 迁移，均列入后续阶段，本期不做。

---

## 5. 分界面问题清单与改法

| 界面 | 底部/靠下元素（证据） | 超底风险 | P0 改法 |
|---|---|---|---|
| 主 HUD DepthHUD | 底栏三入口 `BottomCenterY=738.8`、数字 `BottomLabelY=782.7`（DepthHUD.cs:34/37）；里程碑 `MsTop=452` | 最靠底，match=0.5 下数字出界约 221px | Scaler 统一 + match=1；底栏按需改底边锚定；安全区；数字单行 BestFit |
| 弹窗壳 UiModalShell | Footer `FooterCenterY=780`（UiModalShell.cs:30）；ContentRoot 底部留白 `ContentBottom=100` | Footer 水滴/按钮靠底，纵向被裁时出界 | Scaler match=1；Footer 底边锚定；安全区；ContentRoot 底部留白保留 |
| 形态商城 MorphShopPanel / ListRowView | 列表 `listRt` 顶锚定 + 固定高 900（225 行）；行高固定 124；描述 Wrap | 列表底部内容在矮屏/iPad 纵向被裁 | Scaler match=1；viewport/list 高度跟随 ContentRoot；描述 Wrap+CSF 撑高（多列铺开后置） |
| 设置 SettingsPanel | 行纵向依次堆叠；Footer 水滴 | 靠下的设置行被裁 | Scaler match=1；内容区高度跟随 ContentRoot；文本按需 Wrap |
| 启动封面 BootstrapCover | `AdviceTitleCenterY=706.9`、`AdviceTopY=726`、`AgeHintCenterY=660`（36-44 行） | 底部建议/适龄提示靠底 | Scaler match=1；底部块底边锚定；提示 Wrap+撑高 |
| Loading BootstrapLoading | `BarCenterY=685.8`、`TipCenterY=706.9`（18/21 行） | 进度条/提示靠底 | Scaler match=1；按需底边锚定 |
| 奇观提示 SurfaceWonderView / 幕帘 TideCurtainPanel / 潮涌 TidePegPlay | 文本 Wrap/Overflow，靠下提示块 | 描述/提示被裁 | Scaler match=1；文本 Wrap+CSF；容器跟随内容根 |
| 潮涌井 TideWellPreview | Scaler 写死 1080×1920；相机正交 size 手动算 | 口径与其它界面打架 | Scaler 并入 RefRes；相机视野按 aspect 复核 |
| 调试面板 SleepBugDebugHud | 写死 750×1624 | 调试用，优先级低 | 口径并入 RefRes；可后置 |

---

## 6. 分档测试分辨率

编辑器 Game 视图逐档过一遍，确认底部元素不超出屏底、上下不裁、文字不溢出、按钮不压边：

| 档位 | 分辨率 | 用途 |
|---|---|---|
| 手机基准 | 390×844 | 回归基线，外观不得变差 |
| 手机长屏 | 390×880 / 414×896 | 更长画幅回归 |
| iPad 竖屏 | 768×1024 | 9.7/10.2 寸 |
| iPad 竖屏 | 820×1180 / 834×1194 | Air / Pro 11 |
| iPad 竖屏 | 1024×1366 | Pro 12.9 |

---

## 7. 分期落地与验收标准

- **P0（纵向不超底，本期范围）**：Scaler 口径统一 + match=1（高度优先）；底部元素按需改底边锚定；安全区；实测溢出文本 BestFit/Wrap。目标：iPad 竖屏所有 UI 落在可见屏内、不超底、不裁上下，手机外观不变差。
- **P1（宽屏铺开，后续）**：列表/面板分档列数与行宽自适应；布局组分配；相机与背景宽屏复核；垃圾出生边界口径复核。
- **P2（可选，后续）**：Legacy Text → TMP 迁移。

验收口径（沿用项目惯例）：

- 编译 0 error CS、0 新增 warning CS；存量豁免 warning 以现状为准。
- 编辑器多比例 Game 视图逐档肉眼过；UI 实机验收由用户在游戏内做，CC 不进 Play 截图。
- 改动写入 `Docs/工程工作记录.md`（UTF-8 BOM，追加式）。

---

## 8. 待确认 / 待核对项

1. **屏幕方向设置**：`ProjectSettings/ProjectSettings.asset:11` `defaultScreenOrientation=4`（枚举 4 = LandscapeRight），与竖屏玩法存在出入；需核对微信小游戏后台 / 小游戏实际方向配置，确认是否为历史遗留。
2. **手机外观冻结**：P0 只做纵向不超底，手机窄屏版式/尺寸/间距保持现状，不因适配 iPad 而改手机布局。
3. **宽屏铺开后置**：商城/图鉴多列、卡片加宽、横向布局组分配等不在本期；待 P0 超底问题验收后，再单独评估是否做宽屏铺开。
4. **落地确认**：P0 范围（Scaler match=1 + 底部锚定加固 + 安全区 + 实测溢出文本处理）经用户拍板后，再拆 CC 任务书落地。
