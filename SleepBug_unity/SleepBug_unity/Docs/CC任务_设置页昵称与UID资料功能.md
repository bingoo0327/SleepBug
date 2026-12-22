# CC 任务书：设置页「昵称 + UID」个人资料功能

> 版本：需求梳理稿（先只读调研，确认清单后再全权执行）
> 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
> 引擎：Unity 2022.3.62f3，微信小游戏 WASM 导出
> 协作规矩：CC 只保证编译 0 error + 写工作记录；不进 Play 截图、不出包、不 git；UI/手感由用户实机验收。

## 一、背景与范围（用户已拍板）

参考另一款游戏的个人资料页（仅借功能点，**不照抄其羊系美术与文案**；SleepBug 沿用现有深海配色与 UI 组件）。

**本次只做：昵称 + UID。**

- ✅ 昵称：玩家可自行修改；每自然周限改 1 次。
- ✅ UID：服务端生成的短号，只读展示 + 一键复制。
- ❌ **头像不做**：不接 chooseAvatar / 微信头像；`avatar` 相关字段保持现状为空，榜单头像继续用现有默认占位，本次不碰头像链路。
- ❌ 不做隐私协议勾选区块（SleepBug 已有自己的隐私同意流程，不照搬参考图）。

## 二、现状摸底（主 Agent 已只读核对）

| 项 | 现状 |
|---|---|
| 设置页 | `Assets/Scripts/View/SettingsPanel.cs` + `SettingsContentView.cs`；仅总音量/环境音/音效三滑杆 + About 版本行，无资料区块。Prefab `Assets/Resources/UI/Prefabs/SettingsContent.prefab`。 |
| 昵称本地缓存 | `RankServer.cs`：`PlayerPrefs` 键 `sb_rank_nickname`（`CachedNickname` / `CacheProfile`）；另有 `sb_rank_avatar_url`（本次不动）。 |
| 昵称服务端 | 云函数 `sleepbugRank` 集合 `rank`，文档字段 `nickname` / `avatar`；upload 时带 `nickname`/`avatarUrl`，空串不覆盖已有值；fetch 行返回 `nickname`。 |
| 身份云函数 | `sleepbugIdentity` 集合 `users`，当前只回 `openid / isRegisterUser / isReactiveUser`，不存昵称/UID。 |
| 榜单兜底名 | `RankPanel.cs` `DisplayName()`：昵称为空时显示「深海旅人」+ openid 后 4 位，再兜底「深海旅人」。本次保持该兜底规则。 |
| 微信桥先例 | `SleepBugAd.cs` 用 `WX.CreateRewardedVideoAd`；`SleepBugTrack.cs` 用 `WX.CallJSFunction("SleepBugDn", ...)` 走模板 JS 桥；`RankServer.cs` 用 `WX.cloud.Init / CallFunction`。 |
| 合规 | 旧 `wx.getUserInfo` / `createUserInfoButton` 已收回真实信息能力；现行合规取昵称只能用原生 `<input type="nickname">`。 |

## 三、功能规格

### 3.1 入口与 UI（设置页顶部，音量滑杆之前）

在设置页内容区最上方新增一个「个人资料」区块，沿用现有 `UiModalShell` / 深海配色 / 现有按钮与文字组件风格，不新增美术素材：

1. **昵称行**：左侧当前昵称（主文字）；右侧「修改昵称」按钮。
2. **UID 行**：`UID：SBxxxxxxxx`（灰色小字）；右侧「复制」按钮。
3. **规则提示行**（灰色小字）：显示本周剩余次数，如「每周可修改 1 次 · 本周剩余 1 次」或「本周昵称已修改，下周一起可再改」。
4. 打开设置页时先拉取本人资料刷新；昵称/UID/剩余次数以服务端返回为准，本地缓存仅作离线展示。
5. 无头像圆形位（头像不做，不放头像框、不放默认头像占位图）。

### 3.2 昵称采集（系统原生键盘手打，已与用户确认）

