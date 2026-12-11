# CC 任务：顶部深度数字与下划线下移，避让手机刘海

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3）

## 背景
主界面顶部深度数字与其下方下划线花纹（`Depth` / `DepthOrn`）当前贴顶过近，在带刘海的手机上被刘海黑块遮挡。需要把这一整组等距下移，给顶部刘海留出安全距离。运行时由 `DepthHUD.MakeDepthText` → `PlaceCenterY` 按代码常量定位；prefab 内另有同名节点烘焙位置，需双轨同步。

## 允许修改的文件
1. `Assets/Scripts/View/DepthHUD.cs`
2. `Assets/Resources/UI/Prefabs/DepthHUD.prefab`（仅同步 Depth / DepthOrn 两个节点的烘焙 Y）

## 具体改动
### A. 代码常量 `DepthHUD.cs`
- `DepthCenterY`：`12.0f` → `52.0f`（深度数字中心距顶，设计 px，390×844 基准）
- `OrnCenterY`：`38.0f` → `78.0f`（下划线花纹中心距顶，设计 px）
- 两者间距保持 26 设计 px 不变；`DepthSize=28f`、`OrnW=158.4f`、`OrnH=20f` 一律不动。

### B. prefab 双轨同步 `DepthHUD.prefab`
- `Depth` 节点 `m_AnchoredPosition.y` 改为 `-52 * UiSlices.K`（K=1.9231，即约 -100.00）。
- `DepthOrn` 节点 `m_AnchoredPosition.y` 改为 `-78 * UiSlices.K`（约 -150.00）。
- x 保持 0；除这两个 Y 值外，prefab 其它节点、尺寸、引用一律不动。
- 换算以 `UiSlices.K` 为准，不要口算拍值。

## 不许做
- 不改字号、字重、颜色、下划线宽高、间距；不改底栏水滴/齿轮/潮涌按钮、右侧竖轨、里程碑等其它 HUD 元素。
- 不改 `UiSafeArea` 安全区逻辑、不改 CanvasScaler / 参考分辨率。
- 不改其它脚本、`.meta`、`ProjectSettings`、`Packages`；不提交 git、不保存场景、不进 Play 截图。

## 验收标准
- 编译 0 error CS、0 新增 warning CS（存量豁免：`TideWellPreview.cs` CS0162、CS0414×3）。
- 代码常量与 prefab 烘焙 Y 双轨一致；数字与下划线整组下移、相对间距不变。

## 工作记录
完成后在 `Docs/工程工作记录.md` 追加一条：日期 2026-12-08，主题「顶部深度数字与下划线下移避让刘海」，列出涉及文件、改动数值、编译通过待实机验收。只追加该文件，勿碰同目录其它工作记录。
