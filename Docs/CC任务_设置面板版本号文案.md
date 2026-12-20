# CC 任务：设置面板底部 About 标签——版本号读包版本 + 删第二行文案（含 Prefab 优先路径）

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，WebGL 微信小游戏）

## 背景（已核对的路径事实）
- `SettingsPanel.BuildOrLoadContent`（约 65–79 行）**Prefab 优先**：`Resources.Load("UI/Prefabs/SettingsContent")` 存在就直接 Instantiate 返回，**不走** `BuildContentCode` / `BuildContentCodeStatic`。
- 因此只改代码构建里的文案，实机加载的仍是 Prefab 烘焙的旧两行，不会生效。
- Prefab `Assets/Resources/UI/Prefabs/SettingsContent.prefab` 的 About 节点：`m_Text` 旧两行「深海助眠 · 版本 1.0\n深海上浮 · 本地存档」，SizeDelta {576.93, 107.69}，FontSize 25，Alignment UpperCenter，颜色 0.54/0.66/0.72/0.9，LineSpacing 1；`SettingsContentView.aboutText` 已绑定该节点。
- 版本号口径：工程包版本 `bundleVersion = 0.1.0`（构建脚本 `SleepBugBuild.cs` 设为 0.1.0，**不要改**）；运行时 `Application.version` 返回该包版本。

## 允许修改的文件（仅此一个）
`Assets/Scripts/View/SettingsPanel.cs`（Prefab 文件本身**不改**，旧文本由运行时覆盖）

## 具体改动

### 1. 运行时覆盖 About 文本（关键，走 WireContent 统一入口）
`WireContent(SettingsContentView c)` 是 Prefab 加载与代码构建两条路径都会经过的方法。在其中对 `c.aboutText` 做覆盖：
- `c.aboutText.text = "深海助眠 · 版本 " + Application.version;`（版本号取 `Application.version`，**不要写死**版本数字）
- 删除第二行「深海上浮 · 本地存档」，About 只保留版本号一行。
- 若 `c.aboutText == null` 直接跳过，不报错。

### 2. 标签高度收窄为单行
- Prefab 旧高度 107.69 是两行用的；在覆盖文本后，把 `aboutText` 的 RectTransform 高度收为单行（按其现有 FontSize 行高取合理值，避免裁字）；**锚点、anchoredPosition、pivot、对齐、颜色、字号、LineSpacing 保持不变**。
- 代码构建路径 `BuildContentCodeStatic` 里的尺寸与文本保持与上述口径一致（单行、版本号拼接 `Application.version`），作为 Prefab 缺失时的兜底。

### 3. 其他
- `SettingsContentView.aboutText` 字段保留不动。
- 第一行产品名「深海助眠」与 `PlayerSettings.productName` 一致，保留。

## 不许做
- 不改 Prefab、不改 `SleepBugBuild.cs`、`ProjectSettings`、产品名/公司名；不改其他面板与脚本。
- 不改 `.meta`、场景、Packages；不提交 git、不进 Play、不截图、不打包。
- 不顺手重构、不调整音量滑块等其他控件。

## 验收标准
- 编译 0 error CS、0 新增 warning CS（存量豁免）。
- 设置面板底部无论走 Prefab 还是代码构建，都只显示一行「深海助眠 · 版本 0.1.0」（版本号取自 Application.version），无第二行，单行不挤、不裁字。

## 工作记录
完成后在 `Docs/工程工作记录.md` 追加/更新一条：日期 2026-12-20，主题「设置面板版本号读包版本并删本地存档第二行（含 Prefab 运行时覆盖）」，列出涉及文件、改动要点、编译通过待实机验收。只追加该文件。
