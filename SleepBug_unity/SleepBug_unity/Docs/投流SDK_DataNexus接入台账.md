# SleepBug 投流 SDK（DataNexus）接入台账

> 记录深海助眠在腾讯广告投流侧的数据回传接入现状、已取参数与待办。后台配置日期：2026-12-11。

## 1. 基本信息

| 项 | 值 |
| --- | --- |
| 项目 | SleepBug（深海助眠） |
| 微信小游戏 AppID | `wx4e527625e15719d1` |
| DataNexus 登录账号 | 深海助眠（账号 ID `98592743`） |
| 后台地址 | https://datanexus.qq.com/web/datasource |
| 工程现状 | 纯本地存档、无后端账号体系；工程内无 `wx.login` / `wx.request` / 云开发 / 换 openid 后端 |

## 2. 已创建数据源（2026-12-11 18:48）

在「深海助眠 98592743」账号下新建微信小游戏类型数据源。

| 参数（SDK 初始化必填） | 值 |
| --- | --- |
| 数据源名称 | SleepBug 深海助眠 |
| `user_action_set_id`（数据源 ID） | `1227518365` |
| `secret_key`（SDK 段密钥） | `40981e055c79557b75f2a8af96ee1863` |
| `appid` | `wx4e527625e15719d1` |
| 数据源类型 | 微信 - 小游戏 |
| 创建方式 | 自建（来自 DN） |

- 弹窗中另有 **API 段 `access_token`**：当前未获取。本次走 **SDK 上报**，不用 `access_token`；后续若改 API 上报才需要去取。
- 密钥查看路径：数据源列表 → 操作列「查看密钥」。

## 2.1 云开发环境（2026-12-11 晚开通）

在公众平台小游戏后台「开发支持 → 云服务 → 云开发」扫码开通，环境已创建成功：

| 项 | 值 |
| --- | --- |
| 环境名称 | `sleepbug-cloud` |
| 环境 ID（完整，前端调用用这个） | `sleepbug-cloud-d1gw3ubdc655bc705` |
| 套餐 | 免费体验环境（开发测试期无需续费；**正式发布上线后第 15 天到期**，需转付费，个人版活动价 19.9 元/月） |
| 开通入口 | https://mp.weixin.qq.com/wxamp/cloudservice/clouddev |

- 前端 `CloudEnvId` 留空 = 用默认环境，代码无需写死环境 ID；若默认环境被换，再回填此 ID。
- 首开通后约 **10 分钟**云 API 才可用，期间 `wx.cloud` 调用报 `cloud init error: invalid scope` 属正常，不要反复重试。
- 计费口径（微信开放文档 2026-12-10 更新）：免费环境配额与基础套餐一致，不支持额外加购；未上线阶段免费；上线后第 15 天到期，长期使用须转付费；异常用量会自动转付费或封禁。

## 3. 资产分发开关状态（2026-12-11 18:50 开启）

进入「资产分发 → 分发详情」，已开启：

| 应用场景 | 状态 |
| --- | --- |
| 转化归因 | 已开启 |
| 一方数据合作 | 已开启 |
| 腾讯有数 | 关闭 |
| 商品广告&如翼 | 关闭 |
| 智能场景匹配 | 关闭 |
| 营销云 RTA 服务 | 关闭 |

## 4. SDK 初始化参考（来自 DataNexus 智能助手）

```js
import { SDK } from '@dn-sdk/minigame';
SDK.setDebug(true); // 仅调试期开启
const sdk = new SDK({
  user_action_set_id: '1227518365',
  secret_key: '40981e055c79557b75f2a8af96ee1863',
  appid: 'wx4e527625e15719d1',
});
```

- **openid 不在初始化参数里传**：初始化只传 `user_action_set_id` / `secret_key` / `appid`；openid 拿到后用 `sdk.setOpenId(openid)` 设置。所有用户都必须执行到初始化与 setOpenId，否则行为只缓存在本地、上报不成功。
- **归因方式限制（投放端妙问 AI 确认）**：微信小游戏推广归因方式**仅支持注册归因**（`CLAIM_TYPE_REGISTER`）。注册这个转化必须真正上报成功，模型才有正样本。
- **必传行为（决定模型能不能跑起来）**：

| 行为 | SDK 方法 | 是否必传 |
| --- | --- | --- |
| 启动小游戏 `START_APP` | `sdk.onAppStart()` | 必传 |
| 注册 `REGISTER` | `sdk.onRegister()` | 必传，归因核心 |
| 沉默唤起 `RE_ACTIVE` | `sdk.track('RE_ACTIVE', { backFlowDay: 30 })` | 必传 |
| 收藏 / 分享 / 创建角色 / 完成新手指引 | `track(...)` / `onCreateRole()` / `onTutorialFinish()` | 有对应玩法才报 |
| 付费 `PURCHASE` | `sdk.onPurchase(金额分)` | 纯 IAA，不用报 |

- IAA 广告变现无专用标准枚举，用 `track` 自定义事件携带参数（曝光 / 点击 / 观看完成 / 变现金额等）。
- 注意：SDK 实例同一参数只初始化一次，重复 `new SDK()` 会导致初始化失败并连带行为上报失败。
- 工程为 Unity 2022.3.62f3，SDK 经自定义模板 vendored ESM + `game.js` import 接入，C# 用插件自带 `WX.CallJSFunction` 调 `GameGlobal.SleepBugDn`（不新增 jslib）；详见 4.1。

### 4.1 工程侧接入实现（2026-12-11 落地，未导出验证）

