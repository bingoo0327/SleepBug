# 调试面板增加七彩稀有虾触发入口 · CC 任务书

> 执行方：Claude Code（默认 deepseek-flash，**不允许换模型**；换模型须先经主 Agent 征得用户同意）
> 工程：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3 / URP）
> 任务书版本：2026-12-03
> 分工：CC 只改代码与本记录；**不进 Play、不截图、不手调场景**；画面/数值验收由用户在游戏内做。

---

## 0. 背景（主 Agent 已摸底）

上一轮已落地三项改动：垃圾降频、小虾材质根因修复与兜底、七彩稀有小虾事件。七彩稀有虾正常要等 90–150s 才刷一只，没法干等验收，需要在现有运行时调试面板里加一个**强制触发**按钮，便于用户在游戏内直接刷出来看变色、命中、奖励。

### 现状关键事实
- 调试面板：`Assets/Scripts/View/SleepBugDebugHud.cs`。所有按钮在 `Build()` 里代码动态创建；已有同类调试入口：垃圾「刷满垃圾/清空垃圾/分类刷出」、鱼群「触发鱼群（50 条）」（静态范式见 `FishSilhouetteField.DebugForceSchool()`：`FindObjectOfType` 取实例 → 先清旧 → 强制刷新 → 重排下次间隔）。
- 面板在 `DeepSeaBootstrap` 第 83–84 行 `AddComponent` + `Bind(...)`；小虾场 `XiaSwimmerField` 在进游戏后（`ActivateGameplayAfterCover`，约 197 行）才 `AddComponent` 挂载，**时序上面板 Bind 时拿不到小虾场引用**。现有 `EnsureTrash()` 就是回调里按需 `FindObjectOfType<TrashSpawner>()`，照搬这个模式即可，**不要改 `Bind` 签名、不要在 Bootstrap 注入小虾场引用**。
- 小虾场：`Assets/Scripts/View/XiaSwimmerField.cs`。
  - 稀有槽位 `_rare`（`Xia` 结构，`T==null` 表示场上没有）；私有 `TrySpawnRare()`（含上限/间隔校验）、`ScheduleNextRare()`（重排 90–150s）、`SpawnAt(bool rare, int i)`（`rare:true` 即七彩虾，挂 `RainbowXiaColorizer`）。
  - 普通虾参数与普通虾逻辑一律不动；稀有常量 `MaxRareXia=1 / RareDropReward=8 / RareSpawnIntervalMin=90f / RareSpawnIntervalMax=150f` 不动。

## 1. 改动白名单（只允许动这些）

1. `Assets/Scripts/View/XiaSwimmerField.cs`（新增一个公开调试触发方法）
2. `Assets/Scripts/View/SleepBugDebugHud.cs`（新增按钮 + 按需查找辅助）
3. `Docs/工程工作记录.md`（末尾追加一条）

**禁止**：改其它 `.cs`；改任何 `.mat / .prefab / .meta / .shader / .anim`；改 Bootstrap 绑定时序与 `Bind` 签名；改普通虾/垃圾/鱼群/奇观既有调试入口；不新增存档字段、图鉴条目、音效或粒子；不顺手重构无关代码。

## 2. 任务 A · 小虾场暴露公开调试触发（XiaSwimmerField.cs）

新增方法：

```
/// <summary>调试：立刻强制刷出一只七彩稀有虾；场上已有则先清旧，便于连点重播。仅调试面板调用。</summary>
public void DebugSpawnRare()
```

实现要求：
1. 若 `_pool == null`（场尚未 `Bind`）：`Debug.LogWarning("[Xia] 调试触发七彩虾：XiaSwimmerField 未初始化")`，直接返回。
2. 若 `_rare.T != null`：先 `Destroy(_rare.T.gameObject)`，`_rare = default`（对齐 `FishSilhouetteField.DebugForceSchool` 先清旧的做法）。
3. 调用现有 `SpawnAt(true, 0)` 得到稀有虾；成功（返回结构 `T != null`）后 `ScheduleNextRare()`（离场/被收集后仍正常排下一只稀有虾）；失败则 `Debug.LogWarning("[Xia] 调试刷七彩虾失败：prefab 不可用")`。
4. 不绕过/不修改 `SpawnAt` 内部的模型加载、动画、材质兜底、变色挂载流程；不改动普通虾 `_pool` 与普通刷出逻辑。

## 3. 任务 B · 调试面板加触发按钮（SleepBugDebugHud.cs）

1. 仿照现有 `EnsureTrash()` 增加按需查找辅助（不强缓存、不改 Bind）：
   ```
   XiaSwimmerField _xia;
   void EnsureXia() { if (_xia == null) _xia = FindObjectOfType<XiaSwimmerField>(); }
   ```
   （若更倾向局部查找也可，与 `EnsureTrash` 风格保持一致即可。）
2. 在现有「触发鱼群（50 条）」按钮（`FishSilhouetteField.DebugForceSchool()` 那一行）**下方**新增一行按钮，文案「刷出七彩稀有虾」，布局尺寸/对齐与面板现有整宽按钮一致（参照「触发水面奇观」「触发鱼群」这类 320 宽整宽按钮）。
3. 按钮回调：
   - `EnsureXia()`；若 `_xia == null`，`Debug.LogWarning("[调试] 场景中没有 XiaSwimmerField，无法触发七彩虾")` 并返回。
   - 否则调用 `_xia.DebugSpawnRare()`；播 `SleepBugAudio.I?.Ui()`；`Debug.Log("[调试] 触发七彩稀有虾")`。
4. 面板 `Build()` 的内容高度按末尾 `y` 自适应（见 `contentRt.sizeDelta` / `prt.sizeDelta` 计算）；新增一行后按现有行间距递减 `y`，不要把既有按钮挤重叠；不需要改滚动区结构。
5. 不在面板 `_info` 文本里加稀有虾计数（本次不做，避免改 `Update` 文本拼接）。

## 4. 验收（逐条给实测值，禁止「应该/大概」）

1. **编译**：域重载后 Console / `Editor.log` 中 `error CS` 0、`warning CS` 0；无新增工程内 `NullReferenceException`。
2. **任务 A**：`XiaSwimmerField` 存在 `public void DebugSpawnRare()`；场未初始化时打 warning 返回；已有七彩虾先清旧再刷；刷成功后会 `ScheduleNextRare()`；普通虾 `_pool`、`MaxXia=2`、普通间隔/奖励未被改动。
3. **任务 B**：面板内出现「刷出七彩稀有虾」按钮；回调按需找小虾场，空场景打 warning、不报错；触发走 `DebugSpawnRare()`；既有垃圾/鱼群/奇观按钮与 `Bind` 签名未变。
4. **未越界**：列出本次实际改动文件清单；白名单外 0 文件改动；素材/meta/shader/prefab 0 改动。

## 5. 工程记录追加

在 `Docs/工程工作记录.md` 末尾追加：

```
### 2026-12-03（CC 执行）
#### 调试面板增加七彩稀有虾触发入口
- 改动文件：<填实际路径>
- 要点：XiaSwimmerField 新增 public DebugSpawnRare()（先清旧七彩虾再强制刷新、成功后排下次间隔）；调试面板新增「刷出七彩稀有虾」按钮，回调按需 FindObjectOfType 小虾场；未改 Bind 签名与普通虾/垃圾/鱼群既有逻辑
- 验证：<填第 4 节实测数字>
```

## 6. 回执要求

按第 4 节 1–4 逐条回应，给实测值与关键代码位置（文件:行号）；没做到写「未完成 + 原因」；不要贴大段无关日志。
