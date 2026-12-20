# CC 任务：投流 SDK（DataNexus）可行性核实结论 + 骨架落地

## 背景

SleepBug（深海助眠）微信小游戏要在腾讯广告投流，接入 DataNexus 小游戏 SDK（`@dn-sdk/minigame`）回传启动、注册、沉默回流和四个激励广告位的观看完成事件。工程纯本地存档、无后端账号体系；openid 方案定为微信云开发云函数（`wx.cloud` + `cloud.getWXContext()`），云环境尚未开通、环境 ID 待定。

可行性核实已完成（结论见下），本轮按已核实计划落地 C# 骨架 + JS 包装层 + 模板注入；**不导出微信包、不提交 git、不写死云环境 ID、不在客户端放微信 AppSecret**。

## 已核实事实（不用再翻案）

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`；Unity 2022.3.62f3；微信产物 `Builds\SleepBug_WX\minigame`。
- 微信能力走 Unity Package 插件 `Packages/com.qq.weixin.minigame`（WeChatWASM），C# 用 `WX.*` 直调；条件编译 `(UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR`。
- **wx.cloud 可行**：插件 `Runtime/wechat-default/unity-sdk/cloud.js` 封装 `WX_CloudInit`/`WX_CloudCallFunction`；C# 入口 `WX.cloud`（`WXBase.cs`），`WXCloud` 支持 `Init`/`CallFunction`；导出产物 `unity-sdk/cloud.js` 已存在。`getWXContext()` 只在云函数服务端可用；C# 无数据库查询封装，DB 判断放云函数内。
- **npm 包不能直接 import**：导出 `project.config.json` 为 `nodeModules:false`，无 `package.json`/`node_modules`/`miniprogram_npm`，裸包名不解析。采用官方 Unity 示例同形态：vendor 官方 ESM `build/index.js` 到自定义模板，手写 `dn-sdk.js` 挂 `GameGlobal.SleepBugDn`，`game.js` 增加相对 import；C# 用插件自带 `WX.CallJSFunction(sdkName, functionName, params object[])` 调 JS，**不自写 jslib、不启用 npm 构建**。

## SDK 参数（初始化必填，勿改）

- `user_action_set_id` = `1227518365`
- `secret_key` = `40981e055c79557b75f2a8af96ee1863`（DataNexus SDK 段密钥，官方要求放客户端初始化参数；**不是**微信 AppSecret）
- `appid` = `wx4e527625e15719d1`
- 必传行为：启动 `onAppStart()`；注册 `onRegister()`；沉默回流 `track('RE_ACTIVE', { backFlowDay: 30 })`；四个广告位观看完成走 `track` 自定义事件。

## 落地清单

### 新增

| 文件 | 职责 |
| --- | --- |
| `Assets/Scripts/Core/SleepBugTrack.cs` | C# 投流埋点静态封装：三参数常量、`Init()` 单次初始化、`RequestIdentity()` 云函数入口、`OnRewardedAdCompleted(reason)`、调试开关；沿用 `SleepBugAd.cs` 条件编译。 |
| `Assets/Scripts/Editor/SleepBugWxLifeCycle.cs` | 构建生命周期钩子 `afterBuildTemplate()` 检查并注入 `game.js` 的 `import './dn-sdk-minigame/dn-sdk';`；提供 public static `EnsureDnSdkImport(miniDir)` 供构建脚本兜底。 |
| `Assets/WX-WASM-SDK-V2/Editor/template/minigame/dn-sdk-minigame/index.js` | vendored 官方 `@dn-sdk/minigame@1.5.11` 的 `build/index.js`（ESM，自包含），不改内容、保留版权头；校验末尾 `export{Dn as SDK}`，记录 SHA256 到台账。 |
| `Assets/WX-WASM-SDK-V2/Editor/template/minigame/dn-sdk-minigame/dn-sdk.js` | 手写 JS 包装：SDK 单例、`setDebug`、`onAppStart`、`wx.cloud` 身份流程、`setOpenId`/`onRegister`/`RE_ACTIVE`、广告 `track`；全部 try/catch，不阻塞游戏。 |
| （后端，不在本仓库）云函数 `sleepbugIdentity` | 仅给契约，**本轮不实现**：`cloud.getWXContext()` 取 openid/appid/unionid；云数据库判新注册/回流；返回 `openid`、`isRegisterUser`、`isReactiveUser`。 |

### 修改

| 文件 | 改动 |
| --- | --- |
| `Assets/Scripts/Core/DeepSeaBootstrap.cs` | `BootSequence()` 开头加 `SleepBugTrack.Init(); SleepBugTrack.RequestIdentity();`；两方法内部不抛异常。 |
| `Assets/Scripts/Core/SleepBugAd.cs` | `SleepBugAdHost` 增加 `_currentReason`；`Show()` 记录 reason；`Update()` 先执行原 `cb` 发奖，`finally` 里 `if (ok) SleepBugTrack.OnRewardedAdCompleted(reason)`。 |
| `Assets/Scripts/Editor/SleepBugBuild.cs` | 构建流程后调用 `SleepBugWxLifeCycle.EnsureDnSdkImport(mini)`；失败 `Debug.LogError`。 |
| `Docs/投流SDK_DataNexus接入台账.md` | 补 SDK 版本/vendor 路径、云函数契约、待确认项、域名/隐私/授权。 |
| `Docs/工程工作记录.md` | 追加 2026-12-11 条目：日期 + 主题 + 涉及文件 + 要点 + 验证状态。 |

### 明确不改

四个广告位 ID、四个 reason 常量、现有广告播放流程与 stub；`TideWellPreview`/`MorphShopPanel`/`TideCurtainPanel`/`RewardBoxSpawner` 的业务回调；不新增 jslib；不启用 npm 构建；不覆盖 `game.js`/`game.json`/`project.config.json`。

## 关键实现口径

- JS 包装层导出 `GameGlobal.SleepBugDn = { init, requestIdentity, trackAdComplete }`；所有方法幂等、try/catch、绝不向 Unity 抛异常；不在模块顶层调 `wx.*`；不打印 `secret_key`；`getInitResult().inited` 为 false 时不调后续行为。
- `user_action_set_id` 必须转 Number（SDK 校验 number > 0）。
- 身份流程：`requestIdentity(fnName, envId)` → `wx.cloud.init`（envId 空则默认环境）→ `wx.cloud.callFunction` → 拿到三字段后 `setOpenId` → `isRegisterUser` 调 `onRegister`，`isReactiveUser` 调 `track('RE_ACTIVE', {backFlowDay:30})` → `flush`。
- 广告埋点：先发奖、后埋点；只在 `ok==true`（完整看完）上报；中途关闭/失败/Editor stub 不上报观看完成。
- 变现金额：微信客户端 `OnClose` 只有 `isEnded`，无单次收益；**默认不报金额、不伪造**，金额协议集中在 `dn-sdk.js` 一处，待投放侧给估值后再补。
- `AD_EVENT`（暂用 `AD_VIDEO_FINISH`）、`ad_placement_name` 枚举待以 DataNexus IAA 行为清单为准，先用占位并在台账标注待复核。
- 云环境 ID、云函数部署名、DB schema、`isRegisterUser` 极性（当前按 true=本次首次注册写）均为待确认项；骨架留对接位，不写死。

## 验收标准

- 编译 0 error；编辑器/非微信分支不引用 `WeChatWASM` 也能编译；条件编译分支在编辑器下不报错。
- 静态检查：四个 `AdUnit*` 与四个 `Reason*` 常量未变；自定义模板下无 `game.js`/`game.json`/`project.config.json` 覆盖；vendored `index.js` 末尾为 `export{Dn as SDK}`；`dn-sdk.js` 无 secret 日志。
- 不破坏现有广告 stub 与微信端流程。

## 禁止项

- 不顺手重构/格式化无关文件，不改与本任务无关的逻辑。
- 不做 git 提交、不打包导出微信包。
- 不写死云环境 ID、不在客户端放 AppSecret。
- API 并行回传、15 天时限、七日 ROI 等未复核口径，不要当成硬规则写进代码。
