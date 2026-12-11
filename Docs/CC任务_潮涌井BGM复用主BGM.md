# CC 任务：潮涌井 BGM 复用主 BGM（amb_bgm）

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3）

## 背景
当前主玩法与潮涌井小玩法是两首 BGM：主 BGM `Audio/Amb/amb_bgm.mp3`，潮涌井专属 `Audio/Amb/amb_tide.mp3`（`LoadTideBgm` 加载，进潮涌井 `EnterTideBgm` 切换、退出 `ExitTideBgm` 切回）。现要求潮涌井 BGM 也用 `amb_bgm.mp3`，即两玩法共用同一首主 BGM。

## 允许修改的文件
`Assets/Scripts/Core/SleepBugAudio.cs`（唯一源码改动；`SleepBugAssets.cs` 的 `AmbTide` 常量保留不删）

## 具体改动
1. **`LoadTideBgm(AudioClip mainFallback)`**：不再加载 `AmbTide` / `AmbWhispers` / `AmbWhispersFallback`，直接返回入参 `mainFallback`（主 BGM clip）。保持方法签名与返回类型不变。
2. 初始化处 `_tideBgmClip = LoadTideBgm(bgmClip);` 保留（结果即主 BGM）；加载日志里 `tide=` 一项随之等于主 BGM 名，无需删日志。
3. 删除/调整「潮涌井 BGM 缺失」警告：复用主 BGM 后，主 BGM 缺失已有 `if (bgmClip == null) Debug.LogError(...)` 覆盖；不再针对 `AmbTide` 打缺失警告。
4. `EnterTideBgm()` / `ExitTideBgm()` 对外签名与内部既有框架**保留不动**：SFX 分轨重建（`RebuildSfxVoices`）、`RecoverAudioRuntime`、`WarmTideSfx`、`AudioListener.volume` 恢复、`_ambBgm` 播放/静音判断等逻辑一律保持。
   - 因 `_tideBgmClip == _mainBgmClip`，进场时 `_ambBgm.clip` 已是同一首，应走「已是同曲、只确保播放」分支，不 Stop、不重置 `time`，BGM 连续不断。
5. `SleepBugAssets.cs` 里 `AmbTide` 常量保留（不删、不改值）；`amb_tide.mp3` 素材文件保留在磁盘，不删不改名。

## 不许做
- 不改 `EnterTideBgm` / `ExitTideBgm` 被调用处（`TidePegPlay.cs`、`TideWellPreview.cs`）。
- 不改 SFX 音量/分轨、不改主 BGM 加载链 `LoadMainBgm`、不改静音/音量巡检逻辑。
- 不改其它脚本、`.meta`、`ProjectSettings`、`Packages`；不提交 git、不保存场景、不进 Play 截图。

## 验收标准
- 编译 0 error CS、0 新增 warning CS（存量豁免：`TideWellPreview.cs` CS0162、CS0414×3）。
- 潮涌井进/出场不再切换到 `amb_tide`，全程与主玩法共用 `amb_bgm`；进出场 BGM 不中断、不重置播放进度。

## 工作记录
完成后在 `Docs/工程工作记录.md` 追加一条：日期 2026-12-08，主题「潮涌井 BGM 复用主 BGM amb_bgm」，列出涉及文件、改动要点、编译通过待实机验收。只追加该文件，勿碰同目录其它工作记录。