| 项 | 内容 |
| --- | --- |
| vendored SDK | `Assets/WX-WASM-SDK-V2/Editor/template/minigame/dn-sdk-minigame/index.js`，来源 npm `@dn-sdk/minigame@1.5.11` 的 `build/index.js`（ESM，63,756 字节，SHA256 `01b40ac17a9dc054eb222246db2faff46460bbdf3c5a2a3a1bad0d091b9ffbf6`）。 |
| JS 包装 | `.../dn-sdk-minigame/dn-sdk.js`：`GameGlobal.SleepBugDn = { init, requestIdentity, trackAdComplete }`；SDK 单例、`setDebug`、`onAppStart`、`wx.cloud` 身份、`setOpenId`/`onRegister`/`RE_ACTIVE`、广告 track；全部 try/catch，不阻塞游戏。 |
| C# 封装 | `Assets/Scripts/Core/SleepBugTrack.cs`：三参数常量、`Init()` / `RequestIdentity()` / `OnRewardedAdCompleted(reason)`；`CloudEnvId` 留空=默认环境；`DebugEnabled=false`（上线必须关；SDK debug 会打印含 `secret_key` 的上报参数）。 |
| 模板注入 | `Assets/Scripts/Editor/SleepBugWxLifeCycle.cs` 在 `afterBuildTemplate` 往导出的 `game.js` 注入 `import './dn-sdk-minigame/dn-sdk';`，并在 `beforeCoverTemplate` 忽略 `.meta`；`Assets/Scripts/Editor/SleepBugBuild.cs` 构建后兜底校验，失败打 Error。 |
| 广告落点 | `SleepBugAdHost.Update()` 先执行原 onDone 发奖，`finally` 里 `ok==true` 才调 `SleepBugTrack.OnRewardedAdCompleted(reason)`；不改广告位 ID / reason / 播放流程。 |
| 启动落点 | `DeepSeaBootstrap.BootSequence()` 开头 `SleepBugTrack.Init(); SleepBugTrack.RequestIdentity();`。 |

当前实现口径：
- `onAppStart()` 在 JS `init()` 内、SDK 初始化成功后调用一次；SDK 只 `new` 一次，重复调用由 C#/JS 双侧幂等拦截。
- 身份流程：`wx.cloud.init`（envId 空则默认环境）→ `wx.cloud.callFunction` → `setOpenId` → `isRegisterUser` 为 true 时 `onRegister()`；`isReactiveUser` 为 true 时 `track('RE_ACTIVE', { backFlowDay: 30 })` → `flush()`。
- 广告事件：`AD_EVENT = 'AD_VIDEO_FINISH'` 是占位，待官方 IAA 行为清单确认；`ad_placement_name` 枚举未确认，当前不传；变现金额默认 0 = 不报，不伪造。
- 未写死云环境 ID；未在客户端放微信 AppSecret；云函数 `sleepbugIdentity` 仅给契约，尚未实现/部署。

云函数契约（后端待建，不在本仓库）：

```text
函数名：sleepbugIdentity
入参：{}
返回：{ openid: string, isRegisterUser: boolean, isReactiveUser: boolean }
逻辑：
  1. cloud.getWXContext() 取 OPENID / APPID / UNIONID；
  2. users 集合按 openid 查记录（openid 唯一索引）：
     - 不存在 → 新增记录，isRegisterUser=true，isReactiveUser=false；
     - 已存在 → isRegisterUser=false；lastLoginAt 距今 >= 30 天则 isReactiveUser=true；
  3. 更新 lastLoginAt；
  4. 返回三字段。
约定：isRegisterUser=true 表示“本次首次创建用户记录，需要上报 REGISTER”；
若后端语义是“已注册用户”，`dn-sdk.js` 的 `applyIdentity` 需取反，上线前必须与云函数对齐。
```

### 4.2 云函数落地位置与配置（CC 只读核实，2026-12-11 晚）

- **落盘位置**：`Builds/SleepBug_WX/minigame/` 每次导出会被递归清空（`WXConvertCore.ConvertCode`），所以 `cloudfunctions` 必须放在自定义导出模板 `Assets/WX-WASM-SDK-V2/Editor/template/minigame/cloudfunctions/sleepbugIdentity/`，随构建拷贝到产物；放 `Builds/` 会被删。
- **配置合并**：`project.config.json` / `game.json` 不走整文件覆盖，走 `mergeJSON`（Key-Value 叶子覆盖/新增，数组整枝替换）。模板侧只写增量 `{ "cloudfunctionRoot": "cloudfunctions/" }`；不要手改产物目录的 `project.config.json`。
- **云函数文件**：`index.js`（`exports.main`，`cloud.getWXContext()` 取 `OPENID/APPID/UNIONID`，`users` 集合按 openid 唯一索引判新注册 / 30 天回流）+ `package.json`（`wx-server-sdk ~2.6.3`）。部署选「上传并部署：云端安装依赖」，不需要本地 `node_modules`。
- **前后端一致性核对（CC 已核）**：函数名 `sleepbugIdentity`、返回字段 `{openid, isRegisterUser, isReactiveUser}` 与 `SleepBugTrack.cs` / `dn-sdk.js` 一致；类型必须原生 boolean；回流阈值 30 天须与 `dn-sdk.js` 的 `BACK_FLOW_DAY=30` 同步；`CloudEnvId` 当前留空走默认环境，CC 建议显式填完整环境 ID（见 2.1）以避免依赖默认环境并带上 `traceUser`。
- **控制台手工项（2026-12-12 已完成）**：CloudBase 控制台（`tcb.cloud.tencent.com/dev`，环境 `sleepbug-cloud-d1gw3ubdc655bc705`）已新建集合 `users`；`openid` 建唯一索引 `openid_1`（升序，唯一）；权限设「无权限[ADMINONLY]」（仅管理端可读写，全体用户不可读写），均已在页面回读确认落盘。
- **注意**：不要配 `cloudbaseRoot`（与 `cloudfunctionRoot` 二选一，配错会使「上传并部署」菜单消失）；不要轻易改 `packOptions.ignore`（数组整枝替换，要改须写全原有 3 项）。
- **待确认口径**：集合名是否加项目前缀；回流阈值是否 30 天；`isRegisterUser` 极性（true=本次新建记录）；`CloudEnvId` 留空还是显式填 ID；`lastLoginAt` 缺失按非回流；`unionid` 是否落库；是否需 `packOptions.ignore` 排除 `cloudfunctions`；是否提前加 `SleepBugBuild.EnsureCloudFunctionRoot` 兜底（建议先按模板合并验证，缺失再加）。

