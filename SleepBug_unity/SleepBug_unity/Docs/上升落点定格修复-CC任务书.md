修「上浮到顶 → 待机」之间那段定格。用户反馈：短按和长按上浮之后都会停一下，像定住一两帧，然后才接上待机动画。

根因（已实测确认，不要再改控制器）
- `ShuiMu_Up.anim` 到 2.0s 最后一帧仍在明显运动（212 条曲线、~61 个采样点，1.6→2.0s 的最大值变化约 29），不是静止收势。
- 但控制器的回 Idle 走的是 AnyState → Idle（`m_HasExitTime: 1`、`m_ExitTime: 1`、`m_TransitionDuration: 0.4`）：要等 Up 播到**片尾**才起过渡。片尾之后源状态不再推进（定格），再花 0.4s 融向 Idle，于是出现「停 0.4s 再播待机」。
- `m_ExitTime` 不能改：这条 AnyState 过渡是从**任何状态**的片尾回 Idle，改小会让 Charge 在 0.82s 被打断，长按蓄力机制直接废掉。

改法：由代码在上升进度 85% 时主动交棒给 Idle，让过渡发生在动画还在动的段落里。

一、新增字段
在 `JellyViewController.cs` 的 `_upStarted` 附近加 `bool _idleHandoff;`。

二、清理标记（三处都加 `_idleHandoff = false;`）
1. `BeginRise()`（约 744 行）
2. `FinishRise()`（约 767 行）
3. `CancelPress()`（约 635 行，与 `_upStarted = false;` 同一处）

三、上升段主动交棒
`Update()` 的 `Phase.Up` 分支（约 881–921 行），在算出 `u` 之后、写 `transform.position` 之前插入：
```
if (!_idleHandoff && HasAnim && u >= 0.85f)
{
    _idleHandoff = true;
    _anim.CrossFadeInFixedTime("Idle", 0.30f, 0, 0f);
}
```
- 不要 `SetTrigger` / `ResetTrigger`，不要 `Play("Idle")`。
- 0.85 × 2s = 1.7s 起手，0.3s 过渡在 2.0s 收完，和位移落点同帧。

四、去掉瞬移兜底
`SyncPhaseFromAnimator()` 里的 `inIdle && _phase == Phase.Up && _upStarted` 分支（约 1039–1044 行）：把 `if` 条件改成同时满足 `_riseT >= 0.95f` 才执行瞬移收尾；不满足就直接 `return`（继续留在 Up，让位移自己走完）。避免交棒后动画先到 Idle、代码把位移一帧拽到终点。

五、不动的东西
- 5 个 `.controller` 一律不改（AnyState → Idle 保留 0.4s 作兜底）。
- 相机参数（camSmoothLong 0.50 / camLeadFade 0.80）、三段式 ease、Idle 呼吸、yaw 都不动。
- 不允许恢复任何水母回弹。

六、收尾
1. 编译 0 error，不进 Play、不截图。
2. `Docs\工程工作记录.md`：就地更新今天那条「上升→待机衔接优化」，追加一句「1.7s 起代码主动 CrossFade 到 Idle（0.30s），过渡落在 Up 仍在运动的段落，消除片尾定格；瞬移兜底加 _riseT>=0.95 门槛」，验证状态写「编译 0 error、待实机验收」。不要新增重复条目。
3. 回报：改了哪几行、`u>=0.85` 的实际触发时机、编译结果。
