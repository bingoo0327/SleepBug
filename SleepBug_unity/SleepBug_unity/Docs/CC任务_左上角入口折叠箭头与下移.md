# CC 任务：左上角入口加折叠三角箭头 + 整体下移约 50px（交 CC）

## 一、背景与目标

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 主界面左上角现有三个竖排入口标签：签到（SignInEntry）、海榜（RankEntry）、音乐（MusicEntry）。
- 目标：
  1. 在三标签上方加一个可点击的折叠三角箭头，点击在「展开 / 收起」两态切换：展开显示三标签，收起隐藏三标签（不可点、不挡场景），箭头方向随状态翻转。
  2. 箭头 + 三标签整体下移约 50 设计像素（与现有 topInset 同一换算口径）。

## 二、现状（已勘查，直接采信）

### 文件：`Assets/Scripts/View/DepthHUD.cs`
- 三标签由 `EnsureTopEntries()` → `MakeTopEntry(goName, label, slot, withDot, out dot)` 生成，直接挂在 `_canvas.transform` 下。
- 现有坐标常量（设计 px，经 `UiSlices.D` 换算）：`topInset=44`、`leftInset=18`、`entryW=64`、`entryH=44`、`entryGap=10`；slot 0/1/2 向下排。
- 三按钮回调（保留原样，不许改打开逻辑）：
  - 签到 → `SignInPanel.Open()`
  - 海榜 → `RankPanel.Open()`
  - 音乐 → `MusicPanel.Open()`
- 按钮音效经 `BindClick` 挂 `UiButtonPressSound`（Tap）。
- `DepthHudView` 字段：`signInButton`、`rankButton` 已绑；`musicButton` 未登记（纯运行时建）。

### 三角资源：`Assets/Resources/UI/S_ArrowTri.png`
- 常量 `UiSlices.ArrowTri`（"S_ArrowTri"，24×28 无切点）；图为浅蓝三角，**默认尖端朝右（▶）**。
- 复用方式：`UiSlices.NewImage(...)` 或 `UiSlices.Get(...)`；收起态把该 Image 的 RectTransform 绕中心旋转 180° 朝左（◀）。**不要新造三角美术素材。**

## 三、落地要求

### 1. 统一父容器
- 在 `_canvas.transform` 下新建容器 `TopEntriesRoot`（RectTransform，锚定左上：leftInset=18、topInset=44+50≈94，设计 px 口径）。
- 箭头按钮作为容器内第一行，三标签作为其下竖排槽位（沿用 entryW/entryH/entryGap 与现有字号/颜色/对齐）。
- 三标签的父节点从 canvas 根改为该容器；槽位排列顺序与现状一致：签到 → 海榜 → 音乐。

### 2. 折叠箭头交互
- 箭头按钮尺寸参考三角 24×28（设计 px），透明命中板可略放大保证触控。
- 状态：
  - **展开态（默认）**：三标签可见、可点；箭头朝右（▶）。
  - **收起态**：三标签整体隐藏（`SetActive(false)` 或容器内三标签 CanvasGroup/父节点禁用，确保不响应点击、不挡场景）；箭头旋转 180° 朝左（◀）；箭头本身常驻可点。
- 点击箭头在两态之间切换；切回展开时三标签恢复可见可点。
- 过渡用轻量显隐 + 箭头翻转即可，不做复杂位移动画；不要影响深度数字、底栏、里程碑等其他 HUD 元素。

### 3. 下移 50px
- 容器顶部偏移由现状 44 设计 px 改为约 94 设计 px（即整体下移 50）；一律走 `UiSlices.D` 换算，不要混用像素坐标系。

### 4. 状态持久化
- 折叠/展开态**不写存档**，每次进入主界面默认展开即可（本期不做记忆折叠位）。

## 四、约束与验收

- 不改三标签各自打开逻辑、不改 `SignInService`/`RankServer`/`MusicService` 等业务代码；不动 prefab 美术资源、不改深度/底栏布局。
- 不顺手重构无关文件；不进 Play、不出包、不截图、不上传发布、不 git 提交。
- 编译：`dotnet build Assembly-CSharp.csproj` 0 error；既有 warning 不新增。
- 完成后在工程台账 `Docs/工程工作记录.md` 追加本次小节：改动文件、容器/箭头节点结构、两态行为、下移口径、编译结果。
