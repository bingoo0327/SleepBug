# CC 任务：宝箱水滴入账 —— 接入滴答音效 + 图标跟节奏脉冲 + 数字逐档跳加

## 背景与上一轮偏差

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3）。
- 宝箱水滴入账反馈当前实现（#202）：箱子飞水滴缩小 → 落地入账 → 图标+数字 1 秒内 1.0↔1.8 来回 **2 轮**缩放；数字**直接显示真实值、没有累加**；入账播现有 `Collect()`（`sb_pick_soft`）。
- 用户纠正三点：
  1. **音效**：要接入用户提供的滴答「滴滴滴」音效，代表水撞到水滴图标上（宝箱水滴入账播放）。
  2. **图标缩放**：不是固定来回 2 次，而是**跟着音效节奏**激烈地放大缩小、来来回回；节奏对齐声音。
  3. **数字**：不是数字放大，而是**从旧值按 +5 / +10 逐档跳加上升**（如 101 → 105 → 110 …），节奏也跟声音。

## 素材接入

- 源文件：`I:\NewWork2026\我是摆摊王小游戏\KingOfSales\assets\art_asm\audio\sfx\sfx_wheel_tick.mp3`
- 目标：深海工程 `Assets/Resources/Audio/Sfx/sfx_wheel_tick.mp3`（拷贝到该目录；`.meta` 由 Unity 导入生成新 GUID，**不要复制摆摊王的 meta**）。
- `Assets/Scripts/Core/SleepBugAssets.cs` 新增常量：
  `public const string SfxDropTick = "Audio/Sfx/sfx_wheel_tick";`
- 播放复用现有通用入口 `SleepBugAudio.PlaySfx(path, vol, pitch)`（`SleepBugAudio.cs` L610），无需新写播放方法；若需预热可在启动加载段登记 `LoadSfxCached(SfxDropTick)`。

## 改动一：宝箱入账播滴答音（RewardBoxSpawner.cs）

- `DepositDrops`（L579）：宝箱水滴档入账时，用 `SleepBugAudio.I?.PlaySfx(SleepBugAssets.SfxDropTick, 音量)` 替代本档的 `Collect()`。
- **只改宝箱这条水滴入账音**；垃圾收集、小虾收集仍走原有 `Collect()`，不动。
- 音量/回退口径参照现有音效；素材缺失时 `PlaySfx` 现有 warning 口径保留。

## 改动二：数字逐档跳加（DepthHUD.cs）

- 恢复上一轮被删掉的数字累加滚动（参照 #201 口径）：
  - 入账前取 `from = trash.WaterDrops`，入账后 `to = trash.WaterDrops`；
  - 数字从 `from` 逐档加到 `to`，步长按 **+5** 一档（100/200 量级自适应档数，控制在 8~15 档），显示形如 101→105→110 的跳加；
  - 动画总时长**对齐滴答音效 clip.length**（用 `AudioClip.length` 取时长，不要写死 1 秒）；
  - 结束停在真实新值，不停在中间档位；`Refresh` 动画期间不把累加值冲掉。
- 数字是**数值跳加上升**，不是数字文本放大；文本字号/颜色/对齐不变。

## 改动三：图标跟节奏激烈脉冲（DepthHUD.cs）

- 去掉固定 `GainPulseRounds = 2` 的写法；图标脉冲跟随音效节奏在 **1.0 ↔ 1.8** 之间激烈来回缩放，脉冲时长对齐音效 clip.length。
- 图标与数字同一时间轴、同一总时长；脉冲幅度峰值 1.8，结束 `localScale` 归 1。
- 图标引用沿用现有 `_dropIconIcon / _dropIcon`；数字文本为现有 `_drops`。

## 节拍对齐的限制（需在记录里注明）

- 工程侧无逐声节拍检测，本次按**音效 clip.length 均分节奏**推进图标脉冲与数字档位；滴答几声对应几次脉冲，需用户真机听感后微调。
- 轮次密度、步长、峰值时长请留成 `DepthHUD` 内常量（参照现有 `GainPulseDuration/Peak/Rounds` 命名），便于后续只调参数。

## 不改动项（禁区）

- 不改水滴奖励数值（100/200/100 降级）、概率、报幕文案与样式、其他 Spawner/面板。
- 奇观解锁分支（`GrantWonder` / `GrantWonderEntry`）不触发水滴动画；垃圾/小虾收集原有 `OnCollected` 脉冲与 `Collect` 音保留，不被取代。
- 不动 `SleepBugAd`、`SurfaceWonder`、`WonderDirector`、存档结构。
- 不打包导出、不 git 提交、不进 Play 截图；动画与音效观感由用户在 Unity 内验收。

## 验收标准（缺一项不算完成）

- Unity 编译 **0 error**（存量 warning 保留，不新增 error）。
- 宝箱水滴档：入账播滴答音；数字从旧值逐档 +5 跳到新值；图标跟节奏激烈 1.0↔1.8 来回；动画时长对齐音效；奇观档不触发；垃圾/小虾收集原反馈不受影响。
- 在 `Docs/工程工作记录.md` 末尾追加一条简短记录：日期（2026-12-12）+ 主题 + 涉及文件 + 要点 + 验证状态（含节拍按 clip.length 均分的限制）。
