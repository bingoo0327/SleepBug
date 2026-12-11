# CC 任务：顶部深度数字与下划线再下移 15px 避让刘海

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
主界面顶部深度数字 + 下划线花纹仍被手机刘海挡住一部分，需要在现有基础上整体再往下移约 15 设计像素。坐标系：设计稿 390×844，`UiSlices.K = 1.9231`，`D(designPx) = designPx * K`；Prefab 烘焙值为 D() 缩放后的屏幕像素，顶部锚点 `(0.5,1)`，向下 Y 为负。

## 现状定位（只读梳理结论）
- 代码常量 `Assets/Scripts/View/DepthHUD.cs`：
  - `DepthCenterY = 52.0f`（数字中心距顶，设计 px）
  - `OrnCenterY = 78.0f`（下划线中心距顶，设计 px）
  - `MakeDepthText` 用 `PlaceCenterY` 把数字放到 `DepthCenterY`、下划线放到 `OrnCenterY`。
- 烘焙 Prefab `Assets/Resources/UI/Prefabs/DepthHUD.prefab`：
  - `Depth` 数字节点：`m_AnchoredPosition: {x: 0, y: -100.0012}`（≈ -52×K）
  - `DepthOrn` 下划线节点：`m_AnchoredPosition: {x: 0, y: -150.0018}`（≈ -78×K）
  - 两节点锚点 `(0.5,1)`、Pivot `(0.5,0.5)`，只改 Y 即可。
- 运行时以 Prefab 烘焙坐标为准；代码常量仅在 Prefab 缺失、代码补建时生效，两边必须同步。

## 允许修改的文件
- `Assets/Scripts/View/DepthHUD.cs`（仅两个 Y 常量）
- `Assets/Resources/UI/Prefabs/DepthHUD.prefab`（仅 Depth、DepthOrn 两节点的 `m_AnchoredPosition.y`）

## 改动要求
1. 代码常量各 +15 设计 px：
   - `DepthCenterY`：`52.0f` → `67.0f`
   - `OrnCenterY`：`78.0f` → `93.0f`
   - 数字与下划线相对间距保持不变（仍 26 设计 px），只整体下移。
2. Prefab 两节点 Y 同步下移 `15 × K`（K=1.9231，即 28.8465 屏幕像素，向下为负，Y 更负）：
   - `Depth`：`-100.0012` → 约 `-128.85`（精确值 `-67.0 × 1.9231 ≈ -128.8477`）
   - `DepthOrn`：`-150.0018` → 约 `-178.85`（精确值 `-93.0 × 1.9231 ≈ -178.8483`）
   - 只改 `m_AnchoredPosition.y`，`x`、锚点、Pivot、`m_SizeDelta` 均不动；保持 Prefab YAML 格式完整，不破坏其他节点。
3. 代码常量与 Prefab 数值必须互相吻合（都对应 67 / 93 设计 px），保证补建路径与烘焙路径位置一致。

## 不许做
- 不动其他 HUD 元素：底栏水滴/潮涌井/齿轮按钮、竖轨、 knob、里程碑提示、字体与字号。
- 不改数字/下划线的尺寸、颜色、花纹、层级；不顺手重构无关代码。
- 不进 Play 截图、不做运行时 UI 验收（实机由用户自己看）。
- 不提交 git。

## 验收标准
- 编译 0 error CS、0 新增 warning CS。存量豁免：`TideWellPreview.cs` CS0162、CS0414×3、CS0649×7；`WxEditor` CS0414×1。
- 在工程工作记录 `SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md` 追加一条：日期 2026-12-10、主题「顶部深度数字/下划线再下移避让刘海」、涉及文件、要点（下移 15 设计 px，代码常量与 Prefab 同步）、验证状态（编译通过 / 待实机验收）。
