# CC 任务：修复调试面板不出现（SLEEPBUG_DEV 宏未落盘）

## 背景与根因

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`。
- 上一轮已在 `SleepBugDebugHud` 加「刷出试用电视 / 刷出奖励箱」按钮，但用户重新 Play 后**看不到调试面板**。
- 排查结论（已实测）：
  - `Assets/Scripts/Editor/SleepBugBuild.cs` 里 `EnsureScriptingDefine` / `RemoveScriptingDefine` 只调用了 `PlayerSettings.SetScriptingDefineSymbolsForGroup(...)`，**没有 `AssetDatabase.SaveAssets()`**。
  - 当时宏只写进 Unity 进程内存；重编译 / Play 退出后回读磁盘 `ProjectSettings.asset`，WebGL `scriptingDefineSymbols` 仍为空（实测 `WebGL: ` 后无宏）。
  - 于是 `DeepSeaBootstrap` 里 `#if SLEEPBUG_DEV` 条件不成立，`SleepBugDebugHud` 整个未挂载，左上角「调试」按钮也不存在。

## 目标

让 `SLEEPBUG_DEV` 真正**持久化落盘**到 `ProjectSettings.asset`，并在编辑器当前编译目标上生效；重新 Play 后左上角能出现「调试」按钮、F1 可展开面板。

## 允许改动的文件

- 仅 `Assets/Scripts/Editor/SleepBugBuild.cs`。
- 其余文件一律不动。

## 具体要求

1. **宏写入后必须落盘**：在 `EnsureScriptingDefine` / `RemoveScriptingDefine` 调用 `PlayerSettings.SetScriptingDefineSymbolsForGroup(...)` 之后，补 `AssetDatabase.SaveAssets()`，确保宏真正写回 `ProjectSettings.asset`（Editor 域，脚本本就在 Editor 目录）。
2. **核对编译目标**：`EnableDebugPanelDefine` 执行时核对当前 active build target 是否为 WebGL；若不一致，`Debug.LogWarning` 提示当前平台即可，**不要擅自切换平台**（避免触发长编译）。
3. **落盘回读确认**：执行注入后，回读磁盘 `ProjectSettings.asset`，确认 WebGL `scriptingDefineSymbols` 包含 `SLEEPBUG_DEV`；触发一次脚本重编译，反射确认 `Assembly-CSharp` 已编入该宏、`SleepBugDebugHud` 类型可正常加载。

## 验收标准（缺一项不算完成）

- 磁盘 `ProjectSettings.asset` 的 WebGL `scriptingDefineSymbols` 实测含 `SLEEPBUG_DEV`（不是只在内存）。
- 编译 **0 error**（存量 warning 保留）。
- 在 `Docs/工程工作记录.md` 末尾追加一条简短修复记录：日期（2026-12-12）+ 主题 + 涉及文件 + 要点 + 验证状态。

## 禁区

- 不得改坏 `BuildWeChatMinigame` 正式包开头「移除残留 SLEEPBUG_DEV」的防漏逻辑；正式包仍不得出现调试面板。
- 不动 View 层面板、按钮、两个 Spawner 的代码。
- 不打包导出、不 git 提交、不进 Play 截图；面板实际表现由用户在 Unity 验收。
