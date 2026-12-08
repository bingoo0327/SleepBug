# CC 任务 · 修正图鉴图标尺寸（prefab 覆盖问题）

## 现象与根因（已确诊，不用再排查）

实机截图：文字按新数值（textL 124、18 号）生效了，但图标仍是旧的小尺寸（约 60），导致图标与文字之间空出一大块，图标也明显偏小。

根因：`MorphShopPanel.CacheRowPrefab()` 会加载 `Resources/UI/Prefabs/MorphShopListRow.prefab`（该文件确实存在），`SpawnRow()` 优先用 prefab 实例化，于是 `BuildListRowHierarchy()` 的图标尺寸/位置**根本不执行**；上一轮只在 `ApplyBioLayout()` 里补了文字、按钮、分隔线的运行时兜底，**漏了图标**。

遮罩本身没问题：`T_CodexMask_ShuiMu.png` 内容边界 23..233（占 256 的 82%），图标放大到 108 后线稿占位约 88，正常。

工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 唯一改动：`Assets/Scripts/View/MorphShopListRowView.cs` → `ApplyBioLayout()`

在该方法**最前面**（`float left = UiSlices.D(124f);` 之前或紧接其后）加上图标运行时归一化，覆盖 prefab 里的旧尺寸：

```csharp
// 图标尺寸/位置兜底：prefab 行也要吃到 108 的新尺寸
if (root != null)
{
    var iconTf = root.Find("Icon") as RectTransform;
    if (iconTf != null)
    {
        iconTf.anchorMin = new Vector2(0f, 0.5f);
        iconTf.anchorMax = new Vector2(0f, 0.5f);
        iconTf.pivot = new Vector2(0f, 0.5f);
        iconTf.anchoredPosition = new Vector2(UiSlices.D(10f), 0f);
        iconTf.sizeDelta = UiSlices.Ds(108f, 108f);
    }
}
```

注意：

- 只动 `Icon` 这个 RectTransform；`Icon/Face` 用 `Stretch` 铺满父级，尺寸会自动跟随，不要另设。
- 不要改 `BuildListRowHierarchy()`，不要删/改 prefab 文件。
- 不要改字号、颜色、行高、textL、按钮、分隔线（上一轮已定稿）。

## 验收

1. Unity 编译 0 error（确认 `Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳刷新，Editor.log 无 `error CS`）。
2. 在 `Docs/工程工作记录.md` 末尾追加一条：

```
## 2026-12-03 图鉴图标尺寸修正（prefab 覆盖兜底）
- 文件：MorphShopListRowView.cs
- 根因：运行时走 Resources/UI/Prefabs/MorphShopListRow.prefab，BuildListRowHierarchy 的图标尺寸不生效，仍为旧尺寸约 60
- 修复：ApplyBioLayout 里对 root/Icon 的 anchor/pivot/anchoredPosition(10,0)/sizeDelta(108,108) 做运行时归一化
- 验证：编译 0 error；未进 Play，UI 由用户在游戏内验收
```

3. 不进 Play、不截图。
