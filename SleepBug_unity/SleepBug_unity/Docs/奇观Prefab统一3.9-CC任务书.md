把 30 个奇观 Prefab 资产本身的尺寸统一到 3.9，让编辑器里看起来一样大。只改 Assets\Resources\Wonders\Prefab\wonder_*.prefab 的 YAML，不改脚本。

一、现状（已逐个核实，30 个结构完全一致）
- 根 Transform：m_Father = 0，localPosition.y = 0，localScale = (1,1,1)。不要动根节点。
- 子节点 layer_body：m_Father ≠ 0，localPosition.y = 自身缩放的一半（1.8/1.55/1.3/1.05/0.8），localScale = (S,S,1)，S 为 1.6/2.1/2.6/3.1/3.6 五档。根节点原点即底边中心，所以 y 必须等于半高。

二、统一规则（30 个文件逐个执行，只改 layer_body 的 Transform 块）
1. m_LocalPosition 的 y 一律改成 1.95（x、z 保持 0）。
2. m_LocalScale 一律改成 {x: 3.9, y: 3.9, z: 1}。
3. 根节点（m_Father: {fileID: 0}）的 localPosition / localScale 保持原样（本来就是 y=0、scale=1）。
4. 其它字段（m_Children、材质、MeshFilter、MeshRenderer、GameObject 名）一律不动；不要新增/删除节点。

三、校验
1. 改完在 Unity 里 AssetDatabase.Refresh / 重新导入，30 个 Prefab 逐个回读：layer_body localScale.x 必须是 3.9、localPosition.y 必须是 1.95、根节点仍是 (1,1,1) & y=0。
2. 确认 SleepBug_Main 场景没被保存、md5 不变；如果有场景里的 WonderPrefab 实例，让它随 Prefab 更新即可，不要另做改动。
3. 编译 0 error（本次不涉及代码，但刷新后仍需确认 Console error 为 0）。

四、记录
在 Docs\工程工作记录.md 的 2026-12-02「奇观登场演出同步（文字卡与剪影同帧渐入）」条目尺寸段后补一句：Prefab 资产层面也已统一——30 个 wonder_*.prefab 的 layer_body 全部改为 localScale 3.9、localPosition.y 1.95（根节点保持 y=0/scale=1），运行时包围盒归一化因此退化为 ×1.0。不新增条目。

五、回报
- 改了多少个文件、回读结果（举 3 个样例 + 全部是否一致）
- 场景 md5 是否变化
- Console error 数
