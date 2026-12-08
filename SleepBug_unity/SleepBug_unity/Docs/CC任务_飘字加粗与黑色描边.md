# CC 任务：潮涌井撞击飘字加粗 + 黑色描边

日期：2026-12-07
目标目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
允许改动的文件（**只这一个**）：

- `Assets\Scripts\View\TideWellPreview.cs`

---

## 一、需求（用户已拍板）

潮涌井撞击柱子 / 金球 / 爆炸批量生成的飘字（`+N`、金球 `+N`）：

1. **字体加粗**；
2. **加黑色描边**（四周一圈黑边，提升深色海底背景上的可读性）。

所有飘字都走 `SpawnHitFloat`（L3944），4 处调用点（L2850 / L4325 / L4355 + 定义）改这一处即全覆盖，不要另建飘字方法。

## 二、现状

`SpawnHitFloat` 内：

- `MakeHudText(parentRt, "HitFloat", "+" + gain, 72)`：`MakeHudText` 在 `UiFontBold` 存在时把 `fontStyle` 设为 `Normal`（粗体字体直出），否则普通字体 + `Bold`。
- 描边当前只有一个 `Shadow`：`effectColor (0,0,0,0.92)`、`effectDistance (2,-2)`，单向右下投影；旧注释称“Outline 在部分动态字体上造空 mesh，故改用 Shadow”。
- 颜色：金球 `(1,0.84,0.30,1)`，普通 `(1,1,1,1)`；上飘渐隐逻辑在 `TickHitFloats`，**不动**。

## 三、改动要求（只在 `SpawnHitFloat` 内）

1. **加粗**：飘字生成后显式 `t.fontStyle = FontStyle.Bold;`（覆盖 `MakeHudText` 的 Normal）。若 `UiFontBold` 非空，字体保持粗体字体；不要改 `MakeHudText` 的默认行为，只影响飘字。
2. **黑色四周描边（Outline）**：
   - 新增 `Outline` 组件：`effectColor = new Color(0f, 0f, 0f, 0.92f)`；`effectDistance = UiSlices.Ds(2f, -2f)`。
   - 项目启动页 `BootstrapCover` / `BootstrapLoading` 已在 Text 上成功使用 `Outline`，本项目字体可行，不必再顾虑旧注释里的空 mesh 说法。
3. **保留现有 Shadow 作为投影/兜底**：原 `Shadow`（黑 0.92、(2,-2)）不要删，与 Outline 叠加；这样即使个别机型 Outline 表现偏弱，仍有黑色投影兜底可读。
4. 同步更新 L3975 附近过时注释（不再写“Outline 会造空 mesh、改用 Shadow”），改为说明“Outline 四周黑描边 + Shadow 投影兜底”。
5. 字号 72、颜色、`sizeDelta (180,96)`、上飘渐隐、音效、`_hitFloats` 登记全部不动。

## 四、不要碰的地方

- `TickHitFloats` 生命周期/上飘/渐隐；其它 HUD 文字（分数、球数、体力、时钟、结算按钮）样式不动。
- 不重构无关代码，不改命名风格，不动无关空行；不修改 Prefab、材质、Shader。

## 五、验收标准

1. 编译 0 error、无新增 warning。
2. 飘字 Text 上同时存在 `Outline`（黑四周）与 `Shadow`（黑投影）；`fontStyle = Bold`。
3. 普通白字、金球金字两类飘字都生效；爆炸批量飘字同样加粗带黑边。
4. 控制台无新增 error / exception。
5. 输出：列出 `SpawnHitFloat` 内新增/修改的组件与属性（旧 → 新），说明编译风险；**不进 Play、不截图**（画面验收由用户本人在游戏内做）。
