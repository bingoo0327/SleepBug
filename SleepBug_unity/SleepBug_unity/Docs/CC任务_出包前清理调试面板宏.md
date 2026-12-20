# CC 任务：出包前清理调试面板宏（SLEEPBUG_DEV）

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
出包前需要把调试面板从正式包里摘掉。当前 `ProjectSettings/ProjectSettings.asset` 的 WebGL 脚本宏里残留 `SLEEPBUG_DEV`，导致被 `#if SLEEPBUG_DEV` 包裹的调试面板（`SleepBugDebugHud`，含手动刷出试用电视 / 奖励箱按钮）会被编译进包。正式导出流程本身（`SleepBugBuild.cs`）在构建前也会移除该宏，本次先把落盘在 ProjectSettings 里的残留清掉。

## 允许改动的精确文件（仅这一个）
- `ProjectSettings/ProjectSettings.asset`，**只改 `scriptingDefineSymbols` 段**。

## 具体动作
1. 定位 `scriptingDefineSymbols:` 段（当前约 L818-819）：
   ```yaml
   scriptingDefineSymbols:
     WebGL: SLEEPBUG_DEV
   ```
2. 移除 WebGL 下的 `SLEEPBUG_DEV`，使该段为空，写成合法 YAML：
   ```yaml
   scriptingDefineSymbols: {}
   ```
3. 不要改动其他平台宏、不要动该段以外的任何设置项。

## 明确禁止
- **不要删除或修改任何 `#if SLEEPBUG_DEV` 包裹的脚本代码**（`Assets/Scripts/Core/DeepSeaBootstrap.cs`、`Assets/Scripts/Editor/SleepBugBuild.cs`、调试面板脚本等）。这些代码保留，以后需要真机调试时在 WebGL 脚本宏里加回 `SLEEPBUG_DEV` 即可。
- 不重构、不格式化、不重排无关文件。
- 不改广告位 ID、不改 DN SDK 凭证 / 云环境 ID / 云函数名。
- 不导出微信包、不提交 git、不进 Play 截图。

## 验收标准
1. `ProjectSettings.asset` 内 WebGL 的 `scriptingDefineSymbols` 不再含 `SLEEPBUG_DEV`，YAML 合法可解析。
2. 静态核对被 `#if SLEEPBUG_DEV` / `#endif` 包裹的代码配对完整；宏移除后不会留下未包裹的悬空引用或编译错误。
3. 工程无新增编译 error（CC 侧做静态检查；若本机无法跑 Unity 编译，在结果里明确说明哪些做了静态核对、哪些未实测）。

## 工作记录
在 `Docs/工程工作记录.md` 追加一条 2026-12-12 条目：日期 + 主题（出包前清理调试面板宏）+ 涉及文件 + 要点（移除 WebGL 残留 SLEEPBUG_DEV，保留宏包裹代码）+ 验证状态。沿用该文件现有条目格式。
