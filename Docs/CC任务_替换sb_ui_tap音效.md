# CC 任务：替换 UI 点击音 sb_ui_tap 素材并规范命名

## 背景与口径
用另一个项目发来的短音效，替换 SleepBug 全局 UI 点击音 `sb_ui_tap`。代码按 **Resources 无扩展名 stem** 加载（`Audio/Sfx/sb_ui_tap`），所以素材换成 mp3 后代码路径无需改动。

- 工程根（CC 的 `-Cwd`）：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 源素材（只读复制，**不要移动/删除/改写源文件**）：
  `I:\NewWork2026\我是摆摊王小游戏\KingOfSales\assets\art_asm\audio\sfx\sfx_fly.mp3`
- 目标目录：`Assets/Resources/Audio/Sfx/`

## 落地步骤
1. 把源 mp3 复制到 `Assets/Resources/Audio/Sfx/sb_ui_tap.mp3`（stem 用本项目规范名 `sb_ui_tap`，不保留源项目的 `sfx_fly` 命名）。
2. 删除旧的 `Assets/Resources/Audio/Sfx/sb_ui_tap.wav` 与其 `sb_ui_tap.wav.meta`。
   - 已核实：旧 meta guid `c787c915e2cbe8a448e7bd9510805199` 仅被自身 meta 引用，无 prefab/场景/脚本序列化依赖，可安全删除。
3. 为新 `sb_ui_tap.mp3` 写 `.meta`（AudioImporter），导入设置**对齐目录内点击音先例 `sfx_click_01.mp3`**：
   - `loadType: 0`（DecompressOnLoad，启动即解码，保点击低延迟）
   - `compressionFormat: 0`（PCM）
   - `preloadAudioData: 1`
   - `sampleRateSetting: 0`（保留源采样率）、`sampleRateOverride: 44100`
   - `forceToMono: 1`、`normalize: 1`、`loadInBackground: 0`、`3D: 0`
   - `conversionMode: 0`、`quality: 1`、`platformSettingOverrides: {}`、`ambisonic: 0`、`externalObjects: {}`
   - 生成一个全新 32 位 hex guid（不复用旧 wav guid）；`serializedVersion: 7`、`defaultSettings.serializedVersion: 2`、`fileFormatVersion: 2`。

## 代码与引用（本轮不改）
- `SleepBugAssets.SfxUi = "Audio/Sfx/sb_ui_tap"` 常量保持不变（无扩展名，Resources 自动匹配 mp3）。
- `SleepBugAudio.cs` 加载链 `_ui = Load(SfxUi) ?? Load("Audio/Sfx/sfx_ui")`、热缓存 `EnsureClipDecoded` / `_sfxCache[SfxUi]`、Tap()/Ui() 音量与回退逻辑**均不动**；回退素材 `sfx_ui.mp3` 保留。
- 不新增/不改任何脚本、`.meta` 之外的资产；不动其它音效、BGM、音量参数。

## 前置静音与延迟（历史踩坑项）
- 本机无 ffmpeg / ffprobe / Python 音频解码库，**不要**尝试波形裁剪或转码 wav。
- 导入后在 Unity 内读取新 clip 的 `length`（时长）：若明显偏长（一般点击音应在 ~1s 内）或疑似头尾带静音，在工作记录里标注时长与判断；起播延迟/听感由用户实机验收。

## 验收标准（缺一项不算完成）
1. 编译 0 error CS；不新增 warning CS（存量豁免：`TideWellPreview.cs` CS0162、CS0414×3 维持原状）。
2. 目录内只存在 `sb_ui_tap.mp3` + 其 `.meta`，旧 `sb_ui_tap.wav`/`.meta` 已移除；meta 导入设置与上面步骤 3 一致。
3. 代码无改动；`SleepBugAudio` 仍能按 `Audio/Sfx/sb_ui_tap` 命中新素材，缺失时回退 `sfx_ui.mp3`。
4. 不进 Play 截图、不保存场景、不提交 git。
5. 在工程工作记录 `Docs/工程工作记录.md`（UTF-8 BOM、CRLF，追加文末，勿碰 `深海弹珠工作记录.md`）追加一条：
   - 标题：`## 2026-12-08 替换 UI 点击音 sb_ui_tap 素材`
   - 分段列：文件（新 mp3 + meta；删除旧 wav/meta；代码未改）、改动（来源、命名、导入设置口径）、保留项（回退链/其它音效未动）、验证状态（编译 0 error、0 新增 warning；时长/听感待实机验收）。
