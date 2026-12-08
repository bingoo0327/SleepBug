统一全部奇观登场剪影的世界尺寸为 3.9（不再按等级/五档变化），只改 Assets\Scripts\View\WonderSilhouetteField.cs。

一、Prefab 分支（BuildPrefabInternal）
1. 删掉现在的 `go.transform.localScale = Vector3.one * (5.0f / 3.6f);`。
2. 改为「按实际包围盒归一化」：先把 `go.transform.localScale = Vector3.one`，取 `go.GetComponentsInChildren<Renderer>(true)`，用 Bounds Encapsulate 求整体 b.size.y；若 b.size.y > 1e-4，则 `go.transform.localScale = Vector3.one * (3.9f / b.size.y)`，否则跳过缩放并打一条 Debug.LogWarning。
3. 位置逻辑保持现状：底边锚定 `pos.y = jelly.y - yBelow`，yBelow 正式流程 Random.Range(2.2f, 3.6f)、preview 1.0–2.0；x/z 偏移与翻转不动。
4. 透明渐入逻辑（逐 renderer 复制材质 + _Opacity 1.4s smoothstep）保持不动。

二、2D 兜底分支（CreateInternal）
1. `float size = 5.0f - (entry.Level - 1) * 0.5f;` 改成 `float size = 3.9f;`（所有等级同一尺寸）。
2. previewNear 的 `Mathf.Max(size, 2.8f)` 保留但等于 3.9，不额外放大。
3. 其余（颜色、yBelow、渐入 tint）不动。

三、不改动
- 30 个 Prefab 文件本身不改，五档 localScale 原样保留；统一发生在运行时。
- 不改材质、不改 WonderDirector。

四、收尾
1. 编译 0 error（Unity MCP refresh），不进 Play、不截图。
2. 更新 Docs\工程工作记录.md 里 2026-12-02「奇观登场演出同步」那一条：尺寸段改为「统一 3.9（运行时按包围盒归一化，原 Prefab 五档 1.6/2.1/2.6/3.1/3.6 全部抹平；先前的 5.0/3.6 比例放大方案作废）」，并在同段说明：位置底边锚定与 yBelow 2.2–3.6 未变。不要新增条目。
3. 回报：归一化写法、3.9 对应的实际缩放换算、编译结果。
