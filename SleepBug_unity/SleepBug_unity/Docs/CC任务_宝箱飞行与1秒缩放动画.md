# CC 任务：宝箱飞水滴缩小 + 图标/数字 1 秒缩放动画（替换上一轮累加滚动）

## 背景

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3）。
- 上一轮在宝箱水滴入账上做了：数字逐档累加滚动 + 图标 3 轮脉冲（峰值 1.28），落地于
  - `Assets/Scripts/View/RewardBoxSpawner.cs`（`GrantDrops` 接入 `OnDropsGranted`）；
  - `Assets/Scripts/View/DepthHUD.cs`（`OnDropsGranted` / `AdvanceGainDisplay` / `DropGainIconPulse`，L803-881）。
- 本次按用户新口径**替换**上一轮方案，不要保留数字累加滚动。

## 最终流程（仅开奖成功的水滴档）

1. 激励视频看完 → 宝箱从当前位置**飞向底栏水滴图标位置**；飞行过程中箱子**同时等比缩小**。
2. 箱子飞到水滴位置后缩小到消失（隐藏并回收计时）。
3. 箱子消失后，底栏**水滴图标 + 下方数字**播放 **1 秒**缩放动画：在 **100% ↔ 180%**（1.0 ↔ 1.8）之间快速来回放大缩小，图标与数字同一时间轴、幅度一致；结束停回 100%。

## 改动一：宝箱飞行缩小（RewardBoxSpawner.cs）

- 参照 `TrashSpawner` 收集飞水滴的现成 Flyer 写法（`TrashSpawner.cs` L380-390：记录起点 `From`、基线 `Scale0`，每帧 `LerpUnclamped` 到水滴屏幕坐标对应的世界点，`localScale = Scale0 * (1 - ease)`，到达后入账）；`DepthHUD.DropIconScreenPosition()` 取水滴图标屏幕坐标。
- 飞行结束箱子隐藏/回收后，再触发 HUD 收获缩放动画（改动二）。
- 真实水滴仍由 `trash.AddDrops(n)` 一次性写入存档；动画只作用于显示层，不改真实数值/概率。
- **取消 / 广告失败 / 奇观档**：维持现有 `Recycle()` 直接回收行为，不做飞行缩小、不触发水滴缩放动画。

## 改动二：图标 + 数字 1 秒缩放（DepthHUD.cs）

- **去掉**上一轮的数字逐档累加滚动：移除/停用 `AdvanceGainDisplay` 及 `_gainFrom/_gainTo/_gainSteps/_gainStepValue/_gainDisplay` 档位推进逻辑；数字直接显示真实入账值（`trash.WaterDrops`，仍走 `FormatDropCount` 格式化），不停在中间累加值。
- 1 秒内图标与数字文本同步做 **1.0 ↔ 1.8** 来回缩放（正弦来回即可，参照现有 `DropGainIconPulse` 的 `Abs(Sin)` 写法），时长固定 **1.0s**；结束 `localScale` 归 1。
- 图标引用沿用现有 `_dropIconIcon / _dropIcon`；数字文本为现有 `_drops`。两者缩放幅度、时间轴保持一致。
- 动画期间 `Refresh` 不得用真实值把缩放状态冲掉；动画结束回到正常显示。

## 改动三：音效（不改音频文件）

- **不裁剪、不替换、不新增音频素材**；入账仍播现有 `SleepBugAudio.I?.Collect()`（`sb_pick_soft`，缺失回退落水音）。
- 只把音效播放节奏对齐到这套 1 秒收获反馈，避免拖尾；现有音量/回退口径不变。

## 不改动项（禁区）

- 不改水滴奖励数值（100/200/100 降级）、概率、广告位 ID、报幕文案与样式、其他 Spawner/面板。
- 奇观解锁分支（`GrantWonder` / `GrantWonderEntry`）不触发水滴动画；垃圾正常收集原有 `OnCollected` 脉冲保留，不被取代。
- 不动 `SleepBugAd`、`SurfaceWonder`、`WonderDirector`、存档结构。
- 不打包导出、不 git 提交、不进 Play 截图；动画观感由用户在 Unity 内验收。

## 验收标准（缺一项不算完成）

- Unity 编译 **0 error**（存量 warning 保留，不新增 error）。
- 水滴档：箱子飞水滴位置并缩小消失 → 图标+数字 1 秒内 1.0↔1.8 来回缩放；无数字累加滚动；奇观档不触发；垃圾收集原反馈不受影响；音效未改素材。
- 在 `Docs/工程工作记录.md` 末尾追加一条简短记录：日期（2026-12-12）+ 主题 + 涉及文件 + 要点 + 验证状态。
