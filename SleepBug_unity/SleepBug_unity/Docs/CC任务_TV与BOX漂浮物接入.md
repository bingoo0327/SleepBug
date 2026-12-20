# CC 任务：TV（试用皮肤）与 BOX（随机奖励箱）两个 3D 漂浮物接入工程

## 一、目标目录（所有改动限定在此工程内）
- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- Unity 版本：2022.3.62f3；脚本在 `Assets/Scripts/`。

## 二、背景与现状（已摸底，直接采信，不要重新通读无关源码）
现有「试用皮肤」漂浮物是 `Assets/Scripts/View/TrialBubbleSpawner.cs`，视觉是运行时拼的 World Space Canvas（气泡底托 + 广告图标 + 「试用皮肤」文字）。本次要把它换成 3D 电视模型；同时新增一个 3D 奖励箱模型漂浮物。两者都像现有垃圾模型那样在海里漂浮，点击触发广告。

参照系（务必先读这几个文件，照抄其漂浮/回收/命中/绑定口径）：
- `Assets/Scripts/View/TrashSpawner.cs`：垃圾漂浮（水平漂移 + 缓慢下沉 + 正弦上下浮动 + 缓慢自转）、飘出边界回收、屏幕距离 160px 优先 + 射线包围盒命中、`AddDrops(int)` 水滴入账。
- `Assets/Scripts/View/TrialBubbleSpawner.cs`：试用漂浮物的生成计时、试用期锁定、点击回弹、`HitsAt` / `TryTapAt` 接口形态。
- `Assets/Scripts/Core/DeepSeaBootstrap.cs`：各 Spawner 的 `AddComponent` → `Bind(scroll.WorldRoot, drift, hud)` → 进玩法后 `SpawningEnabled = true` 的生命周期接法（对照 `_trash`、`_trialBubble`）。
- `Assets/Scripts/Core/InputHandler.cs`：`HitsCollectable` / `TryCollect` 两条命中链（当前顺序：试用气泡 → 垃圾 → 小虾）。
- `Assets/Scripts/Core/SleepBugAd.cs`：广告封装 `ShowRewarded(string reason, Action<bool> onDone)`，回调 true=看完、false=取消/失败/占位。
- `Assets/Scripts/Core/WonderCodex.cs`：`Entry{Id,Title,Desc,ZoneIndex,Level,UnlocksForm}`；`PoolForZone(int zone)` 取带内奇观；`WonderCodexProgress.IsDiscovered(id)` / `MarkSeen(id, depth)`。
- `Assets/Scripts/Core/WonderDirector.cs`：`GrantAndToast(Entry)` 的入账 + 弹窗 + 解锁生物处理口径（参照它做 BOX 开奖入账，不要重复造一套弹窗体系）。
- `Assets/Scripts/Core/DepthZoneSystem.cs`：`DepthZoneSystem.Instance.CurrentIndex` 取当前带索引；`DriftSystem.Depth` 取当前深度。
- `Assets/Scripts/Editor/TrashPrefabTool.cs`：FBX → Resources 预制体的处理口径（剥碰撞体、关阴影、归一化高度、材质转 TrashUnlit 并读内嵌 DiffuseColor）。

## 三、资产接入（TV / BOX 两个模型）

### 1. 拷贝模型到 Art 目录
源文件（工程外，只读源）：
- `I:\NewWork2026\SleepBug\3D文件\TV.fbx`
- `I:\NewWork2026\SleepBug\3D文件\Box.fbx`

拷入：
- `Assets/Art/Environment/AdFloat/TV.fbx`
- `Assets/Art/Environment/AdFloat/Box.fbx`

FBX meta 由 Unity 刷新生成；不要拷贝 `.mb`、`.zpr`、`.prj` 等源文件进工程。FBX 口径：单网格、Lambert 单材质、无外部贴图引用、无动画片段，按垃圾 FBX 同样的导入设置（globalScale 1、useFileUnits/useFileScale 1、无动画、addColliders 0、materialImportMode 2、meshCompression 1）。

### 2. 生成 Resources 预制体
输出：
- `Assets/Resources/Environment/AdFloat/TV.prefab`
- `Assets/Resources/Environment/AdFloat/Box.prefab`
- 材质输出到 `Assets/Resources/Materials/AdFloat/`（参照 `Assets/Resources/Materials/Trash/` 的 `M_<名>_<槽>.mat` 命名）。

