# CC 任务：真机全服榜三项修复（水滴口径 / 去假人 / 接昵称头像）

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
真机调试包跑全服榜（云函数 `sleepbugRank`，环境 `sleepbug-cloud-d1gw3ubdc655bc705`）后反馈三点，按用户拍板修复。只改下列榜单相关文件，不顺手扩展、不重构无关逻辑。

## 现状代码位置（已核对）
- `Assets\Scripts\Core\RankServer.cs`：服务端榜单客户端封装。`UploadMyRank()` 汇总四指标；`UploadMetric()` 目前把 `nickname`/`avatarUrl` 传空字符串。
- `Assets\Scripts\Core\RankBridge.cs`：本地账本与指标聚合。`GetMyValues(metric)` 返回 day/week/month；水滴 month 是本月账本增量；潮涌 month 取 `save.TideBest` 生涯最佳。
- `Assets\Scripts\View\RankPanel.cs`：榜单面板。`ApplyServerRows()` 内 `#if SLEEPBUG_DEV` 分支：rows 空时用 `BuildStubRankData()` 补假人；不足 9 行用 `AppendDevFakeRows()` 补到 9 行。行渲染 `MakeStubRow()` 当前只有名次/昵称/分数文本，无头像位。
- 存档访问器：`SleepBugSave.I.CleanupTotal`（生涯累计水滴）、`SleepBugSave.I.TideBest`（生涯最佳单局水滴）。
- SDK 用户信息：`WXBase.CreateUserInfoButton(x,y,w,h,lang,withCredentials)` 返回 `WXUserInfoButton`（onTap 回调）；`WX.GetUserInfo(GetUserInfoOption)`。位于 `Packages\com.qq.weixin.minigame\Runtime`。

## 改动 1：水滴总榜口径改为生涯累计水滴
- 问题：水滴总榜当前上报的是「本月账本增量」，玩家存档里的生涯累计水滴（CleanupTotal，例如 6000 多滴）不会上报，导致榜上分数远低于存档。
- 要求：
  1. 水滴指标（`RankMetric.Droplets`）总榜上报 **生涯累计水滴** `SleepBugSave.I.CleanupTotal`（Clamp 到 0..MaxCleanupTotal），口径与清理榜（`TotalTrashMeets` 生涯累计）一致。
  2. 我的卡片「水滴 · 总榜」显示值也要用该累计值，不能仍读 month 账本增量。
  3. 潮涌榜保持生涯最佳单局 `TideBest` 不变；深度、清理口径不动。
  4. 日/周榜一期隐藏，不要展开实现日/周窗口聚合。

## 改动 2：真机与调试包不再补假人，只显真实上榜者
- 问题：线上真人很少时，调试包用假人占位补齐到一屏（9 行），刚好填满可视区、拖不动；用户要求只显示真实上榜玩家。
- 要求：
  1. 真机链路（WebGL / 微信运行时）**不再追加任何假人占位**：服务端返回多少真人就渲染多少；rows 为空走空榜提示（现有 `TxtEmptyList` 逻辑）。
  2. 移除/停用真机路径下 `AppendDevFakeRows()` 与假人 `BuildStubRankData()` 兜底分支；确认空 rows 显示空提示而不是假人。
  3. 编辑器（非微信运行时）本地看排版的 Stub 展示可保留，它不进真机包；但真机 DEV 包同样不得补假人。
  4. 不要改动列表滚动、行高、间距等既有 UI 表现。

## 改动 3：接入微信授权昵称头像并上报
- 问题：目前上报昵称/头像为空，前端占位显示「深海旅人 + openid 尾号」，没有真实头像昵称。
- 要求：
  1. 先核实 SDK `CreateUserInfoButton` / `GetUserInfo` 在当前基础库能否返回真实 `nickName` / `avatarUrl`（以 SDK 封装与官方文档为准；不要臆测政策）。
  2. 拿到授权信息后缓存到存档（本地持久化，避免每次弹窗），随 `sleepbugRank` 的 `upload` 上报：把 `RankServer.UploadMetric()` 里空的 `nickname`/`avatarUrl` 改为传缓存值；服务端非空覆盖已支持，空字符串不覆盖已有值的规则保留。
  3. 榜单行渲染真实头像昵称：在现有行结构里补头像位（头像 URL 为空时保留现有占位兜底，不报错）；昵称显示服务端返回值。
  4. **回退原则**：若该通道当前已被回收、拿不到真实昵称头像，不要硬造数据；回退到现有占位，并在工作记录写明「通道不可用」、现象与核实依据。
  5. 授权时机与入口：遵循现有隐私授权流程，不新增未告知的个人信息采集；隐私指引条目本期不在本任务范围内改动。

## 验收标准（缺一项不算完成）
1. Unity 编译 0 个 `error CS`；不引入新的编译警告。
2. 改动仅限上述榜单相关文件；无关文件不重构、不改名、不挪动。
3. 工作记录写入工程 `Docs\工程工作记录.md`：逐条写清「改了什么、在哪个路径、能否回滚」；改动 3 需注明昵称头像通道核实结论。
4. 不进 Play 截图、不做 UI 实机验收（由用户真机验）。

## 禁止项
- 不顺手改榜单布局、字号、间距、行高、配色。
- 不改动开放数据域 JS（`Assets\WX-OpenData`）。
- 不换模型；默认 deepseek-flash。
- 不上传/部署云函数到云端（服务端契约已就绪，本次只动客户端）。
