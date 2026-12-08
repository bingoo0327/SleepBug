# CC 任务：奇观剪影片 Z 轴后移 5 单位（避免与主角水母穿插）

日期：2026-12-03
执行者：CC（deepseek-flash）

## 背景

奇观剪影（`WonderSilhouetteField`）现在与主角水母**同 Z**（`jelly.z`），平面与角色发生穿插。要求在片与角色之间留出深度间隔：把剪影片的 Z 往场景深处挪 **5 个单位**（即 `jelly.z + 5`），X 与 Y 的现有逻辑全部保持不变。

## 改动范围（只改 2 个分支的 Z）

文件：`SleepBug_unity/Assets/Scripts/View/WonderSilhouetteField.cs`

1. 新增私有常量（放在类字段区附近）：
   ```csharp
   /// <summary>剪影片相对角色的 Z 深度间隔：与角色同 Z 会穿插，统一后移 5 单位。</summary>
   const float ZBehindJelly = 5f;
   ```

2. `CreateInternal` 的 2D 分支（约第 86–89 行）：
   ```csharp
   go.transform.position = new Vector3(
       jelly.x,
       jelly.y - yBelow + size * 0.5f,
       jelly.z + ZBehindJelly);
   ```

3. `BuildPrefabInternal`（约第 137–140 行）：
   ```csharp
   go.transform.position = new Vector3(
       jelly.x,
       jelly.y - yBelow,
       jelly.z + ZBehindJelly);
   ```
   注意：该分支随后还有一次 `go.transform.position += Vector3.up * (...)` 的底边对齐，**那一步不要动**，它只改 Y。

## 硬约束

- 只改 Z 的取值来源，其余数学（`yBelow`、`size`、底边对齐、包围盒、渐入材质、renderQueue）一律不动。
- `BuildModelInternal`（3D 模型版，已有 `zBehind 5.5–9.5`）**不要动**。
- 不动 `LateUpdate`（只按 Y 判断出镜销毁，Z 不会被重写回 `jelly.z`）。
- 不动 `DespawnBelowY`、`FadeInDur`、`LevelAlpha`、`FogMul`。
- 不动 FishSilhouetteField、DeepBackdrop、GodRayRig、BubbleSystem。

## 验收

1. `Assembly-CSharp.dll` 时间戳刷新，`Editor.log` 内 `error CS` = 0。
2. 回读确认：2D 分支与 Prefab 分支均为 `jelly.z + ZBehindJelly`，常量为 `5f`；模型分支仍是 `jelly.z + zBehind`。
3. `Docs/工程工作记录.md` 追加一条 2026-12-03 记录：主题「奇观剪影片 Z 后移 5（去穿插）」+ 涉及文件 + 要点（同 Z 导致穿插，改为 `jelly.z + 5`，2D 与 Prefab 两支同步）+ 验证状态。