处理口径（参照 TrashPrefabTool）：
- 剥掉所有碰撞体；关闭投射/接收阴影；Flat Shading、低多边形、低饱和冷色，不贴硬阴影。
- 归一化高度：垃圾目标高度 0.48；TV 与 BOX 取相近尺寸（BOX 可略大一点点），在预制体里定一个合理世界尺寸，不要运行时再压成固定值。
- 材质转 `SleepBug/TrashUnlit`（找不到则回退 URP/Unlit、Sprites/Default），读 FBX 内嵌 Lambert DiffuseColor 写进 `_BaseColor`/`_Color`；无贴图引用。
- 路径映射可在 `SleepBugAssets` 增加 `AdFloatPrefab(string id)`（返回 `Environment/AdFloat/<id>`），或在 Spawner 内 `Resources.Load<GameObject>("Environment/AdFloat/TV")`，二选一，风格与现有 `TrashPrefab` 一致。

## 四、代码改造

### 1. TV（试用皮肤入口）：把 `TrialBubbleSpawner.cs` 的视觉换成 3D 电视模型
- 保留现有类名 `TrialBubbleSpawner`、`Bind` 签名、`SpawningEnabled`、`HitsAt`、`TryTapAt`、`LiveCount`，避免动 Bootstrap/InputHandler 的引用。
- 移除运行时 World Space Canvas 构建（`BuildVisual` 里的底托/图标/文字），改为从 Resources 加载 `TV.prefab` 作为视觉根节点；根节点可命名 `TrialTV`。
- 漂浮行为参照垃圾：从视野顶部/左右边缘外出生，水平漂移 + 缓慢下沉 + 正弦上下浮动 + 缓慢自转，飘出边界回收；出生 z 与现有 SpawnZ 口径接近（TV 原 SpawnZ=1.4）。
- 刷新节奏保留：间隔 24~36 秒；同屏最多 1 个；试用期内（`MorphShop.IsTrialActive`）不刷新且计时暂停，试用结束重置计时。
- 点击逻辑保留：命中后播 `SleepBugAudio.Tap()`、做一次放大回弹，然后调用 `MorphShopPanel.StartTrialFlow()` 走现有试用广告/确认流程；气泡立即退出活体列表，回弹结束后隐藏回收。
- 命中判定：参照垃圾 `FindHitIndex`，屏幕距离优先（半径可沿用 110px，或按模型包围盒调整到合理值）+ 射线包围盒兜底。

### 2. BOX（随机奖励箱）：新建 `Assets/Scripts/View/RewardBoxSpawner.cs`
行为参照 `TrialBubbleSpawner` / `TrashSpawner`：
- 暴露 `Bind(Transform scrollRoot, DriftSystem drift, DepthHUD hud)`、`SpawningEnabled`、`HitsAt(Vector3)`、`TryTapAt(Vector3)`、`LiveCount`。
- 同屏最多 1 个；刷新间隔 30~45 秒；开出奖励后立即回收，下一轮重新计时（不做长时间锁定）。出生/漂移/下沉/浮动/自转/回收边界与 TV/垃圾同口径。
- 点击流程：点击 → `SleepBugAd.ShowRewarded(SleepBugAd.ReasonMorphTrial, 回调)`（本期 BOX 先复用皮肤试用广告位，不新增 reason / 广告位 ID）。
  - 回调 true（看完）：按下面概率开奖，入账并弹窗反馈。
  - 回调 false（取消 / 失败 / 占位未看完）：不开奖，BOX 回收并重置计时。
  - 广告 `Busy` 防重入沿用现有封装；重复点击不重复请求。

#### 开奖概率（合计 100%，档位权重按下表）
| 档位 | 概率 | 奖励 |
|---|---|---|
| L5 | 0.02 | 解锁当前带 L5 未发现奇观 |
| L4 | 0.08 | 解锁当前带 L4 未发现奇观 |
| L1–3 | 0.15 | 解锁当前带 L1/L2/L3 未发现奇观 |
| 大水滴 | 0.25 | +200 水滴 |
| 小水滴 | 0.50 | +100 水滴 |

