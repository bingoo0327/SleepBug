# CC 任务 · 图鉴壳头上移与列表排布收紧（2026-12-07）

## 目标

共享模态壳 `UiModalShell` 的标题与两侧装饰花边整体上移，收掉顶部多余留白，把空间让给下方内容；图鉴页的 Tab（生物图鉴/事件图鉴）、试用横幅随之上移，列表首屏尽量露出约 7 行、行距小幅收窄，并把列表行内「图标 / 名字 / 介绍 / 装备·使用中（或未发现）」对齐排整齐。

工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

坐标口径：工程按设计稿坐标系，所有位移/尺寸必须走 `UiSlices.D(x)` / `UiSlices.Ds(w,h)`，不要写死屏幕像素；`K=1.9231`，用户口语的「上移 80 像素」约等于设计稿单位 `D(40f)`。

---

## 一、允许改动的文件

- `Assets/Scripts/View/UiModalShell.cs`
- `Assets/Resources/UI/Prefabs/UiModalShell.prefab`
- `Assets/Resources/UI/Prefabs/ModalTitleBar.prefab`（标题条若走这条路径，一并处理）
- `Assets/Scripts/View/UiModalShellView.cs`（仅当锚点/位置字段在此）
- `Assets/Scripts/View/MorphShopPanel.cs`
- `Assets/Scripts/View/MorphShopContentView.cs`
- `Assets/Resources/UI/Prefabs/MorphShopContent.prefab`
- `Assets/Scripts/View/MorphShopListRowView.cs`
- `Assets/Resources/UI/Prefabs/MorphShopListRow.prefab`

先在这些文件内定位头部位置的真实来源（代码常量还是 prefab 烘焙），两条路径（默认 Title / ModalTitleBar）都要覆盖，避免运行时又被旧锚点盖回。

## 二、壳头部上移（UiModalShell）

现状常量（`UiModalShell.cs` 顶部，设计稿单位）：
- `TitleCenterY = 72f`（标题中心距顶）
- `TabCenterY = 118f`
- `ContentTop = 118f`
- `ContentTopWithTabs = 172f`

要求：
1. 标题 `Title` 与两侧花边 `OrnL` / `OrnR` 作为一组整体上移：`TitleCenterY` 由 72 调整到约 **32**（上移约 `D(40f)`，≈ 实际 77px，贴近用户说的 80px）；花边跟随同一中心 Y，不要单独偏移。
2. 图鉴 TabBar（`Tab0` 生物图鉴 / `Tab1` 事件图鉴）随头部一并上移：`TabCenterY` 由 118 调整到约 **78**；prefab 内 Tab0/Tab1 烘焙的 Y 位置同步改，代码与 prefab 两边一致。
3. `ContentRoot` 顶边随头部上移而下压扩展：`ContentTop` / `ContentTopWithTabs` 相应减小（内容区变高），保证标题、Tab 与首行内容之间留有间距、不重叠。
4. 其它走同一壳的页面（设置 `settings`、潮涌井 `tide`、技能 `skill`）内容不得被上移后的标题挤压、不得溢出壳外；这些页面没有 Tab，按无 Tab 的 `ContentTop` 口径走。
5. 上移后标题/花边不得贴到壳顶或被裁切，顶部保留安全边距。

## 三、图鉴 Content（MorphShop）

### 3.1 试用横幅与列表顶
- `MorphShopPanel.cs` 里试用横幅 `TrialBanner`（文案「随机体验一个生物」/「（看广告获得试用）」）随头部上移，不要停在原位留出空档。
- 列表视口顶 `TrialListTop`（现状 `-UiSlices.D(92f)`）随横幅上移相应上调（负数值减小，列表顶更靠上），把壳头腾出的空间让给列表。

### 3.2 首屏约 7 行 + 行距收窄
- 在现有 B2 版式（行高 `D(124f)`）基础上，**小幅**收窄行高与纵向列表间距（`VerticalLayoutGroup.spacing`），使生物列表首屏尽量露出约 7 行；不要为凑行数把图标压扁、文字裁切或行与行叠在一起。
- 记录调整前后的行高、spacing 数值，写进工作记录。

### 3.3 列表行内对齐（生物页 + 事件页）
现状行元素：左侧 `Icon`（iconBg/iconFace）、`Name`、`Desc`；右侧 `Status`/`Action`（actionRoot/actionLabel）。要求：
- 图标在行内垂直居中；图标左缘对齐列保持不变。
- `Name` 与 `Desc` 左缘对齐同一列（同一 `left`），上下行距均匀。
- 右侧按钮 / 状态文字在行内垂直居中，与名称行视觉对齐；事件图鉴行（`ApplyEventLayout` / `BindEvent`）同样整理对齐，左右两列不串位、不互相压字。
- 不改各状态配色（使用中亮青蓝 / 可装备白 / 未解锁灰）。

## 四、验收标准

1. Unity 编译 **0 error**（看 `Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳新于被改源码，Editor.log 无新增 CS 报错）；存量豁免：`TideWellPreview.cs` 的 CS0162、CS0414×3。
2. 在 `Docs/工程工作记录.md` 末尾追加一条（UTF-8，沿用现有条目格式）：

```
## 2026-12-07 图鉴壳头上移与列表排布收紧
- 文件：UiModalShell.cs / UiModalShell.prefab / ModalTitleBar.prefab / MorphShopPanel.cs / MorphShopContentView.cs / MorphShopContent.prefab / MorphShopListRowView.cs / MorphShopListRow.prefab
- 要点：标题+两侧花边整体上移约 D(40f)；TabBar 随之上移；ContentRoot 顶边下压扩展；试用横幅与列表顶跟随上移；行高/间距小幅收窄以首屏约 7 行；行内图标/名称/介绍/右侧按钮状态垂直与左缘对齐
- 验证：编译 0 error；未进 Play，UI 由用户在游戏内验收
```

3. 不要进 Play，不要截图，不要保存场景，不要提交 git。

## 五、禁止

- 不改材质、shader、遮罩、图标/贴图资源与资源路径。
- 不改事件图鉴、生物图鉴的解锁/试用/广告逻辑与文案内容。
- 不动调试面板 `SleepBugDebugHud`；字体保持现有宋体，不换字重。
- 不重构无关文件，不顺手调整其它界面布局；行/资源命名保持不变。
