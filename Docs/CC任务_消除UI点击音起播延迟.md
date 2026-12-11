# CC任务：消除 UI 点击音每次起播延迟（短音效改 PCM + 复核预热链路）

## 日期
2026-12-08

## 背景
用户反馈：底栏按钮与界面/弹窗点击音**每次点击都有约半秒到 0.7s 的起播延迟**（非首次才延迟）。

主 Agent 已完成静态排查并排除以下原因，**不要重复怀疑**：
- 素材前置空白：实测 `sb_ui_tap.wav` 前置静音仅 0.010s、`sb_water_drop.wav` 0.000s，开头无空白。
- 代码人为延时：`Button.onClick` 回调第一行即 `Tap()`/`Ui()` → `OneShot` → `PlayOneShot`；全链路无 `Invoke`/协程等待/`PlayDelayed`/延迟帧；SFX 音源只建一次；同音 0.05s 合并只丢音不延迟。

剩余可落地方向：短音效在 WebGL/微信侧按压缩格式起播解码带来固定起播开销。本次把两颗常用点击音改为 PCM 常驻内存，并复核预热链路。

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许改动的精确文件
- `Assets/Resources/Audio/Sfx/sb_ui_tap.wav.meta`
- `Assets/Resources/Audio/Sfx/sb_water_drop.wav.meta`
- `Assets/Scripts/Core/SleepBugAudio.cs`（仅在确认有必要时补预热/起播相关小改，优先不动逻辑）
- `Docs/工程工作记录.md`（末尾追加一条记录）

## 改动内容

### 1. 两颗短点击音导入设置改 PCM（meta）
对上述两个 `.wav.meta` 的 `defaultSettings`：
- `compressionFormat: 1`（Vorbis）→ **`0`（PCM）**
- `loadType: 0`（DecompressOnLoad）保持
- `preloadAudioData: 1` 保持
- `loadInBackground: 0` 保持
- `sampleRateSetting: 0`、`sampleRateOverride: 44100`、`forceToMono: 0`、`normalize: 1`、`3D: 1` 等其它字段一律保持
- `quality` 字段对 PCM 不适用，保留原值即可，不要删字段

### 2. 复核预热链路（SleepBugAudio.cs）
- 确认 Init 中 `_ui`、`_drop` 都经过 `EnsureClipDecoded` 登记热缓存（现状已如此，核对即可）。
- 确认 `OneShot` 走 `PlayOneShot`、无混音器组延迟、无额外缓冲/延迟参数。
- 若发现点击用 clip 存在未预热或起播路径上的小阻碍，做最小必要修正；**不要**重构音频总线、不要改音量口径、不要改其它音效接口。

## 明确不要做
- 不替换/覆盖任何 wav 二进制素材（保留现挂 06_海沙轻点），不改 guid。
- 不改 BGM、环境音、角色反应音、撞柱音等其它音效的导入设置。
- 不改 `Tap()`/`Ui()`/`PlayDrop()`/`Click()` 等对外接口签名与音量。
- 不新增调试打点/日志提交进工程；不提交 git。

## 验收标准
1. 两颗 meta 的 `compressionFormat=0`，其余导入字段与现状一致。
2. 编译 0 error（CS），无新增 warning CS；存量豁免 warning（`TideWellPreview.cs` CS0162、CS0414×3）维持原状。
3. `Docs/工程工作记录.md` 末尾追加：日期 + 主题 + 涉及文件 + 要点（改 PCM、复核预热）+ 验证状态。
4. 不进 Play 截图、不保存场景；实机起播延迟由用户在微信工具/真机验收。
