# CC 任务：弹珠收集角垃圾 → 落点变彩色光点（圆球+对应颜色材质）

日期：2026-12-05
目标目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
允许改动的文件（**只这一个，其它一律不动**）：

1. `Assets\Scripts\View\TideWellPreview.cs`

---

## 一、需求（已由用户拍板）

### 现状

弹珠（水泡）撞到场上漂浮垃圾后，垃圾本体（瓶/罐/袋 Prefab）飞到左上角收集角，落到对应行槽位停留；集齐 `TrashPerSkill`（3）个同类后合并成技能模型飞向挂点柱。

### 本次改动

**被收集的垃圾在飞到左上角落位的那一刻，不再保留原来的垃圾模型（瓶/罐/袋造型），而是替换成一颗圆形光点：**

- 几何：圆球（`SleepBugPrims.SphereMesh()`，沿用工程已有构造方式，禁止 `CreatePrimitive`）。
- 材质：**带光效的果冻材质**——克隆 `Resources/Materials/M_JellyGel`（`SleepBug/JellyGel`，自发光/通透那套），按技能色染色，复用本类已有 `MakeSkillGelMat(tint)`（内部已处理 `_BaseColor/_TopColor/_MidColor`）；**不要**用纯色 `MakeColorMat`，**不要**复用技能 Prefab 上的双槽材质、**不要**套 `ApplyCornerTrashSkillMat` 那套多材质替换。
- 场上未被撞的漂浮垃圾：**外观、Prefab、漂浮行为全部保持原样**，本次只改「被收集飞入收集角」这一条链路。

### 颜色映射（与现有 `SkillTint()` / 技能柱颜色严格对齐）

| `TrashKind` | 对应技能 | 光点颜色（RGBA，0–1） | 注释 |
|---|---|---|---|
| `Split`（瓶） | 分裂 | `(0.35, 0.92, 0.78, 1f)` | 青绿 |
| `Drop`（罐） | 水滴金球 | `(1.00, 0.78, 0.28, 1f)` | 琥珀 |
| `Explosion`（袋） | 爆炸 | `(0.72, 0.45, 0.95, 1f)` | 紫 |

> 颜色单一来源：直接在本类内新增一个 `CornerTint(TrashKind kind)` 静态方法返回上表颜色；`SkillTint(PegSkill)` 保持原样不动。

---

## 二、逐条实现要求

### 0. 槽位排布（2026-12-06 追加：避开场景白点）

**背景**：运行时白点位置取自 `Resources/TideWell/TideWellBoard.prefab` 的 `TidePegMarker`（不是代码 `SpawnCylinders` 的兜底坐标）。实测白点五排 Y = 2.40 / 3.62 / 4.75 / 6.20 / **7.72**；最高排（6 列）X = -2.0857 / -1.2514 / -0.4171 / 0.4171 / 1.2514 / 2.0857。得分墙 `ScoreWallY = 9.2`。

旧槽位常量（`CornerSlotLocal`，约 L4077–4084）：`marginX=0.72, topPad=0.42, rowGap=0.48, colGap=0.52`，第三行光点 Y=7.82，与最高排白点 Y=7.72 垂直净距仅 0.10，光点半径 0.11 + 白点半径 0.065，**重叠**。

**改为**（只动这四个常量，公式不变）：

| 常量 | 旧值 | 新值 | 说明 |
|---|---|---|---|
| `marginX` | 0.72 | **0.42** | 光点组左移贴边，避开白点左列 X=-2.0857 |
| `topPad` | 0.42 | **0.25** | 第一行光点 Y=8.95，距得分墙 9.2 留 0.25 |
| `rowGap` | 0.48 | **0.45** | 三行 Y=8.95 / 8.50 / 8.05；最低行 8.05 距白点 7.72 垂直净距 0.33 > 0.175（两半径和） |
| `colGap` | 0.52 | **0.38** | 同类三列 X=-2.50 / -2.12 / -1.74，落在白点列间隙 |

验收几何约束（CC 自查）：
- 最低行光点 Y ≥ 8.0；最高行光点 Y ≤ 9.0；
- 光点任意槽位与最近白点的距离 > 0.20（半径和 0.175 + 余量）；
- `BeginMerge` 汇聚点仍取 `CornerSlotLocal(kind, 1)`，自动跟随新常量，不要单独改。

### 1. 落点替换为圆球光点（核心）

位置：`CollectToCorner(Transform t, TrashKind kind)`（约 L4102–4124）。

现有流程：
1. 计数 `_trashKindCount`；
2. `ApplyCornerTrashSkillMat(t, kind)` 给原 Prefab 套技能材质；
3. 挂进 `_cornerItems`，`Animate` 飞到槽位，落地回调 `OnCornerTrashLanded(kind)`。

改为：

