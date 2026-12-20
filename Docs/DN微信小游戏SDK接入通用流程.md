# 腾讯广告 DataNexus（DN）微信小游戏 SDK 接入通用流程

> 用途：每个新微信小游戏接入 DN 转化回传 SDK 时，按本流程顺序落地、逐条打勾验收。
> 本流程由深海助眠（Unity 2022.3.62f3）实战沉淀，可直接套用到后续项目（含 Cocos Creator 等其他引擎）。
> 官方口径以 DN 文档为准，入口见文末；文中未在官方文档复核的口径，标注「待复核」，不要当成硬规定。
> 状态标记：✅ 已完成 ｜ ⚠️ 部分完成 / 待复核 ｜ ⬜ 未完成 / 待办。

---

## 1. 先分清两件事：接入路线、上报前置

### 1.1 两条接入路线（极易混，先选对）

| 路线 | 做法 | 投放端是否填数据源/监测链接 | 本流程覆盖 |
| --- | --- | --- | --- |
| **SDK 直报**（本团队采用） | 前端集成 `@dn-sdk/minigame`，SDK 直报 DN 数据源；归因靠 AppID 授权（ID Mapping）+ SDK 回传 openid，平台用 openid 匹配广告点击 | **不填**。投放端不填数据源 ID、不填监测链接（`__CALLBACK__`/cb/clickid 是 API 路线才填） | ✅ |
| **API 自归因** | 服务端拿 cb/clickid/openid 回传，需在投放端新建转化、填点击监测链接、选注册归因 | 填 | ⬜（本团队不走） |

> 营销单元编辑页的「转化」= oCPM **优化目标**选择（注册 / 激活 / 广告变现等），决定考核哪种行为；它不是「填数据源」。

### 1.2 上报前置最小集

SDK 上报本身只需要：**数据源 ID（`user_action_set_id`）+ `secret_key` + request 合法域名 + 成功 `setOpenId`**。

两条授权动作都属于**归因匹配 / 对账增强**，不阻塞上报链路：

| 授权线 | DN 入口 | 作用 | 是否阻塞上报 | 同意动作发生在哪 |
| --- | --- | --- | --- | --- |
| **A. 申请微信 AppID（ID Mapping）** | 工具箱 → 申请微信 AppID | 让 DN 获得解析该小游戏 openid/unionid 的权限，归因匹配到具体广告/单元 | 否 | 小游戏管理员在**微信公众平台后台**：功能 → 广告主 → 受众数据授权 → 已收到的授权申请 → 确认授权；须管理员本人操作，2 个工作日内处理，超时申请过期需重提；DN 状态从「申请中」变「申请成功」 |
| **B. 关联微信账号（pv/uv 对账）** | 平台授权 → 微信数据授权 | DN 以服务商身份扫码授权后拉取账号 pv、uv 等数据，做上报全量对账 | 否（仅对账辅助） | 管理员微信扫码，手机端勾选账号与授权项；一次只能选一个账号 |

**关键结论**

- 公众号、小程序、小游戏在微信体系内相互独立；第三方服务商必须对每个账号单独授权，授权了公众号不会自动带上小游戏。
- 一条 DN 规则：上报前必须先打开「资产分发」开关；分发关闭，数据不会分发给指定应用场景。

---

## 2. 接入前准备（DN 后台 + 微信公众平台）

| # | 步骤 | 说明 / 验收点 |
| --- | --- | --- |
| 2.1 | 确认小游戏 AppID、主体、管理员微信号 | 管理员微信号须能登录公众平台后台，否则授权动作无法完成 |
| 2.2 | DN 新建微信小游戏数据源 | 取 `user_action_set_id`（数据源 ID）和 `secret_key`；一个小游戏对应一个数据源，不区分环境 |
| 2.3 | 资产分发开「转化归因」 | 小游戏 IAA/IAP 开【转化归因】；一方数据合作按需开启；其余场景默认关 |
| 2.4 | 公众平台配置 request 合法域名 | 开发 → 开发设置 → 服务器域名，request 合法域名加 `https://api.datanexus.qq.com`；不加发不出去 |
| 2.5 | 隐私指引补合规条目 | 隐私协议/指引补「广告归因、OpenID、设备信息」条目；上线前完成 |
| 2.6 | 申请微信 AppID（ID Mapping） | 工具箱提交 AppID → 管理员在公众平台同意；状态变已授权后，日志才能归因到具体账户/单元 |
| 2.7 | （可选对账）关联微信账号 | 扫码后手机端勾选目标小游戏/账号；只做 pv/uv 对账，缺它不影响 SDK 上报 |

---

## 3. openid 身份能力（无自有后端时走微信云开发）

