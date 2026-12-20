# SleepBug 资源关系梳理：Art ↔ Resources

> 生成时间：2026-12-02 ｜ 扫描范围：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Assets`
> 明细清单：`_art_res_inventory.csv`（749 行，含每个文件的 guid、被 prefab/mat/场景引用次数、引用者）

## 一、结论先行

1. **Resources = 运行时唯一加载源**。代码只通过 `Resources.Load` 取资源；工程自带的 `SleepBugAssetLayout.cs` 开头就写明「Resources = 运行时正式资源；Art = Maya 源文件」。所以"以 Resources 为准"这个方向是对的。
2. **但"同步给 Art"不能理解成把 Resources 的文件盖回 Art**。Art 的 `.anim` 体积只有 Resources 同名版的 1/3–1/4（例如 `Cannonball_Idle` 2.0MB vs 7.2MB、`Zhangyu_Idle` 3.5MB vs 12.1MB），Resources 那份是运行时烘焙结果；而 FBX 只在 Art 有，Resources 没有对应文件可盖。
3. **规模对比**：Resources 262 个文件 / 85.5MB；Art 487 个文件 / 81.7MB。同名同扩展共 **34 对**，其中只有 **8 对字节完全一致**，剩下 **26 对已经分叉**——Art 那份是旧的。
4. **Art 里有 374 个文件（33.0MB）没有被任何 prefab / 材质 / 场景引用**，这才是"过期临时资源"的实际盘子。

## 二、五条资产线

| # | 资产线 | Art（源 / 工作区） | Resources（运行时） | 说明 |
|---|---|---|---|---|
| 1 | 水母 3D | `Art/Characters/<Form>/`：`<Form>_Idle/Charge/Up.fbx`、`<Form>Avatar.asset`、少量同名 `.anim` | `Resources/Characters/<Form>/`：同名 `.anim`（烘焙）、`.controller`、`.prefab`、`.mat`、贴图 | 17 个烘焙 `.anim` 共 73.8MB，占 Resources 的 86%；`m_ApplyRootMotion: 0`，位移由代码算 |
| 2 | 奇观 2D | `Art/Wonders2D/Shape`（30 张剪影）+ `Materials/B`（30）+ `WonderFade.shader` | `Resources/Wonders/Prefab`（30）+ `Resources/Materials`（22 `.mat` + shader）+ `Resources/UI/Wonders`（21 张） | 运行时按包围盒对齐、`_Opacity` 渐入 |
| 3 | UI | `Art/UI_Placeholders`（27 张 `S_*.png`）、`Art/DropIcon`（90）、`Art/WaterDrop`（15） | `Resources/UI`（96 张 png + 15 个 prefab + Codex 12 张） | 34 对同名里 22 对是 `S_*.png`，多数已和运行时版分叉 |
| 4 | 音频 / 字体 | 无源文件 | `Resources/Audio` 36 个（3.9MB）、`Resources/Font` 3 个 | 只在 Resources，Art 不参与 |
| 5 | 拼图 / 场景道具 | `Art/Models/TideWell`（9 obj + 3 fbx + 3 anim）、`Art/Environment/Trash`（4 fbx + 9 mat） | `Resources/TideWell` 4 个、`Resources/Environment` 6 个 | obj 是 Peg 网格源，Resources 里没有 |

## 三、Art 里"过期 / 临时"的实际构成

| 目录 | 文件数 | 未被引用 | 体积 | 判断 |
|---|---:|---:|---:|---|
| `Art/_ShelvedThisBuild` | 177 | 154 | 40.4MB | 上一版已归档，保留现状 |
| `Art/DropIcon/Idle` + `Up` | 90 | 90 | 0.37MB | Resources 无对应资产，也没有按路径加载的代码 → 旧帧序列 |
| `Art/WaterDrop/Idle` | 15 | 15 | 0.06MB | 同上 |
| `Art/UI_Placeholders` | 27 | 27 | 0.31MB | Resources 已另有 `S_*.png`，Art 这份是占位源 |
| `Art/Wonders_HD/_sample` | 6 | 6 | 1.17MB | HD 试做样张 |
| `Art/Wonders2D/Materials`（非 B） | 21 | 21 | 0.04MB | 旧材质 |
| `Art/Characters/<Form>` 下的 `.anim` | 11 | 11 | 15.4MB | 与 Resources 烘焙版不同内容，属中间产物 |
| 其余零散（Trash/Materials、Models 等） | ~23 | 23 | ~0.2MB | 局部材质 / 中间网格 |

## 四、3D 动画不止 FBX（同步时最容易踩的点）

Art 里和"动画"相关的共有 **5 种形态**，只按 `.fbx` 过滤一定会漏：

| 形态 | 数量 | 位置 | 作用 |
|---|---:|---|---|
| `.fbx` | 35（17.3MB） | `Art/Characters/*`、`Art/Environment/Trash`、`Art/Wonders3D` | Maya 导出的模型 + 内嵌 AnimationClip |
| `.anim` | 24（53.5MB） | 11 个在 `Art/Characters/*`（Cannonball 3、MoonJelly 3、Pacific 3、ShuiMu 1、Zhangyu 1），3 个在 `Models/TideWell/Animations`，1 个 `UI/SurfaceWonder`，9 个在归档区 | 片段资产，controller 直接引用的就是这个格式 |
| `*Avatar.asset` | 8 | `Art/Characters/<Form>/` | Avatar Mask（收伞/触手分轨） |
| `.obj` | 9 | `Art/Models/TideWell` | Peg 网格（yup / zaxis 两套朝向） |
| `.controller` | 4 | `Art`（另 7 个在 Resources） | 状态机，运行用的是 Resources 那 7 个 |

**关键结论**：Art 的 `.anim` 与 Resources 的 `.anim` 是"中间产物 vs 烘焙成品"的关系，不是同一份文件的两处拷贝；按你说的"Art 的 3D 动画是最终版"理解，它们应作为源保留，但**运行时生效的是 Resources 那份**，两者不能互相覆盖。

## 五、同步规则（2026-12-02 已定案并执行）

**红线（Art 一律不动）**
- 所有 `.fbx`、`.obj`、`*Avatar.asset`、**所有 `.anim`**
- `Art/Wonders2D/Shape`（30 张剪影源）、`Art/Wonders2D/Materials/B`、`Art/Wonders2D/Shaders`
- `Art/_ShelvedThisBuild`
- `Art/Models/TideWell`、`Art/UI/SurfaceWonder`、`Art/VFX/Bubble`

**可归档（Art 那份已被 Resources 取代，26 对同名不同内容）**
- 5 对 `.anim`：Cannonball_Charge / Cannonball_Idle / Cannonball_Up / ShuiMu_Up / Zhangyu_Idle
- 20 对 `S_*.png`（`Art/UI_Placeholders` → `Resources/UI`）
- 1 个 `Art/Environment/Trash/README.txt`
- 目标目录：`Art/_ShelvedThisBuild/_sync_2026-12-02/`，移动而不是删除，meta 一起走，随时可回滚

**Art 独有临时目录（已一并归档）**
- `Art/DropIcon`（90）、`Art/WaterDrop`（15）、`Art/UI_Placeholders`（27）、`Art/Wonders_HD/_sample`（6）：Resources 无对应运行时资产、无按路径加载的代码，已并入归档区

## 六、复核方式

- 数量：Resources 262 / Art 487 / 同名 34 对 / 一致 8 对 / 未引用 374 个（33.0MB）
- 引用扫描：1070 个 `.meta` 建立 guid → 路径映射，203 个可含引用的文件（`.prefab/.mat/.asset/.controller/.unity`）全量扫 guid
- 一致性：同名文件逐个 MD5 比对
- 代码路径：`Assets/Scripts` 全量提取字符串常量，人工过滤出资源路径

## 七、已执行的同步（2026-12-02 23:22）

按选择：过期副本归档 + Art 独有临时目录一并归档，**全部是移动，不删除**。

目标目录：`Art/_ShelvedThisBuild/_sync_2026-12-02/`（保留原相对路径）

| 归档内容 | 文件数 | 大小 |
|---|---:|---:|
| `Characters/Cannonball/` 的 `_Charge`、`_Idle`、`_Up` 三个 `.anim` | 3 | 3.9MB |
| `Characters/ShuiMu/ShuiMu_Up.anim` | 1 | 1.2MB |
| `Characters/Zhangyu/Zhangyu_Idle.anim` | 1 | 3.5MB |
| `Environment/Trash/README.txt` | 1 | 0.001MB |
| `DropIcon/`（Idle 60 + Up 30） | 90 | 0.37MB |
| `WaterDrop/`（Idle 15） | 15 | 0.06MB |
| `UI_Placeholders/`（27 张 S_*.png） | 27 | 0.31MB |
| `Wonders_HD/_sample/` | 6 | 1.17MB |
| **合计** | **144** | **≈10.5MB** |

执行前校验：这 5 个 `.anim` 的 guid 在全部 prefab/mat/asset/controller/unity 里引用数均为 0；四个临时目录的 138 个文件引用数也为 0。

执行后校验：
- 目标区 144 个资产 + 144 个 `.meta` + 7 个文件夹 `.meta`，无遗漏
- `Art` 下孤儿 `.meta` = 0
- `Resources` 262 个文件未动，17 个烘焙 `.anim` 完好
- Unity 自行重导入，近 400 行 `Editor.log` 无 error / Exception / Missing；`Assembly-CSharp.dll` 未重新编译
- `Art` 顶层已不再有 `DropIcon` / `WaterDrop` / `UI_Placeholders`

> 注：`_art_res_inventory.csv` 是归档前的扫描快照（749 行）；归档后的实际路径以本节表格为准。

保留未动（红线）：所有 `.fbx`、`.obj`、`*Avatar.asset`、Art 内现存的 24 个 `.anim`（其中 14 个位于归档区，含本次移入的 5 个）、`Wonders2D/Shape`、`Wonders2D/Materials/B`、`Models/TideWell`、`UI/SurfaceWonder`、`_ShelvedThisBuild` 原有内容。

## 八、奇观（Wonders）专项核对（2026-12-02 23:40）

结论：**Art 里真正"旧"的是两个已死的分支，`Wonders2D` 本身是运行时活资源，不能当临时清掉。**

| 位置 | 内容 | 时间 | 引用 | 状态 |
|---|---|---|---|---|
| `Art/_ShelvedThisBuild/Wonders` | 49 张 png（旧主题名 atlantis / titanic / bermuda / zhenghe…） | 2026-09-28 | 0 | 归档区旧套，不在运行时链上 |
| `Art/Wonders2D/Materials`（非 B 子目录） | 21 个 `.mat`（URP 默认着色器） | 2026-11-30 15:54 | 0 | 已被 `Materials/B` 取代 → **本次已归档** |
| `Art/Wonders2D/Materials/B` | 30 个 `M_wonder_*_B.mat`（`WonderFade.shader`） | 2026-12-01 12:07 | 30/30 被 Prefab 引用 | **活资源，保留** |
| `Art/Wonders2D/Shape` | 30 张剪影 png | 2026-11-30 ~ 12-01 | 被 B 材质引用 | **活资源，保留** |
| `Art/Wonders_HD` | 空目录（`_sample` 已归档） | — | — | 可删空目录 |

**运行时依赖链（实测）**：`Resources/Wonders/Prefab/*.prefab`（30 个）→ 全部引用 `Art/Wonders2D/Materials/B/M_wonder_*_B.mat` → 每个 B 材质再引用 `Art/Wonders2D/Shape/wonder_*_shape.png`。也就是说奇观链路横跨 Resources 和 Art，Art 这两层一旦被清理，30 个奇观会全部变白板。

**本次归档**：`Art/Wonders2D/Materials` 的 21 个旧 `.mat` → `Art/_ShelvedThisBuild/_sync_2026-12-02/Wonders2D/Materials/`（移动 + meta，0 引用）。归档区现共 165 个文件。复核：B 材质仍 30、Shape 仍 30、Art 下孤儿 `.meta` = 0、日志无 error。

**素材缺口**：30 个奇观有 Shape，但 `Resources/UI/Wonders` 只有 21 张 UI 图，缺 9 个：`ab_gears`、`ab_glasssponge`、`ab_hydrate`、`mn_disc`、`mn_moai`、`mn_plesiosaur`、`ut_brinepool`、`ut_bronzetree`、`ut_coral_fossil`（其中 moai / plesiosaur / bronzetree / brinepool / coralfossil 这 5 张剪影本身还是白色占位）。
