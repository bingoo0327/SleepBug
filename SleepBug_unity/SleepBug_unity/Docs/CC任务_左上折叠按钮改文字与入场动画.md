# CC 任务：左上折叠入口三角箭头改「收起/展开」文字按钮 + 三标签错峰入场动画

## 背景
- Unity 2022.3.62f3，代码根 `Assets/Scripts/`。
- 主界面 HUD：`Assets/Scripts/View/DepthHUD.cs`。左上角 `TopEntriesRoot` 容器：首行是折叠按钮（当前为 `ArrowTri` 三角图，展开 ▶ / 收起 ◀ 旋转 180°），其下竖排三标签「签到」「海榜」「音乐」（`SignInEntry` / `RankEntry` / `MusicEntry`）。
- 现状：折叠/展开直接 `SetActive` 显隐 + 箭头旋转，无动画。

## 允许改动的文件
- `Assets/Scripts/View/DepthHUD.cs`（主改）。
- Prefab `Resources/UI/Prefabs/DepthHUD` 内若烘焙了旧箭头节点：代码兜底停用隐藏即可，不改 Prefab 结构、不重新烘焙 Prefab。
- 其他文件一律不动。

## 需求

### 1. 三角箭头 → 单个文字切换按钮
- 移除首行 `ArrowTri` 三角图片及其字段（`_topEntriesArrow`）、创建与旋转代码。
- 首行沿用原透明命中板 + Button（行高 `arrowRowH=44`、宽 64 设计 px，位置/锚点不变），按钮内放一个 Text：
  - **单个按钮，文案随状态即时切换**：展开态（三标签可见）显示「收起」；收起态（三标签隐藏）显示「展开」。
  - 字体：比下面三标签稍粗一档；走 `UiFontBold` 口径（小赖单字重，不叠 Unity 伪粗），字号 16 设计 px（三标签现为 15），居中，颜色沿用三标签 `(0.91, 0.957, 1, 0.92)` 或稍亮均可。
  - 点击音效沿用 `BindClick`（`UiButtonPressSound` Tap）。

### 2. 三标签显隐动画（替换原直接 SetActive）
三标签每个运行时挂 `CanvasGroup`（已有则复用），动画驱动 `alpha`、`localScale`、`anchoredPosition`：
- **入场（展开）**：按 签到 → 海榜 → 音乐 1-2-3 错峰出现；每个从按钮方向（上方）下移到各自固定槽位，同时 alpha 0→1、scale 0.8→1，EaseOut 平滑。
- **退场（收起）**：反向错峰 音乐 → 海榜 → 签到；alpha 1→0、scale 1→0.8、上移收回；动画结束后 `SetActive(false)` 并关闭 `blocksRaycasts` / `interactable`。
- 动画参数（写为代码常量，可微调）：单标签时长 0.18s，错峰间隔 0.06s；起始位置相对固定槽位上移 16 设计 px；起始 scale 0.8。
- 用 unscaledTime 协程；连点切换必须可中断重入：开始新动画前停掉旧协程、复位状态，不叠加；HUD 整体 `OnDisable` 时中断动画并复位到目标状态。
- 动画进行中标签不可点：`blocksRaycasts` 随 alpha 控制（alpha 0 时不可交互）。

### 3. 状态口径（保留现状）
- 每次进入主界面默认展开，不写存档。
- 按钮文案与三标签展开状态严格同步。
- 三标签各自打开逻辑（`SignInPanel.Open` / `RankPanel.Open` / `MusicPanel.Open`）、深度数字、底栏、其他业务代码与美术资源一律不动；不新增素材。

## 验收标准
1. `dotnet build Assembly-CSharp.csproj` 0 error，既有 warning 不新增。
2. 代码内不残留已删除的 `ArrowTri` 字段/节点引用。
3. 编译通过后在工程台账 `Docs/工程工作记录.md` 追加本节：改动文件、要点、验证结果（编译 0 error / warning 数）。
4. 不进 Play、不出包、不截图、不 git 提交。

## 边界
- 不改三标签槽位坐标 / 字号 / 颜色口径；不改其他 HUD 元素；不重构无关代码。
- 字体版权口径沿用现有 `UiFont / UiFontBold / FallbackFont`，禁止引用雅黑 / 苹方 / SimHei。