#### 选奇观与兜底规则
- 当前带取 `DepthZoneSystem.Instance.CurrentIndex`；候选池 = `WonderCodex.PoolForZone(zone)`，过滤 `!WonderCodexProgress.IsDiscovered(id)`。
- L5 档：池内 `Level == 5`；L4 档：`Level == 4`；L1–3 档：`Level ∈ {1,2,3}` 合并随机。
- 兜底：抽到奇观档但当前带该等级（L1–3 为该合并池）已无未发现奇观时，降级发 **+100 水滴**，不跨带重选、不重掷。
- 入账：
  - 解锁奇观：`WonderCodexProgress.MarkSeen(id, _drift.Depth)`；有 `UnlocksForm` 且未解锁时，参照 `WonderDirector.GrantAndToast` 走 `SurfaceWonder.I.PlayEntry` 弹窗（含解锁生物提示）；已解锁则 `MorphShop.Unlock(UnlocksForm)`。
  - 水滴：`TrashSpawner.AddDrops(n)`（`FindObjectOfType<TrashSpawner>()`，参照 GrantAndToast）。
  - 弹窗反馈：复用现有 `SurfaceWonder` 体系弹一条奇观卡；本期 BOX 开出的奇观**不强制**在海里生成剪影（参照 GrantAndToast 的弹窗部分即可，剪影生成不做硬性要求）。
- 开奖结果要有可见反馈（弹窗/水滴入账），不能静默发奖。

### 3. Bootstrap 接入
在 `DeepSeaBootstrap.cs` 中，对照 `_trash` / `_trialBubble` 的接法：
- `AddComponent<RewardBoxSpawner>()`；`Bind(scroll.WorldRoot, _drift, _hud)`；展示期 `SpawningEnabled = false`；进玩法后与垃圾/TV 同时 `SpawningEnabled = true`。
- 与现有三个 Spawner 同开同关，不引入新的显隐开关。

### 4. InputHandler 命中链
在 `InputHandler.cs` 中新增 `_rewardBox` 字段（参照 `_trialBubble`，`Update` 里 `FindObjectOfType` 兜底），把 BOX 加入 `HitsCollectable` 与 `TryCollect` 两条链，顺序：TV → BOX → 垃圾 → 小虾。

## 五、允许改动的文件清单（不要越界改无关文件）
新增：
- `Assets/Art/Environment/AdFloat/TV.fbx`（+ `.meta`）
- `Assets/Art/Environment/AdFloat/Box.fbx`（+ `.meta`）
- `Assets/Resources/Environment/AdFloat/TV.prefab`（+ `.meta`）
- `Assets/Resources/Environment/AdFloat/Box.prefab`（+ `.meta`）
- `Assets/Resources/Materials/AdFloat/*.mat`（+ `.meta`）
- `Assets/Scripts/View/RewardBoxSpawner.cs`（+ `.meta`）
- `Docs/工程工作记录.md`（追加本次记录）

修改：
- `Assets/Scripts/View/TrialBubbleSpawner.cs`（视觉换 3D TV）
- `Assets/Scripts/Core/DeepSeaBootstrap.cs`（接入 BOX Spawner）
- `Assets/Scripts/Core/InputHandler.cs`（命中链加 BOX）
- `Assets/Scripts/Core/SleepBugAssets.cs`（如需补 AdFloat 路径映射）

## 六、明确不做（边界）
- 不新增微信广告位 ID、不新增 reason；BOX 本期复用 `ReasonMorphTrial`。
- 不改现有三个广告位、不改试用时长（`MorphShop.TrialDurationSeconds=900`）、不动奇观目录 `WonderCodex.Entries` 数据、不动垃圾/小虾/潮涌井/底栏三入口逻辑。
- 不做调试面板改动；不进 Play、不截图、不做 UI 观感验收（UI/模型尺寸/漂浮节奏由用户实机验收）。
- 不重构无关代码、不格式化整文件、不调整与本任务无关的样式/数值。
- 不提交 git、不打包。

## 七、验收标准（CC 自测必须满足）
1. `dotnet build Assembly-CSharp.csproj --no-incremental -v:m -nologo` 生成成功，**0 error**；存量豁免 warning（`TideWellPreview.cs` CS0649×7、`WxEditor` CS0414×1）不得新增。
2. 两个预制体在 Resources 下可被 `Resources.Load` 加载，材质已赋值、无碰撞体、阴影关闭、尺寸归一化合理。
3. BOX 概率档位合计 100%；兜底降级 100 水滴逻辑正确；解锁奇观/水滴入账路径与现有 GrantAndToast 一致。
4. TV 与 BOX 都能在进玩法后按各自节奏漂浮、可命中、点击触发广告链路；试用期 TV 不刷新。
5. 在 `Docs/工程工作记录.md` 追加一条记录：日期 + 主题 + 涉及文件 + 要点 + 验证状态（编译 0 error、存量 warning 清单、待实机验收项）。
6. 完成后简报写清：改了什么、落在哪些路径、可否回滚；未通过项贴原始报错。
