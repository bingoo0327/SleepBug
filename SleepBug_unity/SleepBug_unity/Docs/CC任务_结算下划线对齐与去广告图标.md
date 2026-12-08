# CC 任务：结算页「确定」下划线对齐双倍 + 移除双倍旁广告小电视图标

日期：2026-12-07
目标目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
允许改动的文件（**只这两个**，其它一律不动）：

1. `Assets\Scripts\View\TideWellPreview.cs`（Prefab 运行时布局 / 补图标路径）
2. `Assets\Scripts\View\TideSettleHudView.cs`（`BuildCode` 兜底生成路径）

> 背景：结算 HUD 运行时优先 `Resources/UI/Prefabs/TideSettleHud.prefab`，Prefab 缺失才走 `TideSettleHudView.BuildCode`。两条路径都要改到，行为一致。

---

## 一、需求（用户已拍板）

截图为潮涌井结算页：左下「确定」、右下「看广告双倍」。

1. **「确定」下方下划线尺寸对齐旁边「看广告双倍」那条**：当前两条下划线宽度各按自身文字 `preferredWidth` 计算，「确定」两字偏短，线明显比双倍那条短。改为两条下划线**等宽**（宽度以双倍文字 `preferredWidth` 为基准），高度、纵向偏移、花纹 Sprite 保持现有口径不变。
2. **去掉「看广告双倍」右侧的白色小电视图标**（AdIcon，复古电视白色剪影）：不再创建/显示该图标；同时收回原先为图标预留的右侧空隙，让双倍文字在按钮内居中，与「确定」对称。

---

## 二、逐条实现要求

### 1. 下划线等宽

**现状口径**（两处一致）：
- 高度 `UiSlices.D(22f)`，纵向偏移 `-UiSlices.D(3f)`；花纹图 `S_OrnDepth`，`preserveAspect`。
- 宽度：旧逻辑 `line.sizeDelta = new Vector2(label.preferredWidth, UiSlices.D(22f))`，两条各自算。

**改为**：
- 先取双倍文字 `doubleText.preferredWidth` 作为统一宽度 `sharedW`（`> 1f` 才采用，否则保留原值）。
- 「确定」下划线与「双倍」下划线宽度都用 `sharedW`；高度仍 `UiSlices.D(22f)`，偏移仍 `-UiSlices.D(3f)`。
- 落点：
  - `TideWellPreview.ApplySettleHudLayout`（约 L2235–2258）：先算 `doubleText` 的 `preferredWidth`，再分别赋给 Confirm/Double 两条 `Underline`。
  - `TideSettleHudView.BuildCode`（约 L131–137）：同样先取 `doubleLabel.preferredWidth`，两条线统一宽度。
- 不要改字号（52）、不要改按钮位置/尺寸、不要换花纹 Sprite。

### 2. 移除广告小电视图标

- **不再创建 AdIcon**：
  - `TideSettleHudView.BuildCode`：删除 L139–148 那段 `UiSlices.NewImage(doubleRt, "AdIcon", UiSlices.IconAd, …)` 图标创建；`view.adIcon = null`（L167 附近）。
  - `TideWellPreview.EnsureSettleAdIcon`（约 L2320–2340）：删除 `existing = btnRt.Find("AdIcon")` 查找与 `UiSlices.NewImage(...)` 创建分支；`hud.adIcon = null`。方法本身保留（仍负责双倍文字对齐与下划线），只是不再碰图标。
- **收回图标留边，文字与「确定」左右对称居中**：双倍文字原先 `offsetMin.x=10f / offsetMax.x=-76f` 为图标让位；去掉图标后两侧边距都归零，与 `MakeOpenBtn` 里确定标签的左右 0 对齐：
  - `TideSettleHudView.BuildCode`：`doubleLabelRt.offsetMin.x` 由 `10f` 改 `0f`；`offsetMax` 由 `new Vector2(-76f, 0f)` 改 `new Vector2(0f, 0f)`。
  - `TideWellPreview.EnsureSettleAdIcon`：`label.rectTransform.offsetMin.x` 由 `10f` 改 `0f`；`offsetMax` 由 `new Vector2(-76f, top)` 改 `new Vector2(0f, top)`。
- **保留 `adIcon` 字段与既有 null 保护**：`TideSettleHudView.adIcon` 字段不要删；`ShowSettlePanel`（约 L3349–3353）、广告失败（L3545–3546）、翻转结束（L3587–3588）三处 `if (...adIcon != null) { SetActive(...) }` 保留即可——`adIcon` 恒为 null 时分支不进入，不报错。不要顺手清理这些分支，避免连锁改动。
- 不要动其它界面（门帘体力、形态商店、三选一）里的 AdIcon，本次只改结算页。

### 3. 不要碰的地方

- 双倍领取逻辑、广告调用、翻转演出、计分封顶、「已双倍」文案、按钮 interactable 锁定，全部不动。
- 结算标题/花边/水滴/分数/底角花边、局内 HUD、主玩法、存档，不动。
- 不重构无关代码，不改命名风格，不动无关空行与格式化；不修改 Prefab 文件本体（运行时布局在代码里改）。

---

## 三、验收标准（缺一项不算完成）

1. 编译 0 error（Editor；微信 WebGL 兼容，不引入新 API）。
2. 结算页：「确定」与「看广告双倍」两道花纹下划线**等宽、等高、同偏移**；双倍右侧**无小电视图标**，双倍文字水平居中、与确定基线对齐。
3. `EnsureSettleAdIcon` / `BuildCode` 不再生成名为 `AdIcon` 的节点；`hud.adIcon` 为 null，三处既有 `!= null` 分支不报错。
4. 看完广告翻转成「已双倍」流程正常；重开一局进结算，不残留图标、不留右侧 76 空隙。
5. 控制台无新增 error / exception。
6. 输出：列出改动方法与关键代码块（旧 → 新），说明编译风险；**不进 Play、不截图**（画面验收由用户本人在游戏内做）。
