# CC 任务：偶发「点击上浮角色卡住一直放 Idle」只读排查（plan 模式，不改代码）

## 一、现象与已确认信息

- 项目：微信小游戏《深海助眠 / SleepBug》，Unity 2022.3.62f3 / WebGL / 微信小游戏，灰度包 1.1.1。
- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- **故障现象（偶发、非必现）**：
  1. 其它东西都能点（UI 按钮、收集物等点击正常），只有点「上浮/起跳」不起作用；
  2. 角色卡在原地，一直播放 Idle 动画，不上浮、不进 Charge/Up；
  3. **切换角色后又恢复正常**，角色可以正常上移。
- 已知历史改动（避免重复定性）：上浮动画期间长按挂起接续蓄力；点击链路去重开蓄力 + Up 重播不叠加；Up 态短按重播 + 长按挂起分流；三档长按蓄力；上移中点水母打断上浮播反应待机；深度入账移到真正起跳时机；ChainRise 补入账。

## 二、本次任务（只读，禁止改代码）

通读主玩法角色状态机与输入链路，定位「卡住一直 Idle、切角色才恢复」最可能的根因。**只做读、搜、分析，不修改任何文件，不重构无关代码。**

重点文件（以实际工程为准）：
- `Assets\Scripts\View\JellyViewController.cs` —— 角色 `Phase{Idle, Charge, Up, Reaction}` 状态机；挂起/挂起接续；Reaction 打断；BeginHold / ReleaseHold / CancelPress；重播；`ClearSuspendedState` / `ClearSuspendedPress`；动画机绑定与回 Idle。
- `Assets\Scripts\Core\InputHandler.cs` —— 按下/松手/取消/打断分流；`_jellyStarted`；面板打开等输入屏蔽时 `ClearSuspendedPress`；点戳本体 `TryPlayReactionInterrupt`。
- `Assets\Scripts\Core\TideSession.cs`、`Assets\Scripts\Core\DriftSystem.cs`、`Assets\Scripts\Core\DepthZoneSystem.cs` —— 如参与局内上浮/打断状态，一并核对。

## 三、必须逐项核查的疑点

1. **状态残留未复位**：是否存在某条路径（Reaction 打断、面板开合、手势 `Canceled`/丢帧、滑到收集物、协程或动画事件未回调、切换形态）让 `_phase`、挂起标志、重播标志、`_jellyStarted` 等内部布尔停在非 Idle 态，且没有复位；后续点击被状态守卫挡掉，表现为点不动、只放 Idle。
2. **Reaction 回 Idle 可靠性**：打断进入 Reaction 后，动画机自动回 Idle 的回调/状态机退出钩子是否可靠；是否存在动画事件缺失、某形态无 Idle2/Idle3、或过渡态卡住导致一直停在反应/待机态。
3. **C# 状态与 Animator 状态不一致**：是否可能 C# 认为在 Idle 但 Animator 停在某过渡/Reaction 态，或反之；融合标志（如 Up→Charge 融合期间）是否有未复位路径。
4. **切角色为何能恢复（反推残留项）**：`Spawn` / `RespawnEquipped` / `ClearSuspendedState` 到底清掉了哪些状态与标志；据此反推卡住时残留的是哪一个——这是定位根因的关键证据。
5. **异常被吞**：链路里是否有空 catch、空分支或异常被丢弃，导致起跳中途静默中断、真机看不到报错。
6. **输入屏蔽边界**：面板/弹窗/引导打开期间输入被屏蔽时，挂起长按意图是否被正确清理；屏蔽结束后是否有标志没放回可点击态。

## 四、输出要求（写在回复里，不落地新代码文件）

1. **根因判断**：明确最可能卡在哪一环（状态残留 / Reaction 回 Idle 失败 / 状态与动画机不一致 / 异常吞掉 / 输入屏蔽未复位），给出主次排序与触发条件推测。
2. **证据**：每条结论附「文件路径 + 行号 + 关键代码片段」。
3. **建议改动清单**：按优先级列出——每条含目标文件、具体改法、影响面、风险、是否可回滚。**先不要改，等主 Agent 确认后再跑全权模式。**
4. **不确定项**：哪些点代码层面看不出来、需要真机控制台日志（给出应盯的关键字/状态名）或复现步骤进一步确认。

## 五、硬约束

- 本次为只读排查：`--permission-mode plan`，**不得创建/修改/删除任何源码或资源文件**。
- 不顺手扩展任务：不重构无关代码、不调无关数值、不动广告/签到/榜单等其它模块。
- 不跑 Unity、不出包、不执行 git 操作。
- 工作目录固定为工程根 `I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`。
