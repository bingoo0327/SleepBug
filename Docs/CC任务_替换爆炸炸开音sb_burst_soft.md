# CC 任务：替换潮涌井爆炸球炸开音 sb_burst_soft 素材

## 背景与口径
用另一个项目发来的短音效，替换 SleepBug 潮涌井玩法里**炸弹/爆炸球炸开的专属爆炸音**。代码按 **Resources 无扩展名 stem** 加载（`Audio/Sfx/sb_burst_soft`），素材换格式后代码路径无需改动。

- 工程根（CC 的 `-Cwd`）：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 源素材（只读复制，**不要移动/删除/改写源文件**）：
  `I:\NewWork2026\我是摆摊王小游戏\KingOfSales\assets\art_asm\audio\sfx\sfx_match.mp3`
- 目标目录：`Assets/Resources/Audio/Sfx/`

## 音效定位（已核实，勿改错素材）
- 爆炸专属音 = 常量 `SleepBugAssets.SfxBurst = "Audio/Sfx/sb_burst_soft"`。
- 播放点（两处共用同一素材，替换后一并生效）：
  - `TideWellPreview.cs` 约 4327 行：炸弹柱被触发、`ExplodePegsInRadius` 炸开时播放（主爆炸音，优先级 1）。
  - `TideWellPreview.cs` 约 4216 行：三垃圾合成炸弹飞抵挂点落点音（`skill == Explosion ? SfxBurst : SfxHit`）。
- 不要碰其它素材：`SfxHit`（分裂/琥珀落点音）、`SfxPeg`（撞柱音）、`SfxMerge`（垃圾合成）、`SfxScore`/`SfxComplete`/`SfxDrop` 等。

## 落地步骤
1. 把源 mp3 复制到 `Assets/Resources/Audio/Sfx/sb_burst_soft.mp3`（stem 沿用本项目规范名 `sb_burst_soft`，不保留源项目的 `sfx_match` 命名）。
2. 删除旧的 `Assets/Resources/Audio/Sfx/sb_burst_soft.wav` 与其 `sb_burst_soft.wav.meta`。
   - 已核实：旧 meta guid `7d68ac44a3858e044a4ef294afa5e800` 仅被自身 meta 引用，无 prefab/场景/脚本序列化依赖，可安全删除。
3. 为新 `sb_burst_soft.mp3` 写 `.meta`（AudioImporter），导入设置**对齐目录内同类反馈音先例**（`sb_hit_soft.wav` / 旧 `sb_burst_soft.wav`）：
   - `loadType: 0`（DecompressOnLoad）
   - `compressionFormat: 1`（Vorbis，反馈音口径；不要改成 PCM）
   - `preloadAudioData: 0`
   - `sampleRateSetting: 0`（保留源采样率）、`sampleRateOverride: 44100`
   - `forceToMono: 0`、`normalize: 1`、`loadInBackground: 0`、`3D: 1`
   - `conversionMode: 0`、`quality: 1`、`platformSettingOverrides: {}`、`ambisonic: 0`、`externalObjects: {}`
   - 生成全新 32 位 hex guid（不复用旧 wav guid）；`serializedVersion: 7`、`defaultSettings.serializedVersion: 2`、`fileFormatVersion: 2`。

## 代码与引用（本轮不改）
- `SleepBugAssets.SfxBurst` 常量保持不变（无扩展名，Resources 自动匹配 mp3）。
- `SleepBugAudio.cs` 的 `PlaySfx` 音量/音高/优先级/回退逻辑均不动；`TideWellPreview` 两个播放点不动。
- 不新增/不改脚本、`.meta` 之外的资产；不动其它音效、BGM、音量参数、玩法数值。

## 前置静音与时长（历史踩坑项）
- 本机无 ffmpeg / ffprobe / Python 音频解码库，**不要**尝试波形裁剪或转码 wav。
- 导入后在 Unity 内读取新 clip 的 `length`：若明显偏长或疑似头尾静音，在工作记录里标注时长与判断；起播延迟/听感由用户实机验收。

## 验收标准（缺一项不算完成）
1. 编译 0 error CS；不新增 warning CS（存量豁免：`TideWellPreview.cs` CS0162、CS0414×3 维持原状）。
2. 目录内该 stem 只存在 `sb_burst_soft.mp3` + 其 `.meta`，旧 `sb_burst_soft.wav`/`.meta` 已移除；meta 导入设置与上面步骤 3 一致。
3. 代码无改动；两处爆炸相关播放点仍按 `Audio/Sfx/sb_burst_soft` 命中新素材。
4. 不进 Play 截图、不保存场景、不提交 git。
5. 在工程工作记录 `Docs/工程工作记录.md`（UTF-8 BOM、CRLF，追加文末，勿碰 `深海弹珠工作记录.md`）追加一条：
   - 标题：`## 2026-12-08 替换爆炸球炸开音 sb_burst_soft`
   - 分段列：文件（新 mp3 + meta；删除旧 wav/meta；代码未改）、改动（来源、命名、导入设置口径、覆盖两处播放点）、保留项（其它反馈音/合成音/得分音未动）、验证状态（编译 0 error、0 新增 warning；时长/听感待实机验收）。
