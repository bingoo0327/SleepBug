# CC 任务 · 设置齿轮加「设置」文字 + 水滴/潮涌数字统一思源宋体

- 日期：2026-12-07
- 工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 一、已核实的现状（不要重复调研）

1. 全局字体 `DepthHUD.UiFont` / `UiFontBold` 都加载 `Resources/Font/SourceHanSerifSC-Heavy.ttf`；运行时用 `NewText()` 创建的文本已经是宋体。
2. **但主 HUD 走的是 prefab 路径**（`Resources/UI/Prefabs/DepthHUD.prefab`），其中 `DropCount`、`Stamina` 两个文本烘焙的仍是 `NotoSansSC-Medium.otf`（guid `3305a7b3a64a430ab90cec96bad334a6`），运行时只刷新 `.text`，没有重设字体 → 水滴数字、潮涌井体力数字还是无衬线。
3. 潮涌井面板 `Resources/UI/Prefabs/TideWellContent.prefab` 的 `Stamina`（「体力  5/5」）同样是 Noto Medium，`TideCurtainPanel.RefreshLabels()` 只改文字。
4. 设置齿轮 `GearBtn`（`DepthHUD.MakeGearButton`）只有图标，没有文字标签；底栏另两个入口（潮涌井、水滴）在 `MakeBottomLabel` 里已经有 14 号、`BottomLabelY = 782.7` 的下方文字。
5. prefab 路径下 `MakeGearButton` / `MakeDropChip` 不会执行，所以新增节点与字体修正都必须放在 `DepthHUD.ApplyView()`（prefab 与代码兜底两条路径都会走它）。

## 二、改动清单（只允许改这两个文件）

### 文件 1：`Assets/Scripts/View/DepthHUD.cs`

#### 1) 新增公共字体工具（放在 `NewText` 附近，public static）

```csharp
    /// <summary>把已存在的 Text 统一到思源宋体（单字重，不叠伪粗）。
    /// 用途：prefab 里烘焙了 NotoSansSC 的文本，运行时改字体不改字号/颜色/对齐。</summary>
    public static void ApplyUiFont(Text t)
    {
        if (t == null) return;
        if (UiFontBold != null) t.font = UiFontBold;
        else if (UiFont != null) t.font = UiFont;
        t.fontStyle = FontStyle.Normal;
    }
```

#### 2) `ApplyView()` 末尾补字体与设置文字

在 `ApplyView` 结束前（`_msRoot` 隐藏那几行之后）加：

```csharp
        // prefab 烘焙的是 NotoSansSC：水滴数字 / 潮涌井体力数字统一改思源宋体
        ApplyUiFont(_drops);
        ApplyUiFont(_wellStamina);
        EnsureGearLabel();
```

#### 3) 新增 `EnsureGearLabel()`

要求：
- 幂等：先 `transform.Find("GearLabel")`，已存在则只确保字体与文案，不重复创建。
- 父节点用 `_canvas.transform`（不要挂到 `GearBtn` 下，保证和另外两个标签同一行）。
- 位置/尺寸与 `MakeBottomLabel` 完全一致：`PlaceCenter(rt, 390f - GearCenterX, BottomLabelY, 96f, 22f, fromRight: true)`。
- 字号 `Mathf.RoundToInt(UiSlices.D(BottomLabelSize))`（14 设计像素），`FontStyle.Bold`，`TextAnchor.MiddleCenter`。
- 颜色与底栏其它标签一致：`new Color(0.91f, 0.957f, 1f, 0.95f)`。
- `raycastTarget = false`，`text = "设置"`。
- 用 `NewText(...)` 创建即可（它已经处理字体）。

#### 4) 代码兜底路径（`MakeGearButton`）不用加文字

`ApplyView` 的 `EnsureGearLabel()` 已覆盖两条路径，避免重复。

### 文件 2：`Assets/Scripts/View/TideCurtainPanel.cs`

`WireContent(TideWellContentView c)` 内（拿到 `c` 判空之后）加一行：

```csharp
        // 面板体力数字统一思源宋体（prefab 烘焙的是 NotoSansSC）
        DepthHUD.ApplyUiFont(c.staminaText);
```

`RefreshLabels()` 不要动，字体设一次即可。

## 三、明确不改

- **不要改 prefab 文件**（不改 `DepthHUD.prefab` / `TideWellContent.prefab` 里的 font 引用），全部走运行时代码。
- 不要动深度大数字 `Depth`、右侧百分比 `Pct`、里程碑旧节点（本轮未被点名）。
- 不要改字号、颜色、锚点、间距、点击热区、`SetTideWellVisible` 逻辑。
- 不要动其它面板（图鉴/设置面板/技能库）。

## 四、验收

1. 编译 0 条 `error CS`。
2. 自检：`ApplyUiFont` 为 public static；`ApplyView` 里确实调用；`GearLabel` 只创建一次；`TideCurtainPanel.WireContent` 有调用。
3. 在 `I:\NewWork2026\SleepBug\SleepBug_unity\项目文档\17-工程工作记录.md` 末尾追加一条：
   - `### 2026-12-07（CC，设置齿轮加文字 + 数字字体统一）`
   - `#### 设置齿轮下方加「设置」标签；水滴/潮涌井数字统一思源宋体`
   - `- 涉及文件（改）：DepthHUD.cs、TideCurtainPanel.cs`
   - `- 要点：...`（写清 prefab 实际烘焙的是 NotoSansSC、改用运行时 ApplyUiFont、GearLabel 参数：14 号、y=782.7、右距 57.6、颜色 #E8F4FF@95%、不拦点击）
   - `- 验证状态：...`（0 error、未进 Play、未截图、未提交 git）
4. **不要**进 Play、不要截图、不要 git commit/push。