1. **不再把原垃圾 Prefab 本体作为收集角停留件**。进入 `CollectToCorner` 后，在起始位置（`t.localPosition`）新建一颗圆球光点：
   - 光点材质：`CornerGlowMat(kind)`——克隆 `M_JellyGel`（`SleepBug/JellyGel` 果冻着色器），按技能色染色并加强自发光/菲涅尔；每种克隆一次缓存，缺材质兜底 `MakeColorMat(CornerTint(kind))`；`SleepBugPrims.Mesh("CornerGlow_" + kind + "_" + slot, SleepBugPrims.SphereMesh(), mat)`；
   - `transform.SetParent(_root, false)`；
   - 位置先置为 `t.localPosition`；
   - 光点直径：槽位光点统一 `0.22f`（localScale = `0.22f`），落地时缩放到 `0.18f`（沿用现有「停靠略缩小一档」的手感，scaleFrom `0.22f*0.8f` 即 `0.176f` 也可，以视觉与现有槽位间距 `colGap=0.52f` 不重叠为准，不要超过 `0.24f` 直径）；
   - Z 位置沿用 `CornerSlotLocal` 的 `-0.05f`。
2. **原垃圾 GameObject 立即销毁**（播放状态 `Destroy`，非播放 `DestroyImmediate`，与工程现有清理写法一致），不留在场景里、不参与后续 `_cornerItems` / 合并流程。
3. 光点材质用 `MakeSkillGelMat(CornerTint(kind))`；若返回 null（M_JellyGel 加载失败），兜底退回 `MakeColorMat(CornerTint(kind))`，绝不报错。
3. `_cornerItems.Add` 登记的 `Transform T` 指向新光点；后续 `BeginMerge` 汇聚、销毁光点、`SpawnMergedSkill` 出技能模型的链路**完全沿用**，只把被汇聚的对象从「原模型」换成「光点」。
4. 删除/停用 `ApplyCornerTrashSkillMat` 在收集链路的调用；该方法若不再被任何地方引用，可一并删除（连同其私有方法），删除前全仓搜一遍引用确认。

### 2. 飞行过程外观

- 飞入左上角的补间（`Animate`，0.45s、弧高 0.5）保持不变，只是飞行主体换成光点。
- 飞行途中光点颜色即落点颜色，不要中途变色、不要拖尾特效（本次不新增粒子/拖尾）。
- 光点不需要旋转动画、不需要呼吸缩放，保持静态圆球即可。

### 3. 合并演出（`BeginMerge` / `SpawnMergedSkill`）保持原样

- 同类 3 颗光点向该行中间槽（`CornerSlotLocal(kind, 1)`）汇聚缩小消失，然后冒出技能模型抛物线飞向挂点柱——这套逻辑不动。
- `SpawnMergedSkill` 里 Prefab 加载失败时的兜底发光小球保持原样，不要改。

### 4. 清理链路核对

- `ClearCornerTrash()`：销毁 `_cornerItems` 与在飞 `_tweens` 对象的逻辑保持原样；确保新光点也能被正确销毁（按现有 `T` 引用走即可）。
- 重开局 `SpawnInitialTrash()` 调 `ClearCornerTrash()`，不残留光点。
- 确认 `_trashKindCount[k]` 计数与 `OnCornerTrashLanded` 判定不变（同类集齐 3 个才合并）。

### 5. 不要碰的地方

- 场上漂浮垃圾的 `SpawnOneTrash`、`TickTrash` 漂浮/回弹/重生逻辑，`_trashPrefabs` 加载，Prefab 本身，**全部不动**。
- 水滴计分 `CreditDrops`、音效 `SfxScore` / `SfxMerge`、`DropIconAnim.NotifyCollect` 不动。
- 三选一、技能柱、分裂球、金球、HUD、体力、存档、场景搭建、相机、材质文件、Shader、Prefab、贴图，一律不动。
- 不重构本文件其它无关方法，不改命名风格，不动无关空行与格式化。

---

## 三、验收标准（缺一项不算完成）

1. 编译 0 error（Editor 编译；微信 WebGL 兼容，不引入新的 API）。
2. 全仓 `Assets\Scripts` 内：收集角停留物不再出现瓶/罐/袋 Prefab 造型；`ApplyCornerTrashSkillMat` 若已删除，不得再有残留引用。
3. 三类光点颜色与第一节映射表一致，颜色取值与 `SkillTint()` 对得上。
4. 光点槽位排列沿用现有 `CornerSlotLocal`（左上、同类横排、异类分行），不重叠、不被刘海/屏边裁切。
5. 集齐 3 同类后仍能正常合并出技能并飞向挂点柱；重开局不残留光点。
6. 控制台无新增 error / exception。
7. 输出：列出改动的方法与关键代码块（旧 → 新），说明编译风险；**不进 Play 截图**（UI/画面验收由用户自己在游戏内做）。

---

## 四、执行方式说明

- 本任务以脚本改动为主；如工程内已接入 Unity MCP 可顺带核对场景里收集角节点命名，但**核心交付是 `TideWellPreview.cs` 编译通过**。
- 完成后按工程惯例在 `Docs/深海弹珠工作记录.md` 时间线追加一条：日期 2026-12-05、主题「收集角垃圾落点改彩色圆球光点」、涉及文件 `TideWellPreview.cs`、要点「瓶/罐/袋模型落位即销毁，替换为对应技能颜色圆球；合并链路不变」、验证状态「编译通过，待用户实机验收」。
