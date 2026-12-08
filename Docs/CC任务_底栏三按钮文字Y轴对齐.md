# CC 任务 · 主 HUD 底栏三按钮及文字 Y 轴对齐（设置标签偏移修复）

- 日期：2026-12-07
- 工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 一、背景与已核实现状（主 Agent 已静态摸底，不要重复调研）

主 HUD 底栏三枚入口：水滴 `DropChip`（中）、潮涌井 `TideWell`（左）、设置 `GearBtn`（右）。
用户反馈：三按钮连同下方文字没有按 Y 轴对齐，**设置按钮的「设置」文字位置相对另两个标签偏移**。

### 1. Prefab 路径（实际运行）现状（`Assets/Resources/UI/Prefabs/DepthHUD.prefab`）

| 节点 | 父级 | 锚点 anchorMin/Max | pivot | anchoredPosition | sizeDelta |
|---|---|---|---|---|---|
| GearBtn（hit） | 根 | (0.5, 0) 底边锚 | (0.5, 0) | (261.23, 80) | 130×200 |
| DropChip（hit） | 根 | (0.5, 0) 底边锚 | (0.5, 0) | (0, 80) | 130×200 |
| TideWell（hit） | 根 | (0.5, 0) 底边锚 | (0.5, 0) | (-254.88, 80) | 130×200 |
| 三图标（Icon） | 各自 hit | (0.5, 1) 顶部锚 | (0.5, 1) | (0, -20) | 100×100 |
| DropCount（标签） | DropChip | (0.5, 0) 底边锚 | (0.5, 0.5) | (0, 30) | 200×50 |
| Stamina（标签） | TideWell | (0.5, 0) 底边锚 | (0.5, 0.5) | (0, 30) | 200×50 |

- 三枚 hit 容器、三枚图标口径一致；错位只出在**标签**。
- `GearLabel` 在 prefab 里**未序列化**，完全由运行时 `DepthHUD.EnsureGearLabel()` 创建。

### 2. 代码现状（`Assets/Scripts/View/DepthHUD.cs`）

- `MakeDropChip` / `MakeTideWell` → 走 `MakeBottomEntry`：hit **底边锚**（`anchorMin/Max=(·,0)`，按 `blockH/midY/centerFromBottom` 定位）；标签走 `MakeBottomLabel`，挂 hit 容器内、**底边锚**。
- `MakeGearButton`（代码兜底路径）→ `MakeClearHit` + `PlaceCenter(..., fromRight:true)`：hit 用**顶部锚** `(1,1)`；图标 `StretchCenter` 撑满居中。与另两者是两套锚定体系（历史双轨）。
- `EnsureGearLabel()`：父级挂根 `_canvas.transform`，`PlaceCenter(rt, 390f-GearCenterX, BottomLabelY, 96, 22, fromRight:true)`，**顶部锚** `(1,1)`。

### 3. 根因结论

「设置」标签父级是**根 Canvas**、锚点是**顶部锚**；水滴/潮涌标签父级是**各自 hit 容器**、锚点是**底边锚**。安全区把根底上移后，底边锚那组随 hit 上移，顶部锚标签留在根顶坐标系，两套坐标系 Y 解析不同 → 「设置」文字与另两个标签不在同一水平线。

> 注：上一版任务书曾明确要求「GearLabel 挂 `_canvas`、不要挂 GearBtn」，那是为了保证同一行；本轮复核证明该选择正是偏移根因，**本轮推翻该决策**，改为挂 hit 内、底边锚，与另两标签同构。

## 二、改动清单（只允许改以下文件）

1. `Assets/Scripts/View/DepthHUD.cs`
2. `Assets/Resources/UI/Prefabs/DepthHUD.prefab`（仅当需要补序列化 GearLabel 子级时；运行时补建已能对齐时可不改 prefab）
3. `Docs/工程工作记录.md`（工程内 `SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md`，追加本轮条目）

### 文件 1：`Assets/Scripts/View/DepthHUD.cs`

#### 1) `EnsureGearLabel()`：标签改挂 GearBtn hit 内，底边锚，复用 `MakeBottomLabel`

- 父级由 `_canvas.transform` 改为 `_gearBtn.transform`（GearBtn hit 容器）。
- 幂等：先 `_gearBtn.transform.Find("GearLabel")`；已存在则 `ApplyUiFont(old)` + `old.text = "设置"`，不重复创建。
- 不存在则复用现有静态方法 `MakeBottomLabel(_gearBtn.transform, "GearLabel", "设置", SideIconSize)` 创建标签——锚点、pivot、pos.y、size、字号、粗体、颜色、`raycastTarget` 全部与 `DropCount`/`Stamina` 一致（底边锚 `anchorMin/Max=(0.5,0)`、`pivot=(0.5,0.5)`、pos.y=`D(labelFromBottom)`、size=`Ds(96, BottomLabelSize+8)`、`MiddleCenter`、颜色 `(0.91,0.957,1,0.95)`、14 设计px、Bold）。
- 判空兜底：若 `_gearBtn == null`（代码兜底路径尚未绑定），保持旧的挂根行为避免空引用，并在注释标注这是临时兜底；正常 prefab 路径必须挂 hit 内。
- 不要新增偏移常量；图标中心 Y 仍由 `BottomCenterY`、标签中心 Y 仍由 `BottomLabelY` 决定。

