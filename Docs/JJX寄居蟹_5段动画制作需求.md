# JJX 寄居蟹 5 段动画制作需求

> 项目：SleepBug（Unity 2022.3.62f3 / 微信小游戏）
> 制作方：Codex 通过 Maya MCP 驱动本机 Maya 2027
> 制定：2026-12-19

---

## 0. 一句话任务

在 Maya 里用**创建引用（File Reference）**的方式引用 `JJX.mb`，为寄居蟹角色制作项目标准的 5 段姿态动画（Idle / Idle2 / Idle3 / Charge / Up），每段另存为独立 `.mb` 并导出 FBX。

**必须用引用**：不要在 JJX.mb 上直接 K 帧、不要 Import 进来、不要复制几何。

---

## 1. 源文件现状（已实测，勿再改动）

| 项 | 值 |
|---|---|
| 源文件 | `I:\NewWork2026\SleepBug\3D文件\寄居蟹\JJX.mb`（496,540 字节） |
| 网格 | 10 件：`JJX_shell`(壳)、`JJX_head`(头胸甲)、`JJX_claw_L/_R`(双螯)、`JJX_eye_L/_R`、`JJX_leg_L_front/_L_back/_R_front/_R_back`(四腿)；shape 名各为 `*Shape` |
| 蒙皮 | 10 个 skinCluster 已绑好，覆盖上述 10 件，合计 1517 顶点 |
| 骨骼 | 26 根，层级根为 `JJX_char` |
| 帧率 | 当前 `film`(24fps)，**动画统一改 30fps** |
| 其他 | 场景有闲置相机 `persp1`，动画阶段不用管，也不要删 |

---

## 2. 技术路线（必须照此执行）

1. `cmds.file(new=True, force=True)` 新建空场景。
2. `cmds.currentUnit(time='ntsc')` → 30fps。
3. 创建引用：
   ```python
   cmds.file(r"I:\NewWork2026\SleepBug\3D文件\寄居蟹\JJX.mb",
             reference=True, namespace="JJX")
   ```
   引用后骨骼名为 `JJX:JJX_jnt_xxx`。
4. **只在引用进来的骨骼上 K 帧**（rotate / translate / scale）。禁止：新建骨骼、改父子关系、改命名、解绑或重画蒙皮权重、动 mesh。
5. 每段做完另存为独立文件：
   ```python
   cmds.file(rename=r"I:\NewWork2026\SleepBug\3D文件\寄居蟹\anim\JJX_Idle.mb")
   cmds.file(save=True, type="mayaBinary")
   ```
6. **导出 FBX 时不得破坏引用**：
   - 先 `cmds.file(save=True)` 保底；
   - 另存一份临时副本 → 在副本里 `cmds.file(importReference=True)` 拆引用 → 用 `cmds.namespace(removeNamespace='JJX', mergeNamespaceWithRoot=True)` 去掉命名空间前缀 → 导出 FBX → 删除副本；
   - 交付的 `.mb` 动画文件本身必须仍是引用状态。

---

## 3. 五段规格（硬指标，不可改）

| 段名 | 时长 | 帧数 @30fps | 循环 | 帧范围 |
|---|---|---|---|---|
| `Idle` | 3.0 s | 90 | **循环** | 1–90（首尾姿态闭合） |
| `Idle2` | 2.5 s | 75 | 单次 | 1–75 |
| `Idle3` | 2.5 s | 75 | 单次 | 1–75 |
| `Charge` | 1.0 s | 30 | 单次 | 1–30 |
| `Up` | 2.0 s | 60 | 单次 | 1–60 |

- Charge + Up 连播 = 一次点击总节奏 3 s，**不许拖长**。
- Idle2 / Idle3 / Charge / Up 的**末帧必须回到接近 Idle 基准姿态**，便于引擎 0.15–0.28 s 过渡混合。
- Idle 首尾帧姿态、位置、缩放完全一致，循环无滑动。

---

## 4. 表演设计（角色性格：缩在罐头壳里的小寄居蟹，怕生、机灵、动作偏软弹）

### Idle（90f 循环）
- 整体随水流轻缓起伏：壳（`JJX_shell` 对应骨骼）做 ±2°~3° 的慢摆，周期贯穿全程。
- 四条腿轻微交替抖动（相位错开，不要四腿同步），幅度 1°~2°。
- 双螯极缓慢开合一次。
- 眼睛轻微上下浮动。
- 节奏要慢、松，不要有快节奏抖动。

