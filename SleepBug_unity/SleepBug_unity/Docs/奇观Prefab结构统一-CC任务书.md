把奇观 Prefab 的变换结构统一，并让运行时按包围盒自动对齐底边。改两处：30 个 Prefab 的 YAML + WonderSilhouetteField.cs 的 Prefab 分支。

一、Prefab 资产（Assets\Resources\Wonders\Prefab\wonder_*.prefab，30 个）
1. 根节点 Transform（m_Father: 0）：localPosition 改 (0,0,0)，localRotation 改 (0,0,0,1)（m_LocalEulerAnglesHint 保持 0），localScale 改 (1,1,1)。
2. 子节点 layer_body Transform（m_Father ≠ 0）：localPosition 改 (0,0,0)（去掉原来的 y=1.95），localRotation 改 (0,0,0,1)，localScale 改 {x: 5, y: 5, z: 1}。
3. 其它字段（m_Children、MeshFilter、MeshRenderer、材质引用、GameObject 名、layer 等）一律不动，不新增/删除节点。
4. 依据：游戏里只有根节点的 Y 会随角色/镜头变化，X/Z 恒为 0；所以资产层面 X/Z 归零、根缩放 1，图面统一 5×5（Z 1）。

二、运行时（Assets\Scripts\View\WonderSilhouetteField.cs，BuildPrefabInternal）
1. 现在图层轴心从「底边」变成了「中心」（layer_body 位置归零），原来的 `pos.y = jelly.y - yBelow` 会让剪影整体下坠约一个半高，必须改成按包围盒自动对齐底边。
2. 具体流程：
   a. 实例化后置 `go.transform.localScale = Vector3.one`、`go.transform.rotation = Quaternion.identity`；
   b. 读一次包围盒求高度 H（GetComponentsInChildren<Renderer>(true) + Encapsulate）；
   c. `go.transform.localScale = Vector3.one * (3.9f / H)`（保持游戏内统一高度 3.9；Prefab 内部 5 会被缩到 0.78，这是有意为之）；
   d. 先设 position 为 (jelly.x + xOff, jelly.y - yBelow, jelly.z + zBehind)；
   e. 再读一次缩放后的 world bounds，按 `go.transform.position += Vector3.up * ((jelly.y - yBelow) - bNow.min.y)` 把底边精确对齐到 jelly.y - yBelow；
   f. H <= 1e-4 时跳过缩放与对齐，打 LogWarning。
3. xOff / zBehind / flip 的随机逻辑保持不变；yBelow 正式流程仍 2.2–3.6、preview 1.0–2.0。
4. 透明渐入（逐 renderer 复制材质 + _Opacity 1.4s smoothstep）、OnDestroy 释放材质保持不变。
5. 2D 兜底分支不动。

三、校验
1. 30 个 Prefab 回读：根节点 pos (0,0,0)/rot 0/scale (1,1,1)；layer_body pos (0,0,0)/rot 0/scale (5,5,1)；全部一致，无例外。
2. 场景 md5 不得变化（当前 33977fdc354e1b67415438432460d95d）。
3. 编译 0 error（Console error 0）。

四、记录
在 Docs\工程工作记录.md 的 2026-12-02「奇观登场演出同步」条目里补一段：Prefab 变换结构统一——根节点 (0,0,0)/rot 0/scale 1，layer_body (0,0,0)/rot 0/scale (5,5,1)；运行时改为按缩放后包围盒把底边对齐到 jelly.y - yBelow，并仍归一化到 3.9。不新增条目。

五、回报
- 改了多少个 Prefab、回读样例 3 个与是否全部一致
- 场景 md5 前后
- 运行时对齐写法
- 编译与 Console error 数