**2026-12-11 晚 CC 已落地（代码侧，未导出/未提交/未部署）**：口径已拍板——集合 `users`、回流 30 天、`isRegisterUser=true` 为本次新建记录、环境 ID 显式填 `sleepbug-cloud-d1gw3ubdc655bc705`、`unionid` 落库。
- 新增模板 `cloudfunctions/sleepbugIdentity/index.js`（`wx-server-sdk ~2.6.3`，`getWXContext` 取 openid/appid/unionid，新注册/30 天回流判断，返回三字段原生类型，无 AppSecret）+ `package.json`。
- 模板增量 `project.config.json`：`{"cloudfunctionRoot": "cloudfunctions/"}`。
- `SleepBugTrack.cs`：`CloudEnvId` 填入完整环境 ID。
- 验证：`node --check` 通过、JSON 合法、Unity 编译 0 error（仅存量 8 warning）；桩测试 7 分支符合预期。
- **剩余人工/联调项**：① ~~云控制台建 `users` 集合 + `openid` 唯一索引（权限所有用户不可读写）~~ **2026-12-12 已完成**；② ~~Unity 重新导出微信包~~ **2026-12-12 batchmode 已出包**；③ ~~开发者工具内右键 `sleepbugIdentity` → 上传并部署（云端装依赖）~~ **2026-12-12 CLI 复核完成**：云端 Active、Nodejs16.13、timeout 3s；云端 `index.js`/`package.json` 与本地产物包 SHA256 一致；云端 node_modules 已装 `wx-server-sdk 2.6.3`（@cloudbase/node-sdk 2.9.1 等依赖齐全）；产物包 `cloudfunctions/sleepbugIdentity/` + `cloudfunctionRoot:"cloudfunctions/"` + dn-sdk-minigame 齐全；④ ~~联调 openid / 注册 / 回流，DN 日志查询核对非 0 REGISTER/START_APP~~ **2026-12-12 已核：SDK 上报链路通**（见下条核查记录）。

### 4.3 联调核查记录（2026-12-12 下午，DN 后台日志查询 + 本地 storage/日志）

- **入库情况（2026-12-12 18:13 复核更新）**：数据源 `1227518365`、AppID `wx4e527625e15719d1`，今日 00:00:00–18:13:26 共 **37 条**，接入方式均为「小游戏SDK」。行为分布：`START_APP` 24、`REGISTER` 2、`AD_VIDEO_FINISH` 11；`RE_ACTIVE` 0 条（当前测试账号未跨 30 天回流，未触发属正常）。
- **原始日志字段（抽查 REGISTER）**：`wechat_openid`（真机 vivo `o1t9s3VrgyYGsCqctKbGTAPj5u9I`，与模拟器 openid 不同属正常）、`wechat_app_id`、`action_type` 齐全；设备 / OS / 网络 / 场景值（source_scene 1011）/ 微信版本均带；`unique_action_id`/`action_id` 已生成；`is_sdk_auto_track=false`（手动上报）、retry=false、`retry_count=0`、`user_action_set_id=1227518365`。
- **上报成功判定**：记录已入库即服务端接收成功（51000 Action Set Not Exist / SecretKey Error 会拒收、不入库）；本地模拟器日志无 `51000`/`SecretKey`/`REQUEST_ERROR`/`上报失败` 痕迹；本地队列仅残留 1 条 SDK 自动采集免认领行为 `TICKET`（未重试），无积压失败。DN 日志列表不展示请求原始返回码，`code=0` 以「已入库 + 无拒收错误」为准；最直接报文在开发者工具 Network 面板，本轮 GUI 取不到窗口。
- **归因状态**：37 条「归因结果」全部 = 归因中，归因账户 / 营销单元均为 `-`；这是投放单元转化绑定（5.1）尚未完成 + 开发版样本，暂未匹配到具体广告，**不影响 SDK 上报本身**。ID Mapping（申请 AppID）授权线 A 已闭环。
- **待复核**：① `START_APP` 偏多且 trace 成对（疑似 SDK 自动采集与手动 `onAppStart` 重复，或冷启动/onShow 各触发一次），需核 `auto_track` 是否重复；② `AD_VIDEO_FINISH` 为占位 action_type，后端已收下，但官方 IAA 行为清单与 `ad_placement_name` 枚举仍待确认；③ `RE_ACTIVE` 需用老用户身份复测；④ 完整真机矩阵（完播/跳过/兜底发奖/云失败兜底）待用户实机逐项验收。

### 4.4 投放端转化绑定核查（2026-12-12 傍晚，ad.qq.com 投放平台 + DN 后台）

**SDK 路线 vs API 路线口径（本轮已在官方文档 + 后台核实）**

- 本项目走 **SDK 直报**：前端 SDK 直报 DN 数据源，**投放端不填数据源 ID、不填监测链接**；`__CALLBACK__`/cb/clickid 监测链接是 API 自归因路线才填的。官方小游戏 SDK 指引（`minigame/init`）全篇只有准备→接入→初始化→setOpenId→上报→调试→对账→兼容测试，**没有"投放端绑定数据源 / 填监测链接"步骤**。归因靠线 A 的 AppID 授权（ID Mapping）+ SDK 回传 openid，平台侧用 openid 匹配点击。
- 投放单元编辑页的「转化」= oCPM **优化目标**选择（注册 / 激活 / 广告变现等），决定考核哪种行为，不是"填数据源"。
- ⚠️ 台账 P0-1 第 3 条记的"新建小游戏转化→首次数据接入→选 API(自归因上报)→填小游戏 ID→优化目标点击→注册归因→填点击监测链接"是 **API 自归因路线**路径，不要套到 SDK 路线。

**深海账户 98592743 现有两条测试单元（后台实测，2026-12-12 18:22 更新）**

| 单元 ID | 营销目的 | 推广产品 | 转化（优化目标） | 出价 / 预算 | 监测链接组 | 今日曝光 / 花费 / 目标转化 |
| --- | --- | --- | --- | --- | --- | --- |
| `174827026297` | 新客增长 | 微信小游戏 深海助眠 `wx4e527625e15719d1`，IAA 放置 | **广告变现-平台上报-广告变现** | 0.30 oCPM 元/广告变现；日预算 300 | 未填（空） | 14 / 0.01 / 0 |
| `174131928729` | 新游测试 | 同上 | **广告变现-平台上报-广告变现** | 0.15 oCPM 元/广告变现；日预算 300 | 未填（空） | 57 / 0.04 / 0 |

