# CC 任务 · 图鉴列表行按 B-2 版式重排（2026-12-03）

## 目标

把「图鉴」生物列表行按新版式收紧重排：行高更紧凑、图标不变、文字列变宽、按钮改小并放大字号，同时按状态分色。**只改下面列出的两文件、只改列出的数值，不许重构、不许顺手改别的界面。**

工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

---

## 一、`Assets/Scripts/View/MorphShopPanel.cs` → `BuildListRowHierarchy`

按行号定位，逐项改成：

| 位置 | 现状 | 改为 |
|---|---|---|
| 行 247 `float rowH` | `UiSlices.D(132f)` | `UiSlices.D(124f)` |
| 行 266 图标 anchoredPosition | `(D(10f), D(6f))` | `(D(10f), 0f)` |
| 行 266 图标 size | `Ds(108f,108f)` | 不变 |
| 行 283 `float textL` | `D(118f)` | `D(124f)` |
| 行 284-285 Name | 字号 16，`(textL, -D(14f))`，`Ds(80f,28f)` | 字号 **18**，`(textL, -D(28f))`，`Ds(114f,26f)` |
| 行 288-289 Desc | 字号 12，`(textL, -D(46f))`，`Ds(80f,60f)` | 字号 **12 不变**，`(textL, -D(56f))`，`Ds(114f,48f)` |
| 行 307 Action 尺寸 | `Ds(100f,48f)` 位置 `(-D(14f), 0f)` | `Ds(56f,30f)` 位置 `(-D(8f), 0f)` |
| 行 315-316 ActionLabel | 字号 14，`Ds(96f,28f)`，anchor `(0.5f,0.55f)` | 字号 **16**，`Ds(52f,26f)`，anchor `(0.5f,0.5f)` |
| 行 323 Divider 宽 | `D(300f)` | `D(290f)` |

PowerShell 里注意：本任务文档用 `#` 开头，CC 请直接按行号读源码确认，别把 `#` 写进命令行。

## 二、`Assets/Scripts/View/MorphShopListRowView.cs`

### 2.1 运行时兜底（重要：有 prefab 时 BuildListRowHierarchy 不生效）

`ApplyBioLayout()`（行 271 起）改成：

```csharp
float left = UiSlices.D(124f);
// Name
rt.anchoredPosition = new Vector2(left, -UiSlices.D(28f));
rt.sizeDelta = new Vector2(UiSlices.D(114f), UiSlices.D(26f));
nameText.fontSize = Mathf.RoundToInt(UiSlices.D(18f));
// Desc
rt.anchoredPosition = new Vector2(left, -UiSlices.D(56f));
rt.sizeDelta = new Vector2(UiSlices.D(114f), UiSlices.D(48f));
descText.fontSize = Mathf.RoundToInt(UiSlices.D(12f));
```

并在 `ApplyBioLayout()` 末尾补：

```csharp
// Action 尺寸/字号（prefab 行也保证生效）
if (actionRoot != null)
{
    var art = actionRoot.transform as RectTransform;
    if (art != null) art.sizeDelta = UiSlices.Ds(56f, 30f);
}
if (actionLabel != null) actionLabel.fontSize = Mathf.RoundToInt(UiSlices.D(16f));

// 分隔线居中收窄
if (root != null)
{
    var div = root.Find("Divider");
    if (div != null)
    {
        var drt = div as RectTransform;
        if (drt != null) drt.sizeDelta = new Vector2(UiSlices.D(290f), drt.sizeDelta.y);
    }
}
```

注意：`actionRoot` 的 anchoredPosition 保持 `(-D(8f), 0f)`，也要在 `ApplyBioLayout()` 里同步设一次（prefab 兜底）。

### 2.2 行高

行 57 `SetRowHeight(UiSlices.D(132f))` → `SetRowHeight(UiSlices.D(124f))`

### 2.3 状态配色（行 41-43）

```csharp
static readonly Color ActionEquipped = new Color(0.55f, 0.93f, 1f, 1f);      // 使用中：亮青蓝
static readonly Color ActionOn       = new Color(0.98f, 0.99f, 1f, 0.96f);   // 可装备：白
static readonly Color ActionOff      = new Color(0.52f, 0.56f, 0.62f, 0.55f); // 未解锁：灰
```

不要改 NameOn / DescOn / StatusOn 等其它颜色。

---

## 三、验收

1. Unity 编译 0 error（看 `Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳更新，Editor.log 无 CS 报错）。
2. 在 `Docs/工程工作记录.md` 末尾追加一条：

```
## 2026-12-03 图鉴列表行按 B-2 版式重排
- 文件：MorphShopPanel.cs / MorphShopListRowView.cs
- 要点：行高 132→124；图标 108 不变、偏移 y 6→0；textL 118→124；名称 80×28/16 → 114×26/18；描述 80×60 → 114×48/12；按钮 100×48 → 56×30、字号 14→16；分隔线 300→290；状态色改为 白(可装备)/亮蓝(使用中)/灰(未解锁)
- 验证：编译 0 error；未进 Play，UI 由用户在游戏内验收
```

3. 不要进 Play，不要截图。

## 四、禁止

- 不改 `UiModalShell`（页签字号在共享 shell 里，牵动所有弹窗）。
- 不改事件图鉴（`ApplyEventLayout`、`RefreshEventDesc`、`BindEvent`）。
- 不改材质、shader、遮罩。
- 不动行前缀/资源路径/命名。
