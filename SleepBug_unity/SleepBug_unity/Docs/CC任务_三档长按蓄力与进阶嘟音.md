# CC 任务：长按改三档蓄力（1s/2s/3s）+ 上行进阶嘟音

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
当前长按只有两档：短按 1 倍、蓄满 3 倍（`_holdCharged` / `LongRiseMul=3f`）。用户要求改成**三档进阶长按**：按住满 1s / 2s / 3s 各进一档，三档上浮高度递增；每达成一档播一声「嘟」，三声音调逐级升高；并补上这套进阶音效。

> 数值为默认口径，全部提成常量便于真机后调；不要把倍率/时长写死在判定里。

## 档位表（默认，可调常量）

| 档位 | 按住时长（从按下起算） | 上浮倍率 | 嘟音频率（上行三音） |
|---|---|---|---|
| 0 短按 | < 1s 松手 | 1× | 无 |
| 1 | ≥ 1s | 2× | 523.25 Hz（C5） |
| 2 | ≥ 2s | 3× | 659.25 Hz（E5） |
| 3 | ≥ 3s | 4× | 783.99 Hz（G5） |

- 超过 3s 保持第 3 档，不再升档。
- 倍率同时作用于视觉上浮距离（`RiseMeters × 倍率`）与深度入账（`ShortTapMeters × 倍率`），与现有 `_riseMul` 口径一致。
- 短按（不足 1s 松手）仍走 1 倍，不响嘟音。

## 现状代码位置（已核对，勿臆测别处）
- `Assets\Scripts\View\JellyViewController.cs`
  - 二档判定：`_holdCharged`、`_chargeFreezeAt`、`HoldGrace=0.2f`、`LongRiseMul=3f`；`TickHold()` 海雪与蓄满判定；`ReleaseHold()` 按 `_holdCharged` 取 `_riseMul = charged ? 3f : 1f`；`BeginRise()` 用 `_riseMul` 算 `_riseTo` 与 `_longRise`。
  - 按压计时：`_pressAt = Time.time`（`ArmIdlePress`）；挂起段 `_pressAt=-1f`。
  - 上一轮已落地：非 Idle 挂起接续（`_holdSuspended` 等）、Up 态短按重播/长按挂起分流（`_upReplayPress`），**本轮不要改动这套链路**。
- `Assets\Scripts\Core\SleepBugAudio.cs`
  - 分轨 OneShot：`OneShot(clip, vol, pitch, priority)`；`PlaySfx(name, vol, pitch)`；代码生成正弦音先例 `PlayDiagnosticBeep()`（`AudioClip.Create` + `SetData` + 短包络）。
  - 现有 `PlayCharge/PlayUp` 是动画同步轨，与本次进阶嘟音（一次性提示音）区分开。

## 改动要求

### 1. JellyViewController：二档重构为三档等级
- 用档位等级（0/1/2/3）替换现有 `_holdCharged` 二态；新增档位常量（时长阈值、倍率表、频率表）写在类顶部。
- 计时起点：`_pressAt`（按下时刻）；**只在 Idle 按压进入 Charge 的正常蓄力流程累计档位**；挂起段、Up 重播段不计档（沿用现有 `_pressAt=-1f` 处理）。
- `TickHold()` 每帧按 `Time.time - _pressAt` 判定当前应达档位；跨阈值升档时：
  - 记录新档位；
  - 每档嘟音**只响一次**（记录已触发到的最高档，避免同档重复播）；
  - 调用 `SleepBugAudio.I?.PlayChargeTierBeep(tier)`。
- `ReleaseHold()` 按最终档位从倍率表取 `_riseMul`；短按 1 倍；返回 `ShortTapMeters × _riseMul`。
- `_longRise = _riseMul > 1.5` 的长上浮镜头/气泡尾迹判定保留。
- 海雪触发、压缩下沉/歪头形变沿用现有逻辑，不强制随档位重做形变。
- 重置路径一律清档位与已响档记录：`Spawn`/`PlayAmbientIdle`/`BindAnimator`/`RespawnEquipped`/`CancelPress`/`OnDestroy`/`ReleaseHold`/挂起清理（`ClearSuspendedState`/`ClearSuspendedPress`）。

### 2. SleepBugAudio：新增三档上行嘟音（代码生成，不新增素材）
- 新增 `public void PlayChargeTierBeep(int tier)`：tier 取 1/2/3，对应频率表三音；参照 `PlayDiagnosticBeep` 用 `AudioClip.Create` 生成短正弦（建议时长 ~0.12s，起音/收尾短包络防爆音），走现有 `OneShot` 分轨播放；音量适中（参照现有提示音 0.36–0.42 量级）。
- 静音、缺轨、tier 非法时静默返回，不刷 warning、不报错。
- **不新增任何音频素材文件**；不改动现有 BGM/Charge/Up/反应音等其他音效。

### 3. 不改范围
- 不动上一轮挂起接续、Up 重播分流逻辑；不动 InputHandler、DriftSystem、榜单、云函数、存档结构、UI 布局与动画 clip/控制器。

## 允许改的文件
- `Assets\Scripts\View\JellyViewController.cs`
- `Assets\Scripts\Core\SleepBugAudio.cs`

如发现必须动的第三处，先在工作记录写明原因，不要顺手改。

## 验收标准（缺一项不算完成）
1. Unity 编译 0 个 `error CS`；不引入新的编译警告（既有无关 warning 不增不减）。
2. 行为符合档位表：<1s 短按 1 倍；满 1/2/3s 各升一档并播一声上行嘟音，同档不重复响；超 3s 封顶第 3 档；倍率同步到视觉高度与深度入账。
3. 工作记录写入工程 `Docs\工程工作记录.md`：逐条写清「改了什么、在哪个路径、能否回滚」，并列出档位时长/倍率/频率常量当前取值，便于后调。
4. 不进 Play 截图、不做 UI 实机验收（由用户真机验）。

## 禁止项
- 不重构无关代码、不改名公共接口、不挪动文件。
- 不新增音频素材、不改动画状态机、不动 UI。
- 不换模型；默认 deepseek-flash。
