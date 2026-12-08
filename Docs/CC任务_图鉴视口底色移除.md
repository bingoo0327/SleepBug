# CC 任务：去掉图鉴列表视口 ListViewport 的底色

日期：2026-12-03
执行者：CC（deepseek-flash）

## 需求

上一版把 `ListViewport` 的 `Image` 底色改成了黑色 85%，用户看过后不要这块底色了。改成**完全透明**：`RGBA = (0, 0, 0, 0)`，即无任何底色。

## 改动范围（两处必须同步）

1. `SleepBug_unity/Assets/Scripts/View/MorphShopPanel.cs` 第 195 行
   - `vpHit.color = new Color(0f, 0f, 0f, 0.85f);` → `new Color(0f, 0f, 0f, 0f);`

2. `SleepBug_unity/Assets/Resources/UI/Prefabs/MorphShopContent.prefab`
   - `ListViewport` 的 `Image` 组件（`!u!114 &5464731809463472326`，GameObject `5661090327945403605`）：
   - `m_Color: {r: 0, g: 0, b: 0, a: 0.85}` → `m_Color: {r: 0, g: 0, b: 0, a: 0}`

## 硬约束

- **必须保留这个 Image 组件本身，不要删组件、不要删 GameObject**：它是 ScrollRect 的拖动热区，删了列表就拖不动。
- 保留 `m_RaycastTarget: 1`、`m_Sprite: {fileID: 0}`、`RectMask2D`、`ScrollRect` 全部参数。
- 不动 ListViewport 的 RectTransform、`List` 节点、`Card_*` 卡片、卡片材质、字号、行高。
- 不动 `UiSlices.ModalDim` 与其它弹窗遮罩。
- 不改 `MorphShopListRow.prefab`。

## 验收

1. `Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳刷新，`Editor.log` 内 `error CS` = 0。
2. 回读确认：prefab 该 Image 块为 `m_Color: {r: 0, g: 0, b: 0, a: 0}`；`MorphShopPanel.cs` 第 195 行为 `new Color(0f, 0f, 0f, 0f)`；prefab 内不再有 `a: 0.85` 的残留。
3. `Docs/工程工作记录.md` 追加一条 2026-12-03 记录：主题「图鉴 ListViewport 底色移除（透明度归零）」+ 涉及文件 + 要点（保留 Image 组件作为 ScrollRect 热区，仅颜色归零；代码与 prefab 双改）+ 验证状态。