- 环境事实：小游戏 WASM **没有**小程序专属 `<input type="nickname">` 昵称填写器，SDK 也无封装；`document.createElement('input')` 不渲染。本次按唯一可行路径实现：点「修改昵称」→ 调 `WX.ShowKeyboard` 拉起系统原生键盘 → 设置页内 Canvas 编辑条手打 → 确认提交。**不出现"微信昵称"一键填入/联想**。
- 接入方式：直接用 SDK 现成 `WX.ShowKeyboard` / `WX.HideKeyboard` / `OnKeyboardInput` / `OnKeyboardConfirm` / `OnKeyboardComplete` / 对应 Off 监听，回调直连 C#，**不走额外 JS 桥**；编辑器/非微信平台不调用 `WX.*`。
- 昵称规范（前端 + 服务端双重校验）：
  - 去首尾空格；长度 2~12 个字符（按 Unicode 码点计；C# 不用 `string.Length` 把 emoji 算 2，JS 用 `Array.from` 计数）；纯空白/空串不允许提交。
  - 键盘 `maxLength` 先放宽到 24 留余量，确认时超长返回 `invalid_nickname`，**不偷偷截断后提交**；UI 超宽省略号裁剪，服务端值不改。
  - 过滤控制字符、零宽字符、双向控制字符；一期不做敏感词/表情包审核。
  - 提交前若与当前昵称相同，视为未改动，返回 `changed=false`，不占用本周次数、不写 `lastNicknameAt`。
- 未设置过昵称时，设置页展示兜底名「深海旅人」；榜单继续走现有 `DisplayName` 兜底。

### 3.3 UID 规则

- 格式：2 位字母前缀 + 8 位数字。**前缀固定 `DG`（深海主题）**，不要用 `SB`。
- 一人一号，**服务端生成并固化**：身份/资料流程首次拉取时若无 UID 则生成；8 位随机数字（`crypto.randomInt` 补零）+ 查重碰撞重试；UID 写入后不可再改、不可重复。
- 防重：建议另建 `uids` 集合，文档 `_id` 即完整 UID，字段 `openid`、`createdAt`；`add` 撞 `_id` 重试 8~10 次；同用户并发首次拉取用事务/条件更新保证只落一个 UID。
- UID 只读；「复制」走 `WX.SetClipboardData`，成功后系统自带"已复制"提示，游戏内只在资料区显示一行轻提示「UID 已复制」，**不再调 `WX.ShowToast`** 避免双提示；失败只提示"复制失败，请重试"，不阻断主流程。
- 编辑器 / 非微信平台：不拉起原生键盘、不调剪贴板，本地显示占位 UID（如 `DG00000000`），云函数 no-op，不报错。

### 3.4 改名次数限制（服务端校验为主，已与用户确认简化版）

- 口径：**自然周**，北京时间周一 00:00:00 重置，每自然周 1 次。
- 服务端记录 `lastNicknameAt`（上次**成功**提交昵称的时间戳）；改名请求时：
  - 若 `lastNicknameAt` 落在当前自然周内 → 拒绝，返回本周已用完；
  - 否则更新昵称与 `lastNicknameAt`，返回成功与新昵称。
- **不设"首次取名免次数"特判**：新玩家第一次主动取名与后续改名统一受周限约束，成功即写 `lastNicknameAt`，占用本周这一次；同名提交 `changed=false` 不写时间、不占次数。
- 唯一例外：**老昵称懒迁移**（见 3.5，服务端自动从 `rank.nickname` 迁入 `users.nickname`）属系统数据搬运，不写 `lastNicknameAt`、不占玩家本周次数；玩家之后的主动改名才进入周限。
- 本地缓存的剩余次数仅作展示提示；被服务端拒绝时轻提示「本周昵称已修改，下周一起可再改」，不改本地昵称。

### 3.5 落库与读取链路（已定方案甲，只读阶段已确认）

- 资料字段（`uid` / `nickname` / `lastNicknameAt`）存 `users` 集合，`sleepbugIdentity` 新增两个 action：`getProfile`、`updateNickname`；**`sleepbugRank` 函数与 `rank` 集合结构不动**，`rank.nickname` 继续作为榜单冗余字段。
- 云函数契约：
  - `getProfile`（无入参）→ 返回 `ok / uid / nickname / lastNicknameAt / remaining(0|1) / weekResetAt`。
  - `updateNickname`（入参 `nickname`）→ 返回 `ok / changed / code / message / uid / nickname / lastNicknameAt / remaining / weekResetAt`；失败 code：`invalid_nickname`、`weekly_limit`、`uid_unavailable`。
  - `lastNicknameAt` 服务端毫秒时间戳，`0` 表示从未成功取名；`weekResetAt` 为下一个北京时间周一 00:00 毫秒数；客户端只展示服务端返回的 `remaining`/`weekResetAt`，不用本机时钟判定能否改名。
