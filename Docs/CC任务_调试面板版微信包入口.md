# CC 任务：新增「调试面板版」微信包构建入口

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3）

## 背景
调试面板（`SleepBugDebugHud`）由 `#if SLEEPBUG_DEV` 宏控制挂载；正式打包入口 `BuildWeChatMinigame()` 不注入该宏，当前 `ProjectSettings.asset` 的 `scriptingDefineSymbols: {}`。本次需要一个**带调试面板**的真机预览微信包：打包时在会话内临时注入 `SLEEPBUG_DEV` 宏，出包；正式入口保持不注入宏。

## 允许修改的文件（仅限这 1 个）
`Assets/Scripts/Editor/SleepBugBuild.cs`

## 具体改动
1. 在现有 `BuildWeChatMinigame()` 旁边新增一个静态方法，挂菜单：
   ```
   [MenuItem("SleepBug/打包/微信小游戏（调试面板）")]
   public static void BuildWeChatMinigameWithDebug()
   ```
2. 该方法内：
   - 先调用现有私有辅助方法 `EnsureScriptingDefine(BuildTargetGroup.WebGL, "SLEEPBUG_DEV")`（复用，不重写）；
   - 然后直接 `BuildWeChatMinigame();` 复用全部既有导出/修补/统计逻辑。
3. 正式入口 `BuildWeChatMinigame()` 的逻辑、宏注入口径保持不变，仍然**不**注入 `SLEEPBUG_DEV`。
4. 不得在调试入口里调用任何保存 PlayerSettings / ProjectSettings 的方法；`EnsureScriptingDefine` 只做会话内 `PlayerSettings.SetScriptingDefineSymbolsForGroup`，不要把宏写回 `ProjectSettings.asset`。

## 不许做
- 不改 `ProjectSettings/ProjectSettings.asset`、`Packages`、`.meta`、其它任何源码。
- 不改调试面板脚本本身、不改玩法/数值/UI/音频。
- 不提交 git、不保存场景、不进 Play 截图、不实际触发打包导出（打包由主 Agent 后续执行）。

## 验收标准
- 编译 0 error CS、0 新增 warning CS（存量豁免：`TideWellPreview.cs` CS0162、CS0414×3）。
- 两个菜单入口并存：正式「微信小游戏」不注入宏；「微信小游戏（调试面板）」注入 `SLEEPBUG_DEV` 后走原构建。

## 工作记录
完成后在 `Docs/工程工作记录.md` 追加一条：日期 2026-12-08，主题「新增调试面板版微信包构建入口」，列出涉及文件、要点、编译通过待打包验收。只追加该文件，勿碰同目录其它工作记录。
