# 垃圾降频 · 小虾材质排查加固 · 七彩稀有小虾事件 · CC 任务书

> 执行方：Claude Code（默认 deepseek-flash，**不允许换模型**；换模型须先经主 Agent 征得用户同意）
> 工程：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3 / URP）
> 任务书版本：2026-12-03
> 分工：CC 只改代码与本记录；**不进 Play、不截图、不手调场景**；画面/数值验收由用户在游戏内做。

---

## 0. 背景（主 Agent 已实测核对，供你定位，不必重复推翻）

### 0.1 现有链路
- 垃圾：`Assets/Scripts/View/TrashSpawner.cs`。常量 `CheckInterval=25f`、`SpawnChance=0.55f`、`MaxLive=6`；`LateUpdate` 每 `CheckInterval` 秒检查一次，`Random.value < SpawnChance` 才刷；另有空场兜底 `_live.Count==0 && HasPooled()` 必补一只。种类权重 `{50,30,15,5}`、水滴 `{3,5,8,15}` 不动。
- 小虾：`Assets/Scripts/View/XiaSwimmerField.cs`。`MaxXia=2`，`SpawnIntervalMin=14f / Max=26f`，`TargetSize=0.1925f`，`DropReward=2`。`Bind` 从 `Resources.Load<GameObject>(SleepBugAssets.Xia)`（`Characters/Xia/Xia`）加载；`SpawnAt` 实例化巡航根 `XiaCruise_i` + 模型 `Model`；`EnsureSwimAnim` 挂 Animator + `Characters/Xia/Xia` 控制器；`behind` 时 `DimGelMats` 压亮度。
- 点击命中：`InputHandler.cs` 先 `_trash.TryCollectAt`，再 `FindObjectOfType<XiaSwimmerField>().TryCollectAt`。**七彩小虾放进 `XiaSwimmerField` 内部即可复用这条命中/飞行入账链路，不要改 `InputHandler`。**

### 0.2 材质资源核对结论（主 Agent 已逐一比对 guid 与文件）
- `Xia.prefab` 身体片材质 guid `b26386c8ddc791749b95f931b75b35e2` → `Resources/Characters/Xia/M_XiaGel.mat`（shader `SleepBug/JellyGel`，guid `d72ec0a2b38cfc34c997db9d9c66aae8`，文件在 `Assets/Shaders/JellyGel.shader`）。
- 眼部片材质 guid `83b42685297ce0e4197eedf7282eb64d` → `Resources/Characters/Xia/M_XiaEye.mat`（shader `SleepBug/ColorUnlit`，guid `e4b8c17a9d2f40c3b6a15e08d7c4f291`，文件在 `Assets/Shaders/ColorUnlit.shader`）。
- 网格/Avatar guid `52d301c341ea6a543910c5739175c07f` → `Resources/Characters/Xia/Xia.fbx`；控制器 guid `5f6c4617b60651d4284a5fc10ce78705` → `Resources/Characters/Xia/Xia.controller`。**以上 guid 与文件全部对得上，源码脚本里也没有主动把 Renderer 材质置空的地方。**
- JellyGel 可读写颜色属性：`_BaseColor / _MidColor / _TopColor / _RimTint / _EmissionColor / _FresnelColor / _SweepColor`；强度属性 `_BaseIntensity / _FresnelIntensity / _BloomCarry / _Alpha / _SweepIntensity`。

### 0.3 用户原始三项诉求
1. 场景里垃圾出现概率太高，**降低 70%**。
2. 小虾材质疑似丢失（具体画面现象未截图）：先排查根因，再做加固兜底。
3. 新增一个**七彩稀有小虾**事件：复用小虾模型，材质做成七彩、随时间变化颜色；出现频率比普通小虾更低。

---

## 1. 改动白名单（只允许动这些）

1. `Assets/Scripts/View/TrashSpawner.cs`（仅数值常量，见任务 A）
2. `Assets/Scripts/View/XiaSwimmerField.cs`（材质兜底 + 稀有七彩虾槽位 + 奖励常量，见任务 B/C）
3. 可选新增 `Assets/Scripts/View/RainbowXiaColorizer.cs`（七彩变色组件，见任务 C）
4. `Docs/工程工作记录.md`（末尾追加一条，见第 4 节）