| # | 步骤 | 说明 / 验收点 |
| --- | --- | --- |
| 3.1 | 开通云开发环境 | 每个游戏**独立环境**，不复用、不走环境共享；记录完整环境 ID（前端调用用这串） |
| 3.2 | 部署身份云函数 | `getWXContext()` 取 openid/appid/unionid；云数据库判新注册 / 30 天回流；一次性返回 `{ openid, isRegisterUser, isReactiveUser }`；不用 AppSecret 调 `code2Session` |
| 3.3 | 建用户集合 + 索引 + 权限 | 集合按项目命名；`openid` 建唯一索引；权限设「所有用户不可读写（ADMINONLY）」 |

**工程与部署要点**

- 云函数用 `wx-server-sdk`；部署走开发者工具 CLI `cloud functions deploy`，`--remote-npm-install` 云端装依赖；首次创建可能状态冲突，等待 Active 后重试。
- CLI 无数据库集合/索引/权限命令，集合、唯一索引、ADMINONLY 权限需在 CloudBase 控制台（或云开发控制台）配置。
- 身份失败要有兜底：云函数不可用时不阻断主流程，行为上报按工程侧容错策略处理。

---

## 4. 工程接入 SDK

### 4.1 引入 SDK

- 包名 `@dn-sdk/minigame`（接入时版本以官方最新为准；深海当前 1.5.11）。
- 支持 npm 则 npm 安装；引擎不支持 npm 时从 `node_modules` 拷贝 `build` 文件夹进工程。

### 4.2 初始化单例（只 `new` 一次）

- `new SDK({ user_action_set_id, secret_key, appid })`；重复初始化会连带行为上报失败。
- 同一 `user_action_set_id` 只保留一个实例，双侧幂等拦截。

### 4.3 身份流程（顺序不能乱）

`wx.cloud.init` → `callFunction` 取身份 → `setOpenId` → 按注册 / 回流调对应行为。

- **必须先 `setOpenId` 再报注册**；未设 openid/unionid 会暂缓上报。
- 优先 openid，无 openid 才用 unionid。

### 4.4 必传行为

| 行为 | 上报方法 | 说明 |
| --- | --- | --- |
| `START_APP` 启动 | `onAppStart()` | 启动事件 |
| `REGISTER` 注册 | `onRegister()` | 归因核心；极性（首见 openid 即注册 vs 教程完成）按产品口径拍板，上线前与云函数语义对齐 |
| `RE_ACTIVE` 回流 | track，带 30 天口径 | 30 天回流用户；回流窗口是否可配/是否 SDK 自动判定，**待复核** |

### 4.5 IAA 广告完播事件

- **完播判定 `isEnded === true` 才计入**；广告跳过、播放失败、兜底发奖均不计入完播。
- 广告位标识（reason）由工程侧定义，与投放/报表口径对齐；标准 `action_type`、广告位枚举以官方 IAA 行为清单为准。
- **变现金额来源不明确时不报、不伪造**：激励视频 `OnClose` 通常只给 `isEnded`，无单次收益；单次估值待投放侧给。

### 4.6 隐私门禁（先同意后采集）

- 采集前先 `wx.requirePrivacyAuthorize` 拉起官方隐私弹窗组件；**同意后**才构造 SDK、取 openid、上报行为。
- 拒绝或 API 缺失时 fail-closed：不建 SDK、不调云、不上报，会话内不重复弹；C#/TS 侧不阻断主流程。
- 隐私弹窗组件在公众平台「基本设置 → 隐私授权弹窗」开启；开启后无法关闭。

### 4.7 环境兜底与调试开关

- 非微信环境 / 编辑器环境全程 no-op，不能发真实上报。
- `DebugEnabled`（调试日志开关）**上线前必须关**：debug 日志会打印含 `secret_key` 的上报参数。

### 4.8 启动去重要点（实战踩坑，务必固化）

- SDK 默认 `auto_track` 自动采集 `START_APP`；工程如果又手动调 `onAppStart()`，启动事件会报**两条**，服务端不去重，启动数翻倍。
- **统一口径（推荐方向）**：初始化构造参数显式传 `auto_track: false` 关闭自动生命周期采集，保留工程手动 `onAppStart()`；注册/回流/完播维持手动上报体系统一。
- 上线前在真机核对：一次启动只入库一条 `START_APP`，`is_sdk_auto_track=false`；若出现成对的 `_0`/`_1`，一条自动 `true`、一条手动 `false`，即重复未消除。

---

## 5. 出包与联调验收

