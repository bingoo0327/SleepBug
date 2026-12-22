# CC任务：排行榜水滴口径改为「当前余额」，与 HUD 水滴一致

## 背景与目标
灰度测试发现：玩家在游戏内 HUD 看到的水滴（当前余额）和排行榜水滴对不上。
- 现状：HUD 水滴 = 存档 `droplet`（当前余额，消费会减少）；排行榜水滴 = 存档 `cleanupTotal`（生涯累计获得，消费不扣）。两套口径会让玩家困惑。
- 目标：**排行榜「水滴」指标的总榜值，改为当前余额 `droplet`，与 HUD 完全一致**。
- 存档结构、`cleanupTotal` 累计字段本身保留不动（账本日/周增量基线、潮涌解锁判断等仍在用它），只是水滴榜不再取它。

## 允许修改的精确文件清单（仅此 3 份，其余一律不许动）
1. `Assets/Scripts/Core/RankBridge.cs`
2. `Assets/WX-WASM-SDK-V2/Editor/template/minigame/cloudfunctions/sleepbugRank/index.js`（模板源）
3. `Builds/SleepBug_WX/minigame/cloudfunctions/sleepbugRank/index.js`（上一版产物目录，保持与模板源一致，便于下次 CLI deploy 直接用）

## 改动要点

### A. 客户端 `RankBridge.cs`
1. 枚举 `RankMetric.Droplets` 上方注释（约 14 行）：口径说明由「生涯累计获得 CleanupTotal」改为「当前余额 droplet（与 HUD 一致）」。
2. `GetMyValues(...)` 中 `metric == RankMetric.Droplets` 分支（约 931–939 行）：
   - `v.month`（总榜值）由 `save.CleanupTotal` 改为**当前余额**：`Mathf.Clamp(save.Data.droplet, 0, SleepBugSave.MaxDroplets)`（`save` 变量该分支已存在，复用；`Data => _data` 公开可读写 `droplet` 字段）。
   - `v.day` / `v.week`（账本窗口增量）**保持原样不动**。
   - `v.monthTs` 跟随余额：余额 > 0 用 `NowUnix()`，否则 0（与现有写法一致，只是取值换成余额判断）。
3. **禁止改动**该文件其余使用 `CleanupTotal` 的账本/入账逻辑：`ReconcileLedgerWithSave`（约 523/624/639/647/660/670 行）、`RecordDropGain`（约 775/797/799 行）、潮涌入账（约 821 行）等——这些是日/周增量记账基线，与总榜水滴口径无关。
4. `RankServer.UploadMyRank` 取 `.month`、`RankPanel` 本人行本地兜底取 `GetMyValue(Droplets, Total)` 都跟随第 2 点自动变，**不需要额外改**。

### B. 云函数 `sleepbugRank/index.js`（两份同步改）
1. `upsertOnce(...)`（约 38–63 行）：当前四个指标重复上传一律 `Math.max(旧值, 新值)`。
   - **仅 `droplets` 指标改为覆盖写**：`update[metric] = score`（不再取 Max），因为余额会随消费下降，榜单必须跟当前余额走。
   - `depth` / `cleanup` / `tide` 三个指标**维持 `Math.max(旧值, 新值)`**（生涯最高/累计语义不变）。
   - 实现方式自行选择（按 `metric === 'droplets'` 分支即可），保持昵称/头像「空字符串不覆盖」的现有逻辑不变。
2. 约 37 行注释更新口径：droplets 存当前余额（覆盖写）；depth/cleanup/tide 取历史最高（Max）。
3. `handleFetch`、`normalizeScore`、建集合兜底逻辑一律不动。

## 验收标准（缺一不可）
- `dotnet build Assembly-CSharp.csproj --no-incremental` 通过，**0 error**；既有 9 个 warning（TideWellPreview CS0649×7、RankBridge CS0649×1、WxEditor CS0414×1）原样保留、无新增。
- 两份云函数 `index.js` 内容一致；语法合法（可 `node --check` 校验）。
- 在 `Docs/工程工作记录.md` 按既有格式追加一条：日期 2026-12-20、主题「榜单水滴口径改当前余额」、涉及文件、改动要点、编译状态、未执行项。

## 明确不许做（边界）
- 不执行 git 命令（不 add/commit/push）。
- 不触发 Unity 重新导出、不重出微信包、不上传体验版/提审。
- 不执行云函数 CLI deploy（在线部署由主 Agent 后续处理）。
- 不改存档字段结构、不改签到/奖励箱/奇观/潮涌井等入账路径、不改昵称头像与埋点、不改日/周榜 UI、不动场景/Prefab/`.meta`。
- 不重构无关代码、不顺手「优化」其他文件。

## 回滚
- 客户端：还原 `RankBridge.cs` Droplets 分支 month 取值回 `save.CleanupTotal`。
- 云函数：`upsertOnce` 恢复四指标统一 `Math.max`。