### Idle2（75f 单次·受惊缩壳 A）
- 0–12f：被戳，全身猛地一缩 —— 头与腿向壳内收，壳整体下压（scale 轻微 Z 压扁）。
- 12–30f：双螯举起挡在身前，做一次快速开合威慑。
- 30–75f：慢慢放下，姿态回落到接近 Idle。
- 起点有突然性（前 3 帧到位），结尾要缓。

### Idle3（75f 单次·好奇探头 B）
- 0–20f：头胸甲从壳里探出、向上抬起。
- 20–45f：左右各张望一次（头部 yaw ±10°~12°，壳随之轻摆）。
- 45–75f：缩回、回到 Idle 基准姿态。
- 比 Idle2 轻快，带一点俏皮。

### Charge（30f 单次·蓄力收缩）
- 全程向下收束：壳压低、四腿向身体收拢、双螯收紧贴壳。
- 0–18f：逐渐压缩，末段加速。
- 18–30f：停在最扁、最紧的蓄力姿态（不要回弹）。
- 允许整体 scale 挤压（Z 方向压 8%~12%），但**最后一帧必须停在压缩态**，与 Up 第 1 帧衔接。

### Up（60f 单次·释放上浮）
- 第 1 帧 = Charge 末帧的压缩姿态。
- 0–10f：猛地拉伸释放（scale 拉长 10%~15%，壳先起、腿后蹬），带一点 Disney 式夸张。
- 10–30f：四腿蹬伸、双螯张开，身体舒展。
- 30–60f：回落稳定，末帧接近 Idle 基准姿态。

---

## 5. 技术约束

1. **根骨骼 `JJX_jnt_root` 不做世界空间位移**（上浮 2 m 由引擎脚本完成）；只允许旋转，不允许 translate 累积漂移。
2. 允许局部骨骼 translate（如头部伸缩、螯的局部位移）与 scale（挤压拉伸），幅度克制，末帧回到基准。
3. 关键帧精简：只给实际运动的骨骼打帧，禁止每帧全曲线打帧。
4. 切线用平滑插值，不要硬折线；停顿姿态保持稳定不抖。
5. 每段只保留一个 take，take 名用 Maya 默认 `Take 001`。
6. 不要新建相机、灯光、材质、显示层；不要动 `persp1`。
7. 场景单位保持厘米（源文件默认），不要缩放模型。

---

## 6. 交付

| 项 | 要求 |
|---|---|
| 输出目录 | `I:\NewWork2026\SleepBug\3D文件\寄居蟹\anim\` |
| Maya 文件 | `JJX_Idle.mb` / `JJX_Idle2.mb` / `JJX_Idle3.mb` / `JJX_Charge.mb` / `JJX_Up.mb` |
| FBX | `JJX_Idle.fbx` / `JJX_Idle2.fbx` / `JJX_Idle3.fbx` / `JJX_Charge.fbx` / `JJX_Up.fbx`（与 mb 同目录或 `anim\fbx\`） |
| FBX 设置 | 含骨骼 + 蒙皮，30fps，take 名 `Take 001` |
| 说明 | 交付时附每段实际帧数、时长、是否循环、有无特殊姿态 |

---

## 7. 验收标准

- [ ] 5 个 `.mb` 存在于输出目录，且每个都处于**引用 JJX.mb** 的状态（`cmds.file(q=True, reference=True)` 能列出 JJX.mb）。
- [ ] 源文件 `JJX.mb` 的修改时间未变、内容未被改写。
- [ ] 每段帧数与第 3 节一致，帧率 30fps。
- [ ] Idle 首尾帧一致；其余四段末帧接近 Idle 基准姿态。
- [ ] 根骨骼无 translate 曲线累积。
- [ ] 5 个 FBX 可正常导入 Unity（Generic、骨骼 26 根、含蒙皮）。
- [ ] 骨骼名称与层级与源文件完全一致（去命名空间后）。

---

## 8. 已知环境事实

- 本机 Maya 2027 正在运行，Python commandPort 已开在 `127.0.0.1:7001`。
- MCP 工具：`list_sessions` / `add_session(host,port)` / `execute_code(code, result_type='NONE'|'RAW'|'JSON')` / `write_module`。
- 若 `list_sessions` 为空，直接 `add_session("127.0.0.1", 7001)`。
- 当前 GUI 会话是一个未保存的空场景，可放心 `file(new=True)`。
- `execute_code` 的 `result_type='RAW'` 才回传表达式值；多语句需用 `exec()` 包裹或分次调用。