- 工作台：深海 `98592743` 今日目标转化量 **0**；另一个同主体账户 `97528166` 今日目标转化 36、花费 15.98（其数据源 / 转化配置尚未排查）。
- 待确认（后台 / 文档本轮未能定论）：① 小游戏投放端"注册"优化目标是否可选、名称；② 是否需先在 DN「转化规则 - 自建转化」把 `REGISTER` 建成可被投放端选用的转化规则；③ 37 条日志全「归因中」是因为单元未考核注册，还是授权 / 点击数据未回流。本轮内置浏览器切不动「自建转化」tab，帮助中心 cid=3018/3556 重定向到目录，未取到正文；需在真机投放平台手动切 tab 查看，或反馈工单 / 问投手确认。

## 5. 待办（按优先级）

### P0 — 接入前已由投放端妙问 AI 确认的结论

1. **上报方式已明确：必须自建接入，平台不会自动上报激活 / 注册。**
   - 平台不会替你自动上报激活 / 注册这类行为；两条路径：DataNexus 小游戏 SDK（前端埋点，`self_attributed=false` 全量上报）/ API 自归因（需服务端接收点击监测回调、解析 `__CALLBACK__`、`gdt_vid`，`self_attributed=true`）。
   - 本项目无后端，走 **SDK 路线**。报表里名称带「（平台上报）」的变现指标（广告变现 ARPU、注册首日广告变现 ARPU 等）属平台侧数据，不依赖自建回传；真正缺的是「注册」样本。
   - 【API 自归因路线，本项目 SDK 路线不走这条】投放端转化归因配置路径：新建小游戏转化 → 首次数据接入 → 选 API(自归因上报) → 转化类型微信小游戏 → 填小游戏 ID → 优化目标点击 → 归因方式注册归因 → 填点击监测链接。SDK 直报路线无需填监测链接（详见 4.4）。

2. **openid 是当前最关键障碍，纯前端拿不到，必须补一层接口。后端形态已核实并定为「微信云开发云函数」。**
   - `wx.login()` 的 `code` 换 openid 必须用 AppSecret，不能放在客户端，所以纯前端确实拿不到 openid；SDK 又要求所有用户都 `setOpenId`，否则行为只缓存本地、上报不成功。
   - 官方链路：由后端接口**一次性返回** `openid`、`isRegisterUser`、`isReactiveUser` 三个字段；前端先 `setOpenId(res.openid)`，再按是否注册用户调 `onRegister()` 或 `track('RE_ACTIVE')`。
   - 三方案对比（2026-12-11 已查微信开放文档核实，小游戏原生支持云开发 `wx.cloud`）：

   | 后端形态 | 是否采用 | 说明 |
   | --- | --- | --- |
   | ① 微信云开发云函数 | ✅ 采用 | 小游戏原生支持 `wx.cloud`；云函数由小游戏端调用时，微信侧已把 openid/appid/unionid 注入 `cloud.getWXContext()`，直接取即可，**无需在云函数里再用 AppSecret 调 `code2Session`**；云数据库判断新注册 / 回流，把三字段一次性返回前端。免买服务器。需在微信开发者工具开通云开发环境（建环境 / 选套餐）；Unity 导出后的 `wx.cloud` 调用可行性已在工程侧核实可行（见 4.1）。 |
   | ② 自建云服务器后端 | 可行但不采用 | 需买服务器、域名 / 备案，维护 `code2Session` 接口与新老用户库；个人开发者成本与维护偏重。 |
   | ③ 纯前端设备标识 | ❌ 不可行 | SDK 只认 openid / unionid，设备标识不能用于归因；`code2Session` 必须用 AppSecret，不能放客户端。 |
   - 云函数取 openid 依据（微信开放文档）：云函数 https://developers.weixin.qq.com/minigame/dev/wxcloud/guide/functions.html ；第一个云函数（getWXContext 返回 openid/appid/unionid）https://developers.weixin.qq.com/minigame/dev/wxcloud/guide/functions/getting-started.html 。
   - 工程侧已确认小游戏导出包可调用 `wx.cloud`（见 4.1）；若后续云开发不可用，再退回方案②自建后端。

### P1 — 后台 / 平台配置

3. **DataNexus 关联小游戏 AppID（2026-12-11 进展，未完成）**：
   - 工具箱「申请微信 AppID」已提交：AppID `wx4e527625e15719d1`，所属账号深海助眠、所属主体李荣，状态**申请中**。
   - **审批主体与时长（官方 FAQ 已核实，来源 `datanexus.qq.com/doc/develop/manual/tool/wechat_appid`）**：这条申请**不是腾讯广告人工排队审核**；发起后需**该 AppID 的小游戏管理员登录微信公众平台后台手动通过授权**，DN 侧状态才会从「申请中」变为已授权。官方未给固定审核工作日 / 小时数，**没有平台侧排队，管理员同意即生效**——所以"什么时候通过"取决于管理员何时去后台点同意，而不是等待某个系统时限。申请有效期天数、过期是否必须重新申请，公开文档与 DN 页面均未写明，待向客服复核。
   - **区分两个 DN 功能**：A「申请微信 AppID」= 让 DN 获得解析该小游戏 openid/unionid 的权限（ID Mapping），同意动作在公众平台后台；B「关联微信账号」（/web/link/wx）= DN 以服务商身份扫码授权后拉取公众号/小程序/小游戏的 pv、uv 等数据，走管理员微信扫码勾选授权项。
   - 「微信数据授权」扫码（B）只关联上 **Gummy-li 公众号 `wx138a35868298a568`**（2026-12-11 19:04 关联，已授权一整套公众号权限：消息管理 / 用户管理 / 账号服务 / 网页服务 / 多客服 / 群发 / 卡券 / 素材等），**这套公众号权限与小游戏 SDK 归因无关**。
   - 目标小游戏 `wx4e527625e15719d1` **未出现在 B 的扫码可选列表**（用户确认小游戏即当前扫码微信号绑定；疑似 B 扫码只列出当前管理员微信有权限的公众号/小程序，小游戏关联走 A「申请 AppID」；此点待向官方/客服复核，不当死结论）。
   - 那条误关联的 Gummy-li 公众号授权：不影响小游戏 SDK 接入，**可暂不解绑**；后续若要在 DN 读取该公众号数据再处理。
   - 页面：https://datanexus.qq.com/web/link/wx ；申请记录：https://datanexus.qq.com/web/tool/wx-appid/apply

