# CC 任务：三选一出场音零延迟 + 选中后退场反向翻牌动画与音效

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许修改的文件（仅此两个）
- `Assets/Scripts/View/TideWellPreview.cs`
- `Assets/Scripts/Core/SleepBugAudio.cs`

## 背景现状（已核实）
- 三选一入场协程 `CoPickCardsFlipIn()`（`TideWellPreview.cs:1998-2042`）：三卡左→中→右，`stagger=0.12f`、`dur=0.28f` ease-out，每卡起始点播一次 `SfxPickOpen`（`sfxVol=0.85f`）。
- 选中流程 `OnPickSkill()`（`TideWellPreview.cs:2060-2067`）：先 `EnsureAudio()?.Ui()` 点按音 → `_pendingSkill = skill` → `HidePickPanel()`（停入场协程、`ResetPickCards(false)`、隐藏 root）→ `BeginPlaceMode()`。当前选中后是硬切隐藏，**没有退场动画与退场音**。
- 音频预热：`SleepBugAudio.WarmTideSfx()`（`SleepBugAudio.cs:162-172`）在进潮涌井时经 `LoadSfxCached` 同步 `EnsureClipDecoded` 解码缓存；当前清单**不含** `sb_pick_open`，首次触发才异步解码，是出场音滞后的主要原因。`LoadSfxCached` 命中缓存后直接返回已解码 clip。

## 改动要求

### 1. 消除出场音起播延迟（音画同帧）
- 在 `WarmTideSfx()` 预热清单中加入 `sb_pick_open`（裸文件名，与清单内其它项写法一致），进场即同步解码缓存。
- 核对 `CoPickCardsFlipIn()` 第一声与第一张卡翻牌首帧同帧播出，不得滞后于动画；沿用工程既有预热/同步解码做法，不新增音频机制。

### 2. 选中后反向翻牌退场动画 + 音效
- 新增退场协程（如 `CoPickCardsFlipOut()`）：三张卡从展开态（Y 轴 0° / scale 1）依次翻回入场初始侧面态（Y 轴 90° / scale 0.85），顺序左→中→右，错峰与入场一致（`stagger=0.12f`、`dur=0.28f`，ease-out；若观感需要可把退场 `dur` 略短，保持同一缓动风格）。
- 退场起始播**一次** `SfxPickOpen`（`vol=0.85f`、pitch 1），整场退场只这一声，不按卡重复。
- 调整 `OnPickSkill()` 时序：记录 `_pendingSkill` 后先启动退场协程；**退场动画播完后**再执行 `HidePickPanel()` 与 `BeginPlaceMode()`，不要选中瞬间硬切。退场期间 `_picking` 保持，面板保持显示直到翻回结束。
- 中断保护：`HidePickPanel()` 必须能停掉退场协程并清空引用；面板被退出确认/结算等打断时，退场协程不得残留、不得重复触发 `BeginPlaceMode`；协程异常或被中断时也要保证能正常进入摆放态，不卡死。
- 保留 `OnPickSkill()` 原有的 `Ui()` 点按反馈音；退场翻回音由 `SfxPickOpen` 承担，不走通用关闭音。

## 不许顺手扩展
- 不改入场协程的错峰/时长/缓动与卡片布局、位置、尺寸、文案、图标、描述刷新逻辑；不改 `sb_pick_open.mp3` 素材与 `.meta`。
- 不改其它音效常量、音量、pitch、BGM；不改 `TideWellPreview.cs` 之外的玩法逻辑、prefab、其它脚本、`ProjectSettings`、`Packages`。
- 不保存场景、不进 Play 截图、不提交 git。

## 验收标准
- 编译 0 error CS、0 新增 warning CS（存量基线 warning 维持原状，不得新增）。
- 进场三选一：出场音与翻牌动画同帧、无滞后；选中后先看到三卡依次翻回侧面、听到一次退场音，动画结束后面板收起并进入摆放态；反复进出/打断不漏播、不多播、不卡死。
- 完成后在 `Docs/工程工作记录.md`（`SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md`）追加一条记录：日期 2026-12-08、主题、涉及文件、要点、验证状态。
