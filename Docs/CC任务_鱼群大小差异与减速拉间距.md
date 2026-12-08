# CC 任务：鱼群个体大小差异化、整体微放大、减速延长、间距拉开

日期：2026-12-03
执行者：CC（deepseek-flash）

## 需求

在现有 50 条鱼群基础上做四点微调：

1. **个体大小差异更明显、整体略放大**（每条大小随机区间变宽，均值上抬）。
2. **速度稍慢一点**，让横穿时长更长。
3. **鱼与鱼间距拉开**（队形更疏，不要糊成一坨）。
4. 保持 50 条、弧线 + 行波流线、出画范围（Y +2~4、出生 X ±9~11）不变。

## 改动范围（只改 `FishSilhouetteField.cs` 常量与队形三行）

### 常量

```csharp
const float SchoolFishSize = 1.10f;      // 0.95 → 1.10（整体略放大）
const float SchoolSpeed = 3.2f;          // 4.0 → 3.2（再慢 20%，可见时长更长）
```

新增/调整队形常量（替换原来的字面量）：

```csharp
const float SchoolSpreadX = 7.0f;        // 队形沿运动方向的半宽（原 5.0 → 7.0）
const float SchoolJitterX = 0.60f;       // X 抖动（原 0.45 → 0.60）
const float SchoolSpreadY = 1.80f;       // 高度半幅（原 1.4 → 1.8）
const float SchoolSpreadZ = 0.80f;       // 深度半幅（原 0.6 → 0.8）
const float SchoolSizeMin = 0.65f;       // 单条尺寸下限倍率（原 0.75 → 0.65）
const float SchoolSizeMax = 1.45f;       // 单条尺寸上限倍率（原 1.25 → 1.45）
```

### 队形（`TrySpawnSchool` 内循环）

- `ox = -SchoolSpreadX + 2f * SchoolSpreadX * i / (SchoolFish - 1) + Random.Range(-SchoolJitterX, SchoolJitterX)`
- `oy = Random.Range(-SchoolSpreadY, SchoolSpreadY)`
- `oz = Random.Range(-SchoolSpreadZ, SchoolSpreadZ)`
- 单条尺寸：`uniform = (SchoolFishSize * Random.Range(SchoolSizeMin, SchoolSizeMax)) / Mathf.Max(meshSize, 0.01f)`

## 硬约束

- `SchoolFish = 50`、`SchoolZ = 8.5`、`SchoolSpawnSideMin/Max = 9/11`、`SchoolYMin/Max = 2/4`、`SchoolDespawnDist = 26`、`SchoolIntervalMin/Max = 28/45` **全部不变**。
- 弧线（`SchoolCurlAmp = 0.9`、`SchoolCurlWave = 12`）与行波（`SchoolFishWaveAmp = 0.32`、`SchoolFishWaveLag = 0.14`、频率字面量 `0.35`）**全部不变**。
- `School.BaseY` 记录与读取逻辑不变（仍以 spawn 时的 `oy` 为基准）。
- 不动单鱼系统、`WonderSilhouetteField`、`SleepBugDebugHud`、prefab/材质/shader。

## 验收

1. `Assembly-CSharp.dll` 时间戳刷新，`Editor.log` 内 `error CS` = 0。
2. 回读确认：`SchoolFishSize = 1.10f`、`SchoolSpeed = 3.2f`、`SchoolSpreadX = 7.0f`、`SchoolSizeMin/Max = 0.65/1.45`；队形三行已改用常量。
3. `Docs/工程工作记录.md` 追加一条 2026-12-03 记录：主题「鱼群个体大小差异化 + 减速 + 拉间距」+ 涉及文件 + 要点（尺寸 0.65~1.45×1.10、速度 4.0→3.2、队形 X±7 / Y±1.8 / Z±0.8）+ 验证状态。
