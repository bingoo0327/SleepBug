给摄像机跟随做「短按 / 长按」两套手感，并把长距离上升做得更柔和。只改 Assets\Scripts\View\JellyViewController.cs。

背景：`_longRise = _riseMul > 1.5f`（长按 3 倍，距离 6m；短按 2m），两者都在 `RiseDuration` 内走完，长按速度约为短按 3 倍。目前只有一套跟随参数（0.30s / 40 / 20m），长按时会显得生硬且容易把角色顶到画面外。

一、新增字段（放在现有 camFollowSmooth 等附近）
- `public float camSmoothNormal = 0.30f;`  // 短按跟随平滑
- `public float camSmoothLong = 0.38f;`    // 长按跟随平滑（更软）
- `public float camLeadLong = 0.30f;`      // 长按时的预判提前量（秒），用于抵消滞后
- `public float camLeadMax = 2.5f;`        // 预判位移上限（米）
- 原有 `camFollowMaxSpeed`（40）保留给短按；长按用 `camFollowMaxSpeed * 1.5`（60）作上限，直接在调用处算，不新增字段。

二、新增私有状态
- `float _camVy;`          // 平滑后的目标竖直速度
- `float _camPrevRawY;`     // 上一帧的原始目标 y
- （已有的 _camLookY / _camYVel / _camInit 继续用）

三、改 FollowCamera()
1. 保留现有 rawY 取值与吸附判断（`!_camInit || |rawY - _camLookY| > camSnapDistance`）。吸附时：`_camLookY = rawY; _camYVel = 0; _camVy = 0; _camPrevRawY = rawY; _camInit = true;`，然后跳过预判直接走位置计算。
2. 非吸附时：
   - 算瞬时速度 `float vy = (rawY - _camPrevRawY) / Mathf.Max(1e-4f, Time.deltaTime);`
   - 平滑 `_camVy = Mathf.Lerp(_camVy, vy, 0.2f);`
   - 长按预判：`float lead = _longRise ? Mathf.Clamp(_camVy * camLeadLong, -camLeadMax, camLeadMax) : 0f;`
   - `float targetY = rawY + lead;`
   - `float smooth = _longRise ? camSmoothLong : camSmoothNormal;`
   - `float maxSpeed = _longRise ? camFollowMaxSpeed * 1.5f : camFollowMaxSpeed;`
   - `_camLookY = Mathf.SmoothDamp(_camLookY, targetY, ref _camYVel, smooth, maxSpeed, Time.deltaTime);`
   - 末尾 `_camPrevRawY = rawY;`
3. 其余（look 的 X/Z 取角色实时值、FOV、camDistance、screenY 校正、rotation）一律不动。

四、效果目标
- 短按（2m）：保持现在的轻滞后感，角色先上一点、镜头柔跟。
- 长按（6m）：因为带 0.30s 预判，镜头会提前一点点起步（看起来不拖泥带水），平滑时间更长、加速度更软，全程不把角色顶出画面。

五、收尾
1. 编译 0 error，不进 Play、不截图。
2. 在 Docs\工程工作记录.md 追加一条 2026-12-02 记录：摄像机跟随分短按/长按两套手感（短按 0.30s / 40 无预判；长按 0.38s / 60 / 0.30s 预判、上限 2.5m）；涉及 JellyViewController.cs；验证状态=编译 0 error、待实机验收。
3. 回报：字段与行号、短按/长按各自参数、预判实现、编译结果。
