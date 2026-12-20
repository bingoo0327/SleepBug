# CC 任务：三档蓄力素材音效接入引擎（代码正弦 → 素材 WAV）

## 一、背景与目标

长按蓄力三档（1s / 2s / 3s）达档提示音，原先由 `SleepBugAudio.PlayChargeTierBeep` 用代码生成短正弦嘟音并缓存。
三档样音已定稿，素材 WAV 已放入工程，本次把音频播放源从「代码生成正弦」切换为「加载素材 WAV」。

素材文件（已就位，不要改动、不要重命名、不要删除）：

| 档位 | 素材路径（Resources 相对） | 频率 | 时长 | 文件内峰值 |
|---|---|---|---|---|
| 第1档 | `Audio/Sfx/sb_charge_tier1.wav` | 392Hz | 0.16s | 0.42 |
| 第2档 | `Audio/Sfx/sb_charge_tier2.wav` | 494Hz | 0.18s | 0.50 |
| 第3档 | `Audio/Sfx/sb_charge_tier3.wav` | 587Hz | 0.20s | 0.59 |

素材采样率 44100Hz、单声道 16bit，与现有 Sfx 目录一致。

## 二、目标目录

Unity 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 三、允许修改的文件（仅限这两个）

1. `Assets/Scripts/Core/SleepBugAssets.cs`
2. `Assets/Scripts/Core/SleepBugAudio.cs`

### 1. SleepBugAssets.cs
在 Sfx 常量区（`SfxCharge` / `SfxUp` 附近）新增三条路径常量：

```csharp
/// <summary>三档蓄力达档提示音（第1档，392Hz）。</summary>
public const string SfxChargeTier1 = "Audio/Sfx/sb_charge_tier1";
/// <summary>三档蓄力达档提示音（第2档，494Hz）。</summary>
public const string SfxChargeTier2 = "Audio/Sfx/sb_charge_tier2";
/// <summary>三档蓄力达档提示音（第3档，587Hz）。</summary>
public const string SfxChargeTier3 = "Audio/Sfx/sb_charge_tier3";
```

### 2. SleepBugAudio.cs
改造 `PlayChargeTierBeep(int tier)`：

- **改为素材加载**：按 tier 1/2/3 用现有 `LoadSfxCached(...)` 取对应 clip（走现有缓存 + 解码路径，不要另起 Resources 直读），取到后 `OneShot(clip, 1f, 1f)` 播放。素材峰值已在文件内校准，OneShot 增益传 `1f` 直出，不要再叠固定 0.40 衰减；音量仍由 OneShot 内部乘 `_sfxVol * _master`。
- **删除代码生成正弦逻辑**：移除 `_chargeTierBeepClips` 数组字段，以及 `ChargeTierBeepSecs / ChargeTierBeepRate / ChargeTierBeepAttack / ChargeTierBeepRelease / ChargeTierBeepAmp / ChargeTierBeepVolume` 等仅服务于代码生成的常量；移除 `AudioClip.Create` 与 `SetData` 那段生成分支。
- **静默口径保持**：`_sfx == null`、静音、tier 非法（非 1/2/3）、素材缺失时静默返回；素材缺失不要回退到旧正弦，也不要每条刷 `LogWarning`（可只在首次缺失时记一次，或直接静默）。
- 播放沿用现有分轨 `OneShot`，不要改 `OneShot`/并发抑制/分轨轮询等公共逻辑。

## 四、验收标准

1. 编译 **0 error**；既有 CS0649 等既有 warning 数量与内容保持不变（不新增 warning）。
2. tier 1/2/3 分别对应播放 `sb_charge_tier1/2/3.wav`，调用点 `JellyViewController` 里 `SleepBugAudio.I?.PlayChargeTierBeep(_chargeTierBeeped)` 不变。
3. 素材经 `LoadSfxCached` 缓存复用，首次命中前已 `EnsureClipDecoded`。
4. 静音、缺轨、非法 tier 静默返回，控制台无 error、无刷屏 warning。
5. 改完在工程 `Docs/工程工作记录.md` 追加一条工作记录（方括号关键词：三档蓄力、素材音效、sb_charge_tier、代码正弦移除）。

## 五、禁止项（不许顺手扩展）

- **不改** `JellyViewController.cs`：档位时长（ChargeTier1/2/3Sec）、倍率（ChargeTier0/1/2/3Mul）、`_chargeTierBeeped` 计数、Hz 常量、判定与调用点一律不动。`ChargeTier1/2/3Hz` 常量保留在玩法脚本里，不删（音频层不再引用即可）。
- 不重构、不改名、不删除任何现有 `sfx_*` / `sb_*` 回退素材与其他音效。
- 不新增其他音效、不改 BGM/UI/反应音等其他音频链路。
- 不进 Play 模式截图、不做画面验收；不改动工程 `Builds/` 产物目录。
- 除上述两个脚本文件外，不修改任何其他文件。
