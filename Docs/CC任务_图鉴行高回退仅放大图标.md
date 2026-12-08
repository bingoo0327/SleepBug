# CC 任务 · 图鉴行高回退、只放大图标（修正上一版）

## 背景

上一版把图标 194 + 行高 210 一起放大，用户不接受行高变化。本版：**行高回退到 124，只放大图标**。

几何依据（照做，不要自行改数）：

- 遮罩 `T_CodexMask_*.png` 内容只占 256 的 82%（上下各约 9% 留白）。
- 行高 124 时，quad 取 **148**，线稿实际高度 = 148 × 0.82 ≈ 121，正好铺满 124 的行高，四边留白把"出血"吃掉，不会压到相邻行。
- quad 再大（如 194）线稿就会超出 124 行、压住上下行，所以取 148。

工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 一、`Assets/Scripts/View/MorphShopPanel.cs` → `BuildListRowHierarchy`

| 项 | 当前值 | 改为 |
|---|---|---|
| rowH | `D(210f)` | `D(124f)` |
| Icon size | `Ds(194f,194f)` | `Ds(148f,148f)` |
| Icon pos | `(D(105f), 0f)` | `(D(80f), 0f)`（左 6 + 148/2 = 80，pivot 中心不变） |
| textL | `D(210f)` | `D(160f)` |
| Name | `Ds(92f,26f)` @ `-D(16f)` | `Ds(84f,26f)` @ `-D(16f)` |
| Desc | `Ds(92f,56f)` @ `-D(46f)` | `Ds(84f,54f)` @ `-D(44f)` |
| Action | `Ds(56f,30f)` @ `(-D(8f), -D(70f))` | `Ds(52f,28f)` @ `(-D(6f), 0f)` |
| Divider | `D(290f)` | 不变 |

## 二、`Assets/Scripts/View/MorphShopListRowView.cs`

`ApplyBioLayout()` 同步同一组数值：

- `left = D(160f)`
- Icon：`anchoredPosition = (D(80), 0)`、`sizeDelta = Ds(148,148)`、`pivot (0.5,0.5)`
- Name：`(left, -D(16))`、`Ds(84,26)`、字号 18
- Desc：`(left, -D(44))`、`Ds(84,54)`、字号 12
- Action：`anchoredPosition = (-D(6), 0)`、`Ds(52,28)`、字号 16
- Divider 290 保持

`BindBio` 行高：`SetRowHeight(UiSlices.D(210f))` → **`D(124f)`**

摆动（`wobbleAmp 15` / `wobbleHz 0.22` / `Update` / 相位绑定）**全部保留**，不要动。

## 三、验收

1. 编译 0 error（`Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳刷新、`Editor.log` 无 `error CS`）。
2. `Docs/工程工作记录.md` 追加：

```
## 2026-12-03 图鉴行高回退 124、仅图标放大到 148
- 文件：MorphShopPanel.cs / MorphShopListRowView.cs
- 要点：rowH 210→124；图标 194→148（线稿≈121，占满 124 行高，四边留白吃掉出血）；图标 x 位置 105→80；textL 210→160；名称 92→84；描述 92×56@-46 → 84×54@-44；按钮 56×30@(-8,-70) → 52×28@(-6,0)；摆动参数保留
- 验证：编译 0 error；未进 Play，UI 由用户在游戏内验收
```

3. 不进 Play、不截图。

## 四、禁止

- 不改页签字号/字重、不改 ModalDim、不改 shader/材质/遮罩贴图。
- 不改事件图鉴。
- 不做本文件以外的改动。
