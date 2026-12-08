# CC 续修：启动页「任意点击开上浮」提示 + 下划线再上移，避开 8+ 徽章

## 背景

上一轮已把 EnterHint 中心从 579.6 上移到 555.6（设计稿 390×844，Y 距顶；Prefab `pos.y` −1068.4743）。用户实测：**提示文字连同下方下划线仍然和适龄提示的 8+ 徽章（AgeBadge）重叠**，需要再上移一些。

## 目标

EnterHint 与其子级 Underline 整体再上移，使下划线可视底缘与 AgeBadge 可视边界之间留出 ≥12 设计px 间隙，不再相碰。

## 执行要求

1. **先用 Unity MCP 进 Play 实测** Prefab 生产路径下三者的屏内 Y 边界：EnterHint 文字矩形、Underline 装饰图可视底缘、AgeBadge 徽章可视顶缘（注意徽章 sprite 可能有透明边/光晕，不要只按 RectTransform 矩形判断）。按实测边界定偏移量，不要纯靠矩形数值推算。
2. 上移幅度建议在现有 555.6 基础上再上移 **16–20 设计px**（落到约 536–540）；以实测间隙为准微调。
3. **两条路径同步同量上移**：
   - 代码常量 `EnterHintCenterY`（`BootstrapCover.cs`）；
   - Prefab `EnterHint` 的 `m_AnchoredPosition.y`（参考px = 设计量 × K，K=1.9231）。
4. Underline 是 EnterHint 子级，自动跟随，**不要单独改下划线位置/尺寸/偏移**。
5. 上移后不得挤到上方水母（`JellyViewController.screenY=0.55`）与 Logo；若实测空间不足，回报说明，不要硬塞。

## 不允许改动

- AgeBadge / AgeHint / AdviceTitle / AdviceBody / BottomGroup 的位置、字号、文案、颜色一律不动；
- 不改水母、Logo、相机 pitch/distance、玩法、音效、存档；
- 不改其它界面；不保存编辑器场景；不提交 git；不进 Play 截图交付。

## 允许改动文件

- `Assets/Scripts/View/BootstrapCover.cs`
- `Assets/Resources/UI/Prefabs/BootstrapCover.prefab`（仅 EnterHint `pos.y`）

## 验收标准

1. 编译 0 error CS、0 新增 warning CS（存量豁免 TideWellPreview CS0162、CS0414×3）。
2. 回读确认两条路径 EnterHint 中心/`pos.y` 已同步上移，下划线仍为其子级。
3. `Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳新于本轮改动源码。
4. 在 `Docs/工程工作记录.md` 文件尾部追加本轮条目（2026-12-07，CC 执行，标题/涉及文件/要点/验证状态），保持 UTF-8 BOM；认准 `工程工作记录.md`，勿碰 `Docs/深海弹珠工作记录.md`。

## 回报格式

- 实测三者屏内 Y 边界；最终 EnterHint 中心（代码路径）与 Prefab `pos.y`；上移设计px 量；编译结果（error/warning 计数与 CS 编号）；遗留观察项。