| # | 步骤 | 说明 / 验收点 |
| --- | --- | --- |
| 5.1 | 导出微信包并核对产物 | SDK 文件、身份云函数、`cloudfunctionRoot`、云环境 ID 进产物；主包 / 总包体积在平台限额内；无调试符号 |
| 5.2 | 看请求返回 `code=0` | 开发者工具 Network 筛 `api.datanexus.qq.com`，返回 code=0 即成功；失败控制台前缀 `[@dn-sdk/minigame v1.x.x]` |
| 5.3 | DN 日志查询对账 | 行为类型 / 行为参数 / 版本号 / 设备 / 会话 / openid 与本地一致；无 `51000 Action Set Not Exist`、`51000 SecretKey Error`、网络/凭证异常；记录能入库即服务端接收成功 |
| 5.4 | 真机矩阵复测 | 新用户注册、老用户 30 天回流、广告完播、跳过、兜底发奖（不计入完播）、云函数失败兜底、隐私弹窗同意/拒绝两条路径 |
| 5.5 | 兼容性测试 + 关 debug | 公众平台「云测试服务」完成兼容性测试；确认 `DebugEnabled=false` |

**日志对账必看字段**：`wechat_openid`、`wechat_app_id`、`action_type`、`ad_reason`、`inner_param.app_version`、`device.brand+model`、`os`、`mp.wx_version+wx_platform`、`sdk_info.sdk_version`、`session_id`、`retry`、`retry_count`、`is_sdk_auto_track`、`user_action_set_id`、`log_id`。

---

## 6. 提审与灰度发布

> 出包联调通过后再走本段；提审材料合规项与工程门禁缺一不可。

### 6.1 提审前合规复核

- 网络类型选「联网」；隐私指引已生成且状态「已更新」；隐私授权弹窗组件已开启；UGC 场景已声明；备案已通过；服务类目 / 适龄提示正确。
- 工程侧「先同意后采集」门禁已接；`DebugEnabled=false`；产物无调试符号；版本号递增。

### 6.2 上传代码包并提交审核

开发者工具上传开发版本 → 公众平台「版本管理」→ 开发版本「提交审核」→ 填版本更新说明、网络类型联网 → 提交。已有审核中版本时不能重复提交；要替换在审版本需先撤回旧版本（以后台按钮状态为准）。

### 6.3 等待审批 + 体验版复测

审核结果推管理员微信服务通知 / 通知中心；审核期间可把开发版本设为体验版扫码真机复测（授权弹窗同意/拒绝、注册/回流、广告完播/跳过/兜底、云失败兜底）。被驳回按驳回原话补件后重新提交。

### 6.4 灰度规则（先小比例 / 白名单）

审核通过后「版本管理 → 审核版本 → 提交发布」，发布模式选 **「按微信号灰度」**（另一选项为全量发布）。两种灰度方式可叠加：

1. **发布比例**：滑块 0–100%，随机用户进灰度版，15 天内逐步发完；
2. **灰度白名单**：勾选「项目成员与体验成员」，填微信号（空格分隔，上限 100 人），名单内用户必进新版、不受比例随机影响。

> 稳妥做法：先比例 0% 只挂白名单自测，验过再抬比例。

### 6.5 灰度期监控与全量

灰度期盯崩溃/闪退、广告播放与完播、DN 上报入库（`START_APP/AD_VIDEO_FINISH/REGISTER`）、归因从「归因中」转有效；稳了再切全量。上线后 DN 后台对账：行为类型/参数/时间与本地一致，无 `51000/SecretKey/上报失败`，归因匹配到账户/单元；`RE_ACTIVE` 回流真机复核。

**灰度硬规则**

- 灰度版一旦提交**无法取消发布**，提交前务必确认比例与名单。
- 白名单填的是**微信号**，不是设备号 / 手机号 / openid。
- 新版本审核通过后重新发布灰度，会**覆盖/接替**上一次灰度版本，无需先撤回旧灰度；后台另有「撤销灰度发布」入口，撤销后所有用户回到上一个全量发布的线上版本。
- 静默更新：后台发新版后，本地缓存旧版最差 24 小时内下发，下次打开先更新再打开；真机看到旧版本号多为缓存未更新。

---

## 7. 投放端转化绑定（SDK 路线）

| # | 步骤 | 说明 / 验收点 |
| --- | --- | --- |
| 7.1 | 营销单元优化目标对齐投放考核 | 按投放目的在单元「转化」选对应目标：考核注册则选注册类，考核变现则选广告变现；SDK 路线无需手填数据源 / 监测链接。**待确认**：小游戏投放端「注册」目标是否可选、是否需先在 DN「转化规则 - 自建转化」把 REGISTER 建成可被投放端选用的转化规则 |
| 7.2 | 等 ID Mapping 授权通过后复核归因 | 日志归因结果从「归因中」匹配到具体归因账户 / 营销单元；未匹配时账户、单元显示 `-` 属正常（开发版样本 + 单元未考核注册） |

