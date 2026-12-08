# CC 任务：图鉴列表视口 ListViewport 的 Image 颜色改黑

日期：2026-12-03
执行者：CC（deepseek-flash）

## 需求

图鉴（形态商城）列表区根节点 `ListViewport` 上的 `Image` 组件，`Color` 目前是 `(1,1,1,0.01)`（几乎透明的白）。改成**黑色**：`RGBA = (0, 0, 0, 0.85)`，即纯黑 + 与弹窗遮罩同档的 85% 不透明度，让列表背后压出一块深色底。

## 改动范围（两处必须同步，缺一不可）

1. `SleepBug_unity/Assets/Scripts/View/MorphShopPanel.cs` 第 195 行
   - `vpHit.color = new Color(1f, 1f, 1f, 0.01f);` → `new Color(0f, 0f, 0f, 0.85f);`

2. `SleepBug_unity/Assets/Resources/UI/Prefabs/MorphShopContent.prefab`
   - `ListViewport` 节点的 `Image` 组件（`m_GameObject: {fileID: 5661090327945403605}` 的 `!u!114 &5464731809463472326` 块）里：
   - `m_Color: {r: 1, g: 1, b: 1, a: 0.01}` → `m_Color: {r: 0, g: 0, b: 0, a: 0.85}`
   - **prefab 是实际生效路径**（内容走 prefab 实例化，代码里的层级构建不执行），所以这一处必须改，只改 C# 不会生效。

## 硬约束

- 只改颜色四个数，不动 `m_Sprite`（保持 fileID 0）、`m_RaycastTarget`（保持 1）、`RectMask2D`、`ScrollRect` 任何参数。
- 不动 ListViewport 的 RectTransform（anchor / offset / pivot 全部保持）。
- 不动 `List` 节点及其 `Card_*` 卡片，不动卡片材质、行高、图标、字号。
- 不动 `UiSlices.ModalDim` 和其它弹窗遮罩。
- 不要顺手改 `MorphShopListRow.prefab`。

## 验收

1. `Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳刷新，`Editor.log` 内 `error CS` = 0。
2. 回读 `MorphShopContent.prefab`，确认该 Image 块为 `m_Color: {r: 0, g: 0, b: 0, a: 0.85}`；`MorphShopPanel.cs` 第 195 行为 `new Color(0f, 0f, 0f, 0.85f)`。
3. `Docs/工程工作记录.md` 追加一条 2026-12-03 记录：主题「图鉴 ListViewport 底色改黑」+ 涉及文件 + 要点（代码与 prefab 双改，防 prefab 覆盖）+ 验证状态（编译 0 error，未进 Play）。