4. **微信后台配置安全域名**：在微信公众平台小游戏的 request 合法域名中加入 `https://api.datanexus.qq.com`，不加就发不出去；尽量发布前配好，避免缓存导致域名不及时生效。

### P2 — 工程接入（交 CC）

5. 工程侧骨架已落地（见 4.1）：vendored SDK + JS 包装 + C# 封装 + 模板注入；待云开发环境开通、云函数 `sleepbugIdentity` 部署后联调 openid / 注册 / 回流。
6. 工程侧已接启动 / 注册 / 沉默唤起，以及四个激励广告位（`morph-trial`、`tide-double`、`tide-stamina`、`reward-box`）的观看完成事件；`AD_VIDEO_FINISH` 与 `ad_placement_name` 枚举待官方 IAA 行为清单复核，变现金额待投放侧给估值（当前不报金额）。
7. 上线前确认 `SleepBugTrack.DebugEnabled=false`（当前默认 false）；在微信开发者工具确认调用 `api.datanexus.qq.com/data-nexus-cgi/miniprogram` 返回 `code=0`，再到后台「日志查询」核对出现非 0 的 REGISTER / START_APP 记录。联调期如临时开 debug，注意 SDK 会打印含 `secret_key` 的上报参数，不能带进分发版。

### 重要提醒（SDK 归因阶段）

- 小游戏 SDK 上报的数据目前仍在 **归因流量实验**阶段，按规则要求**保持 API 同时回传**；若希望立刻用 SDK 数据做线上归因，需联系对应销售开通。否则可能出现「SDK 接好了，归因仍然为 0」。接完先查日志确认有数据，再查报表确认注册数动起来，两步都过才算打通。

## 6. 口径来源与待复核项

- 第 4、5 节中「归因仅支持注册归因」「SDK 必传行为」「openid 必须 setOpenId」「SDK 归因实验阶段需 API 并行回传」等结论，来自投放端「腾讯营销妙问」AI（2026-12-11）。AI 生成内容可能不准确，关键规则（尤其上线时限、转化目标校验要求）接入前以 DataNexus 官方文档 / 客服为准复核。
- 更正（2026-12-11 晚）：`wx3072a5b0e7562da9` 不是无关示例，它是**第二个游戏「摆摊王中王」**的小游戏 AppID（Cocos Creator 工程 `I:\NewWork2026\我是摆摊王小游戏\KingOfSales`，后台账户 ID `97528031`）；账户 ID `3910504` 仍与本项目无关。本项目深海助眠 AppID 以第 1、2 节 `wx4e527625e15719d1`、账户 `98592743` 为准。
- 妙问提到的「开始投放 15 天内（12-24 前）完成 SDK 接入达标」「七日变现 ROI 目标须 SDK 校验通过」等时限要求，尚未在官方文档 / 客服处复核，不作为死规定执行。
- 已核实（微信开放文档 + 本工程插件，2026-12-11）：微信小游戏原生支持云开发 `wx.cloud` 与云函数；云函数由小游戏端调用时通过 `cloud.getWXContext()` 直接注入 openid/appid/unionid，无需 AppSecret 调 `code2Session`。工程侧已核实：插件 `unity-sdk/cloud.js` 封装 `wx.cloud`，C# `WX.cloud` 可用，导出产物含 `unity-sdk/cloud.js`；落地方式见 4.1。
- 2026-12-11 工程侧落地后新增待确认：`isRegisterUser` 极性（当前按 true=本次首次注册）、云函数名 / 环境 ID / DB schema、`AD_VIDEO_FINISH` 与 `ad_placement_name` 枚举、变现金额来源、`auto_track` 是否与手动 `onAppStart` 重复、非 release 环境 COS 策略请求的域名白名单；上线前关闭 debug。
- 已核实（DataNexus 官方 FAQ，2026-12-11，`/doc/develop/manual/tool/wechat_appid`）：「申请微信 AppID」不是腾讯广告人工排队审核，需小游戏管理员登录微信公众平台后台手动同意授权；无固定审核时限，同意即生效。申请有效期 / 过期重提规则官方未写明，待客服复核。
- 2026-12-11 晚 云环境开通排查（未完成，卡点）：微信开发者工具 2.02.2611301 RC 已打开深海助眠工程（devtype=miniprogram，模拟器在跑）。菜单（项目/文件/工具/界面）、命令面板（搜「云开发 / cloud」无命令）、左右侧栏、顶部工具栏图标均未定位到「云开发」入口；未弹出独立云控制台窗口；本地 `Builds/SleepBug_WX/minigame` 无 `cloudfunctions` 目录、无 `envList.js`、`project.config.json` 无 `cloudfunctionRoot`。官方快速开始 / FAQ 口径：工具栏点「云开发」按钮打开云控制台→开通→建环境（新用户有开发期免费环境，正式使用需付费；首开通后约 10 分钟云 API 才可用，期间报 `invalid scope` 属正常）。待确认：① 工具当前登录微信号是否为该小游戏管理员/开发者（非管理员入口可能不显示）；② 该主体是否已在公众平台开通云服务；③ RC 版小游戏模式入口位置与旧文档截图是否一致。另一备选通道：公众平台小游戏后台（mp.weixin.qq.com）管理员扫码后核对云服务状态。
- **结果（2026-12-11 晚，卡点已解）**：根因是公众平台侧云开发尚未开通（非工具 bug、非登录身份问题）。已在公众平台后台「云服务 → 云开发」扫码开通成功，环境名称 / 完整环境 ID 见 2.1；开通约 10 分钟后云 API 可用，届时开发者工具内云开发控制台入口才会出现。
- 后台日志查询：2026-12-12 下午核查已入库 35 条（分布见 4.3）；此前 0 条是创建数据源之前的状态。