---

## 8. 常见报错码与排查

| 返回码 / 现象 | 含义 | 排查 |
| --- | --- | --- |
| `51000 Action Set Not Exist` | 数据源 ID 填错或数据源不存在 | 核对初始化 `user_action_set_id`，回 DN 数据源列表确认 |
| `51000 SecretKey Error` | 数据源 ID 与 `secret_key` 不匹配 | 核对两者是否同一数据源、密钥是否复制完整 |
| 调 `track` 后无上报请求 | 未设 openid/unionid，数据被暂缓上报 | 先完成身份流程并 `setOpenId` 再报行为 |
| 「请勿重复初始化 SDK」 | 相同数据源 ID 初始化了多个实例 | 同一 `user_action_set_id` 只保留一个实例 |
| 模拟器上报被识别无效 | 服务端判定模拟器数据无效 | 以真机 / 开发者工具实测为准；51000 也可能是无效数据 |
| 失败控制台前缀 | `[@dn-sdk/minigame v1.x.x]` | 按日志内错误原因排查；v1.4.0 起请求参数加密，抓包看不到明文 |

---

## 9. 上线前验收打勾清单（可复用）

- [ ] 数据源 ID / `secret_key` 已取到并与工程初始化一致
- [ ] request 合法域名 `https://api.datanexus.qq.com` 已配置
- [ ] 资产分发「转化归因」已开启
- [ ] 隐私指引已补广告归因/OpenID/设备信息条目并生成协议；隐私弹窗组件已开启
- [ ] 身份云函数部署成功，集合 `openid` 唯一索引 + ADMINONLY 权限落盘
- [ ] SDK 只初始化一次；先 `setOpenId` 再报注册
- [ ] `START_APP / REGISTER / RE_ACTIVE` 落点已接
- [ ] 广告完播仅 `isEnded===true` 上报；跳过/失败/兜底不计
- [ ] 隐私门禁：同意后采集，拒绝/缺 API fail-closed 且不阻断主流程
- [ ] 非微信/编辑器环境 no-op；`DebugEnabled=false`；无调试符号
- [ ] 真机一次启动只入库一条 `START_APP`（`is_sdk_auto_track=false`），无重复
- [ ] 真机看完广告后 `AD_VIDEO_FINISH` 入库，`retry=false`、无 51000/SecretKey/网络异常
- [ ] 真机矩阵：注册、回流、完播、跳过、兜底、云失败兜底、隐私同意/拒绝已走查
- [ ] 云测试兼容性测试通过
- [ ] 提审合规项（联网/备案/类目/适龄/版本号）复核通过

---

## 10. 官方文档入口

- 接入流程：https://datanexus.qq.com/doc/develop/guider/sdk/sdk_prepare
- 小游戏开发指引：https://datanexus.qq.com/doc/develop/guider/sdk/minigame/init
- 行为枚举：https://datanexus.qq.com/doc/develop/guider/interface/enum
- 申请 AppID FAQ：https://datanexus.qq.com/doc/develop/manual/tool/wechat_appid
- 关联微信账号说明：https://datanexus.qq.com/doc/develop/manual/auth/wx_auth
- 微信数据授权：https://datanexus.qq.com/web/link/wx
- 数据源接入：https://datanexus.qq.com/web/datasource
- 资产分发：https://datanexus.qq.com/web/asset/distribute
- 日志查询：https://datanexus.qq.com/web/monitor/logs
- 营销效果监测：https://datanexus.qq.com/web/monitor/conversion
- IAA 小游戏诊断：https://datanexus.qq.com/web/tool/iaa-diagnosis
- 数据对账：https://datanexus.qq.com/web/tool/reconciliation
- 质量看板：https://datanexus.qq.com/web/tool/quality-panel
- 工单反馈：https://e.qq.com/feedback/#/?source=10&category_id=184

---

## 附：待复核口径（不臆断，以官方 / 客服为准）

- `isRegisterUser` 极性：当前按「true = 本次首次创建用户记录」；上线前与云函数语义对齐。
- IAA 标准 `action_type`、广告位枚举、各广告位映射；变现金额来源（`OnClose` 仅给 `isEnded`，无单次收益）。
- `RE_ACTIVE` 回流窗口是否 30 天、是否 SDK 自动判定、是否可配。
- 广告点击事件（AD_CLICK）是否需要埋点，取决于投放优化目标；SDK 路线当前通常只接启动/注册/完播。
- 「API 并行回传」「接入达标时限」「七日 ROI 须 SDK 校验通过」等时限要求未在官方文档复核，不作硬规定。
