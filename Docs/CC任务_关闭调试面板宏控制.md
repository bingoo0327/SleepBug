# CC 任务：正式包关闭调试面板（宏控制，可逆）

## 日期
2026-12-07

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，WebGL/微信小游戏）

## 背景与目标
正式微信包里不希望出现左上角「调试」高度面板（改里程 / 跳深度带 / 刷垃圾 / 解锁奇观 / 表情池预览等）。采用**开发宏 `SLEEPBUG_DEV` 控制挂载**的可逆方案：正式导出不注入该宏，面板不创建；以后需要真机调试时，在 WebGL 脚本宏里加回 `SLEEPBUG_DEV` 即可恢复。**不要删除 `SleepBugDebugHud.cs` 类与功能代码。**

## 现状（已排查，勿重复通读）
- `Assets/Scripts/Core/DeepSeaBootstrap.cs`
  - 第 69 行：`SleepBugDebugHud debugHud = null;`
  - 第 82-83 行：`debugHud = gameObject.AddComponent<SleepBugDebugHud>(); debugHud.Bind(_drift, _zones, _hud, null);`
  - 第 99 行：`debugHud?.SetTrash(_trash);`
  - 第 81 行注释写明「不依赖 SLEEPBUG_DEV」，需随实现更新。
- `Assets/Scripts/Editor/SleepBugBuild.cs`
  - 第 76 行：`EnsureScriptingDefine(BuildTargetGroup.WebGL, "SLEEPBUG_DEV");`（打包时给 WebGL 注入开发宏，注释「真机保留调试高度面板」）。
- 全工程业务代码**没有**其它 `#if SLEEPBUG_DEV` 条件编译引用；两个场景均未直接挂载 `SleepBugDebugHud` 组件。
- `InputHandler.cs:191` 按节点名 `"SleepBugDebugHud"` 做触摸穿透判断；面板不存在时该判断自然不命中，**保留不动**。

## 需要做的改动（仅限以下两个文件）

### 1. `DeepSeaBootstrap.cs`：调试面板挂载包进宏
- 把 `debugHud` 字段声明、`AddComponent`、`Bind`、`SetTrash` 全部用 `#if SLEEPBUG_DEV ... #endif` 包裹；无宏编译时不创建面板、也不出现对 `debugHud` 变量的引用，保证 0 error。
- 注意：第 99 行 `debugHud?.SetTrash(_trash);` 必须一并在宏内，否则无宏时字段未定义会编译报错。
- 更新第 81 行注释，说明「仅在定义 SLEEPBUG_DEV 开发宏时挂载调试面板；正式导出不注入该宏」。

### 2. `SleepBugBuild.cs`：正式微信包不再注入开发宏
- 在 `BuildWeChatMinigame()` 中移除第 76 行 `EnsureScriptingDefine(BuildTargetGroup.WebGL, "SLEEPBUG_DEV");` 调用（正式导出不带调试面板）。
- `EnsureScriptingDefine` 辅助方法若已无其它调用，可保留空着不要删（避免牵连）；同步更新附近「真机保留调试高度面板」的过时注释。
- 不要改动打包配置本身（AppID、压缩、Strip、Bloom 保活、模板、game.js 修补、符号移除等）。

## 不许做
- 不删除、不精简 `SleepBugDebugHud.cs` 及其功能。
- 不动玩法、存档、广告、UI 布局、字号与其它脚本。
- 不提交 git、不保存场景、不进 Play 截图。

## 验收标准
1. 编译 **0 error CS**、**0 新增 warning CS**（存量豁免：`TideWellPreview.cs` CS0162、CS0414×3）。
2. 确认无宏（正式包）路径下不引用调试面板字段；加回宏时面板行为与改动前一致。
3. 在 `Docs/工程工作记录.md`（工程内 `SleepBug_unity\SleepBug_unity\Docs\工程工作记录.md`，勿碰 `深海弹珠工作记录.md`）追加一条：日期 2026-12-07、主题「正式包关闭调试面板（SLEEPBUG_DEV 宏控制）」、涉及文件、要点、验证状态（编译通过；入包效果待打包后实机验收）。
