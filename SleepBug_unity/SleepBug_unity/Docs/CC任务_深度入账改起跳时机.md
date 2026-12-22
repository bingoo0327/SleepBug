# CC任务：深度入账时机改为「真正起跳」，废按不计深度（方案 A）

## 背景与目标
现象：快速连续点击时，宠物视觉几乎没上移，但顶部深度数值涨得很快。
根因：当前深度在**松手瞬间**就由 `ReleaseHold()` 返回米数、`InputHandler` 直接 `AddDepth` 入账；而视觉上浮要等蓄力 Charge 播完、进入 Up 段（`BeginRise`）角色才被曲线推上去。快按快松时，按压没真正起跳就被下一次点击打断/挂起，深度却已经记上，造成数值与画面脱节。

**目标（方案 A）**：深度只在**本次按压真正开始上浮（`BeginRise`）**时入账；太早松开、被打断、挂起、点本体反应、取消等没起跳的废按一律不计深度。

## 允许修改的精确文件清单（仅此 2 份，其余一律不许动）
1. `Assets/Scripts/View/JellyViewController.cs`
2. `Assets/Scripts/Core/InputHandler.cs`

## 改动要点

### A. `JellyViewController.cs`：入账移到 `BeginRise()`
1. `BeginRise()`（约 1372 行）已在 `_upStarted` 防重入判断之后执行，确保本次起跳只入账一次。
2. 在该方法内、**`_riseMul` 被重置为 1（约 1388 行）之前**，先保存当前倍率：
   - `float mul = Mathf.Max(1f, _riseMul);`
   - 入账米数口径与原 `ReleaseHold` 完全一致：`meters = (DriftSystem.Instance != null ? DriftSystem.Instance.ShortTapMeters : 0.25f) * mul;`
   - 若 `DriftSystem.Instance != null && meters > 0f`，调 `DriftSystem.Instance.AddDepth(meters);`（沿用现有 AddDepth，其内部已触发 `DepthChanged`/`Ascended`，奇观订阅不受影响）。
3. 其余视觉位移逻辑（`_riseFrom`/`_riseTo`/`_riseT`/曲线/海雪）保持原样不动。
4. `ChainRise()`（约 906 行）是 Up 段内续接重播，**不经过 `BeginRise`，不要给它加任何深度入账**，维持不叠加累计。
5. `ReleaseHold()`（约 1127 行）：保留其收尾职责（交棒 Up、设置 `_riseMul`、停海雪等）；其返回的米数不再用于外部入账。可保留 `float` 返回值签名以减少改动面，但返回值改为仅供兼容、不再被消费。

### B. `InputHandler.cs`：松手不再直接加深度
1. 两处松手分支（约 113 行、约 131 行丢帧兜底）：删除 `float meters = _jelly.ReleaseHold();` 后的 `if (meters > 0f) _drift.AddDepth(meters);` 入账语句。
2. `ReleaseHold()` 调用仍保留（用于控制器收尾）；`_drift` 字段若因此在本文件不再被引用，允许移除其字段与相关空判，但**不要改动其它手势逻辑**（挂起反应、点本体反应、取消按压等分支原样保留）。

## 明确不计深度的路径（改造后自然不进 BeginRise，不要额外加补偿入账）
- 挂起态 `ReleaseHold`（`_holdSuspended`）；
- `CancelPress()` 取消按压；
- 点中本体的反应待机（`TryPlayReactionInterrupt`）；
- 快按快松后未走到 Up 即被打断；
- `ChainRise` 续接重播。

## 保留不动
- `DriftSystem`：自动上浮 `AutoMetersPerSecond * Time.deltaTime` 照常累加；`AddDepth`/`AddTap` 实现与字段不变；`AddTap` 本就是未调用死代码，不要顺手删。
- 蓄力档位倍率 `ChargeTierMul`、短/长按米数 `ShortTapMeters`/`LongTapMeters` 数值不变。
- 视觉位移曲线、相机跟随、海雪、动画机参数、音效、埋点、存档、UI 一律不动。

## 验收标准（缺一不可）
- `dotnet build Assembly-CSharp.csproj --no-incremental` 通过，**0 error**；既有 9 个 warning（TideWellPreview CS0649×7、RankBridge CS0649×1、WxEditor CS0414×1）原样保留、无新增。
- 代码自检：`AddDepth` 在业务侧的调用点只剩 `BeginRise` 入账与 `DriftSystem` 内部自动上浮两处；`ChainRise` 与废按路径无入账。
- 在 `Docs/工程工作记录.md` 按既有格式追加一条：日期 2026-12-20、主题「深度入账改起跳时机（方案A）」、涉及文件、改动要点、编译状态、未执行项。

## 明确不许做（边界）
- 不执行 git 命令；不触发 Unity 重出包、不上传体验版/提审；不部署云函数。
- 不改存档字段、不改倍率/米数数值、不改日/周榜与水滴口径、不动场景/Prefab/`.meta`。
- 不重构无关代码、不顺手「优化」其他文件。

## 回滚
- `InputHandler` 两处恢复 `ReleaseHold` 返回米数并 `AddDepth`；`BeginRise` 内去掉入账调用；`ReleaseHold` 返回值恢复原入账语义。
