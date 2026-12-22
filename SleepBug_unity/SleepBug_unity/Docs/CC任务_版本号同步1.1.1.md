# CC 任务：包版本号统一升到 1.1.1（设置页版本号随包版本）

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，WebGL 微信小游戏）

## 背景（已核对的路径事实）
- 游戏内设置面板底部 About 文案由 `SettingsPanel.cs` 运行时拼接：`"深海助眠 · 版本 " + Application.version;`，**版本号取自包版本 `Application.version`，不在代码/Prefab 里写死数字**。
- 因此设置页显示什么版本，取决于工程 `bundleVersion`。本次把包版本从 `1.1.0` 统一升到 `1.1.1`，设置页即显示 1.1.1，无需改任何 UI 文案。
- 现状落点（主 Agent 已 grep 定位，行号以你实际读到的为准）：
  1. `ProjectSettings/ProjectSettings.asset`：`bundleVersion: 1.1.0`
  2. `Assets/Scripts/Editor/SleepBugBuild.cs`：微信小游戏专用导出方法内 `PlayerSettings.bundleVersion = "1.1.0";`（约 52 行）
  3. `Assets/Scripts/Editor/SleepBugBuild.cs`：通用 `BuildTo` 方法内 `PlayerSettings.bundleVersion = "1.1.0";`（约 557 行）

## 允许改动的精确文件（仅此两个）
1. `ProjectSettings/ProjectSettings.asset`
2. `Assets/Scripts/Editor/SleepBugBuild.cs`

## 具体改动
- 上述三处的 `1.1.0` 全部改为 `1.1.1`：
  - ProjectSettings.asset 中 `bundleVersion: 1.1.1`
  - 两处 `PlayerSettings.bundleVersion = "1.1.1";`
- 改完全工程 grep 确认：不再存在指向本游戏包版本的 `1.1.0`（注释/历史记录除外）。

## 明确禁止（不要动）
- `SleepBugBuild.cs` 约 302 行开放数据域 Layout 模板里的 `"version": "1.0.16"`：那是 wx openData 插件 Layout 版本号，**与游戏版本无关，保持原样**。
- 不改 Prefab `Assets/Resources/UI/Prefabs/SettingsContent.prefab` 的烘焙旧文本（运行时由 Application.version 覆盖，历史口径不动 Prefab）。
- 不改任何业务逻辑、UI、场景、广告位 ID、云函数目录、`game.json` 模板、DN SDK 配置、产品名/公司名。
- 不顺手重构、格式化或重排无关代码；不动 `#if SLEEPBUG_DEV` 调试逻辑。
- 不改 `.meta`、Packages；不提交 git、不进 Play、不截图、不打包。

## 验收标准（缺一项不算完成）
- 编译 0 error CS；既有 warning 不新增、不减少（存量豁免）。
- 三处包版本号统一为 `1.1.1`；ProjectSettings.asset 与两处 Build.cs 一致。
- 设置面板 About 运行时读取 `Application.version`，不出现写死的版本数字。

## 工作记录
完成后在 `Docs/工程工作记录.md` 追加一条：日期 2026-12-21，主题「包版本号 1.1.0 → 1.1.1（设置页随包版本显示）」，列出改动文件与要点，注明编译通过、待实机验收。只追加该文件。

## 备注
- 出包由主 Agent 后续 batchmode 执行，CC 侧无需启动 Unity、不出包。
- 微信后台上传时填写的版本号同样为 `1.1.1`（DN 上报 app_version 取后台填写值，与工程 bundleVersion 是两个字段，本任务不动后台）。
