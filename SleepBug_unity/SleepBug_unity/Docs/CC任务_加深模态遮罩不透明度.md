# CC 任务：加深模态弹窗全屏遮罩不透明度

日期：2026-12-07
目标目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
允许改动的文件（**只这一个**）：

- `Assets\Scripts\View\UiSlices.cs`

---

## 一、背景

潮涌井技能升级确认弹窗（如「分裂泡 Lv1→Lv2」）背后的全屏遮罩偏透，海底垃圾 / 白点残影透上来，与前景标题、对比数值、按钮混在一起。该遮罩取全局常量 `UiSlices.ModalDim`，被以下 6 处复用：

- `UiModalShell.cs:175`、`UiModalShell.cs:377`（技能库 / 商店 / 图鉴等五屏共用外框）
- `TideWellPreview.cs:2416`（潮涌井模态层）
- `TidePickHudView.cs:47`（选球 HUD）
- `TideSettleHudView.cs:49`（结算 HUD）

改这一处常量，6 处自动生效，**不要逐文件另写颜色**。

## 二、改动内容

### 1. 加深 `ModalDim`

现状（L28）：

```csharp
public static readonly Color ModalDim = new Color(2f / 255f, 12f / 255f, 22f / 255f, 217f / 255f);
```

改为（近黑深蓝底，不透明度对齐项目既有广告确认窗 0.92 口径）：

```csharp
public static readonly Color ModalDim = new Color(1f / 255f, 6f / 255f, 12f / 255f, 235f / 255f);
```

- alpha：217/255（≈0.851）→ 235/255（≈0.922），压住背景亮色残影。
- RGB：压到 (1, 6, 12)/255，比现状更黑，但保留一点海底冷调，不要改成死黑 (0,0,0)。

### 2. 同步更新上方注释（L26）

注释里旧的 `RGBA 5,15,26,210` 与代码本就不符，一并改为与新值一致：

```csharp
/// 弹窗全屏遮罩色（RGBA 1,6,12,235 ≈ 纯黑 92%）——压住背景残影，前景文字/数值不混。
```

## 三、不许做

- 不改任何引用 `ModalDim` 的文件（`UiModalShell` / `TideWellPreview` / `TidePickHudView` / `TideSettleHudView` 保持原样）。
- 不新增遮罩层、不改 Raycast / Button / 排版 / 字号；不动广告确认窗那两处 `new Color(0,0,0,0.92)`。
- 不重构无关代码、不改 Prefab / 材质；不进 Play、不截图。

## 四、验收标准

1. 仅 `UiSlices.cs` 一个文件被改动；`ModalDim` 新值为 RGB(1,6,12)/255、alpha 235/255，注释同步。
2. 编译 0 error、0 新增 warning；全仓仍只有这一处定义遮罩色常量。
3. 输出：改动前后颜色值对照、受影响的 6 处引用清单、编译风险。
