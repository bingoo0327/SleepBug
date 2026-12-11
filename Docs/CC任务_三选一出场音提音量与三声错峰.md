# CC 任务：三选一出场音提音量 + 三声对齐翻牌错峰

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许修改的文件（仅此一个）
- `Assets/Scripts/View/TideWellPreview.cs`

## 背景现状（已核实）
- 三选一弹窗 `ShowPickPanel()`（约 1955–1973 行）：在 `_pickRoot.SetActive(true)` 后直接执行一次 `EnsureAudio()?.PlaySfx(SleepBugAssets.SfxPickOpen, 0.5f);`，整场只播一声。
- 翻牌协程 `CoPickCardsFlipIn()`（约 1998–2031 行）：三张卡左→中→右，`stagger = 0.12f` 错峰、`dur = 0.28f` ease-out 翻牌入场；协程内部没有播音。
- 音频接口：`PlaySfx(string name, float vol = 0.6f, float pitch = 1f, int priority = 0)`，OneShot 多轨可重叠；同一 clip 在 `SfxCoalesceSec = 0.05f` 内合并，本次三声错峰 0.12s，不会被合并吞掉。

## 改动要求
1. **音量上调**：`SfxPickOpen` 播放音量由 `0.5f` 提到 `0.85f`，pitch 保持 `1f`。
2. **三声对齐翻牌起始点**：把出场音从 `ShowPickPanel()` 的一次性播放，改为在 `CoPickCardsFlipIn()` 内随三张卡片的翻牌起始点各播一次：第 i 张卡当 `elapsed` 越过 `i * stagger` 时播一次（时刻 0 / 0.12s / 0.24s），共三声，与翻牌起始严格对齐；第一声即原来弹窗开场那一声。
3. 删除 `ShowPickPanel()` 里原来那次独立的 `PlaySfx(SfxPickOpen, 0.5f)`，避免开场额外多出一声（变成四声）。
4. 协程被 `StopCoroutine` 后重新 `StartCoroutine` 时，三张卡各自的“已播音”标记必须重置，保证不漏播、不多播；`HidePickPanel()` 停协程后不残留播音状态。

## 不许顺手扩展
- 不改音频 clip 素材（`sb_pick_open.mp3` 及其 `.meta`）；不改 `stagger` / `dur` 翻牌参数与动画曲线；不改卡片布局、位置、尺寸、文案、图标与描述刷新逻辑。
- 不改其它任何音效（`SfxPeg` / `SfxBurst` / `SfxMerge` / `SfxScore` / `SfxDrop` / `SfxComplete` / `Ui` / `Tap` 等）与 BGM、音量参数；不改 UI prefab、其它脚本、`ProjectSettings`、`Packages`。
- 不保存场景、不进 Play 截图、不提交 git。

## 验收标准
- 编译 0 error CS、0 新增 warning CS（存量豁免：`TideWellPreview.cs` CS0162、CS0414×3 维持原状，不得新增）。
- 进三选一时能听到三声错峰、与三张卡翻入同步，音量明显大于原先；反复打开/关闭面板不漏播、不多播。
- 完成后在 `Docs/工程工作记录.md`（`SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md`）追加一条记录：日期 2026-12-08、主题、涉及文件、要点、验证状态。
