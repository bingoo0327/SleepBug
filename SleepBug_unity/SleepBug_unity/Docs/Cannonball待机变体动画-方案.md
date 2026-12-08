# Cannonball 待机变体动画（Idle2 / Idle3）接入方案

> 日期：2026-12-04 ｜ 状态：**方案待拍板，素材未齐，尚未派 CC 接线**
> 关联规范：`Docs/水母三态动画规范.md`、`Docs/Art到Resources资源规范.md`
> 角色：商城形态 `CannonJelly`（炮口水母），Prefab `Characters/Cannonball/Cannonball`

---

## 1. 需求原话拆解

- 待机不点击：播 **Idle1**（现状）。
- 点击水母本体：随机播 **Idle2 / Idle3**（被戳到的反应细节）。
- 上游 / 长按上游行为：仍用现有 **Charge / Up** 动画，不变。

## 2. 现状摸底（已核对代码与资源）

### 2.1 素材管线
Maya `.mb` → 导出 FBX 到 `Assets/Art/Characters/Cannonball/` → `CannonballTool` 提取烘焙 `.anim` 到 `Resources/Characters/Cannonball/` → `JellyThreeStateAnimGraph.Build` 建 Controller → 重建 Prefab。

| 环节 | Idle1 | Idle2 | Idle3 | Charge | Up |
|---|---|---|---|---|---|
| Maya 源（`3D文件/Cannonball/`） | `Cannonball_Idle.mb` | `Cannonball_Idle2.mb`（12/4 新建） | `Cannonball_Idle3.mb`（12/4 新建） | `Cannonball_Charge.mb` | `Cannonball_Up.mb` |
| Art FBX | ✅ `Cannonball_Idle.fbx` | ❌ 缺 | ❌ 缺 | ✅ | ✅ |
| Resources `.anim` | ✅ `Cannonball_Idle.anim` | ❌ 缺 | ❌ 缺 | ✅ | ✅ |
| Controller 状态 | ✅ `Idle` | ❌ 缺 | ❌ 缺 | ✅ | ✅ |

### 2.2 现有动画机（`Cannonball.controller`）
- 参数：`Go`（Trigger）、`Holding`（Bool，长按兼容保留）。
- 三态：`Idle --Go--> Charge --ExitTime+!Holding--> Up --ExitTime--> Idle`。
- 唯一建图入口：`JellyThreeStateAnimGraph.Build`；`TryValidate` 只校验 Idle/Charge/Up 三态，新增状态不影响该校验。

### 2.3 现有输入分发（`Core/InputHandler.cs`）
- 按下先判 `HitsCollectable`（垃圾 / 七彩小虾）：命中 → 只收集，不驱动水母。
- 未命中 → `BeginHold` 进 Charge；松手 `ReleaseHold` 进 Up。
- **目前没有"射线命中水母本体"的判定**：点空白与点角色走同一套上游手势。

### 2.4 动画曲线绑定
Idle.anim 曲线路径带命名空间前缀，形如 `Cannonball:joint5/...`；`CannonballTool.AlignClipPathsToModel` 会在提取时自动对齐。Idle2/3 的骨骼层级、关节命名空间必须与 Idle 一致，否则曲线对不上。

## 3. 待拍板口径（用户未回复，先记默认假设，可改）

### 3.1 触发方式（核心，三选一）

| 方案 | 行为 | 手感影响 | 改动面 |
|---|---|---|---|
| **A（默认推荐）点本体=反应，点空白=上游** | 按下先射线水母本体 renderer；戳到身体 → 随机播 Idle2/3，不上浮；点空白区域 → 照常 Charge/Up | 上游手势不变，仅把"戳身体"拆成逗弄反应 | 输入层加角色射线；动画机加反应态 |
| B 轻触=反应，长按=上游 | 短触播 Idle2/3 不上浮；按住才进 Charge/长按上游 | **改变现有"点一下就上浮"的手感** | 输入手势重判；计时窗口 |
| C 反应前置在上游之前 | 点水母仍上游，但先随机播一段 Idle2/3，播完再接 Charge→Up | 上游动作被反应动画轻微延后 | 动画机加反应→Charge 边；代码衔接 |

> 默认按 **A** 设计。若选 B/C，输入与衔接段需重写，任务书另出。

### 3.2 播放方式（默认：单次反应）
- **默认**：Idle2/3 为 **Once 单次**，播完 ExitTime 自动回 Idle1；再点再随机抽 2/3。
- 备选：待机时在 Idle1/2/3 之间随机轮替（不固定 Idle1）。