#### 2) 代码兜底路径 `MakeGearButton()`：对齐 `MakeBottomEntry` 底边锚体系

- 改用 `MakeBottomEntry(parent, "GearBtn", GearCenterX, fromRight: true, SideIconSize, SideIconSize, out var iconSlot)` 建 hit + 图标 slot；图标（`UiSlices.IconGear`）挂 `iconSlot`，`preserveAspect = true`、`raycastTarget = false`。
- 移除该路径旧的 `PlaceCenter` 顶部锚 hit 定位与 `StretchCenter` 图标撑满写法。
- 标签：优先由 `EnsureGearLabel()`（`ApplyView` 阶段）在 hit 内补建；请复核代码兜底路径是否经过 `ApplyView`——若不经过，则在 `MakeGearButton` 内直接 `MakeBottomLabel(hit.rectTransform, "GearLabel", "设置", SideIconSize)` 建标签，避免兜底路径出现无文字状态。

#### 3) `DepthHudView` 无需新增字段

`GearLabel` 仍由 `DepthHUD` 内部管理，不在 view 引用表加字段。

### 文件 2：`DepthHUD.prefab`（可选）

- 若运行时 `EnsureGearLabel` 补建已保证三标签同口径，**不改 prefab**。
- 若选择在 `GearBtn` 下补序列化 `"GearLabel"` 子级：RectTransform 锚点/pivot/pos.y/size 必须对齐 `DropCount`（fileID 2684204859695366837）/`Stamina`（6253333195817906004）块；Text 文本「设置」、字号与另两标签一致；不要改 GearBtn/DropChip/TideWell 容器与图标的既有序列化值。

## 三、明确不改

- 不改三按钮 X 位置、图标尺寸与资源、点击逻辑（GearBtn→`SettingsPanel.Open()`；DropChip→`MorphShopPanel.Open()`；TideWell→`TideCurtainPanel.Open()`）。
- 不改深度大数字、右侧百分比、里程碑旧节点、其它面板（图鉴/设置/潮涌井面板）。
- 不改字号、颜色规范、安全区根底、相机、玩法、音效、存档。
- 字体保持全局思源宋体 SC Heavy（`ApplyUiFont`/`UiFont`/`UiFontBold`），禁止改回雅黑/苹方/SimHei；兜底 `LegacyRuntime.ttf` 仅拉丁字形。
- 不重构无关文件，不顺手扩展任务范围。

## 四、验收标准（CC 自验后回报）

1. 编译 0 条 `error CS`；0 条新增 `warning CS`。存量豁免：`TideWellPreview.cs` CS0162、CS0414×3，不算新增。
2. 静态回读确认：
   - `GearLabel` 父级 = GearBtn hit（正常 prefab 路径）；锚点体系与 `DropCount`/`Stamina` 一致（底边锚）。
   - 三标签中心 Y 同为 `BottomLabelY`；三图标中心 Y 同为 `BottomCenterY`。
   - `EnsureGearLabel` 幂等，不重复建节点。
3. 产物落盘：`Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳须新于被改源码；记录 error/warning 计数。
4. 在工程内 `Docs/工程工作记录.md` 尾部追加条目（UTF-8 BOM 保持；认准本文件，**勿碰** `深海弹珠工作记录.md`）：
   - `### 2026-12-07（CC 执行）`
   - `#### 底栏三按钮及文字 Y 轴对齐：设置标签改挂 GearBtn 内、底边锚与另两标签同构`
   - `- 涉及文件：`（列出实际改动文件）
   - `- 要点：`（写清根因：挂根+顶部锚导致两套坐标系错位；改动后 GearLabel 挂 hit 内复用 MakeBottomLabel；代码兜底路径 MakeGearButton 改走 MakeBottomEntry）
   - `- 验证状态：`（0 error、0 新增 warning、dll 时间戳 vs 源码、未进 Play、未截图、未保存场景、未提交 git）
5. **不要**进 Play、不要截图交付、不要保存场景、不要 git commit/push。

## 五、回报格式

- 结果摘要（2–4 行）；改了什么、在哪个路径、能否回滚。
- 编译结果：error/warning 条数、`Assembly-CSharp.dll` 时间戳、被改源码时间戳。
- 若编译报错，贴原始报错原文，不要自行换模型或跳过验收。
