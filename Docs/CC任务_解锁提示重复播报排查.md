# CC 任务（只读排查）：白色解锁事件字幕 / 潮涌入口提示每次登录重复播报

## 目标目录（cwd，必须显式指定）
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 用户现象（真机/微信端反馈）
- 一些**白色的事件解锁字幕/图鉴解锁弹窗**（垃圾首次、荧光小虾首次、奇观/事件解锁等），**每次重新登录都会再播一次**，预期一次性解锁后下次不再播报。
- **潮涌玩法入口**的提示（解锁弹窗 / 「开始游戏」高亮引导）也每次登录重新提示。
- 背景：刚做完一轮存档加固（深度回退问题），编辑器磁盘 `save.json` 里 `firstTrashToast=1、firstXiaToast=1、tideUnlockToast=1、tideStartGuideDone=1、guideDone=1` 都已落盘正常；微信端水滴能保留。需要判断这些重复播报是「标记没读回」「触发时序误判」「另一套内存态未持久化」还是「读档失败兜底把标记清 0」。

## 已知对象与代码位置（供快速进入，不要跳过自行核实）
- 存档一次性标记：`Assets/Scripts/Core/SleepBugSave.cs`
  - 字段：`firstTrashToast / firstXiaToast / tideUnlockToast / rankUnlockToast / tideStartGuideDone / guideDone`。
  - 读取：`IsFirstTrashToastDone / IsFirstXiaToastDone / IsTideUnlockToastDone / IsRankUnlockToastDone / IsTideStartGuideDone / IsGuideDone`（注意 `_data==null` 时返回 false，即视为未完成）。
  - 写入：`MarkFirstTrashToastDone / MarkFirstXiaToastDone / MarkTideUnlockToastDone / MarkRankUnlockToastDone / MarkTideStartGuideDone / MarkGuideDone`，内部置 1 后 `Flush`。
  - 上一轮加固新增：三态读档、坏档保护、`DepthHydrated` 深度回写门控、原子写、深度 PlayerPrefs 镜像、保护模式本局不写主档。
- 引导播报：`Assets/Scripts/Core/NewbieGuide.cs`
  - `NotifyFirstTrashUnlock`（垃圾首次图鉴窗）、`NotifyFirstXiaUnlock`（小虾首次图鉴窗）。
  - `OnDropletsChanged`（达 200 滴揭开潮涌井）→ `RevealTideWellRoutine`（`first = !IsTideUnlockToastDone`，first 才 Mark+播解锁窗+按钮脉冲）。
  - `OnTidePanelShown` / `OnTidePlayClicked`（开始游戏高亮，`IsTideStartGuideDone` 门控）。
  - `TryAutoStart` → `ApplyHudGates`（潮涌可见性）。
- 图鉴/奇观见过记录：`Assets/Scripts/Core/WonderCodex.cs` 的 `WonderCodexProgress`（PlayerPrefs `PrefSeen/PrefStat`）。
- 其它 PlayerPrefs 持久化：`MorphShop`（形态解锁/装备/试用）、`SleepBugAudio`（音量/静音/夜间）。
- 触发入口：`Assets/Scripts/Core/DeepSeaBootstrap.cs` 启动协程（`Ensure` 读档 → AddComponent 各系统 → `save.Bind` → HUD Build → `Trash.Bind` 灌水滴 → `Flush("boot")` → `NewbieGuide.Ensure().TryAutoStart()`）。
- 其它可能相关：`Assets/Scripts/View/TrashSpawner.cs`（垃圾首次提示门控）、`Assets/Scripts/View/XiaSwimmerField.cs`（小虾首次提示门控）、`Assets/Scripts/View/SurfaceWonder*.cs`（图鉴解锁弹窗表现）、`Assets/Scripts/View/WonderSilhouetteField.cs` / `FishSilhouetteField.cs`（奇观剪影事件）。

## 必须逐条查清（给文件:行号 + 证据 + 调用时序）
1. **标记读回链路**：这 6 个 toast/guide 标记从 JSON 读入 `_data` → 被 `IsXxxDone` 读到的完整路径是否有断点？昨晚加固的三态读档 / 保护模式 / 校验重签 / 迁移，会不会把这些 int 标记兜底成 0 或不恢复？深度镜像兜底（sb_depth/sb_risen/sb_clear）是否只救深度、没救这些标记？
2. **触发时序**：`NewbieGuide` 各 `Notify* / OnDropletsChanged / OnTidePanelShown / TryAutoStart` 在启动链中相对 `save.Bind`、`Trash.Bind` 灌水滴的先后；是否存在播报判定时 `SleepBugSave.I==null` 或 `_data==null`，`IsDone` 返回 false 导致首屏误播。
3. **写入是否落盘**：`Mark*` 置位后 Flush 是否成功；加固后的保护模式（本局不写主档）/ 回写门控是否误伤这些 toast 标记的落盘；PlayerPrefs 镜像里有没有同步这些标记。
4. **`OnDropletsChanged` 判定漏洞**：第 126 行 return 条件是 `hud.IsTideWellVisible && IsTideUnlockToastDone`——当按钮尚不可见时，即使已 done 也会重进 `RevealTideWellRoutine`；确认该路径在 `first=false` 时是否仍会重复播字幕、重复脉冲或重复 `SetTideWellVisible`。
5. **独立内存态/另一套持久化**：白色解锁字幕除了 `SurfaceWonder` 图鉴窗，奇观剪影/事件 field 里是否有「本次会话已播」只存内存、未进 JSON/Prefs 的标记；`WonderCodexProgress` 的 PlayerPrefs 在微信端丢失时，会不会表现为奇观反复「新解锁」。
6. **与深度问题同源性判断**：区分两种根因——(a) 微信端存档/PlayerPrefs 整体没持久化（环境/文件桥）；(b) 代码侧时序或门控缺陷。给出证据支持的判断。

## 本轮交付（只读，不改任何文件）
- 重复播报的最可能根因（按可能性排序），每条附证据链与行号；分别对应「字幕解锁窗」和「潮涌入口提示」两类。
- 哪些标记/提示确实已持久化、哪些没有；缺口在哪一层。
- 建议改动清单：精确到文件/方法/改法/风险，区分必须改与可选加固；不要重构无关代码。
- 若证据不足以静态定死，列出真机/开发者工具需要观察的日志与数值（读档状态、各标记值、播报触发点）。

## 硬约束
- 只读/只搜：禁止修改、新增、删除任何工程文件，禁止构建/打包，禁止提交 git。
- 不动玩法、数值、音频、美术；不扩大排查范围到无关系统。
- 结论必须基于代码证据，不写「应该能用」。