**禁止改动**：所有 `.mat / .prefab / .meta / .shader / .anim / .controller / .fbx`；Resources 下素材；`Wonder*`、`FishSilhouetteField.cs`、`InputHandler.cs`、`SleepBugSave.cs`（存档结构/字段不动）、`TrashCodex.cs`（图鉴文案条目不动）、`SleepBugShaders.cs`、场景与打包配置；不重构无关代码，不顺手改命名/缩进/注释风格。

---

## 2. 任务 A · 垃圾降频（TrashSpawner.cs）

口径：**概率降到原来的 30%（即降低 70%）**，上限收一档；检查间隔与种类/水滴不动。

1. `SpawnChance`：`0.55f` → `0.165f`（=0.55×0.3）。保留常量名与注释，注释写明「原值 0.55，按降 70% 调为 0.165，可调」。
2. `MaxLive`：`6` → `4`。注释写明「上限由 6 收为 4，可调」。
3. `CheckInterval` 保持 `25f` 不动。
4. 空场兜底 `if (_live.Count == 0 && HasPooled()) Spawn();` **保留**（避免彻底看不到垃圾），不要删，也不要给它加额外概率判断。
5. 种类 `Names / Weights / Drops`、`SpawnBatch` 离线补给、点击收集、飞行入账、`TrySpend/AddDrops` 等逻辑一律不动。

> 若你判断还有其它直接抬高垃圾频率的运行时路径（例如某处在 `SpawnBatch` 之外反复 `DebugSpawnFill`），先在回执里列出证据，不要擅自改；本任务默认只动上面两个常量。

## 3. 任务 B · 小虾材质排查与加固（XiaSwimmerField.cs）

### 3.1 排查（不改素材，只定位并在回执说明）
1. 域重载/编译后，在 Editor `Console` 与 `Editor.log` 里找：`material/shader missing`、粉色错误材质提示、`Shader.Find` 兜底 warning、`SleepBug/JellyGel` 或 `SleepBug/ColorUnlit` 找不到、空引用涉及 `Renderer.material` 的报错。
2. 比对 `Xia.prefab` 两个 Renderer 槽位材质与 `M_XiaGel.mat / M_XiaEye.mat` 的对应关系是否被运行时打乱。
3. 若根因明确且落在代码层（例如实例化后取材质顺序错误、被 `DimGelMats` 误判跳过），按最小改动修；若根因在素材/Shader 编译侧，**不要改素材**，在回执里写清现象、报错原文与建议，留给主 Agent/用户处理。

### 3.2 加固兜底（写代码，防御性）
在 `SpawnAt` 实例化模型之后、`DimGelMats` 之前，加一个材质校验补齐：
- 遍历 `go.GetComponentsInChildren<Renderer>(true)`；对每个 Renderer 的 `materials`（取实例材质，避免污染源 `.mat`）：
  - 若槽位材质为 `null`，或 `mat.shader == null`，按该 Renderer 在 prefab 中的原用途补齐：身体片 → 克隆 `Resources.Load<Material>("Characters/Xia/M_XiaGel")`；眼部片 → 克隆 `Resources.Load<Material>("Characters/Xia/M_XiaEye")`。
  - 判定身体/眼部可参考现有 prefab：眼部片为 `pCube8 / pCube9`（眼睛），其余为身体；若无法稳妥区分，身体片用 Gel、检测到原材质 guid 对应 Eye 的槽位用 Eye。拿不准时**只补 null/shader-null 槽位，不覆盖已有效材质**。
- 补齐后若该 Renderer 已有有效材质，保持原样；不得把 Gel 覆盖到 Eye、反之亦然。
- 兜底只在运行时实例上做，不回写 prefab 源资产。

## 4. 任务 C · 七彩稀有小虾事件

### 4.1 定位与名额
- 复用现有 `Xia` prefab 模型，**不新建模型/贴图**。
- 在 `XiaSwimmerField` 内新增一个**独立稀有槽位**：场上七彩虾最多 **1 只**，不占用普通虾 `MaxXia=2` 的名额；普通虾的数量、间隔、尺寸、奖励参数保持不变。
- 独立计时：`RareSpawnIntervalMin = 90f`、`RareSpawnIntervalMax = 150f`（常量，注释写明可调）。起刷时机在 Bind 后一个较长随机延迟，不要开局立刻刷出七彩虾。
- 巡游运动、出/入场方向、对角斜率、离场距离、Bob 摆动复用普通虾同一套参数与逻辑，只在「类型 + 材质 + 奖励」上区分。

