# 奇观 Prefab 尺寸统一为 5 · CC 任务书

> 执行方：Claude Code（deepseek-flash，不允许换模型）
> 工程：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3 / URP）
> 任务书版本：2026-12-03

---

## 0. 背景与目标

原批 30 个奇观 Prefab 的 `layer_body` 子节点统一为：`localScale = (5, 5, 1)`、`localPosition = (0, 0, 0)`。
本轮新增的 49 个 Prefab 误用了旧的分级尺寸公式（L1=3.6 / L2=3.1 / L3=2.6 / L4=2.1 / L5=1.6，位置 y=baseSize/2），与原批不一致。

**目标**：把新增 49 个 Prefab 的 `layer_body` 缩放/位置对齐原批口径——`localScale = (5, 5, 1)`、`localPosition = (0, 0, 0)`；同时改生成器，后续新建条目也固定用 5，不再走分级公式。原批 30 个保持现状不动。

## 1. 现状核对（已由主 Agent 实测）

- 原批 30 个：`layer_body` 全部 `scale=(5,5,1)`、`pos=(0,0,0)`。
- 新增 49 个：`scale` 为 3.6/3.1/2.6/2.1/1.6 之一，`pos.y` 为 1.8/1.55/1.3/1.05 之一，需全部改为 5 / 0。

## 2. 改动白名单（只允许动这些）

1. `Assets/Editor/WonderFadeB.cs`（生成器尺寸公式）
2. 新增 49 个 Prefab（在原文件内只改 `layer_body` 的 Transform 缩放与位置，结构/材质/网格/meta 不动）：

```
sl_rock  sl_net  sl_wreck_s  sl_zhenghe  sl_silverfleet  sl_maryrose  sl_coralglow
dn_rope  dn_container  dn_raft  dn_kursk  dn_lusitania  dn_anchor  dn_icecrystal
tw_cablenet  tw_divebell  tw_plane  tw_blackbeard  tw_bigbone  tw_lighthouse  tw_bermuda
ut_coldseep  ut_sulfur  ut_rig  ut_bismarck  ut_lavadome  ut_glowcrack  ut_titanic
mn_brokenchain  mn_probe  mn_fossilwall  mn_titanchest  mn_cablearray  mn_coldwar  mn_atlantis
ab_sulfide  ab_templesock  ab_seashell  ab_pyramid  ab_columns  ab_leviabone  ab_meteor
sf_buoy  sf_foam  sf_sail  sf_fishfire  sf_mast  sf_islet  sf_homelight
```

3. `Docs/工程工作记录.md`（末尾追加一条）。

**禁止**：改原批 30 个 Prefab 及其 `.meta`；改材质、Shape、UI PNG、shader、`WonderSilhouetteField.cs`、`WonderDirector.cs`、场景、打包配置；改任何 `.meta` 文件；进 Play、截图。

## 3. 任务 A · 生成器 `WonderFadeB.cs` 固定尺寸 5

1. `CreateSingleLayerPrefab`：删除分级 `baseSize = 3.6f - (level-1)*0.5f` 与 `baseY` 公式；固定：
   - `layer.transform.localPosition = Vector3.zero;`
   - `layer.transform.localScale = new Vector3(5f, 5f, 1f);`
2. 该方法不再需要 `level` 参数：同步去掉 `GenerateMissingPrefabs` 里的 `WonderCodex.Find(...)` 等级查找与 `level` 传参；方法签名改为 `CreateSingleLayerPrefab(string id, Material mat, Mesh quad)`。
3. 注释里「L1=3.6 / L2=3.1 / L3=2.6 / L4=2.1 / L5=1.6」改为「固定 5×5，与原批一致」。
4. 其余逻辑（Quad mesh、MeshRenderer、阴影/探针关闭、材质绑定、保存路径）保持不变。

## 4. 任务 B · 既有 49 个 Prefab 就地对齐

对第 2 节清单内 49 个 `Assets/Resources/Wonders/Prefab/wonder_<id>.prefab`：
- 只把 `layer_body` 节点 Transform 的 `m_LocalScale` 改为 `{x: 5, y: 5, z: 1}`，`m_LocalPosition` 改为 `{x: 0, y: 0, z: 0}`。
- 根节点 `wonder_<id>`、子节点名、MeshFilter/Quad、MeshRenderer、材质 guid、`.meta` guid 全部保持不变；除这两行 Transform 值外，文件其余内容不得改动。
- 原批 30 个 Prefab 一律不碰。

## 5. 验收（逐项给实测数字）

1. **编译**：refresh 后 Console 0 error、`error CS` 0。
2. **全量 Prefab**：79/79 个 `layer_body` 实测 `scale=(5,5,1)`、`pos=(0,0,0)`；列出 49 个新增项的实测值（应全部 5 / 0）。
3. **既有资产未动**：原批 30 个 Prefab 的 `.meta` guid 与改动前逐一相同；新增 49 个 Prefab 的 `.meta` guid 也保持不变（就地修改，未重建）。
4. **材质引用**：79/79 Prefab 的 Renderer 材质仍指向对应 B 材质（guid 与改动前一致）。
5. **未越界**：时间戳/文件清单证明白名单之外无改动。

## 6. 记录

在 `Docs/工程工作记录.md` 末尾追加：

```
### 2026-12-03（CC 执行）
#### 奇观 Prefab 尺寸统一为 5
- 改动文件：Assets/Editor/WonderFadeB.cs；49 个新增 wonder_<id>.prefab 的 layer_body Transform
- 要点：生成器去掉分级尺寸公式，固定 layer_body scale 5×5、pos 0；49 个新增 Prefab 就地对齐原批口径；原批 30 个未动
- 验证：<填第 5 节实测数字>
```

## 7. 回执

按第 5 节 1–5 逐条回应，给实测值；没做到写「未完成 + 原因」，不要用「应该/大概」。
