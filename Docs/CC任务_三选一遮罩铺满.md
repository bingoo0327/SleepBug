# CC 任务：三选一弹窗黑色遮罩铺满全屏（修上下漏空）

## 背景
SleepBug（Unity 2022.3.62f3，竖屏 WebGL/微信）潮涌井玩法「三选一」技能弹窗。
用户在 iPhone 12 Pro Max 模拟器截图反馈：三选一弹出时，黑色半透明遮罩在屏幕**顶部刘海一带、底部 Home 指示条一带上下漏空**，露出后面的海底场景（圆点/垃圾）。

## 根因（已核实，直接照此改，不必再排查）
- 局内 HUD Canvas 挂了 `UiSafeArea`，根矩形被裁进安全区（避开刘海 / Home 条）。
- 三选一遮罩当前是**挂在根节点 `TidePickHud` 自身上的 Image**（见 `TidePickHudView.BuildCode` 第 45-48 行；prefab 根 GameObject 上的 Image 组件），随根矩形只铺满安全区，没有外扩到物理屏幕，所以上下露出未遮罩条。
- 工程内已有成熟范式可直接照搬：退出确认弹窗（`TideWellPreview.cs` 约 2589-2600）、图鉴壳 `SurfaceWonderView.cs` 约 83-94、`UiModalShell.cs` 345 行，都是把遮罩拆成**独立 `Dim` 子节点**，全屏 stretch 后调 `UiSafeArea.StretchToScreen(dimRt)` 外扩到物理屏幕。

## 目标
把三选一遮罩从「根节点自身 Image」改为「根下独立 `Dim` 子节点 Image」，并外扩到物理屏幕，使遮罩盖住刘海 / Home 条上下整条；三张技能卡片与底部提示文字的位置、尺寸、锚点一律不动。

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许修改的文件（仅限这两个 .cs）
1. `Assets/Scripts/View/TidePickHudView.cs`（BuildCode 兜底路径 + 烘焙结构）
2. `Assets/Scripts/View/TideWellPreview.cs`（BuildPickPanel，线上实际生效路径）

## 具体改动

### A. `TidePickHudView.cs` → `BuildCode(Transform parent)`
现状（约 37-48 行）：
```csharp
var root = new GameObject("TidePickHud");
if (parent != null) root.transform.SetParent(parent, false);
var rt = root.AddComponent<RectTransform>();
rt.anchorMin = Vector2.zero;
rt.anchorMax = Vector2.one;
rt.offsetMin = Vector2.zero;
rt.offsetMax = Vector2.zero;

var dim = root.AddComponent<Image>();
dim.sprite = UiSlices.White();
dim.color = UiSlices.ModalDim;
dim.raycastTarget = true;
```
改为：**根节点不再挂 Image**；新建独立 `Dim` 子节点，结构对齐 `SurfaceWonderView.cs` 83-94：
```csharp
var dimGo = new GameObject("Dim");
dimGo.transform.SetParent(root.transform, false);
var dimRt = dimGo.AddComponent<RectTransform>();
dimRt.anchorMin = Vector2.zero;
dimRt.anchorMax = Vector2.one;
dimRt.offsetMin = Vector2.zero;
dimRt.offsetMax = Vector2.zero;
var dim = dimGo.AddComponent<Image>();
dim.sprite = UiSlices.White();
dim.color = UiSlices.ModalDim;
dim.raycastTarget = true;
UiSafeArea.StretchToScreen(dimRt);
```
- 三张卡片（`MakeCard`）与 `Hint` 提示文字仍然挂在 `root` 下，其父级、锚点、位置、尺寸全部保持现状，不要移动到 `Dim` 下。
- `CreateHierarchyForPrefab()` 根节点全屏 stretch 的写法保持不变。
- `UiSafeArea` 已在同程序集可直接调用（`Assets/Scripts/View/UiSafeArea.cs`，静态方法 `StretchToScreen(RectTransform)`）。

### B. `TideWellPreview.cs` → `BuildPickPanel(Transform canvas)`
现状（约 1891-1906 行）：prefab 存在时 `Instantiate(prefab, canvas, false)`，随后把根 RectTransform 归一化全屏 stretch。
在根 stretch 处理之后，补一次运行时安全区外扩（烘焙期 `StretchToScreen` 取不到运行时屏幕，比例可能不准；运行时用真实安全区再刷一遍兜底）：
```csharp
var dimRt = go.transform.Find("Dim") as RectTransform;
if (dimRt != null) UiSafeArea.StretchToScreen(dimRt);
```
- `Find("Dim")` 与 A 步新建的子节点名一致；找不到时静默跳过，不要报错。
- BuildCode 兜底分支（约 1910 行 `_pickHud = TidePickHudView.BuildCode(canvas)`）无需额外处理，A 步已在构建期建好 `Dim`。

## 明确不许做
- 不要改三张卡片、图标、标题、描述文字、Hint 的位置 / 尺寸 / 字号 / 颜色 / 锚点。
- 不要改遮罩颜色 `UiSlices.ModalDim`、透明度、`raycastTarget` 取值；不要给 `Dim` 加点击关闭按钮（三选一必须选完，不可点遮罩关闭）。
- 不要手改 `Assets/Resources/UI/Prefabs/TidePickHud.prefab` 这个 YAML 文件；prefab 由主 Agent 改完代码后经菜单 `SleepBug/UI/重新生成/潮涌三选一 HUD` 重新烘焙，CC 不要在 Editor 里跑烘焙、不要保存场景。
- 不要动其它弹窗遮罩（退出确认、结算、图鉴壳、ModalShell、BootstrapCover 等）。
- 不要顺手重构、格式化无关代码；不要改音频、数值、体力、玩法逻辑；不提交 git。

## 验收标准
- 编译 0 error CS、0 新增 warning CS（存量豁免：`TideWellPreview.cs` CS0162、CS0414×3 等既有 warning 不得新增）。
- `Dim` 为根下独立子节点；运行时经 `StretchToScreen` 外扩到物理屏幕；卡片 / Hint 布局不受影响。
- 不保存场景、不进 Play 截图、不提交 git。
- 在 `SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md` 追加一条简短记录（日期 2026-12-08、主题：三选一遮罩铺满修上下漏空、涉及文件、要点、验证状态：编译通过待实机验收）。
