# CC 任务：调试面板加「触发鱼群」按钮（随时播放鱼群效果）

日期：2026-12-03
执行者：CC（deepseek-flash）

## 需求

鱼群目前靠 28–45 秒随机出现，调效果没法等。要在运行时调试面板上加一个按钮，点一下**立刻播放一次 10 条鱼群的横穿**；连点可以重播（已有鱼群先销毁再重新生成）。

## 改动范围（两个文件）

### 1. `SleepBug_unity/Assets/Scripts/View/FishSilhouetteField.cs`

新增静态调试入口（放在 `DestroySchool` 附近）：

```csharp
/// <summary>调试：立刻播放一次鱼群横穿（已有鱼群先清掉，便于连点重播）。</summary>
public static void DebugForceSchool()
{
    var f = Object.FindObjectOfType<FishSilhouetteField>();
    if (f == null) { Debug.LogWarning("[FishSchool] 场景中没有 FishSilhouetteField，无法触发鱼群"); return; }
    if (f._school.Root != null) f.DestroySchool();
    f.TrySpawnSchool();
    f._nextSchoolAt = Time.time + Random.Range(SchoolIntervalMin, SchoolIntervalMax);
    Debug.Log("[FishSchool] 调试触发鱼群：" + SchoolFish + " 条，速度 " + SchoolSpeed + "，Z +" + SchoolZ);
}
```

要求：
- 只加这一个方法，不改 `TrySpawnSchool` / `LateUpdate` / 常量取值。
- 若 `_prefab`、`_shared` 为空（资源缺失），`TrySpawnSchool` 自身会直接返回，不要额外抛异常。

### 2. `SleepBug_unity/Assets/Scripts/View/SleepBugDebugHud.cs`

在「触发水面奇观」按钮之后（当前约第 160–163 行，`y -= 40f;` 之后）追加一行按钮，宽度与上一个大按钮一致（320×36）：

```csharp
MakeButton(_panel.transform, "触发鱼群（10 条）",
    new Vector2(10f, y), new Vector2(320f, 36f),
    new Vector2(0f, 1f), new Vector2(0f, 1f)).onClick.AddListener(() => FishSilhouetteField.DebugForceSchool());
y -= 40f;
```

要求：
- 位置紧接「触发水面奇观」下方，后续「深度奇观」标题的 y 会自动顺延，**不要手写死其它按钮的 y**。
- 按钮文案固定为「触发鱼群（10 条）」。
- 不新增开关、不做条件编译；该面板本身已在 `SLEEPBUG_DEV` 下进包。

## 硬约束

- 不改鱼群参数（10 条 / 速度 7.0 / Z +8.5 / 28–45 秒间隔）。
- 不动「触发水面奇观」及深度奇观那一整段调试逻辑。
- 不动 `WonderSilhouetteField`（`ZBehindJelly = 5` 保持）。
- 不动任何 prefab / 材质 / shader。

## 验收

1. `Assembly-CSharp.dll` 时间戳刷新，`Editor.log` 内 `error CS` = 0。
2. 回读确认：`DebugForceSchool` 为 `public static`，内部先 `DestroySchool()` 再 `TrySpawnSchool()`；`SleepBugDebugHud` 里按钮文案「触发鱼群（10 条）」存在且调用该方法。
3. `Docs/工程工作记录.md` 追加一条 2026-12-03 记录：主题「调试面板加触发鱼群按钮」+ 涉及文件 + 要点（连点重播、间隔重置、不吃 28–45 秒随机）+ 验证状态。