## 7. 相关后台入口

- 数据源接入：https://datanexus.qq.com/web/datasource
- 资产分发：https://datanexus.qq.com/web/asset/distribute
- 日志查询：https://datanexus.qq.com/web/monitor/logs
- 微信数据授权：https://datanexus.qq.com/web/link/wx
- 官方文档：
  - 接入流程 https://datanexus.qq.com/doc/develop/guider/sdk/sdk_prepare
  - 微信小游戏开发指引 https://datanexus.qq.com/doc/develop/guider/sdk/minigame/init

## 8. 第二游戏：摆摊王中王（待接入）

### 8.1 现状（2026-12-11 晚核实）

| 项 | 值 |
| --- | --- |
| 游戏名 | 摆摊王中王（KingOfSales） |
| 工程路径 | `I:\NewWork2026\我是摆摊王小游戏\KingOfSales`（**Cocos Creator**，非 Unity） |
| 微信小游戏 AppID | `wx3072a5b0e7562da9`（`build/wechatgame/project.config.json`） |
| DN 账户 | 摆摊王中王 `97528031`（另有李荣 `97528166`，未排查） |
| 主体 | **李荣**（2026-12-11 晚 DN 申请记录后台核实，与深海助眠同主体） |
| DN 数据源（已建） | 数据源名称「摆摊王中王」；`user_action_set_id` = **1227522041**；SDK 段 `secret_key` = **9e92346487904deb3ab24b7e1227127f**；类型 微信-小游戏；AppID `wx3072a5b0e7562da9`；创建方式 自建（来自DN）；创建时间 2026-12-11 21:59:30 |
| 分发开关（已配） | 转化归因=开（22:01:26）、一方数据合作=开（22:01:13）；腾讯有数、商品广告&如翼、智能场景匹配、营销云RTA 均关 |
| AppID 授权（进行中） | 工具箱「申请微信 AppID」`wx3072a5b0e7562da9`，状态**申请中**，所属账号摆摊王中王、主体李荣、权限范围本账号、申请日期 2026-12-11；待小游戏管理员在公众平台「工具箱→受众数据授权→已收到的授权申请」通过（提示 2 个工作日内，过期重提） |
| request 合法域名（已配） | `https://api.datanexus.qq.com` 已加入 request 合法域名（2026-12-11 晚，管理员扫码确认后落盘；核对：request 行=该域名，socket/uploadFile/downloadFile/udp/tcp/DNS/预连接 均为空） |
| 云开发环境（已开通） | 环境名称 `kos-cloud`；**完整环境 ID `kos-cloud-d8gjctsg0d265ed00`**（前端调用填这串）；免费体验环境，控制台实测 **40000 点/月**；独立环境，不复用深海助眠 `sleepbug-cloud-d1gw3ubdc655bc705`（见 8.3）。开通时间 2026-12-11 晚 |
| 引擎 / 语言 | Cocos Creator **3.8.8** + TypeScript；`assets/scripts` 56 个 `.ts` / 32,317 行，扁平无子目录 |
| 入口 | 唯一场景 `assets/scenes/Main.scene`；Canvas 挂 `GameManager`（非单例），无 `director.loadScene`，全部界面由 `GameManager.onLoad()` 代码构建；启动链 `onLoad` → `Telemetry.init()` → 存档迁移 → `buildBootUI()` → 音频初始化 → `showStartPage()` → 点开始 `enterOfficeFromStart()` → `OfficeScene.open()` |
| 联网 / 平台现状 | 全工程 **0 个** `wx.request` / `wx.login` / `wx.cloud` / openid / unionid / 云函数；现有埋点仅 `Telemetry.ts`（`wx.getRealtimeLogManager`），明确不采 OpenID |
| 激励广告位（现状） | ① 结算翻倍 `adunit-d1d57bf6dba1e323`（`ResultCard.ts:153/672`，完播判定 `:629` `isEnded===true`）；② 体力补满 `adunit-63c3bb3fe9979afe`（`ResultCard.ts:156`、`StaminaAd.ts`，完播判定 `:92`）。总开关 `ADS_ENABLED = !sys.isNative`（微信端开、原生端关）；拉取失败有"兜底发奖"，**不算真实完播，DN 不得计入 `AD_VIDEO_FINISH`** |
| 存档 / 身份 | `localStorage` / `sys.localStorage` 逐 key `kos_*`，无统一玩家对象；无账号体系 / 登录态 / 设备唯一 id；本地新老线索仅 `hasBackupSnapshot()`、`isTutorialDone()`；`getLastLoginTime()` 因 setter 从未调用而恒为 0 |
| npm / 云开发现状 | 根 `package.json` 无 `dependencies`；无 `node_modules` / `miniprogram_npm` / `cloudfunctions`；两个 `project.config.json` 均无 `cloudfunctionRoot`；工程无 npm 包进产物先例 |
| 摸底任务书 | `I:\NewWork2026\我是摆摊王小游戏\KingOfSales\docs\CC任务_DNSDK摸底.md`；CC 简报计划 `C:\Users\Administrator\.claude\plans\cc-cocos-sleepy-sphinx.md` |

### 8.2 接入流程（对照深海助眠已走过的步骤）

**A. DN 后台（账户 97528031，AppID wx3072a5b0e7562da9）**
1. 新建微信小游戏数据源，取 `user_action_set_id` / `secret_key`，绑定该 AppID。
2. 资产分发开启「转化归因」「一方数据合作」。
3. 工具箱「申请微信 AppID」填 `wx3072a5b0e7562da9`；小游戏管理员在公众平台同意授权，DN 状态变已授权。
4. 公众平台后台 request 合法域名加 `https://api.datanexus.qq.com`。

**B. 后端 openid 能力（云开发）**
5. 开通云环境，或共享深海助眠环境（见 8.3，前提同主体）。
6. 部署身份云函数（可复用 `sleepbugIdentity` 代码）：`getWXContext` 取 openid/appid/unionid，判新注册 / 30 天回流，返回 `{openid, isRegisterUser, isReactiveUser}`。
7. 建用户集合 + openid 唯一索引 + 权限「所有用户不可读写」。

