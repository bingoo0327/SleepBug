全权执行模式（可改文件）。先完整阅读任务书：`Docs/CC任务_设置页昵称与UID资料功能.md`（工程根 `I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`），严格按其中 3.x 规格、第四节文件清单、第五节验收标准、第六节禁止项实施。

## 已与产品拍板的定稿口径（不可偏离）

1. 只做昵称 + UID；**头像一律不碰**，不接 chooseAvatar，`avatar`/`sb_rank_avatar_url` 链路保持现状。
2. 昵称输入：小游戏无 nickname 组件，用 SDK 现成 `WX.ShowKeyboard` 系统键盘手打 + Canvas 内编辑条；回调直连 C#，不额外包 JS 桥。
3. UID 前缀固定 **`DG`**（如 `DG48291630`），8 位数字，服务端生成、固化不可改；禁止用 `SB`。
4. 改名限次：自然周（北京时间周一 00:00:00）重置，每周 1 次；**不设"首次取名免次数"特判**，新玩家第一次主动取名也占用本周次数并写 `lastNicknameAt`；同名提交 `changed=false` 不占次数、不写时间。唯一例外：老昵称从 `rank.nickname` 懒迁移到 `users.nickname` 是系统搬运，不写 `lastNicknameAt`、不占次数。
5. 落库方案甲：`users` 集合 + `sleepbugIdentity` 新增 `getProfile` / `updateNickname`；**`sleepbugRank` 函数与 `rank` 集合结构不动**。

## 允许改动的精确文件（除此之外不许改）

新增：
- `Assets/Scripts/Core/SleepBugNativeUi.cs`：原生键盘（ShowKeyboard/HideKeyboard/三个监听 + Off 解绑）与剪贴板（SetClipboardData）封装；单实例状态机，确认/取消/关闭只回调一次；`#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR` 内调 `WX.*`，编辑器/非微信平台走日志空实现，不抛异常。
- `Assets/Scripts/Core/ProfileServer.cs`：资料 DTO、本地缓存键（见任务书 3.5）、`FetchProfile`、`SubmitNickname`、昵称规范化与校验、请求序号/超时、调 identity 两个 action；成功后经 `RankServer.CacheProfile` 只回写 `sb_rank_nickname`；编辑器返回占位 UID `DG00000000`、云调用 no-op。
- `Assets/Scripts/View/ProfileSectionView.cs`：昵称 Text、UID Text、规则提示 Text、反馈 Text、修改按钮、复制按钮、编辑条根节点与编辑 Text、取消按钮；提供刷新与编辑态显隐方法。

修改：
- `Assets/Scripts/Core/RankServer.cs`：仅暴露一个 `EnsureCloudReady()` 转发现有私有 `EnsureCloudInit()` 供 ProfileServer 共用 cloud init；upload/fetch/成绩计算/头像缓存一律不动。
- `Assets/Scripts/View/SettingsContentView.cs`：增加 `profileSection` 引用字段。
- `Assets/Scripts/View/SettingsPanel.cs`：顶部构建资料区、三个滑杆整体下移；`WireContent` 绑定修改/复制与初始缓存；`OnShown` 拉取资料；`OnHidden`/`OnDestroy` 调统一取消方法解绑键盘监听、收起键盘、清理回调；滑杆绑定与音量逻辑保持原样。
- `Assets/WX-WASM-SDK-V2/Editor/template/minigame/cloudfunctions/sleepbugIdentity/index.js`：新增 `getProfile`/`updateNickname`、昵称校验、北京自然周判断（固定 UTC+8，不用运行环境本地时区）、UID 分配与 `uids` 集合原子占位防重、老昵称懒迁移；保留无 action 的默认身份流程，不破坏 `SleepBugTrack.RequestIdentity`。
- `Docs/工程工作记录.md`：追加本轮改动记录（路径、改了什么、可否回滚）。

## Prefab 兼容要求

- 你不能启动 Unity Editor 烘焙 Prefab。请让资料区走代码构建 + 运行时兼容补建：参照现有 `HideLegacy*` / `EnsureSliderVisual` 兼容旧 Prefab 的做法，在 `WireContent` 阶段检测资料区是否存在、缺失则补建节点并绑定；不要手改 `SettingsContent.prefab` 的 YAML。Prefab 重新烘焙由主 Agent 后续在编辑器完成。

## 硬性约束

- 编译 0 error；identity 云函数 `node --check` 通过。
- 不执行 git 提交、不出包、不部署云函数、不进 Play 截图、不跑 Unity Editor。
- 不碰：广告（SleepBugAd）、签到/补签、榜单成绩口径、音乐/音量、头像链路、版本号；不新增第三方素材；不重构无关文件。
- 昵称长度按 Unicode 码点 2~12；过滤控制/零宽/双向控制字符；超长返回 `invalid_nickname`，不偷偷截断。
- 周限判定只在服务端；客户端只展示服务端返回的 `remaining`/`weekResetAt`。

完成后简报：改了哪些文件（新增/修改分列）、关键实现点、云函数 action 与字段、编译/语法自检结果、遗留风险。
