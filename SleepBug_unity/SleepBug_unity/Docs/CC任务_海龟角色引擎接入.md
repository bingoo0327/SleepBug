# CC 任务：海龟角色引擎接入（Art 落位 + TurtleTool）

> 日期：2026-12-17 ｜ 执行：小X（Codex，deepseek-flash）
> 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，URP，WebGL 微信小游戏）

## 1. 目标

海龟五段动作 FBX + 贴图已在 Blender 侧完成并自检通过。本次把资产落位到 Art 出稿区，新增一个 Editor 菜单脚本 `TurtleTool.cs`，使编辑器内点一次菜单即可在 Resources 运行时区生成五段 `.anim` / `.controller` / `.prefab` / 材质，**先供编辑器内预览**。

**本次不挂线上形态**：不改 `MorphShop.cs`、不填图鉴图标/定价/解锁前置；上线形态接入是下一步。

## 2. 输入资产（只读，禁止改动原件）

源目录：`I:\NewWork2026\SleepBug\3D文件\海龟角色\Anim\`

| 文件 | 帧范围 | 时长 | 循环 | 说明 |
|---|---|---|---|---|
| `Turtle_Idle.fbx` | 0–90 | 3.0s | 循环 | 待机 1，呼吸+双鳍轻摆 |
| `Turtle_Idle2.fbx` | 0–90 | 3.0s | 循环 | 待机 2，探头张望（非对称：左鳍轻划、右鳍收拢） |
| `Turtle_Idle3.fbx` | 0–90 | 3.0s | 循环 | 待机 3，身体左右轻晃、双鳍对称拍动 |
| `Turtle_Charge.fbx` | 0–30 | 1.0s | 不循环 | 蓄力收拢，末帧停收紧姿态 |
| `Turtle_Up.fbx` | 0–60 | 2.0s | 不循环 | 上扬划动转上浮滑行，末帧展开 |
| `Turtle_Base_color.png` | — | — | — | 512×512 sRGB 基础色贴图 |

`Turtle_Rig.blend` 是 Blender 源工程，**不拷贝**。

骨骼（8 根，无 `joint` 前缀）：`Root → Spine → (Head, L_FlipperFront, R_FlipperFront, L_LegBack, R_LegBack, Tail)`；Root 无位移、无 Root Motion。

## 3. 落位目标

### 3.1 Art 出稿区（新建目录）
`Assets/Art/Characters/Turtle/`
- 五段 FBX 按原名拷贝（`Turtle_Idle.fbx` / `Turtle_Idle2.fbx` / `Turtle_Idle3.fbx` / `Turtle_Charge.fbx` / `Turtle_Up.fbx`）
- 贴图 `Turtle_Base_color.png`
- **不要拷贝 `.meta`**（Unity 重新导入生成）；不要放 `.blend`。

### 3.2 Resources 运行时区（由 TurtleTool 在编辑器内生成，本次只搭好生成器）
`Assets/Resources/Characters/Turtle/`
- `Turtle_Idle.anim` / `Turtle_Idle2.anim` / `Turtle_Idle3.anim` / `Turtle_Charge.anim` / `Turtle_Up.anim`
- `Turtle.controller`
- `Turtle.prefab`
- `M_TurtleLit.mat`（主，不透明 CharacterGlow）
- `M_TurtleGel.mat`（备用凝胶）

## 4. 脚本任务：新增 `Assets/Scripts/Editor/TurtleTool.cs`

**完整参照同目录 `PangxieTool.cs`**（五段样板，结构可直接复用），按下面差异点改：

1. **常量与路径**
   - `Art = "Assets/Art/Characters/Turtle"`
   - `Runtime = "Assets/Resources/Characters/Turtle"`
   - 五段 FBX 名：`Turtle_Idle / Turtle_Idle2 / Turtle_Idle3 / Turtle_Charge / Turtle_Up`
   - Anim / Controller / Prefab / 材质前缀统一 `Turtle`；Avatar 资产 `TurtleAvatar.asset`。

2. **Avatar**：从 `Turtle_Idle.fbx` 建 Avatar（`CreateFromThisModel`、Generic、`optimizeBones=false`、`preserveHierarchy=true`）；其余四段 `CopyFromOther` 挂同一 Avatar。

3. **Controller**：复用公共构建器 `JellyThreeStateAnimGraph.Build(Controller, idle, charge, up, idle2, idle3)`，**禁止自写残缺图**；参数 `Go`(Trigger) / `Holding`(Bool) 由公共图保证。

4. **循环标记（与 PangxieTool 不同，以本任务书为准）**
   - `Turtle_Idle / Idle2 / Idle3`：`loopTime = true`
   - `Turtle_Charge / Up`：`loopTime = false`
   - `stopTime` 按曲线末关键帧对齐（沿用 PangxieTool 的 `ApplyClipSettings` / `MaxCurveTime` 逻辑，误差 <0.05s）。

5. **材质**
   - 主材质 `M_TurtleLit.mat`：shader `SleepBug/CharacterGlow`（兜底 `Universal Render Pipeline/Unlit` / `Unlit/Texture`）；贴图 `Turtle_Base_color.png` 主导，`_BaseColor` 白色；不透明，`renderQueue=2000`。
   - 备用 `M_TurtleGel.mat`：shader `SleepBug/JellyGel`；**配色以贴图为准，不要抄螃蟹的暖珊瑚/橙红**（海龟是绿系），新建时给一组中性绿白默认值即可；已有材质不覆盖人工调色（沿用 PangxieTool 的保留逻辑）。

6. **Prefab**
   - 根节点名 `Turtle`；Animator `applyRootMotion=false`、`cullingMode=AlwaysAnimate`；挂主 Lit 材质；阴影设置同 PangxieTool。
   - Prefab 从 Idle FBX 实例化、Unpack 后保存；保留 SkinnedMeshRenderer 骨骼引用。

7. **菜单与批处理入口**
   - 菜单：`SleepBug/角色/上架/Turtle 海龟`
   - 保留 `BatchSetup()`（`SetupAll` + `EditorApplication.Exit(0)`）与延迟自动跑 flag，结构同 PangxieTool。

8. **骨骼路径对齐**：沿用 PangxieTool 的 `AlignClipPathsToModel` / `RewriteAnimPath`；海龟骨骼无 `joint` 前缀，**不要硬编码 joint 名改写**，保持 FBX 原始骨骼名。

## 5. 边界（明确不做）

- 不改 `MorphShop.cs`、不挂 Forms、不填图鉴图标/价格/解锁前置。
- 不进 Play、不截图、不进场景摆放；不改现有 Scenes。
- 不改其他任何角色的 Art / Resources / 脚本。
- 不动 Blender 侧源文件（`Anim`、`_turtle_work`、`海龟3d模型`）。
- 不在 shell 里伪造 Unity 烘焙结果；Resources 侧资产由用户在已开 Unity 编辑器内点菜单生成。

## 6. 自检与交付

1. `TurtleTool.cs` 代码与 PangxieTool 同构、无语法/编译错误；常量路径、菜单名、循环标记、材质路径逐项核对。
2. 拷贝后核对 `Art/Characters/Turtle/` 五段 FBX + 贴图齐全、文件名与 §2 一致。
3. 在 `Docs/工程工作记录.md` 顶部时间线与详记区各追加一条，方括号关键词 `[海龟][引擎接入][TurtleTool]`，记录：落位资产、脚本路径、未挂 Forms 边界、待用户在编辑器点菜单生成 Resources 侧。
4. 输出验收提示：
   - Unity 编译通过后，菜单出现 `SleepBug/角色/上架/Turtle 海龟`；
   - 点一次菜单生成 `Resources/Characters/Turtle/` 五段 anim / controller / prefab / 材质；
   - 把 `Turtle.prefab` 拖进场景即可预览五段动作；
   - 若 Animator 报缺骨骼/动画曲线对不上，回查 FBX 骨骼名与动画曲线路径。

## 7. 参照样板（同工程，可读）

- `Assets/Scripts/Editor/PangxieTool.cs`（五段接入样板，本次主参照）
- `Assets/Scripts/Editor/JellyThreeStateAnimGraph.cs`（公共三态/反应待机建图器）
- `Docs/Art到Resources资源规范.md` §2.1（角色规格与接入步骤）
- `Docs/水母三态动画规范.md`（帧范围/循环/过渡参数）
