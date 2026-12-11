# CC 任务：三选一技能弹窗独立出场音 + 三张卡片依次翻牌入场

## 背景与口径
潮涌井三选一技能弹窗（`TidePickHud`，卡片 `Pick_Split` / `Pick_Explosion` / `Pick_Drop`）目前打开时走通用 `Ui()` 弹窗音，三张卡片同时出现。本轮：
1. 给三选一弹窗配一份**独立专属出场音**（新建素材条目，不复用通用 UI 音），打开时播一次；
2. 三张卡片加**绕 Y 轴翻牌入场**，依次错开，不要同时弹出。

- 工程根（CC 的 `-Cwd`）：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 源素材（只读复制，**不要移动/删除/改写源文件**）：
  `I:\NewWork2026\我是摆摊王小游戏\KingOfSales\assets\art_asm\audio\sfx\sfx_fly.mp3`
- 目标目录：`Assets/Resources/Audio/Sfx/`

## 一、素材落地（独立条目 sb_pick_open）
1. 复制源 mp3 到 `Assets/Resources/Audio/Sfx/sb_pick_open.mp3`（stem 用本项目规范名 `sb_pick_open`，不保留源项目 `sfx_fly` 命名）。
2. 新建 `sb_pick_open.mp3.meta`（AudioImporter），导入设置对齐目录内反馈音先例（`sb_hit_soft.wav` / `sb_peg_bubble.mp3`）：
   - `loadType: 0`（DecompressOnLoad）、`compressionFormat: 1`（Vorbis）、`preloadAudioData: 0`
   - `sampleRateSetting: 0`、`sampleRateOverride: 44100`、`forceToMono: 0`、`normalize: 1`、`loadInBackground: 0`、`3D: 1`
   - `conversionMode: 0`、`quality: 1`、`platformSettingOverrides: {}`、`ambisonic: 0`、`externalObjects: {}`
   - 全新 32 位 hex guid；`serializedVersion: 7`、`defaultSettings.serializedVersion: 2`、`fileFormatVersion: 2`。
3. **不要改动**现有 `sb_ui_tap.mp3`（通用 UI 点击音，与本素材同源但条目独立，以后可分别替换）。

## 二、代码改动（精确文件清单）

### 1. `Assets/Scripts/Core/SleepBugAssets.cs`
- 在音效常量段新增：
  `public const string SfxPickOpen = "Audio/Sfx/sb_pick_open";`
  注释：三选一技能弹窗出场音（独立于通用 UI 音）。

### 2. `Assets/Scripts/View/TideWellPreview.cs`
- **出场音**：`ShowPickPanel()`（约 1953 行）当前 `_pickRoot.SetActive(true);` 后是 `EnsureAudio()?.Ui();`。把这处通用出场音替换为：
  `EnsureAudio()?.PlaySfx(SleepBugAssets.SfxPickOpen, 0.5f);`
  只播一次，不再走 `Ui()`。
- **翻牌依次入场**：
  - 三张卡片 transform 取自 `_pickHud.splitButton.transform` / `_pickHud.explosionButton.transform` / `_pickHud.dropButton.transform`（按钮挂在卡片根节点上）。prefab 烘焙与 `BuildCode` 两条路径都要生效。
  - 打开协程（参考现有 `_flipCo` / `CoFlipSettleScore` 协程模式，**不要改 `PosTween` 结构**）：顺序 左(Split) → 中(Explosion) → 右(Drop)，每张起始错开 **0.12s**；单张翻牌时长 **0.28s**，ease-out。
  - 每张初始态：绕 Y 轴旋转 **90°**（侧面对镜头）+ 缩放 **0.85**；补间到 Y 轴 **0°** + 缩放 **1**；结束归一 `localRotation = Quaternion.identity`、`localScale = Vector3.one`，不留残留角度/缩放。
  - 再次打开弹窗前，先把三张卡片重置到初始翻牌态（避免上一局残留角度/缩放）；协程重复进入要能干净重启（先停旧协程再启新的，参考 `_flipCo` 停启写法）。
  - 动画期间不强制锁按钮点击，保持现状可点即可。
- **保留不动**：
  - `OnPickSkill()` 选中时的 `EnsureAudio()?.Ui();`（按钮点击反馈，保留通用音）；
  - `BeginPlaceMode()` 的 `Ui()`；`HidePickPanel()` 直接隐藏，不做翻出动画；
  - 三选一卡片布局/位置/尺寸/文案/图标/描述刷新逻辑全部不动。

### 3. `Assets/Scripts/View/TidePickHudView.cs`
- 如取卡片 transform 需要补充暴露字段可加；优先复用现有 `splitButton/explosionButton/dropButton` 的 transform，不新增冗余引用。卡片节点名 `Pick_Split` / `Pick_Explosion` / `Pick_Drop` 不变。

## 三、明确不要动
- 通用 `Ui()` / `Tap()` 方法与 `sb_ui_tap` 素材；其它音效（撞柱 SfxPeg、爆炸 SfxBurst、合成 SfxMerge、得分 SfxScore、水滴 SfxDrop 等）；BGM、音量参数、玩法数值。
- 结算面板、退出确认面板的音效与动画；其它脚本、`.meta` 之外资产、`ProjectSettings`、`Packages`。
- 不保存场景、不进 Play 截图、不提交 git。

## 四、验收标准（缺一项不算完成）
1. 编译 0 error CS；不新增 warning CS（存量豁免：`TideWellPreview.cs` CS0162、CS0414×3 维持原状）。
2. 三选一打开：播一次 `sb_pick_open`，三张卡片按 左→中→右 依次翻牌入场、错开 0.12s，不同时出现；打开不再播通用 `Ui()` 出场音。
3. 翻牌结束三卡片角度/缩放归一干净；重复开关弹窗无残留、无协程叠加。
4. 选中技能的点击反馈仍是通用 `Ui()`；卡片外观与文案不变。
5. 在工程工作记录 `Docs/工程工作记录.md`（UTF-8 BOM、CRLF，追加文末，勿碰 `深海弹珠工作记录.md`）追加一条：
   - 标题：`## 2026-12-08 三选一弹窗独立出场音与卡片翻牌依次入场`
   - 分段列：文件（新素材 mp3+meta；改动脚本）、改动（独立出场音常量/播放点、翻牌协程参数：错开0.12s、单张0.28s、Y轴90°→0°、缩放0.85→1）、保留项（选中点击 Ui()、其它音效/布局未动）、验证状态（编译 0 error、0 新增 warning；翻牌节奏与听感待实机验收）。
