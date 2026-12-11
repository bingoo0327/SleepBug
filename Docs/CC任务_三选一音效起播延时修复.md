# CC 任务：消除三选一出场 / 退场音效的起播延时

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 现象
三选一（3 选 1）面板：卡片翻牌**出场**与选中后翻回**退场**时，`sb_pick_open` 音效仍有约 0.5s 左右滞后——动画已经出来，声音晚半拍才到。要求出场、退场两侧音效都与翻牌动画起始同帧，不再滞后。

## 允许修改的文件
- `Assets/Scripts/Core/SleepBugAudio.cs`
- `Assets/Scripts/View/TideWellPreview.cs`
- `Assets/Resources/Audio/Sfx/sb_pick_open.mp3.meta`（仅当确需调整导入预载/解码设置时）

## 已排查并排除的方向（不要重复走弯路）
- **协程时序无延迟**：入场 `CoPickCardsFlipIn()` 第一声在协程首帧（`elapsed >= 0`）触发；退场 `CoPickCardsFlipOut()` 在协程起始帧触发一声。两处均无 `WaitForSeconds` / 延迟协程。
- **音频单例非首次创建**：`EnsureAudio()` 在进潮涌井 `EnterTideBgm()` 时已建，三选一触发时 `SleepBugAudio.I` 早已存在，不是初始化卡顿。
- **预热清单已含**：`WarmTideSfx()` 清单已列 `"sb_pick_open"`，经 `LoadSfxCached → EnsureClipDecoded` 同步解码。
- **导入设置非唯一差异**：工程多数短 SFX 同为 `preloadAudioData=0`、`loadType=0`，并非只有本音特殊。

## 需要你在引擎内核查并修复的方向
1. **运行时解码/缓存核实**：用 Unity MCP 在 Play 态核查 `sb_pick_open` clip 在三选一触发前的 `loadState`、是否命中 `_sfxCache`、`loadAudioData` 是否真正常驻；确认预热在目标平台（WebGL/微信）没有因 `preloadAudioData=0` 而在首次 `PlayOneShot` 时才异步解码。
2. **起音点核查**：检查 `sb_pick_open.mp3` 波形开头是否有静音段（clip 时长约 0.50s，用户感知的“0.5s 延时”需排除是开头静音造成）。若开头有明显静音，裁剪静音或在播放对齐实际起音点；不要改动音效本体的音色/尾部。
3. **起播就绪**：核查 `PlaySfx → LoadSfxCached → OneShot` 链路在触发帧 voice 是否就绪，有无被同 clip 合并（`SfxCoalesceSec`）、每帧上限或并发抑制误压导致首声延后；出场三声、退场一声都应在动画起始帧真正发出。
4. **修复手段**（按根因择一或组合）：必要时把该 clip 导入改为预载（`preloadAudioData=1`）或在进场时强制解码并常驻缓存；确保出场、退场两次播放都命中已解码 clip，不触发运行时异步解码。

## 不许顺手扩展
- 不改翻牌动画的 `stagger`/`dur`/缓动/卡片布局；不改出场/退场音效音量（当前 0.85f）、pitch；不换音效素材。
- 不改其它音效常量与播放点、BGM、主音量/ SFX 音量档位；不改上一轮做的同 clip 并发叠加抑制逻辑；不改 prefab、其它脚本、`ProjectSettings`、`Packages`。
- 不保存场景、不进 Play 截图、不提交 git。

## 验收标准
- 编译 0 error CS、0 新增 warning CS（存量基线 warning 维持原状，不得新增）。
- 进三选一：出场三声与翻入同帧、退场一声与翻回同帧，无半拍滞后；反复进出/打断不漏播、不多播。
- 完成后在 `Docs/工程工作记录.md`（`SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md`）追加一条记录：日期 2026-12-08、主题、根因、涉及文件、修复要点、验证状态。
