长按收尾再顺一版：镜头停顿改成弹性滑停、上升末段去掉硬减速、水母落点加一点回弹。只改 Assets\Scripts\View\JellyViewController.cs。

一、镜头（FollowCamera）
1. 现状：`smooth = _longRise ? camSmoothLong : camSmoothNormal;`，长按一结束立刻切回 0.30，收得太紧。
2. 改成：`bool soft = _longRise || _camLeadScale > 0.01f;`；`float smooth = soft ? camSmoothLong : camSmoothNormal;`；`float maxSpeed = soft ? camFollowMaxSpeed * 1.5f : camFollowMaxSpeed;`
3. `camLeadFade` 由 0.50 改为 **0.80**（预判量衰减更慢，滑停更长）。
4. 其余（吸附、_camVy、lead 上限、look 的 X/Z）不动。

二、上升曲线（Update 里 Phase.Up 段，约 885–898 行）
1. 现状：0.8s 匀速后「线性减速」到 2s，加速度在 0.8s 与 2s 两处突变，收尾会有一下硬拐。
2. 改成余弦减速（起止加速度都为 0，无 jerk），总位移与 2s 时长不变：
   - 前 0.8s 匀速：`dist = t`（归一化速度 1）
   - 0.8s–2.0s：`tDecel = t - 0.8; dist = 0.8 + 0.5 * (tDecel + (1.2 / Mathf.PI) * Mathf.Sin(Mathf.PI * tDecel / 1.2));`
   - `area = 1.4` 不变（0.8 + 0.6）
   - `ease = dist / 1.4`，再 `Mathf.Clamp01`
3. 保留 `_riseT`、`RiseDuration`、yaw 旋转、长按气泡、FinishRise 的等待条件（`u >= 1 && IsAnimIdleSettled`）。

三、水母落点回弹（不要瞬间静止）
1. 新增字段：`public float settleAmp = 0.12f;`（回弹幅度，米）、`public float settleDuration = 0.6f;`、`public float settleFreq = 1.2f;`、`float _settleT; bool _settling;`
2. `FinishRise()` 末尾：`_settling = true; _settleT = 0f;`
3. 位移计算：新增 `float SettleOffset()`：
   - 若 `!_settling` 返回 0
   - `_settleT` 由调用处推进；`float k = 1f - Mathf.Clamp01(_settleT / Mathf.Max(0.05f, settleDuration));`
   - 返回 `settleAmp * Mathf.Sin(2f * Mathf.PI * settleFreq * _settleT) * k * k`（衰减正弦，起止都为 0，不会跳变）
   - `_settleT > settleDuration` 时 `_settling = false`
4. Idle 分支位移改成：`_instance.transform.position = _basePos + breathe + Vector3.up * SettleOffset();`（在 Up 分支里在 `_settleT` 上累加 Time.deltaTime，让回弹在切回 Idle 的第一帧就开始计时）。
5. 回弹只影响水母自身位移，不写进 `_basePos`、不影响深度/相机目标（相机仍按 `_basePos` 跟随，所以看到的是水母在画面里轻轻弹一下）。

四、不动
- 深度、水滴、气泡、音效、动画机状态机、`IsAnimIdleSettled` 判定、吸附阈值 20m。

五、收尾
1. 编译 0 error，不进 Play、不截图。
2. 更新 Docs\工程工作记录.md 的 2026-12-02「摄像机短按/长按跟随手感」条目：长按平滑衰减期继续用 0.50s、camLeadFade 0.80、上升末段改余弦减速、FinishRise 后加 0.6s 衰减正弦回弹（0.12m / 1.2Hz）；不新增条目。
3. 回报：改动字段与行号、余弦曲线公式、回弹实现、编译结果。
