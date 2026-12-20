# CC 任务：调试面板补「模拟 D3 领取」入口（真实发放 D3 音乐奖，验证解锁）

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，WebGL）

## 背景
现有调试模拟按钮（`DebugPreviewDay` / `DebugPreviewNextCycle`）只铺签到状态位、不发奖、不调 `MusicService.Grant`，所以模拟到 D3 后音乐面板曲目仍锁，无法在调试包里验证「D3 领奖 → 音乐解锁」链路。需要补一个入口，按当前周期**真实发放 D3 档位奖励**，用于工具/真机验证领取后音乐能否解锁。

## 允许修改的文件（仅此两个）
- `Assets/Scripts/Core/SignInService.cs`
- `Assets/Scripts/View/SleepBugDebugHud.cs`

## 一、SignInService 新增调试方法

`public static void DebugClaimD3()`（周期取当前 `st.cycleIndex`）：

- 复用现有 `GrantTier` 发奖分支：按 `SignInRewardConfig.ResolveTier(3, st.cycleIndex)` 解析 D3 档位（周期 1=`guzheng` 古筝流水，周期 2=`streambird` 流水鸟鸣，周期 3+=水滴兜底）。
- 对 `Music` 类型档位真实调用 `MusicService.Grant(tier.FormId)`，把曲目写入 owned 并落盘——与正常 D3 领奖走同一分支，不要另写一套绕过 Grant 的解锁。
- 写 `claimHistory` 一条 D3 记录（`source="daily"`，`rewardType/amount/formId` 走 ResolveTier 结果）；更新 `claimedMask` 置 D3 位，`lastSignDay/consecutiveDays` 等状态对齐；`Refresh(save, null, emitEvents:false)` → `MarkSignInDirty()` → `Flush("debug-signin-claim-d3")`。
- 不写正式 `signin_*` 埋点（沿用现有 Debug 方法 `emitEvents:false` 口径）；`MusicService.Grant` 内部自带的 `music_unlock` 埋点保留即可，不额外新增 Track。
- 幂等：若当前周期 D3 已领过（`claimedMask` 已有 D3 位），不重复 Grant，直接返回。

## 二、SleepBugDebugHud 新增按钮

在现有签到模拟按钮下方，沿用现有 `MakeButton` / `y` 游标 / 列宽布局（不要手算其他控件坐标）：

- 「模拟 D3 领取」→ `SignInService.DebugClaimD3()`
- 点击后若 `SignInPanel.IsOpen` 为真则 `SignInPanel.Open()` 重开刷新；`Debug.Log` 一条调试日志（沿用现有 `DebugSetSignInCycle` 写法）。

## 不许做

- 不改 `SignInPanel.cs` / `SignInContentView.cs` / `SignInCellView.cs` / `SignInState.cs` 等其他文件；不改存档字段结构。
- 不改正常领奖 `TryClaimToday` / `TryMakeup` 逻辑、不改档位数值与 `SignInRewardConfig` 配置。
- 不解锁形态（MorphShop）、不发水滴；本入口只验证 D3 音乐解锁。
- 不改 `.meta`、场景、ProjectSettings、Packages；不提交 git、不进 Play、不截图、不打包。
- 不顺手重构无关代码、不调整现有按钮文案与布局。

## 验收标准

- 编译 0 error CS、0 新增 warning CS（存量告警豁免）。
- 点击「模拟 D3 领取」后：当前周期 D3 音乐被 Grant（Console 出现 `[MusicService] 获得曲目` 日志），音乐面板对应曲目不再锁定、可切歌；签到面板 D3 显示已领。实机画面由用户进 Play 验收。
- 不产生正式 `signin_*` 埋点。

## 工作记录
完成后在 `Docs/工程工作记录.md` 追加一条：日期 2026-12-20，主题「调试面板补模拟 D3 领取入口」，列出涉及文件、新增方法与按钮、编译通过待实机验收。只追加该文件，勿碰同目录其它工作记录。
