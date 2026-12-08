# CC 任务：潮涌井局内 HUD 位置平移 + 水滴数字缩号

## 日期
2026-12-07

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，WebGL/微信小游戏，手机竖屏）

## 背景
在上一轮 HUD 微调基础上，用户实机再提两条平移/字号要求。坐标沿用本套潮涌 HUD 的裸参考单位口径（CanvasScaler `ScaleWithScreenSize`，`referenceResolution=UiSlices.RefRes`，`matchWidthOrHeight=1` 高度优先），不要引入 `D()` 换算。

## 现状值（已排查，源码/prefab 一致）
- 球数 `BallsBar`：锚底中，`anchoredPosition.y=132`，`sizeDelta=280×80`，内部 `BallsNum` 字号 56（不动）。
- 倒计时 `RunClock`：锚底中，`anchoredPosition.y=60`，`sizeDelta=240×52`，运行时由 `AttachClock` 创建（prefab 无此节点）。
- 顶部水滴组 `SideStats`：锚顶中，`anchoredPosition.y=-80`，`sizeDelta=420×210`；内部 `DropRow/Icon`（96×96）、`Num` 数字字号 **72**。

## 需要做的改动

### 1. 球数 + 倒计时整体下移约 60（参考单位）
- `BallsBar.y`：`132 → 72`。
- `RunClock.y`：`60 → 0` 方向下移约 60；**但必须保留底部安全区边距，不得被底边/Home 指示条裁切**。若下移到 0 会贴底或越界，则按安全区封顶（保留最小底边距），整体仍尽量下移接近 60；球数在上、倒计时在下的上下关系不变，两者之间保留清晰间隙、不要相贴。
- 倒计时 `AttachClock` 的「新建节点」与「已有节点」两条分支都要同步。

### 2. 顶部水滴组上移约 60（参考单位）
- `SideStats.y`：`-80 → -20`（顶中锚点，向上靠近顶边）。
- 上移后不得被刘海/顶部安全区裁切；图标与数字的上下相对关系不变。

### 3. 水滴数字缩小两号
- `SideStats/DropRow/Num` 字号：`72 → 60`（缩两号，按项目现有字号步长；若你判断步长应为 8 即 72→56，以视觉协调为准并在记录里写明取值）。
- 只缩小水滴数字；球数 `BallsNum` 56、倒计时、退出按钮文字字号一律不动。

## 一致性要求（必做）
- 局内 HUD 改了代码 `TideWellPreview.ApplyPlayHudLayout` / `TidePlayHudView.BuildCode` 里的位置、字号，就把 `Assets/Resources/UI/Prefabs/TidePlayHud.prefab` 对应 `m_AnchoredPosition` / `m_SizeDelta` / `m_FontSize` 同步成一致；运行时优先加载 prefab，代码路径仅兜底，两边不能留旧值。
- `RunClock` 无 prefab 节点，仅运行时创建，改 `AttachClock` 即可。

## 允许修改的文件（仅限）
- `Assets/Scripts/View/TideWellPreview.cs`
- `Assets/Scripts/View/TidePlayHudView.cs`
- `Assets/Resources/UI/Prefabs/TidePlayHud.prefab`

## 不许做
- 不动玩法逻辑、弹珠/垃圾/技能触发与数值、概率、时长、文案。
- 不动三选一面板、结算界面、技能库及其它 HUD 布局与全局字体/颜色规范。
- 不重构无关代码。

## 验收标准
1. 编译 **0 error CS**、**0 新增 warning CS**（存量豁免：`TideWellPreview.cs` CS0162、CS0414×3）。
2. 不进 Play 截图、不保存场景、不提交 git。
3. prefab 烘焙值与代码兜底路径数值两边一致。
4. 在 `Docs/工程工作记录.md`（工程内 `SleepBug_unity\SleepBug_unity\Docs\工程工作记录.md`，勿碰 `深海弹珠工作记录.md`）追加一条：日期 2026-12-07、主题「潮涌井 HUD 下移/上移与水滴数字缩号」、涉及文件、要点（含水滴数字最终取值字号）、验证状态（编译通过；UI 观感待用户实机验收）。
