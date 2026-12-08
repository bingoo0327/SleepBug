# CC 任务 · 设置页去底端水滴 Footer + 音量滑杆热区加大（2026-12-07）

## 目标

设置界面（`settings` 页）两处改动：
1. 底端不再显示水滴图标与水滴数量（Footer 整组隐藏）。
2. 三个音量滑杆（总音量 / 环境音 / 音效）当前杆子太细、命中范围窄、难点中，把可操作热区拉高、旋钮加大，便于手指点中并左右滑动调节。

工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

坐标口径：位移/尺寸走 `UiSlices.D(x)` / `UiSlices.Ds(w,h)`，不写死屏幕像素。

## 一、现状核对

- `SettingsPanel.cs`：`ShowFooter = true`；Footer 由 `UiModalShell` 按 `opt.ShowFooter` 控制 `footer.SetActive`。
- 滑杆**以 prefab 烘焙为准**：`Assets/Resources/UI/Prefabs/SettingsContent.prefab` 内三个 Slider（Row_总音量 / Row_环境音 / Row_音效），各含 Track / Fill Area / Fill / Handle Slide Area / Handle；代码 `MakeSlider` 仅为兜底路径。**prefab 与兜底代码两边数值必须同步。**
- 全局旋钮常量 `UiGlowBar.DefaultKnobDesign = 12f`，被潮井等其它滑条/进度条共用——**不要改这个全局常量**，只在设置页范围内放大。

## 二、改动要求

### 2.1 隐藏设置页 Footer
- `SettingsPanel.cs` 构造 Page 时 `ShowFooter = false`。
- 仅设置页隐藏；图鉴 / 潮涌井 / 技能等其它走壳页面的 Footer 保持原样，不动 `UiModalShell` 的 Footer 通用逻辑。
- `RefreshFooterDrops` 调用可保留（Footer 隐藏时不显示即可），不要删其它页面的水滴刷新链路。

### 2.2 滑杆热区加大（三个滑杆统一）
1. 滑杆根行高：现约 `D(22f)` → 拉高到 `D(36f)~D(40f)`。
2. Handle 旋钮直径：现 `D(12f)` → 加大到 `D(20f)~D(22f)`；`Handle Slide Area` 高度随旋钮放大，扩大拖拽/点击命中区。
3. Track / Fill 视觉厚度可随行高略增，但仍保持细条观感，不要做成粗横条。
4. 行内标签（L，总音量/环境音/音效）与滑杆不得上下重叠；三行竖向步进（`AddSliderRow` 返回 `D(78f)`）如因滑杆拉高出现压字，可小幅加大行步进，以不挤为准。
5. prefab 烘焙值与 `MakeSlider` 兜底代码一致：Slider 根尺寸、Track/Fill 锚点厚度、Handle 尺寸与 Handle Slide Area 尺寸两边对齐。

## 三、允许改动的文件

- `Assets/Scripts/View/SettingsPanel.cs`
- `Assets/Resources/UI/Prefabs/SettingsContent.prefab`

## 四、验收

1. Unity 编译 **0 error**（`Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳新于被改源码，无新增 CS 报错；存量豁免 `TideWellPreview.cs` CS0162、CS0414×3）。
2. 在 `Docs/工程工作记录.md` 末尾追加一条（UTF-8，沿用现有格式）：

```
## 2026-12-07 设置页去Footer水滴 + 音量滑杆热区加大
- 文件：SettingsPanel.cs / SettingsContent.prefab
- 要点：设置页 ShowFooter 关闭，底端不再显示水滴与数量；三个音量滑杆根行高 22→（实测定值）、旋钮 12→（实测定值）、Handle 命中区同步放大；prefab 与兜底代码一致；未改全局旋钮常量
- 验证：编译 0 error；未进 Play，UI 由用户在游戏内验收
```

3. 不进 Play、不截图、不保存场景、不提交 git。

## 五、禁止

- 不改其它页面 Footer、不改全局 `UiGlowBar` 默认常量与其它滑条/进度条。
- 不改音量取值、绑定逻辑、静音/深夜开关隐藏逻辑与文案；不动材质/shader/遮罩/图标资源与资源路径，不换字体；不重构无关文件，命名不变。
