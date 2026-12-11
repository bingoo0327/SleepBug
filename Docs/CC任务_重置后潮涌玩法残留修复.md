# CC 任务：修复「重置进度」后潮涌玩法/入口残留

## 背景与现象

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，C#）。
- 调试面板「重置进度」按钮触发 `SleepBugDebugHud.DebugResetProgress()`（`Assets/Scripts/View/SleepBugDebugHud.cs` ≈523 行）。
- 用户实测：点重置后，**潮涌玩法还是打开的**；同时水滴=0、高度（深度/上浮）=0。

## 根因定位（主 Agent 已排查）

存档层 `SleepBugSave.ResetProgress()`（`Assets/Scripts/Core/SleepBugSave.cs` ≈1139 行）清得干净：`droplet=0`、`cleanupTotal=0`、`tideUnlockToast=0`、`tideStartGuideDone=0`、体力回满档、深度回起始 `DriftSystem.StartDepth`、`totalRisenM=0`。**水滴 0、高度 0 是重置后的预期结果，存档没有漏清。**

问题在重置后的**运行时 UI / 场景残留**：`DebugResetProgress()` 重置存档后只关闭了 `MorphShopPanel`、`SettingsPanel`，并做了角色 `RespawnEquipped()`、调试 HUD `Refresh`、重播引导。它**没有**：

1. 关闭已打开的潮涌井相关模态（幕布 `TideCurtainPanel`、技能面板 `TideSkillPanel`、三选一/结算 HUD 等）；
2. 若当前处于潮涌局场景（`TideWell`）或局内运行时状态，回退主场景（`SleepBug_Main`）并复位局内状态；
3. 重置后重新按新存档门控刷新主界面潮涌入口按钮可见性（`NewbieGuide.ApplyHudGates()` → `DepthHUD.SetTideWellVisible(bool)`），导致入口按钮残留上一次的可见状态。

## 要求改动

### 主要落点：`Assets/Scripts/View/SleepBugDebugHud.cs` 的 `DebugResetProgress()`

在现有关闭商城/设置、角色重生之后、重播引导之前，补齐以下步骤：

1. **关闭所有已打开的潮涌相关模态**：复用现有静态关闭接口（参照 `TideCurtainPanel.Close()` / `UiModalHost.CloseAll(restoreHud: ...)`、`TideSkillPanel` 的关闭方式、三选一/结算 HUD 的现有关闭链路）。不要自造关闭逻辑；若某潮涌子面板没有公开 `Close`，优先复用其宿主已有的关闭/`CloseAll` 路径。
2. **若当前处于潮涌局场景或局内状态，回退主场景并复位局内运行时状态**：
   - 主场景名 `SleepBug_Main`，潮涌场景名 `TideWell`（`TideWellPreview.SceneName = "TideWell"`）。
   - 参照 `TideWellPreview.cs` ≈2597–2605 现有的回主场景链路（`SkipCoverOnce = true` + `SceneManager.LoadScene("SleepBug_Main")`）。
   - 复位潮涌局内运行时残留：局内得分/水滴、当前体力显示、三选一选中技能、局内 HUD/标记等（以现有局内数据持有者为准；静态/单例持有的局内状态需清回初始）。
3. **重新门控主界面潮涌入口**：关闭潮涌面板后调用 `NewbieGuide.Ensure().ApplyHudGates()`（或等价门控刷新），按新存档判定——水滴/累计归零时入口按钮应隐藏（`SetTideWellVisible(false)`）；不得残留重置前的可见状态。
4. 保留现有行为：关闭商城/设置面板、`RespawnEquipped()`、调试 HUD `Refresh`、`NewbieGuide.Replay()` 重播引导。

### 如确需补最小复位接口

若潮涌面板/会话缺少可供调试流程调用的关闭或复位公开方法，可在对应 Tide 视图类补**最小**公开方法（仅做关闭/复位，不改判定逻辑）；优先复用现有接口，避免新增状态机。

## 明确不许动

- 不改 `SleepBugSave.ResetProgress()` 的存档清零语义、字段清单、体力/深度默认值。
- 不改生物水滴价格、奇观等级/绑定/解锁概率、技能等级与数值、玩法规则。
- 不重构无关文件、不改存档键、不动音效/动画/美术资产。
- 不提交 git、不进 Play、不截图、不出包。

## 验收标准

1. `dotnet build Assembly-CSharp.csproj --no-incremental -v:m -nologo`（工程根下）生成成功，**0 error**；warning 仅限存量豁免（`TideWellPreview.cs` CS0162/CS0414/CS0649、`WxEditor` CS0414 等），不得新增 warning。
2. `git diff` 复核改动仅限本任务落点；存档/价格/概率/绑定相关行无变化。
3. 在 `Docs/工程工作记录.md` 追加一条记录（日期 2026-12-10、主题、涉及文件、要点、验证状态），沿用既有格式。
4. UI 观感与实机残留以用户游戏内验收为准；CC 不进 Play、不截图。
