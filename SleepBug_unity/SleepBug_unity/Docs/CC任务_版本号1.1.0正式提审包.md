# CC 任务：版本号改 1.1.0（正式提审包）

## 背景
深海助眠（AppID `wx4e527625e15719d1`）本次为已上线应用的版本更新提审。当前 `Builds/SleepBug_WX/minigame` 是带 `SLEEPBUG_DEV` 的调试包；正式提审包由主 Agent 用正式方法 `SleepBugBuild.BuildWeChatMinigame` 出（该方法导出前会移除 `SLEEPBUG_DEV`、`StripWxDebugSymbols`、Master 优化、High stripping）。**本任务 CC 只改版本号并写台账，不跑 Unity batchmode、不出包。**

## 允许改动的精确文件（仅此一个）
- `Assets/Scripts/Editor/SleepBugBuild.cs`

## 改动内容
1. 定位通用 `BuildTo(BuildTarget target, string relativePath)` 方法内这一行（约 554 行）：
   ```csharp
   PlayerSettings.bundleVersion = "0.1.0";
   ```
   改为：
   ```csharp
   PlayerSettings.bundleVersion = "1.1.0";
   ```
2. 确认 WebGL 与 Android 走的是同一个 `BuildTo`，版本号统一为 `1.1.0`，不要在别处再写死 0.1.0。

## 明确禁止
- 不改任何业务逻辑、UI、场景、广告位 ID、云函数目录、`game.json` 模板、DN SDK 配置。
- 不顺手重构、格式化或重排无关代码；不动 `#if SLEEPBUG_DEV` 调试相关逻辑。
- 不删除、不移动、不覆盖用户已有资产与配置。

## 验收标准（缺一项不算完成）
- 编译 0 error；既有 warning 不新增、不减少。
- `bundleVersion` 全工程统一为 `1.1.0`。
- 在 `Docs/工程工作记录.md` 追加一条记录：版本号 `0.1.0 → 1.1.0`、日期 2026-12-20、改动文件 `Assets/Scripts/Editor/SleepBugBuild.cs`。

## 备注
- 出包由主 Agent 后续 batchmode 执行，CC 侧无需启动 Unity。
- 提审时后台填写的版本号同样为 `1.1.0`。
