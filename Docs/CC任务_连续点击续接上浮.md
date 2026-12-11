# CC 任务：主角色连续点击续接上浮（Up 中再点不重新蓄力）

## 背景
SleepBug（Unity 2022.3.62f3，竖屏 WebGL/微信）主界面水母角色的点击上浮节奏调整。
现有手势：点一下进 Charge（蓄力），Charge 播完自动进 Up（向上游）；**Up 播放过程中再次点击，当前实现会融回 Charge 重新蓄力一遍**（`RestartPulse`）。用户希望改成：Up 过程中再点不再蓄力，直接接着 Up 再上浮一段，形成连续点击持续上游的手感；停手等 Up 播完回到 Idle 后，再点才重新走「蓄力 → Up」。

## 目标节奏（最终行为）
1. **Idle 首次点按**：进入 Charge 蓄力 → **Charge clip 播放完**才进入 Up 向上游（不在蓄力中途就跳 Up）。
2. **Up 上游过程中再次点按**：**不回 Charge、不重新蓄力**，以当前实时高度为起点再续接一段完整 Up 上浮；连续快速点按时，Up 动画一段接一段连续播放。
3. **Up 播完回到 Idle 后再点**：重新走完整「Charge → Up」（现状保留，不动）。
4. Charge 蓄力阶段再次点按：维持现状（开头 `ChargeRestartLock=0.25s` 锁后重开蓄力），本轮不改。

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许修改的文件
1. `Assets/Scripts/View/JellyViewController.cs`（主改动）
2. `Assets/Scripts/Core/InputHandler.cs`（仅当现有 `BeginHold/ReleaseHold` 手势衔接导致 Up 中点按被打断、必须在该层配合时才动；优先只改 JellyViewController）

## 现状定位（已核实，直接据此改，不必再大范围排查）
- `JellyViewController.cs`
  - `enum Phase { Idle, Charge, Up, Reaction }`（约 57 行）。
  - `CanAcceptClick()`（约 707 行）：`Phase.Up && _upStarted` 返回 true；Charge / 打断融合中按 `ChargeRestartLock` 0.25s 锁；否则要求 Idle。
  - `TryClick(Vector3)`（约 740 行）：Idle 走 `_pendingCharge=true` + `PulseAt`；`Up/Charge/_interruptBlend` 分支调 `RestartPulse`。
  - **`RestartPulse(Vector3)`（约 759 行）**：现状 Up 中再点 → 记当前位置为新起点 → 融回 Charge 开头 → 完整重播 Charge→Up。**这是本次要拆分的分支：Up 阶段不再走它。**
  - `BeginHold`（约 806 行）/ `ReleaseHold`（约 839 行）：旧长按手势入口；busy 时也调 `RestartPulse`。
  - `BeginRise()`（约 1016 行）：进入 Up，设置 `_riseFrom/_riseTo/_riseT/_riseDur`、`_riseYawFrom/_riseYawTo`、播 Up 音、海雪 `BeginRise()`。
  - `FinishRise()`（约 1040 行）：回 Idle。
  - `Update()` 的 Up 段（约 1165-1213 行）：按 `_riseT` 走余弦位移，0.85 交棒 Idle，位移走完且动画回 Idle 后 `FinishRise()`。
  - 常量：`RiseMeters=2f`、`RiseDuration=2f`、`ChargeDuration=1f`、`LongRiseMul=3f`。
- Animator Controller（以 ShuiMu 为例，其它形态同构）：Idle --Go--> Charge；Charge 无条件播完（exitTime 1，无条件）--> Up；Up 播完（exitTime 1，无条件）--> Idle。
- `InputHandler.cs`：按下 `BeginHold(_pressScreen)`，松手 `ReleaseHold()`；点到垃圾/小虾优先收集，不走水母。

## 具体改动

### A. 新增「续接上浮」逻辑（ChainRise）
在 `JellyViewController` 内新增私有方法（命名可自定，如 `ChainRise(Vector3 screenPos)`），**仅在 `Phase.Up && _upStarted` 调用**：
1. 以角色当前实时位置为新起点：`_riseFrom = _instance.transform.position`；`_basePos` 同步到当前位置（作为续接后的待机基准，避免结束时瞬移回旧基准）。
2. 再上浮一段：`_riseTo = 当前位置 + Vector3.up * RiseMeters`（短按倍数 ×1，**不走**长按 3 倍 `_riseMul`/`_longRise` 路径）；重置 `_riseT = 0f`、`_riseDur = RiseDuration`、`_idleHandoff = false`；yaw 参照 `BeginRise` 口径延续或重新小步随机。
3. 动画重播 Up：让 Animator 重新从 Up 开头播放（`CrossFadeUp()` 或 `_anim.Play("Up", 0, 0f)`，选在 2022 下能可靠重入的方式），形成两段 Up 接连；**不要切回 Charge、不要进蓄力形变（`_holdSquash/_holdSink` 保持 0）、不要播蓄力音**。
4. 音效 / 海雪：复用现有 `BeginRise` 的 Up 音与海雪轨迹口径续接；注意不要与上一段 Up 音叠成爆音（参照现有 `PlayUp`/`StopAnimSfx` 处理方式）。
5. 位置/位移沿用 `Update` Up 段现有余弦曲线与 0.85 交棒、`FinishRise` 收尾，不要另写一套位移公式。

### B. 拆分 Up 与 Charge 的再点分支
- `TryClick` / `BeginHold` 在 `Phase.Up`（且 `_upStarted`）时改调新增的 `ChainRise`，**不再**调 `RestartPulse`。
- `RestartPulse` 保留，仅服务 Charge 阶段（及 `_interruptBlend`）再点重开蓄力；不要删除其中 Charge 重开逻辑。
- `CanAcceptClick()` 保持 Up 可点现状，不为了续接放宽其它阶段的拦截。

### C. 核对首点「蓄力播完才 Up」
核对现有 `ReleaseHold` / Controller 链路，保证 Idle 首次点按后是 **Charge clip 播完才进 Up**；若现状存在「蓄力中途松手就立刻跳 Up」的路径，调整为以 Charge 播完（动画机进 Up）为准。旧长按 3 倍距离逻辑（`HoldGrace/_holdCharged/LongRiseMul`）保留可用，不要删。

## 参数默认（实机验收后可调，先按此落地）
- 续接段上浮距离 `RiseMeters=2m`、时长 `RiseDuration=2s`，与单次一致。
- 连续点击不加上浮次数硬上限（沿用现有 DriftSystem 边界）。

## 明确不许做
- 不改潮涌井 `TidePegPlay` / 弹珠 / 三选一 / 结算等任何局内玩法链路。
- 不改各形态 Animator Controller、Idle2/Idle3 反应态、材质、粒子与音效资源文件。
- 不删旧长按 3 倍距离与蓄力形变代码；不动 Idle 呼吸、相机跟随、表情飘标逻辑。
- 续接段 Up 音复用现有 `PlayUp`，不新增音频文件。
- 不重构无关代码、不改格式化无关行；不提交 git、不保存场景、不进 Play 截图、不跑烘焙菜单。

## 验收标准
- 编译 0 error CS、0 新增 warning CS（存量豁免：`TideWellPreview.cs` CS0162、CS0414×3 等既有 warning 不得新增）。
- 行为符合「目标节奏」4 条：首点蓄力→播完 Up；Up 中点按续一段 Up 且不回蓄力；Up 播完回 Idle 再点重新蓄力；Charge 中再点维持现状重开蓄力。
- 在 `SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md` 追加一条简短记录（日期 2026-12-08、主题、涉及文件、要点、验证状态：编译通过待实机验收）。