### 3.3 覆盖范围（Cannonball 真实动画 + 其余三态角色 Idle 占位）
- **Cannonball（炮口水母）**：接入 Maya 导出的真实 Idle2/Idle3。
- **其余三态角色 ShuiMu / Zhangyu / Pangxie / Crown**：暂无 Idle2/3 表演，先用各自现有 `<角色>_Idle.anim` 复制两份为 `<角色>_Idle2.anim`、`<角色>_Idle3.anim` 作占位；占位 motion 沿用 Idle（循环设置不变），controller 加同名状态指向副本，后续补真实表演时直接替换 clip。
- **不在占位范围**：BigFish、Xia 为单态 Swim；Chrysaora、MoonJellyfish_01、PacificSeaNettle 在 Resources 下无 anim/controller。
- 代码侧保持**状态存在性判断**：controller 无 Idle2/3 状态时自动跳过、不受影响。

## 4. 素材导出清单（Maya 侧，需用户完成）

> 我与 CC 都无法操作 Maya；FBX 必须由你在 Maya 导出后放入 Art 目录。

1. 从 `Cannonball_Idle2.mb` 导出 → `Assets/Art/Characters/Cannonball/Cannonball_Idle2.fbx`
2. 从 `Cannonball_Idle3.mb` 导出 → `Assets/Art/Characters/Cannonball/Cannonball_Idle3.fbx`
3. 对齐现有 Idle.fbx 的导出/导入设置：
   - 帧率 **30fps**；骨骼层级、关节名与命名空间与 Idle 一致。
   - 反应动画建议时长 **0.8–1.5s**，**单次不循环**（具体以表演为准）。
   - 模型材质不随 FBX 导入（工具侧 `materialImportMode=None`）。
   - 动画曲线压缩 Off、保留层级、不优化骨骼（与 `PrepareAnimFbx` 一致）。
4. 导出后告知"同步 Cannonball Idle2/3"，由 CC 走工具提取 `.anim` 并接线。

## 5. CC 接线拆分（素材齐后执行，默认方案 A）

### 5.1 资源/工具层
- `CannonballTool.cs`：新增 `Idle2Fbx / Idle3Fbx / Idle2Anim / Idle3Anim` 常量；`SetupAll` 提取两个 `.anim`（`loop=false`），传入建图。
- 提取后核对：两个 `.anim` 的 `stopTime ≈ 末关键帧`（误差 <0.05s），`loopTime=0`。

### 5.2 动画机层
- 在三态图基础上追加 `Idle2`、`Idle3` 两个状态（motion 对应新 clip）。
- 边：`Idle --(反应触发)--> Idle2/3`；`Idle2/3 --ExitTime--> Idle`。
- 不改动现有 `Idle→Charge→Up→Idle` 三条边与参数；`TryValidate` 三态校验保持全绿。

### 5.3 控制器层（`JellyViewController.cs`）
- 绑定 Animator 时遍历 controller 状态机，收集状态名到 HashSet，用于存在性判断。
- 新增反应接口：随机选 Idle2/3；状态不存在则静默跳过；反应期间锁定上游/再点输入；播完回 Idle。
- 反应态与现有 `Phase`（Idle/Charge/Up）互斥：反应未结束不进入 Charge/Up。

### 5.4 输入层（`InputHandler.cs`）
- 按下先射线水母本体 renderer（非垃圾、非 UI 遮挡）：命中 → 走反应接口，不 `BeginHold`；未命中 → 原上游逻辑不变。
- 反应进行中再点：按现有打断规则或忽略（默认忽略，等反应播完）。

### 5.5 任务 2：四角色 Idle 占位（任务 1 编辑器验证通过后执行）
- 范围：ShuiMu、Zhangyu、Pangxie、Crown。
- 每个角色：复制 `<角色>_Idle.anim` 两份 → `<角色>_Idle2.anim`、`<角色>_Idle3.anim`；占位 motion 指向副本，循环设置沿用 Idle；复用扩展后的 `JellyThreeStateAnimGraph.Build(..., idle2, idle3)` 建图，加 Idle2/Idle3 状态与 `ExitTime→Idle`、`Go→Charge` 边。
- 占位阶段不接 FBX、不做表演；真实 Idle2/3 交付后按 Cannonball 同流程替换。

### 5.6 验收
- [ ] 三态 Idle/Charge/Up 的时长、stopTime、loop 与现状一致，未被新状态影响。
- [ ] 编译 0 error，无新增 warning；`Validate Morph Controllers` 全绿。
- [ ] 其它形态（ShuiMu/Zhangyu/Pangxie/Crown）无 Idle2/3 时行为不变、不报错。
- [ ] 游戏内（用户验收）：待机 Idle1；戳炮口水母随机出 Idle2/3，播完回 Idle1；点空白照常上游；点垃圾仍收集。
- [ ] `Docs/工程工作记录.md` 追加一条。

## 6. 遗留风险
- 水母位于屏幕中央，上游点击常落在角色附近；方案 A 下"点本体=反应"的命中区域大小需要游戏内试手感，必要时收窄命中 renderer 或加点击缓冲半径。
- 若后续要给其它形态补 Idle2/3，复用同一存在性判断与反应接口，不另写状态机。
