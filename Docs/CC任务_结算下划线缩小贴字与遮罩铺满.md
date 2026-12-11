# CC 任务：结算页下划线缩小 50% + 线贴字 + 遮罩铺满去镂空

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 本轮三处问题（来自实机截图）
1. 两条按钮下划线太大，宽高各缩小约 50%。
2. 下划线跟文字间距太远，线要贴近文字。
3. 结算遮罩（dim）上下有镂空，没铺满屏幕；把遮罩拉满全屏，不要露出未覆盖区域。

## 允许改动的文件（仅此两个）
- `Assets/Scripts/View/TideWellPreview.cs`
- `Assets/Scripts/View/TideSettleHudView.cs`

## 具体改动

### 1. 下划线尺寸各缩 50%
现有常量（两个文件各一份，必须保持一致）：
- `SettleUnderlineW = 210f` → **`105f`**
- `SettleUnderlineH = 28f` → **`14f`**
- `SettleUnderlineOffY = 3f` 暂保留，随第 2 点贴字结果微调。

### 2. 下划线贴近文字
现状：标签 Rect 占满整个按钮（高 120），文字 MiddleCenter 居中，下划线锚在标签 Rect 底边，导致线悬空在文字下方较远。
- 目标：两条下划线紧贴各自文字正下方，线与字之间留约 **4~6 设计 px** 间距，两条线口径一致。
- 允许做法（择优，不破坏现有锚点体系）：收窄标签 Rect 高度使其贴合文字并在按钮内垂直居中，使下划线随矩形底边贴近文字；或相应调整下划线相对标签的锚定/偏移。
- 两条线在各自按钮内水平居中（x=0），按钮仍为 X=-170 / +170 对称，线等宽等高。

### 3. 遮罩铺满全屏（去镂空）
- 根节点遮罩 Image 就是 `TideSettleHud` 根对象自身的 Image（Prefab 内无独立 dim 子节点；BuildCode 里 `root.AddComponent<Image>()`）。
- 参照同项目三选一弹窗 `TidePickHudView.cs` / 局内 HUD 的做法：对遮罩 RectTransform 调用 `UiSafeArea.StretchToScreen(dimRt)`，把遮罩拉到画布根全屏。
  - `TideWellPreview.cs` 的 `ApplySettleHudLayout`（运行覆盖 Prefab 路径）：定位根对象自身 Image（`hud.GetComponent<Image>()`），调 `UiSafeArea.StretchToScreen`。
  - `TideSettleHudView.cs` 的 `BuildCode`（兜底路径）：构建遮罩后同样补 `UiSafeArea.StretchToScreen(dimRt)`。
- 确认遮罩在最底层（最先渲染）：局内背景/圆点/鱼群被压在遮罩之下，不要让背景元素盖到遮罩上面。
- 遮罩颜色沿用 `UiSlices.ModalDim`，不要改颜色/透明度数值。

## 严禁
- 不改 Prefab 序列化值（运行时代码覆盖）；不动标题「结算」、两侧花边、分数文字、按钮位置/字号/字体/颜色、广告逻辑、音效、动画、存档。
- 不重构无关代码，不顺手扩展；不动生物/事件图鉴与其他界面。

## 验收
1. 两条下划线 105×14、等高等宽、紧贴文字下方；左右按钮对称；遮罩铺满全屏、上下无镂空。
2. `Assembly-CSharp.csproj` **0 error CS**；存量豁免：`TideWellPreview.cs` CS0162 / CS0414×3 / CS0649×7、`WxEditor` CS0414×1，不新增 warning。
3. 在 `Docs/工程工作记录.md` 追加一条：2026-12-10 + 结算下划线缩 50%、贴字、遮罩铺满去镂空 + 涉及文件 + 验证状态（编译 0 error）。
4. 不提交 git、不进 Play 截图、不打包；UI/真机观感由用户自行验收。
