# CC 任务：音乐模块补 DN 埋点三事件（2026-12-20）

## 背景
音乐模块（`Core/MusicService.cs`、`View/MusicPanel.cs`）2026-12-20 已落地，曲目拥有/选用态存本地 PlayerPrefs（`sb_music_owned` / `sb_music_current`），但 DN 行为埋点缺失。
本轮**只补 DN 行为埋点**，曲目状态仍存本地，**不新增任何服务端 / 云函数 / 数据库集合 / 字段**。

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许改动的精确文件清单（仅这 3 个 .cs）

### 1. `Assets/Scripts/Core/SleepBugTrack.cs`
- `TrackEvent` 方法签名末尾新增可选参数 `string trackId = null`。
- `EventPayload` 类新增字段 `public string track_id;`。
- `BuildEventPayload(...)` 同步把 `trackId` 写入 `track_id`（空则空串）。
- **必须保持既有签到 6 事件调用完全兼容**：不改事件名、不改既有 `reason/day/reward_type/amount/cycle/streak` 字段与默认值，既有调用不传新参数也能编译通过。

### 2. `Assets/Scripts/Core/MusicService.cs`
- `Grant(string id)`：仅在**本次新获得**（方法返回 true 的分支，即原本未拥有、刚写入 owned 并落盘）时上报一个 `music_unlock` 事件：
  - `reason="signin"`，`reward_type="music"`，`amount=1`，`track_id=id`，`day/cycle/streak=0`。
  - 重复授予（已拥有、返回 false）不上报。
- `SetCurrent(string id)`：仅在**真正切换成功**（`_current` 发生变化、已 `SaveCurrent()` 并 `ApplyBgmTrack` 之后）上报一个 `music_select` 事件：
  - `reason="select"`，`reward_type="music"`，`track_id=id`，`amount=0`，`day/cycle/streak=0`。
  - 未拥有返回 false、重复点击（`_current == track.Id`）返回 true 的分支**不上报**。

### 3. `Assets/Scripts/View/MusicPanel.cs`
- 面板 `OnShown` 回调：在真正显示、且本次打开尚未重复上报过时，上报一个 `music_panel_open` 事件：
  - `reason="open"`，`reward_type="none"`，`amount=0`，`day/cycle/streak=0`，不传 trackId。
- 加防重标记（参照 `SignInPanel.cs` 的 `_openTracked` 做法）：`OnShown` 上报一次后置位，`OnHidden` 重置；同一次面板打开不得重复上报。

## 埋点通道约束
- 三个事件一律走现有 `SleepBugTrack.TrackEvent(...)` → `WX.CallJSFunction("SleepBugDn", "trackEvent", eventName, payload)` 桥接。
- 编辑器 / 非微信平台只打日志；上报失败不阻断游戏主流程（沿用现有 `try/catch` 兜底）。
- **不要新增 jslib、不要改 `dn-sdk.js` 桥接、不要动云函数与云开发配置。**

## 不在范围（禁止顺手扩展）
- 不新增曲目云端存档 / 云函数 / 集合 / 数据库字段；
- 不改曲目登记表、曲目 Id、面板排版、配色、文案、音效；
- 不改动签到 / 商城 / 榜单 / 广告封装 / 存档迁移 / 既有事件参数；
- 不进 Play、不截图、不出包、不 git 提交。

## 验收标准
1. `Assembly-CSharp` 编译 **0 error**；既有 warning 原样保留，不新增 warning。
2. 三事件落点正确：`music_unlock` 仅首次新获得、`music_select` 仅切歌成功、`music_panel_open` 防重。
3. `TrackEvent` 既有签到调用编译兼容，无签名断裂。
4. 在 `SleepBug_unity/Docs/工程工作记录.md` 尾部追加本轮工作记录：改动文件、三个事件名、payload 口径、遗留项。

## 模型
默认 `deepseek-flash`，不使用其他模型。
