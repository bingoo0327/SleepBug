修「上升 → 待机」的衔接生硬。两条改动：① 5 个水母控制器的 Up→Idle 过渡从 0.15s 加长到 0.40s；② 上升位移曲线加 0.25s 平滑起步（现在是 0 帧就到最高速）。

一、控制器（Assets\Resources\Characters\{ShuiMu,Zhangyu,Pangxie,Cannonball,Crown}\*.controller，共 5 个）
1. 现状：`Up -> Idle` 过渡 `m_TransitionDuration: 0.15`、`m_HasExitTime: 1`、`m_ExitTime: 1`。
2. 改成 `m_TransitionDuration: 0.4`。只改这一条过渡，其它过渡（Idle→Charge 0.28、Charge→Up 0.18、Up→Charge 0.2、Charge→Charge 0.2）一律不动。
3. 不要动 clip、state 名称、参数（Go / Holding）、layer。

二、上升曲线（JellyViewController.cs，Update 的 Phase.Up 段，约 907–923 行）
1. 现状：0–0.8s 直接匀速 → 余弦减速到 2s。起手一帧就到最高速，和 Charge→Up 动画的风声对不上。
2. 改成三段（总时长仍 2s、总位移不变）：
   - 起步 [0, 0.25]：`d1 = 0.5 * (t - (0.25 / Mathf.PI) * Mathf.Sin(Mathf.PI * t / 0.25))`（余弦加速，起止加速度为 0）
   - 匀速 (0.25, 0.8]：`d2 = 0.125 + (t - 0.25)`
   - 减速 (0.8, 2.0]：`d3 = 0.125 + 0.55 + 0.5 * (tDecel + (1.2 / Mathf.PI) * Mathf.Sin(Mathf.PI * tDecel / 1.2))`
   - 归一化面积 `area = 0.125 + 0.55 + 0.6 = 1.275`；`ease = dist / 1.275`
3. 只改 ease 计算；`_riseT`、`RiseDuration`、yaw、气泡、FinishRise 条件不变。

三、不改
- 相机跟随（camSmoothLong 0.50 / camLeadFade 0.80 / 余弦减速期）不动。
- 不恢复任何水母回弹。
- 不改 Idle 的呼吸位移。

四、收尾
1. 编译 0 error，不进 Play、不截图。
2. 在 Docs\工程工作记录.md 追加一条 2026-12-02 记录：上升→待机衔接优化（5 个控制器 Up→Idle 0.15→0.40s；上升曲线增加 0.25s 余弦起步，总位移/时长不变）；涉及 5 个 controller + JellyViewController.cs；验证状态=编译 0 error、待实机验收。
3. 回报：改了哪几个控制器、过渡时长回读值、曲线分段公式、编译结果。
