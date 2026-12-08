# CC 任务：潮涌井局内 HUD 位置微调 + 角落收集光点上移

## 日期
2026-12-07

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，WebGL/微信小游戏，手机竖屏）

## 背景
上一轮已把三选一面板收窄居中。本轮是**局内 Play HUD**（非三选一面板）与角落收集光点的位置微调。用户实机逐条反馈，共 5 点。涉及脚本：
- `Assets/Scripts/View/TideWellPreview.cs`（`ApplyPlayHudLayout` 重排局内 HUD；`CornerSlotLocal` 角落光点槽位）
- `Assets/Scripts/View/TidePlayHudView.cs`（局内 HUD 兜底生成）
- `Assets/Resources/UI/Prefabs/TidePlayHud.prefab`（局内 HUD 烘焙值）
- `Assets/Resources/UI/Prefabs/TidePickHud.prefab`（三选一卡片，仅第 4 点核对）

## 现状坐标（已排查，供定位参考，数值以代码/prefab 现状为准）
- 顶部水滴+数字：`SideStats`（锚点顶中，`anchoredPosition=(0,-132)`，`sizeDelta=420×210`）；内部 `DropRow/Icon` y≈-54、`Num` 底 y=4。
- 球数：`BallsBar`（锚点底中，`anchoredPosition=(0,150)`，`sizeDelta=280×80`）。
- 倒计时：`RunClock`（锚点底中，`anchoredPosition=(0,84)`，`sizeDelta=240×52`）。
- 退出游戏：`BackMain`（锚点右下，`anchoredPosition=(-28,72)`，`sizeDelta=360×120`）。
- 角落收集光点：`CornerSlotLocal(kind,slot)`，`y = ScoreWallY - topPad - kind*rowGap`（`topPad=0.25`、`rowGap=0.45`、`marginX=0.42`、`colGap=0.38`），左上区域分三行横排。

## 需要做的改动

### 1. 顶部水滴图标 + 数字整体上移
现状水滴图标和数字偏低，跟下方弹珠/球体重叠。把 `SideStats`（含图标与数字）整体向上挪一段，与下方弹珠留出明显间隙，不再重叠；图标与数字的上下相对关系保持不变。

### 2. 球数与倒计时下移，拉开间距
现状球数（`BallsBar`，3/上）和倒计时（`RunClock`，括号时间）位置偏高、互相挤在一起。把这两个**整体向下移**，离开中间弹珠区域；两者仍保持上下排布（球数在上、倒计时在下），彼此间距不要压缩、不要重叠。下移后不得贴到底部安全区边缘。

### 3. 退出游戏按钮再贴右下角
现状「退出游戏」偏中间，和中间内容有重叠感。把 `BackMain` 往右下角再靠一些：减小右侧、底部的边距，使其更贴近右下角安全区角落；按钮文字居中、字号不变，不要被屏边裁切。

### 4. 核对三选一卡片边角是否裁切 / 描边线是否过细
用户看到三选一弹窗卡片边角像有被裁切，怀疑边缘那条线太细，也可能是本机显示问题。请核对 `TidePickHud` 三张卡片：
- 四角 L 形描边（角标）是否被卡片矩形或视口裁切、是否完整落在卡片内；
- 描边线宽（thick / leg / inset）在当前竖屏下是否过细导致边缘发虚；
- 若确有裁切或线宽过细，做最小修正（描边内收完整可见、线宽在不破坏卡片观感前提下适当加粗）；若核对后烘焙值与锚点都正常、属显示问题，则保持不动并在工作记录里写明"已核对无裁切"。

### 5. 角落收集光点槽位上移
捡垃圾后飞到左上角落的几个收集光点（`CornerSlotLocal` 槽位）现在太靠下。把整组角落光点槽位向上挪一段（可减小 `topPad` 或整体上调 y），更贴近顶部安全区，同时不要顶到刘海/被屏边裁切；三行（三类垃圾）的相对间距与横排规则保持不变。

## 允许修改的文件（仅限）
- `Assets/Scripts/View/TideWellPreview.cs`
- `Assets/Scripts/View/TidePlayHudView.cs`
- `Assets/Resources/UI/Prefabs/TidePlayHud.prefab`
- `Assets/Resources/UI/Prefabs/TidePickHud.prefab`（仅第 4 点）

## 一致性要求
- 局内 HUD 改了代码 `BuildCode`/`ApplyPlayHudLayout` 里的位置/尺寸，就把 `TidePlayHud.prefab` 对应 `m_AnchoredPosition` / `m_SizeDelta` 同步成一致；运行时优先加载 Resources prefab，代码路径仅兜底，两边不能留旧值。
- 第 4 点若动了三选一卡片描边/位置，`TidePickHudView.BuildCode` 兜底与 `TidePickHud.prefab` 两边同步。

## 不许做
- 不动玩法逻辑、弹珠/垃圾/技能触发与数值、概率、时长、文案含义。
- 不改结算界面、技能库、其它 HUD 的现有布局与全局字体/颜色规范。
- 不重构无关代码。

## 验收标准
1. 编译 **0 error CS**、**0 新增 warning CS**（存量豁免：`TideWellPreview.cs` CS0162、CS0414×3）。
2. 不进 Play 截图、不保存场景、不提交 git。
3. prefab 烘焙值与代码兜底路径数值两边一致。
4. 在 `Docs/工程工作记录.md`（工程内 `SleepBug_unity\SleepBug_unity\Docs\工程工作记录.md`，勿碰 `深海弹珠工作记录.md`）追加一条：日期 2026-12-07、主题「潮涌井局内 HUD 位置微调与角落光点上移」、涉及文件、要点（含第 4 点核对结论：裁切/线宽是否有问题）、验证状态（编译通过；UI 观感待用户实机验收）。
