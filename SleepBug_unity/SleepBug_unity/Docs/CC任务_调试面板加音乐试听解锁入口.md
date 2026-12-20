# CC 任务：调试面板加音乐解锁 / 试听切换入口（交 CC）

## 一、背景与目标

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 内测调试包（`SLEEPBUG_DEV` 宏）下，古筝 / 流水鸟鸣两首曲目要等签到 D3 才解锁，正常流程测不到「切换音乐」效果。
- 目标：在现有调试面板里加一组音乐调试入口，一键解锁全部曲目、逐首试听切换、可重置音乐进度；**调试路径不触发正式埋点**，不污染内测上报数据。

## 二、现状（已勘查，直接采信）

### 音乐服务 `Assets/Scripts/Core/MusicService.cs`
- 曲目登记表 `Tracks`：`default`（深海摇篮曲，自带）/ `guzheng`（古筝流水）/ `streambird`（流水鸟鸣）；Id 常量 `DefaultId / IdGuzheng / IdStreambird`。
- 持久化：`sb_music_owned`（逗号分隔 Id，初始含 default）、`sb_music_current`（初始 default）。
- 现有正式接口：
  - `Grant(id)`：幂等授予，**首次新获得会上报 `music_unlock`**（`SleepBugTrack.TrackEvent`）。
  - `SetCurrent(id)`：校验已拥有后切歌落盘并即时 `ApplyBgmTrack`，**会上报 `music_select`**。
  - `IsOwned(id)` / `CurrentId()` / `ResetProgress()`（清回 default，不上报）。
- 无调试专用解锁 / 切歌 / 重置接口。

### 调试面板 `Assets/Scripts/View/SleepBugDebugHud.cs`
- 纯代码 Build 按钮；已有「解锁全部角色」「重置本轮签到」等调试入口，范式可复用。
- 面板在 `DeepSeaBootstrap.cs` 内仅 `#if SLEEPBUG_DEV` 下 `AddComponent<SleepBugDebugHud>()`，正式导出不带宏即不挂载；面板内按钮天然只在调试包出现，**按钮代码无需额外 `#if` 包裹**。
- 可用工厂方法：`MakeButton(parent, label, pos, size, anchorMin, anchorMax)`、`MakeLabel(...)`、`AddRow(...)`；回调内播音效 `SleepBugAudio.I?.Ui()`，打日志 `Debug.Log`。

### 音乐面板 `Assets/Scripts/View/MusicPanel.cs`
- 正式交互：未拥有灰锁不可点；已拥有点行 `OnRowClicked → MusicService.SetCurrent`。
- `RefreshRows()` 为私有；本任务**不改 MusicPanel 正式交互**。调试入口直切 BGM 即可，不强制刷新音乐面板。

## 三、落地要求

### 1. `MusicService.cs` 新增调试专用静态方法（命名对齐 `MorphShop.DebugUnlockAll` / `SignInService.DebugResetCycle` 范式）

- `public static void DebugUnlockAll()`：把登记表内全部曲目写入 owned 并落盘；**不调用 `Grant`、不触发 `music_unlock` 埋点**。
- `public static bool DebugSetCurrent(string id)`：校验已拥有后写入 `_current`、落盘、`SleepBugAudio.I.ApplyBgmTrack(_current)`；**不触发 `music_select` 埋点**。未拥有 / 未知 Id 返回 false。
- `public static void DebugResetMusic()`：复用现有 `ResetProgress()` 逻辑（清回 default、不上报）。
- 内部切歌逻辑抽到私有方法复用，避免 `SetCurrent` 与 `DebugSetCurrent` 重复实现；正式 `Grant` / `SetCurrent` 的埋点与判定逻辑保持原样不动。

### 2. `SleepBugDebugHud.cs` 调试面板新增「背景音乐」区

位置：放在现有「解锁全部角色」按钮附近，样式沿用面板既有按钮/标签。

- 标签「背景音乐」。
- 按钮「解锁全部曲目」：回调 `MusicService.DebugUnlockAll()`，播 UI 音效 + 日志。
- 三首曲目试听按钮（一行三键，复用 `AddRow` 范式或现有三键布局）：
  - 「深海摇篮曲」→ `default`；「古筝流水」→ `guzheng`；「流水鸟鸣」→ `streambird`。
  - 回调：先 `DebugUnlockAll()` 兜底，再 `MusicService.DebugSetCurrent(id)`；切换成功即生效，失败打日志。
- 按钮「重置音乐」：回调 `MusicService.DebugResetMusic()`。
- 曲目名 / Id 以 `MusicService.Tracks` 登记表为准，不要在面板里硬编码第二份曲目表；可遍历 `MusicService.Catalog()` 生成试听按钮，按钮文案用 `Track.Name`。

### 3. 埋点口径（硬性）

- 调试解锁 / 切歌 / 重置一律**不写** `music_unlock`、`music_select`；本入口不打开 `MusicPanel`，不触发 `music_panel_open`。
- 不得改动既有签到 6 事件、音乐三事件的调用与字段口径。

## 四、约束与验收

- 只读正式逻辑：不改 `Grant` / `SetCurrent` / 拥有态判定 / `MusicPanel` 正式交互；不动素材、meta、预制体、其他模块。
- 不进 Play、不出包、不截图、不上传发布、不 git 提交。
- 编译：`dotnet build Assembly-CSharp.csproj` 0 error；既有 warning 不新增。
- 完成后在工程台账 `Docs/工程工作记录.md` 追加本次小节：改了哪些文件、新增方法签名、调试入口位置、埋点口径、编译结果。
- 不顺手重构无关文件；发现其他缺陷只记录不修复。
