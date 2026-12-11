# CC 任务：接回被隐藏的两个看广告入口（结算双倍 / 体力恢复）

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
此前广告位未就绪时，临时隐藏了两处看广告入口（结算双倍、体力恢复）。现在正式广告位已接入，需要把这两个按钮/热区恢复显示。试用皮肤横幅此前一直常驻，未隐藏，本次只需核对保持可见。

## 允许修改的文件
- `Assets/Scripts/View/TideWellPreview.cs`（结算双倍）
- `Assets/Scripts/View/TideCurtainPanel.cs`（体力恢复）
- `Assets/Scripts/View/MorphShopPanel.cs`：**仅核对**试用横幅是否常驻可点；当前未隐藏，原则上不改。

## 现状定位（只读梳理结论，供你对照，勿凭印象改）

### 1. 结算双倍（TideWellPreview.cs）
- `BuildSettlePanel` → `ApplySettleHudLayout`（约 2385–2390 行）：
  - 2387：`PlaceSettleActionBtn(root.Find("Confirm"), new Vector2(0f, -280f), new Vector2(300f, 120f))`（当前确定按钮单独居中）。
  - 2388–2390：`root.Find("Double")` 节点与 `hud.doubleButton` 被 `SetActive(false)` 隐藏。
- `EnsureSettleAdIcon`（约 2437–2441 行）：Double 按钮 `anchoredPosition = (170f, -280f)`、`sizeDelta = (300f,120f)`，文字「看广告双倍」。
- 双倍链路：`OnSettleDouble` → `SleepBugAd.ShowRewarded("tide-double", ...)`，`isEnded` 看完判定、发奖翻转、按钮锁态逻辑均保留。

### 2. 体力恢复（TideCurtainPanel.cs）
- 约 232–234 行：`c.adHint`（「（看广告恢复1点体力）」文字 + 透明热区）被 `SetActive(false)` 隐藏。
- `EnsureAdHint`（403–451 行）已补建文字与 `Hit` 透明热区，热区按钮 `onClick` 已绑 `ShowAdConfirm`（447 行），点击链路完好。

### 3. 试用皮肤（MorphShopPanel.cs，核对即可）
- `EnsureTrialBanner` 常驻补建 `TrialBanner` 与透明热区按钮 `trialButton`；`RefreshTrialBanner` 只切文字/`interactable`，未 `SetActive(false)`。确认它仍可见可点即可，不要动布局。

## 改动要求

### A. 结算双倍接回（TideWellPreview.cs）
1. 不再隐藏 Double：`Double` 节点与 `hud.doubleButton` 恢复 `SetActive(true)`（若 Prefab 节点本身被勾掉激活，运行时激活恢复；顺带核对 Prefab 节点激活态）。
2. 恢复双按钮镜像并排：
   - 「确定」Confirm：左位 `X = -170f`，`Y = -280f`，尺寸 `300f × 120f`；
   - 「看广告双倍」Double：右位 `X = +170f`，`Y = -280f`，尺寸 `300f × 120f`（沿用 `EnsureSettleAdIcon` 已有右位坐标）。
   - 即把当前居中的 Confirm 从 `(0,-280)` 移到 `(-170,-280)`，左右对称、同一水平线。
3. 保留现有双倍业务链路不动：`OnSettleDouble`、看完发奖、中途关闭不发奖、广告/翻转期间锁「确定」、双倍后按钮态复位等。
4. 广告小电视图标 `adIcon` 维持现状（当前 `EnsureSettleAdIcon` 内置 null），**不要**额外恢复图标。

### B. 体力恢复接回（TideCurtainPanel.cs）
1. 不再隐藏 `c.adHint`：恢复其激活（文字 + 透明热区），点击仍走 `ShowAdConfirm`（`tide-stamina`）。
2. 热区位置/尺寸沿用 `EnsureAdHint` 现有补建结果，不重排体力数字与倒计时。

### C. 试用皮肤核对（MorphShopPanel.cs）
- 确认 `TrialBanner` / `trialButton` 常驻可见、可点击；若发现被隐藏则一并恢复，否则不改。

## 不许做
- 不改广告位 ID 映射与 `SleepBugAd.cs` 封装逻辑。
- 不动存档、音效、其他 UI 布局、技能/图鉴表现；不顺手重构无关代码。
- 不进 Play 截图、不做运行时 UI 验收（实机由用户自己在游戏内看）。
- 不提交 git。

## 验收标准
- 编译 0 error CS、0 新增 warning CS。存量豁免：`TideWellPreview.cs` CS0162、CS0414×3、CS0649×7；`WxEditor` CS0414×1。
- 在工程工作记录 `SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md` 追加一条：日期 2026-12-10、主题「接回结算双倍 / 体力恢复看广告入口」、涉及文件、要点、验证状态（编译通过 / 待实机验收）。
