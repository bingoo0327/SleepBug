# CC任务：续接上浮（ChainRise）补入账，修复「有节奏点击深度不涨」回归

## 背景与目标
上一版方案 A 把深度入账只挂在 `BeginRise()`（Idle 首次真正起跳），`ChainRise()`（Up 段内续接重播）被明确排除入账。实机回归后暴露问题：

- **有节奏地连续点击**（点一下、间隔 1~2 秒再点）：第二次点击往往落在上一段 Up 段内（Up 持续约 2s），`BeginHold` 走 `ChainRise` 续接重播一段上浮，视觉上又上去一段，但**深度没有累计**，表现为「一点都不涨」。
- **快速狂点**：容易打断/重开 Charge 再真起跳，进入 `BeginRise` 才加深度，于是看起来「狂点才快涨」。

用户明确诉求：**不是要废掉正常点击的深度增长**。有节奏点击每次真正起跳/续接上浮都应正常加一段深度；要消除的只是「位移还没动、深度先刷」的脱节（未起跳/被打断/挂起的废按仍不计深度）。

## 根因定位（已核对，供你对照，不要另起结论）
文件：`Assets/Scripts/View/JellyViewController.cs`

- `BeginRise()`（约 1373 行）：已在 `_upStarted` 防重入后入账，口径
  `mul = Mathf.Max(1f, _riseMul); meters = ShortTapMeters * mul; AddDepth(meters);`
- `ChainRise(Vector3)`（约 906 行）：Up 段内再次点击触发，把当前位置记为新起点、重播 Up 动画并推一段新位移（`_riseTo = _basePos + Vector3.up * RiseMeters`，1 倍短按），方法内已把 `_riseMul = 1f`（约 917 行）。**当前没有任何 AddDepth 调用**，这就是回归点。
- 触发次数安全：`BeginHold` 首行 `if (_instance == null || _fingerDown) return _fingerDown;`，一次手势（按下→松开）只触发一次 `ChainRise`；`ReleaseHold` 不调 `ChainRise`。无需再加防重入标志。

## 允许修改的精确文件清单（仅此 1 份，其余一律不许动）
1. `Assets/Scripts/View/JellyViewController.cs`

## 改动要点

### A. `ChainRise()` 补续接入账（短按 1 倍）
1. 在 `ChainRise()` 内、位移参数（`_riseFrom`/`_riseTo`/`_riseT` 等）设定完成之后，按与 `BeginRise` 完全相同的口径补一段入账：
   - `float mul = Mathf.Max(1f, _riseMul);`（ChainRise 内 `_riseMul` 已置 1，即 1 倍短按）
   - `float meters = (DriftSystem.Instance != null ? DriftSystem.Instance.ShortTapMeters : 0.25f) * mul;`
   - `if (DriftSystem.Instance != null && meters > 0f) DriftSystem.Instance.AddDepth(meters);`
2. 入账位置与 `ReplayUpAnim()` 顺序不限（参考 BeginRise：入账在重置 `_riseMul` 之后），但必须保证读的是当前 `_riseMul=1`。
3. 其余 ChainRise 视觉位移、朝向、海雪、音效、重播逻辑原样保留，不动。

### B. 保持不变（上一版方案 A 的规则继续生效，不要回退）
1. `BeginRise()` 现有入账逻辑保持不动。
2. `InputHandler.cs`：**不要**恢复松手/丢帧兜底处的直接 `AddDepth`；`ReleaseHold()` 返回米数仍只作兼容、不被外部入账。
3. `DriftSystem.cs`：自动上浮 `AutoMetersPerSecond * Time.deltaTime` 照常累加；`AddDepth`/`AddTap` 实现与字段不变；`AddTap` 是未调用死代码，不要顺手删。

## 仍然不计深度的路径（维持排除，不要补入账）
- 挂起态 `ReleaseHold`（`_holdSuspended`）；
- `CancelPress()` 取消按压；
- 点中本体的反应待机（`TryPlayReactionInterrupt` / Reaction 态）；
- 快按快松后未走到 Up 即被打断；
- 未真正起跳的废按。

## 验收标准（缺一不可）
- `dotnet build Assembly-CSharp.csproj --no-incremental` 通过，**0 error**；既有 9 个 warning（TideWellPreview CS0649×7、RankBridge CS0649×1、WxEditor CS0414×1）原样保留、无新增。
- 代码自检：业务侧 `AddDepth` 调用点为 `BeginRise` 起跳入账、`ChainRise` 续接入账，外加 `DriftSystem` 内部自动上浮三处；废按/挂起/取消/Reaction 路径无入账。
- 在 `Docs/工程工作记录.md` 按既有格式追加一条：日期 2026-12-20、主题「ChainRise 续接上浮补入账（修复节奏点击不涨）」、涉及文件、改动要点、编译状态、未执行项。

## 明确不许做（边界）
- 不执行 git 命令；不触发 Unity 重出包、不上传体验版/提审；不部署云函数。
- 不改存档字段、不改倍率/米数数值、不改日/周榜与水滴口径、不动场景/Prefab/`.meta`/动画 clip。
- 不重构无关代码、不顺手「优化」其他文件；不改 `DriftSystem` 与 `InputHandler`。

## 回滚
- 删除 `ChainRise()` 内新补的那段入账调用即可；其余链路无改动。