**C. Cocos 工程接入 SDK**
8. 接 `@dn-sdk/minigame`（Cocos 工程的 npm / 插件方式，与 Unity vendored 方式不同，落地前在工程内核实现状）。
9. 启动调 init / 取身份；广告看完埋点；`setOpenId` → `onRegister` / `RE_ACTIVE`。
10. 重新导出微信包，核对 SDK 文件 / 云函数 / `cloudfunctionRoot` 进产物。

**D. 联调验收**
11. 工具内 `callFunction` 通、openid 拿到、上报返回 `code=0`。
12. DN 日志查询出现非 0 REGISTER / START_APP，报表注册数动起来。
13. 上线前关闭 debug。

### 8.3 云环境方案（已拍板：各自独立环境，不走环境共享）

**结论：两个游戏同一主体，可以也应该各自开通一个独立云环境。**

- **环境隔离规则**：每个云环境拥有独立 EnvId、独立数据库实例 / 云函数 / 云存储，环境之间资源互相隔离；多个应用、不同业务数据需要创建多个环境（CloudBase 官方「创建环境」）。
- **开通方式**：在摆摊王中王自己的公众平台后台（或其开发者工具）开通云开发，系统为它分配第二个独立 EnvId；**不是**在深海助眠现有环境里"再建一个"，也不需要走环境共享授权。两个环境挂在同一主体 / 同一腾讯云账号名下，但资源与配额互不挤占。
- **免费额度口径（2026-12-11 实测）**：摆摊王中王作为独立小游戏账号已成功开通第二个免费体验环境（`kos-cloud-d8gjctsg0d265ed00`），控制台配额 **40000 点/月**。微信计费文档口径为"免费环境配额与基础套餐一致"（基础套餐 40000 点/月）；CloudBase 价格文档另有"免费体验 3000 点/月"的旧表述，两者存在口径差异，**以各自控制台实际展示为准**。免费环境不支持加购资源包 / 不开按量付费；上线后环境到期时间变为上线后第 15 天，长期用须转付费个人版（活动价 19.9 元/月）。
- **环境共享（备选，已核实条件，本次仍倾向独立）**：同主体下可把一个环境授权给另一小游戏共用。官方硬条件（2026-09-01 指南）：
  - 只能授权**当前小程序自有的环境**；A 拿到 B 授权的环境，不能再二次转授给 C。
  - 资源方（深海助眠）必须先有 `cloudbase_auth` 云函数做鉴权；被共享方 `cloud.init()` 时会**先执行**该函数，函数不存在则报找不到 FunctionName。
  - 被共享方代码跨账号调用：`new wx.cloud.Cloud({ resourceAppid, resourceEnv })`，`await init()` 后再 `callFunction`；权限可按环境 / 资源项自定义。
  - 代价：两游戏挤同一份免费配额（3000 点/月），量大互抢；数据库 / 云函数混在一个环境，用户数据必须按 `appid` 隔离；多一套共享鉴权维护；解除共享后被共享方所有云资源调用立即不可用。
  - 独立环境更省心：各开各的 EnvId、互不干扰、无需共享授权，故本次倾向独立。
- 文档：环境隔离与多环境 https://docs.cloudbase.net/quick-start/create-env ；小游戏计费说明 https://developers.weixin.qq.com/minigame/dev/wxcloud/billing/Billing_Instructions.html ；环境共享（备查）https://developers.weixin.qq.com/minigame/dev/wxcloud/guide/resource-sharing/guidance.html

### 8.4 CC 只读摸底结论（2026-12-11，deepseek-flash，未改文件）

**推荐接入形态（Cocos 3.8.8）**
1. **SDK 引入**：npm 锁 `@dn-sdk/minigame@1.5.11`，`import { SDK } from '@dn-sdk/minigame/build/index.mjs'`，提交 `package-lock.json`；若 Creator 3.8.8 构建解析失败，降级为把 `build/index.mjs` 拷到 `assets/scripts/vendor/dn-sdk/` 相对 import。**不建议**照抄 Unity 往 build-template 塞 ESM。
2. **封装层**：新增 `assets/scripts/DataNexus.ts` + `DnConfig.ts`（凭证 / 开关 / 枚举）；在 `GameManager.onLoad()` 的 `Telemetry.init()` 后加一行初始化；编辑器 / 非微信环境全 no-op。
3. **身份流程**：新增云函数 `dnIdentity`，`getWXContext()` 取 OPENID / UNIONID / APPID，云数据库 `dn_users` 以 openid 为 `_id` 记 `firstSeenAt / lastSeenAt`；客户端异步 `setOpenId`，新用户 `onRegister`，30 天回流报 `RE_ACTIVE`。**老用户回填**：云无记录但本地有历史 → 只 `setOpenId`，不误报注册。
4. **广告埋点落点**：`AD_CLICK` 在取得 ad、排除 noad/noenv 后、`show()` 前；`AD_VIDEO_FINISH` 只挂两处 `isEnded===true`（`ResultCard.ts:629`、`StaminaAd.ts:92`）；`AD_PLACEMENT_SHOW` 在激励入口 UI 可见时（口径待确认）。参数只传 `ad_placement_name`（体力=2 明确；**结算翻倍无明确枚举，必须后台确认**）。
5. **与 Unity 方案差异**：C#→TS、模板 vendor→npm import、Unity 启动脚本→`GameManager.onLoad`、Unity 广告封装→两处现有微信激励视频 `isEnded` 分支；云函数身份思路可复用，注册 / 回流规则按本工程重设计。

**可埋点落点清单**
| 事件 | 落点 | 缺口 |
| --- | --- | --- |
| 启动 / 进主界面 | `GameManager.onLoad()`(384)；SDK `auto_track` 自动 `START_APP` / `ENTER_FOREGROUND` | 无 |
| 首次注册 / 新手完成 | 注册：云函数首见 openid → `setOpenId` + `onRegister()`；新手完成：`TutorialFlow.doneTutorial()`(102) / `onFarmModePicked()`(289) | 无 openid / 云函数 |
| 沉默回流 | 云函数返回 `daysSinceLast>=30` → `RE_ACTIVE`（是否自动待确认） | 无服务端 lastSeen；`kos_last_login_v1` setter 从未调用 |
| 激励广告完播 | `ResultCard.ts:629`、`StaminaAd.ts:92` 的 `isEnded===true` 分支 | 只差 DN 调用 |

