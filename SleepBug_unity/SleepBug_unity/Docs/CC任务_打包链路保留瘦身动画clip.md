# CC 任务：打包链路保留已有瘦身动画 clip（出包不再覆盖 Python 瘦身版）

## 背景与根因
- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 现象：出包 `SleepBugBuild.BuildWeChatMinigame → EnsureMorphPipelineReady → 各角色 Tool.SetupAll`，在 `ExtractFromFbx` 内对已存在的同路径 `.anim` 执行 `EditorUtility.CopySerialized(copy, existing)`，用 FBX 原始逐帧曲线整体覆盖现有 clip。导致 Python 瘦身好的 `.anim` 每次出包都被打回未瘦身的大体积版本。
- 目标：**打包出包时沿用已存在的现有 `.anim`（Python 瘦身版），不再被 FBX 副本覆盖**；美术需要从 FBX 强制重抽时，仍可走菜单手动重建。

## 精确文件清单（只改这 7 个）
1. `Assets/Scripts/Editor/ShuiMuTool.cs`
2. `Assets/Scripts/Editor/ZhangyuTool.cs`
3. `Assets/Scripts/Editor/PangxieTool.cs`
4. `Assets/Scripts/Editor/CannonballTool.cs`
5. `Assets/Scripts/Editor/CrownTool.cs`
6. `Assets/Scripts/Editor/MoonJellyPrefabTool.cs`（内部 `ShuiMuTool.SetupAll` 调用透传）
7. `Assets/Scripts/Editor/SleepBugBuild.cs`（`EnsureMorphPipelineReady` 调用传参）

## 改动规则（5 个角色 Tool 同构，统一照此实现）

### 1. SetupAll 签名
- `public static void SetupAll(bool log)` → `public static void SetupAll(bool log, bool rebuildExistingClips)`。
- 菜单入口 `MenuSetupAll`（`[MenuItem("SleepBug/角色/...")]`）调用改为 `SetupAll(true, true)`——手动菜单 = 强制从 FBX 重抽覆盖，保留现有行为。

### 2. ExtractFromFbx 增加开关
- 签名增加 `bool rebuildExistingClips` 形参，透传 `ExtractOptionalFromFbx`（可选待机 clip 同样走该开关）。
- 现有 `existing != null` 分支改为：
  - **`!rebuildExistingClips`（打包链路）**：跳过 `EditorUtility.CopySerialized(copy, existing)` 曲线覆盖；只对 `existing` 依次执行 `AlignClipPathsToModel(existing)`、`ApplyClipSettings(existing, loop)`（loop/stopTime/高质量曲线标记）、`EditorUtility.SetDirty(existing)`，然后 `DestroyImmediate(copy)`，返回 `existing`。**不得改写 existing 的曲线关键帧/通道/绑定。**
  - **`rebuildExistingClips == true`（菜单强制重抽）**：维持现有 `CopySerialized` 覆盖行为不变。
- FBX 源缺失（`src == null`）的兜底分支保持原样。

### 3. 打包链路传 false
- `SleepBugBuild.cs` 的 `EnsureMorphPipelineReady()`：对 `ShuiMuTool/ZhangyuTool/PangxieTool/CannonballTool/CrownTool` 的 `SetupAll(...)` 调用传第二参 `false`。
- `MoonJellyPrefabTool.cs:75` 内部 `ShuiMuTool.SetupAll(false)` 改为 `ShuiMuTool.SetupAll(false, false)`。
- `EnsureMorphPipelineReady` 里 `MoonJellyPrefabTool.EnsureAssets(true)` 保持调用方式不变（其内部已透传 false）。

### 4. 链路完整性
- `BuildController` / `RebuildPrefab` 仍接收 `ExtractFromFbx` 返回的 existing clip；Controller 状态引用、Prefab 挂载不得悬空。
- Avatar、材质（Gel/Lit）、FBX 导入设置、`PrepareIdleFbx/PrepareAnimFbx` 逻辑一律不动。
- `TurtleTool`、`MofangTool` 不在打包链路，**不改**。

## 明确禁止
- 不动任何 `.anim / .meta / .fbx / .controller / .prefab / .mat / .shader` 文件；不动玩法、存档、榜单、广告位、云环境、DN 配置。
- 不重构无关代码、不顺手格式化无关文件；不改其他角色与场景资源。
- 不执行 git 命令；不触发 Unity 出包；不进 Play 模式；不跑 UnityEditor。

## 验收标准（缺一不可）
- `dotnet build Assembly-CSharp.csproj --no-incremental` 与 `dotnet build Assembly-CSharp-Editor.csproj --no-incremental` 均 **0 error**；既有 9 条 warning 原样保留，不新增、不减少。
- 回读核对：5 个 Tool 菜单入口传 `true`、打包链路传 `false`；`ExtractFromFbx` 在 `!rebuildExistingClips` 分支无 `CopySerialized` 覆盖。
- 工作记录追加到 `Docs/工程工作记录.md`：改了哪些文件、每处传参取值、能否回滚。

## 回滚
- 把 5 个 Tool 的第二参及开关判断还原为单参 `SetupAll(bool log)`、`ExtractFromFbx` 恢复无条件 `CopySerialized`；`SleepBugBuild.cs` / `MoonJellyPrefabTool.cs` 调用还原单参。
