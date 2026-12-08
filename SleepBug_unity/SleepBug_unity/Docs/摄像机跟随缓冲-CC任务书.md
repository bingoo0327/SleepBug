给主摄像机加「跟随缓冲」：角色先上一点，摄像机稍慢跟上，形成错开与惯性。只改 Assets\Scripts\View\JellyViewController.cs。

一、新增字段（放在现有 cam 参数附近，public 方便调）
- `public float camFollowSmooth = 0.20f;`   // 竖直跟随平滑时间（秒）
- `public float camFollowMaxSpeed = 40f;`   // 追赶最大速度（米/秒）
- `public float camSnapDistance = 20f;`     // 目标突变超过这个距离直接吸附（传送/换深度/重生）

二、新增私有状态
- `float _camLookY;`
- `float _camYVel;`
- `bool _camInit;`

三、改 FollowCamera()（约 780 行）
1. 现状：`var look = _phase == Phase.Up ? _instance.transform.position : _basePos;`，摄像机每帧硬贴角色，没有滞后。
2. 改成：
   - 先取目标 `float rawY = (_phase == Phase.Up ? _instance.transform.position.y : _basePos.y);`
   - 首帧或 `Mathf.Abs(rawY - _camLookY) > camSnapDistance` 时：`_camLookY = rawY; _camYVel = 0f; _camInit = true;`（直接吸附，避免传送时镜头追一长段）
   - 否则：`_camLookY = Mathf.SmoothDamp(_camLookY, rawY, ref _camYVel, camFollowSmooth, camFollowMaxSpeed, Time.deltaTime);`
   - `var look = new Vector3(_instance.transform.position.x, _camLookY, _instance.transform.position.z);`
3. 其余逻辑（fieldOfView / nearClip / farClip / rotation / camDistance / viewport 校正 screenY）全部保持原样，不要动 screenY 与 camDistance 的取值。

四、边界
- 只在 Up 相位与 Idle 都生效；Idle 的小幅呼吸位移同样会轻微滞后，允许。
- 不做左右/前后滞后，只滞后 Y（X/Z 仍取角色当前值）。
- 不改 Update 里的上升曲线、不改 _basePos、不改 DriftSystem。
- 不新增其它脚本。

五、收尾
1. 编译 0 error，不进 Play、不截图。
2. 在 Docs\工程工作记录.md 追加一条 2026-12-02 记录：主摄像机竖直跟随加 SmoothDamp 缓冲（camFollowSmooth 0.20s / maxSpeed 40 / 突变吸附 20m），角色先上、镜头后追；涉及 JellyViewController.cs；验证状态=编译 0 error、待实机验收。
3. 回报：改动的函数与行号、默认参数、吸附条件、编译结果。
