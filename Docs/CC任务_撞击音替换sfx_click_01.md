# CC 任务：潮涌井球撞击音替换为 sfx_click_01

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许修改的文件（仅此两个）
- `Assets/Scripts/Core/SleepBugAssets.cs`
- `Assets/Scripts/Core/SleepBugAudio.cs`

## 背景现状（已核实）
- 潮涌井球撞击音走常量 `SleepBugAssets.SfxPeg`：
  - `SleepBugAssets.cs:43`：`public const string SfxPeg = "Audio/Sfx/sb_peg_bubble";`
  - `SleepBugAudio.cs:587` `TidePegHit()` 经 `PlaySfx(SfxPeg, vol, pitch)` 播放（随机 pitch 0.94~1.12）。
  - `TideWellPreview.cs:3238` 直接 `PlaySfx(SfxPeg, 0.34f, 1.2f)`。两处都改常量即可全覆盖，不用改播放点。
- 目标素材 `Audio/Sfx/sfx_click_01.mp3` 已在工程内（已被旧点击库 `_clicks[0]` 加载），无需新增素材或 `.meta`。
- `WarmTideSfx()` 预热清单（`SleepBugAudio.cs:166`）当前含 `"sb_peg_bubble"`，需同步替换，避免首次撞击才异步解码。

## 改动要求
1. `SleepBugAssets.cs:43`：`SfxPeg` 路径由 `Audio/Sfx/sb_peg_bubble` 改为 `Audio/Sfx/sfx_click_01`；同步更新该常量上方注释，写明是潮涌弹球撞柱/分裂球生成的点击音。
2. `SleepBugAudio.cs:166`：预热清单里的 `"sb_peg_bubble"` 替换为 `"sfx_click_01"`（裸文件名，与清单内其它项写法一致）。
3. 播放点的音量、pitch（含 `TidePegHit` 随机音高、3238 行固定 1.2）一律保持不变。

## 不许顺手扩展
- 不删除、不移动、不改写 `sb_peg_bubble.mp3` 及其 `.meta`（变成孤儿也先保留，本次不做资源清理）。
- 不改其它音效常量与播放参数、BGM、音量；不改 `TideWellPreview.cs`、prefab、其它脚本、`ProjectSettings`、`Packages`。
- 不保存场景、不进 Play 截图、不提交 git。

## 验收标准
- 编译 0 error CS、0 新增 warning CS（存量基线 warning 维持原状，不得新增）。
- 撞击时实际播放 `sfx_click_01`，预热清单不含残留 `sb_peg_bubble`。
- 完成后在 `Docs/工程工作记录.md`（`SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md`）追加一条记录：日期 2026-12-08、主题、涉及文件、要点、验证状态。
