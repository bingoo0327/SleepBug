# CC 任务：撞击音素材替换为 sfx_btn（命名 sb_peg_btn）

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 源素材（只读复制，不得移动/删除/改写源文件）
- `I:\NewWork2026\我是摆摊王小游戏\KingOfSales\assets\art_asm\audio\sfx\sfx_btn.mp3`（3386 字节）

## 允许修改/新增的文件
- 新增 `Assets/Resources/Audio/Sfx/sb_peg_btn.mp3` 及其 `.meta`
- `Assets/Scripts/Core/SleepBugAssets.cs`
- `Assets/Scripts/Core/SleepBugAudio.cs`

## 改动要求

### 1. 导入素材
- 把源 `sfx_btn.mp3` 复制为 `Assets/Resources/Audio/Sfx/sb_peg_btn.mp3`（本工程 SFX 统一 `sb_` 前缀；用途是潮涌弹球撞击，沿用 `sb_peg_` 前缀）。
- 为其生成新 `.meta`：guid 全新生成（32 位 hex，不得复用现有 guid）；导入设置对齐同用途先例 `sb_peg_bubble.mp3.meta`：
  - `loadType: 0`、`sampleRateSetting: 0`、`sampleRateOverride: 44100`、`compressionFormat: 1`、`quality: 1`、`conversionMode: 0`、`preloadAudioData: 0`
  - `forceToMono: 0`、`normalize: 1`、`loadInBackground: 0`、`ambisonic: 0`、`3D: 1`
  - `platformSettingOverrides: {}`、`externalObjects: {}`、`userData`/`assetBundleName`/`assetBundleVariant` 留空
- 复制/写 meta 后经 Unity MCP 刷新 AssetDatabase，确认 `sb_peg_btn.mp3` 已导入且 clip 可加载（非空、可解码）。

### 2. 代码接线
- `SleepBugAssets.cs:43`：`SfxPeg` 由 `"Audio/Sfx/sfx_click_01"` 改为 `"Audio/Sfx/sb_peg_btn"`；同步更新该常量上方注释，写明是潮涌弹球撞柱/分裂球生成的撞击音。
- `SleepBugAudio.cs` 预热清单（`WarmTideSfx()`，约 173 行）：把 `"sfx_click_01"` 替换为 `"sb_peg_btn"`（裸文件名，与清单写法一致）。

## 不许顺手扩展
- 不改撞击音量（`TidePegHit` 默认 0.15f、`TideWellPreview.cs:3314` 的 0.17f）、pitch、上一轮做的同 clip 并发叠加抑制逻辑。
- 不删除、不移动、不改写 `sfx_click_01.mp3`、`sb_peg_bubble.mp3` 及其 `.meta`（旧素材先保留，本次不做资源清理）。
- 不改其它音效常量/播放点、BGM、音量档位；不改 `TideWellPreview.cs`、prefab、其它脚本、`ProjectSettings`、`Packages`。
- 不保存场景、不进 Play 截图、不提交 git。

## 验收标准
- 编译 0 error CS、0 新增 warning CS（存量基线 warning 维持原状，不得新增）。
- 撞击实际播放 `sb_peg_btn`；预热清单不含残留 `sfx_click_01`；新 clip 导入可加载。
- 完成后在 `Docs/工程工作记录.md`（`SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md`）追加一条记录：日期 2026-12-08、主题、涉及文件（含新素材 guid）、要点、验证状态。
