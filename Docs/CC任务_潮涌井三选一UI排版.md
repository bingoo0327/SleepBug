# CC 任务：修复潮涌井「三选一」技能面板 UI 排版

## 日期
2026-12-07

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，WebGL/微信小游戏，手机竖屏）

## 现象（实机截图）
潮涌井对局内弹出「三选一」技能面板（分裂泡 / 爆炸球 / 黄金水滴）后：
1. 面板下层的局内 HUD 没有隐藏，底部 **「1/3」球数、「(1:44)」倒计时、「退出游戏」** 文字仍叠在三选一区域底部，互相挤压、重叠在提示文案上方。
2. 左右两张技能卡片贴向屏幕两侧，边缘被视口裁切，三卡整体没有在竖屏内完整居中留边。

## 已定位的根因（主 Agent 排查结论，供参考）
- 脚本：`Assets/Scripts/View/TideWellPreview.cs`
  - `ShowPickPanel()`（约 1950 行）：只隐藏了瞄准虚线 `SetAimDashesVisible(false)` 和视频按钮 `_aimVideoBtn`，**没有调用现成的 `SetPlayHudVisible(false)`**，导致局内 HUD 根节点 `_playHud`（含 `BackMain` 退出、`BallsBar` 球数、`RunClock` 倒计时、`SideStats` 水滴）仍显示并叠在面板下。
  - `SetPlayHudVisible(bool)`（约 2470 行）是现成的局内 HUD 整体显隐方法，退出确认/结算界面都在用，直接复用即可。
- 三选一面板视图：`Assets/Scripts/View/TidePickHudView.cs`
  - `BuildCode` 兜底生成：`cardW=260`、`cardH=420`、`gap=36`、`step=296`，三卡 x = `-step / 0 / +step`。
- 烘焙 Prefab：`Assets/Resources/UI/Prefabs/TidePickHud.prefab`
  - `Pick_Split` 锚点 `(-296, 20)`、`Pick_Explosion` `(0, 20)`、`Pick_Drop` `(296, 20)`，尺寸 `260×420`；Hint 宽 `880`、底部 `y=48`。
  - 这套坐标沿用旧 1080 宽口径，在当前竖屏视口下行宽偏宽，导致左右裁切。运行时优先加载 Resources prefab，代码 `BuildCode` 仅兜底，**两边数值必须同步**。

## 需要做的改动

### A. 三选一打开时隐藏局内 HUD，关闭后按状态恢复
1. `ShowPickPanel()` 内调用 `SetPlayHudVisible(false)`，把整棵 `_playHud` 隐藏（退出按钮 / 球数 / 倒计时 / 水滴一起藏），不要逐个节点隐藏。
2. `HidePickPanel()` 内恢复局内 HUD 时，先核对状态链再决定时机：
   - 选中技能后 `OnPickSkill → HidePickPanel → BeginPlaceMode`（摆放模式）。摆放模式下「退出游戏」入口应仍可点击，不要在摆放模式把退出按钮永久藏掉。
   - 与现有 `SetExitPaused`（退出确认弹窗）、结算 `ShowSettle` 的显隐逻辑**不得冲突**：退出确认打开、结算界面显示期间，局内 HUD 保持隐藏，不要被三选一的恢复逻辑提前顶出来。
   - 若直接在 `HidePickPanel` 无条件 `SetPlayHudVisible(true)` 会与上述状态冲突，请按当前对局状态判断恢复条件；拿不准时优先保证：三选一面板显示期间 HUD 一定隐藏，面板关闭后回到可退出的正常对局/摆放状态。

### B. 三卡在当前竖屏视口内完整居中、左右留安全边距，不裁切
1. 先核对本界面 Canvas Scaler 的参考分辨率 / 缩放口径（参考 `TidePlayHudView` 局内 HUD 用的同一套坐标口径），确认三卡行宽是否超视口。
2. 调整卡片宽度 `cardW`、卡片间距 `gap`（必要时卡片高 `cardH` 同比例微调），使三张卡片在当前竖屏视口内**完整可见、水平居中、左右各留安全边距**，卡片四角描边与图标不被裁切。
3. 卡片内部：图标、标题、描述文字保持水平居中、上下排布自然对齐；底部 `Hint` 提示文字位置不被底部安全区裁切。
4. **Prefab 烘焙值与 `TidePickHudView.BuildCode` 兜底生成路径两边同步**：改了代码里的宽/间距/位置，就把 prefab 对应 `m_SizeDelta` / `m_AnchoredPosition` 一并改成一致数值，反之亦然。

## 允许修改的文件（仅限）
- `Assets/Scripts/View/TideWellPreview.cs`
- `Assets/Scripts/View/TidePickHudView.cs`
- `Assets/Resources/UI/Prefabs/TidePickHud.prefab`
- 若卡片由 `UiOpenStyle.BuildSkillPickCard` 构建，只改调用侧传入的尺寸/位置参数；工具内部无关逻辑不动。

## 不许做（避免顺手扩展）
- 不动潮涌对局玩法逻辑、弹珠/垃圾/技能触发。
- 不改任何技能数值、概率、时长、文案含义（只调排版与显隐）。
- 不动结算界面 `TideSettleHud`、技能库 `TideSkillPanel`、其它潮涌 HUD 的现有布局。
- 不重构无关代码，不调整全局字体/颜色规范。

## 验收标准（缺一项不算完成）
1. 编译 **0 error CS**、**0 新增 warning CS**（存量豁免：`TideWellPreview.cs` CS0162、CS0414×3）。
2. 不进 Play 截图、不保存场景、不提交 git。
3. prefab 烘焙值与代码兜底路径数值两边一致。
4. 在工程工作记录 `Docs/工程工作记录.md`（注意是工程内 `SleepBug_unity\SleepBug_unity\Docs\工程工作记录.md`，勿碰同目录 `深海弹珠工作记录.md`）追加一条：日期 2026-12-07、主题「潮涌井三选一面板排版修复」、涉及文件、要点、验证状态（编译通过；UI 观感待用户实机验收）。
