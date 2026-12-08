# CC 任务书：启动页底部「适龄提示 / 健康忠告」信息组重叠修复

## 一、背景与现象

工程：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，WebGL/微信小游戏，手机竖屏）。

启动首屏 `BootstrapCover` 在手机档（Huawei P40 Pro、iPhone 12 Pro Max 模拟器）实测：底部 **8+ 年龄徽章（AgeBadge）压住忠告正文第一行**，「适龄提示」文字与《健康游戏忠告》标题也叠进正文四行里，整组挤成一团。

## 二、已定位根因（主 Agent 静态回读确认）

启动页底部信息组自上而下共 5 个元素：

| 元素 | 字段（BootstrapCoverView） | 现状锚定 |
|---|---|---|
| AgeBadge（8+ 徽章图） | `ageBadge` | 顶部锚定（anchorMin/Max=(0.5,1)，距根顶固定） |
| AgeHint（「适龄提示 8+」） | `ageHint` | 顶部锚定 |
| AdviceTitle（《健康游戏忠告》） | `adviceTitle` | 顶部锚定 |
| AdviceBody（四行忠告正文） | `adviceBody` | **被 `PinAdviceBottom` 改成底边锚定**（随安全区根底上移） |
| Version（深海助眠 · V1.0） | `version` | **被 `PinVersionBottom` 改成底边锚定** |

`UiSafeArea` 把安全区根底上移（刘海 / Home Indicator 机型）后：
- AdviceBody、Version 随根底一起上移；
- AgeBadge / AgeHint / AdviceTitle 仍留在距根顶原位；
- 上移的 AdviceBody 顶边向上顶进留在原位的徽章 / 适龄 / 标题区间，形成重叠。

即：**同一信息组被拆成「上半截顶部锚、下半截底边锚」，安全区上移时两半相对位移拉大，导致重叠。**

## 三、目标

把这 5 个元素作为一个整体「贴底信息组」，**统一底边锚定到安全区根**；组内保留设计稿现有相对间距与上下顺序；安全区上移时整组一起上移，内部不再错位重叠。

## 四、允许改动的精确文件清单

- `Assets/Scripts/View/BootstrapCover.cs`（主改）
- `Assets/Resources/UI/Prefabs/BootstrapCover.prefab`（仅在代码侧运行时 reparent 无法覆盖定位时才动；只允许调这 5 个底部元素的锚点/坐标，不得动 Logo、EnterHint、Underline、HitFull）

不允许新增其它脚本；如底部容器辅助逻辑需要，写在 `BootstrapCover.cs` 私有方法内即可。

## 五、实现要求

1. **两条路径都要生效**：
   - 代码回退路径 `BuildCodeRoot()`；
   - Prefab 实例化后路径 `ApplyView(BootstrapCoverView view)`。
2. 推荐结构：新建一个底部容器 RectTransform（如 `BottomGroup`）挂到根下，`anchorMin/Max=(0.5,0)`、`pivot=(0.5,0)`，底边距安全区根底边沿用现有 `AdviceBottomMargin`（31 设计 px）口径；把 5 个元素 reparent 到该容器，组内按设计稿相对坐标排布。
3. **取消对 AdviceBody、Version 的单独 `PinBottom` 底边锚定**：现有 `PinVersionBottom / PinAdviceBottom / PinBottom` 若不再被单元素调用，可收敛为整组锚定逻辑；不要保留「单元素底边锚 + 组容器锚」双重锚定。
4. 组内垂直顺序自上而下保持不变：`AgeBadge → AgeHint → AdviceTitle → AdviceBody → Version`；间距沿用现状实测值，**不要新增间距、不要改字号 / 文案 / 颜色 / 字体**。
5. 坐标一律走 `UiSlices.D(designPx)` / `UiSlices.Ds(w,h)` 换算，禁止写死像素。
6. 安全区余量：整组底边距根底边不小于现有 `VersionBottomMargin=14` / `AdviceBottomMargin=31` 设计 px 的口径，保证不压 Home Indicator。若小屏安全区高度不足，优先保证 AdviceBody 四行正文互不重叠；Badge / AgeHint / Title 可整体上收，但任何两个元素不得重叠。
7. **两条路径各自对齐各自现状数值**，不要互相覆盖：
   - Prefab 现状（参考分辨率 750×1623.1，anchor top，pos.y 负值距顶）：AgeBadge -1248（85.58 见方）、AgeHint -1318.39、AdviceTitle -1359.44、AdviceBody -1396.17（pivot(0.5,1)，高 167.31）、Version -1578.87。
   - 代码常量现状（设计稿 390×844，Y 距顶）：`AgeCenterY=623.4`、`AgeHintCenterY=660`、`AdviceTitleCenterY=706.9`、`AdviceTopY=726`、`AdviceDesignH=87`、Version 中心 `AdviceTopY+AdviceDesignH+8`。
8. 字体保持全局思源宋体 SC Heavy（`DepthHUD.UiFontBold / UiFont`），禁止换回雅黑 / 苹方 / SimHei。

## 六、明确禁止项

- 不顺手重构无关文件；不碰其它界面（DepthHUD、UiModalShell、TidePegPlay、TideWellPreview、SurfaceWonder 等）。
- 不改玩法数值、垃圾刷新参数、音效、存档、相机、广告链路。
- 不保存编辑器场景；不提交 git。
- 不进 Play 截图交付；UI 观感由用户自己在游戏内验收。

## 七、验收标准（缺一项不算完成）

1. 编译 **0 error CS**、**0 新增 warning CS**；存量豁免：TideWellPreview.cs CS0162、CS0414×3，不得新增。
2. 回读确认：5 个底部元素同属一个底部锚定容器；组内相对顺序与间距未被压缩；不再存在单元素底边锚与组容器锚双重锚定。
3. `Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳新于本轮改动源码。
4. 在 `Docs/工程工作记录.md` **文件尾部**追加本轮条目：日期 2026-12-07，标注（CC 执行），含标题、涉及文件、要点、验证状态；保持 UTF-8 BOM。**认准 `工程工作记录.md`，勿碰 `Docs/深海弹珠工作记录.md`。**

## 八、回报格式

- 改了哪些文件（绝对路径）；
- 最终锚定结构（容器 + 各元素相对锚点）；
- 编译结果（error / warning 计数，列出命中的 CS 编号）；
- 遗留观察项与待实机验收点。
