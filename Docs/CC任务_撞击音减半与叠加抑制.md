# CC 任务：撞击音音量减半 + 多撞击并发叠加抑制

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许修改的文件（仅此两个）
- `Assets/Scripts/Core/SleepBugAudio.cs`
- `Assets/Scripts/View/TideWellPreview.cs`

## 背景现状（已核实）
- 撞击音走 `SleepBugAssets.SfxPeg`（当前 = `Audio/Sfx/sfx_click_01`），两个播放点：
  - `TideWellPreview.cs:2993`：`EnsureAudio()?.TidePegHit(0.30f);`（撞柱/分裂/琥珀落点，`TidePegHit` 内随机 pitch 0.94~1.12）。
  - `TideWellPreview.cs:3314`：`EnsureAudio()?.PlaySfx(SleepBugAssets.SfxPeg, 0.34f, 1.2f);`（分裂球生成）。
  - `SleepBugAudio.cs:584` `TidePegHit(float vol = 0.30f)` 默认参数。
- OneShot 现状（`SleepBugAudio.cs:768-809`）：`SfxVoiceCount=6` 轨循环分配、`PlayOneShot` 不 Stop；同 clip `SfxCoalesceSec=0.05f` 内合并一次；每帧 `MaxOneShotsPerFrame=6`。**没有按 clip 的并发上限或重复衰减**，同一时刻多撞击在不同轨叠加、音量线性相加，导致过响/发炸。
- 音量链路：`PlayOneShot(clip, vol * _sfxVol(0.7) * _master)`；`priority=0` 普通音、`priority=1` 重要音（爆炸/结算）。

## 改动要求

### 1. 撞击音音量减半（在现有基础上 ×0.5）
- `TideWellPreview.cs:2993`：`TidePegHit(0.30f)` → `TidePegHit(0.15f)`。
- `TideWellPreview.cs:3314`：`PlaySfx(SfxPeg, 0.34f, 1.2f)` → `PlaySfx(SfxPeg, 0.17f, 1.2f)`（pitch 1.2 不动）。
- `SleepBugAudio.cs:584`：`TidePegHit` 默认参数 `vol = 0.30f` → `0.15f`。

### 2. 多撞击并发叠加抑制（SFX 层，按 clip 维度）
在 `OneShot(...)` 内对 `priority <= 0` 的普通音增加同 clip 短窗并发控制（重要音 `priority=1` 不参与）：
- 按 clip 统计短窗（建议窗口 ~0.18s，常量定义、取保守值）内已并发播放的次数。
- 窗口内同一 clip：第 1 次正常音量；第 2 次起音量按固定系数递减（建议 ×0.7，常量）；同 clip 并发达到上限（建议 2 轨，常量）后，后续新触发直接丢弃，不再叠加。
- 窗口超时后计数自然复位；统计以 clip 引用为键，注意字典在 voice 重建/场景切换时不要泄漏陈旧条目。
- 只抑制重复高频音的叠加，不得压低单次正常撞击的清晰度，不得改变爆炸/结算/得分等其它音效的既有音量与行为。

## 不许顺手扩展
- 不新增 AudioMixer / limiter 资源，不改 BGM、主音量、`_sfxVol`/`_master` 档位与存档键。
- 不改撞击音素材 `sfx_click_01.mp3` 及其 `.meta`；不改 pitch、其它音效常量与播放点、玩法逻辑、prefab、其它脚本、`ProjectSettings`、`Packages`。
- 不保存场景、不进 Play 截图、不提交 git。

## 验收标准
- 编译 0 error CS、0 新增 warning CS（存量基线 warning 维持原状，不得新增）。
- 单次撞击音量约为改动前一半；同一时刻连续/多颗撞击不再音量叠加发炸，重复撞击有自然的衰减上限；爆炸、结算等重要音与其它音效听感不变。
- 完成后在 `Docs/工程工作记录.md`（`SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md`）追加一条记录：日期 2026-12-08、主题、涉及文件、要点、验证状态。
