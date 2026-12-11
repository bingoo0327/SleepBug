# CC 任务：隐藏两处「看广告」入口（广告位未申请下来，先藏 UI，框架保留待接回）

## 背景与口径
广告位尚未申请下来（`SleepBugAd.RewardedAdUnitId` 仍是占位 `adunit-0000000000000000`）。本轮只把两处"看广告"入口从界面隐藏；**广告调用框架、方法体、存档字段全部保留不删**，等以后申请到正式广告位再按原链路接回。

- 工程根（CC 的 `-Cwd`）：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 设计基准 390×844；`UiSlices.K=1.9231`、`D(x)=x*K`。
- 只允许改下面「改动范围」列出的 3 个脚本；不顺手重构、不动音效/BGM/数值/其它 UI。

## 改动范围（精确文件清单）

### 1. `Assets/Scripts/View/TideCurtainPanel.cs`（潮涌井门帘 · 体力恢复广告入口）
- 隐藏 `AdHint` 文字节点及其子节点 `Hit` 透明热区按钮：整体 `SetActive(false)`，不参与布局、不接收点击。prefab 已烘焙节点与运行时 `EnsureAdHint(...)` 补建节点两条路径都要覆盖（在 `WireContent` 走完 `EnsureAdHint`/`EnsureHint` 后统一对 `c.adHint.gameObject.SetActive(false)` 即可，判空保护）。
- `ShowAdConfirm()` / `CancelAdConfirm()` / `ConfirmAdConfirm()` / `DestroyAdConfirm()` 方法体**保留不删**；入口隐藏后不会再被触发。`SleepBugAd.ShowRewarded("tide-stamina", …)` 调用链路保留，便于以后恢复。
- `TryEnterPlay()` 体力不足提示（约 650 行，原文「体力不足。点下方『看广告恢复1点体力』恢复。」）：去掉广告引导，改为纯提示「体力不足，稍后再来。」文案中**不得再出现"看广告"字样**。
- `RefreshLabels()` 中对 `adHint` 颜色、`adHintButton.interactable` 的控制保留，加判空保护；节点已隐藏，运行期不报错即可。
- **不要动**自然恢复倒计时 `Regen`（随时间回满体力，属体力系统不是广告入口）；体力数字、开始游戏/升级技能按钮不变。

### 2. `Assets/Scripts/View/TideWellPreview.cs`（结算页 · 看广告双倍按钮）
- `ApplySettleHudLayout(...)`：把 `Double` 按钮节点（`root.Find("Double")` 与 `hud.doubleButton`）整体 `SetActive(false)`（判空保护）。
- `Confirm` 确定按钮改为**单按钮水平居中**：`PlaceSettleActionBtn(Confirm, new Vector2(0f, -280f), new Vector2(300f, 120f))`；宽 300×高 120、字号 52 保持不变（原来是 Confirm x=-170、Double x=170 镜像排布）。
- 下划线：Double 隐藏后，`Confirm` 下划线按 **Confirm 自身文字 `preferredWidth`** 走，不要再取 `doubleText` 的宽度；`sharedW` 兜底为 0 时不要把 Confirm 下划线宽度压成 0。字号/下划线高度 `D(22)`、偏移 `D(3)` 不变。
- `WireSettleButtons(...)` 中 `BindSettle(hud.doubleButton, OnSettleDouble)` **保留**；`OnSettleDouble()`、`GrantSettleBonus(...)`、`_settleDoubled`、`_settleBaseScore`、双倍翻转协程 `CoFlipSettleScore` 等整条双倍发放/翻转链路**全部保留不删不改逻辑**。
- 进结算复位（约 3325–3336 行）对 `doubleLabel` / `adIcon` / `_settleDoubleBtn.interactable` 的操作保留，做空跑判空即可，不报错。
- `EnsureSettleAdIcon(...)` 里对 Double 按钮的强制定位/字号补全：节点已隐藏，空跑即可，不要对 null 解引用。

### 3. `Assets/Scripts/View/TideSettleHudView.cs`（结算 HUD 代码构建路径）
- `BuildCode(...)` 中 `Double` 按钮构建代码**保留**（以后接回）；构建完成后将 Double 节点 `SetActive(false)`；`Confirm` 构建坐标由 `(-170f, -280f)` 改为 `(0f, -280f)`。
- 下划线等宽逻辑同步改为按 Confirm 自身文字宽度；字段 `doubleButton` / `doubleLabel` / `adIcon` **保留不删**。

## 明确不要动（越界即返工）
- `Assets/Scripts/Core/SleepBugAd.cs`：广告封装、占位广告位 ID、`HasAdUnit` / `ShowRewarded` / `Busy` 一律不改。
- `Assets/Scripts/Core/SleepBugSave.cs`：体力与视频存档字段、`TryGrantTideStaminaFromVideo()`、体力上限/恢复时长不改。
- 商城"看广告随机试用皮肤 15 分钟"横幅（`MorphShop.cs` / `MorphShopContentView.cs` 的 `trialBanner` / `trialButton` / `trialText` / `trialSubLabel`）：**本轮不隐藏、不动**。
- 不改音效、不改 BGM、不改垃圾/小虾/水滴数值；不改其它脚本、`.meta`、`ProjectSettings`、`Packages`；不保存场景、不进 Play 截图、不提交 git。

## 验收标准（缺一项不算完成）
1. 编译 0 error CS；不新增 warning CS。存量豁免：`TideWellPreview.cs` 的 CS0162、CS0414×3 维持原状。
2. 门帘面板不再出现「（看广告恢复1点体力）」文字与可点热区；体力不足时只弹纯提示，不弹广告确认窗。
3. 结算页只显示「确定」一个按钮：水平居中、不偏左、不留 Double 空位、布局不塌陷；字号/下划线与原确定按钮一致。
4. 广告框架与双倍/体力视频发放代码路径完整保留，便于以后接回。
5. 完成后在工程工作记录 `Docs/工程工作记录.md`（UTF-8 BOM、CRLF，追加在文末，勿碰同目录 `深海弹珠工作记录.md`）追加一条：
   - 标题：`## 2026-12-08 隐藏潮涌井体力广告与结算双倍广告入口`
   - 分段列：文件、改动（两处入口隐藏方式 + 确定按钮居中口径）、保留项（广告框架/双倍链路/存档字段/商城试用横幅未动）、验证状态（编译 0 error、0 新增 warning；UI 观感待用户实机验收）。