**待拍板 / 待核（P0，落代码前）**
1. DN 凭证：`user_action_set_id` / `secret_key` / `appid`、IAA 数据源与归因开关。
2. 结算翻倍的 `ad_placement_name` 枚举（1=复活？4=金币？8=宝箱？）；体力位枚举。
3. 注册口径：首次进入即注册还是引导完成？回流报 `RE_ACTIVE` 还是也 `onRegister`？30 天窗口是否可配、是否 SDK 自动。
4. openid 来源：**已定 = 微信云开发**，独立环境 `kos-cloud-d8gjctsg0d265ed00`，不复用深海环境、不走环境共享；云函数 `getWXContext()` 取 OPENID/UNIONID/APPID。
5. `secret_key` 进客户端的合规确认。
6. npm / `.mjs` 在 3.8.8 的构建 spike（未实测）；云函数源码位置与 `cloudfunctionRoot` 是否被 builder 保留。
7. 隐私协议补"广告归因 / OpenID / 设备信息"；`https://api.datanexus.qq.com` 加 request 合法域名（**已配**，见 8.1）。
8. 文档口径滞后：`docs/微信运营对接底稿_2026-11-27.md` 仍写 `ADS_ENABLED=false`、adunit 占位，代码实际已开广告并填真实 ID。

**验证路径（落地后）**：`tsc --noEmit -p tsconfig.check.json` → `tools\run_verify_p1.bat` → Creator 构建 spike（确认 SDK 进包、主包增量、`cloudfunctionRoot` 保留）→ 开发者工具 Network 筛 `datanexus.qq.com` → 真机矩阵（新用户 / 老用户 / 30 天回流 / 完播 / 跳过 / 兜底 / 云失败 / 编辑器 no-op）→ 后台与云库对账。

### 8.4.1 CC 落地结果（2026-12-11，deepseek-flash，未导出/未提交/未部署）

**Spike 结论**：npm 方案可行，**无需降级 vendor**。`@dn-sdk/minigame@1.5.11` 在 Creator 3.8.8 可正常解析编译进包；注意包内只有 `build/index.js`、**无 `build/index.mjs`**，包声明 `type: module`，实现用 `import { SDK } from '@dn-sdk/minigame'`（包根导入）。隔离副本构建：SDK 进 `bundle.js`，主包脚本合计约 **+67 KB**，可接受。

**落盘文件**：
- `assets/scripts/DnConfig.ts`（+meta）：凭证、`DebugEnabled=false`、云环境 ID、云函数名、事件名、广告位枚举（体力=2；结算翻倍 `-1` 占位标 TODO 待核）。
- `assets/scripts/DataNexus.ts`（+meta）：SDK 单例只 `new` 一次、`init/requestIdentity/setOpenId/onRegister/track/flush`、广告三接口；非微信/编辑器全程 no-op；openid 本地缓存 `kos_dn_openid_v1`；首见报注册、≥30 天报 `RE_ACTIVE` 后 `flush`。
- `assets/scripts/GameManager.ts`：import `DataNexus`，`onLoad()` 中 `Telemetry.init()` 之后 `DataNexus.init()`（约 L389）。
- `assets/scripts/ResultCard.ts`：结算翻倍 `AD_CLICK`（排除 noad/noenv 后、`show()` 前，L608）；`AD_VIDEO_FINISH` 仅 `res.isEnded===true` 分支（L635）。
- `assets/scripts/StaminaAd.ts`：体力位 `AD_CLICK`（L79）；`AD_VIDEO_FINISH` 仅 `isEnded===true`（L98）。
- `package.json` / `package-lock.json`：新增 `@dn-sdk/minigame@1.5.11` 与 lockfile（`node_modules` 被 gitignore）。
- `cloudfunctions/dnIdentity/index.js` + `package.json`：`getWXContext()` 取 OPENID/UNIONID/APPID；`dn_users` 以 openid 为 `_id`；新用户 `isRegisterUser=true`；≥30 天 `isReactiveUser=true`；返回原生三字段无 `data` 外壳；集合不存在自动 `createCollection` 重试一次。
- `build-templates/wechatgame/cloudfunctions/dnIdentity/*`：云函数构建模板镜像（见下条关键发现）。
- `build-templates/wechatgame/project.config.json`、`build/wechatgame/project.config.json`：增量 `cloudfunctionRoot: "cloudfunctions/"`；未配 `cloudbaseRoot`。
- `docs/AI工作记录.md`：开场区 + 明细第 745 条记录。

**关键发现（builder 行为）**：Creator builder **不会把工程根目录 `cloudfunctions/` 复制到产物**；已通过 `build-templates/wechatgame/cloudfunctions/` 镜像解决，实测产物含 `cloudfunctions/dnIdentity/index.js`、`package.json`。

**检查结果**：`tsc -p tsconfig.check.json --noEmit` EXIT=0（零 diagnostics）；`node --check` 云函数通过；JSON 全部合法。既有循环依赖 warn（`StaminaAd ↔ ResultCard` 互相 import）为接入前存量，本次新增 `DataNexus/DnConfig` 为叶子模块未新增循环；builder 子进程池收尾 SIGTERM、CocosCreator CLI 退出码 36 均为该 CLI 既有现象，非失败。

**剩余人工 / 联调项**：① DN AppID 授权在公众平台通过；② 开发者工具右键 `dnIdentity` → 上传并部署（云端装依赖）；③ 云控制台确认 `dn_users` 集合与 openid 唯一索引（权限所有用户不可读写）；④ 联调 openid/注册/回流，DN 日志查询核对非 0 REGISTER/START_APP。

**仍待拍板 / 待核**：注册口径（首见 openid 即注册 vs 教程完成）；结算翻倍 `ad_placement_name` 枚举；30 天回流窗口是否可配 / SDK 是否自动回流；`secret_key` 进客户端合规；隐私协议补"广告归因/OpenID/设备信息"；`AD_PLACEMENT_SHOW` 仅留接口暂无调用点。
