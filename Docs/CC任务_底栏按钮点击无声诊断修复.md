# CC 任务：底栏点击音换新水滴样音 + 消除延迟 + 提升音量

## 现象与结论
主玩法底栏三按钮（水滴→商城、潮涌井→潮涌面板、设置→设置面板）点击时有放大回弹，但点击反馈音**极小、且有延迟感**（不是完全无声）。已核对：单例创建、素材文件、2D voice 源、音量口径链路均在；问题集中在 ①点击音素材本身偏轻；②短 SFX 未预热/预加载，WebGL 首次点击触发异步解码产生延迟。

## 样音来源（用户给定成品）
- 新样音：`I:\NewWork2026\SleepBug\音效样音_20261207_深海点击\02_水滴落下.wav`（44100Hz / 16bit，成品 wav）。
- 同目录另有 01/03/04/05/06 其它样音，**本轮不用**，不要接入。

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 现状接线（已核对）
- `Assets/Scripts/View/DepthHUD.cs` `OnHudTap()`：`SleepBugAudio.I?.Tap();` 三按钮都经此路径。
- `Assets/Scripts/Core/SleepBugAudio.cs`：
  - `Tap(vol=0.35f)` → `OneShot(_ui ?? _drop, …)`，`_ui` 来自 `SleepBugAssets.SfxUi = "Audio/Sfx/sb_ui_tap"`。
  - `Ui()` / `Click()` / `PlayDrop()` → `_drop`（`sb_water_drop`），供图鉴行、面板按钮、点击光圈等其它 UI 使用。
  - `_ui`、`_drop` 在 `Init()` 用 `Load()` 加载；未进 `LoadSfxCached` 预热清单；对应 wav 的 `.meta` `preloadAudioData: 0`。

## 要做的改动

### 1. 替换点击音素材
- 把 `02_水滴落下.wav` 二进制覆盖到 `Assets/Resources/Audio/Sfx/sb_ui_tap.wav`（底栏 Tap 主反馈）。
- **保留原 `.meta` 不动**（guid `c787c915e2cbe8a448e7bd9510805199` 不断链）；只更新 wav 本体，不改名、不改 guid。
- 接入设置与现有 `sb_ui_tap` 完全对齐：44100Hz、16bit；在 Unity 内读新 clip 的真实时长/幅值，确认非全静音、时长不为 0。
- `sb_water_drop.wav`（_drop，其它 UI 音）本轮**不换素材**；若实测它同样偏轻/偏迟，只做预热与必要音量调整，素材保持原样并在记录里注明。

### 2. 消除首次点击延迟（预热 + 预加载）
- `sb_ui_tap.wav.meta`（及保留下来的 `_drop` 素材 meta）：`preloadAudioData` 由 `0` 改为 `1`，让短 SFX 启动即解码，点击时零解码延迟；`forceToMono`、`3D`、采样率等其余导入字段与现有 SFX 保持一致。
- `Init()` 中 `_ui`、`_drop` 加载后纳入预热：走 `EnsureClipDecoded(clip)` 并把这两个 clip 记入 `_sfxCache`（与反应音/潮涌音同款预热口径），避免第一次触发才异步解码。

### 3. 提升点击音量到清晰可闻
- 按新 clip 实测幅值，把 UI 点击音响度提到清晰但不爆音：`Tap()` 与 `Ui()/Click()` 的点击音量适度上调（当前 Tap 0.35、Ui/Click 0.30；建议 Tap ≈0.50、Ui/Click ≈0.45 量级，最终以实听不刺耳为准）。
- 音量叠加口径不变：`vol × _sfxVol × _master`；不要绕过 SFX 总线、不要改全局 `_master`/`_sfxVol` 默认值与用户存档。

## 允许修改的文件（除此之外不动）
- `Assets/Resources/Audio/Sfx/sb_ui_tap.wav`（覆盖本体）+ 其 `.meta`（仅 preloadAudioData 等导入字段）
- `Assets/Scripts/Core/SleepBugAudio.cs`（预热清单、点击音量；如 `_drop` 需同步预热可一并）
- 必要时 `Assets/Scripts/View/DepthHUD.cs`（仅当接线确需调整）
- `Docs/工程工作记录.md`（追加记录）

## 保持不动
- BGM、水母反应音、垃圾叮、潮涌弹球/技能/结算等其它音效的素材与音量；玩法、相机、存档、设置滑杆默认值、字体、界面布局。
- 不改其它 5 个样音、不新增音频文件、不重构音频框架。

## 验收标准
- 编译 0 error（CS），0 新增 warning（存量豁免：`TideWellPreview.cs` CS0162 ×1、CS0414 ×3）。
- 运行时：底栏三按钮点击即响、无首次延迟；点击音清晰可闻不爆音；`_ui`/`_drop` clip 非 null、loadState 已解码；其它既有音效表现不回退。
- 工作记录写清：替换的素材路径、预热/预加载改动点、调整前后音量值、新 clip 时长幅值实测、验证状态。
- 不保存场景、不提交 git；实机听感由用户验收。
