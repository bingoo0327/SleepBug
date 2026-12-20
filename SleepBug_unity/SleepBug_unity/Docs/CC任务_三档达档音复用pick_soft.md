# CC任务：三档达档音复用 sb_pick_soft

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景与口径
三档长按蓄力的达档提示音，当前在 `SleepBugAudio.PlayChargeTierBeep(int tier)` 里按 tier 分别加载 `sb_charge_tier1/2/3.wav`。
产品决定：**三档达档提示音统一复用现有拾取软物素材 `sb_pick_soft.wav`**（路径常量 `SleepBugAssets.SfxPick = "Audio/Sfx/sb_pick_soft"`），不再分档播放不同素材。

- 素材参数（已实测）：0.260s，单声道 16bit，主频 328.4Hz，peak 0.501，RMS 0.092。
- 该素材当前已被 `Collect()`（普通拾取软物，音量 0.40f）使用，本次复用不影响该调用。

## 允许改的精确文件

### 1. `Assets\Scripts\Core\SleepBugAudio.cs`
- 改 `PlayChargeTierBeep(int tier)`：case 1 / 2 / 3 统一改为取 `SleepBugAssets.SfxPick`；不再按 tier 区分素材。
- 保持现有静默兜底：`_sfx == null`、`_muted`、素材缺失、tier 非法（default）时静默返回。
- `OneShot` 的音量、音调保持现状（1f, 1f），不要改成拾取音的 0.40f。
- 更新该方法上方 XML 注释：说明三档共用 sb_pick_soft，不再引用 tier1/2/3 素材。

### 2. `Assets\Scripts\Core\SleepBugAssets.cs`
- 全局搜索确认 `SfxChargeTier1` / `SfxChargeTier2` / `SfxChargeTier3` 除 `SleepBugAudio.cs` 外无任何引用后，删除这三个常量定义（含其上方注释行 68–73）。
- 若搜索发现仍有其他引用，则**保留常量**，并在工作记录里写明引用位置，不要强行删除。

## 验收标准
- Unity 编译 **0 error**；不新增既有 warning。
- 三档（1/2/3）达档瞬间都播放 `sb_pick_soft`；普通拾取 `Collect()` 的 pick_soft 调用行为不变。
- 档位判定、倍率、时长、0.7s 打断逻辑、上浮挂起接续等一律不动。
- 不进 Play 截图、不做 UI 实机验收（验收由用户真机进行）。

## 禁止项
- **不要删除** `sb_charge_tier1/2/3.wav` 及其 `.meta` 素材文件（暂留，待产品确认后再统一清理）。
- 不顺手重构、格式化、调整缩进无关文件；不改其他音效路径、音量、音调。
- 不扩展到排行榜、签到、宝箱或其他玩法。

## 回滚
改动仅上述两个 `.cs` 文件，可由版本控制还原；音频素材未做任何改动。

## 工作记录
完成后在 `Docs\工程工作记录.md` 追加一条记录，含：改动文件、三档复用 sb_pick_soft 的口径、编译结果、常量是否删除及理由。
