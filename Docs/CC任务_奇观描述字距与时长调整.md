# CC 任务：奇观描述字距拉开 + 演出时长缩短约 15%

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
奇观（SurfaceWonder）出场报幕时，描述文字（bodyText）字间距偏密，需要拉开一点；同时整段文字停留/出现时间偏长，总时长缩短 10%~20%（本次取中间值约 **15%**）。

## 现状定位（只读梳理结论）
- 演出逻辑：`Assets/Scripts/View/SurfaceWonder.cs`
  - 时长常量：`FadeIn = 1.4f`、`Hold = 2.1f`、`FadeOut = 1.4f`，`FallbackDuration = FadeIn + Hold + FadeOut = 4.9s`；`QueueGap = 0.45f`。
  - `Update()` 按 `FadeIn / FadeOut` 计算 CanvasGroup alpha；`StartEntry` 用 `_endAt = unscaledTime + FallbackDuration`。
  - 背景脉冲 `_backdrop?.PulseWonder(FallbackDuration * 0.85f)` 跟随总时长，保持联动。
- 文本组件：`Assets/Scripts/View/SurfaceWonderView.cs`
  - `titleText`（标题，36 设计 px，Bold 走 `DepthHUD.UiFontBold`）、`bodyText`（描述，18 设计 px，Normal，`MiddleCenter`、Wrap）。
  - `ApplyCopy(title, body)` 直接给 `titleText.text / bodyText.text` 赋值。
  - 代码补建路径 `BuildCode(...)` 与 Prefab 烘焙路径 `Resources/UI/Prefabs/SurfaceWonder` 都要覆盖，两条路径行为一致。
- 文案为两行内短句（见 `SurfaceWonderCatalog.cs`，如「你碰到了水面。\n图鉴里，有什么在慢慢亮起来。」）。
- 项目使用 legacy `UnityEngine.UI.Text`（非 TMP），**legacy Text 没有原生 letter-spacing 属性**；项目内也尚无现成字距辅助（现有 `spacing` 都是布局组间距，不是字符字距）。

## 允许修改的文件
- `Assets/Scripts/View/SurfaceWonder.cs`（时长常量）
- `Assets/Scripts/View/SurfaceWonderView.cs`（bodyText 字距处理）
- 必要时同步 `Resources/UI/Prefabs/SurfaceWonder.prefab`（若字距需在烘焙文本上落地）

## 改动要求
### 一、演出总时长缩短约 15%
1. 总时长由 4.9s 缩到约 **4.17s**（-15%，落在用户要求的 10%~20% 区间）。
2. 三段等比缩减，渐入/渐出节奏不变，主要压缩 `Hold` 停留：
   - 参考值：`FadeIn ≈ 1.19`、`Hold ≈ 1.79`、`FadeOut ≈ 1.19`（可按自然节奏取整，但总时长必须落在 -10%~-20%）。
3. `QueueGap`、背景脉冲联动系数、遮罩透明度、解锁逻辑保持不变；`FallbackDuration` 仍由三段求和得出。

### 二、描述文字字距拉开
1. 仅对 **bodyText 描述**拉开字符间距；`titleText` 标题不动。
2. legacy Text 无原生字距，选**最小侵入**方案实现，不引入 TMP：
   - 优先：在 `ApplyCopy` 或专门方法里，对 body 文本逐字符之间插入窄空格留白（如 U+2009 / U+200A）；字距量做成一个可配置常量（按设计 px 或相对字号），便于后续微调。
   - 若插空格导致居中偏移 / 换行破行 / 标点挤压，再评估逐字排版方案；保证：整串仍 `MiddleCenter` 居中不偏、两行换行不破、中文标点与英文/数字混排正常。
3. 不改动描述文案内容、字号、颜色、对齐方式。

## 不许做
- 不动文案、颜色、字号、布局、锚点、遮罩（Dim）透明度、背景脉冲、解锁/引导逻辑。
- 不重构无关代码；不引入 TextMeshPro；不删除现有兜底链路。
- 不进 Play 截图、不做运行时 UI 验收（实机由用户自己看）；不提交 git。

## 验收标准
- 编译 **0 error CS、0 新增 warning CS**。存量豁免：`TideWellPreview.cs` CS0162、CS0414×3、CS0649×7；`WxEditor` CS0414×1。
- 总演出时长落在当前值的 -10%~-20%；bodyText 字距明显拉开且居中、换行正常。
- 工程工作记录 `SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md` 追加一条：日期 2026-12-10、主题「奇观描述字距拉开 + 演出时长缩短约 15%」、涉及文件、要点（时长三段等比、body 字距可配置、标题不动）、验证状态（编译通过 / 待实机验收）。
