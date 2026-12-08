长按镜头手感微调：平滑 0.38s → 0.50s，并让长按结束时的停顿变成「平滑减速停住」，而不是瞬间收住。只改 Assets\Scripts\View\JellyViewController.cs。

一、参数
1. `camSmoothLong` 由 `0.38f` 改为 `0.50f`。
2. 新增 `public float camLeadFade = 0.50f;`（长按结束后预判量衰减时长，秒）。

二、新增私有状态
- `float _camLeadScale = 1f;`（预判强度 0–1）

三、改 FollowCamera()
1. 吸附分支里除现有重置外，补 `_camLeadScale = 1f;`。
2. 非吸附分支：
   - `_camVy` 仍在每帧由 rawY 差分平滑得到（保留现有 Lerp 0.2）。
   - 预判强度：`_camLeadScale = _longRise ? 1f : Mathf.MoveTowards(_camLeadScale, 0f, Time.deltaTime / Mathf.Max(0.05f, camLeadFade));`
   - `float lead = Mathf.Clamp(_camVy * camLeadLong, -camLeadMax, camLeadMax) * _camLeadScale;`（短按时 _camLeadScale 自然为 0，等价无预判）
   - smooth / maxSpeed 逻辑不变（长按 0.50s、60；短按 0.30s、40）。
3. 不改上升曲线（BeginRise/Update 里的 ease、RiseDuration）、不改 yBelow、不改 FOV/camDistance/screenY。

四、效果目标
- 长按过程更软、滞后更明显一点。
- 长按走完切回 Idle 时，预判量在 0.50s 内平滑衰减到 0，镜头是「减速滑停」而不是一下收住；不会出现镜头向下回坐的硬拐点。

五、收尾
1. 编译 0 error，不进 Play、不截图。
2. 更新 Docs\工程工作记录.md 的 2026-12-02「摄像机短按/长按跟随手感」条目：平滑时间改 0.50s，新增 `camLeadFade = 0.50s` 让预判量在长按结束后平滑衰减（停顿改为减速滑停）；不新增条目。
3. 回报：改动字段、预判衰减实现、编译结果。