### 4.2 七彩变色
- 实例化七彩虾后，把身体 Gel 材质改为**实例克隆**（`r.materials` 已会实例化；确保不污染 `M_XiaGel.mat` 共享源），挂变色组件。
- 新建 `RainbowXiaColorizer.cs`（或在 `XiaSwimmerField` 内以私有嵌套组件实现，二选一，优先独立小文件便于复用）：
  - `Update` 中按 `Time.time * _cycleSpeed + _phase` 求循环色相 `h = Mathf.Repeat(..., 1f)`。
  - 用 `Color.HSVToRGB(h, 0.85f, 1f)` 得到彩虹主色，写入 Gel 材质的 `_BaseColor / _MidColor / _TopColor / _RimTint / _EmissionColor / _FresnelColor / _SweepColor`（带 `HasProperty` 判断，缺失属性跳过）。`_EmissionColor` 保持适当亮度（色相循环的同时不把自发光压没）。
  - 色相循环速度常量 `_cycleSpeed`（建议 `0.18f`，可调）；`_phase` 随机，避免多只七彩虾同相。
  - 眼部 `M_XiaEye`（深色眼珠）**不参与变色**，保持深色。
- 变色只作用于这只七彩虾的实例材质；离场/回收时随对象销毁即可，无需手动还原共享材质。

### 4.3 命中、收集与奖励
- 七彩虾必须能被现有点击链路命中：把稀有槽位纳入 `HitsAt` / `FindHitIndex` / `TryCollectAt` 的遍历范围（在 `XiaSwimmerField` 内部完成，不改 `InputHandler`）。
- 飞行入账：给 `FlyXia`（或飞行记录结构）增加一个「奖励水滴」字段；普通虾仍用 `DropReward=2`，七彩虾用新常量 `RareDropReward = 8`。
- 存档统计：**不新增图鉴条目、不新增存档字段**；七彩虾收集时仍调现有 `NotifyXiaCollected(1)`（与普通虾一致，避免首次小虾引导/计数出现空引用），不单独建 `rareXiaMeet` 之类字段。
- 收集音效、气泡反馈、飞向水滴图标等复用普通虾现有逻辑，不为七彩虾新建音效/粒子。

### 4.4 辨识度（仅备注，不强制）
- 若变色后在深背景里仍不够显眼，先不要自行加光环/粒子；在回执里标注「辨识度待游戏内验收」，由用户决定是否后续加特效。

---

## 5. 验收（逐条给实测值，禁止「应该/大概」）

1. **编译**：域重载后 Console / `Editor.log` 中 `error CS` 计数 0；无新增 `NullReferenceException` 等工程内 error。
2. **任务 A 实测**：`SpawnChance=0.165f`、`MaxLive=4`、`CheckInterval=25f`；`Weights/Drops` 与改动前一致。
3. **任务 B 实测**：代码里存在材质 null/shader-null 兜底分支；回执写明排查结论（根因 / 未在代码层定位到）；普通虾原有 Gel/Eye 材质未被兜底分支误覆盖。
4. **任务 C 实测**：
   - 七彩虾独立槽位上限 1；稀有间隔常量 90/150；普通虾 `MaxXia=2 / 14–26s / TargetSize=0.1925 / DropReward=2` 未被改动。
   - 变色组件每帧循环写色相；七彩虾使用实例材质，未回写 `M_XiaGel.mat`；眼部材质未变色。
   - 七彩虾可被 `HitsAt/TryCollectAt` 命中；奖励 `RareDropReward=8`；未新增存档字段/图鉴条目。
5. **未越界**：列出本次实际改动文件清单；白名单外 0 文件改动；`.meta / .mat / .prefab / .shader` 0 改动。

## 6. 工程记录追加

在 `Docs/工程工作记录.md` 末尾追加：

```
### 2026-12-03（CC 执行）
#### 垃圾降频 · 小虾材质兜底 · 七彩稀有小虾
- 改动文件：<填实际改动路径>
- 要点：垃圾 SpawnChance 0.55→0.165（降 70%）、MaxLive 6→4；小虾实例化后材质 null/shader-null 兜底补 Gel/Eye；新增独立稀有七彩虾槽位（上限1、90–150s、奖励8），复用 Xia 模型与巡游链路，实例材质 HSV 循环变色，不新增图鉴/存档字段
- 验证：<填第 5 节实测数字与排查结论>
```

## 7. 回执要求

按第 5 节 1–5 逐条回应，给实测值与关键代码位置（文件:行号）；任务 B 根因单列一段；没做到写「未完成 + 原因」。回执里不要贴大段无关日志，只贴与本任务相关的报错/结论。
