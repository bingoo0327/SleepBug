# CC 任务：奖励宝箱解锁奇观时补海中剪影生成

## 背景与根因

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`。
- 反馈：通过奖励宝箱开出奇观时，**只出现文字报幕，没有出现奇观的海中剪影背景图**。
- 排查结论（已对照正常流程）：
  - 正常奇观流程 `Assets/Scripts/Core/WonderDirector.cs`：`GrantAndToast(e)` 入账 + 文字报幕后，立即 `WonderSilhouetteField.CreateBelow(_follow, e)` 在角色下方渐现剪影（见 `EncounterRoutine` L104-109）。
  - 宝箱 `Assets/Scripts/View/RewardBoxSpawner.cs` 的 `GrantWonderEntry(WonderCodex.Entry e)`：只做了 `WonderCodexProgress.MarkSeen` + `SurfaceWonder.I.PlayEntry(...)` 文字报幕，**没有调 `WonderSilhouetteField` 生成剪影**；方法注释也写明「不生成海中剪影」。这就是只出文字、不出剪影的根因。

## 目标

宝箱开出奇观（奇观档位）解锁后，除文字报幕外，**在角色下方渐现对应的海中剪影**，口径对齐 WonderDirector 正式流程。

## 允许改动的文件

- 仅 `Assets/Scripts/View/RewardBoxSpawner.cs`。
- 其余文件一律不动。

## 具体要求

1. **解析跟随目标 follow**（参照 `SleepBugDebugHud.DebugShowWonderSilhouette` 的既有写法）：
   - `FindObjectOfType<JellyViewController>()`，取 `jelly.Jelly`；
   - 水母为空时退化用 `_drift.transform`；
   - 两者都空则跳过剪影，`Debug.LogWarning` 兜底，不抛空引用、不阻断报幕。
2. **补剪影生成**：
   - 在文字报幕 `PlayEntry(...)` 之后（与文字卡同帧开始渐入）调 `WonderSilhouetteField.CreateBelow(follow, e)`；返回 `null`（剪影资源缺失等）不阻断后续流程。
   - 注意 `GrantWonderEntry` 里「无 `SurfaceWonder.I` → `_hud?.ShowMilestone(...)` 后直接 `return`」的分支，**该分支同样要补上剪影生成**，不要只改有报幕的分支。
3. **更新注释**：把方法注释里「不生成海中剪影」改为「生成海中剪影，对齐 WonderDirector」。

## 不改的部分（禁区）

- 开奖档位（Legendary/Epic/Rare/BigDrops）与概率、`GrantDrops` 水滴逻辑、水滴/奇观掉落规则。
- 报幕文案、提示音、UI 排版。
- 其他 Spawner（垃圾 / 试用电视 / 鱼群 / 虾）与 `SleepBugAd`、`SurfaceWonder`、`WonderDirector` 代码。
- 不新增第三方 SDK 直调。

## 验收标准（缺一项不算完成）

- Unity 工程编译 **0 error**（存量 warning 保留，不新增 error）。
- 宝箱奇观档：文字报幕 + 角色下方海中剪影同时出现；水滴档行为不变。
- 在 `Docs/工程工作记录.md` 末尾追加一条简短记录：日期（2026-12-12）+ 主题 + 涉及文件 + 要点 + 验证状态。
- **不要** git 提交、不要打包导出、不要进 Play 截图；剪影位置、渐入与报幕配合由用户在 Unity 验收。
