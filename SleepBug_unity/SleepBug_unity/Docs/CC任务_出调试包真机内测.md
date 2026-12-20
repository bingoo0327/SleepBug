# CC 任务：出调试包（真机内测用）

## 目标
把当前工程工作区的全部改动，按调试包口径重新导出微信小游戏，供真机内测验收。本轮不改任何业务代码，只做「清理占用 → batchmode 出包 → 核对产物 → 写台账」。

## 路径与环境
- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- Unity 可执行：`C:\Program Files\Unity 2022.3.62f3\Editor\Unity.exe`
- 产物固定目录：`Builds/SleepBug_WX/minigame`
- 工程台账：`Docs/工程工作记录.md`（本任务完成后由你追加一节）

## 出包口径
- 走调试包入口：`SleepBugBuild.BuildWeChatMinigameWithDebug`（保留并注入 `SLEEPBUG_DEV`，调试面板与音乐/签到周期调试入口需在位）。
- **不要**改用 `BuildWeChatMinigame`（那是清调试宏的提审正式包）。

## 执行步骤（严格按顺序）
1. **清理工程占用**
   - 找到占用本工程的 Unity 主进程（窗口标题含 `SleepBug_unity - SleepBug_Main`，WebGL）及其 `AssetImportWorker*` 子进程，结束它们。
   - 结束后删除残留锁文件 `Temp/UnityLockfile`（若存在）。
   - 注意：只结束本工程对应的 Unity 进程；不要按命令行工作目录误杀。
2. **起 batchmode 导出**
   - 命令（示例，按实际路径拼接）：
     ```
     "<Unity.exe>" -batchmode -quit -projectPath "<工程根>" -executeMethod SleepBugBuild.BuildWeChatMinigameWithDebug -logFile "<工程根>/Temp/cc-build-debug.log"
     ```
   - 启动该进程时，父进程/当前 shell 的工作目录**不得**落在 `cloudfunctions/` 或其任何子目录内（历史教训：工作目录留在云函数目录会持锁，导致 `DelectDir` IOException、导出失败）。把工作目录切到工程根或 `C:\` 再启动。
   - 工程被占用时禁止再起第二个 batchmode；确认上一步进程已退、锁已删再启动。
3. **等待退出**：batchmode 同步跑到退出码返回；不要重复拉起第二个实例。

## 验收标准（逐项核对并写进台账）
- 进程退出码 = 0；日志结尾 `Exiting batchmode successfully`。
- 日志中 `WXConvertCore.DoExport = SUCCEED`（或 `SUCCEED`）。
- 日志 **0 条** `error CS`；无致命 `Exception` / `导出失败` / `DN 注入失败`。若出现编译错误，**不要自行改业务代码**，把报错原文（文件+行号+消息）原样写进台账并在回收结论里标出，交回主 Agent。
- 产物 `Builds/SleepBug_WX/minigame` 目录在位；读取 `Builds/SleepBug_WX/size-report.txt`，记录主包 MB、minigame 合计 MB，对照现行限额（主包 ≤4MB、总包 ≤30MB）标注是否合格。
- 核对产物内：`cloudfunctionRoot` 在位、`cloudfunctions/sleepbugIdentity`（index.js + package.json）在位、`dn-sdk.js` 在位、`game.json` 含 openDataContext；调试面板代码路径在 DEV 包在位。
- 不要求截图/进 Play/真机运行（那是用户验收项）。

## 禁止事项
- 不改 `.cs` 业务逻辑、不改素材/贴图/音频、不改广告位 ID、不改 ProjectSettings 与 Packages（除非出包脚本本身既有流程要求）。
- 不做 git 提交 / push。
- 不删除 `Resources` 下任何现有素材；不归档、不移动资产目录。
- 不顺手重构、不补功能、不补埋点。

## 回收结论需写明
- 退出码、DoExport 结果、error CS 条数、包体大小与限额结论、产物关键项在位情况；若失败，贴原始报错与日志关键段。
