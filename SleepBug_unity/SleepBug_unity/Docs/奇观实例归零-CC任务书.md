让运行时生成的奇观实例也符合「X/Z 归零、根缩放 1」：去掉 x/z 随机偏移和 3.9 归一化，只保留 Y 轴变化。只改 Assets\Scripts\View\WonderSilhouetteField.cs。

一、Prefab 分支（BuildPrefabInternal）
1. 删除 `float flip`、`float xOff`、`float zBehind` 三个局部变量及其随机逻辑。
2. 位置改成 `go.transform.position = new Vector3(jelly.x, jelly.y - yBelow, jelly.z);`（X、Z 直接取角色坐标，等于相对偏移 0）。
3. 删除 `go.transform.localScale = Vector3.one * (3.9f / b.size.y)` 这条归一化；根缩放固定 `Vector3.one`（即 1,1,1），实际高度由 Prefab 内层 5×5 决定。
4. 保留「按包围盒把底边对齐」这一段，但改成纯 Y 轴平移：设完位置后重读一次包围盒，`go.transform.position += Vector3.up * ((jelly.y - yBelow) - bn.min.y)`。这样轴心在中心也不会下坠，且不引入 X/Z 变化。
5. 包围盒高度 <= 1e-4 时跳过底边对齐并打 LogWarning（不要回退到别的缩放）。
6. 透明渐入（逐 renderer 复制材质 + _Opacity 1.4s smoothstep）与 OnDestroy 释放材质保持不变。

二、2D 兜底分支（CreateInternal）
1. `float size = 3.9f;` 改成 `float size = 5.0f;`（与 Prefab 内层 5 一致）。
2. 同样去掉 xOff / zBehind / flip 随机：`go.transform.position = new Vector3(jelly.x, jelly.y - yBelow + size * 0.5f, jelly.z);`（Quad 中心锚点，保持底边 = jelly.y - yBelow）。
3. previewNear 的 `Mathf.Max(size, 2.8f)` 保留；其余（tint 渐入、renderQueue）不动。

三、不改动
- 30 个 Prefab 资产（已是 根 0/0/0 + scale 1、layer_body 0/0/0 + scale 5/5/1）。
- yBelow 正式流程仍 2.2–3.6、preview 1.0–2.0；DespawnBelowY、FadeInDur、WonderDirector 均不动。

四、收尾
1. 编译 0 error，不进 Play、不截图。
2. 更新 Docs\工程工作记录.md 2026-12-02「奇观登场演出同步」条目：补充「运行时生成的实例 X/Z 相对角色恒为 0、根缩放 1（不再归一化到 3.9），实际高度由 Prefab 内层 5×5 决定；2D 兜底同步改为 5」；不新增条目。
3. 回报：改动点清单、最终生成的实例位置公式与缩放、编译结果。