- 老昵称懒迁移：`getProfile` 发现 `users.nickname` 为空时，按 openid 查一次 `rank`，把非空旧昵称迁入 `users.nickname`；**不写 `lastNicknameAt`、不占次数**；迁移失败只记日志，不阻断资料返回。旧昵称超 12 字时服务端保留原值，设置页显示时截断。
- 前端扩展本地缓存：复用现有 `sb_rank_nickname`（不另建第二份昵称缓存）；新增 `sb_profile_uid`、`sb_profile_last_nickname_at`、`sb_profile_remaining`、`sb_profile_week_reset_at`；头像键 `sb_rank_avatar_url` 不动。
- 设置页打开时拉取本人资料刷新；改名成功后更新本地缓存并经 `RankServer.CacheProfile` 写回 `sb_rank_nickname`，下一次 `UploadMyRank` 自动携带新昵称；榜单 fetch 与 `DisplayName` 兜底规则不变。改名后榜单不要求即时刷新，等下次上传。
- 云函数部署：identity 云函数本地锁定依赖随包上传，沿用既有纪律，禁用 `-r` 上传 node_modules；不新增第三方依赖（Node 内置 `crypto` 即可）。

### 3.6 合规备注

- 昵称属用户主动填写，不诱导、不预填微信昵称以外的个人信息；提审前需核对微信后台「用户隐私保护指引」是否已列「玩家昵称（用于排行榜展示）」，缺项由主 Agent 提醒用户后台补录，本次代码不处理后台配置。

## 四、已核实的 SDK 契约（只读阶段结论，供实现直接引用）

- SDK 现成可用（`Packages/com.qq.weixin.minigame/Runtime/WX.cs`）：`WX.ShowKeyboard(ShowKeyboardOption)`、`WX.HideKeyboard`、`OnKeyboardInput/OffKeyboardInput`、`OnKeyboardConfirm/OffKeyboardConfirm`、`OnKeyboardComplete/OffKeyboardComplete`、`WX.SetClipboardData`；`ShowKeyboardOption` 含 `defaultValue / maxLength / multiple / confirmType`。
- 小游戏无原生 nickname 输入框、无 DOM 覆盖层；键盘回调直连 C#，不额外包 JS 桥。
- 落库定稿方案甲（见 3.5）；`sleepbugRank` 不改。
- 预计改动文件（只读清单）：
  - 新增：`Assets/Scripts/Core/SleepBugNativeUi.cs`（键盘+剪贴板封装）、`Assets/Scripts/Core/ProfileServer.cs`（资料 DTO/缓存/拉取/提交/校验）、`Assets/Scripts/View/ProfileSectionView.cs`（资料区视图）。
  - 修改：`Assets/Scripts/Core/RankServer.cs`（仅暴露 `EnsureCloudReady()` 复用现有 cloud init）、`Assets/Scripts/View/SettingsContentView.cs`（加 `profileSection` 引用）、`Assets/Scripts/View/SettingsPanel.cs`（顶部建资料区、下移滑杆、绑定、OnShown 拉资料、OnHidden/OnDestroy 取消键盘）、identity 云函数 `index.js`、重新烘焙 `SettingsContent.prefab`。
  - 不修改：`sleepbugRank/index.js`、`dn-sdk.js`、`SleepBugWxLifeCycle.cs`、`SleepBugTrack.cs`、所有头像/广告/签到/音乐脚本。

## 五、验收标准（全权执行阶段）

- 编译 0 error（Unity 工程 + 云函数 `node --check` 通过）。
- 设置页展示昵称、UID（`DG`+8 位）、本周剩余次数；修改昵称走系统键盘手打；周限内重复改名被拒并提示，本地昵称不变；UID 可复制。
- 改名成功后本地缓存与服务端一致，下次上报榜单携带新昵称；空昵称仍走现有兜底名。
- 编辑器 / 非微信平台不报错、不拉起原生键盘与剪贴板，显示占位 UID。
- CC 在 `Docs/工程工作记录.md` 追加本轮改动记录（路径、改了什么、可否回滚）。

## 六、禁止项

- 不顺手重构无关文件；不改广告/签到/榜单成绩口径/音乐音量既有逻辑。
- 不动头像（avatar）字段与展示；不接 chooseAvatar。
- 不新增第三方素材；不改版本号（本次功能迭代是否升版本由主 Agent 后续决定）。
- 不执行 git 提交、不出包、不进 Play 截图。
