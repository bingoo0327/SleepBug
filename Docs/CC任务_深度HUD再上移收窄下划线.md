# CC任务：主界面深度数字与下划线再上移 30px、下划线宽度收窄 10%

## 日期
2026-12-08

## 背景
主玩法（上浮）界面顶部：深度公里数（Depth）+ 其下方花纹下划线（DepthOrn）。上一轮已整体上移过一次，本轮用户要求再上移 30 设计 px，并把下划线宽度缩小 10%。

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 设计基准
390×844 设计稿；Unity 参考分辨率 750×(844×K)，换算 `UiSlices.D(x)=x*K`，`UiSlices.K=1.9231`。坐标为顶部中锚点（anchorMin/Max=0.5,1），anchoredPosition.y 为负值、等于 `-设计Y*K`。

## 当前基线（改前）
代码 `Assets/Scripts/View/DepthHUD.cs` 常量：
- `DepthCenterY = 42.0f`（深度数字中心距顶）
- `OrnCenterY = 68.0f`（下划线中心距顶）
- `OrnW = 176f, OrnH = 20f`（下划线宽/高）
- 数字与下划线间距 = OrnCenterY − DepthCenterY = 26.0f，保持不变。

Prefab `Assets/Resources/UI/Prefabs/DepthHUD.prefab` 烘焙值（Unity px）：
- `Depth`：anchoredPosition.y = -80.7702；sizeDelta 653.854 × 84.6164
- `DepthOrn`：anchoredPosition.y = -130.7708；sizeDelta 338.4656 × 38.461998

## 改动目标（设计 px）
1. **整组再上移 30 设计 px**（数字与下划线同步上移，间距 26.0f 不变）：
   - `DepthCenterY`：42.0 → **12.0**
   - `OrnCenterY`：68.0 → **38.0**
2. **下划线宽度收窄 10%**（仅宽度，高度不变）：
   - `OrnW`：176 → **158.4**（176×0.9）
   - `OrnH`：**20 保持不变**
   - 下划线 `preserveAspect = true` 保持原样，不要改 Image 类型/颜色/sprite。

## Prefab 同步烘焙（按 K=1.9231 换算并与现有字段口径一致）
- `Depth`：anchoredPosition.y = `-12.0*K` ≈ **-23.0772**；sizeDelta 高度/宽度不动。
- `DepthOrn`：anchoredPosition.y = `-38.0*K` ≈ **-73.0778**；sizeDelta.x = `158.4*K` ≈ **304.6193**；sizeDelta.y 保持 38.461998 不变。
- 锚点、pivot、父子关系、其它子节点一律不动。

## 允许改动的精确文件
- `Assets/Scripts/View/DepthHUD.cs`（仅上述三个常量值）
- `Assets/Resources/UI/Prefabs/DepthHUD.prefab`（仅 Depth / DepthOrn 两个 RectTransform 的对应字段）
- `Docs/工程工作记录.md`（末尾追加一条记录）

## 明确不要做
- 不动底栏三按钮、竖轨进度、里程碑、水滴芯片、设置标签等任何其它元素坐标/尺寸。
- 不改字体、字号、颜色、音效、音量，不改任何接口签名与运行逻辑。
- 不重构无关代码，不提交 git。

## 验收标准
1. 代码常量与 prefab 烘焙值一致：数字/下划线中心距顶 12.0 / 38.0 设计 px，下划线宽 158.4、高 20。
2. 编译 0 error（CS），无新增 warning CS；存量豁免 warning（`TideWellPreview.cs` CS0162、CS0414×3）维持原状。
3. 在 `Docs/工程工作记录.md` 末尾追加：日期 + 主题 + 涉及文件 + 要点 + 验证状态。
4. 不进 Play 截图、不保存场景；实机观感由用户验收。
