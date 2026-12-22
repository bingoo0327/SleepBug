# AI 工作记录

## 2026-12-08　SleepBug 上线/宣发美术素材一套

- 主题：按微信小游戏素材清单规格，用项目既有 KV 与官方 logo 出一套《深海助眠》上线素材（更正：非《摆摊王中王》）
- 涉及文件：`上线素材_20261208/`（19 个成品 + 00_总览图.jpg + README.md）、`深海助眠_上线素材_20261208.zip`、合成脚本 `_tmp_logoexport/compose_sleepbug.py`、logo 母版 `_tmp_logoexport/logo_master.png`
- 要点：
  - 素材源为 `主题KV_01~15_动态版.png` 与 `logo.psd`（aggdraw 合成导出的 2617×1492 透明 logo），不新造画风
  - 封面 09 海雪静域为底，logo 居中，标语“轻触一下 · 静静上浮”
  - 推广图遮罩改为“越靠下越暗 + 白字深描边投影”，修正了此前渐变方向反了导致的硬边
  - 分享图遮罩改为左浓右淡（横向渐变），去掉了 x=320 处的竖直接缝
  - 全部按平台上限二分压缩，实测均在限值内
- 验证状态：封面、宣传图、推广图（竖/横）、分享图、总览图已逐张读像素复核；未做：备案截图 12 张（须真机截图）、30s 预热视频

## 2026-12-08　SleepBug 深海生物鸣叫 6 款样音

- 主题：为《深海助眠》做 6 款"海底生物轻轻叫一声"的样音，供挑选（宁静治愈向，禁止嚎叫/噪声/凶悍）
- 涉及文件：`音效样音_20261208_深海生物鸣叫/`（01_海豚长哨、02_鲸歌低吟、03_水母脉动、04_气泡啾鸣、05_珊瑚长笛、06_深渊回声 + 00_波形总览.png + 00_频谱总览.png + README.md）、生成脚本 `_tools/sfx_gen/gen_creature_calls.py`
- 要点：
  - 纯 DSP 合成（谐波叠加 + 谐振腔共鸣 + 轻量梳状混响），无采样、无外部素材
  - 六款基频刻意分层（2.9k / 124–86 / 216–188 / 0.5–1k / 0.74–1k / 0.39–0.30 kHz），同场景不互相掩蔽
  - 统一弱起—慢滑—长尾；无宽带噪声层，>6kHz 能量最高 0.16%
  - 44.1kHz / 16bit / 立体声（左右仅全通相位差），峰值 -6dBFS（06 为 -7）
- 验证状态：已逐条量测时长/峰值/RMS/末 50ms 静音/高频占比，并逐条核对频谱图与波形包络；实际听感由用户在实机验收

## 2026-12-08　SleepBug 点击角色短鸣啾 6 款（长鸣叫的短版）

- 主题：把上一批 2.7–4.8 秒的"深海生物鸣叫"改成点击角色即响的短版，0.44–0.76 秒，按生物各配一版
- 涉及文件：`音效样音_20261208_角色鸣啾/`（01_水母_气泡啾、02_章鱼_湿咕啾、03_螃蟹_壳腔啾、04_炮口_低弹啾、05_皇冠_玻璃啾、06_小鱼_双连啾 + 00_波形总览.png + 00_频谱总览.png + README.md）、脚本 `_tools/sfx_gen/gen_creature_chirps.py`
- 要点：
  - 起音 18–35ms、滑音 65–160ms、指数衰减 tau 0.085–0.21s，听感是"一声啾"而非"一段哨"
  - 六条按"最响 50ms 能量"配平到 -13.0 dBFS；因低频峰值高，峰值特意允许 -2.4 ~ -6.7 不等
  - 修掉两个问题：音符提前截断造成的宽频"咔"（改为 40ms 余弦收束）；波形图稀疏抽样造成的假锯齿
  - 无宽带噪声，>6kHz 能量 0.00%；44.1kHz/16bit/立体声
- 验证状态：已量测时长/峰值/整段RMS/最响50ms/末50ms/高频占比/最大采样步进，并核对频谱图与波形图；实机听感由用户验收

## 2026-12-08　SleepBug 五形态点击反应音替换为短鸣啾

- 主题：把新做的 5 条"点击角色短鸣啾"接入游戏，替换原 sb_react_* 反应音（小鱼 06 暂不用）
- 涉及文件：`SleepBug_unity/Assets/Resources/Audio/Sfx/sb_react_shuimu.wav`（←01_水母_气泡啾）、`sb_react_zhangyu.wav`（←02_章鱼_湿咕啾）、`sb_react_pangxie.wav`（←03_螃蟹_壳腔啾）、`sb_react_cannon.wav`（←04_炮口_低弹啾）、`sb_react_crown.wav`（←05_皇冠_玻璃啾）；旧版备份在 `_backup/角色反应音_旧版_20261208/`
- 要点：
  - 不改代码：`JellyViewController.TryPlayReaction()` → `SleepBugAudio.PlayReaction(form.Id)` 已有五形态映射，替换同名 wav 即可，`.meta`（GUID/导入设置）保持不变
  - 播放路径仍为 Resources/Audio/Sfx，44.1kHz/16bit/立体声；音量仍走 PlayReaction 的 0.42 系数
  - 无代码改动，无需重新编译；Unity 重新获得焦点时会自动重导入这 5 个资源
- 验证状态：已核对 5 个目标文件的新旧体积/时长映射与 .meta 存在性；实机点击听感由用户验收

## 2026-12-12　DN 接入标准流程清单梳理（SOP，跨游戏复用）

- 主题：把深海助眠 / 摆摊王中王两条线的 DN 接入流程从头到尾梳理成标准清单，逐项打勾，供后续新游戏接入复用。
- 涉及文件：`Docs/DN接入标准流程清单_SOP.md`（新增）；未改任何工程源码 / 产物。
- 要点：
  - 区分两条授权线：A「申请微信 AppID」= ID Mapping 归因授权（公众平台后台同意）；B「关联微信账号」= pv/uv 对账辅助（服务商扫码授权）；二者都不是 SDK 上报前置。
  - 标准顺序：后台准备 → openid 云开发能力 → 工程接 SDK → 出包联调验收 → 投放端转化绑定。
  - 深海现状：数据源/分发/合法域名/云环境/用户集合/SDK 链路已通（日志查询 35 条入库，无 51000/SecretKey 错误）；待办为 ID Mapping 审批、关联账号、投放绑定、合规隐私条目、真机回流复测。
  - 摆摊王现状：数据源/分发/域名/云环境/工程 SDK 已落地；待办为 AppID 授权、云函数部署、dn_users 集合索引权限、联调对账。
- 验证状态：流程口径对照 DN 官方文档（接入流程/小游戏指引/两条授权说明）核实；清单状态以本轮后台与本地日志核查为准，未编译、未打包、未提交。

## 2026-12-12　深海 ID Mapping 授权闭环（申请微信 AppID）

- 主题：完成深海小游戏 `wx4e527625e15719d1` 的 DN ID Mapping 授权确认，核对公众平台与 DN 双侧状态。
- 涉及文件：`Docs/DN接入标准流程清单_SOP.md`（1.6 行 ⬜→✅、0 节补审批入口路径）；未改工程源码 / 产物。
- 要点：
  - 公众平台路径：功能 → 广告主 → 受众数据授权 → 已收到的授权申请；账号 `98592743` 深海助眠，状态**已授权**，发起 2026-12-11 19:01；回传数据用途为 openid/unionid 广告归因、效果追踪、oCPM 优化。
  - DN 侧「工具箱 → 申请微信 AppID」卡片状态由「申请中」刷新为**「申请成功」**，权限范围本账号，主体李荣。
  - 审批须管理员本人操作，2 个工作日内处理，超时申请过期需重提；入口此前在开发管理/账号设置/通知中心均未找到，正确入口在「广告主 → 受众数据授权」。
- 验证状态：公众平台截图与 DN 后台截图双侧回读确认；授权线 B（关联微信账号 pv/uv 对账）仍仅绑 Gummy-li 公众号，深海小游戏未进可选列表，待 DN 客服/投手复核；未编译、未打包、未提交。

## 2026-12-12　深海授权线 B（关联微信账号）DN AI 答复核查

- 主题：就"深海小游戏为何没出现在 DN 关联账号扫码可选列表"咨询 DN 后台 AI，梳理明确结论与未覆盖项。
- 涉及文件：`Docs/DN接入标准流程清单_SOP.md`（1.7 行 ⬜→⚠️，补 AI 答复口径）；未改工程源码 / 产物。
- 要点：
  - AI 答复：小游戏在「关联微信账号」支持范围内，扫不到不是"小游戏不走这条线"；优先排查扫码身份（须小游戏管理员个人微信号，号只管理公众号则列表只出公众号）、授权范围（本账号/本公司）、公众平台审批闭环。
  - AI 明确知识库未覆盖、无法确认：pv/uv 对账具体链路与口径；服务商侧是否为该 AppID 开放关联授权范围、补开路径、由谁在哪个后台操作——这部分需反馈工单或投手确认。
  - 线 B 仅 pv/uv 对账辅助，不阻塞 SDK 上报与线 A ID Mapping 归因。
- 验证状态：AI 会话正文在 DN apply 标签浮层回读核对；成员管理角色页本轮被鉴权重定向，未读到角色列表；未编译、未打包、未提交。

## 2026-12-12　深海云函数部署与产物复核（#210，CLI 核查，无代码改动）

- 主题：复核深海身份云函数 `sleepbugIdentity` 云端部署状态与最新产物包完整性，确认身份能力侧闭环。
- 涉及文件：`Docs/DN接入标准流程清单_SOP.md`（2.2 行 ⚠️→✅）；`SleepBug_unity/.../Docs/投流SDK_DataNexus接入台账.md`、`工程工作记录.md`；未改工程源码/产物。
- 要点：
  - CLI `cloud functions info`：云端 `sleepbugIdentity` Active、Nodejs16.13、timeout 3s；环境 `sleepbug-cloud-d1gw3ubdc655bc705`。
  - 云端 `index.js`/`package.json` 与本地产物包 SHA256 一致；云端 node_modules 已装 `wx-server-sdk 2.6.3`（@cloudbase/node-sdk 2.9.1 等依赖齐全）。
  - 产物包 `cloudfunctions/sleepbugIdentity/`（index.js 3372B、package.json 212B）+ `cloudfunctionRoot:"cloudfunctions/"` + `dn-sdk-minigame`（index.js 63756B / dn-sdk.js 6472B）齐全。
- 验证状态：CLI list/info/download 闭环复核通过，临时下载目录已清理；未打包、未上传发布、未 git 提交。剩余 #211 联调闭环（code=0 证据、真机矩阵复测）。

## 2026-12-12　深海联调闭环后台/本地核查（#211，无代码改动）

- 主题：复核深海 SDK 上报入库、身份字段与归因状态，梳理可核完项与待真机验收项。
- 涉及文件：`Docs/DN接入标准流程清单_SOP.md`（4.2/4.3 数据更新）；`SleepBug_unity/.../Docs/投流SDK_DataNexus接入台账.md`、`工程工作记录.md`；未改工程源码/产物。
- 要点：
  - 今日 00:00–18:13 共 37 条入库：START_APP 24、AD_VIDEO_FINISH 11、REGISTER 2、RE_ACTIVE 0；全部归因中、账户/单元 `-`（投放转化绑定未做 + 开发版样本）。
  - REGISTER 原始 JSON 字段齐全：openid（真机 vivo）/appid/action_type/设备/SDK 1.5.11；`is_sdk_auto_track=false` 手动上报、retry=false、user_action_set_id 正确。
  - 本地队列仅残留 1 条 SDK 自动采集免认领行为 TICKET（未重试）；OPENID/LOCAL_ID 已写入；无 51000/SecretKey 拒收。
  - code=0 直接报文在开发者工具 Network 面板，本轮 GUI 取不到窗口，以「已入库 + 无拒收错误」判定链路通。
- 待办（非本次后台核查能闭环）：真机矩阵（老用户回流/完播/跳过/兜底/云失败兜底）；5.1 投放端转化目标绑定数据源；上线前隐私条目、兼容测试、关 debug；线 B 对账可选，待工单/投手。
- 验证状态：后台日志与本地 storage 交叉核对完成；未打包、未上传发布、未 git 提交。

## 2026-12-12　深海投放端转化绑定口径核查（#211 子项，无代码改动）

- 主题：核查 SDK 直报路线下投放端如何绑定转化目标 / 数据源，实测深海两条测试单元配置，区分 SDK 与 API 两条路线口径。
- 涉及文件：`Docs/DN接入标准流程清单_SOP.md`（阶段 5 标准表 + 深海 5.1/5.2 行更新）；`SleepBug_unity/.../Docs/投流SDK_DataNexus接入台账.md`（新增 4.4 段、P0-1 API 路径加注）；未改工程源码/产物。
- 要点：
  - SDK 直报路线（本项目）：投放端**不填数据源 ID、不填监测链接**；归因靠线 A AppID 授权 + openid 匹配点击。官方小游戏 SDK 指引全篇无"投放端绑定数据源/填监测链接"步骤。监测链接（`__CALLBACK__`/cb/clickid）属 API 自归因路线。
  - 深海 `98592743` 两条单元：`174827026297`（新客增长，0.30 oCPM）、`174131928729`（新游测试，0.15 oCPM），推广产品均为深海助眠 `wx4e527625e15719d1`（IAA 放置）；两条「转化」都选 **广告变现-平台上报-广告变现**，监测链接组未填；今日目标转化量 0。
  - 待确认（本轮后台/文档未能定论）：投放端"注册"优化目标是否可选、是否需先在 DN「转化规则-自建转化」把 REGISTER 建成可被选用的转化规则；全归因中是单元未考核注册还是点击数据未回流。内置浏览器切不动「自建转化」tab，帮助中心重定向目录，需真机投放平台手动查看或工单/投手确认。
- 验证状态：后台单元编辑页与工作台数据回读核实；SDK 口径对照官方接入流程 `sdk_prepare` 与小游戏指引 `minigame/init`；未打包、未上传发布、未 git 提交。

## 2026-12-12　深海隐私指引现状核查 + 工程 debug 开关复核（#211 子项，无代码改动）

- 主题：复核上线前合规项：隐私保护指引第三方 SDK 条目现状、工程调试开关与兜底逻辑。
- 涉及文件：`Docs/DN接入标准流程清单_SOP.md`（1.5 行改 ⚠️、4.5 行改 ⚠️ 并记录复核结论）；未改工程源码/产物。
- 要点：
  - 工程侧只读复核：`SleepBugTrack.cs` L37 `DebugEnabled=false`；`dn-sdk.js` `SDK.setDebug(!!debug)` 跟随开关、SDK 单例幂等、`setOpenId` 须 `code===0` 才继续、云函数失败/身份缺 openid 兜底复位、广告 `ad_placement_name=0` 不传、`revenue<=0` 不报不伪造。
  - 公众平台基本设置：深海「用户隐私保护指引」列表状态**已更新**；详情第三方 SDK 条目在子应用内，本轮内置浏览器加载失败（页面连接异常），尚未核对是否已填 DN SDK。合规条目口径：第三方 SDK 名「腾讯营销小游戏 SDK」、提供方「深圳市腾讯计算机系统有限公司」、目的「广告监测/归因/效果优化」、信息类型「设备信息、去标识化 id、使用状态及注册/角色/分享/付费/退出等行为数据」、隐私政策链接 `https://datanexus.qq.com/doc/develop/compliance/minigame/privacy_policy`；入口 设置→基本设置→服务内容声明→用户隐私保护指引→去完善。
- 验证状态：工程源码与 JS 桥逐行回读；后台列表状态回读；隐私详情子应用本轮不可达，条目待本机进后台核对/补填；未打包、未上传发布、未 git 提交。

## 2026-12-12　深海隐私指引第二个单选被锁根因定位（#211 子项，无代码改动）

- 主题：用户在隐私指引编辑页选不了"本小程序处理了用户信息"，定位根因并给出官方解锁路径。
- 涉及文件：`Docs/DN接入标准流程清单_SOP.md`（1.5 行更新卡点与解锁路径）；未改工程源码/产物。
- 要点：
  - 根因：账号在备案/提审被定为**单机模式**、签了单机承诺函（当前及未来均不处理任何个人信息），后台强制只能选"不处理信息"，第二个单选被锁（官方 Q&A nrjs.html Q2）。
  - 解锁路径：**版本管理 → 开发版本 → 提交审核 → 网络类型**，把单机改为**联网（联机）**重新提交；联机游戏须走完小程序备案才能发布；审核通过后第二个单选才可勾，再回填 DN 第三方 SDK 条目（名称/提供方/目的/信息类型/政策链接口径同上一条）。
  - 提示：切联网属提审信息变更；建议先完成 SDK 联调与真机验收，到正式提审时再切，避免提前提交未就绪版本进审核。
- 验证状态：对照官方小游戏备案指南 Q2 与后台版本管理页现状；未代点提审、未打包、未上传发布、未 git 提交。

## 2026-12-12　深海后台版本现状核查（#211 子项，无代码改动）

- 主题：核查公众平台线上/开发版本与本地最新包是否一致，回答"是否需重新打包上传再切网络类型"。
- 涉及文件：`Docs/DN接入标准流程清单_SOP.md`（4.1 行补充未上传事实）；未改工程源码/产物。
- 要点：
  - 后台现状：线上版本 `1.0.7`（2026-12-10 19:16:35 发布）、开发版本 `1.0.7`（2026-12-10 16:54:57 提交），两版均**不含 12-12 的 DN SDK / 云函数 / 广告位 / 宝箱水滴改动**。
  - 本地 12-12 最新 batchmode 包（`Builds\SleepBug_WX\minigame`，7/7 校验通过）**尚未上传公众平台**；工程源码本轮只读复核无改动，不必为提审再重打。
  - 正确顺序（真机复测通过、代码定稿后）：开发者工具上传最新包（版本号递增，如 1.0.8）→ 版本管理开发版 → 提交审核 → 网络类型选联网 → 联机补小程序备案 → 审核通过后回填隐私指引第三方 SDK 条目。
  - 时机：现处联调/真机验收阶段，暂不上传提审，避免提交未验收版本被驳回重提。
- 验证状态：后台版本管理页版本号/时间/备注回读；未代点上传、未提审、未打包、未 git 提交。

## 2026-12-12　深海拍板路径 1（SDK 直报），CC 重出微信提审定稿包（#212）

- 主题：确认深海/摆摊王走路径 1 接 DN 归因回传；由 CC batchmode 重新导出干净定稿微信包并核对产物。
- 涉及文件：`SleepBug_unity/Builds/SleepBug_WX/minigame`（新包）、`Builds/SleepBug_WX/build-report-20261212.md`（覆盖）、`SleepBug_unity/Docs/工程工作记录.md`（末尾追加）；主 Agent 未改业务代码。
- 要点：
  - 路线决策：要投流做点击-转化归因/oCPM 优化，必须走路径 1（SDK 直报 openid + 转化行为）；路径 2 纯单机匿名无法深度优化。深海当前工程即路径 1。
  - CC 出包：Unity 2022.3.62f3 batchmode `-executeMethod SleepBugBuild.BuildWeChatMinigame`，退出码 0，耗时约 185 秒，`WXConvertCore.DoExport = SUCCEED`；无 CS error / Exception / 导出失败 / DN 注入失败。
  - 产物 7 项核对全过：appid `wx4e527625e15719d1`、`cloudfunctionRoot:"cloudfunctions/"`、DN SDK 进包、云函数进包、分包齐全、主包 0.93 MB / minigame 合计 18.80 MB（≤20MB）、无调试符号、`hideAfterCallmain:false`/`iconConfig.visible:false`；`DebugEnabled=false` 保持。
  - 未改：业务逻辑、埋点事件、广告位 ID、DN 凭证、云环境 ID、金额口径；未 git 提交、未上传发布。
- 验证状态：CC 侧退出码 0 + 7 项产物核对通过，打包报告与工程工作记录已落盘；主 Agent 未做编译/运行复核，实机体验与广告观感待用户验收。
- 待办（提审前）：开发者工具上传 1.0.8 定稿包 → 真机复测（注册/30 天回流/完播/跳过/兜底/云失败兜底）→ 提交审核网络类型选联网 → 补小程序备案 → 审核通过回填隐私指引 DN SDK 条目；线 B 关联账号与 5.1 注册优化目标口径仍待工单/投手确认。

## 2026-12-12　深海隐私指引表单填完并生成协议 + 授权弹窗组件核查（#218 前置，无代码改动）

- 主题：在公众平台标准化隐私指引表单逐项填完工程实际采集信息、第三方 SDK 与联系方式，生成协议；核查后台隐私授权弹窗组件状态。
- 涉及文件：公众平台后台（设置→基本设置→服务内容声明→用户隐私保护指引）；本轮未改工程源码/产物，未打包、未上传、未 git 提交。
- 要点（已落盘并经预览正文逐项回读核对）：
  - 第 1 块「开发者处理的信息」：自定义项目「用户标识（openid）、使用行为数据」，用途「识别用户身份、进行广告归因与回流判断、优化广告效果」；设备信息用途「广告监测、广告归因、广告效果优化」。标准微信 API 勾选表（昵称头像/位置/运动/手机号/相册/传感器/剪切板等 19 项）工程 0 调用，全部不勾。
  - 第 2 块「第三方插件信息/SDK」：SDK 名「腾讯营销小游戏 SDK」，提供方「深圳市腾讯计算机系统有限公司」；设备信息用途「广告监测、广告归因、广告效果优化」；自定义项目「用户标识(openid)、设备标识、行为数据」，用途「广告归因、回流判断与广告效果优化」。SDK 标准 API 表同样不勾。
  - 第 3 块「你的权益」联系方式：选邮箱，填 `13424367686@163.com`（个人主体无客服电话，不填电话）。
  - 第 4 块「信息存储」：用户拍板选 B「承诺最短必要期限」（不绑死天数，口径最稳），未选固定 30 天。
  - 第 5 块「信息使用规则」：超出目的再次告知方式填「弹窗」。第 6 块对外提供默认承诺不改；底部承诺框勾选，预览校验通过，点「确定并生成协议」返回「生成成功」。
  - 后台「隐私授权弹窗」组件状态：**已开启**（MP 后台-基本设置-隐私授权弹窗-设置，官方合规辅助组件，开启后无法关闭；未自定义弹窗前由平台在首次调用隐私接口前自动征求同意）。
- 工程侧授权拉起（#218，已交 CC 补齐）：原工程启动即 `Init()` + `RequestIdentity()` 采集，全工程无 `requirePrivacyAuthorize`/`onNeedPrivacyAuthorization` 调用。CC 已在 `dn-sdk.js` 现有 `SleepBugDn` 桥内加隐私门禁：采集前先 `wx.requirePrivacyAuthorize` 拉起后台已开启的官方隐私弹窗组件，同意才构造 SDK/onAppStart/取 openid/上报；拒绝或 API 缺失 fail-closed（不建 SDK、不调 wx.cloud、不上报，会话内不重复弹，C# 侧不阻断主流程）；`SleepBugTrack.cs` 仅同步注释无逻辑改动。
- 验证状态：后台表单回读 + 预览协议逐项核对一致；CC 侧 `dn-sdk.js` Node 语法检查通过、stub+mock wx 三路径 17 项断言全过、两个 csproj `dotnet build` 0 error。#219 已由 CC batchmode 重出微信包：`DoExport=SUCCEED`、退出码 0，产物 `dn-sdk-minigame/dn-sdk.js`（9,182B，旧版 6,472B）与模板逐字节一致、`requirePrivacyAuthorize` 命中 4 处；主包 0.93MB（≤4）、合计 18.79MB（≤20）合格；云函数/加载页配置/无调试符号核对通过；日志无 CS error/Exception/注入失败。同意/拒绝真实弹窗与拒绝后游戏广告兜底待用户实机验收。**提交实况（后台版本管理回读）**：新包已于 2026-12-12 21:44:01 上传为开发版本，21:45:08 提交审核，当前 `1.0.8` 审核中；线上版本仍为 `1.0.7`（2026-12-10 19:16:35，不含 DN SDK）。后台不显示包内代码，真机授权路径仍需用户验收；未发版、未 git 提交。

## 2026-12-12　SOP 补全「提审→灰度→对账」流程段（#219 收尾）

- 主题：在 `Docs/DN接入标准流程清单_SOP.md` 标准流程中新增阶段 5「提交审核与灰度发布」（5.1 提审合规复核 / 5.2 上传提交审核 / 5.3 等待审批+体验版复测 / 5.4 灰度发布比例+白名单 / 5.5 灰度监控与全量），原阶段 5「投放端转化绑定」顺延为阶段 6（6.1/6.2）。
- 涉及文件：`Docs/DN接入标准流程清单_SOP.md`；未改工程代码 / 产物。
- 要点（按小游戏官方 `code-beta.html` 口径）：审核通过后「提交发布」可选全量或按微信号灰度；灰度比例 0–100%（15 天逐步发完），灰度白名单填微信号（≤100 人，项目/体验成员可勾）；两者可叠加，稳妥先 0% 只挂白名单自测；**灰度版提交后无法取消**，白名单填微信号非设备号/手机号/openid。深海状态表同步刷新 4.1 提审现状、补阶段 5 行；摆摊王对照表补 5.1–5.5 待办行。
- 验证状态：SOP 阶段编号通读连贯（标准流程 1–6、深海状态 1–6）；交叉引用已改为 6.1/6.2。无代码改动，不涉及编译/真机验收。

## 2026-12-12　摆摊王 dnIdentity 云函数部署 + 交接执行包梳理

- 主题：完成摆摊王中王 DN 身份云函数云端部署，并把摆摊王接入剩余步骤整理成交接执行包；摆摊王后续交由另一会话执行，本会话继续守深海助眠。
- 涉及文件：摆摊王 `docs/DN接入落地执行包_交接.md`（新建）、`docs/AI工作记录.md` #746；主项目 `Docs/DN接入标准流程清单_SOP.md` 摆摊王对照表 1.4/2.2/2.3 行更新。未改工程业务代码。
- 要点：①CLI `cloud functions deploy` 把 `dnIdentity` 部署到环境 `kos-cloud-d8gjctsg0d265ed00`（`--remote-npm-install` 云端装 wx-server-sdk）；首次 Creating 状态冲突，等待约 25 秒 Active 后重试成功；云端 Active Nodejs16.13，回读 index.js 与源码 SHA256 一致。②交接包收录：凭证快照（AppID `wx3072a5b0e7562da9`、账户 `97528031`、数据源 `1227522041`、环境/函数/集合）、已落地文件与埋点落点、隐私门禁现状、剩余待办（`dn_users` 集合与 ADMINONLY 权限、公众平台域名与隐私指引、AppID 授权、出包联调对账、真机矩阵、提审灰度、投放绑定）、待拍板口径 Q1–Q6、通道事实与踩坑、后台入口、13 项验收打勾清单。③CLI 无数据库命令；当前 tcb 登录账号看不到 `kos-cloud`，集合/权限需在开发者工具云开发控制台或切摆摊王对应腾讯云账号操作。
- 验证状态：云函数部署并 hash 复核一致；交接文档与 SOP 对照表落盘。未做：集合/权限配置、后台授权、出包与真机对账，待另一会话按交接清单执行。深海 `1.0.8` 仍在审核中，本会话不做新改动。

## 2026-12-12　深海 DN 后台对账（白名单真机首轮）

- 主题：回读 DN 日志页核对上报接收与归因状态，确认 SDK 链路是否打通。
- 涉及文件：无工程改动；DN 后台 `/web/monitor/logs`（账户 `98592743` / 数据源 `1227518365`）。
- 要点：全天 16:00:44–22:52:12 共 **82 条**入库——START_APP 57、AD_VIDEO_FINISH 20、REGISTER 5、AD_CLICK 0、RE_ACTIVE 0。归因中 28 条（20:13:26 起，归因账户/单元 `-`），不归因 54 条（19:55:58 及之前）。原始日志：SDK 1.5.11、`retry=false`、`is_sdk_auto_track=false`、openid 已回填、app_id 深海；**无 51000 / SecretKey Error / requestError**。早期不归因系 AppID 授权（ID Mapping）生效前上报；「归因中」尚待匹配广告点击，白名单自测非广告进入属正常。最新完播来自 iPhone 15 pro max（release，微信 8.0.81）；一条 REGISTER 来自 Android develop 调试环境。
- 待核：①AD_CLICK 0 条——核对广告位点击埋点是否 `show()` 前触发、是否被 noad/noenv 拦截；②RE_ACTIVE 待 ≥30 天回流老用户验证；③归因闭环待真实广告点击链路复测。
- 验证状态：后台日志回读 + 原始 JSON 字段逐项核对；未改代码、未发版。归因是否成功需等灰度/真实投放后回看。

## 2026-12-12　深海 1.0.8 灰度白名单复测（第二轮对账）

- 主题：`1.0.8` 审核通过后白名单真机再跑一轮，回读 DN 日志确认上报接收与有无阻断性 bug，评估是否可正式提交存量版。
- 涉及文件：无工程改动；DN 后台 `/web/monitor/logs`；工程复核 `Assets/Scripts/Core/SleepBugTrack.cs`、`SleepBugAd.cs`。
- 要点：本轮 22:46:25–23:01:25 共 **3 条**入库——START_APP 1（22:49:43）、AD_VIDEO_FINISH 2（22:52:12、22:59:15）。设备 iPhone 15 pro max / iOS 18.7.8 / 微信 8.0.81，`app_env_version=release`、`app_version=1.0.8`、SDK 1.5.11；openid `o1t9s3SFabT5IrdOwQ6kHJwky6kg` 已回填，app_id 深海、数据源 1227518365 正确；无 51000 / SecretKey Error / requestError。全天累计仍为 82 条（START_APP 57、完播 20、REGISTER 5、AD_CLICK 0、RE_ACTIVE 0）。
- 复核结论：①完播链路闭合——`SleepBugAdHost.Update` 仅 `isEnded=true` 才调 `OnRewardedAdCompleted`，跳过/失败/兜底走 false，OnError 销毁失效实例，不崩不误报。②**AD_CLICK=0 非漏发**：工程层只接了 init / requestIdentity / trackAdComplete（完播）三类上报，未接广告点击埋点方法；是否补点击事件取决于投放优化目标。③22:59 完播 `retry=true / retry_count=1`（SDK 重试一次后入库），另两条一次成功，属偶发网络自愈，非硬故障。④归因仍「归因中」、账户/单元 `-`：白名单自测非广告点击进入，匹配不到广告点击正常；归因成功须等真实投放点击链路。⑤RE_ACTIVE=0 待 ≥30 天老用户回流验证。
- 待投放侧确认：是否补 AD_CLICK 点击事件；四个广告位单次变现金额估值（当前 `RevenueCents` 全返 0，未伪造）。
- 验证状态：DN 服务端接收正常、抽查原始 JSON 字段无误、工程埋点与兜底逻辑复核闭合；未改代码、未代发版。发布动作（全量/灰度）由用户在公众平台版本管理确认，灰度版提交后不可取消。

## 2026-12-13　深海 1.0.8 Android 真机复测（第三轮对账）

- 主题：白名单在 Android 真机再跑一轮，回读 DN 日志核对上报；顺带复核启动事件是否重复上报。
- 涉及文件：无工程改动；DN 后台 `/web/monitor/logs`；复核 `dn-sdk.js`、SDK 包 `index.js`、官方小游戏 init 文档。
- 要点：11:00:45 共 **2 条** START_APP 入库，同一台 vivo V2366HA / Android 16 / 微信 8.0.80，`app_env_version=release`、`app_version=1.0.8`、SDK 1.5.11，openid `o1t9s3VrgyYGsCqctKbGTAPj5u9I` 已回填，数据源 1227518365 正确；**无 51000 / SecretKey Error / requestError**，`retry=false`、`retry_count=0`。Android 真机启动链路打通。
- 发现问题（启动重复上报）：两条启动来自同一 session 同时刻——一条 `is_sdk_auto_track=true`（SDK 自动采集），一条 `false` 且带 `is_special_method=true`（工程手动 `sdk.onAppStart()`）。SDK 配置默认 `autoTrack:true` 自动采 START_APP，工程在 `doInit` 又手动调 `onAppStart()`，于是启动事件报两条、服务端不去重，启动数会翻倍。官方口径：自动采集行为仅用于数据校验；`onAppStart()` 为手动正式上报。
- 待办（交 CC，方案待用户拍板）：方向 1 删掉手动 `onAppStart()`、依赖 SDK 自动采集；方向 2 保留手动 `onAppStart()`、初始化传 `auto_track:false` 关闭自动采集（与手动注册/完播体系统一）。
- 待验：本轮日志未见 AD_VIDEO_FINISH，需确认 Android 上是否看完一支广告；若看了完播未入库则是 Android 广告链路问题，若没看则仍缺完播验证。
- 验证状态：后台日志回读 + 原始 JSON + SDK 源码/官方文档三方核对；未改代码、未发版。

## 2026-12-13　深海 Android 广告完播复测（第四轮对账）

- 主题：同一台 Android 真机看完一支激励视频后，回读 DN 日志确认完播是否入库。
- 涉及文件：无工程改动；DN 后台 `/web/monitor/logs`。
- 要点：11:03:14 入库 **1 条** AD_VIDEO_FINISH，ad_reason=`reward-box`（宝箱位）；同一台 vivo V2366HA / Android 16 / 微信 8.0.80，`release`、`app_version=1.0.8`、SDK 1.5.11，openid `o1t9s3VrgyYGsCqctKbGTAPj5u9I` 回填，数据源 1227518365 正确；**无 51000 / SecretKey Error / requestError**，`retry=false`、`retry_count=0`、`is_sdk_auto_track=false`（手动 track）。本轮 3 条：2 启动（重复，见上条待办）+ 1 完播。
- 结论：Android 真机**启动 + 广告完播双链路打通**，完播一次成功、无重试、无报错。
- 仍待办：①启动重复上报（auto_track + 手动 onAppStart）待 CC 按拍板方案修复；②归因闭环待真实广告点击；③REGISTER/RE_ACTIVE 本轮无新增属正常（该 openid 非新用户、未到 30 天回流窗口）。
- 验证状态：后台日志回读 + 原始 JSON 字段逐项核对；未改代码、未发版。

## 2026-12-13　关闭 DN SDK 自动采集，消除 START_APP 重复上报（#225，CC 执行 + 重出包）

- 主题：按方向 2（保留手动 `onAppStart()`，初始化关闭 SDK 自动采集）修复冷启动重复上报，交 CC 改代码并 batchmode 重出微信包。
- 涉及文件：`SleepBug_unity/Assets/WX-WASM-SDK-V2/Editor/template/minigame/dn-sdk-minigame/dn-sdk.js`（`doInit` 的 `new SDK({...})` 增加 `auto_track: false`）；产物 `Builds/SleepBug_WX/minigame/dn-sdk-minigame/dn-sdk.js`；`SleepBug_unity/Docs/工程工作记录.md` 已由 CC 追加条目。
- 要点：①SDK 构造参数显式 `auto_track:false` 关闭自动生命周期采集；手动 `onAppStart()` / `onRegister()` / `trackAdComplete` 全部保留；未改 SDK 包 `index.js`、C# 埋点/广告代码、广告位 ID 与完播口径。②CC 确认 SDK 侧按 `hasOwnProperty('auto_track')` 读取、`useAutoTrack` 真值判断，`false` 能真正关闭自动采集。③`node --check` 语法通过；Unity 2022.3.62f3 batchmode `SleepBugBuild.BuildWeChatMinigame` 退出码 0、`Result: Success`、`DoExport=SUCCEED`，日志 0 条 `error CS` / `Exception` / 导出失败；产物与模板 diff IDENTICAL，主包 0.93MB、合计 18.79MB 合格。④CC 会话 `cd0333a0-7375-4915-8e11-1a22825adf15`，模型 deepseek-flash。
- 验证状态：CC 侧编译/出包通过、体积合格；**真机 START_APP 是否只剩单条上报待用户白名单复测**；未 git 提交/推送，未做 Play 截图与 UI 验收。复测通过后再由用户在公众平台提交审核/灰度/全量。

## 2026-12-13　深海 1.0.9 灰度白名单真机对账（第五轮，#225 修复验证）

- 主题：`1.0.9`（关闭 auto_track 修复启动重复）审核通过并提交灰度、两白名单账号测试，回读 DN 日志核对上报接收、版本号、去重与报错，评估是否可全量。
- 涉及文件：无工程改动；DN 后台 `/web/monitor/logs`（账户 `98592743` / 数据源 `1227518365`）。窗口 00:00:00–13:15:02，共 **33 条**。
- iPhone 1.0.9（openid `o1t9s3SFabT5IrdOwQ6kHJwky6kg`，device `1bac1756d38d4eeda022766feabf0f40`，session `6a327bdd2a0a486f97eef005194dd40c`，iPhone 15 pro max / iOS 27.2.1 / 微信 8.0.81 / WiFi）：
  - 13:03:15 START_APP（trace `0905af74f404459562069d74cf93fc7b_0`），`app_version=1.0.9`、`is_sdk_auto_track=false`，**只报 1 条、无重复**，`retry=false` / `retry_count=0`，无报错。#225 关闭自动采集在 iOS 真机生效。
  - 13:04:36 完播 `morph-trial`（试用皮肤，`f9766094…_0`）；13:07:30 / 13:07:44 / 13:09:03 三条完播 `reward-box`（`a1a1d927…_0` / `5ed5ea0f…_0` / `6bf62918…_0`），后两条已展开核对为 iPhone、1.0.9、同会话、`retry=false`/`0`、无报错。试用皮肤 + 宝箱两个广告位在 1.0.9 真机闭环。
- Android vivo（openid `o1t9s3VrgyYGsCqctKbGTAPj5u9I`，device `904f2697538946cfaf3830f1336b3ecb`，V2366HA / Android 16 / 微信 8.0.80）：13:03:01 两条 START_APP（手动 `aea41daf…_0` false + 自动 `54ce9726…_0` true），`app_version=1.0.8`；13:04:15、13:05:40 两条 reward-box 完播，均 1.0.8，属旧缓存 1.0.8 残留。
- **Android 1.0.9 复测（13:14:37 起，缓存已更新）**：START_APP trace `390def8b7dc510983594109d9700c304_0`，openid/device_id 与上同机，`app_version=1.0.9`、`release`、`is_sdk_auto_track=false`、`is_special_method=true`（手动 onAppStart），新会话 `0c47a6ffc5d94d3594980ed51eb5dd44`，**只报 1 条、自动采集那条已消失**，`retry=false` / `retry_count=0`，无报错。同会话两条完播：13:15:54 `e951961ee74123a90f0500cbc1987b66_0`、13:18:01 `786ca7c488064b452db6b2b08c7b6478_0`，均 `ad_reason=reward-box`、`app_version=1.0.9`、同会话、`retry=false`/`0`、无报错。#225 关闭自动采集在 **Android 真机同样生效**；Android 1.0.9 启动 + 完播双链路闭环。
- 全表健康度：`retry` 全 false、`retry_count=0`；未见 SDK 报错、写库失败、凭证/网络异常。归因状态多为「归因中」或「不归因」，白名单自测非广告进入属正常。
- **双端 1.0.9 闭环结论**：iPhone 启动单条 + morph-trial / 多条 reward-box 完播；Android 启动单条 + 两条 reward-box 完播；上报接收、版本号、去重、重试/报错全部核对通过。尚未在本轮真机闭环的边界项：新用户注册、老用户 30 天回流（RE_ACTIVE 仍 0 条）、广告跳过/兜底发奖、云函数失败兜底、Android 隐私弹窗同意/拒绝两条路径（相关代码 1.0.9 未改动，留待自然流量观察）。
- 验证状态：后台日志回读 + 原始 JSON 字段逐项核对；未改代码、未发版。全量动作由用户在公众平台版本管理确认。

## 2026-12-13　DN 微信小游戏 SDK 接入通用流程文档沉淀

- 主题：把深海实战打通的 DN SDK 接入整套流程，剥离项目凭证与进度状态，整理成后续项目可直接套用的通用文档。
- 涉及文件：主项目 `Docs/DN微信小游戏SDK接入通用流程.md`（新建）；原 `Docs/DN接入标准流程清单_SOP.md`（含深海/摆摊王状态对照台账）保留不动。
- 要点：①六大阶段通用步骤——后台准备、openid 身份能力（云开发）、工程接入 SDK、出包联调验收、提审与灰度、投放端转化绑定；②固化实战踩坑：启动事件去重（构造 `auto_track:false` + 保留手动 `onAppStart()`，避免 SDK 自动采集与手动上报翻倍）、先同意后采集隐私门禁、完播仅 `isEnded===true`、金额来源不明不报不伪造、上线前关 `DebugEnabled`；③两条授权线（AppID ID Mapping / 账号对账）不阻塞上报；SDK 直报路线不填监测链接；④附上线前验收打勾清单、报错码排查表、官方文档入口；⑤待复核口径单列，不臆断。
- 验证状态：通用文档与现有 SOP 阶段编号、口径对齐；无代码改动，不涉及编译/真机验收。

## 2026-12-13　DN 质量看板「SDK 接入异常」告警处置：7 项关卡/引导行为申报无此机制豁免

- 主题：投放平台概览页弹出「APP 接入 SDK 存在异常」（应用 `wx4e527625e15719d1`，整改截止 2026-12-19，剩余 2 次复审机会）。按 DN 质量看板（工具箱→质量看板→小游戏→IAA 小游戏）核对为前置校验不通过，7 项异常全部是关卡/新手引导类行为。
- 涉及文件：无工程/代码改动；DN 后台 `https://datanexus.qq.com/web/tool/quality-panel`（账户 `98592743` / 数据源 `1227518365`）。
- 豁免依据（用户确认事实）：深海无关卡概念；潮涌井是后期解锁任务、无一局概念；无新手教程。故 7 项均属「游戏确实没有该机制」，逐条点「申报无此机制」、勾选「确认小游戏没有该校验项」、确定提交，无需填理由、无二次确认，提交即生效。
- 7 项申报结果（均标记「已豁免 2026-12-13 申报」）：①新手引导开始 TUTORIAL_START；②通过关卡 LEVEL_PASS；③通过关卡-关卡ID参数；④进入关卡 LEVEL_ENTER；⑤关卡失败 LEVEL_LOSE；⑥进入关卡-关卡ID参数；⑦通过关卡-广告次数参数。
- 回读结论：7 行全部转为已豁免，**前置校验结果由「不通过」变为「通过」**；归因开关已开启、SDK 1.5.11 最新、AppID 申请已完成。看板顶部仍显示「第1次巡检不通过，整改期剩余 6 天｜剩余 2 次复审机会」，系历史巡检快照口径，待下次复审刷新，不据此改代码。
- 待观察：①看板「自动采集状态：已开启」与工程 `auto_track:false` 显示不一致，1.0.9 真机日志已确认 `is_sdk_auto_track=false`、关闭生效，判断该栏更可能是模板默认展示口径，下次复测再核；②「有深无浅」配对表（TUTORIAL_START→TUTORIAL_FINISH、LEVEL_ENTER→LEVEL_EXIT/LOSE/PASS）操作列为「—」，无申报入口，随豁免后下一轮巡检再看是否自动消除。
- 验证状态：7 项申报逐条回读确认已豁免、前置校验通过；无代码改动、未发版。

## 2026-12-16　[运营复盘] 深海助眠近两日后台数据核查与问题分级

- 主题：登录微信公众平台后台，读取深海助眠（`wx4e527625e15719d1` / DN 数据源 `1227518365`）近 7 天流量、留存、广告变现数据，从运营角度梳理现状与问题；复盘落盘 `Docs/运营复盘_深海助眠_20261216.md`。
- 要点：
  - [流量] 12-15 活跃 468 / 访问 813 / 注册 451（注册率 96.4%）/ 累计注册 4,297 / 人均访问 1.74 次 / 人均停留 387 秒。12-09 一波外部导入 2,707 活跃、停留仅 37 秒、次留 0.41%，低质量；11~14 日回落到 88~158 存量盘，停留 248~309 秒；12-15 回升至 468。
  - [留存] 可解读次留 5.7%~11.4%（中位约 9%）、3 留 3%~5.7%、7 留接近 0；最近几日 3 留/7 留窗口未成熟，显示 0 不等于真实流失。
  - [变现] 近 7 天（12-09~15）汇总：拉取 814、曝光 357、曝光率 43.86%、点击 70、点击率 19.61%、eCPM 16.13、收入 5.76 元（累计 5.76）。12-15 单日：拉取 501、曝光 233、曝光率 46.51%、点击 45、点击率 19.31%、eCPM 3.18、收入 0.74，人均曝光 0.50、ARPU 0.0016。虚拟支付 / 付费用户 / 付费留存暂无数据。
  - [指标卡] 用户价值看板（12-15 单日）：广告渗透率 19.66%（日环比 +49.07%）、eCPM 3.17（-45.66%）、人均曝光 0.50（-25.73%）、ARPU 0.0016（-59.64%）；大盘日环比 / 周同比均在文档内对照。
  - [归因闭环] DN 启动/注册/完播在上报，但归因全「归因中」、无监测链接组、转化规则未配，渠道级 ROI 不可见。
  - [素材] 后台提示缺「推广视频-实机画面」；用户主动反馈 0 条。
  - [广告位] 后台实际开启 4 个激励位（飘浮宝箱 b23ac6ba / 结算双倍 d70df4a0 / 试用皮肤 2963692b / 体力恢复 a5b584e2），均「已开启」；组件审核 2026-12-13 13:09:07，激励托管未启用。分位 7 天效率（曝光/点击/收入与汇总闭合）：飘浮宝箱 曝光 203 / 点击 34 / 点击率 16.75% / eCPM 11.08 / 收入 2.25；试用皮肤 125 / 32 / 25.60% / 26.16 / 3.27（eCPM 受 12-10 单笔 2.19 元拉高，剔除后约 8.78）；双倍奖励 29 / 4 / 13.79% / 6.55 / 0.19；**体力恢复 0 曝光 0 收入**（位已开启但近 7 天无广告请求）。
  - [渠道分布] 用户数据页交叉表（来源×性别×价值层，口径存疑）：APP 跳转 1.27/0.18/0.09、搜索 0.74/0.20/0.00、公众号 0.43/0.21/0.01、小程序 0.42/0.00/0.00、分享 0.00/0.01/0.01、微信广告 0.00/0.02/0.00，主动进入/二维码为 0；性别可读 男 2.18、女 0.00、未知 0.00。分项加总与汇总未闭合，精确渠道占比待人工核对。
  - [诊断对标] 收入诊断调优（口径 11-14~12-15 新用户）：首分钟流失 74%（标杆 66%）、新用户次留 1.4%（标杆 1.5%）、泛用户首日时长 1.7 分钟（标杆 5.1 分钟）、3 分钟以上占比 43%（标杆 20%）；日均新进 520 人、日均腾讯广告消耗 6 元、7 日内购 0.0 元、付费 0。流失集中前 60 秒，留存用户核心体验不差。
  - [合规] 违规记录表 0 条（暂无数据）；主体信用分 PC 已升级「经营评级」，PC 端无分数，需手机端小游戏数据助手→帮助→经营评级查看。
- 问题分级：P0 打通 DN 归因/转化回传闭环；P1 拆新手前 60 秒漏斗提留存；P1 核查各广告位加载/填充/曝光规模（曝光率仅 46.51%）；P2 补齐分发素材；P2 低质量渠道控量。
- 剩余待人工复核：12-16 当日实时活跃；渠道交叉表精确占比；各广告位分位填充率；手机端经营评级等级。画像维度中年龄/地域/手机系统复选框后台为禁用态（disabled）不可用，城市等级/品类兴趣未出数；性别仅读到男 2.18、女 0.00、未知 0.00（口径存疑）。分广告位曝光/点击/收入本轮已读到并与汇总闭合。
- 验证状态：数据来自公众平台后台统计页实测表格，ARPU/eCPM/注册率由明细现算；无代码改动、未发版。DN 侧日志与历史台账口径已对照。

## 2026-12-17　[归因拆解] 广告拉取-曝光损耗归因归档 + CC 只读排查广告链路

- 主题：针对"拉取量高、曝光砍半（曝光率 43.86%）"做两段损耗归因（平台填充 vs 游戏侧触发/预热），补进复盘文档；并交 CC 只读排查广告链路，输出原因清单与涉及文件。
- 涉及文件：`Docs/运营复盘_深海助眠_20261216.md`（新增五-补3 归因拆解、五-补4 CC 排查结论）；无工程源码改动。
- 要点：
  - [口径] 拉取=请求/创建广告次数；曝光=真正展示成功次数。损耗分两段：平台无广告可填（OnError/noAd，供给侧）；广告拉到但玩家没走到展示，或 Show 时素材未就绪失败（游戏侧）。
  - [数据指向] 曝光率 33.15%~57.14% 波动、未单边下滑，非平台库存逐日恶化；体力恢复位 7 天 0 曝光属明确游戏侧漏斗问题。
  - [CC 排查结论] ①体力恢复 0 曝光主因：需 200 水滴解锁潮涌井 + 体力满时禁用 + 13 号小字/240×44 小热区，入口漏斗极窄；②广告当场 Create+Show、无预热/Load，未就绪 Show 失败，失败销毁重建循环放大拉取；③`_busy` 无超时看门狗，回调丢失会整会话卡死；④埋点仅覆盖完播，请求/就绪/失败/展示/中途关闭全缺。
  - [证据] 链路 `Core/SleepBugAd.cs`、`View/TideCurtainPanel.cs`、`Core/NewbieGuide.cs`、`View/DepthHUD.cs`、`Core/SleepBugSave.cs`、`Core/SleepBugTrack.cs`；详见复盘文档五-补4 文件:行号。
  - [待拍板] 修复方向：广告预热/就绪状态、未就绪重试、busy 超时看门狗 + 请求 token、补齐漏斗埋点、体力恢复入口可达性与热区强化。代码改动待用户确认后再交 CC。
- 验证状态：CC 以 plan 只读模式扫描，未改任何 .cs、未编译/打包/提交；排查证据已回读核对。微信后台登录态本轮失效，分位拉取量待重新登录后补。

## 2026-12-17　[功能文案] 排行榜与签到文案设计稿

- 主题：结合深海助眠题材与现有水滴/生物体系，产出好友榜排行榜 + 7 天签到两套功能的界面文案，落盘 `Docs/功能文案_排行榜与签到.md`。
- 涉及文件：`Docs/功能文案_排行榜与签到.md`（新建）；无工程源码改动。
- 要点：
  - [排行榜] 主指标最深上浮深度（米），副指标累计水滴/图鉴；一期只做好友榜（开放数据域），世界榜后期。含入口、标题、周期/指标 Tab、名次/自己行/空状态/超越/登顶文案。
  - [签到] 7 档格子 + 今日可领/已领/未到/断签/补签/领完/成功提示文案；补签仅激励视频、不做分享补签；奖励沿用现有试用卡机制。
  - [待拍板] D3 螃蟹、D7 皇冠水母送本体/试用卡/碎片未定；断签重置或补签、周期、水滴数额、跨天时间口径未定；文档内以占位标注，不虚构数值。
- 验证状态：文案语气对照现有区名/奇观描述/提示语风格；奖励档位与规则待用户确认后再整理 CC 任务，未改代码、未编译打包。

## 2026-12-17　[3D建模] Mofang 魔方角色模型与骨骼搭建

- 主题：新增物体型角色"魔方"（3×3×3 九宫格），完成模型、骨骼、蒙皮与单材质调色板，为后续 5 段动画做准备。
- 涉及文件：`3D文件/Mofang/Mofang.mb`（新建）、`3D文件/Mofang/T_MofangPalette.png`（新建）、`Mofang_preview_01.png` / `_02.png` / `_flat.png`（预览图）；无 Unity 工程改动。
- 要点：
  - [规格] 26 块（去掉中心块），单块 38cm、中心间距 40cm（缝 2cm）、倒角 1.5cm×2 段；整体 118×118×118cm，底层块底面贴 y=0，与 Cannonball（117×151×117）同量级。
  - [骨骼] `Mofang_jnt_root` + 26 个块 joint 扁平挂载（`Mofang_jnt_b{ix}{iy}{iz}`，位置在块心、世界轴向对齐）。层转动在动画阶段对当前层 9 个 joint 烘焙 TRS 关键帧实现——真实魔方角块同属 3 个层，静态父子层级无法表达。
  - [材质] 单 lambert + 512×512 调色板（8×8 格），逐面 UV 落格，1 材质 1 drawcall。6 色：+X 珊瑚橙、-X 海水青、+Y 暖金、-Y 深蓝、+Z 珍珠白、-Z 紫罗兰；边框/倒角带/内表面统一深蓝(18,24,43)。
  - [蒙皮] 1 个 skinCluster、27 influences，每个块硬绑定自己的 joint，每骨带动 48 顶点（1248/26）。
  - [踩坑] ①polyPlanarProjection 默认投影轴固定，使法线沿 X/Y 的面 UV 退化塌成线，必须按面朝向指定 mapDirection；②块内各面共享 UV 点会互相覆盖，必须先 polyMapCut 切开颜色面与倒角的边界；③MFnMesh 无 setPolygonUV，setUVs 在 mayapy 下报 kInvalidParameter，最终走 UV 组件逐条 polyEditUV。
  - [待确认] 命名 `Mofang` 按项目拼音惯例（Zhangyu/Pangxie/Xia）自拟；尺寸、块间距、倒角、6 色色值均为拟定，未审美验收。
  - [下一步] 5 段动画（Idle / Idle2 / Idle3 / Charge / Up）+ FBX 导出 + Unity 侧 anim/controller/prefab。注意 Up 的上冲位移由 `View/JellyViewController.RiseMeters=2m` 代码驱动根节点，动画只负责打乱复位与姿态。
- 验证状态：结构自检通过（26 块 / 27 骨 / 1248 顶点 / 988 面 / 2392 三角 / 1 材质 / 1 skinCluster；6 个颜色面各 9 片、边框 934 片；抽测 b000/b222/b012/b100 旋转 90° 各带动 48 顶点；UV 落格统计 0,0=934、1..6,0 各 9）；Arnold 双角度预览渲染确认六色与倒角正确。未做动画、未导 FBX、未进 Unity。

## 2026-12-17　[3D动画] Mofang 魔方五段动画烘焙

- 主题：为魔方角色补齐 5 段动画（Idle / Idle2 / Idle3 / Charge / Up），30fps 逐帧烘焙到 26 根块骨，供 Maya 内验收。
- 涉及文件：`3D文件/Mofang/Mofang_Idle.mb`、`_Idle2.mb`、`_Idle3.mb`、`_Charge.mb`、`_Up.mb`（5 段独立）、`Mofang_Preview.mb`（连排预览 0–304 帧）、`Mofang_anim_*.png`（6 张关键帧验收图）；无 Unity 工程改动。
- 要点：
  - [段落] Idle 90f/3s 呼吸 1.2cm + 整圈自转；Idle2 60f 右层转 94° 过冲再回弹到 90° 后复位；Idle3 60f 整体自转 360°；Charge 30f 依次转 X→Y→Z 三层各 90° 打乱并下压 6cm；Up 60f 逆序 Z→Y→X 还原 + 散开 7cm + 根节点弹 12cm。
  - [帧率] `currentUnit("ntsc")` = 30fps，使 Charge 30 帧正好对齐 `JellyViewController.ChargeDuration=1s`、Up 60 帧对齐 `RiseDuration=2s`。注意与既有角色（film 24fps）不同，Unity 导入按 clip 时长换算，需实机确认。
  - [衔接] Up 首帧用 f0=-200 的预设事件继承 Charge 末态（三层各 +90°），实测间隙 0.0cm，两 clip 在 Unity 里可直接串接。上冲的真实位移仍由 `RiseMeters=2m` 代码驱动根节点，动画内根位移只有 ±12cm 发力观感。
  - [踩坑·矩阵约定] Maya 的 `MMatrix * MPoint` 走行向量约定，平移在第 3 行不参与运算，导致绕中心 C 的旋转退化成绕原点旋转、块飞散 2m。改为纯 Python 3×3 列向量自算，Maya 只用于从转置填回的矩阵反解欧拉。
  - [踩坑·层选择] 层归属必须按【当前空间位置】判定，不能按初始索引。否则先转右层把块送到顶层后，转顶层时按初始索引选块会漏掉这些块、又重复带走原位块，产生 4 块重合。改为逐块维护当前位置，每步用 `abs(pos[axis]-target)<1.0` 选层。
  - [踩坑·反转事件] event 的起止角是【增量】语义。Up 的反转若写成 90→0，转完后 ang=0 被跳过、预设的 +90° 不会被抵消，块停在错位。必须写成 0→-90 才能相消。
- 验证状态：位置集合守恒（打乱后 26 块位置是全集的置换）、无重合中心、旋转全为 90° 整数倍；网格对齐误差 0.0cm；Up 末帧回到原位偏差 0.0cm；Idle 首尾差 0.0cm；Charge→Up 间隙 0.0cm。6 张 Arnold 关键帧渲染确认打乱态六色合法、还原态六面同色、无穿插。未导 FBX、未进 Unity，动画节奏与幅度待用户审美验收。

## 2026-12-17　[Unity接入] Mofang 魔方动画接入

- 主题：把魔方 5 段动画导进 Unity，落地为可播放的 AnimationClip + AnimatorController + Prefab，供引擎内验收动画连贯性。
- 涉及文件：
  - 新建 `Assets/Art/Characters/Mofang/Mofang_{Idle,Idle2,Idle3,Charge,Up}.fbx`（Maya 导出，含 mesh + 27 骨 + 该段动画）
  - 新建 `Assets/Resources/Characters/Mofang/` 下：5 个 .anim、`Mofang.controller`、`Mofang.prefab`、`M_Mofang.mat`、`Mofang_Palette.png`
  - 新建 `Assets/Scripts/Editor/MofangTool.cs`（构建工具 + 菜单 Tools/SleepBug/Build Mofang）、`MofangFbxPostprocessor.cs`（FBX/贴图导入设置 + 导入完成触发）
- 要点：
  - [导入] 5 个 FBX 均为 Generic rig，Idle 建 Avatar，其余 CopyFromOther；T-pose 无动画、骨骼扁平 26 块 + root。
  - [控制器] 参数 `Holding`(bool) / `Go`(trigger)，五态 Idle/Idle2/Idle3/Charge/Up，与 `JellyViewController.HoldParam/GoParam` 一致；9 条 transition。Idle 设 LoopTime，其余不循环。
  - [踩坑·空 clip] 显式设置 ModelImporter.clipAnimations 时 firstFrame/lastFrame 不会自动推断，默认 0 会生成 0 帧空 clip（表现为 Unity 里每段都是 1.00s、0 曲线）。必须按 30fps 写入 lastFrame 90/60/60/30/60。
  - [踩坑·时序] 构建若挂在 InitializeOnLoadMethod 上，会抢在 FBX 重新导入完成前跑，读到旧设置下的空 clip。改为 OnPostprocessAllAssets 检测 Mofang fbx 导入完成后再 delayCall 触发，并用重入锁防死循环；幂等判据改为「5 个 anim 存在且 Idle 曲线数 > 0」而非「controller 存在」。
  - [踩坑·API] `ModelImporter.defaultClipsAnimations` 不存在（编辑器报 CS1061），正确成员是 `clipAnimations`。
  - [踩坑·材质] 初版照抄水母的 SleepBug/JellyGel（_Alpha=0.42 半透明 + Fresnel 发光），实心魔方会被渲染成半透明灰。改用 Universal Render Pipeline/Lit，不透明（_Surface=0/_Blend=0/_ZWrite=1/_SrcBlend=1/_DstBlend=0），_BaseMap 指向调色板，_Smoothness=0.15。
  - [踩坑·贴图] 调色板是硬边 8x8 色格，默认双线性过滤会让色块边缘渗色、UV 对位看似偏移。改为 filterMode=Point、wrapMode=Clamp、mipmap 关、maxSize 512。
- 验证状态：编译通过（Assembly-CSharp-Editor.dll 时间戳晚于最新脚本）；5 个 anim 实测 2.6–7.5MB、曲线数 324 条、时长 3.00/2.00/2.00/1.00/2.00s，Idle loop=1 其余 loop=0；mesh bounds 1.18m；prefab 含 26 块骨 + Animator + 正确材质引用；材质 shader 为 URP/Lit 无凝胶残留；贴图 meta filterMode=0/enableMipMap=0。动画连贯性（尤其 Charge→Up 衔接、Up→Idle 回位）待用户在引擎内实机验收。

## 2026-12-17　[形态接入] 深海魔方 Mofang 挂进 MorphShop（CC）

- 主题：新角色「深海魔方」作为签到第 3 天永久赠送形态接入形态表，不卖水滴、凝胶材质、无奇观前置。
- 涉及文件：`Assets/Scripts/Core/MorphShop.cs`、`Assets/Scripts/View/MorphShopPanel.cs`；CC 另记 `Docs/工程工作记录.md`。
- 要点：
  - [字段] Form 新增 `IsGift` 标记；Mofang 条目 Id=`Mofang` / Name=深海魔方 / Prefab=`Characters/Mofang/Mofang` / Controller 同路径 / UpClip=`Mofang_Up` / ChargeClip=`Mofang_Charge` / ScaleMul=1f / UseGel=true / RequiresWonder=""。
  - [购买隔离] `TryBuy` 对 IsGift 拒绝并返回「签到获取」；`TrialPool` 跳过 Gift；商城卡片未拥有时隐藏购买按钮、标注「签到第 3 天获取」，已拥有可正常装备切换。
  - [文案] Desc=「一九八〇年，男孩在轮船甲板上失手滑落了魔方。它沉进幽暗深海，六面色块被洋流泡得半透明，转起来还带着甲板上的一点光。」史实注记：魔方 1974 年由鲁比克发明，1980 年全球发行。
- 验证状态：CC 按 Roslyn 全量 74 个源文件编译 0 error（1 条既有 CS1701 警告）；静态核对 Forms=6、Find 命中、TryBuy 拒绝；素材/controller/clip 引用齐全无缺失。遗留待办：①图鉴线稿图与 CodexHolo 材质未覆盖 Mofang，卡片图标回落默认图；②UseGel 仅为形态标记，M_Mofang.mat 当前仍是 URP/Lit 不透明，要真正出凝胶观感需另切凝胶材质；③实机缩放/动画/签到文案排版待用户编辑器验收；未 git 提交、未打包。

## 2026-12-17　[引擎] 注入 SLEEPBUG_DEV 打开调试面板

- 主题：在已打开的 SleepBug 编辑器实例（PID 34024，WebGL 目标）通过菜单 `SleepBug/调试/注入 SLEEPBUG_DEV` 注入调试宏，进 Play 后调试面板（SleepBugDebugHud）挂载可见，供实机查看深海魔方效果。
- 涉及文件：`ProjectSettings/ProjectSettings.asset`（WebGL scriptingDefineSymbols=SLEEPBUG_DEV）；无源码改动。
- 要点：
  - 调试面板仅在 `#if SLEEPBUG_DEV` 下由 `DeepSeaBootstrap` AddComponent 挂载；宏只对 WebGL 组生效，当前工程 activeBuildTarget 已是 WebGL。
  - Editor.log 确认「[SleepBug] 已加入脚本宏 SLEEPBUG_DEV（WebGL），已落盘」，脚本编译完成、两次程序集重载，无 error CS。
- 验证状态：用户在编辑器 Play 内已看到调试面板；实机缩放/动画/形态切换由用户验收。遗留：正式出包前必须执行 `SleepBug/调试/移除 SLEEPBUG_DEV` 清掉宏，避免调试面板与手动刷出按钮进正式包。

## 2026-12-17　[引擎] 调试面板角色解锁按钮上移 + 滚动裁切修复（CC）

- 主题：调试面板「解锁全部角色」原被 79 条奇观序号表压在面板最底部、首屏看不到；CC 将其上移到面板顶部，并修复滚动内容整体右移被裁的 bug。
- 涉及文件：`Assets/Scripts/View/SleepBugDebugHud.cs`；CC 另记 `Docs/工程工作记录.md`。
- 要点：
  - [按钮上移] 「解锁全部角色」从底部挪到「已上浮」滑块正下方、快捷 ± 按钮之前（约 109–114 行，anchoredPosition=(10,-128)，320×36）；点击仍调 `DebugUnlockAllForms` → `MorphShop.DebugUnlockAll()`，解锁全部上架形态（含 Mofang），解锁逻辑未改；底部原按钮占位已删。
  - [滚动 bug] 旧逻辑把 Panel 子控件迁入 Content 时用 `SetParent(...,false)` 只留 localPosition、未还原 anchoredPosition，而 Panel pivot 左上、Content pivot 顶部居中，导致控件整体右移 170px、右侧被 RectMask2D 裁掉。现搬迁循环逐个记录并还原 anchoredPosition。
  - [复核] ScrollRect content/viewport 引用正确；Content 锚点 (0,1)-(1,1)、顶部 pivot、sizeDelta.y=|y|+10；Panel 高度 min(contentH+10, canvasH-60)，顶部留 52px、底部留 8px 不裁切；底部潮涌井/体力、存档引导、表情池均可滚动到达。
- 验证状态：`dotnet build Assembly-CSharp.csproj` 0 error（仅既有 TideWellPreview CS0649、WX 包 CS0414 警告）；未进 Play 截图，实机按钮位置与滚动由用户验收；未 git 提交、未打包。

## 2026-12-17　[美术] 深海魔方材质切 CharacterGlow 保色 Lit（CC）

- 主题：实机魔方六色被压暗压灰，核对后定位为材质 shader 问题；交 CC 把 `M_Mofang.mat` 从标准 URP/Lit 换成项目自制 `SleepBug/CharacterGlow`，对齐章鱼/螃蟹等 Lit 角色，中性不染色。
- 涉及文件：`Assets/Resources/Characters/Mofang/M_Mofang.mat`；CC 另记 `SleepBug_unity/Docs/工程工作记录.md`。
- 要点：
  - [贴图核对] Unity `Mofang_Palette.png` 与 Maya 源 `T_MofangPalette.png` 逐色 RGB 一致，贴图未偏色：+X 橙 `FF7A45`、-X 青 `2FD6D6`、+Y 金 `FFC94A`、-Y 蓝 `3C6BFF`、+Z 白 `F2F6FF`、-Z 紫 `B06BFF`、边框/内面深蓝 `12182B`。
  - [根因] 原材质为标准 URP/Lit，无自发光、无菲涅尔边缘光，深海暗环境光直接把 albedo 压暗压灰；其他 Lit 角色用 CharacterGlow 带提光保色。
  - [改造] shader 切 `SleepBug/CharacterGlow`（guid `b4e8a1c07d3f5e9a2c6d8f0b1e3a5c7d`），`_BaseMap`（guid `7f6e6834…`）与 `_BaseColor` 白保留；自发光/菲涅尔用中性白不染色：`_EmissionColor=(1,1,1,1)`、`_EmissionIntensity=0.12`、`_FresnelColor=(1,1,1,1)`、`_FresnelIntensity=0.25`、`_FresnelPower=5`、`_BloomCarry=0.6`；保持 Opaque/ZWrite On；清掉 URP/Lit 残留死参数。
  - [UV 核对] 六面落格全部正确：+X→列1 橙、-X→列2 青、+Y→列3 金、-Y→列4 蓝、+Z→列5 白、-Z→列6 紫，均在底行；边框/倒角/内面落列0 深蓝；无串色、落底色格或越界。
  - [观察项·未改] 调色板每格实色块 46×46px，色块 quad UV 四边各内缩 0.01，比实色块每边宽出约 4px，外围会采到约 7% 宽度的深蓝暗边（仍在本格内、未跨格）；观感需实机确认。
- 验证状态：CC 仅改材质 YAML 与文档，未改 C#/shader 源码，未执行 Unity 编译；实机六色观感与暗边由用户在引擎内验收；未 git 提交、未打包。

## 2026-12-17　[调研] 排行榜启用 + 每日签到现状摸底（小奥/小X 只读）

- 主题：两个需求只读调研：①把之前做过的排行榜重新打开；②新做每日签到。分别派小奥（OpenCode plan）摸底排行榜、小X（Codex read-only）调研签到方案，均不改文件。
- 涉及文件：调研依据 `Docs/功能文案_排行榜与签到.md`；未改工程源码。
- 要点（排行榜）：
  - [现状] 旧版（2026-09-16，git 64c1e96）做过「海洋清理总量榜」（lifetime 水滴 cleanupTotal，非余额），含 CleanupRankBridge/Panel/ContentView、WX-OpenData/open-data(cleanup_total)、榜单 Prefab 与 S_Rank 横幅；当前工程已无任何 Rank 脚本与 WX-OpenData 目录（已删），构建 `UseFriendRelation=false` 关闭关系链。
  - [未闭环] 微信后台开放数据域人工勾选未做；防作弊加密/混淆/日增上限未落地。
  - [方案] 分支 A：从 git 64c1e96 恢复旧版永久好友榜（代码/资源/接入点/构建/联调），上线最快。分支 B：按新文案做深海榜（最深上浮深度+周榜/多指标 Tab），工作量大，建议先单指标永久榜、二期加周榜副指标。
  - [待拍板] 指标口径（旧 cleanup_total vs 新深度+周榜）、入口（深度右侧旧位 vs 底栏新海榜）、面板 UI 沿用旧版 vs 新设计、是否仅好友榜+保留分享邀请。
- 要点（签到）：
  - [可复用] 水滴存取 AddDrops/TrySpend、生物 owned/unlocked 与试用卡、SleepBugAd 按位缓存+主线程回调、存档 v10 JSON+PlayerPrefs 镜像兜底、4 个激励位。
  - [需新增] 签到状态存档（连续天数/今日已领/最近签到日/断签/周期，存档升 v11+迁移+校验和+镜像）、7 档奖励配置表、签到 Panel 七格视图、领取/补签领域服务、Mofang 幂等授予（owned+unlocked 同步+启动补偿）、D7 皇冠口径分支、补签广告位、通用 DN 签到事件桥。
  - [风险] 改本地日期刷签到（需服务端时间/账本，离线降级）；补签广告未知 reason 走成功 stub 致免费发奖；水滴/Mofang 跨存储重复或丢失；签到水滴抬高 cleanupTotal 影响榜与门槛；D7 送本体绕长线收集；试用槽全局唯一互相覆盖；弹窗可关闭、音视频不自动播放、不做分享补签。
  - [待拍板] 断签重置/补签、补签上限与范围、7 天循环/阶梯、跨天口径、各档水滴数额、D7 本体/试用/碎片、皇冠购买入口与老玩家处理、水滴是否计入生涯、D3 是否自动装备、入口与红点/弹窗策略、补签广告位、埋点枚举。
- 验证状态：两路均只读 plan/read-only，退出码 0；未改文件、未编译打包。方案与待拍板项待用户决策后再交 Cici 实现。

## 2026-12-17　[功能文案] 签到规则首轮拍板回填（未写代码）

- 主题：签到需求首轮规则由用户拍板，回填 `Docs/功能文案_排行榜与签到.md`；排行榜路线口径仍待拍板。
- 已定：①7 天循环，首周送 2 个皮肤，次周起每轮 1 个皮肤；②按北京时间跨天结算；③断签可补签，补签仅激励视频、不做分享补签；④D3 深海魔方永久赠送、领取后不自动装备，给引导提示让玩家自行装备；⑤D7 不送皇冠水母，后续新设计皮肤再加。
- 水滴档位（已定）：D1×100、D2×150、D4×200、D5×250、D6×300。
- 补签（已定）：每轮可补，看一条激励视频补一次，每轮上限补 2 次；仅激励视频、不做分享补签；补签广告位**新建独立位**（不复用现有 4 位），新增 reason `signin-makeup`，正式环境未知 reason 失败关闭。
- 档位定稿：D3 深海魔方（首周专属）、D7 皮肤（先空位占位，新款后续补；后续每轮 D7 一款）；D1/D2/D4/D5/D6 水滴。
- 签到水滴**计入生涯累计 cleanupTotal**（同口径进清理榜/解锁门槛）；奖励动机主要是皮肤。
- 排行榜（已定方向）：多指标 × 多周期——深度榜/水滴榜/清理榜，日/周/月三档切换；一期好友榜，世界榜后期。
- 剩余待定：D7 新款皮肤命名与到位时间。
- 验证状态：仅文档规则回填，未改工程代码、未编译打包；待规则补齐后整理 CC 任务书。

## 2026-12-17 方块安康鱼（Angler）造型迭代

- 涉及文件：`3D文件\Angler\Angler.mb`（仍为旧版 v3：12 单位块、309 块、313 骨，未同步新版）、`3D文件\Angler\预览\b_iso.png` / `b_side.png` / `b_front3q.png` / `b_top.png`
- 要点：改用程序化鱼形轮廓重做造型——6 单位积木、约 670 块、4 列侧扁；珊瑚橙主体 + 米白肚皮 + 青色背/胸/尾鳍 + 金色诱饵竿与大球 + 黑色豆豆眼；色板 6 个纯色 blinn
- 渲染路径：Maya 内置 Arnold 渲染、playblast、M3dView 抓图、窗口截屏全部失败（Arnold 恒出纯黑剪影，playblast 抓错面板），改用自写 Python 等轴测软件渲染器（PIL，平面着色 + 描边）出图验证造型，脚本 `py_render3.py`
- 验证状态：4 视角预览图已出；Maya 场景内几何仍为旧参数，尚未按新版重建；未绑骨、未蒙皮、未导出 FBX、未进 Unity
- 待办：造型确认后按新版参数重建 Maya 模型（块 + 骨骼 + skinCluster）、导出 5 段动画 FBX、接入 Unity

## 2026-12-17 魔方：新增 Unity 对标相机 + 动画重做

- 涉及文件：`3D文件\Mofang\Mofang_Idle.mb`、`_Idle2`、`_Idle3`、`_Charge`、`_Up`（均已改存，备份在 agent workspace `mofang_bak2`）
- 相机：每个场景新增 `cam_Game1`，位置 (0, 69.47, 600)、旋转 (1,0,0)、焦距 23.05mm（对应垂直 FOV 55°），裁剪 5~9000cm，对标 `JellyViewController` 的 camDistance 6m / camFov 55 / camPitch −1
- 待机动画：Idle / Idle2 / Idle3 的 26 根骨全部重 key 三轴摆动，X 轴约 ±13°、Y 轴约 ±18°、Z 轴约 ±10°，每块相位与振幅按索引伪随机错开并叠加二次谐波；Idle2 原先绕 X 轴转到 93° 的整块翻身已替换掉
- 力度动画：`Mofang_jnt_root` 增加非等比缩放曲线——Charge 压扁到 scaleY 0.80 / XZ 1.09 再回弹 1.12；Up 起跳拉长 scaleY 1.24 / XZ 0.90，中段压扁 0.92
- 验证状态：Maya 内数值已回读确认；**Unity 侧 Assets/Resources/Characters/Mofang 的 5 个 .anim 尚未重新导出**，游戏内仍是旧动画

## 2026-12-17 魔方待机动画修正（整体摆动版）

- 原因：上一版把三轴旋转 key 到 26 块骨各自身上，导致方块朝向散乱、魔方不成整体；且三段 Idle 用了不同相位偏移，首帧姿势各不相同，切换时必然跳
- 修正：块骨 rotate 全部归零；整体摆动改到 `Mofang_jnt_root` 单根骨上，绕魔方中心 (0,59,0) 旋转，位移用 `t = P - R·P` 补偿，只依赖 translate+rotate（FBX 安全）
- 幅度与频率：X 轴 5°、Y 轴 15°、Z 轴 6°，三轴分别用 1/2/3 倍频，运动呈复合摆动而非单一歪轴；三段用 1 / 2 / 1.5 个周期区分节奏，幅度 1.0 / 0.85 / 1.15
- 衔接：三段 Idle 首帧与末帧的 translate/rotate 全部精确回到 0，互相切换不跳；原 root 的 translateY 上下浮动曲线（±5）已保留并叠加
- 验证状态：数值回读确认——三段 Idle `root_delta` 为空、块位移 0、块旋转 0
- **遗留**：`Mofang_Charge.mb` 末帧有 19 块仍停在 ±90° 转体状态、13 块位置未归位；`Mofang_Up.mb` 末帧 13 块位置未归位。Charge/Up 切回 Idle 仍会跳，待确认是否按"末帧回零"处理

## 2026-12-17 魔方 Idle2 / Idle3 动作重设

- Idle1：保持上一版整体摆动不动
- Idle2：改为魔方式翻面——绕 X 轴 0° → 90°（第 20~26 帧到位）停留展示，再翻回 0°；全程带 ±5° 的 Z 轴微倾，首尾归零
- Idle3：改为快速自转——绕 Y 轴 0° → 360°（第 14~36 帧完成，约 0.73 秒），过程中叠加 Z 轴 −6~+9° 偏移与 ±4° 的 X 轴微摆；末帧停在 360°
- 说明：Idle3 末帧 Y 为 360°，与 0° 四元数等价，Unity 旋转曲线走四元数插值，切出时不会反向回转
- 验证：数值回读 Idle2 首尾 (0,0,0)/(0,0,0)；Idle3 首 (0,0,0)、末 (0,360,0)

## 2026-12-17 魔方 Idle2 改为单面 9 格旋转

- 依据用户提供的参考图：魔方应按"侧面 9 格绕该面中心旋转"的方式转，而不是整体翻转
- 实现：取 +X 侧面 9 块（索引 b2**），绕该面中心 (40, 59, 0) 沿面法线（X 轴）旋转——每块自身 rotateX 与绕面心的位置旋转同步施加，两者叠加等价于整面绕心旋转
- 曲线：第 6 帧反向预抬 −5°，第 24 帧到 90°，第 42 帧保持，第 60 帧回到 0°；其余 17 块全程静止
- 验证：b200 (40,19,-40) → f24 (40,99,-40) → f60 回原位；b222 同理镜像；非该面 b010 三帧均未移动

## 2026-12-17 魔方 Charge / Up 挤压拉伸重做

- Charge：删除 24 帧回弹，root scaleY 改为 0→30 帧单调递减 1.0→0.68，XZ 同步膨胀到 1.18，整体下沉 translateY 0→−6；末帧是全片最扁姿势。块的转体动画保留
- Up：首帧 scaleY 0.68 与 Charge 末帧完全一致（26 块世界坐标零误差）；0.68→0.72→1.01→1.30→1.34（第 10 帧峰值）→1.12→1.02→0.96（过冲回压）→1.0
- 层滞后（非均匀拉伸）：按块的**实际基准 Y** 分三层（不是骨骼名里的位序号，b020 实测基准 Y 就是 19，属底层），顶层额外 +30、中层额外 −7、底层 0；第 10 帧层间距 L1−L0=45.7 / L2−L1=100.3，形成下密上疏的拖尾
- 验证：Charge 每 3 帧采样 11 点全单调；两段衔接 26 块世界坐标误差 0；Up 第 40 帧三层间距恢复 40.9/40.9

## 2026-12-17 魔方五段动画重新导出并更新到 Unity 引擎

- 涉及文件：`3D文件/Mofang/Mofang_{Idle,Idle2,Idle3,Charge,Up}.mb` → `Assets/Art/Characters/Mofang/*.fbx` → 重建 `Assets/Resources/Characters/Mofang/*.anim` + `Mofang.controller` + `Mofang.prefab`
- 导出：mayapy headless（mx_run），FBX 2016 二进制、Y-up、bake complex 逐帧、保留 skin；Idle 0–90 / Idle2 0–60 / Idle3 0–60 / Charge 0–30 / Up 0–60
- [踩坑·导出根] 场景里 `Mofang_body`（蒙皮网格）与 `Mofang_char`（骨骼）是**兄弟节点**，首次只选 `Mofang_char` 导致 FBX 只有 27 骨、0 网格，Unity 侧报「Prefab 没有蒙皮骨骼」。改为同时选 `Mofang_body` + `Mofang_char` 后回导验证：1 网格 / 1 skinCluster / 27 influences / 1248 顶点
- [踩坑·材质] `MofangTool.EnsureMaterial` 原本会把非 URP Lit 的旧材质删掉重建，会把 CC 之前切好的 `SleepBug/CharacterGlow` 打回 URP Lit 导致六色变灰。交 CC 改为幂等（材质已存在则保留 shader 与全部参数，仅 _BaseMap 为空时补贴图）
- 构建：由 Codex（小X）经 unityMCP 在运行中的编辑器里刷新资产 + 执行菜单 `Tools/SleepBug/Build Mofang`，未用 GUI 自动化
- 验证：skins=1 / bones=27；Idle 3.00s 85 曲线、Idle2 2.00s 63、Idle3 2.00s 85、Charge 1.00s 192、Up 2.00s 192；材质 shader = `SleepBug/CharacterGlow`（保持未变）；本次构建 0 error；prefab 骨骼引用 27 个，Avatar 与 Controller 引用有效，controller 含 Go/Holding/Idle/Idle2/Idle3/Charge/Up

## 2026-12-17 魔方 Idle2 重做：真实魔方层扭转（上/左/下/右 + 逆序回位）

- 涉及文件：`3D文件/Mofang/Mofang_Idle2.mb`（基于 `mofang_bak2` 原始版重做，不是在上版基础上叠加）、`Assets/Art/Characters/Mofang/Mofang_Idle2.fbx`、`Assets/Resources/Characters/Mofang/Mofang_Idle2.anim`
- 需求：旧 Idle2 是「+X 面 9 格绕面心转一圈」，太简单；改为按真实魔方手法，一层 9 格整体绕面心拧 90°，四个不同方向的面依次拧，最后回到原始状态
- 设计：8 段 = U(顶层绕Y +90) → L(左列绕X +90) → D(底层绕Y −90) → R(右列绕X −90) → 停一拍 → R' → D' → L' → U'。**四段拧完本来不还原（真魔方性质），必须按逆序拧回去才能严格回到原始姿势**，视觉上是「快速拧四下再拧回四下」
- 实现：每块维护 4x4 世界矩阵，段内 M(f)=T(c)·R(θ)·T(−c)·M0，θ 走 smoothstep；位置与朝向同步旋转（面心块位置不动、朝向仍转 90°）；矩阵→欧拉用 OpenMaya MTransformationMatrix 换算，欧拉多解按「与上一帧最近」选取，避免关键帧之间插值走远路
- 帧规划（30fps，总 90 帧 = 3s）：U 0–8、L 10–18、D 20–28、R 30–38、停顿 38–42、R' 42–50、D' 52–60、L' 62–70、U' 72–80、收尾静止 80–90
- 数值验证：8 段成员均为 9 块；每段该层旋转角实测恒为 90.0°；非成员块每段位移 0.0000；块到面心半径全程恒定 56.5685（圆弧路径，不是直线穿心）；f80→f90 完全静止；f0 与 f90 相对初始位姿误差 0（位置 0.000000 / 旋转 0.000000）；f38 最乱时刻 20 块被打乱、最大位移 113.1
- [发现·衔接] Idle 场景里 26 块各带微幅位移关键帧（最大 ±1.19 单位 ≈ 3% 块宽，方向分散），Idle2 首尾用的是干净的初始位姿，两者首帧差 1.19 单位、旋转差 0。切换走 CrossFade 0.15s 可完全融合，未改动 Idle
- [改动·代码] `MofangFbxPostprocessor.OnPreprocessAnimation` 里 Idle2 的 `lastFrame` 由 60 改为 90（交 Cici 执行），否则导入时把 3 秒动画截成 2 秒
- 引擎验证：重导 FBX + 执行菜单 `Tools/SleepBug/Build Mofang`，Idle2 = 3.00s / 182 曲线（26 块 × 7 通道）；5 段时长 Idle 3.00 / Idle2 3.00 / Idle3 2.00 / Charge 1.00 / Up 2.00；skins=1 bones=27；mesh bounds 1.180m；材质 shader 仍为 `SleepBug/CharacterGlow`；本次构建 0 error 0 warning
- [待办] Idle3 仍为 2.00s，比同项目 Crown 的 3.00s 短 1 秒，是否统一到 3 秒待用户定

## 2026-12-17　[引擎/美术] 排查老角色动画 .anim 体积异常（只读，未改文件）

- 现象：`Assets/Resources` 32 个 .anim 合计 294.9MB、总关键帧 1,127,248；早期 4 只（螃蟹/章鱼/炮口水母/皇冠）Idle/Up/Charge 单文件 5~25MB、关键帧 1.3 万~9.6 万；后期魔方/大鱼/小鱼正常（750~7000 帧、0.3~7MB）。
- 根因（只读实测）：老动画被超高帧率逐帧采样烘焙进曲线——Pangxie_Idle 时长 4.958s、168 条子曲线、96,480 关键帧（每通道约 574 帧 ≈115fps）；正常基线 BigFish_Swim 2.04s / 15 曲线 / 750 帧（每通道 50 帧 ≈24fps）。
- 冗余构成：旋转通道大量恒等静止帧（值 {0,0,0,1}、斜率全 0）；位置通道为微动却被逐帧重复 key；.anim 为 YAML 文本，每帧约 12 行字段，关键帧几十倍放大 → 体积成比例膨胀。
- 待工程确认：采样率来源（Maya 导出 / FBX 导入设置 / 动画压缩是否开启）。
- 建议处理（交 CC，需实机核对动作不变）：删静止恒等通道、合并冗余逐帧帧、按 24fps 重采样并压缩切线；或从 Maya 源降采样重导；核查 Optimize Animation Curves / 压缩格式；治理后逐只核对再打包。
- 验证状态：只读统计与抽样，未改任何工程文件、未编译打包。

## 2026-12-17　[引擎/美术] CC 完成老角色动画关键帧瘦身（交 Cici）

- 派发：任务书 `cc_prompt_anim_slim.txt`；deepseek-flash；exit 0，会话 `744ac8bb-eb18-487f-9ad6-9c9bc166cf64`。
- 结果：Pangxie / Zhangyu / Cannonball / ShuiMu / Crown 共 **25 条** `.anim`，体积 **281,421.2 KB → 15,423.4 KB（压减 94.52%）**；YAML 关键帧块 1,048,708 → 31,429；时长/循环/事件均未变。
- 来源结论：Maya 源本体逐帧打点（24/30fps），非导入端超采样；FBX 导入 `animationCompression: Off`、`removeConstantScaleCurves: 0`；早期 `.anim` 内嵌整套 `m_EditorCurves`/`m_EulerEditorCurves` 编辑器缓存，约占 82%（Pangxie_Idle 运行时 17,100 块 / 编辑器 79,380 块）。
- 瘦身手法：删恒等静止通道 935 条；与 Prefab 静止姿态不一致的静止通道折叠为 1 帧（284 条）；活动曲线按 1e-4 误差阈值 Hermite 抽稀，保留原始键与切线，未做有损量化、未固定 24fps 重采样。
- 验证：61 采样点对比 9,455 标量绑定，共存绑定最大偏差 9.52e-5；移除 3,024 绑定全部为常量通道；缺失/多余活动绑定 0；重导成功；Console 0 error / 0 warning；未进 Play，动作外观待用户真机验收。
- 边界：Mofang 复核为 30fps 正常密度未改动；Xia / BigFish / 玩法脚本 / 材质 / 贴图 / Prefab / FBX / `.meta` 均未动。
- 工程工作记录：`SleepBug_unity/Docs/工程工作记录.md` 2503 行起（含逐只前后对照表）。

## 2026-12-17　[引擎/玩法] CC 完成签到系统 + 深海榜重建（交 Cici）

- 派发：任务书 `cc_prompt_signin_rank.txt`；deepseek-flash；exit 0，会话 `8242a1b4-2a46-4072-9091-43f7850ddf4c`。
- **签到系统**：新增 `SignInRewardConfig/State/Service` + `SignInPanel/ContentView/CellView/SignInContent.prefab`；7 档固定（D1×100 / D2×150 / D3 魔方 / D4×200 / D5×250 / D6×300 / D7 占位）；北京时间跨天、7 天循环、每轮最多 2 次视频补签；水滴计入 `cleanupTotal`；D3 不自动装备、弹解锁引导。
- 存档 `v10→v11`：迁移、Clamp、校验和（兼容 V10 旧公式）、14 个 `sb_sign_*` 镜像键、重置清理；魔方两阶段落盘 + `ReconcileOnBoot` 启动补偿，`GrantPermanent` 幂等写 owned+unlocked。
- 补签：reason `signin-makeup` + 待填 `AdUnitSignInMakeup=""`；未知 reason / 无广告位改为失败关闭，不再落 stub 成功；5 个签到事件（success/tier_claim/broken/makeup/cycle_complete）走 `SleepBugTrack.TrackEvent` 通用事件桥。
- **排行榜**：新增 `RankBridge/Panel/ContentView/RankContent.prefab`；深度/水滴/清理 × 日/周/月；一期好友榜走开放数据域；本地北京日账本聚合（保留 45 天）+ 3 指标 key 携 `stats.{day,week,month}` 时间戳防串档；`UseFriendRelation=true`，开放域覆盖 + game.json 兜底。
- 验证：MCP 刷新重编译 **0 error / 0 warning**；两个新 Prefab 烘焙、引用有效；未进 Play、未截图；真机广告 / 开放数据域 / UI 观感由用户验收。
- 遗留欠账：①补签广告位 ID 待流量主后台新建审核后填入；②D7 皮肤占位待素材（`Day7SkinFormIdsByCycle` 全空）；③签到按本地时间，改时区/系统时间仍可能绕过，真防刷需后续服务端方案；④榜单加密/混淆/日增上限欠账；⑤`SleepBugBuild` 导出产物本任务未重打。
- 工程工作记录：`SleepBug_unity/Docs/工程工作记录.md` 2689 行起（含改动文件清单、存档迁移、广告占位、榜单口径取舍、遗留风险）。

## 2026-12-17　[引擎/变现] CC 填入签到补签独立广告位 ID（交 Cici）

- 派发：任务书 `cc_prompt_fill_adunit.txt`；deepseek-flash；exit 0，会话 `fcb56d87-666e-4d2b-88b2-3b199fa7c904`。
- 改动：`SleepBugAd.AdUnitSignInMakeup` 填入正式位 `adunit-7f965eddb509bbbc`；TODO 注释改为已接入说明。
- 逻辑核对：`TryGetAdUnitId(ReasonSignInMakeup)` 返回 true；`HasAdUnit` 仅判既有 4 位、只用于告警日志、不参与 stub 分支；补签位按 reason 单独判空，配置后走真实激励视频；未知 reason / 空位仍失败关闭不发奖；既有 4 ID、`_busy`、完播上报未动。
- 验证：MCP 重编译 0 error / 0 warning；未进 Play 截图；真机填充与播放待用户验收。
- 同步：工程记录旧欠账条目「补签位为空占位」已更新为已填入状态。

## 2026-12-17　[引擎/风控] CC 输出签到+排行榜反作弊方案（只读设计，未改工程）

- 派发：任务书 `cc_prompt_anticheat.txt`；deepseek-flash；exit 0，会话 `e8522c53-dc3b-4cea-8fcc-cdef2b5e3085`。
- 交付：`Docs/反作弊方案_签到与排行榜.md`（252 行）；未改工程代码/存档/广告/配置/资源，未打包。
- 核实出的现存绕过路径：①`ReconcileOnBoot` 凭 `claimedMask` D3 位即授予魔方，改掩码可白拿永久形态；②`timeAnomaly` 只标记不阻断，时钟往前拨无检测；③本地 checksum 失败仍保留重签，盐值/算法在客户端、镜像明文，挡不住改档；④补签只靠客户端 `isEnded`，无服务端凭证/一次性 token，次数存本地；⑤排行账本明文无签，`ts` 来自本地时钟，开放域用本机 `Date.now()` 判窗口可串档；⑥旧构建产物缺开放域配置（源码与 `SleepBugBuild` 兜底已具备）。
- 方案分层：一期客户端轻量加固（高优 5 项：魔方补偿收紧、时间异常分级阻断、校验失败不静默重签+镜像一致性、领奖/补签互斥锁+回调 token 绑定+日限、排行账本 clamp+对账）；二期服务端账本（`sleepbugSignIn`/`sleepbugRank` 云函数 + `signin_ledger`/`rank_daily_ledger`/`rank_submissions` 集合，权威时间/周期键/openid 绑定/阈值增速/防重放）。
- 边界结论：无服务端账本前，排行数值与签到状态只能作社交参考，不得作发奖/资格判定依据；好友榜开放域 KV 客户端可写，纯架构防不住伪造。
- 待决策：10 条（联网领奖策略、补签强校验程度、好友榜是否继续开放域、世界榜范围、离线补报规则、数值上限 owner、小号风控隐私边界、存档失败策略、服务端更新 KV 能力、旧包开放域配置排期）。

## 2026-12-17　[引擎/风控] 按"项目已联网、已有云开发底座"口径复核反作弊方案

- 用户澄清：项目已是联网模式、有服务器，并非纯单机。主 Agent 只读复核工程内联网链路：微信云开发环境 `sleepbug-cloud-d1gw3ubdc655bc705` 在线，唯一云函数 `sleepbugIdentity`，`users` 集合（#194 已建唯一索引/权限）；DN 第三方上报走 `wx.request` 到 `api.datanexus.qq.com`，非业务可信通道；工程源码内未发现其他业务云函数/独立后端。
- 口径修订（仅改文档，未改工程、未打包）：`Docs/反作弊方案_签到与排行榜.md` §1.1 结论拆为"底座在线 / 业务账本未上云"两层；§4 明确复用现有云开发环境、不新增独立服务器；§6 阶段 0 改为底座已具备、先核对线上是否另有云函数/集合；§7 新增第 11 条线上服务端清单核对前置项。
- 关键事实边界：身份服务端在用，但签到/领奖/补签次数/排行账本/永久授予清单仍全部存本地存档；二期是在现有云环境内补业务账本云函数与集合，不是从零搭服务器。线上是否部署了源码外的其他服务端，待登录云开发控制台核对。

## 2026-12-17　[美术/引擎] 魔方三段 Idle 曲线重做：复合摆动 + 果冻 Q 弹

- 需求：三段 Idle（Idle / Idle2 / Idle3）动画「太生硬」，要求曲线丰富有变化、运动带果冻 Q 弹感、整体活泼，三个都改
- [改动·Idle] 只重做 root 的 9 个通道（26 块的局部微 key 原样保留，幅度 2.366 未变），逐帧 91 key + auto 切线：
  - 摆动改为复合频率叠加（X 用 1/3 倍频，Y 用 1/2/5 倍频，Z 用 2/3 倍频），各轴相位错开，不再是同相位纯正弦
  - 包络 `E = sin(πu)^0.55`（u=f/90），保证首帧与 Charge 首帧严格一致、末帧闭合循环；叠加幅度调制 `1 + 0.20·sin(2πu+3.1)` 让每轮摆幅不同
  - 果冻：`sq = 0.030·sin(4πu+0.5)·E`，scaleY = 1−sq，scaleX = scaleZ = 1+0.60·sq（体积近似守恒）
  - 补偿位移 `t = C − R·C`（C=(0,59,0)），让魔方绕自身中心转而不是绕世界原点甩
- [修正·数学] 首版补偿位移方向错误：Maya `MEulerRotation.asMatrix()` 返回行向量约定矩阵，按列向量取数导致 R 用了转置，魔方被推歪——实测 b222 到中心半径跨度 18.17、相邻块间距最大偏差 1.851。改成取 `flat[c*4+r]` 后半径跨度降到 6.46、间距偏差含义回归为纯挤压形变（±3% 挤压造成相邻间距 40→38.8，属预期果冻形变）
- [改动·Idle3] 完全重写（保留 60 帧 / 2.00s 不变）。曲线改用 Catmull-Rom 穿过手工关键点，天然带轻微过冲：蓄力反甩 −17°（f7）→ 爆发转一整圈（f7–f31，easeOut 快起慢收，过冲至 372.9°）→ 回落 355°（f36）→ 收在 360°（f42）→ 静止；X 轴 ±5°、Z 轴 +10/−7° 与主轴相位错开；挤压 0.962~1.046、竖向位移 −1.1~+3.5
- [改动·Idle2] 保留 8 段真实层扭转结构（U/L/D/R + 逆序回位，90 帧），每段加入三重果冻：①段首先往反方向松 3%（约 2.7°）再拧，②easeOutBack 过冲 2.39° 再回落 90°，③转动中该层沿轴浮起 0.8 单位（中段最高、两端归零），让层与层之间有「脱壳再合上」的分离感
- 衔接验证：三段首帧均为严格中立姿势（位置 0 / 旋转 0 / 缩放 1），Idle2 f0 与 f90 相对初始位姿误差 0，Idle 循环 f0 = f90，三段可任意互切
- 引擎验证（小X + Unity MCP）：refresh_unity → 三个 FBX ForceUpdate 重导 → 显式执行菜单 `Tools/SleepBug/Build Mofang`；结果 Idle 3.00s/88 曲线、Idle2 3.00s/182 曲线、Idle3 2.00s/88 曲线、Charge 1.00s/192、Up 2.00s/192；skins=1 bones=27；mesh bounds 1.180m；shader 仍 `SleepBug/CharacterGlow`；本次构建 0 error 0 warning
- 验证状态：Maya 侧数值全部通过，Unity 已重建完成；手感与观感待用户在 Maya / 引擎内实机验收
- 相关脚本：`mx_idle_jelly.py`（Idle）、`mx_idle3_jelly.py`（Idle3）、`mx_idle2_jelly.py`（Idle2 果冻版）、`mx_export_idles3.py`（三段批量导出）
- [待办] Idle3 仍是 2.00s，比同项目 Crown 的 3.00s 短 1 秒，是否补齐待用户定

## 2026-12-17　[美术] 魔方 Idle2 节奏返工：去掉碎抖，回归整面干净拧转

- 反馈：Idle2「块面旋转没按魔方 9 个一组转」「转得错乱、太散」「节奏要按魔方的」
- 先做三步排查，确认几何与绑定无误：
  ① 每段内 9 块严格刚体：段内两两距离最大偏差 `rigid_max_dev=0.0`，非成员块最大位移 `nonmember_leak_max=0.0`
  ② 26 个块 joint 的 jointOrient 全为 0、rotateOrder 全为 XYZ(0)，对 b222 设世界旋转 90° 实测得 90.000°（排除 jointOrient 污染朝向的经典坑）
  ③ 场景内 root / Mofang_char / Mofang_body 无任何关键帧，scale 全为 1；块无 scale key、scale 全为 1（排除尺寸异常导致的「大小错开」）
- [根因] 不是几何散，是**节奏散**：上一版给每段同时套了三层果冻——段首反向松 3%（约 2.7°）、easeOutBack 拧过 2.39° 再回落、层沿轴浮起 0.8，一段里就有反向→正向→回弹三次方向反转；8 段累计二十多次变向，视觉上就成了「抖」而不是「拧」
- [改动·Idle2] 保留 8 段真实层扭转结构与时序不动（U 0–8 / L 10–18 / D 20–28 / R 30–38 / 停 38–42 / R' 42–50 / D' 52–60 / L' 62–70 / U' 72–80 / 收尾），只改两处参数：
  - 取消段首反向蓄力（WARM 由 0.030 → 0）
  - 过冲由 2.39° 降到 0.21°（C1/C3 由 0.85/1.85 → 0.30/1.30），只保留到位的极轻一顿
  - 层浮起由 0.8 → 0.45（减弱相邻层的高低错开）
  - 效果：每段是**单调一次拧到位**，8 段 = 8 拍干净动作，不再有抖动
- 数值验证：8 段各 9 块、每段 90°、过冲 0.21°；f0 与 f90 相对初始位姿误差 0（位置 0 / 旋转 0）；U 段块到面心半径 56.569→56.570（浮起量符合 0.45）
- 引擎验证（小X + Unity MCP）：refresh_unity(force/all/compile) → Idle2.fbx ForceUpdate 重导 → 菜单 Tools/SleepBug/Build Mofang；Mofang_Idle2 = 3.00s / 182 曲线；skins=1 bones=27；0 error 0 warning
- 验证状态：已进引擎，观感待用户实机验收
- 相关脚本：`mx_idle2_jelly.py`（参数已回调）、`mx_export_idle2.py`、诊断脚本 `mx_diag_idle2.py` / `mx_check_jointorient.py` / `mx_check_scale.py`

## 2026-12-17　[引擎/风控] 线上云开发底座实证核对：函数/HTTP/套餐清单闭环

- 方式：登录 CloudBase 控制台（tcb.cloud.tencent.com + 旧版 console.cloud.tencent.com）+ 微信开发者工具 CLI `cloud functions list --env sleepbug-cloud-d1gw3ubdc655bc705 --appid wx4e527625e15719d1` 互证；只读核对，未改工程、未打包。
- 实证结果：①云函数**仅 1 个** `sleepbugIdentity`，状态正常、Nodejs16.13、创建 2026-12-12 11:20:53、更新 11:21:01；未发现源码外其他业务云函数。②HTTP 访问服务**触发路由 0 条（暂无数据）**，无自定义备案域名、安全域名未设；仅默认测试域名（官方标注限频/功能缺失/稳定性风险）；当前身份函数只能走 `wx.cloud.callFunction` 云调用，不能 HTTP 直连。③数据库集合明细受控制台"已升级新版"空态/加载态所限未能逐条枚举，源码侧已知 `users`；二期建集合/唯一索引/权限在新版开发平台落地。
- 套餐口径：微信体验版（包年包月/免费体验类），创建 2026-12-11 21:12:11；资源点 122.02/4 万、已用 0%、剩约 3.99 万；体验版**不可购资源包、不可开通按量付费**。有效期两处口径不一致（概览卡片 2026-12-27；旧版资源周期 2026-12-11 21:12:18 ~ 2027-01-11 23:59:59），以后台套餐页为准，二期立项前需确认续费/升级。
- 文档回填（`Docs/反作弊方案_签到与排行榜.md`）：§1.1 增"线上核对结果"表；§4 引言补接入方式（优先云调用、不依赖 HTTP 网关/备案域名）与套餐约束；§6 阶段 0 第 2 条改为已核对结论并补套餐续费/升级前置；§7 第 11 条闭环。
- 结论：二期服务端账本在现有云环境内新增业务云函数与集合即可，不另搭独立服务器；接入走云调用；但体验版资源与到期是硬约束，需先拍板续费/升级。

## 2026-12-17　[引擎/风控] 拟定签到+排行最优分期方案（决策建议，未改工程）

- 用户口径：后端方案不了解，授权主 Agent 按经验选最优；签到按新版本上线冷启动——不迁移/不读取/不补签老用户历史签到状态。
- 推荐路线（写入 `Docs/反作弊方案_签到与排行榜.md` §8）：阶段 A 一期客户端加固高优 5 项先上；阶段 B 二期服务端账本签到优先、排行随后，复用现有云开发走 `wx.cloud.callFunction` 云调用，不另搭服务器、不上 HTTP 直连；阶段 C 世界榜公信力与风控闭环。
- 签到冷启动：全服统一以版本上线日为 D1，同周期表；二期账本以 openid 为键、无记录按上线日初始化，永久形态只认服务端发放记录；备选为玩家首登日起算（待拍板）。
- 10 条待决策项已给建议取值：低价值离线暂存封顶/永久形态联网发放；补签先做一次性 token 防重放；好友榜一期仅参考不发奖；世界榜一期不上；离线补报封顶降权；数值上限玩法侧给、服务端配置化；风控只按 openid+行为模式；存档失败进受限模式；服务端更新 KV 一期不依赖；旧包开放域配置下次导出验证。
- 前置硬约束：体验版资源点极少且不可扩容/按量，环境到期（口径 2026-12-27 或 2027-01-11，以后台为准）会断现有身份链路，二期开发前需先续费或升级个人版/标准版。
- 状态：方案/文档梳理完成，未改工程代码、未打包；待用户拍板后再交 CC 落一期加固。

## 2026-12-17　[引擎/风控] 一期客户端加固第一批派 CC 落地（签到+排行反作弊）

- 分派：本期全为代码改动，按固定分工交 CC（deepseek-flash，走 CCR）；小奥/小X 本轮无只读任务。任务书 `cc_prompt_anticheat_phase1.txt`；先 -ReadOnly 出改动清单（会话 c4352a0d-b83a-4d26-ba14-b840411c7801，计划 `~/.claude/plans/sleepbug-mellow-raccoon.md`），主 Agent 核对范围边界后 -Continue 全权落地。
- 落地项：C-S2/S3 领取历史+魔方补偿收紧；C-T1/T2/T3 时间分级阻断；C-S4/S5 存档 v12 受限模式+镜像一致性；C-S1/F1/F2 领奖互斥锁+广告一次性票据+补签日限 5 次；C-R1/R2/R3 账本 clamp+采样封顶+对账+受限不上传；C-V1 签到状态自洽修复。
- 编译：Assembly-CSharp / Assembly-CSharp-Editor 均 0 error；CC 工作记录已追加 `SleepBug_unity/Docs/工程工作记录.md`（含机制编号、边界、回滚说明）。
- 未做（排队）：C-R4 周期键化上传+开放域过滤、C-R5/F3 上传节流增强、C-S5 校验和算法升级、C-T4 异常埋点（第二批）；服务端账本/云函数/集合/世界榜/服务端风控（二期，待续费完成与一期真机验收后启动）。
- 口径边界：本地无可信跨进程单调时钟，跨启动/后台前拨改钟客户端无法区分，本批只阻断可证明的回拨、前台日期提前、重启回拨；彻底限制需服务端时间。
- 状态：未打包、未进 Play、未截图、未上传、未 git；UI/手感由用户真机验收。

## 2026-12-17　[引擎/UI] 顶部签到/海榜入口改左上竖排并去掉花纹下划线（交 CC）

- 背景：海榜入口原锚定右上角，会被微信小游戏胶囊/系统按钮遮挡；用户要求两入口都靠左上角、签到在上海榜在下纵向排列，并去掉入口按钮下方那条横线。
- 分派：代码改动交 CC（deepseek-flash，走 CCR）；任务书 `cc_prompt_top_entries_layout.txt`；先 -ReadOnly 出清单（会话 db4cd9e7-a82f-4f72-b47d-1be1b8cd55d1，计划 `~/.claude/plans/mighty-mapping-karp.md`），核对边界后 -Continue 落地。
- 落地：只改 `Assets/Scripts/View/DepthHUD.cs`——`MakeTopEntry` 不再按 `leftSide` 分左右，统一锚定左上，按槽位纵向排（签到槽 0、海榜槽 1），共用左边距 18、按钮 64×44、顶部偏移 44、间距 10（设计 px，经 `UiSlices.D/Ds` 换算）；删除入口文字上的 `AddOrnDepthUnderline`；红点仍只挂签到；点击仍 `SignInPanel.Open()` / `RankPanel.Open()`，文案字号颜色、弹窗、其余 HUD 未动。
- 核对：`DepthHUD.prefab` 与 `DepthHudView` 未烘焙入口按钮/红点字段，旧 `RankBtn` 仍停用，无需改 Prefab；全工程 `SignInEntry/RankEntry` 仅命中 `DepthHUD.cs`，无他处引用。
- 编译：Assembly-CSharp 0 error（8 条既有警告在 `TideWellPreview/RankBridge`，与本次无关）；Assembly-CSharp-Editor 0 warning / 0 error。CC 已追加工程工作记录。
- 状态：未打包、未进 Play、未截图、未上传、未 git；观感（与深度数字/顶部安全区间隔）由用户真机验收。
- [补充] 应用户要求，再由小X 走 Unity MCP 全量重导三段 FBX 并重建（refresh_unity force/all/compile → 三个 FBX ForceUpdate 串行重导 → 菜单 Tools/SleepBug/Build Mofang）。因首次构建后外部脚本编译触发域重载清空了 Console 缓冲，小X 二次执行同一幂等菜单后再读日志。结果：Idle 3.00s/88、Idle2 3.00s/182、Idle3 2.00s/88、Charge 1.00s/192、Up 2.00s/192，skins=1 bones=27；Mofang 相关 9 条日志全为 Log、0 error 0 warning。Console 另存 1 条既有 NullReferenceException（UnityEditor.Graphs.Edge.WakeUp / Graph.OnEnable，域重载时触发），与魔方资产无关。工程侧记录见 `SleepBug_unity/Docs/工程工作记录.md:2879`。

## 2026-12-18　[美术/规范] 产出角色动画制作规范文档（外部引擎交付版）

- 背景：用户要把角色动画交给别的电脑/引擎制作，需一份可跨机器执行的规范，覆盖动作数量、时长、单位、帧率、骨架、导入设置与验收。
- 依据：从工程实测提取——标准角色 5 段（Idle/Idle2/Idle3/Charge/Up）、背景角色 1 段（Swim）；统一 30fps；目标时长 Idle 3.0s 循环、Charge 1.0s、Up 2.0s、Idle2/Idle3 2–3s 单次；Generic Avatar、Root Motion 关闭、根节点不做世界位移；单位米，建模基准包围盒约 100–120cm（Mofang 实测 1.18m）；控制器参数 Go/Holding、默认 Idle。
- 产物：`Docs/角色动画制作规范.md`，含段清单、时长帧表、骨架蒙皮、运动学约束、关键帧曲线规范、命名与交付清单、FBX 导入设置对照、验收清单；另列工程现状遗留偏差（螃蟹段长 4.96s、海龟反应态误循环、大鱼 24fps），提示新动画按规范目标值、不抄旧偏差。
- 口径：规范目标值与工程现状实测值分栏标注；骨骼数量/命名以工程内对应 FBX 为准，未在文档臆造清单。

## 2026-12-18　[美术/引擎] 魔方三段 Idle 加倾斜基座 + Idle 摆动降频

- 反馈三点：①三段 Idle 首帧太正对镜头，不像浮在深海的物体，要带角度；②Idle1 动得太快，应像随水流慢慢轻抖；③Idle3 转圈时角度也太正面，同样要带角度（节奏本身没问题）
- [改动·统一倾斜基座] 三段共用同一组固定角度 **rx=5° / ry=18° / rz=−9°**，绕魔方中心 (0,59,0) 施加：
  - Idle / Idle3：直接叠加到 root 的 rotateXYZ（补偿位移 `C − R·C` 自动跟随）
  - Idle2：root 保持干净，倾斜叠加到每个块的世界矩阵上（`p' = C + Rt·(p−C)`、`R' = Rt·R`），这样层扭转的面心几何完全不受影响
  - 效果：魔方 3/4 侧对镜头 + 向左微歪 + 略仰，三段首帧旋转差 **0.00°**
- [改动·Idle 降频] 原公式含 3 倍频与 5 倍频（1–1.67Hz），是"抖得快"的主因。改为只用 1 倍频主体 + 2 倍频细节：
  - `rx = 4.8*(0.72sin2πu + 0.28sin4πu)*E*mod`、`ry = 14.0*(0.70sin2πu + 0.30sin4πu)*E*mod`、`rz = 5.6*(0.70sin2πu + 0.30sin4πu)*E*mod`
  - 上下浮动同样降到 1+2 倍频（4.2 / 1.0），挤压 sq 从 2 倍频 0.030 降到 1 倍频 0.026
  - 实测邻帧差分标准差 0.2705/0.8857/0.5589 → **0.2088/0.6456/0.2167**，运动明显更缓
- [勘查·块微抖] 实测 26 块各 24 个 key（每 4 帧一个），但波形是**约 0.67Hz 的慢波**（b000 的 XYZ 三轴同值、90 帧走两个完整周期），不是高频抖，因此未改动；降频后与 root 的 1/2 倍频正好同频协调
- [修复·别名 bug] Idle2 填静止帧时用 `frames[f] = frames[prev]` 直接共享同一个 dict 对象，导致后置倾斜变换在 f81–f90 上被重复施加 11 次（多转约 198°），实测 f90 相对初始位置偏差 133.56。改为逐块深拷贝后：err_f0=0.000、err_f90 位置 0.000 / 旋转 0.000，key 写入数回到 691
- 衔接验证（首帧块世界位姿两两对比）：Idle vs Idle2 旋转差 0.00° / 位置差 1.191；Idle vs Idle3 0.00° / 0.695；Idle2 vs Idle3 0.00° / 0.496。位置残差全部来自 Idle 块级 0.67Hz 微抖（幅度 2.366），旋转完全对齐
- [风险·待定] Charge 与 Up 仍是正面未加倾斜，Idle→Charge 首帧落差实测 **位置 25.47、旋转 21.05°**；靠 0.15s CrossFade 能盖住但肉眼可辨。是否给 Charge/Up 也加同一基座待用户定
- 引擎验证（小X + Unity MCP）：refresh_unity → 三个 FBX ForceUpdate 串行重导 → 菜单 Tools/SleepBug/Build Mofang；FBX 落盘 09:11:53、五个 .anim 重建 09:16:53；Idle 3.00s/88、Idle2 3.00s/182、Idle3 2.00s/88、Charge 1.00s/192、Up 2.00s/192；skins=1 bones=27；Mofang 相关与整个 Console 均 0 error 0 warning
- [环境] 小X 首次调用返回 502（本地 CCR 网关 127.0.0.1:3456 无监听，pid 26008 已退出）；用 `ccr start --daemon --no-open` 重新拉起（3456 pid 13044 / 3458 pid 18208）后恢复正常
- 相关脚本：`mx_idle_jelly.py`、`mx_idle3_jelly.py`、`mx_idle2_jelly.py`、`mx_export_idles3.py`、`mx_cmp_firstframe.py`、`mx_probe_blockkeys.py`、`mx_probe_blockseries.py`

## 2026-12-18　[策划/UX] 每日签到 UX 第一版方案
- [签到][UX] 参照知识库 `I:\知识库\开发\游戏UI与交互设计规范`（01 布局/02 层级/04 反馈/06 留存/08 清单），基于现有签到面板实测结构产出第一版交互/信息架构稿，落 `Docs/签到UX方案_第一版.md`
- [范围] 本版只定信息架构、流程、状态、反馈时序与留存钩子；配色/材质/图标/动效细节留到用户确认后再按深海风格细化；不写代码、未派 CC
- [已定档位] D1×100 / D2×150 / D3 深海魔方 / D4×200 / D5×250 / D6×300 / D7 皮肤占位；水滴入生涯累计；7 天循环；补签激励视频每轮 2 次、单日尝试 5 次
- [待拍板] 顶部进度区、漏签按钮主次、补签入口位置、D7 占位口径、领取后停留、离线策略，共 6 项写在方案 §10

## 2026-12-18　[美术/引擎] 魔方三段 Idle 再降速 + 上下浮动加大

- [反馈] ①几个动画节奏还是太快，深海是平静生态，应该「很缓很缓慢」；②现在只有左右晃，没有上下浮动，要加上
- [诊断·上下] 上下浮动原本存在（`ty_float`）但幅度只有 4.2+1.0，实测 translateY 跨度仅 6.84，相对 118 高的魔方约 3%，且被左右旋转的轮廓变化盖住，肉眼读不出来
- [改动·Idle 降频] 2 倍频权重 0.28/0.30 → **0.14**，主频仍为 1 倍频（3 秒一个完整呼吸）；幅度 rx 4.8→4.6、ry 14.0→13.0、rz 5.6→5.4；幅度调制 mod 0.18→0.15
- [改动·Idle 浮沉] `ty_float = 8.5·sin(2πu+1.10) + 1.2·sin(4πu+0.40)`，量级翻倍；实测 translateY 跨度 **6.84 → 13.49**（−6.34~7.15）
- [改动·Idle3 浮沉] TYF 关键点整体 ×1.8（峰值 2.9 → 5.0，谷值 −1.1 → −2.0）；实测 ty_range −1.36~5.99；转圈节奏未动（用户此前认可）
- [改动·Idle2 降速] 8 段每段从 8 帧拉长到 **10 帧转 + 1 帧停**（段 0–10 / 11–21 / 22–32 / 33–43 / 46–56 / 57–67 / 68–78 / 79–89，中间留 3 帧呼吸），单段 0.33s 拧 90°，比原来慢 25%，已是 90 帧内 8 段的上限
- [改动·Idle2 浮沉] root 加 `translateY = 6.0·sin(2πu)` 纯平移（首尾为 0 保证闭合），块整体跟随、层扭转面心几何完全不受影响；写入顺序为「先 root=0 写块世界 key，再补 root 浮动曲线」
- [验证] Idle：base_err_f0=0、loop_err=0、roughness 0.2088/0.6456/0.2167 → **0.1905/0.5895/0.2179**；Idle2：err_f0=0、err_f90 位置/旋转均 0、8 段各 9 成员 90°、过冲 0.21°、b222 到中心 69.282~69.543（已扣除 root 浮动，跨度 0.26 来自 LIFT 0.45）；Idle3：f0=(5,18,−9) 等于基座、f60 rotateY=378
- [引擎] 小X + Unity MCP：三个 FBX ForceUpdate 串行重导 → 菜单 Tools/SleepBug/Build Mofang；Idle 3.00s/88、Idle2 3.00s/**185**、Idle3 2.00s/88、Charge 1.00s/192、Up 2.00s/192；skins=1 bones=27；mesh bounds 1.180m；0 error 0 warning
- [遗留] ①8 段在 3 秒里已到物理上限（每段 0.33s），要再「很缓」只能把 Idle2 减到 6 段（每段可到 0.5s）或把时长从 3s 拉到 4s；②Charge/Up 仍未加倾斜基座，Idle→Charge 首帧落差仍在
- 相关脚本：`mx_idle_jelly.py`、`mx_idle3_jelly.py`、`mx_idle2_jelly.py`、`mx_export_idles3.py`
- [复核] 应要求再由小X 走 Unity MCP 重跑一遍（refresh_unity → 三个 FBX 串行 ForceUpdate → Tools/SleepBug/Build Mofang）。注意：执行前编辑器处于 Play 模式，小X 先停止播放再操作。结果一致：Idle 3.00s/88、Idle2 3.00s/185、Idle3 2.00s/88、Charge 1.00s/192、Up 2.00s/192；skins=1 bones=27；本次构建新增 10 条日志全为 Log、0 error 0 warning（Console 中 1 条既有 Turtle warning 与魔方无关）。磁盘时间戳：三个 FBX 09:29:57，五个 .anim 09:39:24

## 2026-12-18　[美术/UX] 签到面板第一版排版稿
- [签到][UI] 按 UX 方案建议默认值出一版竖屏 9:16 排版 mockup：标题+副标题、连续天数/轮次进度条、7 格 4+3（D1 已领/D2 今日高亮/D3 魔方大奖/D4-D6 水滴锁定/D7 皮肤占位）、领取主按钮+置灰补签、额度小字、0 点刷新提示
- [配色] 锚定现有 UI 贴图：深蓝近黑面板底 #0E1B26、浅青 #7FC8D8 描边、水滴浅青，大奖格暖金橙强调；凝胶玻璃、低饱和、圆角卡片
- [性质] 仅版面/信息结构示意，非最终视觉成品；文案与状态待用户确认后进入深海风格细化

## 2026-12-18　[美术/UX] 签到排版稿 v2 超简约线条风
- [签到][UI] 按用户反馈改超简约：去厚重面板底框与按钮渐变，以浅青剪影图标 + 细装饰线条（水波线/气泡圈/短横线/细分隔线）为主，加大留白，低饱和深海背景
- [字体] 实测工程字体为 `Assets/Resources/Font/XiaolaiSC-Regular.ttf`（小赖 SC，guid b6d1c886...，Regular 字重，无加粗）；图中为气质模拟，工程内统一挂该 ttf
- [版式] 五区不变：标题/进度条/七格 4+3/主辅按钮/0 点提示；大奖格 D3/D7 细暖金橙线强调，水滴格灰淡弱化

## 2026-12-18　[美术/UX] 签到排版稿 v3 水滴复用+光效大奖
- [签到][UI] 水滴图标复用游戏内 `S_DropDot.png`（浅青水滴剪影+内圆点气泡，扁平半透明），D1/D2/D4/D5/D6 统一该造型与配色，仅做明度弱化区分已领/锁定
- [签到][UI] D3 深海魔方、D7 皮肤占位去掉金橙细线边框，大奖感改为浅青暖金交融的柔和光晕+漂浮小光点，光效克制
- [字体] 继续挂 `XiaolaiSC-Regular.ttf`（小赖 SC，Regular，无加粗）；图中为气质模拟，工程内统一该 ttf

## 2026-12-18　[引擎/美术] 签到 v3 素材落盘 + CC 接线进版本
- [签到][UI] 缺口图标落盘 `Resources/UI/S_IconMofang.png`（D3 魔方剪影）、`S_IconSkinPlaceholder.png`（D7 皮肤占位），256×256 透明 PNG，alpha=0 背景；meta 对齐 S_DropDot 模板（Sprite/PPI100/关 mipmap/alpha 透明/WebGL 512）
- [签到][CC] 派 Cici 全权接线：格子图标按类型+FormId 选图、去四角括号、底板弱化、D3/D7 去框叠 S_GlowSoft 柔光、进度条按本轮 ClaimedMask/7、主按钮 S_BtnGhost 去下划线、补签纯文字、字体统一小赖 SC；Prefab 经 `GenerateSignInContent` 重烘焙，未动 RankContent
- [验收] 两 csproj 0 error（Editor 0 warning），工程工作记录已追加；未进 Play/未截图/未打包/未上传，待用户真机验收
- [文档] 素材拆分与进版本方案落 `Docs/签到素材拆分与进版本方案.md`

## 2026-12-18　[引擎/美术] 签到 v3 对照设计稿回修（进度区上移+柔光/底板/气泡校准）
- [签到][CC] 对照用户贴的编辑器模拟器截图与已确认 v3 稿，识别 6 项偏差，派 Cici 全权修正（session 80ef6430-0998-4ee4-a96f-52d3767f7569，deepseek-flash）；只动签到视图，未改 SignInService/State/RewardConfig、数值、补签、反作弊、排行榜
- [修正·布局] 进度区从七格下方上移到副标题与七格之间：副标题底边 30、进度文字 40–56、进度线 64–69、上排七格 82 起；补进度文字 `连续 X 天 · 第 N 轮 第 M 天`，TodayDayIndex 异常时省略「第 M 天」；进度线 240×5 Sliced，填充按本轮 ClaimedMask/7，progress≤0 隐藏
- [修正·柔光] D3/D7 柔光 76×76，alpha 一般态 0.34、今日 0.50、漏签 0.20、已领 0.10、锁定 0.08；仅大奖格激活，大奖格底板 alpha=0 去框
- [修正·底板] 透明度按方案：Idle 0.04 / Today 0.10 / Claimed 0.03 / Missed 0.05 / Locked 0.02，specialReward a=0；底板不再叠额外底色
- [修正·气泡] 大气泡 72/78、alpha 0.06；小点 12–14、alpha 0.10；共 5 节点，raycastTarget=false，避开七格与按钮
- [核对·图标] `S_IconMofang`/`S_IconSkinPlaceholder` meta 为 Sprite，Resources.Load 非空 256×256；D3→Mofang、D7→占位，缺失资源隐藏图标不露白图
- [验收] 两 csproj 0 error（Editor 0 warning）；主 Agent 逐行复核 SignInPanel/SignInCellView 布局顺序、参数、选图与任务书一致；CC MCP 静态核对 Prefab 21 节点、7 个 SignInCellView、Console 0 error；未进 Play/未打包/未上传
- [受限·待真机] 本会话无直连 Unity MCP，GCU 无法 attach Unity DX11 窗口，未取运行态截图；柔光实际亮度、底板观感、图标外观属真机 UI 验收，待用户游戏内确认，有偏差再回喂 CC 续修

## 2026-12-18　[美术/引擎] 魔方材质去泛白：加亮度遮罩 + 饱和度 + 压黑点

- [反馈] 魔方整体泛白；色块要更鲜艳、饱和度更高；黑色部分要更黑
- [诊断·根因] 贴图 `Mofang_Palette.png` 只有 7 个纯色，暗部底色是 **(18,24,43)**（无纯黑）；而 `CharacterGlow.shader` 的 frag 把 `glow*0.5 + fres*0.22 + bloomAdd` **无条件加到每个像素**，即使 albedo≈0.006 也会被抬到 linear≈0.19（sRGB≈RGB 122）→ 暗块全变中灰。参数再调也压不下去，必须改 shader
- [改动·shader] 交 Cici（deepseek-flash）只改 `Assets/Shaders/CharacterGlow.shader`：
  - 新增 `_Saturation`（Range 0.5–2，默认 **1.4**）：`albedo = saturate(al + (albedo − al) * _Saturation)`，围绕亮度拉开色差
  - 新增 `_BlackPoint`（Range 0–0.2，默认 **0.045**）：`albedo = saturate((albedo − _BlackPoint) / (1 − _BlackPoint))`，黑点以下归零
  - 新增亮度遮罩 `litMask = 0.08 + 0.92 * saturate(litLuma * 6.0)`，用**压黑后**的 albedo 计算；合成改为 `rgb = albedo + (glow*0.5 + fres*0.22) * litMask`、`rgb += bloomAdd * litMask` → 暗块不再被三项抬亮，留 8% 微光只防死黑
  - 其余（Cull Off、Blend One Zero、lumaFix、fres 0.45 钳制、Fallback、注释）全部未动
- [材质] M_Mofang 显式写入 `_Saturation=1.4`、`_BlackPoint=0.045`；既有 `_EmissionIntensity=0.12`、`_FresnelIntensity=0.25`、`_FresnelPower=5`、`_BloomCarry=0.6`、三个 Color 均为纯白，保持原值
- [验证] 小X + Unity MCP：refresh_unity（force/all/compile）后 `phase=idle`；Console **0 error 0 warning**；`ShaderUtil.ShaderHasError=false`、`isSupported=true`；材质 GetFloat 读回 1.4 / 0.045；再跑一次 Tools/SleepBug/Build Mofang，5 段动画时长与曲线数不变，构建后参数仍为 1.4 / 0.045
- [后续可调] 还想更艳 → `_Saturation` 提到 1.6；黑仍不够沉 → `_BlackPoint` 提到 0.06（注意超过 0.07 会把深蓝块直接压成纯黑失去体积）；暗块显得死黑 → 把 litMask 的 0.08 底抬到 0.12
- 任务书：`cc_prompt_shader_contrast.txt`

## 2026-12-18　[引擎/UX] 签到面板交互口径定稿（5 项核对落地）
- [签到][决策] 按历史记录与 UX 原则定稿 UX §10 五项交互口径，派 Cici 核对现状并补齐偏离（session af0b114b-32d8-4cf0-9016-1134672dc450，deepseek-flash）：
  1. **按钮主次**：主辅分层，不做切换顶替——领取为主按钮（`S_BtnGhost` 浅青底大字号），补签为辅助纯文字次位；同屏领取居左、补签居右；
  2. **补签入口**：底部操作区统一放置，漏签格内不上小"补"按钮；
  3. **D7 占位**：空壳「周签皮肤」占位格保留不隐藏，占位图标 `S_IconSkinPlaceholder`；新素材到位后只改 `Day7SkinFormIdsByCycle` 配置；
  4. **领取后停留**：成功后面板停留展示反馈与格子状态，不自动关闭；
  5. **离线策略**：一期维持本地存档；二期口径（水滴低价值离线暂存封顶、永久形态必须联网、离线只读不可领）仅记录，本期不改代码。
- [核对结果] Cici 逐项核对：5 项现状**全部符合**，未改动签到脚本与 Prefab，仅追加工程工作记录；两 csproj 0 error（Editor 0 warning）；MCP 静态核对 7 个 `SignInCellView` 均激活、主/辅按钮同父同级、Console 0 error。
- [范围] 未改 `SignInService/State/RewardConfig`、数值、补签广告、反作弊、排行榜；未打包/未上传/未进 Play。运行态观感待用户真机验收。

## 2026-12-18　[引擎/UI] 签到面板隐藏底部水滴 footer 条，按钮改底部锚点落位
- [诉求] 编辑器对照 v3 设计稿：底部壳层 footer 大水滴图标+水滴计数不应显示；领取按钮未按设计稿落位，七格下方悬空。
- [归因] footer 激活时壳层给底部预留 112 设计 px 槽位（无 footer 为 ContentBottom 100），并把水滴计数条钉在底部视觉区；按钮锚在内容槽内随槽位偏移。
- [改动·Cici deepseek-flash，session 3aaf9ed6-7601-45cd-8c29-b8aa16f3b6b8]
  - `SignInPanel.Show()`：`ShowFooter` true→false；移除 OnShown/OnClaimClicked/OnMakeupClicked 里的 `RefreshFooterDrops()` 调用（方法保留给其他面板）。
  - `CreateContentHierarchyForPrefab()` 两处 `ApplyContentSlotRoot` 改 showFooter:false；重跑菜单 `SleepBug/UI/重新生成/签到 Content` 烘焙 `SignInContent.prefab`（未调 GenerateAll，RankContent 未动）。
  - 按钮区改底部锚点 `(0.5,0)`：自下而上 hint 8–28 / 补签配额 40–60 / 领取+补签按钮 72–126（设计 px），间距 12；按钮横向位置与显隐条件不变。Content 槽 342×630→342×642。
- [穿帮结论] D6 格内海龟属场景 3D（Turtle/Turtle_Rig）透过半透明遮罩（alpha≈0.92，约 8% 透出）可见，非装饰气泡侵入；5 个背景气泡/点与 7 格矩形逐一求交无重叠。本轮未改 3D/场景，已记入工程记录。
- [验证] Assembly-CSharp 0 error（8 条既有无关 warning）；Editor 0 warning / 0 error；MCP 只读核对签到页 footer 隐藏、7 格激活、按钮同父同级、Console 0 error。
- [范围] 未改 Service/State/Config、数值、广告、反作弊、排行榜；未打包/上传/进 Play。按钮位置与遮罩观感待用户真机验收。

## 2026-12-18　[引擎/UI] 签到面板纵向排版对齐 v3 稿（格子加高、图标放大、消除上挤下空）
- [诉求] 编辑器对照 v3 稿：排版仍太挤、上挤下空；标题→七格堆在上半屏，七格以下大片空，格子偏小、格内留白不足。
- [改动·Cici deepseek-flash，session 226d2dbf-f422-46d0-8f7c-25d992c1421b]
  - 格子：CellW 76→78、CellH 104→136、GapX 7→8、GapY 10→18；图标 32→42（中心 top56）；格内 Day top8 / Reward top84 / State 底距8，三层留白拉开。
  - 纵向（相对槽顶，槽高 642）：副标题 28、进度文字 70、进度线 94、上排格 128–264、下排格 282–418、状态 440、反馈 470；七格组中心 273（居中偏上）。
  - 按钮区由底部锚改顶部锚：领取+补签按钮 top512–566、配额 578–598、hint 底 8–28；七格与按钮间 146px 空洞消除。
  - 重跑菜单 `SleepBug/UI/重新生成/签到 Content` 烘焙 `SignInContent.prefab`（未调 GenerateAll，RankContent 未动）。
- [验证] Assembly-CSharp 0 error（8 条既有无关 warning）；Editor 0 warning / 0 error；MCP 只读核对 7 格激活、按钮同父同级、坐标一致、Console 0 error。
- [范围] 未改显隐逻辑/文案/档位/数值/广告/反作弊/排行；未换图标、未改字体；未打包/上传/进 Play。最终观感待用户真机验收。

## 2026-12-18　[引擎/UI] 签到面板视觉对齐 v3 稿（去非今日卡底、今日描边玻璃框、分隔线、进度圆点）
- [诉求] 引擎运行画面与 v3 设计稿对照：七格灰半透明卡底过重显拥挤；今日格无高亮描边框；格内标号下缺短横线；进度线末端缺圆点节点；图标偏小、未到格文字偏暗。
- [改动·Cici deepseek-flash，session 9acc7f10-fd1b-44f4-b712-5691b37fdab5]
  - 去卡底：Idle/Claimed/Missed/Locked 四态 Plate alpha 0.02–0.05→0，底板透明；仅 Today 态保留，改 `S_CardSel` Sliced 圆角描边切片，填充 alpha≈0.10 浅青玻璃框；specialReward（D3/D7）plateColor.a=0 逻辑保留。
  - 分隔线：每格 Day 与 Icon 之间新增 Divider，36×1.5 设计 px、顶 28、浅青 alpha 0.25，七格一致。
  - 进度节点：ProgressFill 末端新增 ProgressDot（S_BubbleDot，8×8），贴填充右端随进度移动，progress=0 隐藏；track 尾段虚线无素材，保持实线。
  - 图标与留白：Icon 42→48 设计 px；Reward 顶 84→92、高 24→20；State 底距 8→4；格内自上而下 Day 8–24 / 线 28 / Icon 32–80 / Reward 92–112 / State 116–132。
  - 文字提亮：Locked 态 Day/Reward/State alpha 0.55→0.70，文案「明天再来」不变；Today 保持纯白图标、Glow 0.50、「今日」浅青。
  - 重跑菜单 `SleepBug/UI/重新生成/签到 Content` 烘焙 `SignInContent.prefab`（未调 GenerateAll，RankContent 未动）。
- [验证] Assembly-CSharp 0 error（8 条既有无关 warning）；Editor 0 warning / 0 error；MCP 只读核对 7 格激活、Plate 切片、Divider、Icon 尺寸、ProgressDot 坐标与颜色一致、Console 0 error。
- [遗留缺口] ① S_CardSel 填充与描边同 alpha 无法分离，描边观感偏淡，需设计侧补纯描边素材；② 进度线尾段虚线缺素材；③ 未到格小锁 sprite、D7 皮肤占位、遮罩透出 3D、标题花纹替换按约定本轮不做。
- [范围] 未改 Service/State/Config、数值、广告、反作弊、排行；未新增/替换图片素材、未改字体；未打包/上传/进 Play。最终观感待用户真机验收。

## 2026-12-18　[引擎/调试] 调试面板新增「重置本轮签到」按钮
- [诉求] 调试面板需要一个专门入口，把签到状态清回「今日未领取、可领取」的演示态，方便反复查看签到流程；不必每次走全量「重置进度」。
- [改动·Cici deepseek-flash，session 5ecaa6ec-794a-4fed-9d0f-fb08eb813b46]
  - `SignInService.cs` 新增 `DebugResetCycle()`：清本轮领取态（claimedMask/todayClaimed/consecutiveDays/broken/makeupUsed/makeupAttemptDay/makeupAttemptCount/lastSignDay=0），并从 claimHistory 移除本轮记录（历史周期保留）；保留永久账本 mofangClaimed/mofangGranted、周期号 cycleIndex/maxCycleIndex/cycleStartDay、时钟样本与 integrityFlags；之后 Refresh 重算 + MarkSignInDirty + Flush("debug-signin-reset")。
  - `SleepBugDebugHud.cs`：「存档/引导」区块「重置进度/再看引导」行下方新增整宽按钮「重置本轮签到」；回调播 Ui 音 → 调 DebugResetCycle → 若签到面板打开则走 OnShown 流程刷新面板 → 打 Debug 日志。按钮随现有调试 HUD 显隐，不新增编译宏判断。
- [验证] Assembly-CSharp 0 error（8 条既有 CS0649 warning）；Editor 0 warning / 0 error；未进 Play、未截图。
- [范围] 未改 State 字段结构、Config 数值、反作弊、排行、广告、存档其它部分；未新增素材、未改字体；未打包/上传。重置行为与面板刷新效果待用户真机验收。

## 2026-12-18　[引擎/接入] 签到档位挪到 D7 送魔方、海龟全渠道下架、DN 产物 bridge 与 cloudfunctionRoot 修复
- [诉求] 魔方由 D3 挪到 D7（7 天签满才送大奖），D3 回归水滴；海龟皮肤设计动画未做好先不进版本、全渠道隐藏；一并修掉产物 DN bridge 旧版缺 trackEvent、game.json 缺 cloudfunctionRoot 两个产物缺口，然后出包。
- [改动·Cici deepseek-flash，session 5546b778-0d8b-48e1-8dfb-1e92113178fb]
  - 签到档位：`SignInRewardConfig.cs` D3 改 Drops/175/「水滴 ×175」；D7 改 PermanentForm/Mofang/「深海魔方」；`RuleVersion` 1→2；保留 `Day7SkinFormIdsByCycle` 皮肤配置位与 SkinPlaceholder 类型备用。`SignInService.cs` `HasMofangClaimRecord` dayIndex 3→7，`ReconcileOnBoot` 掩码校验位 3→7，补授逻辑未改。`SignInPanel.cs` 柔光显隐由 `day==3||day==7` 改为仅 `day==7`；`OnShown` 真正打开且未重复上报时补 `signin_panel_open` 事件（周期号取不到传 0），`OnHidden` 重置防重标记。
  - 海龟下架：`MorphShop.Form` 加 `Shelved` 字段，仅 Turtle 标 true；`FindIndex` 跳过 Shelved，`IsReleased/Find/EquippedId/EffectiveId/Active/IsTrialActive` 按未上架处理并回退 ShuiMu；`TrialPool`、`DebugUnlockAll`、商城建卡列表均跳过 Shelved；旧存档装备 Turtle 进游戏自动回退。Turtle 的 Resources/Art 资源与 .meta 全部保留不删。
  - DN 产物：`SleepBugWxLifeCycle.EnsureDnSdkImport` 每次导出都从模板覆盖 `dn-sdk.js`（缺 index.js 时补拷），产物 bridge 与模板逐字节一致含 `trackEvent`；`SleepBugBuild.cs` 新增 `EnsureCloudFunctionRootInGameJson`（缺则插 `"cloudfunctionRoot": "cloudfunctions/"`）与 `VerifyCloudFunctionsPresent`（只核对不部署）；凭证 ID/密钥/AppID/云环境未改。
- [验证] Assembly-CSharp 0 error（8 条既有无关 warning）、Editor 0 warning / 0 error；`DoExport=SUCCEED`，Console 0 error；产物 dn-sdk.js 与模板 cmp 逐字节一致、含 trackEvent，game.json 含单个 cloudfunctionRoot，`cloudfunctions/sleepbugIdentity/` index.js+package.json 在位；主包 1.14 MB、minigame 合计 19.86 MB。CC 已在 `SleepBug_unity/Docs/工程工作记录.md` 尾部追加本轮记录。
- [范围] 未改除 D3=175、D7=魔方 外的档位数值；未改补签配额/反作弊/排行账本/开放数据域/广告封装/广告位 ID/变现金额；未删资源文件。未进 Play 截图；UI 观感、签到数值与下架效果待用户真机验收。
- [遗留] ① D7 海龟皮肤配置位仍空，素材做好后只填 `Day7SkinFormIdsByCycle`；② 真机复测：注册/回流/广告完播/跳过/兜底/云失败兜底，Network 核对 DN 报文 code=0；③ 投放端「注册」优化目标是否可选、是否需在 DN 自建转化建 REGISTER 规则，后台待定论；④ 关联微信账号对账（#185）两次扫码只带上公众号，深海小游戏未进列表，待工单/投手确认。

## 2026-12-18　[引擎/UI] 签到面板四点视觉回修（排版去重叠 / 遮罩压暗 / 去两大气泡 / 三态区分 Today 发光）
- [诉求] 真机模拟器截图反馈四点：① 底部 hint「奖励每天 0 点刷新」与领取/补签按钮水平带重叠，格内 Day/线/图标/奖励/状态偏挤压叠；② 面板背后 3D 角色（螃蟹等）与泡泡透出，和面板底色融合显乱；③ 左上、右下两个大气泡多余；④ 今日可签 / 漏签可补 / 未到 三态区分度不够，今日态不够突出。问号图标方案放弃，沿用现有奖励图标。
- [改动·Cici deepseek-flash]
  - 排版：根因是 Hint 原底锚，Shell 根 Canvas 经安全区裁高后 ContentRoot 不足 642，hint 被顶到按钮带。副标题/进度区/七格/状态/反馈/按钮/配额/hint 全部改 top 锚定并重新分配间距：上排格 104–254、下排格 268–418、状态 434–462、反馈 468–500、按钮 514–568、配额 578–598、hint 608–628；格高 136→150，格内 Day/Divider/Icon/Reward（高 34 容两行）/State 间距拉开；双按钮 132 + 12 + 184 整体居中。
  - 遮罩：`UiModalShellView` 新增 `DimTone` 与 `ApplyDimTone()`，由 `UiModalHost` 在 OpenShellWith/ApplyChrome 调用；Prefab `Dim` 改近黑深海冷调 RGBA(0.5/255, 2/255, 5/255, 0.95)。共用 Shell 全局变深，图鉴/设置/技能弹窗一并生效；不压成纯黑死块。
  - 大气泡：删除 `BgBubbleL`、`BgBubbleR`；保留小点 `BgDotL1/BgDotR1/BgDotL2`。
  - 三态：Today 点亮 glow（`Today || specialReward`），提高 glow 透明度与描边底板亮度，今日态最突出；Missed 琥珀提亮提饱和度；Locked 压暗降透明度拉开差距；Claimed 维持灰绿弱化；图标仍为 S_DropDot / S_IconMofang / S_IconSkinPlaceholder，未换问号。
  - 重跑菜单 `SleepBug/UI/重新生成/签到 Content` 烘焙 `SignInContent.prefab`；`UiModalShell.prefab` 仅 Dim Image 颜色改动。
- [验证] Assembly-CSharp 0 error（仅既有 CS0649 warning）；Editor 0 warning / 0 error；菜单生成 `[SignInContent] 已生成`，Console 0 error，Prefab 节点坐标核对、BgBubbleL/R 已不存在；未进 Play、未截图。
- [范围] 未改 Service/State/Config 数值与规则、领取/补签/断签/补授、反作弊、排行账本、广告封装、音频；未新增/替换素材、未改字体；未打包/上传。最终观感待用户真机验收。
- [遗留] ① S_CardSel 填充与描边同 alpha 无法分离，描边偏淡，待设计侧补纯描边素材；② 进度线尾段虚线缺素材；③ 未到格小锁 sprite、标题两侧花纹替换仍待素材；④ 遮罩为共用 Shell 全局压暗，若后续只想签到面板生效需另做局部层。

## 2026-12-18　[引擎/UI] 签到补签格改灰图标浅蓝字 + 进度条对齐加载条 GlowBar 样式
- [诉求] 真机验收两点：① 补签/漏签格图标染黄、字体也黄，观感不对；② 签到进度条是手画切片，效果不好，换成启动加载页那条进度条的效果。
- [改动·Cici deepseek-flash]
  - 补签配色（`SignInCellView.cs`）：`IconMissed` 去琥珀黄改中性灰 `(0.62,0.70,0.74,0.75)`；`AccentMissed`（Day 标号/State）与新增 `InkMissedReward`（Reward）统一浅青蓝 `(0.62,0.78,0.88,0.95)`；Locked 维持暗灰低亮，Claimed/Today 与图标资源不动。
  - 进度条（`SignInPanel.MakeProgressBar`）：弃用手画 `BarTrack/BarFill` Sliced 与末端 ProgressDot，改用 `UiGlowBar` 链——`BuildTrack` 扁平板 240×5、`BuildHorizontalFill(stretch:false)`（内含 Core）、隐藏 `CreateKnob(10)`、`BindHorizontal` 挂 `UiGlowBarStyle`；渐变由 Style 驱动 `0.28/0.78/1 → 0.95/0.99/1`，生成并引用 `Resources/UI/Generated/BarGrad_4dc283136c.png`；`RefreshAll` 的 claimed/7 进度计算与 anchorMin/anchorMax.x 推进逻辑不变。
  - 重跑菜单 `SleepBug/UI/重新生成/签到 Content` 烘焙 `SignInContent.prefab`；BarTrack/BarFill/Core/BarKnob(隐藏)/Style 齐全，旧切片引用与 ProgressDot 已清除。
- [验证] Assembly-CSharp 0 error；Console 无错误；未进 Play、未截图。
- [范围] 未改 Service/State/Config 数值与规则、领取/补签/断签/补授、反作弊、排行账本、广告封装、音频；未新增/替换素材、未改字体；未打包/上传。最终观感待用户真机验收。
- [遗留] 纯描边切片、进度线尾段虚线、未到格小锁、标题两侧花纹仍待设计素材。

## 2026-12-18　[引擎/UI] 签到七格补细框 + 图标仅未到态变灰
- [诉求] 真机反馈两点：① 七格之间无边框、和背景糊在一起，区分度不够，要补一个简单轻薄的框；② 可签/已领/可补签的格子图标都被染灰了，应只有"还没到"（Locked）的格图标变灰，其余保持亮白原色。
- [改动·Cici deepseek-flash]
  - 细框（`SignInCellView.cs`）：七格 plate 复用 `S_CardSel` Sliced 低 alpha 薄描边，按状态分档——Today `(0.82,0.96,1,0.26)`、Claimed `(0.62,0.78,0.78,0.14)`、Missed `(0.62,0.78,0.88,0.14)`、Locked `(0.45,0.52,0.58,0.10)`、Idle `(0.62,0.72,0.82,0.12)`；删除 `specialReward && state != Today → plateColor.a=0` 整体去透明逻辑，D7 魔方/皮肤格按自身状态套对应细框。
  - 图标规则：Today/Claimed/Missed/Idle 一律 `IconClear (1,1,1,1)` 亮白，移除不再用的 `IconMissed`/`IconClaimed` 灰常量；仅 Locked 保留 `IconLocked (0.34,0.40,0.46,0.28)` 暗灰。
  - `SignInPanel.MakeCell` plate 初始色改 `(0.62,0.72,0.82,0.12)`，保证烘焙 Prefab 七格初始带细框。
  - 文字颜色、glow 显隐规则保持上一轮口径未动；重跑菜单 `SleepBug/UI/重新生成/签到 Content` 烘焙 `SignInContent.prefab`。
- [验证] Assembly-CSharp 0 error（8 条既有 CS0649 warning 保留）；Editor 0 warning / 0 error；菜单生成 `[SignInContent] 已生成`，7 个 Plate 均 `S_CardSel` Sliced、初始细框色；未进 Play、未截图。
- [范围] 未改 Service/State/Config 数值与规则、领取/补签/断签/补授、反作弊、排行账本、广告封装、音频；未新增/替换素材、未改字体；未打包/上传。最终观感待用户真机验收。
- [遗留] 纯描边切片（S_CardSel 填充与描边同 alpha 无法分离）、进度线尾段虚线、未到格小锁、标题两侧花纹仍待设计素材。

## 2026-12-18　[引擎/调试] 恢复左上角调试 HUD：注入 SLEEPBUG_DEV 宏并验证挂载
- [诉求] 左上角调试面板（含「重置本轮签到」按钮）不见了，需要恢复才能进游戏测试签到前后对比。
- [通道核实] 历史记的「6500 端口未监听」系端口号记错：unity-mcp 桥默认 **6400**（`com.coplaydev.unity-mcp` 本地包，PortManager.DefaultPort=6400），当前为 Unity 主进程 PID 24572 监听；CC 侧 `~/.claude.json` 已挂 `unityMCP`（uvx mcpforunityserver，stdio → 6400）。GCU 桌面附着 DX11 窗口仍 20s timeout 不可用，走 MCP 通道。
- [改动·Cici deepseek-flash]
  - 经 `mcp__unityMCP__execute_menu_item` 执行菜单 `SleepBug/调试/注入 SLEEPBUG_DEV`；`execute_code` 读回 WebGL 组宏 = `[SLEEPBUG_DEV]`、Standalone 为空；`ProjectSettings.asset` 已落盘 `WebGL: SLEEPBUG_DEV`；Console 0 error（1 条第三方微信小游戏包 CS0414 warning 无关）。
  - 进 Play 验证：根对象 `SleepBugDebugHud` 存在且激活，左上按钮 `SleepBugDebugHud/Btn_调试` 激活 `anchoredPos=(8,-8)`，Canvas sortingOrder=130，Panel 默认收起（正常初始态，未点按钮）；运行态 0 error；验证后退出 Play，回编辑态 idle。
- [备注] 进 Play 时 Unity 窗口无 OS 焦点、游戏停在 frame 1；CC 仅在运行时内存置 `Application.runInBackground=true`（退出 Play 即失效，未写回 ProjectSettings）。宏为会话/工程调试开关，正式导出流程会自动移除 SLEEPBUG_DEV。
- [范围] 未改业务脚本/签到排行补签反作弊逻辑/广告位/音频/素材/数值；未另起 batchmode Unity；未点任何调试按钮、未改存档。

## 2026-12-18　[引擎/美术] 海龟 Turtle 恢复上架（Shelved 翻 false）
- [诉求] 海龟角色新素材做好回导引擎后，把之前临时下架的海龟恢复显示。
- [资源就位] `Resources/Characters/Turtle/` 五段 anim（Idle/Idle2/Idle3/Up/Charge）+ controller + prefab + M_TurtleLit/M_TurtleGel 材质齐全；18 骨同名同层级、1 skinCluster、五段 30fps、头朝局部 +X 正脸朝玩家。
- [改动·Cici deepseek-flash] `MorphShop.cs` Turtle 条目 `Shelved=true→false`，同步文件头注释；其余字段保留：`ScaleMul=1.95f`、`Cost=0`、`RequiresWonder=""`、`UseGel=false`、Prefab/Controller/Clip 路径不变；其余六形态与 FindIndex/IsReleased/TrialPool/DebugUnlockAll/装备回退通用逻辑未动（内部按 Shelved 标记自动放开）。
- [验证] Assembly-CSharp 0 error（既有无关 warning 保留）；未进 Play、未截图。
- [待拍板] ① 大小 ScaleMul=1.95 偏大（运行蒙皮约螃蟹 2.35 倍）：建议对齐螃蟹 0.83 蒙皮/0.65 Renderer、对齐水母 0.46–0.52，待定；② Charge 2.1s（63 帧）是否压回 1s 需回 Maya 调曲线；③ Cost=0 是否改水滴购买价未定。
- [范围] 未改签到/排行/补签/反作弊/广告/音频/素材；未删资源。

## 2026-12-18　[引擎/美术] 海龟 ScaleMul 缩小 50%
- [改动·Cici deepseek-flash] `MorphShop.cs` Turtle `ScaleMul 1.95f→0.975f`（线性尺寸减半）；Shelved=false、Cost=0、RequiresWonder、UseGel、Prefab/Clip 路径及其余六形态未动。
- [验证] Assembly-CSharp 0 error（既有 CS0649 warning 保留）；未进 Play、未截图。
- [待拍板] 大小若仍不合适再按参照物（螃蟹/水母）调；Charge 2.1s 是否压回 1s、Cost 水滴定价仍待定。

## 2026-12-18　[引擎/美术] 海龟 ScaleMul 在 0.975 基础上再缩 20%
- [改动·Cici deepseek-flash] `MorphShop.cs` Turtle `ScaleMul 0.975f→0.78f`（×0.8）；其余字段、六形态与通用逻辑未动。
- [验证] Assembly-CSharp 0 error（既有 CS0649 warning 保留）；未进 Play、未截图。累计缩放：1.95 → 0.975 → 0.78。

## 2026-12-18　[引擎/美术] 海龟最新 basecolor 贴图覆盖进引擎
- [诉求] 源目录 `3D文件\海龟角色` 更新了贴图，需接入引擎。
- [勘查] 新图 `Material_tripo_node_08dce58c-..._Base_color.png`（1024×1024，MD5 b27517c5…，12/18 23:25）；引擎旧图 `Art/Characters/Turtle/Turtle_Base_color.png`（1024²，MD5 f9979206…，17:44）；两材质 `M_TurtleLit/M_TurtleGel` 的 `_BaseMap` 共用 GUID `8adc7bc66892c4e4fa79e31b56429cd7`。目录内 Arcane 四视图/微信图片/fbm jpg 均为参考图，未采用。
- [改动·Cici deepseek-flash] 旧版备份 `Art/Characters/Turtle/_backup/Turtle_Base_color_旧版.png`；新 PNG 覆盖同名 `Turtle_Base_color.png`，原 `.meta` 不动（GUID/导入设置沿用：textureType 0、enableMipMap 1、sRGB 1、非 Sprite、WebGL 默认压缩）。
- [验证] 覆盖后引擎贴图 MD5 与源新图一致（b27517c5…）；meta MD5 前后未变；两材质 baseMap 仍指向该 GUID、未缺失；Console 0 error。refresh_unity 响应超时但 manage_asset 确认资产已重导入（lastWriteTime 更新）。
- [范围] 未动 FBX/五段 anim/controller/prefab/Avatar/ScaleMul/上架状态/其他形态；未进 Play、未截图。若 Unity 窗口未刷新到新像素，切回编辑器焦点触发一次重导入即可。

## 2026-12-18　[美术/Maya] 寄居蟹 JJX 角色模型与骨骼命名规范化
- [诉求] 新角色寄居蟹（代号 JJX）入项目，先按项目规范把模型节点名、骨骼名整理干净，之后再谈动画。
- [现状] `JJX.mb` 为 Tripo 自动产物：网格 `polySurface1/3/4/…/11`、骨骼 `joint1–joint30` 平铺无语义、材质 `tripo_node_f9a637e7-…`、另有多余相机 `persp1` 与一份重复几何 `transform1`。
- [做法·Maya headless 通道 C]
  - 部位识别：自写等轴测 z-buffer 渲染（Maya 2027 内置渲染/playblast 全线不可用）出 3/4 侧/正四视角与骨骼红点叠加图，肉眼确认 10 分件身份，30 根 joint 全部落在模型表层，骨架与几何对齐。
  - 网格 `JJX_body` 下 11 件：`JJX_shell`（罐头壳）、`JJX_head`（头胸甲）、`JJX_claw_L/_R`（双螯）、`JJX_eye_L/_R`、`JJX_leg_L_front/_L_back/_R_front/_R_back`（四腿）、`JJX_body_merged`（原 `transform1`，与 10 分件轮廓完全重合的重复几何，仅改名未处置）；shape 统一跟随 transform 命名 `*Shape`。
  - 骨骼 `JJX_char → JJX_jnt_root → JJX_jnt_body → {JJX_jnt_head, JJX_jnt_hip, JJX_jnt_shell_01→_02}`；hip 下挂 4 条腿链（各 3 节 `_01/_02/_03`）与 2 条螯链（各 6 节 `_01.._06`，`_02` 处分叉为两个钳指：`_03→_04` 与 `_05→_06`），左右完全对称。
  - 材质 `M_JJX` / `M_JJX_SG`。改名前后对比验证：30 根骨骼父子关系与改名前世界坐标一致，无错位。
- [验证] 改名脚本二次修正后 shape 全部成功、失败 0 条；`joint_count=30`、`mesh_count=10`；重渲染 `jjx_render/jjx_named_34.png` 确认分件着色与骨骼点对位正常。
- [备份] 改名前原始文件存 agent workspace `jjx_bak/JJX.mb`（437484 字节），可回滚。
- [遗留] ① `JJX_body_merged` 重复几何待定（删/隐藏/保留）；② `persp1` 多余相机待定；③ **场景无任何 skinCluster，骨骼无权重，当前无法出动画**，是否建蒙皮待用户拍板。
- [范围] 仅改名，未改几何、未改材质参数、未做蒙皮、未导出 FBX、未进引擎。

## 2026-12-19　[引擎/美术] 海龟新 Maya 动画回导引擎并重建上架资源
- [诉求] 海龟角色 Maya 动画源文件（6 个 .mb）已更新，需把新动画接入引擎；模型/贴图上一轮已进引擎，本轮只更新动画与绑定骨架。
- [勘查] 源目录 `3D文件\海龟角色`：`Haiguai.mb`（主场景/绑定/蒙皮，无动画，film 24fps）+ 五段动作 `Haiguai_{Idle,Idle2,Idle3,Charge,Up}.mb`（ntsc 30fps，带 `Haiguai:` 命名空间）。18 骨 `joint1..joint18`，层级根 `joint4`；模型 1653 顶点 / 3238 三角面 / 1 skinCluster / UV map1 / 无 blendshape；五段动作各 180 条 animCurve。帧范围：Idle/Idle2/Idle3 0–90（3.0s 循环）、Up 0–60（2.0s）、Charge 0–63（2.1s，残留尾巴）。动作场景模型几何与主场景顶点/面数一致。引擎旧 `.anim` 绑定路径即 `joint4/joint3/...`，骨骼名与层级逐条吻合，无需改名。
- [做法·Maya headless 通道 C] 用 `mx_run` + `mx_pipeline` 的 `unity_anim` 预设（骨骼+蒙皮+动画烘焙、cm、Y-up、30fps、材质不导）：先解开 `Haiguai` 命名空间使骨骼落裸名，按各场景实际末帧烘焙，导出五段 FBX 到临时目录 `_turtle_work/export_fbx/`；旧五段 FBX 连同 `.meta` 备份到 `_backup/fbx_20261218/`。随后派 Cici（deepseek-flash）覆盖五段新 FBX（原 `.meta` GUID 保留不动），经 unityMCP refresh 后跑菜单 `SleepBug/角色/上架/Turtle 海龟`（`TurtleTool.SetupAll`）重建 `TurtleAvatar.asset`、五段 `.anim`、`Turtle.controller`、`Turtle.prefab`。
- [验证] 重建后五段 `frameRate=30`、180 曲线：Idle/Idle2/Idle3 `3.00s/loop=true`，Up `2.00s/loop=false`，Charge `2.10s/loop=false`；Avatar 18 骨有效；prefab Animator 挂该 Avatar + `Turtle.controller`，SkinnedMeshRenderer 1 个、bones=18、材质 `M_TurtleLit`；`_BaseMap` 指向新 `Turtle_Base_color.png`（GUID `8adc7bc6…`）；Console error 0（既有 warning 保留）。未进 Play、未截图。
- [遗留/待拍板]
  ① **Charge 后段近乎静止**：源 `Haiguai_Charge.mb` 179 条曲线末关键帧只到 1.00s（帧 30），仅 `joint1` 旋转 X 通道带到 2.10s（帧 63）；CC 为让 Unity clip 不被默认截到 1s，在目标 `Turtle_Charge.fbx` 二进制内给 179 条曲线补了 2.1s 常量末值 key、并把 TimeSpanStop/LocalTime 同步到 2.1s（源导出目录未改）。真机若见 Charge「前段冲刺、后 1.1s 僵住」，需回 Maya 清理 30–63 帧曲线压回 1s。
  ② 大小 `ScaleMul=0.78f` 真机观感待验收；③ `Cost=0` 水滴定价未定；④ 覆盖 FBX 后主 `.fbx.meta` 由 Unity 重新导入生成新 GUID（与 `_backup/fbx_20261218/` 内旧 meta 各不相同，实测无重复 GUID 冲突）；备份目录旧 FBX/PNG 仅作回退参考，不参与运行时。
- [范围] 未改 `MorphShop.cs`（ScaleMul=0.78、Shelved=false 保持现状）、未改 `TurtleTool.cs`、未动其他角色资源/代码、未删备份目录。实机外观/大小/手感由用户自己验收。

## 2026-12-19　[引擎/美术] 海龟朝向加专属偏航偏移 YawOffset（右转 90°）
- [诉求] 真机/引擎内海龟朝向与正脸偏差约 90°，要求「向右转 90°」。
- [勘查] 运行时所有形态由 `JellyViewController` 统一把根节点设为全局常量 `FaceYaw=90f`（Spawn/Idle/Charge 每帧写回），prefab 根旋转会被代码覆盖；`MorphShop.Form` 原本无朝向字段；海龟 prefab 根直挂模型与根骨骼、中间无轴转节点；水母/螃蟹/章鱼等在该基准下显示正常，偏差属海龟模型自身朝向，不能改全局 FaceYaw（否则其他角色全部跟着转）。
- [方案·Cici 模型] ① `MorphShop.cs`：`Form` 结构体在 `ScaleMul` 后新增 `public float YawOffset;`（相对全局 FaceYaw 的额外绕 Y 偏航，度，默认 0）；仅海龟条目填 `YawOffset = 90f`，其他形态不显式赋值。② `JellyViewController.cs`：引入 `BaseYaw => FaceYaw + (Id 非空 ? _form.YawOffset : 0f)`；Spawn 初值与 Idle 平滑回收基准改用 `BaseYaw`；Charge/Idle 每帧写回沿用 `yawDegrees`（起算已含偏移）；起算/记录 eulerAngles.y、绕 Z 歪头逻辑不动。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，既有 CS0649/CS0414 等 warning 原样保留；回读核对：字段仅海龟赋值 90f，BaseYaw 各写回点正确，其他形态 YawOffset=0 时 BaseYaw 恒等于 FaceYaw（回归无影响）；未改 FaceYaw 常量、未碰 prefab/FBX/Avatar/anim/材质。未进 Play、未截图。
- [遗留/待验收] 初值 +90 为真机先落方向；若海龟背对或朝反方向，只需把海龟条目 `YawOffset` 改成 `-90f`（一行数值，无需改代码逻辑）。实机朝向由用户在引擎/游戏内验收。
- [范围] 仅改 `Assets/Scripts/Core/MorphShop.cs`、`Assets/Scripts/View/JellyViewController.cs`；未动其他形态配置、未改 ScaleMul/UseGel/Cost 等海龟其他字段、未新增菜单/调试按钮。CC 侧记录见 `SleepBug_unity/Docs/工程工作记录.md`。

## 2026-12-19　[引擎/美术] 海龟偏航翻号 90f → -90f（向左 90°）
- [诉求] 真机验收上一轮 +90° 方向做反，要求改为向左 90°。
- [改动·Cici 模型] 仅 `Assets/Scripts/Core/MorphShop.cs` 海龟条目（`Id="Turtle"`）`YawOffset` 由 `90f` 改为 `-90f`；`JellyViewController.cs` 的 `BaseYaw` 逻辑复用不动，`FaceYaw` 常量、其他形态配置及所有资源未改。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，既有 CS0649 等 warning 原样保留；回读确认落盘值 `-90f`。未进 Play、未截图。
- [遗留/待验收] 真机朝向由用户在游戏内复验；若仍有偏差，再按同口径调整该数值。

## 2026-12-19　[引擎/策划] 签到两周期 D7 皮肤：周期1 海龟 / 周期2 魔方
- [诉求] 海龟与魔方模型均已进引擎；新规则首周第 7 天送海龟、次周第 7 天送魔方；14 天以后（周期 3+）奖励暂不定义，先把当前 14 天的玩家追求目标配好。
- [勘查] 签到为 7 天一周期，`SignInRewardConfig` 用 `Day7SkinFormIdsByCycle[周期-1]` 配置位按周期覆盖 D7 皮肤；D7 默认档为 Mofang，`ResolveTier(day, cycleIndex)` 解析；面板只渲染当前周期 7 格，按当前 cycle 取档位；`Mofang` 为 IsGift 只送不卖，`Turtle` 当前 IsGift=false、Cost=0、Shelved=false（正常上架）。
- [改动·Cici 模型] 仅 `Assets/Scripts/Core/SignInRewardConfig.cs`：① 配置位 `[0]="Turtle"`（周期1 小海龟）、`[1]="Mofang"`（周期2 深海魔方），`[2..7]` 留空；② `ResolveTier` D7 覆盖 FormId 时，经 `MorphShop.Find` 命中后同步把 `CellLabel`/`RewardName` 刷成形态名，避免海龟格/反馈错挂「深海魔方」文案。D1–D6 水滴档位、`RuleVersion=2`、IsGift、面板图标、授予补偿逻辑均未动。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，既有 CS0649 等 warning 保留；周期1 D7 解析 Turtle（名「小海龟」）、周期2 D7 解析 Mofang（名「深海魔方」）；文案不错配；周期 3+ 维持兜底。未进 Play、未截图。
- [遗留/待拍板]
  ① 周期 3+（第 15 天起）D7 现兜底回落魔方（幂等不重复解锁），是否改成占位待定，等后续定；
  ② 海龟当前未标 IsGift，商城/试用池仍可见；是否像魔方一样只送不卖，待拍板；
  ③ 海龟签到格图标暂用 `S_IconSkinPlaceholder` 问号占位（仅魔方有专属图标 S_IconMofang），海龟专属 2D 图标待美术补；
  ④ `SignInPanel` 解锁引导弹窗标题/正文硬编码「深海魔方」，但 `ShowMofangGuide` 仅对 Mofang 置 true，周期1 海龟不弹引导，暂无错配；后续若给海龟做引导需单独放开面板。
- [范围] 未递增 RuleVersion（避免清老玩家签到进度）；未改 MorphShop 售卖/上下架标记、未改水滴数量、未动面板与资源。真机奖励与文案由用户在游戏内验收。

## 2026-12-19　[引擎/策划] 签到收尾：周期3+ 兜底水珠 / 只送不卖 / 去引导窗 / 魔方占位图标 + 包体排查
- [诉求] 周期1 D7 海龟、周期2 D7 魔方落地后收尾：周期3+（第15天起）D7 改水珠兜底；两皮肤只送不卖；去掉新手解锁引导窗；图鉴先放白色占位图标；本轮不出包，版本内先看，并排查包体与版本遗留问题。
- [勘查] ① `SignInRewardConfig.ResolveTier` D7 空配置位原回落默认魔方档；`MorphShop` 中 Mofang 已 `IsGift=true`、Turtle 未设（默认 false）；`SignInService.GrantTier` 仅对 Mofang 首次置 `ShowMofangGuide`；`SignInPanel` 两处领取/补签回调触发引导窗，`ShowMofangGuide/MakeGuideButton/DestroyMofangGuide` 为专属代码。② 图鉴 Bio 图标走 `MorphShopPanel.BioIconPath` → `Resources/UI/Codex/T_CodexBio_*`（200×200）；Mofang 缺图回退 Locked 问号，Turtle 已有白底卡通立绘。③ 排行榜 `RankBridge` 三指标（深度/水滴/清理）日/周/月窗口写微信开放数据域 KV；签到水滴计入 cleanupTotal 后自然进水滴榜，皮肤授予不进榜。④ 签到埋点 `SleepBugTrack.TrackEvent`（signin_success / tier_claim / makeup / cycle_complete，带 day/type/amount/cycle）经 DN SDK 上报 DataNexus。
- [改动·Cici 模型 deepseek-flash] 两轮 CC：
  - `SignInRewardConfig.cs`：新增 `CycleFallbackDrops=350`；D7 空配置位解析为 Drops（Amount=350、FormId=""、文案「水滴 ×350」），不再回落默认魔方档；`RuleVersion` 保持 2 不递增。
  - `MorphShop.cs`：Turtle 条目补 `IsGift=true`（Mofang 原已 true 未动）；TryBuy/TrialPool 原即跳过 IsGift，海龟现已不可购买、不进广告试用池。
  - `SignInService.cs`：删除 `res.ShowMofangGuide=...` 置位（字段保留不再置 true）；`ReconcileOnBoot` 魔方启动补偿未动。
  - `SignInPanel.cs`：移除两处引导触发；删除 `ShowMofangGuide()/MakeGuideButton()/DestroyMofangGuide()` 与 `_mofangGuideOverlay` 字段及 OnDestroy/OnHidden 调用；共用 MakeLabel/ResolveOverlayParent/Stretch 保留。
  - `MorphShopPanel.cs`：`BioIconPath` 加 `case "Mofang": return "UI/Codex/T_CodexBio_Mofang";`。
- [占位图·主 Agent] 生成 `Resources/UI/Codex/T_CodexBio_Mofang.png`（200×200 近白圆角占位，透明底）及配套 `.meta`（复制图鉴模板导入设置、换新 GUID/spriteID）；海龟现有图鉴立绘保留未覆盖。签到格海龟仍用 `S_IconSkinPlaceholder` 问号占位。
- [验证] 两轮 `dotnet build Assembly-CSharp.csproj` 均 0 error，8 条既有 CS0649 warning 保留、无新增；回读核对：周期1 D7 Turtle、周期2 D7 Mofang 皮肤文案/授予不变，周期3+ D7 解析 Drops×350；领取两皮肤均不弹引导窗；Turtle/Mofang IsGift=true。CC 侧记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [包体排查·静态勘查]
  - 线上 `minigame` 19.9MB：首包根约 0.6MB，分包 `wasmcode` 4.7MB、`data-package` 13.98MB（.br 资源包）。
  - Resources 非 meta 334.15MB，其中 Characters 326.09MB（动画是绝对大头）。未压缩→br 压缩比约 4.2%。
  - 动画曲线数（健康参照 Crown_Idle 61 曲线）：Turtle 288、Zhangyu 908、Pangxie 940——螃蟹/章鱼曲线仍爆炸，是包体优化头号目标，需回 Maya 清理冗余曲线/骨骼。
  - 单角色 Resources：Crown 15.65（健康）、Mofang 19.83、Turtle 28.76、ShuiMu 32.93、Cannonball 39.34、Zhangyu 84.13、Pangxie 103.70。按 br 压缩比线性外推：新增 5 个 Crown 级健康皮肤，data-package 约 13.98→17.25MB（增量约 3.27MB）；若按 Turtle/Mofang 中等口径单角色约 +0.8~1.2MB。
  - Audio 4.2MB（Amb 2.96MB 10 个 mp3；Sfx 1.24MB，含 15 个未压缩 wav 1.21MB，可转 ogg/mp3 小幅瘦身）。`Art/_ShelvedThisBuild` 40.1MB 非 Resources，不进包。
- [遗留/待拍板]
  ① 周期3+ 兜底水珠 350 为默认值，可调；
  ② 海龟图鉴立绘保留未换占位，海龟专属签到格 2D 图标待美术补；后续若统一换正式图鉴样式，海龟/魔方一并替换；
  ③ 螃蟹/章鱼动画曲线爆炸待回 Maya 清理（#239 未清干净）；
  ④ 海龟 Charge 后段近静止、ScaleMul=0.78 真机观感待验收，Cost=0 水滴定价未定；
  ⑤ 三个下架角色 Chrysaora/MoonJellyfish_01/PacificSeaNettle 资源在 `Art/_ShelvedThisBuild`，Resources 空目录未实装；
  ⑥ 签到分析维度当前未带连续签到天数/累计签到天数/是否已拥有皮肤，如需在平台侧看这些维度，可在 TrackEvent payload 补 streak/owned 字段（可选增强，不影响逻辑）。
- [范围] 未递增 RuleVersion；未动魔方启动补偿对账、广告位、排行榜、其他角色与动画/贴图资源；未出包。实机奖励/文案/外观由用户在游戏内验收。

## 2026-12-19　签到埋点补连续天数 + 清理榜改点击次数 + 周期改日/周/总榜 + 兜底水珠 300 + 签到格占位图

- [诉求] ① 签到成功/补签都要上报平台；② 清理榜口径从水滴总量改为垃圾点击次数（与图鉴遇见次数同源）；③ 周期由 日/周/月 改为 日/周/总榜（月榜位置换成生涯总榜）；④ 兜底水珠默认值 350→300；⑤ 签到格海龟/魔方都先用白色占位图（不用问号、不用魔方专属立绘）。本轮不出包，版本内先看。
- [勘查] ① `SignInService.GrantTier` 事件 signin_success / signin_makeup / signin_tier_claim / signin_cycle_complete / signin_broken，经 `SleepBugTrack.TrackEvent` → WX CallJSFunction 上报 DN；payload 原含 reason/day/reward_type/amount/cycle，缺连续天数。② `RankBridge.GetMyValues` Cleanup 分支原用 `save.CleanupTotal`（水滴总量）；图鉴计数 `SleepBugSave.TotalTrashMeets()` = trashBottle/Can/Bag/Drift 四类遇见次数合计，点击一个垃圾由 `TrashSpawner` 调 `NotifyTrashCollected(Kind)` +1。③ `RankPeriod` 原 Day/Week/Month，`PeriodKey` day/week/month；RankPanel Tab 文案「日/周/月」、标签「日榜/周榜/月榜」。④ `SignInRewardConfig.CycleFallbackDrops=350`。⑤ `SignInCellView.ResolveIconResource`：Drops→S_DropDot；Mofang→S_IconMofang；其余→S_IconSkinPlaceholder（问号）。
- [改动·Cici 模型 deepseek-flash] 两轮 CC：
  - `SignInRewardConfig.cs`：`CycleFallbackDrops` 350→**300**；「水滴 ×300」随常量拼接；`RuleVersion` 保持 2 不递增。
  - `SleepBugTrack.cs`（必要最小改动，任务书外单列）：`TrackEvent` 新增可选 `int streak = 0`，`EventPayload`/payload 同步加字段；`SignInService` 五个事件均传入 `st.consecutiveDays`。事件名、上报通道不变。
  - `RankBridge.cs`：`RankDayEntry` 加 `meetsGain`/`meetsBaseline`；采样按 `TotalTrashMeets()` 基线差值累加，跨日/回档重置，单次增量裁剪 50/s、单日上限 100000；`ReconcileLedgerWithSave` 对齐今日账本。`GetMyValues(Cleanup)`：日=当日 meetsGain、周=本周合计、总=生涯 TotalTrashMeets()；深度/水滴逻辑未动。`RankPeriod.Month` 改名 `Total=2`，`PeriodKey` 返回 `"total"`；上传 stats 保留 `month` 并新增 `total`。
  - `RankPanel.cs`：第三 Tab 文案「月」→「总」；标签「月榜」→「总榜」；Stub 清理示例分 24/150/1800。
  - `SignInCellView.cs`：新增 `IconSkinSlotRes="S_IconSkinSlot"`；`ResolveIconResource`  Drops→水滴，其余皮肤格一律占位图；原 `IconMofangRes`/`IconSkinPlaceholderRes` 常量无引用已删。
- [占位图·主 Agent] 生成 `Resources/UI/S_IconSkinSlot.png`（256×256 近白圆角块，透明底）+ `.meta`（复制 S_IconSkinPlaceholder 模板导入设置、换新 GUID `cf9596989c044a5fb2687f864836e546`/spriteID，已核验唯一无冲突）。
- [验证] 两轮 `dotnet build Assembly-CSharp.csproj` 均 0 error，8 条既有 CS0649 warning 保留、无新增。CC 侧记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [口径说明/遗留] ① 日/周清理次数为上线后新账本累计，历史 meets 不回填日账本；总榜用生涯累计不受影响。② 开放数据域 stats 同时保留 month 键并新增 total，避免旧模板读不到。③ 海龟/魔方签到格图标与图鉴占位图后续由美术统一替换；海龟 Charge 后段近静止、ScaleMul=0.78 真机观感、Cost=0 定价仍待验收拍板。④ 未决：签到埋点是否再加累计签到天数字段（当前仅 streak 连续天数）。
- [范围] 未递增 RuleVersion；未动图鉴计数通道、水滴/深度榜、广告位、皮肤授予与补偿对账；未出包。实机奖励/文案/外观/榜单由用户在游戏内验收。



## 2026-12-19　[美术/UI] 图鉴遮罩图标：海龟正式版替换占位剪影
- [诉求] 参考 Codex 遮罩图标（Pangxie 螃蟹、Crown 水母）的既有效果，设计一张海龟图标。
- [现状] `Assets/Resources/UI/Codex/Masks/T_CodexMask_Turtle.png` 原为 4290 字节的粗白剪影占位（无外框、无刻线、RGBA 二值），与同目录 Cannonball / Crown / Pangxie / ShuiMu / Zhangyu 风格不统一。
- [既有规范] 512×512、纯黑底、白色实心主体 + 黑色镂空刻线、P 模式 256 色带抗锯齿；外框统一为四角内凹弧线塔框 + 上下左右四向小菱形尖饰。
- [做法]
  - 以 Pangxie + Crown 双参考锚定外框与版画质感，生成中心主体；正面对称构图与系列保持同一视觉范式（Pangxie 与 Crown 均正对称居中）。
  - 造型走卡通比例：圆头放大至壳宽约 1/3、大圆眼点、前鳍短宽圆钝、后鳍更小、短圆尾尖；壳内黑刻线画盾片（中列五块圆角六边形 + 两侧肋盾 + 外圈缘盾 + 壳缘平行内膜线）。
  - 后处理归一化：LANCZOS 缩至 512×512，色阶 42/214 拉纯黑纯白（保底纯黑、白线纯白、边缘留抗锯齿），转 P 模式 ADAPTIVE 256 色，与既有资源同规格。
- [验证] 成品 512×512 P 模式，灰度分布 白 17.6% / 黑 79.0% / 中间调 3.4%（同目录 Pangxie 为 12.9/77.9/9.2、Crown 为 9.0/76.0/15.1，量级一致）；外框与 Pangxie/Crown 逐边比对一致；无灰度渐变、无网点、无阴影。
- [交付] 覆盖 `T_CodexMask_Turtle.png`（4290 → 19836 字节），`.meta` 未改动沿用原 GUID 与导入设置，Unity 重开自动重导入。
- [备份] 原占位图存 agent workspace `codex_icon/T_CodexMask_Turtle.placeholder.png`；斜向动态版备选存 `codex_icon/T_CodexMask_Turtle_B.png`（未入项目）。
- [范围] 仅替换单张图标，未改 UI 布局、未改图鉴配置表、未动其他图标、未进引擎验收。

## 2026-12-19　[美术/UI] 图鉴遮罩图标：新增三阶魔方 Mofang
- [诉求] 参照 Codex 遮罩图标既有效果（Pangxie / Crown / Turtle），设计一张魔方图标。
- [现状] `Codex/Masks` 下原无 Mofang；`Codex/T_CodexBio_Mofang.png` 为 897 字节空白圆角方块占位。
- [规范] 与同目录一致：512×512、P 模式 256 色、纯黑底、白色实心主体 + 黑色镂空刻线、四角内凹弧线塔框 + 四向菱形尖饰。
- [做法]
  - 双参考：Pangxie 锚定外框与版画质感，`3D文件/Mofang/Mofang_preview_01.png` 锚定三阶魔方几何与 3/4 俯视角度。
  - 造型：27 个白色圆角小方块，块间纯黑凹槽缝线横竖贯穿构成完整九宫格，每格右下角一道短黑弧线做倒角厚度，外轮廓包一圈黑描边。
  - 后处理同 Turtle：LANCZOS 缩 512、色阶 42/214 拉纯黑白、转 P 模式 ADAPTIVE 256 色。
- [验证] 连通域计数核对格数（阈值 128、最小面积 400）：白格 27 个，其中顶面 9（面积 5986–7082）、左面 9（9424–10971）、右面 9（9894–11746），三面各 3×3 无多格缺格；灰度分布 白 18.6% / 黑 77.7% / 中间调 3.7%；缩至 256（导入上限 maxTextureSize）后九宫格仍可数清。
- [交付] 新增 `Codex/Masks/T_CodexMask_Mofang.png`（21712 字节）+ `.meta`（guid `4fff19cee1a74549a72206548b3f9a02`，导入设置复制自 Pangxie：textureType 0 / maxTextureSize 256 / Clamp / 无 mipmap / 无 sRGB）。
- [备份] 高透视备选版存 agent workspace `codex_icon/T_CodexMask_Mofang_B.png`（未入项目）。
- [遗留] `T_CodexBio_Mofang.png` 仍是 897 字节空白占位，Bio 图尚未制作；代码侧暂未检索到 `T_CodexMask` 字符串引用，接线待确认。
- [范围] 仅新增单张图标与 meta，未改 UI 布局、未改图鉴配置表、未动其他图标、未进引擎验收。

## 2026-12-19　角色动画体积/曲线冗余现状复查（静态勘查，未改代码）

- [诉求] 复查当前工程各生物动画是否还存在之前"体积特别大"的问题，定位异常角色。
- [勘查口径] 逐角色解析 `.anim`：曲线通道数（`- curve:` 绑定）、关键帧总数（`- serializedVersion: 3`）、anim 解压文本体积、采样率/时长；对照健康基准 Crown。
- [实测结果（解压 anim 体积 / 通道 / 关键帧，对照 Crown 基准 15.50MB / 61 通道 / 3.74 万关键帧）]
  - **Pangxie 螃蟹**：103.42MB / 168 通道 / 40.97 万关键帧 → 体积 6.67×、通道 2.75×、关键帧 10.96×，**爆炸级异常，当前包体动画头号大头**。动画时长 3.75–4.96s（其余角色 ≤3s），67 个骨骼节点逐帧打 pos+rot+scale，含静止骨骼曲线（单位四元数、slope 0）。
  - **Zhangyu 章鱼**：83.87MB / 163 通道 / 32.85 万关键帧 → 体积 5.41×、通道 2.67×、关键帧 8.79×，**爆炸级异常**。64 节点，30fps 逐帧。
  - Cannonball 炮口：39.19MB / 386 通道 / 14.94 万关键帧（2.53×），中等偏上；Idle2/Idle3 通道翻倍。
  - ShuiMu 水母：32.85MB / 264 通道 / 12.37 万关键帧（2.12×），中等偏上。
  - Turtle 海龟：28.72MB / 270 通道 / 11.46 万关键帧（1.85×），中等；18 节点。
  - Mofang 魔方：19.79MB / 221 通道 / 7.72 万关键帧（1.28×），接近健康。
  - Xia / BigFish：0.67 / 0.29MB，正常。
- [结论] 新做的海龟、魔方未再出现单角色几十 MB 的异常；**问题仍集中在螃蟹、章鱼两个老角色**，通道与关键帧双双超标，需回 Maya 清理冗余骨骼/静态曲线/降关键帧密度后再重新导出。
- [待拍板] 是否本轮安排螃蟹/章鱼动画瘦身（回 Maya 清冗余曲线→headless 导出 FBX→重建 Resources）；瘦身幅度与是否保留现有动作手感待用户定。本轮未改代码、未出包、未进 Play。


## 2026-12-19　[美术/UI] 图鉴遮罩图标：海龟与魔方改装饰符纹版
- [诉求] 海龟和魔方都要更强的装饰性线条设计，不要写实；海龟去掉眼睛嘴巴等五官，用装饰符纹替代；中间主体改，边框保持不变。
- [改动·海龟]
  - 去五官：头部改竖长饱满卵形，内部只用三道横向弧线分节，无眼睛、无瞳孔、无嘴、无鼻孔。
  - 壳纹符化：中心留正六边形，六条边分出六个盾区，每区填一瓣 S 形卷草旋涡；壳最外圈缘盾由细密回形小齿改为粗短矩形齿（约 24 个，等距）。
  - 鳍改装饰桨形，内部 4 道顺形平行线；尾部装饰三角。整体左右严格对称。
- [改动·魔方]
  - 保留 27 格与 3/4 俯视角度，每格内嵌一道直角内框形成框中框纹章纹样，内框与小格边距收紧。
  - 去掉上一版所有圆角软化与倒角短弧线，外轮廓改直边、三面交界棱线笔直，纯平面图案无高光无阴影。
- [验证]
  - 魔方格位程序核验：白区 54 个 = 27 环 + 27 芯；bbox 中心去重得 27 个格位，分面核对顶面 9（y 457–645）、左面 9（x 461–704）、右面 9（x 830–1074），三面各严格 3×3。
  - 海龟白区 45 个，无五官残留；灰度分布 白 15.0% / 黑 81.2% / 中间调 3.8%；魔方 18.4 / 77.1 / 4.5。
  - 缩至 256（导入 maxTextureSize 上限）复核：两图结构与九宫格均可辨。
- [交付] 覆盖 `T_CodexMask_Turtle.png`（19836 → 23140 字节）、`T_CodexMask_Mofang.png`（21712 → 25907 字节），两图 `.meta` 均未改动。
- [备份] 上一版（有眼海龟 / 圆角魔方）存 agent workspace `codex_icon/T_CodexMask_Turtle_old.png`、`T_CodexMask_Mofang_old.png`；中间候选 `turtle_v1/v2`、`mofang_v1/v2` 亦在同目录。
- [风险] 海龟壳缘盾齿在 256 导入尺寸下会糊成一条密度纹理带，若在意可再减齿数至 16 以下。
- [范围] 仅改两张图标与主体纹样，边框、其他图标、图鉴配置、UI 布局均未动，未进引擎验收。

## 2026-12-19　[美术/UI] 图鉴遮罩图标：海龟纹样精简约 50%
- [诉求] 魔方版通过；海龟版纹样过密，要求简化约 50%。
- [改动] 在保留「中心正六边形 + 六条放射分割线」骨架的前提下做减法：
  - 六个盾区里每区的 S 形卷草旋涡（原六瓣）→ 各留一道极简短弧，不再卷曲。
  - 壳外圈缘盾：24 个细密矩形齿 → 两道干净平行素线，完全不画齿。
  - 四片鳍：4 道平行线 → 2 道；头部：3 道横弧 → 2 道；尾：去掉装饰线只留素三角。
  - 线条整体加粗、间距拉开。
- [验证] 灰度分布 白 13.5% / 黑 83.7% / 中间调 2.8%（上一繁版为 15.0 / 81.2 / 3.8，线条量下降）；缩至 256（导入上限）复核：六边形、六条分割线、每区短弧、鳍中缝、头分节全部仍可辨认，无糊成条带的现象。
- [取舍依据] 试过保留缘盾短齿的两个中间版本（12 齿、24 齿），缩到 256 后齿全部消失只剩模糊边，故最终改为素线，用壳内短弧补回密度。
- [交付] 覆盖 `T_CodexMask_Turtle.png`（23140 → 18207 字节），`.meta` 未改动。
- [备份] 上一繁版存 agent workspace `codex_icon/T_CodexMask_Turtle_v3_fancy.png`；中间候选 `T_CodexMask_Turtle_turtle_s1.png`（留齿 50%）、`..._s2.png`（骨架 70%）同目录。
- [范围] 仅改海龟单张图标，魔方、边框、其他图标、图鉴配置均未动，未进引擎验收。

## 2026-12-19　四角色动画瘦身精简（螃蟹/章鱼/炮口/水母）进版本

- [诉求] 把螃蟹、章鱼、炮口、水母四个角色的动画优化瘦身，再进版本。
- [勘查] 复用 `_anim_slim_work/slim_anim.py`（#239 留档链路）：删与 prefab 静止姿态一致的静态通道、其余静态通道压成 1 关键帧、运动通道做误差有界 Hermite 减帧、清 editor curve 缓存。备份目录 `_anim_slim_work/backup/` 25 个原版 .anim，MD5 与工程一致（干净原版）。
- [执行] dry-run 解析全通过后正式写回 Resources；未改 .meta（GUID 保留）、未动 prefab/controller/材质/贴图。
- [瘦身结果（解压体积 / 关键帧，对照瘦身前）]
  - Pangxie 螃蟹：103.69MB → 3.89MB；关键帧 40.97 万 → 0.67 万；曲线 168 → 69~97/段。
  - Zhangyu 章鱼：84.12MB → 3.78MB；关键帧 32.85 万 → 0.64 万；曲线 163 → 75~93/段。
  - Cannonball 炮口：39.33MB → 3.42MB；关键帧 14.94 万 → 0.69 万；曲线 52~115 → 39~107/段。
  - ShuiMu 水母：32.93MB → 1.73MB；关键帧 12.37 万 → 0.28 万；曲线 36~78 → 31~72/段。
  - 四角色合计 anim 265.56MB → 12.34MB（4.65%）；总关键帧 21.78 万 → 6.27 万。
- [复核] `verify_anim.py` 独立比对 backup 原版 vs 工程瘦身版：ALL_OK=True；stop/start/name/sampleRate/loop/events 不变；删除曲线均为零斜率常量且匹配 rest；保留曲线最大连续误差 9.973e-05（容差 1e-4）；无重复绑定、无新增曲线。Crown 5 段未动原样保留。
- [遗留/待验收]
  ① Turtle（28.75MB / 11.46 万关键帧）、Mofang（19.83MB / 7.72 万）本轮未跑瘦身，后续如需可再走同一脚本；
  ② 动作手感/骨架表现由用户在引擎内实机验收；曲线减帧在误差容差内，若真机发现动作发飘再回 Maya 调；
  ③ 本轮未出包，WebGL 分包体积待下次出包反映；SLEEPBUG_DEV 调试宏出包前仍需关闭。
- [范围] 仅精简四角色 .anim 曲线数据；未改业务代码、未动其他角色与资源、未进 Play 截图、未出包。


## 2026-12-19　图鉴「魔方」卡片缺图修复（Bio 立绘 + 幻彩材质 + 代码映射）

- [诉求] 游戏内魔方在 Codex 图鉴里没有图标，用新做的魔方图标替换上去。
- [排查] 遮罩图 `T_CodexMask_Mofang.png` 早已就位、guid 正常；真正缺的是卡片主体彩色立绘 `Assets\Resources\UI\Codex\T_CodexBio_Mofang.png`——仅 897 字节的全透明空白占位。`MorphShopPanel.BioIconPath()` 已有 `case "Mofang"` 路径映射，`LoadCodexSprite` 先 Sprite 后 Texture2D 兜底，所以不是路径问题，就是图本身空白。
- [Bio 立绘] 以 `T_CodexBio_Turtle.png` 画风 + `3D文件/Mofang/Mofang_preview_01.png` 配色为双参考，生成白底卡通魔方；四角泛洪去白底（容差 20）抠透明，裁 bbox + 8% 边距缩至 200×200 RGBA，覆盖原占位图（52705 字节）。配色量化核验「黄 9 块 / 橙 9 块」符合 3×3×3 布色。原占位备份为 `codex_icon/T_CodexBio_Mofang.placeholder.png`。
- [连带修复 1] 幻彩材质缺失：`Assets\Resources\Materials\M_CodexHolo_Mofang.mat` 原本不存在（其余 7 个角色都有），`SleepBugShaders.Make()` 会静默回落成默认参数材质。已按 `M_CodexHolo_Turtle.mat` 为模板新建，`_MaskTex` 指向 Mofang 遮罩 guid `4fff19cee1a74549a72206548b3f9a02`，`_ColorA/B/C` 改为橙 `(0.96,0.5,0.19)` / 黄 `(0.98,0.85,0.38)` / 米白 `(1,0.95,0.82)`，`_GlowColor` 暖金 `(1,0.82,0.42,0.85)`；配套新建 `.mat.meta`（新 guid `6a2bc3a8ebd144ef8a5e783cb5a92219`）。
- [连带修复 2] 代码映射缺失：`SleepBugShaders.CodexHoloKey()` 的 switch 无 Mofang 分支，魔方卡片会走 `default → "Locked"`，错用锁形遮罩与灰暗配色。已在 `SleepBugShaders.cs` 第 105 行附近紧跟 `case "Turtle"` 之后补 `case "Mofang": return "Mofang";`（交 Claude Code 执行，全工程仅此一处定义，其他分支与 default 行为不变）。
- [范围] 仅动魔方图鉴卡片链路；未改尺寸/导入设置、未动其他角色资源、未出包。仍需 Unity 重新导入 + 回 Play 由用户实机验收。

## 2026-12-19　签到面板背景装饰小圆点移除（交 CC）

- [诉求] 去掉签到面板上红框标出的几颗背景装饰性小圆点（水泡形低 alpha 点缀）。
- [勘查] 面板 `BuildOrLoadContent` 优先实例化 `Resources/UI/Prefabs/SignInContent.prefab`，三颗点在 prefab 静态挂载；`SignInPanel.AddBackgroundDecor` 是 prefab 缺失时的 fallback 构建来源，同样生成 BgDotL1(-166,200)/BgDotR1(172,130)/BgDotL2(-140,330)。
- [改动·Cici deepseek-flash]
  - prefab：删除 BgDotL1/BgDotL2/BgDotR1 三个 GameObject 及各自 RectTransform/CanvasRenderer/Image（12 个 YAML 块）；父级 SignInContent RT（1999080443494637865）m_Children 由 19 → 16，其余子节点顺序不变。
  - 代码：`AddBackgroundDecor` 移除三处 AddDecorImage 调用；无引用的 dotColor/AddDecorImage 方法一并删除；空 AddBackgroundDecor 及调用点保留。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 保留；prefab 内 BgDot 字样与三个被删 RT fileID 均 0 残留，无悬空引用。CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [范围] 未动格子图标/配色/文案/进度条/奖励配置/埋点/排行榜；面板外观由用户进版本实机验收。

## 2026-12-19　签到格 D7 皮肤挂图鉴正式立绘（交 CC）

- [诉求] 把签到界面赠送皮肤格的图标从白色占位换成正式立绘。
- [勘查] 图鉴 Bio 立绘已就位：`UI/Codex/T_CodexBio_Turtle`（海龟）、`UI/Codex/T_CodexBio_Mofang`（魔方），meta 均为 Sprite（textureType 8 / spriteMode 1 / 透明底）；签到格 `SignInCellView.ResolveIconResource` 原按 Drops/皮肤统一回落占位。FormId：周期1 `"Turtle"`、周期2 `Mofang`、周期3+ 兜底 Drops 空串。图标节点 48×48、preserveAspect，可直接挂 200 立绘。
- [改动·Cici deepseek-flash] `SignInCellView.cs`：新增 `IconTurtleRes="Codex/T_CodexBio_Turtle"`、`IconMofangRes="Codex/T_CodexBio_Mofang"`；`ResolveIconResource` 优先级：Drops→水滴；formId=="Turtle"→海龟；==MofangFormId→魔方；其余回落 `IconSkinSlotRes` 占位。资源仍走 `UiSlices.Get`（前缀 UI/）。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 warning 保留；回读核对常量路径与映射顺序一致。CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [范围] 未动奖励配置/皮肤授予/埋点/排行榜/面板布局；立绘在签到格的大小与观感由用户进版本实机验收。

## 2026-12-19　排行榜面板 UI 与交互改造（交 CC）

- [诉求] 精简榜单面板文案与布局；周期 Tab 上移放大加选中下划线；指标 Tab 上移腾空间；点击我的卡定位自身排名；名次上限 99；未上榜占位；去底部水滴；清理榜按垃圾件数。
- [改动·Cici deepseek-flash]
  - `RankPanel.cs`：隐藏 myRankHint 旧提示与 milestoneText 里程碑行；周期 Tab 上移 14px、指标 Tab 上移 16px，ListFrame 上边距 128→112；Tab 字号 15→18；周期 Tab 挂下划线 Image，仅选中显示，`SetTabState` 同步控制；MyCard 挂 Button（保留音效），Stub 点击按自身行索引换算 `verticalNormalizedPosition` 定位；Stub 未上榜在原 myHint 位显示「没上榜」，已上榜留空；`ShowFooter=false`，移除 `RefreshFooterDrops()` 调用。
  - `RankContentView.cs`：`RankListMax` 30→99；新增 day/week/monthTabUnderline 与 myCardButton 引用字段。
  - `RankBridge.cs`：`UnitFor(Cleanup)` 单位「滴」→「件」（深度米/水滴滴不变）。
  - 子域 `open-data/index.js`：`RANK_LIST_MAX` 30→99；未上榜 footer 文案改「没上榜」。
- [技术边界] 真机好友列表在微信开放数据域 sharedCanvas 内，主域无法驱动子域滚动；点击我的卡的定位仅编辑器 Stub 生效，真机不做跨域滚动控制。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 保留；回读核对 RankListMax/UnitFor/ShowFooter/下划线字段/子域上限与文案一致。CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [范围] 未改签到/商城/存档/埋点事件名/其他面板；Tab 间距、下划线粗细、列表观感与真机手感由用户进版本实机验收。




## 2026-12-19　魔方徽章再简化：去掉格内嵌套小框

- [诉求] 魔方图标太细碎，每格里那圈小方框去掉，每格只保留一个黑框。
- [勘查] 二值化 + 8 邻接连通域分析，全图 49 个黑色连通域。确认 27 个格内小框均为独立细环：顶面 9 个 bbox 约 50×20（fill≈0.19）、左右面各 9 个 bbox 约 28×46（fill≈0.22）。格缝网络为单一大连通域（area 66400）与外框无关联。
- [做法] 不用重绘（原立方体与外框在 x 方向有重叠，几何硬对齐会露出旧线残端）；直接定位这 27 个连通域，逐像素置白。格缝、外框、四角装饰一律未动。
- [验证] 输出 512×512 P 模式 2 色（无中间调），白色占比 23.3%；缩至 256（导入上限）复核：27 格白块清晰、格缝连续、外框纹样完整。
- [交付] 覆盖 `Assets\Resources\UI\Codex\Masks\T_CodexMask_Mofang.png`（25907 → 4956 字节），`.meta` 未动，guid 仍为 `4fff19cee1a74549a72206548b3f9a02`，`M_CodexHolo_Mofang.mat` 的 `_MaskTex` 引用继续有效。
- [备份] 改前版本存 `codex_icon/T_CodexMask_Mofang_prev.png`。
- [范围] 仅改魔方徽章单张图；未动 bio 立绘、幻彩材质、代码与其他角色资源。

## 2026-12-19　榜单面板回修：去副标题 / Tab 上移 / 行高 7 人屏（交 CC）

- [诉求] 去掉「看好友浮到多深」副标题；日/周/总与深度/水滴/清理再上排给列表腾空间；行间距按单屏约 7 人；核对点击我的卡定位自身行是否已做。
- [改动·Cici deepseek-flash]
  - `RankPanel.cs`：`WireContent` 隐藏 `subtitleText`（清空文案 + `SetActive(false)`，保留引用）；布局常量上提：PeriodTabTopDesign 40→28、MetricTabTopDesign 76→64、ListTopDesign 112→100，Tab/列表间距 4px 不重叠，MyCard 位置高度不变；新增 `ResolveStubRowHeight`，行高按视口高 / 7 − 间距（4px）动态算，下限 40px，视口未就绪用 `_stubViewportHeightCache` 兜底；`MakeStubRow` 与 `ScrollToStubSelfRow` 共用该行高。
  - 子域 `render/styles/friendRank.js`：`itemH` 由 `listH/7.2` 改为 `listH/7`，行内文字/分隔线自适应。
- [定位核对] 上一轮已落地 `OnMyCardClicked → ScrollToStubSelfRow`，`BuildStubRows` 正确写入 `_stubSelfIndex`，定位到可视区约 32% 处；本轮确认链路未回退。真机好友列表在开放数据域 sharedCanvas 内，主域无法驱动子域滚动，定位仅 Stub 生效，不做跨域控制。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 保留；回读核对布局常量/动态行高/子域 itemH 一致。CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [范围] 未改 RankBridge/签到/商城/存档/埋点/其他面板；行高与 Tab 间距观感由用户进版本实机验收。

## 2026-12-19　榜单：标签上移 / 9 行屏 / 定位平滑滚动动画（交 CC）

- [诉求] 六个标签（日/周/总、深度/水滴/清理）再上移；一屏由约 7 行改成 9 行；点击我的卡定位自身行从硬跳改为约 1 秒平滑滚动，可上可下，无论排名高低都约 1 秒。
- [改动·Cici deepseek-flash]
  - `RankPanel.cs`：布局常量上移 10px——PeriodTabTopDesign 28→18、MetricTabTopDesign 64→54、ListTopDesign 100→90，Tab/列表间距 4px 不重叠，MyCard 不动；`StubRowsPerScreen` 7→9，行高仍按视口/行数 − 间距动态算；新增 `_scrollAnim` 协程字段、`StopScrollAnim()`、`AnimateStubScroll(...)`：目标位置按自身行中心视口 32% 处换算，固定 1s 时长，`unscaledDeltaTime` 计时，SmoothStep 缓动（`t*t*(3-2t)`）从当前位置插值到目标；再次点击/切 Tab/重建/OnHidden/OnDestroy 先停旧协程；一屏内（travel≤1）不滚动。
  - 子域 `render/styles/friendRank.js`：`itemH` 由 `listH/7` 改为 `listH/9`，行内文字/分隔线自适应。
- [技术边界] 真机好友列表在开放数据域 sharedCanvas 内，主域无法驱动子域滚动；平滑定位仅 Stub 生效，不做跨域控制。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 保留；回读核对布局常量/9 行/协程时长与缓动/子域 itemH 一致。CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [范围] 未改 RankBridge/签到/商城/存档/埋点/其他面板；动画时长与缓动手感由用户进版本实机验收。

## 2026-12-19　榜单定位滚动改 0.75s 加速快滑（交 CC）

- [诉求] 点击我的卡定位自身行的平滑滚动，由 1 秒改为 0.75 秒加速度快速滚动。
- [改动·Cici deepseek-flash] `RankPanel.cs`：`StubScrollAnimDuration` 1f→0.75f（固定约 0.75s，与距离无关）；缓动由 SmoothStep 改为 easeInOutQuad（t<0.5 取 2t²，否则 1−(−2t+2)²/2）：起步加速、中段最快、临近目标减速停靠；目标位置算法、协程管理边界、方向可上可下均不变。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 保留；回读核对时长常量与曲线公式一致。CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [范围] 仅改 `RankPanel.cs`；未动 RankBridge/签到/商城/存档/埋点/其他面板/子域样式；动画手感由用户进版本实机验收。

## 2026-12-19　签到 D7 图标：Mask 线稿轮廓打底 + 图鉴 Bio 彩色叠加（交 CC）

- [诉求] 签到第 7 天（海龟/魔方）皮肤格图标做成两层：底层 Masks 白线轮廓 + 四角装饰纹样，上层叠加图鉴有颜色的材质立绘（Bio）。
- [勘查] `Assets/Resources/UI/Codex/Masks/` 内为 3D 材质 `_MaskTex` 在用的黑白二值遮罩：黑底 RGB(0,0,0)、alpha=255 不透明，meta 为 `spriteMode=0/textureType=0`（非 UI Sprite），不能直接当 UI 描边层；`T_CodexBio_Turtle/Mofang.png` 为透明底彩色立绘、已是 Sprite。`SignInContent.prefab` 与签到代码均未引用任何 Mask GUID；现状 `SignInCellView` 单张 `icon` 挂 Bio。
- [素材·主 Agent] 两张 Mask 转透明底白线 Outline：黑像素→alpha 0、白像素→不透明白，另存 `Resources/UI/Codex/T_CodexOutline_Turtle.png`、`T_CodexOutline_Mofang.png`（512×512），各配 Sprite `.meta`（textureType=8、spriteMode=1、alphaIsTransparency=1、spritePixelsToUnits=100，新 GUID/spriteID）。**未动 Masks 原遮罩文件**（3D 材质仍引用）。
- [改动·Cici 模型 deepseek-flash]
  - `SignInCellView.cs`：新增 `OutlineTurtleRes="Codex/T_CodexOutline_Turtle"`、`OutlineMofangRes="Codex/T_CodexOutline_Mofang"` 常量与 `public Image outline;` 字段；资源解析拆为 `ResolveBioResource`（水滴/占位/海龟/魔方 Bio）与 `ResolveOutlineResource`（仅 Turtle/Mofang 返回对应轮廓，水滴/占位返回空并隐藏 outline）；`Bind` 中 `outline` 与 `icon` 套同一 `iconColor`，Locked 两层同压灰蓝低透明，其余态两层亮白。
  - `SignInPanel.cs`：`MakeCell` 先建底层 `Outline`（48×48、Simple、preserveAspect、初始隐藏），再建上层 `Icon`（36×36、居中内缩），sibling 顺序保证轮廓在下；分别赋给 `cell.outline` / `cell.icon`。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 保留；回读核对两层字段/常量/两套解析/显隐与同色赋值一致。CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [范围] 未改签到配置/服务、榜单、商城、存档、埋点及其他面板；两层叠加比例、轮廓与立绘对齐观感由用户进版本实机验收。
- [核验] 转存的 `T_CodexOutline_Turtle/Mofang.png` 与 `Masks/T_CodexMask_Turtle/Mofang.png` 逐像素比对一致率 100%（白像素位置完全对应，无丢线/错线）；原图为黑底不透明（alpha=255）、`spriteMode=0` 的 3D 遮罩贴图，不能直接贴 UI（会成黑方块盖格），故去黑底转透明白线 Sprite 供签到格使用。轮廓素材来源即 Masks 目录，未改用其他图标。

## 2026-12-19　签到皮肤格未到态图标不压灰（交 CC）

- [诉求] 上一轮两层叠加后进版本，D7 皮肤格（海龟/魔方）在「明天再来·未到」态被压成灰蓝低透明，彩色立绘与轮廓白线几乎看不清。拍板：皮肤格未到态保留彩色立绘+白线轮廓，不压灰；仅普通水滴格未到维持压灰。
- [勘查] `SignInCellView.Bind` 把 `icon`/`outline` 套同一 `iconColor`，Locked 态用 `IconLocked=(0.34,0.40,0.46,0.28)`；`specialReward=rewardType!=Drops`。四份 Bio/Outline meta 均为 spriteMode=1/textureType=8/alphaIsTransparency=1，路径 `UI/Codex/...` 与 `UiSlices` 加载根匹配，资源可加载。
- [改动·Cici 模型 deepseek-flash] 仅改 `SignInCellView.cs`：switch 之后加 `if (specialReward) iconColor = IconClear;`——皮肤格（Turtle/Mofang）icon 与 outline 在所有状态（含 Locked）保持亮白原色，不再套 `IconLocked`；水滴格仍维持 Locked 压灰规则。底板 `plate`、文字颜色、`glow` 显隐与 alpha 未动；`SignInPanel.cs` 未改。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 保留；回读核对 111 行覆盖逻辑位置正确。CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [范围] 未改配置/服务/榜单/商城/存档/埋点/其他面板；皮肤格彩色与轮廓在未到态的实际观感由用户进版本实机验收。

## 2026-12-19　签到 D7 图标改图鉴同款 Holo 幻彩线框卡（交 CC）

- [诉求] 上一轮 Bio 立绘 + Outline 双层进版本后，D7 只看到单独海龟立绘，底层线框徽章没出来。拍板：签到格 D7（海龟/魔方）图标与图鉴生物图标完全同款，复用图鉴 Holo 材质，不要 Bio 立绘、不要 Outline 副本。
- [勘查] 图鉴 `MorphShopListRowView.ApplyHoloIcon` 做法：`iconFace.sprite=White()`、`preserveAspect=false`、`iconFace.material=SleepBugShaders.CodexHolo(formId)`；线框形状由材质 `_MaskTex`（对应 Masks）提供、颜色由 Holo 材质幻彩填充。`CodexHoloKey` 映射 Turtle→Turtle、Mofang→Mofang，两份 `M_CodexHolo_Turtle/Mofang.mat` 已在 Resources/Materials，按 key 缓存克隆。
- [改动·Cici 模型 deepseek-flash]
  - `SignInCellView.cs`：皮肤格（Turtle/Mofang）`icon.material=CodexHolo(formId)`（复用缓存材质、不 new Material）、`sprite=White()`、`preserveAspect=false`、`color=白`（皮肤格维持不压灰）；水滴格挂 `S_DropDot`、占位格挂 `S_IconSkinSlot`，两者 `material=null`、`preserveAspect=true`，切格复位材质防残留；删除 `outline` 字段、Outline/Bio 路径常量、`ResolveOutlineResource/ResolveBioResource` 及轮廓配色段。
  - `SignInPanel.cs`：移除 Outline Image 节点创建/锚点/配色/显隐与 `cell.outline` 赋值；Icon 沿用原锚点、尺寸 48×48 铺满格内图标区。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 保留、未新增；CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [范围] 未改签到配置/服务、榜单、商城、存档、埋点及其他面板；未动 Masks 原遮罩与 Bio 立绘素材（图鉴仍在用）；上一轮转存的 `T_CodexOutline_Turtle/Mofang.png` 及 meta 保留在目录、代码不再引用。Holo 卡铺满比例与幻彩观感由用户进版本实机验收。

## 2026-12-19　图鉴列表压缩布局至首屏 5 行屏（交 CC）

- [诉求] 图鉴生物/事件列表行高与间距过宽、同屏只看得到约 3 行；压缩间距与行高（含行内图标/文字），让生物图鉴、事件图鉴首屏同屏约 5 只/5 个。
- [勘查] 三类行（生物/事件/物品图鉴）共用 `MorphShopListRow` prefab；列表 `VerticalLayoutGroup.spacing=D(10)`，行高由 prefab `LayoutElement preferredHeight/minHeight`（烘焙设计值 124，×K=1.9231）驱动；视口设计高约 465，当前节拍 134、首屏约 3.5 行。榜单 `RankPanel` 已有按 `viewportH/行数−spacing` 动态行高先例（`ResolveStubRowHeight`）。
- [改动·Cici 模型 deepseek-flash]
  - `MorphShopPanel.cs`：spacing `D(10)`→`D(6)`；新增 `ResolveRowHeight()`（视口高/5−D(6)，取不到视口高兜底 D(88)）；新增 `ApplyRowLayout(row)`，SpawnRow 出实例后逐行写动态行高，并重设行根 LayoutElement/尺寸与行内子元素锚点、轴心、位置、尺寸；`BuildListRowHierarchy` 兜底常量同步压缩（Icon 56×56、textL 72、Name 高 22 字号 16、Desc 高 28 字号 12、Status 90×24、Action 66×32、行高兜底 88）；488/500 行旧覆盖改 `Ds(90,24)`、`(104,28)` 新常量。
  - `MorphShopListRowView.cs`：新增 `dynamicRowHeight` 字段与紧凑布局常量；`ApplyBioLayout/ApplyEventLayout/RefreshEventDesc` 改用新紧凑尺寸与动态行高；绑定最小行高由写死 124 改 `ResolveBaseRowHeight()`（动态优先、兜底 88）。事件长描述折合/展开、绑定、文案、配色、Holo 逻辑未动。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 保留、未新增；CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [范围] 未改数据/文案/配色/Holo 材质、榜单/签到/商城/存档/埋点及其他面板；未动 prefab 与贴图。压缩后同屏行数、文字与图标对齐观感由用户进版本实机验收。

## 2026-12-19　签到面板排版上移 + 提示行去除 + 按钮去框统一（交 CC）

- [诉求] 签到面板：去掉顶部"连续上浮，每天都有小礼物"副标题；去掉断签"漏了一天，看视频补上"状态提示；进度文字/进度条/七格整体上移约 60px（下半部分按钮区不跟随）；领取按钮去掉底板框，两按钮文字统一 18 号加粗、同无框效果。
- [勘查] 布局常量（设计 px 相对槽顶）：SubtitleTop 20、ProgressTextTop 58、ProgressBarTop 80、Row1Top 104（CellH 150/GapY 14）、StatusTop 434、FeedbackTop 468、ButtonTop 514、QuotaTop 578、HintTop 608；"漏了一天…"来自 statusText（BuildStatusText Broken 分支）；feedbackText 为领取/补签结果反馈须保留；领取 `MakePrimaryButton` 带 BtnGhost 底板，补签 `MakeTextButton` 透明 hit；`MakeLabel` 写死 Normal，加粗需单独设 Bold。
- [改动·Cici 模型 deepseek-flash]
  - `SignInPanel.cs`：删除副标题节点与 subtitleText 赋值、移除 SubtitleTop 常量；`BuildStatusText` Broken 分支返回 `""`（断签提示不再显示，feedbackText 保留）；进度区/七格上移——ProgressTextTop 58→8、ProgressBarTop 80→26、Row1Top 104→44，Row2Top 按 Row1Top+CellH+GapY 推算（208），Status/Feedback/Button/Quota/Hint 常量原值不动；领取底板改透明 hit 去框，两按钮 label 统一 18 号 `FontStyle.Bold`，颜色保持 ClaimLabelColor/MakeupLabelColor，置灰逻辑与并排布局不变。
  - `SignInContentView.cs` 未改，subtitleText 字段保留不引用。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 保留、未新增；CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [范围] 未改配置/服务、榜单、商城、存档、埋点及其他面板；未动 prefab 与贴图。上移后间距、按钮无框观感与文字粗细由用户进版本实机验收。

## 2026-12-19　去掉主界面签到入口上方待领提示点（交 CC）

- [诉求] 主界面左上签到入口上方那个橙色小提示点（有待领奖励的 Dot）去掉。
- [勘查] `DepthHUD.cs`：`EnsureTopEntries` 330 行签到入口 `MakeTopEntry(..., withDot:true)` 建 11×11 橙色 Dot；`RefreshSignInDot` 按 `HasPendingReward()` 每 2 秒显隐；海榜 `withDot=false` 本就无点。`DepthHudView.signInDot` 为字段引用。
- [改动·Cici 模型 deepseek-flash] `DepthHUD.cs`：签到入口改 `withDot=false`，代码路径不再生成 Dot 节点；绑定处对残留 prefab Dot 节点 `SetActive(false)` 隐藏并置空引用，`RefreshSignInDot` 空转；未删 `DepthHudView.signInDot` 字段，按钮本体/位置/文案/点击逻辑与其他 HUD 未动。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 保留、未新增；CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [范围] 未改服务/配置、榜单、商城、存档、埋点及其他系统；未动 prefab 与贴图。提示点是否已彻底不显示由用户进版本实机验收。

## 2026-12-19　寄居蟹 JJX 五段动画制作（Maya 2027 File Reference → .mb/.fbx）

- [诉求] 为 SleepBug 新角色寄居蟹 JJX 制作 Idle / Idle2 / Idle3 / Charge / Up 五段 30fps 动画；必须用 Maya MCP 驱动运行中的 Maya，以 File Reference 引用 `JJX.mb`，只在引用骨骼上 K 帧，每段另存独立 `.mb` 并导出含骨骼与蒙皮的 `.fbx`；禁止改源文件、Unity 工程、其他角色资产、`.codex\config.toml`、MCP 配置。
- [输出路径] `I:\NewWork2026\SleepBug\3D文件\寄居蟹\anim\`：`JJX_Idle.mb` / `JJX_Idle.fbx`、`JJX_Idle2.mb` / `JJX_Idle2.fbx`、`JJX_Idle3.mb` / `JJX_Idle3.fbx`、`JJX_Charge.mb` / `JJX_Charge.fbx`、`JJX_Up.mb` / `JJX_Up.fbx`，共 5 对 10 个文件，均已落盘且非空（MB 96–117 KB，FBX 332–348 KB）。
- [实际帧数·时长·表演] 全部 30fps（`currentUnit(time)=='ntsc'`），帧范围与硬指标一致：
  - `Idle`：1–90，实际 90 帧，3.0 s，**循环**；主曲线 25 条 / 225 键 / 9 个关键姿态（1、12、23、34、45、56、67、78、90）。壳缓慢摆动、四腿相位错开交替轻抖、双螯极慢开合一次、眼随躯干轻浮，节奏慢松；运行时 26 关节全部平移/旋转/缩放首尾最大差 `6.37e-16`，循环无滑动。
  - `Idle2`：1–75，实际 75 帧，2.5 s，单次；主曲线 40 条 / 336 键。f1 基准 → f4 被戳猛缩 → f12 压缩稳定 → f18 双螯举到身前 → f21 张开威慑 → f24/f30 快速夹合后保持 → f44/f58 缓慢放下 → f75 基准；末帧对 Idle 基准全关节最大差 `0`。
  - `Idle3`：1–75，实际 75 帧，2.5 s，单次；主曲线 40 条 / 384 键。f1 基准 → f7 预备轻缩 → f20 探头抬起 → f28 朝一侧张望 +12° → f37 反向张望 −12°（躯干/壳跟随、眼随身体轻浮、f31/f40 为跟随缓冲）→ f45 回正 → f56 缩回 → f75 基准；末帧对 Idle 基准全关节最大差 `0`。
  - `Charge`：1–30，实际 30 帧，1.0 s，单次；主曲线 40 条 / 240 键，关键帧 1、6、11、15、18、30。0–18f 渐压缩且逐段加速（压缩进度约 0→8%→23%→50%→100%），18–30f 停住不回弹；root.scaleY `1→0.895`（−10.5%）、scaleZ `1→0.90`（−10.0%，在允许的 8%–12% 内）、scaleX `1→1.032`（+3.2%），body 下压并前倾，壳、头、四腿、双螯向壳内收束。逐帧采样：root.scaleY/scaleZ 在 1–18f 单调不增；18–30f 全关节 TRS 最大漂移 `0`；**末帧按专条停在最扁最紧的压缩态**。
  - `Up`：1–60，实际 60 帧，2.0 s，单次；主曲线 41 条 / 320 键，关键帧 1、4、10、16、24、36、46、60。f1 与 Charge f30 全关节最大差 `0`；f4 起弹、f10 root.scaleY 峰值 `1.135`（相对基准拉长 +13.5%，在 10%–15% 内；相对蓄力起点 +26.82%），壳先起、头伸出、双螯张开，f16 四腿蹬伸双螯舒展；30–60f 软回弹（scaleY 轻微过冲后衰减），f60 全关节完全回 Idle 基准（最大差 `0`）。
  - **需求条目取舍**：文档验收通用条写“其余四段末帧接近 Idle 基准”，但 Charge 专条明确“18–30f 停在最扁最紧蓄力姿态、末帧必须停在压缩态与 Up 第 1 帧衔接”。按更具体的 Charge/Up 专条执行：Charge 末帧保持压缩，Up 首帧完全等同 Charge 末帧、Up 末帧回基准；Idle2/Idle3 末帧均回基准。Charge+Up 连播 30+60=90f=3.0s，未拖长。
- [引用状态·回读] 全程由 Maya MCP（commandPort `127.0.0.1:7001`）驱动 Maya 2027。每段流程：新建空场景 → `currentUnit(time='ntsc')` → `cmds.file(JJX.mb, reference=True, namespace='JJX')` → 仅在引用骨骼上 K 帧 → 另存 `anim\JJX_<clip>.mb`。逐段**从磁盘重新打开交付 .mb** 回读：`cmds.file(q=True, reference=True)` 唯一列出 `I:/NewWork2026/SleepBug/3D文件/寄居蟹/JJX.mb`；每段 26 根 joint、10 件可见 mesh、10 个 skinCluster；播放范围分别为 1–90 / 1–75 / 1–75 / 1–30 / 1–60；交付主曲线/键数分别为 25/225、40/336、40/384、40/240、41/320，均与预期一致且为稀疏关键帧（每曲线 4–12 键，无逐帧全打）；主曲线入/出切线全部为 `clamped`；`cmds.keyframe(..., q=True, kc=True)` 逐曲线求和与上述键数一致。根骨骼 `JJX_jnt_root` 五段均无 translate 曲线，逐帧采样全段三轴位移变化范围 `0`（保持源基准），未做世界位移；仅因整体挤压/拉伸使用 root.scale、Up 中仅 0.25°–1.8° 量级的 root.rotateZ 软弹。
- [FBX 是否含蒙皮·回读] 五段 FBX 均**含骨骼 + 蒙皮**，由脚本在保底保存后的临时副本上拆引用、去 `JJX:` 命名空间并烘焙导出，交付 `.mb` 保持引用不动。逐段重新 `FBXRead` / 导入空场景回读：均只有 1 个 take `Take 001`，local/reference time span 与各段 1–90 / 1–75 / 1–75 / 1–30 / 1–60 一致，30fps；均含 26 根 joint、10 个 skinCluster、10 个 mesh；导入后的动画主曲线/键数分别为 25/225、40/336、40/384、40/240、41/320；去命名空间后的骨骼名称集合与父子层级均与源一致；root 无 translate 曲线；frame min/max 与各段范围一致。
- [跨段衔接核验] 运行时采样 26 关节全部 TRS：Idle 首尾最大差 `6.37e-16`；Idle2 末帧 / Idle3 末帧 / Up 末帧对 Idle 基准最大差均为 `0`；Charge 末帧对 Up 首帧最大差 `0`（234 个分量逐一相等）。Charge 末帧保持压缩态为有意设计，供 Up 首帧无缝衔接，不属于漏回基准。
- [坑与处理]
  - **源文件自带旧曲线干扰**：`JJX.mb` 内已有 6 条各 200 键的旧曲线 `joint2_translateX/Y/Z`、`joint2_rotateX/Y/Z`（范围 1.25–250），原连接到 `JJX_jnt_shell_01`，首次 Idle 因此多出 1200 键且壳偏离基线、首尾不闭合。处理：仅在新建引用后的主场景内存中断开这 6 条到 `shell_01` 的连接并把 `shell_01` 复位基线，再打自有稀疏曲线；源文件不改。交付主场景的 6 条旧曲线以 `JJX:` 命名空间引用孤儿节点形式仍可见（`referenceQuery(isNodeReferenced=True)` 为真、无输入输出连接、不参与求值），统计交付键数时只计主场景自有曲线；五段 FBX 回读均只含自有曲线，不含这 6 条旧曲线。
  - **拆引用导出**：`cmds.file(copy=True)` 不能可靠另存出可拆引用的工作副本，改为另存到 `anim\_tmp_export\` 临时路径；临时副本需显式 `cmds.file(SRC, importReference=True, force=True)` 才能拆开引用，再用 `cmds.namespace(removeNamespace='JJX', mergeNamespaceWithRoot=True)` 去前缀；导出后重开交付 `.mb`，引用仍为 True。
  - **FBX 丢动画 / 选项报错**：常规导出会丢动画，只在临时导出副本启用 `FBXExportBakeComplexAnimation -v true`（Bake start/end 对齐各段），并关闭约束/相机/灯光；Python 传 FBX 插件选项易因参数形态报错，改用 MEL `FBXExportSkins -v true` 等命令执行。
  - **FBX 回读时基偏移**：默认回读可能落到 24fps 导致时间/帧号漂移；回读校验先设 `currentUnit(time='ntsc')`，并执行 `FBXImportSetMayaFrameRate` 与 `FBXImportSetTake` 后再取 range、键数与曲线。
  - **根骨不参与蒙皮但仍可整体变换**：`JJX_jnt_root` 无蒙皮权重，但 root.scale 能带动全角色整体挤压/拉伸，因此仅用其局部 scale（及 Up 极小 rotateZ 软弹）做卡通弹性，始终没给 root 的任何 translate 通道打帧；身体起伏用 body 局部位移。
  - **帧率查询口径**：Maya 的 `playbackOptions(q=True,fps=True)` 在未额外锁定时会回 0.0，不能据此判帧率；以 `currentUnit(q=True,time=True)=='ntsc'`（即 30.0fps）为准并与播放范围/秒数互校。
- [证据·交付核验] `anim\_verification\final_summary.json`（逐段重开后的引用/帧率/计数/逐帧根骨位移/Charge 压缩曲线与 Up 拉伸曲线/跨段姿态差）及每段 `*_main.json`、`*_export.json`、`*_fbx.json`；`anim\_previews\JJX_<clip>_sheet.jpg` 为五段最终回读渲染的 3/4 视角 + 侧视关键帧总览（另留同帧 `persp`/`side` PNG）。源文件完整性复核：`JJX.mb` 496,540 字节、修改时间 `2026-12-19 15:45:36`、SHA-256 `FF4B088F7845F810FAB766D41826127DAB9DD57CB63890AC0264F6C00BC14182`，与制作前一致，未被改写。
- [范围] 仅新增/写入 `anim\` 下五对交付文件及内部校验/预览目录，并追加本记录；未动 `SleepBug_unity` 下任何文件、其他角色（魔方/海龟等）资产、`.codex\config.toml`、MCP 配置，未新增/删除骨骼、未改骨骼层级与命名、未重做蒙皮、未改 mesh。




## 2026-12-19　排行榜新增第四指标「潮涌」（潮涌井单局最佳水滴榜，交CC）

- [诉求] 现有三指标（深度/水滴累计/清理）× 三周期（日/周/总）之外，新增潮涌井单局水滴榜：记录一局（三球）获得的水滴数量，按单局最佳排名；日/周榜取窗口内最佳一局，总榜取生涯历史最佳；同一玩家多局只留最高一局，不叠加。潮涌井单局水滴仍计入现有累计水滴榜（入账链路不变）；中途退出不记录、不计最佳。
- [改动·Cici 模型 deepseek-flash]
  - `SleepBugSave.cs`：`SaveData` 新增 `tideBest`（生涯历史最佳单局水滴，旧档缺省 0、不触发整档重置）；新增 `MaxTideBest=100000` 护栏、`TideBest` 属性与 `SetTideBest(int)`（只升不降、立即写档）及 Clamp 裁剪。
  - `RankBridge.cs`：`RankMetric.Tide=3`、`KeyTide="sleep_tide"`、`RankDayEntry.tideBest`；`ValidateLedger` 非负/上限裁剪、同日重复取 Max 不叠加、active 判定纳入 tideBest；新增 `RecordTideBest(int)`（今日账本与存档双 Max 更新、标 dirty）；`GetMyValues(Tide)` 日=当日最佳、周=周内 Max、总=生涯最佳；`KeyFor/MetricLabel/UnitFor` 补 Tide（文案「潮涌」、单位「滴」）；`PushAll` 上报第四 KV、`BuildSignature` 覆盖 0–3；开放域 JS 未改。
  - `RankContentView.cs`：新增 `tideTab`、`tideTabLabel`。
  - `RankPanel.cs`：动态补建第四枚 Tab「潮涌」，四枚指标 Tab x 偏移 -144/-48/48/144；绑定/文案/选中状态/`MetricKey`(→"tide")/Stub 基分（日 60、周 120、总 200）齐备。
  - `TideWellPreview.cs`：`SettleLeave`（结算确定/返回）与 `OnSettleReplay`（再玩一局）调 `RecordTideBestOnSettle()`，取 `_score`（含广告翻倍后最终入账分）；`OnExitConfirm` 中途退出不记；看视频加球继续时不记。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 原样保留、未新增；CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [范围] 未改开放域 JS、服务/配置、签到/图鉴/商城/埋点及其他系统；未动 prefab 与贴图。第四 Tab 横排间距、Stub 档位、单局最佳取值由用户进版本实机验收。

## 2026-12-19　排行榜周期Tab（日/周/总）整体上移30设计px（交CC）

- [诉求] 排行榜日/周/总周期 Tab 跟下方指标 Tab 太贴近，玩家容易点错；将三个周期 Tab 整体上移约 30 设计 px，拉开与指标 Tab 的间距。
- [改动·Cici 模型 deepseek-flash] `RankPanel.cs`：`PeriodTabTopDesign` 由 `18f` 改为 `-12f`（锚点 top，传入 `-UiSlices.D(PeriodTabTopDesign)`，常量减小即上移 30 设计 px）；只动 dayTab/weekTab/monthTab 定位，指标 Tab（深度/水滴/清理/潮涌）、列表区、字号、间距等其他布局常量均未改。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 原样保留、未新增；CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [风险提示·待实机验收] Tab 高 32 设计 px、pivot 顶部；改为 -12f 后 Tab 顶边可能超出父容器顶边约 12 设计 px，并靠近副标题/里程碑行。若实机出现压顶或重叠，需由用户进版本微调常量。
- [范围] 未改开放域 JS、服务/配置、签到/图鉴/商城/埋点及其他系统；未动 prefab 与贴图。

## 2026-12-19　寄居蟹 JJX 五段动画（Maya 引用方式制作）

- [诉求] 承接 JJX 命名与绑定的遗留第 3 项（当时无 skinCluster、无法出动画），蒙皮已补好后，按项目规范做 5 段动画，必须用 File Reference 引用 `JJX.mb`，不许直接改源文件。
- [前置核实] `3D文件\寄居蟹\JJX.mb`（496,540 字节）实测：10 个 skinCluster 覆盖 10 件网格、1517 顶点、骨骼 26 根、层级根 `JJX_char`；帧率为 film(24fps) 需改 30fps；场景留有闲置相机 `persp1`。
- [规范依据] `Docs\角色动画制作规范.md`：Idle 90f 循环 / Idle2 75f / Idle3 75f / Charge 30f / Up 60f，统一 30fps，段名硬编码不可改，根骨骼不做世界位移，单次段末帧回 Idle 基准姿态。
- [工具链] 打通 Maya MCP：本机 Maya 2027 开 Python commandPort `127.0.0.1:7001`；`maya-mcp-server`（native 模式）实测可 `list_sessions` 并 `execute_code`；已写入 `~/.codex/config.toml` 的 `[mcp_servers.mayaMCP]`（原配置备份 `config.toml.bak-jjxmcp`）。需求文档另存 `Docs\JJX寄居蟹_5段动画制作需求.md`。
- [执行] 由 Codex（小X）通过 mayaMCP 驱动，新建场景 → 30fps → `file(reference=True, namespace="JJX")` 引用 JJX.mb → 只对引用骨骼 K 帧 → 逐段另存并导出 FBX。
- [独立验收（mayapy headless 逐文件回读）]

  | 段 | 引用 | fps | 帧范围 | 骨骼 | 蒙皮 | 曲线 | 关键帧 | 根位移曲线 |
  |---|---|---|---|---|---|---|---|---|
  | JJX_Idle | ✓ | ntsc(30) | 1–90 | 26 | 10 | 31 | 1425 | 0 |
  | JJX_Idle2 | ✓ | ntsc(30) | 1–75 | 26 | 10 | 46 | 1536 | 0 |
  | JJX_Idle3 | ✓ | ntsc(30) | 1–75 | 26 | 10 | 46 | 1584 | 0 |
  | JJX_Charge | ✓ | ntsc(30) | 1–30 | 26 | 10 | 46 | 1440 | 0 |
  | JJX_Up | ✓ | ntsc(30) | 1–60 | 26 | 10 | 47 | 1520 | 0 |

- [FBX 校验] 5 个 FBX 均含 Mesh / Deformer / Skin / LimbNode / AnimationCurve，骨架与蒙皮完整，体积 332–348 KB。
- [源文件] `JJX.mb` 修改时间仍为 15:45:36，未被改写。
- [产出路径] `I:\NewWork2026\SleepBug\3D文件\寄居蟹\anim\`：JJX_{Idle,Idle2,Idle3,Charge,Up}.mb 与同名 .fbx；同目录另有 Codex 做姿态诊断时的渲染图（rest_*/diag*/clawdiag*），可清理。
- [遗留] ① 动作手感、挤压拉伸幅度、螯与腿的姿态是否穿帮，需用户在 Maya 或引擎内实机验收；② Codex 进程在收尾阶段卡死（无输出、无文件变化、无子进程），已手动终止，产物不受影响；③ 中途 commandPort 7001 一度失联，Codex 自行恢复；④ 动画未导入 Unity、未建 controller/prefab。
- [范围] 仅新增 anim 目录产物；未动 Unity 工程、未动其他角色资产、未改 MCP 配置以外的环境。

## 2026-12-19　排行榜 Stub 滑动滴声 + Tab 通用点击音核实（交CC）

- [诉求] 排行榜列表滑动每越过一格播一声水滴滴声；连续快速滑动做密集节奏，需节流去重、不叠音不重复；切指标/周期 Tab 用通用点击音 sb_ui_tap。
- [平台限制·已查证] 真机好友榜在微信开放数据域渲染滚动；开放域可用 API 白名单不含音频接口（createInnerAudioContext 不可用），主域也监听不到开放域内部滚动，因此**真机滑动无法播滴声**，属平台沙箱限制。本轮滑动滴声仅在编辑器 Stub 主域列表实现试听，开放域 JS 不改。
- [核实·Cici 模型 deepseek-flash] 七个 Tab（日/周/总、深度/水滴/清理/潮涌）经 BindTab 已挂 `UiButtonPressSound(Ui)`，按钮 raycastTarget 正常；PointerDown 播 `SleepBugAudio.I?.Ui()`（sb_ui_tap，缺素材回退水滴音），不可交互按钮按 `IsInteractable()` 拦截；无漏挂/未生效，未重复 AddComponent。
- [改动·`RankPanel.cs`] 订阅 `_content.scroll.onValueChanged`，行步长复用 `rowH + spacing`（`ResolveStubRowHeight` + VLG spacing/padding），越过半格阈值才切换行索引；同行去重，两次播音最小间隔 0.1s，音量 0.22，pitch 随机 0.94–1.12，播 `SleepBugAssets.SfxDrop`（sb_water_drop）。仅手势拖动及惯性滚动播音；代码定位、回顶、`AnimateStubScroll` 动画期间不响。行索引/节流计时/手势状态在 `WireStubScrollTicks`、`ClearStubRows`、`StopScrollAnim`、切 Tab、`ScrollToStubSelfRow` 重置。未改 `SleepBugAudio.cs`，未新增音频素材。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 原样保留；CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [范围/待验收] 滑动滴声节奏、节流、音量在 Stub 试听；真机开放域滑动无声为平台限制，后续若平台放开再补。未改开放域 JS、服务/配置及其他系统。

## 2026-12-19　新建服务端全服总榜（一期只总榜）+ 客户端测试假人兜底（交CC）

- [诉求] 现有微信好友榜改造为服务端全服总榜，所有玩家一起排。用户拍板三项：① 全服榜替换现有好友榜；② 一期只做生涯总榜，日/周榜二期再补；③ 假人仅内部测试占位，客户端兜底，正式包不补、不进服务端。
- [前置核实] 现状为好友榜：`RankBridge.PushAll` 真机 `WX.SetUserCloudStorage` 写好友云存储，开放域 `getFriendCloudStorage` 只拉同玩好友；服务端仅有 `users` 身份表（openid/注册/回流，ADMINONLY），无成绩账本与排序接口。微信开放数据域只能做好友榜，全服榜须自建云开发（环境 `sleepbug-cloud-d1gw3ubdc655bc705`）。
- [改动·Cici 模型 deepseek-flash]
  - 新建云函数 `sleepbugRank`（模板源 `Assets/WX-WASM-SDK-V2/Editor/template/minigame/cloudfunctions/sleepbugRank/` 与产物 `Builds/SleepBug_WX/minigame/cloudfunctions/sleepbugRank/` 两份，内容一致）：`upload` 用 `getWXContext().OPENID` 取身份（不信客户端传参），按 openid upsert `rank` 集合，四指标（depth/droplets/cleanup/tide）均取 `max(现存,上传)` 不累加，昵称头像传空不覆盖；`fetch` 按指标降序取前 topN（默认/上限 100），返回 `{rows, myOpenid, myRank, myScore}`，本人无成绩/不在榜 `myRank=0`；add 失败自动 `createCollection` 重试一次，再失败只 warn 不阻断。
  - JS 桥接：两份 `dn-sdk.js` 同步新增并导出 `uploadRank(payloadJson)`、`fetchRank(metric,topN,callback)`，抽出 `ensureCloudInited()` 共用 cloud 初始化状态。
  - 新建 `Assets/Scripts/Core/RankServer.cs`：核实后采用 WeChatWASM 自带 `WX.cloud.Init/CallFunction`（可直接拿 success/fail 回调）；`UploadMyRank()` 报四指标 `.month` 总榜值；`FetchRank()` 失败/异常/超时（10s）回调空列表 + `myRank=0`。
  - `RankBridge.cs`：`PushAll` 触发点（启动/回前台/开面板/周期）同步调 `RankServer.UploadMyRank()`；原有开放域 KV 逻辑保留。
  - `RankPanel.cs`：真机停用 `WX.ShowOpenData`/开放域 `PostMessage`，改主域拉服务端榜单并复用 Stub 行渲染、0.75s 定位滚动、Tab 点击音、滑动滴声；隐藏日/周周期 Tab，`_period` 固定 `Total`，总榜 Tab 居中，四指标 Tab 保留；我的卡显服务端 `myRank/myScore`，昵称为空占位「深海旅人 + openid 后四位」；仅 `SLEEPBUG_DEV` 开启且真人不足 9 行时本地补假名假分，正式包不补。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error（8 条既有 CS0649 warning 原样保留）；两份云函数 `node --check` 通过、`package.json` 合法（wx-server-sdk ~2.6.3）；模板源与产物两份云函数、两份 dn-sdk.js diff 一致；Node mock wx-server-sdk 验证取 Max、昵称不覆盖、排序名次、无成绩/无 openid、自动建集合重试均通过。未进 Play、未截图、未出包、未部署云函数。
- [待人工·CloudBase 控制台 CLI 无能力] ① 建 `rank` 集合；② openid 唯一索引；③ 集合权限 ADMINONLY（所有用户不可读写）；④ 部署 `sleepbugRank` 云函数（index.js + package.json）。
- [待实机验收] 服务端部署前真机拉榜会走失败兜底空列表；部署后验收全服拉榜、本人名次定位、假人兜底开关、定位滚动与音效。昵称头像一期为占位，真实授权头像/昵称二期接。
- [遗留] 日/周全服榜服务端按天记账二期补；开放域好友 KV 上报本期暂保留，后续切全服后可停；榜单反作弊（本地账本可改档/加密/日增上限）仍为既有欠账。
- [范围] 未改开放域 JS 既有逻辑、存档结构、指标数值口径、音效素材及签到/图鉴/商城/角色动画等无关系统。

## 2026-12-19　排行榜滑动滴声关闭（保留 Tab 点按音，交CC）

- [诉求] 全服榜改主域列表后，滑动滴声真机触发的手势判定/惯性收尾/首帧布局有待真机验收；用户拍板先关掉列表滑动滴声，只留 Tab 点按音，榜单真机跑通后再开。
- [改动·Cici 模型 deepseek-flash] `RankPanel.cs` 新增开关常量 `private const bool EnableScrollTickSfx = false;`；`OnStubScrollValueChanged` 播 `SfxDrop` 前判断该开关，false 直接 return 不播滴声。手势判定、行索引、0.1s 节流、惯性收尾、定位滚动不响等代码与字段全部原样保留；`UiButtonPressSound.Attach(..., PressSoundKind.Ui)` 与 `SleepBugAudio.Ui()/Tap()` 未动；未删 SfxDrop 素材加载，未新增音频素材。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 原样保留、未新增 error；CC 记录见 `SleepBug_unity/Docs/工程工作记录.md`。未进 Play、未截图、未出包。
- [恢复方式] 把 `EnableScrollTickSfx` 改回 `true` 即恢复滑动滴声。
- [范围] 仅开关榜单滑动滴声；未改布局/字号/间距/行高/拉榜/上报/定位滚动，未动其他面板音效与无关系统。

## 2026-12-19　sleepbugRank 云函数云端部署排障（依赖版本锁定，主Agent运维）

- [云端落地] `rank` 集合已建（权限 ADMINONLY）；唯一索引 `openid_unique`（唯一、openid 升序）；云函数 `sleepbugRank` 已部署至环境 `sleepbug-cloud-d1gw3ubdc655bc705`。
- [故障现象] 云函数首次 Web 控制台代码包创建、CLI 覆盖代码、删除实例重建后，控制台调用均 443：`Duration 0ms / MemUsage 0.000000MB`，栈 `TypeError: Cannot read properties of undefined (reading 'toString') at writeRuntimeFile (/data/scf/frame/node16/runtime.js:65)`，InitFunction 0ms，业务代码未加载；同环境既有 `sleepbugIdentity` 对照测试 101ms 正常。
- [排查对照] 两份包 wx-server-sdk 2.6.3、@cloudbase/node-sdk 2.9.1、tcb-admin-node 1.23.0、node_modules 目录数、原生二进制(.node/.dll/.so)、函数配置(Node16.13/index.main/256MB/3s)逐项一致；唯一差异为云端 npm 浮动解析的底层传递依赖：**rank 崩包 typescript 7.1.2 / sax 2.0.0，identity 正常包 typescript 7.0.2 / sax 1.6.1**（新版带 wasm/wasi 产物，触发 SCF node16 框架初始化打包异常）。删除重建、CLI 覆盖代码均无效，证明问题随依赖树而非实例元数据。
- [修复] `sleepbugRank/package.json`（模板源与产物两份同步）新增 `overrides` 锁定 `typescript:7.0.2`、`sax:1.6.1`；本地 `npm install` 生成锁定版本 node_modules；CLI `deploy` **不带** `--remote-npm-install`，本地依赖随包上传（6514 文件 / 19.7MB），避免云端再次浮动解析。
- [验证·控制台] `fetch`（depth）成功返回 `{rows:[], myOpenid:"", myRank:0, myScore:0}`，5ms / 21.76MB；`upload`（depth/score123）成功返回 `{openid:"", ok:false}`，2ms / 21.92MB。控制台无真实微信上下文故 openid 为空，属测试环境现象，函数加载与两个分支已跑通，不再 443。
- [已清理] 种子测试文档 `_id 18bb7dae6b264e1704322f0a7df9783f`（openid=test_openid_seed）已在控制台删除，`rank` 集合现为空。
- [待办] ① 客户端 #299/#300 C# 改动需重新 Unity 导出微信包后真机验收拉榜、本人名次定位、假人兜底；② 出包前关闭调试宏 `SLEEPBUG_DEV`；③ 注意：产物目录 `cloudfunctions/sleepbugRank/node_modules` 为本地锁定依赖，重新导出微信包时若被模板覆盖，需重新本地 `npm install` 后再随包部署（勿用云端在线装依赖，否则会再次浮动到新版 ts/sax 触发崩溃）。
- [遗留] 日/周全服榜二期补；昵称头像一期占位；榜单反作弊（本地账本/加密/日增上限）为既有欠账；套餐 2026-12-27 到期需续费/升级确认。

## 2026-12-19　重出微信调试包 + 开发者工具静态检测（主Agent运维）

- [诉求] 全服榜云端链路（rank 集合/唯一索引/ADMINONLY/sleepbugRank）跑通后，重新打微信小游戏包，并用微信开发者工具检测编译与报错。
- [出包] batchmode `-executeMethod SleepBugBuild.BuildWeChatMinigameWithDebug`（调试包，保留调试宏 `SLEEPBUG_DEV`，内部检测用；正式提审定稿包另走 `BuildWeChatMinigame` 自动移除 DEV）。退出码 0，`Exiting batchmode successfully`，0 条 `error CS`，无致命异常；产物 `Builds/SleepBug_WX/minigame`。
- [第一次失败根因与处置] 首跑在 `WXConvertCore.UnityUtil.DelectDir` 抛 IOException：`cloudfunctions/sleepbugRank` 被占用。定位为命令链自身的 pwsh 进程把工作目录留在该目录内、每条新壳继承持锁（非 Doubao/非微信工具持有）；清理残留壳、shell 工作目录切到 `C:\` 后句柄释放，空壳目录删除成功，二次导出通过。教训：启动 batchmode 时 `Start-Process -WorkingDirectory` 不得落在工程云函数目录内。
- [静态检测·通过]
  - `project.config.json`：appid `wx4e527625e15719d1`，`compileType=game`，`cloudfunctionRoot=cloudfunctions/`，libVersion latest。
  - 分包：`wasmcode/` 4.74MB（2 文件）、`data-package/` 14.37MB（2 文件）、`open-data/` 0.2MB（22 文件），`workers/`、`images/` 在位；`game.json` 双分包并行预加载、UnityPlugin/Layout 插件配置正常。
  - 入口 JS（game/check-version/events/plugin-config/unity-namespace/weapp-adapter/dn-sdk.js）与两云函数 `index.js` 经 `node --check` 全部通过，无语法错误。
  - `dn-sdk-minigame/dn-sdk.js` 桥接函数在位：`ensureCloudInited / uploadRank / fetchRank`；`sleepbugRank/package.json` overrides 锁定 `typescript 7.0.2`、`sax 1.6.1`。
  - `RankServer.cs` 与云函数契约对齐：action `upload/fetch`，四指标键 `depth/droplets/cleanup/tide`，fetch 返回 `{rows,myOpenid,myRank,myScore}`；失败/异常/10s 超时回调空列表 + myRank=0，不抛异常、不阻断主流程。
- [IDE 加载] CLI `islogin` 返回 `login:true`；`cli open --project <minigame>` 返回 `√ open`。GCU 无障碍附着该 Electron 工具窗口超时（20s）、`listWindows` 枚举为空，未取到模拟器运行时截图/控制台日志；运行时行为不在静态检测覆盖内。
- [待实机验收] 预览/真机核对：全服拉榜、本人名次定位与 0.75s 加速快滑、DEV 假人兜底开关、Tab 点按音；昵称头像一期为占位。
- [备忘·云函数依赖] 本次新产物 `cloudfunctions/sleepbugRank/` 仅 `index.js + package.json`，不含 node_modules（模板源重建，云端已部署带锁定依赖）。后续若需 CLI 随包重部署 rank，须从备份 `Builds/SleepBug_WX_prev_20261219_worldrank` 取回锁定 node_modules，或在产物目录本地 `npm install`（package.json 已含 overrides）；禁止云端在线装依赖，否则会再次浮动到新版 ts/sax 触发 SCF 443 崩溃。
- [遗留] 日/周全服榜服务端按天记账二期补；真实授权昵称/头像二期接；开放域好友 KV 上报本期暂留；榜单反作弊（本地账本可改档/加密/日增上限/服务端校验）为既有欠账；套餐 2026-12-27 到期需续费/升级确认。

## 2026-12-19　微信小游戏无头自动化调试通道排查（主Agent运维，待GUI开关确认）

- [诉求] 让 Codex 在微信开发者工具里自动加载产物、点击验证榜单（拉榜/本人定位/假人/点按音）。
- [结论·能力边界] 本地无专门「微信工具自动化」技能；Codex（小X）是 CLI 执行器，只能跑本地脚本/CLI，不能直接附着 Electron GUI。GCU 无障碍枚举不到该工具窗口（`listWindows` 为空、`getApp` 20s 超时），无法自行点弹窗或读模拟器界面。
- [已铺环境] `_tools/wx-auto/`：本地 `npm i miniprogram-automator@0.13.0`（未全局装）；`probe.js`（connect/launch 双模式，收集 console/exception、截图到 `shots/`、读榜单 KV `sleep_depth/droplets/cleanup/tide`，输出 `report.json`，不 close 用户窗口）；`raw-ws.js`（裸 WebSocket 探测各命令回包）。
- [卡点·实测] CLI `auto --project <minigame> --auto-port 9420 --trust-project` 起服务成功；`Tool.getInfo` 正常回包（工具层 ws 通，version 2.02.2611301 / SDKVersion 3.18.2）；但 `App.getCurrentPage` / `App.getPageStack` / `App.enableLog` 全部 3s 超时——AppService 运行时代理未挂载。日志显示 AppService 跑在 `PROJECT-LITE` 进程，未见 automation 代理连接记录，也未见「automation enabled success」。
- [旁证·官方/社区] 自动化需在 工具「设置→安全设置→服务端口」单独开启「自动化测试」（与 HTTP 调试是两项），并完成项目信任确认，见到 automation enabled 提示才算挂上；原版 automator 在新工具上 Page/Element 选择器整族可能不响应，仅 `App.evaluate` 注入代码可用。
- [待用户 GUI 确认（我看不到弹窗）] ① 安全设置→服务端口→打开「自动化测试」开关；② 重开项目若弹信任/授权框点允许；③ 命令行/日志出现 automation enabled success。
- [恢复方式] 开关确认后：`cd _tools/wx-auto`，`node probe.js`（connect 模式，9420），读 `report.json` 与 `shots/` 截图。Codex 后续可复用同一脚本。
- [备注] SDK `launch()` 在 Windows 因 spawn `.bat` 未走 shell 而拉起失败；当前走「手动 `cli auto` + `automator.connect({wsEndpoint})`」模式。产物包本身静态检测已通过（见上条台账），运行时行为仍待真机/模拟器验收。

## 2026-12-19　真机全服榜三项修复落地（水滴口径改累计 / 去假人 / 昵称头像通道核实）

- [诉求] 真机反馈：榜单只看到 9 名、拖不动；号里 6000 多滴、榜上只 300 多；没有昵称头像。
- [拍板口径] ①水滴总榜比**生涯累计水滴**（对齐存档）；②真机与调试包**不补假人**，只显真实上榜者，空榜走空提示；③这版接微信授权昵称头像。
- [CC 落地·RankBridge.cs] `GetMyValues(Droplets)` 的总榜 `month` 由「本月账本增量」改为 `SleepBugSave.I.CleanupTotal`（Clamp 0..MaxCleanupTotal），与清理榜生涯口径一致；day/week 仍留账本窗口增量（一期 Tab 隐藏）；潮涌 `TideBest`、深度、清理口径未动。
- [CC 落地·RankPanel.cs] 删除 `ApplyServerRows()` 整段 `#if SLEEPBUG_DEV` 假人兜底与 `AppendDevFakeRows()` 方法；服务端返回多少真人渲染多少，0 行走 `TxtEmptyList`；编辑器本地 Stub 保留（不进真机包）。行结构补 `avatar` 字段，名次右侧新增 24×24 头像位：URL 空/非 http(s)/失败显昵称首字色块占位，非空经 UnityWebRequestTexture 异步加载并缓存，失败静默回退。
- [CC 落地·RankServer.cs] 新增本地缓存 `sb_rank_nickname`/`sb_rank_avatar_url`（PlayerPrefs）与 `CacheProfile(nickname, avatarUrl)`（空串不覆盖）；`UploadMetric()` 由传空串改为上报缓存值，服务端空串不覆盖规则保留。
- [通道核实结论·昵称头像不可用] SDK 封装有 `WXBase.CreateUserInfoButton` / `WX.GetUserInfo` 入口，但官方文档当前标注「用户头像昵称获取规则已调整」：`wx.getUserInfo`/`createUserInfoButton` 收回真实头像昵称，统一返回默认灰头像与昵称「微信用户」；小游戏侧无 `<button open-type=chooseAvatar>`/昵称填写组件等价能力。故本次**未调授权接口**，避免拿占位值当真实数据上报、避免无意义弹窗；真机仍显「深海旅人+openid 尾号」与首字占位。后续平台若重开，授权回调里调 `CacheProfile` 落缓存即可随 upload 生效，无需再改上报契约。
- [验证] CC 侧 `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有无关 warning（TideWellPreview/RankBridge CS0649）原样保留、未新增；未进 Play、未截图、未出包、未部署云函数。CC 工作记录已写入工程 `Docs\工程工作记录.md`（含路径与回滚方式）。
- [待真机验收] 水滴总榜分数与存档累计对齐；空榜/真人少时只显真实行、可滚动；头像位占位表现；旧云端已存分数按 max 覆盖不回退。
- [遗留/二期] 真实昵称头像受平台能力限制，待开放再接入；日/周榜服务端记账、榜单反作弊（本地账本可改档/加密/日增上限/服务端校验）、套餐 2026-12-27 到期续费，照旧挂账。

## 2026-12-19　[玩法] 上浮/反应动画期间长按挂起，播完接续蓄力（CC 落地，#309）

- [诉求] 点一下触发 Charge→Up 上浮动画；动画播放过程中按住想长按蓄力，当前按压无反应（意图被吞或被改成续接短按/重开蓄力）。要求动画期间按下并保持→挂起长按意图，当前动画播完回 Idle 后接续长按蓄力。
- [拍板口径] ①三段（Charge/Up/Reaction）统一挂起；②挂起段不计蓄力、不形变、不冒海雪，蓄力计时从接续进 Charge 这一刻起算；③ChainRise 续接短按替换为长按挂起。
- [CC 落地·JellyViewController.cs] `BeginHold` 非 Idle 态只记录挂起意图并返回 true，不计时/形变/冒雪/置 HoldAnim/不产生位移；新增 `ArmIdlePress`/`TryResumeSuspendedPress`/`ClearSuspendedState`/`ClearSuspendedPress`/`ResetHoldTimingOnChargeEntry`；在 `SyncPhaseFromAnimator` 与 `FinishRise` 回 Idle 时机接续挂起长按（含 Reaction 播完），真正进 Charge 才重置蓄力计时/形变/海雪/蓄满判定；`ReleaseHold` 挂起分支清意图返回 0、不收深度；`CancelPress` 及 `Spawn/PlayAmbientIdle/BindAnimator/RespawnEquipped/OnDestroy` 重置路径均清挂起态。`ChainRise`/`RestartPulse` 方法保留，仅 `TryClick` 原逻辑调用。
- [CC 落地·InputHandler.cs] 按下帧即便只是挂起也置 `_jellyStarted=true`，保证松手/丢帧兜底/滑收集物都能清挂起；面板打开等屏蔽分支调 `ClearSuspendedPress()`，不接续、不打断当前动画。
- [验证] CC 侧 `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有无关 warning 原样保留、未新增；未进 Play、未截图、未出包。CC 工作记录已写入工程 `Docs\工程工作记录.md`（含路径与回滚方式）；任务书 `Docs\CC任务_上浮动画期间长按挂起接续蓄力.md`。
- [待真机验收] 三段动画中按住→播完自动接续蓄力（形变/海雪/3 倍）；挂起段松手不收深度、不产生上浮；滑收集物清挂起；不出现挂起残留跨段。
- [遗留] 榜单三项修复代码亦未重出包，现有 `Builds/SleepBug_WX/minigame` 仍为改动前旧包，真机验收前需 batchmode 重出调试包。

## 2026-12-19　[玩法] 点击链路停用重开蓄力，Up 段重播一段不叠加（CC 落地，#310）

- [诉求] 连续点击会一段接一段往上叠的上浮观感；要求去掉 Charge 段「重开蓄力」，Up 段再点改为重播一段、不叠加累计。
- [拍板口径] ①Charge/融合段再点忽略，不调 `RestartPulse`；②Up 段重播：起点取当前实时位置，目标=当前位置+一段 RiseMeters（短按 1 倍，不走 3 倍），曲线与动画从头重播，不补旧段剩余位移、不累加多段距离；③Reaction 段维持不响应。
- [CC 落地·JellyViewController.cs] `TryClick` 在 Charge/`_interruptBlend` 分支直接 `return false`，不再 `RestartPulse`（方法体保留未清理）；`CanAcceptClick` 同步收紧——Charge/融合段始终 false、Reaction false、Up 放行供重播；`ChainRise` 位移规则复核符合（起点当前位置、`_riseT=0` 重播、`_longRise=false/_riseMul=1`），仅补注释。按压挂起链路、音效、动画机、UI 及其他脚本未动。
- [验证] CC 侧 `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有无关 CS0649 warning 原样保留；未进 Play、未截图、未出包。CC 工作记录已写入工程 `Docs\工程工作记录.md`；任务书 `Docs\CC任务_点击链路停用重开蓄力_Up重播不叠加.md`。
- [待真机验收] Charge 段再点不重开蓄力；Up 段连点重播一段、不出现多段叠加累计上浮；Reaction 不响应。
- [遗留] 榜单三项修复 + 上一轮长按挂起 + 本轮点击链路改动均未重出包，现有 `Builds/SleepBug_WX/minigame` 仍为旧包，真机验收前需 batchmode 重出调试包。

## 2026-12-19　[玩法] Up 态短按重播一段 + 长按挂起接续分流（CC 落地，#311）

- [诉求] 上一轮重播只挂在 TryClick 链路，真机按压走 BeginHold 被挂起，导致连续点击接不上 Up 动画。
- [拍板口径] ①Up 态按下先重播一段（起点当前位置、一段 RiseMeters、不补旧段不累计）；②快松=短按 1 倍收尾；③按住超短按窗口转挂起，播完回 Idle 接续蓄力；④Charge/Reaction 维持挂起不重播不重开。
- [CC 落地·JellyViewController.cs] `BeginHold` 新增 Up 分支：先 `ChainRise` 重播，置 `_fingerDown`/`_upReplayPress` 按压标记，不置 HoldParam、不做蓄力形变/海雪；分流窗口 `UpReplayTapWindow=HoldGrace`（0.2s），窗内松手套短按 1 倍；超窗由 `TickHold` 调 `SuspendUpReplayPress()` 转现有挂起流程，回 Idle 后 `TryResumeSuspendedPress` 接续蓄力。`ReleaseHold`/`ClearSuspendedState`/`ClearSuspendedPress`/`CancelPress`/重开/待机/销毁路径补齐 `_upReplayPress` 与挂起标记清理；连点抬手后 `_fingerDown` 复位，不挡下次重播。位移口径未改。
- [验证] CC 侧 `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 原样保留；未进 Play、未截图、未出包。CC 工作记录已写入工程 `Docs\工程工作记录.md`；任务书 `Docs\CC任务_Up态短按重播长按挂起分流.md`。
- [待真机验收] Up 态连点每次重播一段、不叠加累计；快松短按 1 倍；按住超 0.2s 转挂起、播完接续蓄力；Charge/Reaction 不响应；无状态残留。
- [遗留] 榜单三项修复 + 长按挂起 + 点击链路 + 本轮分流均未重出包，现有 `Builds/SleepBug_WX/minigame` 仍为旧包，真机验收前需 batchmode 重出调试包。

## 2026-12-19　[玩法/音频] 长按改三档蓄力（1s/2s/3s）+ 上行进阶嘟音（CC 落地，#312）

- [诉求] 长按由两档（短按 1x / 蓄满 3x）改三档进阶：按住满 1s/2s/3s 各一档，高度递增；每档一声「嘟」音调逐级升高；补进阶音效。
- [默认口径·常量可调] 按下起算：<1s 短按 1x；1s=2x/523.25Hz(C5)，2s=3x/659.25Hz(E5)，3s=4x/783.99Hz(G5)；超 3s 封顶第 3 档。倍率同步视觉高度（RiseMeters×倍率）与深度入账（ShortTapMeters×倍率）。用户超时未回，按推荐默认落地，数值提成常量待真机后调。
- [CC 落地·JellyViewController.cs] `_holdCharged` 二态替换为 `_chargeTier(0–3)`+`_chargeTierBeeped`，移除 `_chargeFreezeAt`；类顶部新增时长/倍率/频率常量；`TickHold` 按 `Time.time-_pressAt` 判档，跨阈值升档、每档嘟音只响一次（跳档逐档补响）；挂起段/Up 重播段不计档；`ReleaseHold` 按档取 `_riseMul`，`BeginRise` 沿用；`ResetChargeTier()` 覆盖全部重置/清理路径。
- [CC 落地·SleepBugAudio.cs] 新增 `PlayChargeTierBeep(int tier)`：`AudioClip.Create` 生成 0.12s 带包络短正弦并缓存，`OneShot` 播放、音量 0.40；静音/缺轨/非法 tier 静默返回；未新增音频素材。
- [验证] CC 侧 `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 原样保留；未进 Play、未截图、未出包。CC 工作记录已写入工程 `Docs\工程工作记录.md`（含常量取值与回滚）；任务书 `Docs\CC任务_三档长按蓄力与进阶嘟音.md`。
- [待真机验收] 三档升档节奏与高度梯度；三声嘟音上行不重复；跳档补响；短按仍 1 倍；挂起/重播段不误计档。
- [遗留] 本轮及此前批次（榜单三项/长按挂起/点击链路/Up 分流/三档蓄力）均未重出包，现有 `Builds/SleepBug_WX/minigame` 仍为旧包，真机验收前需 batchmode 重出调试包。

## 2026-12-19　[玩法/音频] 三档蓄力提示音定稿素材版接入引擎（CC 落地，#313）

- [诉求] 三档达档提示音样音定稿后，替换工程内代码生成的正弦嘟音，接入素材 WAV。
- [选型过程] 先后合成机械正弦版（被否：太机械）→ 水下闷柔版（低通+颤音+回声）→ 冒泡版（小/中/大泡递进）；最终参考摆摊王 `sfx_select.mp3` 波形质感定稿。参考音实测 0.267s、峰值 0.599、能量集中 200–1000Hz（中心约 480Hz）、快起音后快速指数衰减、1k 以上几乎无高频毛刺；定稿三档沿用同款「快起音+指数衰减+中低频暖闷」包络。
- [定稿素材] `Resources/Audio/Sfx/sb_charge_tier1.wav`（392Hz/0.16s/峰值 0.42）、`sb_charge_tier2.wav`（494Hz/0.18s/0.50）、`sb_charge_tier3.wav`（587Hz/0.20s/0.59）；44.1kHz/单声道/16bit。样音与合成脚本留存于主项目 `音效样音_20261219_三档蓄力嘟音/`。
- [CC 落地·SleepBugAssets.cs] 新增 `SfxChargeTier1/2/3` 三条路径常量指向上述素材。
- [CC 落地·SleepBugAudio.cs] `PlayChargeTierBeep(int tier)` 改为按档 `LoadSfxCached` 取素材（走现有缓存+解码），`OneShot(clip, 1f, 1f)` 直出；删除 `_chargeTierBeepClips` 字段、六个 `ChargeTierBeep*` 常量及 `AudioClip.Create/SetData` 正弦生成分支；静音/缺轨/非法 tier/素材缺失静默返回，不回退旧正弦、不刷 warning。
- [未动] `JellyViewController.cs` 档位时长/倍率/Hz 常量/计数/调用点全部未改；旧 `sfx_*`/`sb_*` 回退素材与其他音频链路未动。
- [验证] CC 侧 `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 原样保留；未进 Play、未截图、未出包。CC 工作记录已写入工程 `Docs\工程工作记录.md`；任务书 `Docs\CC任务_三档蓄力素材音效接入.md`。
- [待真机验收] 三档提示音质感与响度梯度、三声不重复、跳档补响；素材在微信/WebGL 端正常解码出声。
- [遗留] 榜单三项/长按挂起/点击链路/Up 分流/三档蓄力/本轮素材接入均未重出包，现有 `Builds/SleepBug_WX/minigame` 仍为旧包，真机验收前需 batchmode 重出调试包。

## 2026-12-19　[美术/贴图] 海龟新 Base_color 贴图更新 + 规格统一到 512/PNG（主 Agent 素材处理，#314）

- [诉求] 用户提供 Tripo 新导出的海龟 `Material_tripo_..._Base_color.png`，更新进引擎；贴图大小与格式跟其他角色统一。
- [勘查] 工程角色贴图现状：Cannonball/Crown/Zhangyu/Mofang 512² RGB、Pangxie 1024² RGB、ShuiMu 256² RGB；附件新稿 1024²/1085.2KB/12.2 万色/alpha 全 255 不透明。规范口径：`31-图片导入设置规范.md` 与 `Docs/Art到Resources资源规范.md` §2.1 角色贴图 max 512、PNG。
- [规格定档] 512×512、RGB 模式（对齐其他角色 RGB，非 P 索引）、FASTOCTREE 量化 256 色 + FloydSteinberg 抖动、optimize 压缩；落地后 217.8KB/256 色。
- [落地] 覆盖 `Assets/Art/Characters/Turtle/Turtle_Base_color.png`；`.meta`（GUID `8adc7bc66892c4e4fa79e31b56429cd7`）保留未动，`M_TurtleLit.mat`/`M_TurtleGel.mat` 两材质 `_BaseMap` 引用命中、无悬空；全工程扫描该 GUID 仅 meta + 两材质，无第二份残留旧图。
- [备份] 覆盖前旧版（1024²/1096.7KB）备份至 `Art/Characters/Turtle/_backup/Turtle_Base_color_20261219_1024旧版.png`。
- [未动] `Resources/Characters/Turtle/` 仍只有 mat/prefab/anim，不放贴图（与 Pangxie 现状一致，贴图在 Art 侧被材质 GUID 引用，打包随材质带上）；meta 导入设置未改（其他角色 meta 同为 2048 上限，源图已 512，实际导入纹理即 512）。
- [中间产物] 对比样图 `3D文件/海龟角色/_tex_compare/`（A 512高质量 / B 512量化256 / C 512量化128 / D 1024对照，另 B2/A2 RGB 版）；落地脚本 `3D文件/海龟角色/gen_turtle_tex_final.py`，探测脚本 `_probe_*.py` 留存待清理。
- [待真机验收] 龟壳盾纹/五官/粉色爱心贴片在低模剪影下观感；量化后暗部渐变的轻微色阶是否可接受。未进 Play、未截图、未出包。
- [遗留] 本轮贴图与三档素材音效均未重出包，真机验收前需 batchmode 重出调试包。

## 2026-12-19　[引擎/榜单] 修复采样基线未对齐、存量被当增量裁计入日账本（CC 落地，#315）

- [诉求] 真机/编辑器 Console 两条 Warning：`单次采样水滴增量异常，已裁剪 delta=7937 max=147`、`单次采样清理增量异常，已裁剪 delta=263 max=30`；排查榜单水滴对不上（老号 6000+ 滴，榜单仅 300 多）是否由此触发。
- [勘查结论] 本地存档 `droplet=cleanupTotal=7975`，口径一致无分裂。总榜直取生涯 `CleanupTotal`/`TotalTrashMeets()`，不经此护栏；被裁的只是日/周账本 `dropsGain`/`meetsGain`。
- [根因·CC 只读排查] ① `SampleNow` 在存档对象/`Data` 不可读时按 0 继续采样，留下当天 0 值基线；存档稍后恢复时全量差值进增量分支。② 水滴/清理异常分支裁剪后仍 `entry.dropsGain += delta` / `entry.meetsGain += meetsDelta`，把无法解释的存量当成当天所得入账。
- [CC 落地·RankBridge.cs 三处] 1) 存档不可读（`save==null` 或 `Data==null`）跳过本次采样，不改基线字段、不写账本，保留 forcePersist 落盘语义，不再用 0 建基线；2) 水滴超 `maxDelta` 视为基线不连续，本次不增 `dropsGain`，`cleanupBaseline` 重定位到 `cleanupTotal - dropsGain`（Clamp `[0,MaxCleanupTotal]`），同步 `_lastCleanupTotal/_lastSampleRealtime`；3) 清理分支同口径，`meetsBaseline` 重定位到 `trashMeets - meetsGain`（Clamp `[0,MaxTotalTrashMeets]`）。
- [未动] 护栏阈值 `MaxSampleDropsPerSecond=200`/`MaxSampleMeetsPerSecond=50`/单日上限 100000 全部未改；总榜生涯口径、玩法水滴获取消耗、音频链路、UI 排版未动；`ReconcileLedgerWithSave` 早退与恢复顺序本次未调整。
- [验证] CC 侧 `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 原样保留、未新增；未进 Play、未截图。CC 记录已写入工程 `Docs\工程工作记录.md`；任务书 `Docs\CC任务_榜单采样基线未对齐排查.md`、`Docs\CC任务_榜单采样基线未对齐修复.md`。
- [待真机验收] 日/周榜不再把历史存量当当日增量；异常跳变不回填历史、不虚增周榜；总榜生涯值正常上报。
- [遗留] 本轮榜单基线修复、三档素材音效、海龟贴图均未重出包，现有 `Builds/SleepBug_WX/minigame` 仍为旧包，真机验收前需 batchmode 重出调试包。

## 2026-12-19　[引擎/玩法] 长按 0.7s 打断当前动画直进蓄力（CC 落地，#316）

- [诉求] 连点过程中插入长按，现状要等上一段动画播完才接续蓄力，等待/打断时间长、节奏拖；改为连点中再按，按住满 **0.7s** 判定长按，立即打断当前动画切蓄力，不等播完，手感跟手。
- [现状链路] `BeginHold` 三分支：Up 态 `ChainRise` 重播 Up（`_upReplayPress`）；非 Idle 态挂起（`_holdSuspended`）；Idle 直接进蓄力。挂起/重播态原等动画自然播完回 Idle 再接续蓄力，期间不计时/不形变/不冒海雪。
- [CC 落地·JellyViewController.cs]
  - 新增 `public const float HoldInterruptSec = 0.7f;`；`HoldGrace`/`UpReplayTapWindow=0.2s` 短按窗口保留未动。
  - `TickHold()`：`_holdSuspended` 与 `_upReplayPress` 满 0.7s 调新增 `InterruptToCharge()` 直接打断当前动画进 Charge，不再等自然播完；不足 0.7s 短按松手仍走原 1 倍收尾。
  - `InterruptToCharge()`：当前实例位置记为新 `_basePos`，清位移/海雪/音效/挂起重播标记，`CrossFadeInFixedTime("Charge", RestartBlend, 0, 0f)` + `HoldParam=true` + `PlayCharge`；进 Charge 重置 `_pressAt=Time.time`、档位、形变、海雪时间，三档从打断这一刻重新起算；当前已在 Charge 则不重开、不打断自己。
  - 面板屏蔽仍由 `ClearSuspendedPress → ClearSuspendedState` 丢弃挂起意图，`_pressAt`/档位/形变清零不残留。
- [未动] 三档时长 1/2/3s、倍率 1/2/3/4、嘟音音高与素材、总榜/存档口径、UI 排版、其他音频链路未改；`InputHandler.cs` 无需改动。
- [验证] CC 侧 `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 原样保留、未新增；未进 Play、未截图。CC 记录已写入工程 `Docs\工程工作记录.md`；任务书 `Docs\CC任务_长按0.7s打断直进蓄力.md`。
- [待真机验收] Up/挂起中长按满 0.7s 立即打断进蓄力，不等动画播完；短按松手、Charge 中连点不重开、面板屏蔽丢弃挂起三项行为不变；三档计时从进 Charge 起算。
- [遗留] 本轮长按打断、榜单基线修复、三档素材音效、海龟贴图均未重出包，真机验收前需 batchmode 重出调试包。

## 2026-12-19　[引擎/音频] 三档达档音统一复用 sb_pick_soft（CC 落地，#318）

- [诉求] 三档长按蓄力达档提示音不再分档播放不同素材，三档统一复用现有拾取软物素材 `sb_pick_soft.wav`（`SleepBugAssets.SfxPick`）。
- [现状] 原 `PlayChargeTierBeep(tier)` 按 1/2/3 分别加载 `sb_charge_tier1/2/3.wav`；`sb_pick_soft` 已被 `Collect()` 普通拾取（0.40f）使用。素材实测 0.260s、单声道 16bit、主频 328.4Hz、peak 0.501、RMS 0.092。
- [CC 落地·SleepBugAudio.cs / SleepBugAssets.cs]
  - `PlayChargeTierBeep`：tier 1/2/3 统一取 `SleepBugAssets.SfxPick`，不再按 tier 区分素材；非法 tier、`_sfx == null`、`_muted`、素材缺失仍静默返回；`OneShot(clip, 1f, 1f)` 音量音调保持现状。XML 注释同步改为三档共用 sb_pick_soft。
  - 全局搜索确认 `SfxChargeTier1/2/3` 除 `SleepBugAudio.cs` 外无引用后，删除这三个常量定义及注释；`sb_charge_tier1/2/3.wav` 与 `.meta` 素材保留未删。
- [未动] 档位判定、倍率 1/2/3/4、时长 1/2/3s、0.7s 打断、上浮挂起接续、普通拾取 `Collect()` 的 0.40f 调用、其他音效链路与素材未改；`JellyViewController.cs` 无需改动。
- [验证] CC 侧 `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 原样保留、未新增；未进 Play、未截图。CC 记录已写入工程 `Docs\工程工作记录.md`；任务书 `Docs\CC任务_三档达档音复用pick_soft.md`。
- [待真机验收] 三档达档瞬间都播 sb_pick_soft；普通拾取音行为不变；档位/倍率/打断逻辑不受影响。
- [遗留] 旧 `sb_charge_tier1/2/3.wav` 素材暂留待确认后清理；本轮改动未重出包，真机验收前需 batchmode 重出调试包。

## 2026-12-19　[引擎/玩法] 档3长按 50% 概率弹头顶表情飘标（CC 落地，#319）

- [诉求] 长按满 3 秒（档3）后，50% 几率在角色头顶显示一个表情飘标。
- [现状] 现有反应飘标机制：`ShowAlertMark()` 从 `AlertSpritePool`（`T_AlertMark_00`…`09`）随机抽表情，懒创建 `ReactionAlertMark` 挂 `_instance` 头顶，`AlertLifetime=1.0s` 后自动隐藏；重置/换形态走 `ClearAlertMark()`。原为点戳反应 Idle3 附加表现。
- [CC 落地·JellyViewController.cs]
  - 新增 `public const float ChargeAlertChance = 0.5f;`。
  - `TickHold()` 档3首次达档（`_chargeTier` 升入 3）后判骰：`if (_chargeTier == 3 && Random.value < ChargeAlertChance) ShowAlertMark();`；仅本次按住首次升档掷一次，后续 `tier <= _chargeTier` 提前返回不重复弹；短按/档1/档2 不触发。
  - 复用现有飘标：不新建节点/材质/贴图，不改 1.0s 时长、世界尺寸、头顶间距、表情池；不调 `PlayReaction`/`PlayUiAlert`，不切 Reaction 动画、不打断蓄力；达档音仍由 `PlayChargeTierBeep` 播。
- [未动] 档位判定、倍率 1/2/3/4、时长 1/2/3s、0.7s 打断、上浮挂起接续、表情池与现有反应态代码、其他音频/贴图素材未改。
- [验证] CC 侧 `dotnet build Assembly-CSharp.csproj` 0 error，8 条既有 CS0649 warning 原样保留、未新增；未进 Play、未截图。CC 记录已写入工程 `Docs\工程工作记录.md`；任务书 `Docs\CC任务_档3长按50%概率弹头顶表情.md`。
- [待真机验收] 档3 约 50% 概率头顶弹表情飘标，1s 自动隐藏；短按/档1/档2 不弹；蓄力不被打断；无反应音/提示叮叠加。
- [遗留] 本轮改动未重出包，真机验收前需 batchmode 重出调试包。

## 2026-12-19　[美术/资产] 头顶表情贴图替换为颜文字 emoji（#320）

- [诉求] 把现有手绘小水母表情（`T_AlertMark_00…09.png`）换成参考截图风格的日式颜文字符号表情。
- [可行性勘查] 运行时动态文字路线不可行：工程字体小赖 SC 仅覆盖 4/50 颜文字符号、微软雅黑 29/50，缺 `ʚ ɞ ʕ ʔ ʖ ʘ ͡ ͜ʖ ᴥ ◜◝` 等装饰字，WebGL 不能随便换系统字体会出豆腐块；改为离线渲染颜文字成位图贴图，沿用现有 Sprite 体系。
- [落地] 10 条颜文字（`(∩∩)`/`(≧▽≦)`/`(★ω★)`/`(´･ω･`)`/`(o˘◡˘o)`/`(>ω<)`/`(＾▽＾)`/`(｡•ω•｡)`/`(=ω=)`/`(>Δ<☆)`）逐字符字体回退（msyhbd→msyh→seguisym→arial）渲染为 256×256 RGBA 透明底，填充色 (4,12,18) 与旧图标一致，覆盖 `Assets\Resources\UI\T_AlertMark_00…09.png`；`.meta` 与 GUID 保留不动，Sprite 接线（`ShowAlertMark`/`AlertSpritePool`）无需改代码。
- [校验] 10 张全部 256²/RGBA、alpha[0,255]、不透明像素填充色 (4,12,18)、GUID 未变；字符覆盖逐条验过无豆腐块。
- [备份] 旧 10 张 PNG+meta 备份于 `Assets\Resources\UI\_backup_alertmark_20261219\`，回滚直接拷回即可。
- [待真机验收] 头顶飘标在深海暗底上的可读性（深色细线若偏沉，可改白色版，样片在 `SleepBug\表情颜文字样片_20261219\`）；颜文字辨识度与大小占比。
- [遗留] 本轮改动未重出包；渲染脚本 `3D文件\海龟角色\_render_kaomoji_final.py`，样片目录 `表情颜文字样片_20261219\_final\`。

## 头顶表情放大 100%（颜文字占比 + 世界尺寸翻倍）— 2026-12-19
- [背景] 玩家反馈头顶表情偏小，要求整体放大 100%。
- [资产侧] 渲染脚本目标宽 200→238、起始字号 62→76，10 张颜文字占比放大填满画布（宽 170–238/256、高 55–70），覆盖工程 PNG，规格/GUID 不变。
- [代码侧] CC 落地：`JellyViewController.cs` `AlertWorldSize` 0.4f→0.8f，飘标世界宽高整体翻倍；摆放逻辑/边距/生命周期/表情池/显隐清理未动；编译 0 error，8 条既有 CS0649 warning 未增。
- [待真机验收] 翻倍后飘标是否盖住小角色身体（尤其海龟等已缩 ScaleMul 的形态）；偏大可回调 `AlertWorldSize`；暗底可读性同前一条。
- [遗留] 未重出包；任务书 `Docs\CC任务_头顶表情尺寸翻倍.md`。

## 头顶表情改灰蓝冷白 + 停留拉长 — 2026-12-19
- [背景] 纯白太刺眼，改偏一点灰蓝色；同时停留时间拉长。
- [资产侧] 渲染脚本填充色改为 `(214,224,232,255)`（冷白偏灰蓝），10 张重出覆盖工程，256²/RGBA、GUID 不变；字号/占比沿用上一轮放大版。
- [代码侧] CC 落地：`JellyViewController.cs` `AlertLifetime` 1.0f→1.8f；其余常量、摆放、表情池、显隐逻辑未动；编译 0 error，8 条既有 CS0649 warning 未增。
- [待真机验收] 灰蓝色在暗底的辨识度与 1.8s 停留节奏；偏深/偏久可回调填充色或 `AlertLifetime`。
- [遗留] 未重出包；任务书 `Docs\CC任务_头顶表情停留拉长.md`；`_verify_alertmark.py` 内填充色断言仍写旧深色，复跑前需同步。

## 背景音乐收藏与切换（音乐面板 + 签到 D3 送音乐）— 2026-12-20
- [背景] 签到第 3 天改为送音乐；左上竖排「签到/海榜」下方新增「音乐」入口面板，查看已拥有曲目、点选切换当前 BGM。
- [曲目表] `default` 深海摇篮曲（自带，沿用现有 amb_bgm 回退链）；`guzheng` 古筝流水（首周 D3）；`streambird` 流水鸟鸣（第二周 D3）。资源：`Audio/Amb/bgm_g_guzheng.mp3`、`Audio/Amb/bgm_h_streambird.mp3`（128k mp3，从 bgm_draft 复制，draft 原件未动）。
- [落地] CC 完成：新增 `Core/MusicService.cs`（曲目表 + `sb_music_owned`/`sb_music_current` 持久化，未知回退 default）、`View/MusicPanel.cs`（music 页 UiModalHost 面板，已拥有可切换标「使用中」，未拥有灰锁+来源）；`SleepBugAudio.ApplyBgmTrack` 换 clip 重播并同步潮汐 BGM；`SignInRewardType.Music`，D3 按周期解析（周期1 古筝/周期2 鸟鸣/周期≥3 兜底水滴×175），GrantTier 幂等落账；清档重置音乐态；`DepthHUD` 槽位 2 加「音乐」入口。编译 0 error，既有 warning 未增。
- [口径备注] D3 水滴×175 仅周期≥3 兜底保留；第二周 D3 才解锁鸟鸣；本次未做商城购买/试听播放。
- [待真机验收] 切歌是否即时生效、两首曲目音量/音色与默认曲平衡；面板排版与既有签到/榜单一致性；拥有态与选用态重启保持。
- [遗留] 未重出包；任务书 `Docs\CC任务_音乐收藏切换面板.md`；曲目 Id 拼写为 `streambird`（文件与代码路径一致）。

## 音乐徽章图标接线（签到 D3 格 + 音乐面板曲目行）— 2026-12-20
- [背景] 定稿三旋涡卷云纹音乐徽章图标，挂到签到 D3 音乐格与音乐面板曲目行；`default`/`guzheng`/`streambird` 三曲目通用同一枚，不分级。
- [资产侧] 定稿 2048² 稿规整为 512²：黑底白纹 Mask 备用稿 `Masks/T_CodexMask_Music.png`（未引用、未删）；再转透明底白纹 Bio Sprite `UI/Codex/T_CodexBio_Music.png`（512² RGBA、spriteMode=1、alphaIsTransparency=1、PPU100），代码经 `UiSlices.Get("Codex/T_CodexBio_Music")` 取图。规整脚本 `3D文件\海龟角色\_finalize_music_icon.py`、`_make_music_bio_sprite.py`；样片目录 `表情音乐图标_20261220\`。
- [落地] CC 完成：`SignInCellView.cs` 加 `IconMusicRes` 常量与 Music 分支（清 Holo 材质、preserveAspect、缺图隐藏）；`MusicPanel.MakeRow` 行左侧加 40×40 通用徽章（未拥有 InkDim 灰锁/已拥有 InkOn 亮白），名称/来源 x 16→64 避让；点击热区/切歌/持久化未动。编译 0 error，9 条既有 warning 未增。
- [待真机验收] 徽章在签到格与面板行的尺寸/清晰度与对齐；未拥有灰锁态辨识度；三行图标一致性。
- [遗留] 未重出包；任务书 `Docs\CC任务_音乐图标接线签到格与音乐面板.md`；Masks 黑底备用稿未引用、未删。

## 章鱼/螃蟹贴图降红（饱和度微调）— 2026-12-20
- [背景] 玩家反馈章鱼（Zhangyu）、螃蟹（Pangxie）材质偏红，要求把红色饱和度降一点点。
- [勘查] 生效材质为 `M_ZhangyuLit`、`M_PangxieLit`（Gel 未被 prefab 引用）；角色主色来自贴图底色，材质 Emission/Fresnel 仅弱同色烘托（Emission 强度 0.1）；`_Saturation 1.4` 是全角色统一基准，不动。
- [落地] 两张 `Base_color.png` 经 `ImageEnhance.Color` 0.85 降饱和覆盖工程：Zhangyu 512² Sat 0.733→0.676、Pangxie 1024² Sat 0.653→0.601；尺寸/alpha/meta/GUID 保留。材质 `_Saturation` 与其他角色贴图未动。
- [备份] 各角色目录 `_backup_red_20261220\` 存原件 PNG，回滚拷回即可。
- [待真机验收] 暗底红感是否收敛到位；偏深/偏淡可回调 enhance 系数（0.80 更淡 / 0.90 更艳）。
- [遗留] 未重出包；脚本与预览 `角色材质_降红_20261220\`。

## 2026-12-20 主图标 PSD 导出替换（水滴/设置/潮涌井）
- [背景] 用户在 `UI\主图标.psd`（256²）重设计底栏三玩法图标，要求导出图层、按 256 规格替换进工程；水滴为全局通用货币图标，所有复用处跟这一枚。
- [执行] 解析 PSD 三像素图层，裁 alpha 包围盒后按旧图占比等比居中适配到 256² 透明底；覆盖 `Resources\UI\S_DropDot.png`（水滴，通用）、`S_IconGear.png`（设置）、`S_IconTide.png`（潮涌井）；meta/GUID/spriteMode=1/PPU100 保留未改。
- [核对] 底栏入口仅 DropChip/GearBtn/TideWell 三个，与图层一一对应；`T_DropIcon_Idle_00` 旧序列帧无代码引用，未动；未改任何代码。
- [风险] 新设置齿轮为纯黑+中心白环，叠深蓝暗底齿身偏暗、辨识度待真机确认；必要时反浅蓝白或加浅色描边。
- [备份] 旧三图存 `主图标_样片_20261220\_backup_20261220\`；落地脚本/预览同目录 `主图标_样片_20261220\`。
- [遗留] 未重出包；UI 真机验收由用户进行。

## 2026-12-20 工程代码提交并推送 GitHub
- [背景] 用户要求把当前代码存一份上传 GitHub；仓库已存在远程 `bingoo0327/SleepBug`（main）。
- [勘查] 未跟踪 1747 文件 / 946MB；排查出宣发 mp4 录屏 341.72MB（单文件 168MB 超 GitHub 100MB 硬限）、3D 源工程(mb/ma/blend/mel)、探针产物、根目录海报/KV/图标/样音样片素材；确认工程内无 Library/Temp/Build 生成物泄露，云函数与客户端无服务端私钥硬编码。
- [范围] 用户拍板「仅工程代码与资源」：纳入 SleepBug_unity 工程 + Docs + _tools 脚本 + 根目录清单 md/csv + 更新后的 .gitignore；根目录素材目录本次不纳入，保留本地未跟踪。

## 2026-12-20 章鱼/螃蟹自发光降红（EmissionColor 去饱和 50%）
- [背景] 上一轮贴图降饱和后，用户指出偏红主因在材质球自发光颜色红色饱和过高，要求把自发光红色偏向减少 50%。
- [勘查] Shader `SleepBug/CharacterGlow`，自发光由 `_EmissionColor` 经 glow 驱动、bloomAdd 同源；prefab 仅引用 Lit 材质（Gel 未引用）；`_FresnelColor` 为边缘光，用户未提、不动。
- [口径] 对比 A（红通道 ×0.5）/ B（向亮度灰去饱和 50%）后，用户拍板 B：去饱和 50%。
- [落地] 章鱼 Emission `(0.406,0.104,0)→(0.283,0.132,0.080)`；螃蟹 `(1,0.42,0.22)→(0.764,0.474,0.374)`；其余参数与贴图未动，未改代码 / 预制体。
- [备份] 原 `.mat` 存各角色目录 `_backup_red_20261220\*.mat.bak`。
- [待真机验收] 暗底红感收敛度；去饱和后偏灰暖，必要时回调比例。
- [遗留] 未重出包；三档对比预览 `角色材质_降红_20261220\_emission_compare.png`。
- [执行] 提交 `cb6feef`（408 文件，95.48MB，最大单文件 7.31MB），经本地代理 127.0.0.1:15715 推送，本地与远程 main 已同步。
- [排除规则] .gitignore 新增忽略：mp4/mov/webm 录屏、mb/ma/blend/mel/tx 源工程、.done/.err 探针产物、tools/ 外部二进制、_anim_slim_work/ 瘦身备份、**/_backup*/ 与对应 meta、node_modules、_tmp_binary。
- [风险提示] SleepBugTrack.cs 的 DataNexus 段密钥/AppID/云环境 ID 为客户端可见参数；仓库公开需知悉。
- [遗留] 1340 个素材文件本地未跟踪，未上传；未纳入素材后续如需补传可再定范围。

## 2026-12-20 底栏三图标按重绘 PSD 再次导出替换（水滴/设置/潮涌井）
- [背景] 用户在 `UI\主图标.psd` 重绘三图层并保存，要求再导出一次替换进工程。
- [执行] 沿用既有口径：256² RGBA 透明底、裁 alpha 包围盒按旧占比居中适配；映射 水滴→S_DropDot（全局通用）/设置→S_IconGear/潮涌井→S_IconTide；meta/GUID 保留未改。
- [核对] 落地均为 256×256 RGBA；占比水滴 0.59/0.82、齿轮 0.80/0.80、潮涌井 0.77/0.80；齿轮改浅色渐变，上一轮暗底偏暗风险消除。
- [备份] 上一轮版本存 `_backup_redraw_20261220\`，9 月原始旧版存 `_backup_20261220\`。
- [遗留] 未重出包；UI 真机验收由用户进行。

## 2026-12-20 音乐模块补 DN 埋点三事件（面板打开/首次领取/选用切歌，交CC）
- [背景] 音乐收藏切换与签到 D3 送音乐落地后，曲目拥有/选用态仅存本地 PlayerPrefs，DN 行为埋点缺失；用户拍板只补埋点、曲目状态不上云，三事件全要。
- [落地·CC 模型 deepseek-flash] `SleepBugTrack.cs`：`TrackEvent` 末尾加可选 `string trackId=null`，`EventPayload` 加 `track_id`，既有签到调用兼容；`MusicService.cs`：`Grant` 仅首次新获得上报 `music_unlock`（signin/music/1/id），`SetCurrent` 仅切歌成功上报 `music_select`（select/music/0/id）；`MusicPanel.cs`：`OnShown` 防重上报 `music_panel_open`（open/none/0），`OnHidden` 重置标记。
- [口径] 三事件走现有 `SleepBugTrack.TrackEvent` → `trackEvent` 桥；编辑器/非微信只打日志，失败不阻断；未改 dn-sdk.js/云函数/曲目表/面板排版/音效。
- [验证] Assembly-CSharp 编译 0 error，9 条既有 warning 未增；未进 Play/截图/出包/git。会话 `298c0da3-4188-4387-8533-7979458caab3`；任务书 `Docs/CC任务_音乐模块补DN埋点三事件.md`；工程台账已由 CC 追加。
- [遗留] 未重出包；真机验收三事件是否入库（DN 日志 code=0）；曲目云端存档为二期欠账。

## 2026-12-20 出调试包真机内测（包体超标根因处理 + 重出包）
- [背景] 本轮音乐埋点/三图标/降红改动未进包；用户选 A：结束 Unity 进程后命令行出调试包。
- [进程清理] 结束本工程编辑器主进程 41356 + 2 个 AssetImportWorker 子进程，删除残留 `Temp/UnityLockfile`，工程释放后再 batchmode。
- [首轮超标根因] `Assets/Resources/Audio/Amb/bgm_draft/`（55MB/45 文件、代码零引用）被无条件打包，数据包 br 25.09MB + wasm 4.77MB 超 SDK 阈值，SDK 降级 CDN、data-package 未拷贝、首包缺数据。已将该目录连同 `bgm_draft.meta` 移至主项目 `_draft/bgm_draft/`（可逆）。
- [CC 归档] 另清理 Resources 下 3 组被 gitignore 忽略但仍打包的备份目录（章鱼/螃蟹 `_backup_red_20261220`、表情 `_backup_alertmark_20261219`），整体移至 `_draft/backup_excluded_20261220/`（可逆）；Resources 无 `_backup*` 残留，正式材质/贴图在位。
- [出包结果·CC deepseek-flash] batchmode `BuildWeChatMinigameWithDebug` 退出码 0、DoExport=SUCCEED、0 error CS；data-package 15.62MB 正常拷贝、`loadDataPackageFromSubpackage:true`；dn-sdk.js 与模板一致含 trackEvent；cloudfunctionRoot 与两云函数在位；产物内检出 `music_panel_open`/`music_unlock`/`music_select`/`track_id`；调试面板在位。
- [包体口径] 主包 1.15MB（≤4M 合格）、minigame 合计 21.54MB（wasmcode 4.77 + data-package 15.62）。官方现行国内小游戏限额：总包 ≤30M、主包 ≤4M（旧文档 20M 为历史口径；工程 size-report 标注的 20MB 为旧硬编码）。本包 21.54MB 在 30M 限额内，可用于真机内测。
- [产物路径] `Builds/SleepBug_WX/minigame`；失败/中间产物归档 `Builds/SleepBug_WX_prev_20261220_bgmfail`、`..._over20`。
- [遗留] ① 工程 size-report 旧 20MB 限额标注待更新为 30M（脚本改动，另派 CC）；② 真机内测待用户：音乐三事件入库、三图标/降红观感、广告完播/跳过/兜底、云失败兜底、注册/回流上报；③ 内测通过后出正式包提审；④ 未上传、未 git 提交。

## 2026-12-20 排查内测包"资源下载失败"弹窗（CC 只读，定性 B 类工具侧）
- [现象] 调试包在开发者工具弹「资源下载失败 / 长时间未完成资源包下载 / 重启游戏」，但 Console 已有游戏主循环日志。
- [结论] 非产物/配置问题：br 完整无损、MD5 匹配、分包声明+预加载正常、与 12-19 合格包配置一致；根因是工具侧多次 LoadApp 会话重叠（`waiting for previous app to dispose`）竞争分包回调，冷启动缓存 missing，部分会话 60s 下载超时、约 126s 弹兜底窗。同包当天成功启动过两次。
- [口径] `DATA_FILE_SIZE=23,081,334` 为原始 webgl.data 体积（br 16.38MB），字段正确不要改；包体 21.54MB 在现行 30M 限额内，非弹窗原因；`checkVersion()` 在工具环境直接放行。
- [处置] 工具内清全部缓存后重新编译/预览，避免连续点编译预览造成重叠；真机扫码复核。产物无需改代码。
- [会话] CC `03908e51-e8af-4e49-9a20-900dd53e96cd`（deepseek-flash 只读）；工程台账与任务书 `Docs/CC任务_排查内测包分包下载失败.md` 已回填。

## 2026-12-20 调试面板加音乐解锁/试听切换入口（交 CC）
- [背景] 内测时古筝/流水鸟鸣需签到 D3 解锁，正常流程测不到切歌效果；在调试包（SLEEPBUG_DEV）调试面板加音乐调试入口。
- [落地·CC deepseek-flash] `MusicService.cs` 抽私有 `SwitchCurrent` 复用切歌；新增 `DebugUnlockAll()`（全量解锁、不触发 music_unlock）、`DebugSetCurrent(id)`（校验拥有后切歌、不触发 music_select）、`DebugResetMusic()`（复用 ResetProgress）；正式 `Grant/SetCurrent` 埋点与判定原样保留。`SleepBugDebugHud.cs` 「解锁全部角色」下方加「背景音乐」区：解锁全部曲目、遍历 `Catalog()` 生成三首试听按钮、重置音乐。
- [口径] 调试路径不写 music_unlock/music_select，不打开 MusicPanel；按钮随调试面板仅 DEV 包出现，未额外加宏。
- [验证] `dotnet build` 0 error，9 既有 warning 无新增；未进 Play/出包/截图/提交。会话 `42fe43d0-6db4-4773-80b9-4193e0489f69`；工程台账与任务书 `Docs/CC任务_调试面板加音乐试听解锁入口.md` 已回填。
- [遗留] 需重出调试包进工具/真机验收三首试听切换；调试解锁不污染内测埋点。

## 2026-12-20 调试面板加签到周期切换入口（交 CC）
- [背景] 内测只能看到第 1 轮签到格子，测不到第 2 轮 D3 流水鸟鸣 / D7 深海魔方档位。
- [落地·CC deepseek-flash] `SignInService.cs` 新增 `DebugSetCycle(int cycleIndex)`：保留魔方永久账本 / claimHistory / 时钟样本 / 完整性标记，重置本轮掩码与补签、连续天数，`cycleStartDay=今天`，`Refresh(emitEvents:false)` 落盘；不触发 signin/music 埋点、不发奖、不解锁形态。`SleepBugDebugHud.cs` 在「重置本轮签到」下方并排「切到第1轮」「切到第2轮」（各 156 宽），回调播音效、面板打开中则 `SignInPanel.Open()` 刷新。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 既有 warning 无新增；未进 Play/出包/截图/git。会话 `c4d70b45-5546-48ef-96a4-f74d7cb71a11`；任务书 `Docs/CC任务_调试面板加签到周期切换入口.md`；工程台账已由 CC 追加。
- [遗留] 需重出调试包才能在工具/真机看到按钮；跨周漏签口径待用户拍板（现状见对话结论）。

## 2026-12-20 左上入口折叠三角箭头 + 整体下移 50px（交 CC）
- [背景] 主界面左上角签到/海榜/音乐三入口需加折叠箭头：展开显示标签、收起隐藏标签；箭头与三标签整体下移约 50 设计 px。
- [落地·CC deepseek-flash] `DepthHUD.cs`：Canvas 根下新建 `TopEntriesRoot` 容器（左上 leftInset=18、topInset=94，尺寸 64×206，全部走 UiSlices.D/Ds 换算）；容器首行 `TopEntriesToggle` 透明命中板+Button，复用 `UiSlices.ArrowTri`（S_ArrowTri 24×28，默认朝右 ▶）；三标签移入容器，槽位/字号/颜色/打开逻辑原样保留。默认展开、不写存档：展开标签可见可点、箭头 ▶；点击后三标签 `SetActive(false)` 隐藏、箭头绕中心转 180° 朝左 ◀，箭头点击区常驻可点。
- [约束] 未改三标签打开逻辑、深度/底栏、业务代码与美术资源；未进 Play/出包/截图/git。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，8 既有 warning 无新增。会话 `5f16fd19-a749-4d1e-ae9a-59fda69fb82e`；任务书 `Docs/CC任务_左上角入口折叠箭头与下移.md`；工程台账已由 CC 追加。
- [遗留] 折叠/翻转/收起后不挡场景的表现需编辑器或真机验收；随下一次出包进入调试包。

## 2026-12-20 上移中点水母打断上浮、播反应待机（交 CC）
- [背景] Up 上浮过程中点水母本体，现状仍经 `BeginHold→ChainRise` 续接上浮；需求为点本体立即打断上浮、停住位移，随机播 Idle2/Idle3 反应待机；点空白维持连续点击上移。
- [落地·CC deepseek-flash] `JellyViewController.cs` 新增 `TryPlayReactionInterrupt()`：Idle 复用原 `TryPlayReaction()`；仅 Up 态打断——`_basePos=当前位置` 并同步朝向，清上浮/蓄力/挂起标记，复位档位/形变/海雪/尾迹，停音效、`SetHold(false)`，置 `Phase.Reaction` 后 CrossFade 切入 Idle2/Idle3，Idle3 飘标+提示音；两态都不存在则返回 false 不打断。`InputHandler.cs` 本体命中改调打断入口，成功则本次手势不 `BeginHold`、不置 `_jellyStarted`。
- [边界] Charge 蓄力中点本体维持现状（不打断蓄力）；未改深度数值/蓄力档位/收集物/相机/动画 clip。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，9 既有 warning 无新增。会话 `62bc6e81-1f58-4c48-920f-9e017e3238d4`；任务书 `Docs/CC任务_上移中点水母打断上浮播反应.md`；工程台账已由 CC 追加。
- [遗留] 打断后停位/反应切换/回 Idle 恢复需真机验收；随下一次出包进入调试包。

## 2026-12-20 只读排查：潮涌井结算广告点击无响应/延迟（CC 只读，未改代码）
- [现象] 真机结算点看广告：有时点了没反应，有时要等很久才播。
- [A 代码可修缺陷]
  1. 忙锁无超时兜底：`SleepBugAd.Busy` 仅宿主 Update 收到结果才释放；OnClose/OnError/Show fail 一旦丢失，五入口共用锁一直 busy，后续请求被静默忽略。
  2. 实例懒加载无预热：点击才 `CreateRewardedVideoAd` 立刻 Show，无预热/显式 Load；Show 失败销毁实例，下次仍冷启动，首次/失败后等待久。
  3. Host 回调未按 nonce 隔离：每次 Show 重置 `_completed`，迟到/重复旧回调可能误结束新请求（SleepBugAd 层有 nonce，Host 层未隔离）。
  4. 静默条件无反馈：加载中无提示；busy 时多数入口直接 return；宝箱确认后遇 busy 直接回收不给奖。
  5. 补球入口：源码局内加球已于 2026-11-28 下线，`OnSettleVideoPlus` 未绑按钮且直接加球不走广告；真机若仍见该按钮疑为旧包。
- [B SDK 侧] 素材异步填充、切后台/断网致回调延迟或丢失。
- [C 后台侧] 广告位 ID/资质/频次/填充率需后台核对 + 真机日志确认。
- [修复建议·待拍板] 超时兜底（加载 10s、前台播放 120s 强制复位按失败）；进入玩法/主界面预热广告位；静默条件补可见提示；Host 回调按 nonce 隔离；真机抓 `[SleepBugAd] OnLoad/OnClose/OnError/Show` 日志。
- [会话] `23e2cf99-ad01-42bb-b324-9d535a7e20dd`；任务书 `Docs/CC任务_只读排查结算广告点击无效延迟.md`；本轮未改业务代码。

## 2026-12-20 广告 A 类缺陷修复落地（交 CC）
- [落地] `SleepBugAd.cs`：超时兜底（加载 10s、前台播放兜底 120s，`WaitForSecondsRealtime` 协程，超时 `QueueResult(nonce,false)` → `Complete` → `ClearBusy`，编辑器/stub 不挂超时）；新增 `Preload(reason)` 仅微信端预热不 Show；Host 新增 `_pendingNonce/_adShowNonce`，`QueueResult` 校验 nonce 隔离迟到旧回调；暴露 `IsLoading/CurrentReason`。
- [接入] `DeepSeaBootstrap` 主界面就绪延后一帧预热 tide-double/tide-stamina/morph-trial/reward-box；`TideWellPreview.Awake` 延后一帧预热 tide-double。
- [反馈] 结算双倍失败短显「广告未看完，请稍后再试」，busy 提示「广告加载中」；宝箱确认遇 busy 不再回收、保留入口；体力/试用/补签 busy 处接既有短提示。
- [验证] `dotnet build Assembly-CSharp.csproj --no-incremental` 0 error，9 既有 warning 无新增。会话 `14d04f62-f589-4212-aef3-db2ec5700e90`；任务书 `Docs/CC任务_广告A类缺陷修复.md`；工程台账已由 CC 追加。
- [遗留] 超时/预热/回调隔离效果需真机复核；随下一次出包进入调试包。

## 2026-12-20 后台核对（微信公众平台 深海助眠 wx4e527625e15719d1）
- [广告位·正常] 流量主 5 个激励广告位 ID 与代码逐一一致、全部「已开启」，组件 2026-12-13 过审；昨日激励拉取 856/曝光 530/曝光率 61.92%/点击 128/点击率 24.15%/eCPM 9.87/收入 5.23，有填充。
  - 签到补签 adunit-7f965eddb509bbbc；飘浮宝箱 adunit-b23ac6ba9c2e84e2；结算双倍 adunit-d70df4a0b00105df；试用皮肤 adunit-2963692b017f1836；体力恢复 adunit-a5b584e2ee1026fc。
- [域名·正常] request 合法域名已含 https://api.datanexus.qq.com；socket/upload/download 等为空（当前未用）。
- [账号·正常] 类目 游戏>休闲游戏；主体个人（李*）；微信认证 2026-09-21 已认证；适龄提示 8+；用户隐私保护指引「已更新」；UGC 场景已声明；最低版本/基础库最低 1.0.0。
- [待办卡点] ① 小程序备案后台显示「去完善」，未完成（上线硬卡点）；② 订单中心 path 待设置（休闲无支付，确认是否必需）；③ 优先使用本地版本尚未设置。
- [广告设备差异排查] 后台配置无明显问题；代码侧旧包忙锁无超时兜底/冷加载/Host 回调未隔离，A 类修复已落地未出包；体力入口本身无独立缺陷。设备差异最可能：旧包忙锁死锁（部分设备回调丢失）＞平台按设备画像/地域/网络填充＞微信/基础库版本。复测需抓不能看设备 `[SleepBugAd] OnLoad/OnError/Show` 日志并对比版本/网络。

## 2026-12-20 DN 后台（DataNexus）广告上报核对
- [入口] DN 走腾讯营销 SSO（sso.e.qq.com），与小程序后台不共享登录；控制台 `https://datanexus.qq.com/web/monitor/logs`，数据源 `1227518365` / AppID `wx4e527625e15719d1`。
- [结论·链路已通] 近 15 分钟（14:57:36–15:12:36）共 24 条：START_APP 17、REGISTER 4、**AD_VIDEO_FINISH 3**；广告完成事件确有回传，不是没做埋点。
- [三条广告逐条核对] 原始日志 AppID/数据源 ID/openid 均正确，`ad_reason`：
  - 15:08:06 `morph-trial`（试用皮肤）
  - 15:08:10 `tide-double`（结算双倍）
  - 15:08:44 `tide-stamina`（体力恢复）
- [缺失待复测] `reward-box`（飘浮宝箱）、`signin-makeup`（签到补签）当前时间窗无记录；需真机分别进这两个入口完整看完一条广告后再回 DN 查，仍无记录再查这两条链路回调。
- [遗留配置] 代码 `ad_placement_name` 五位置当前全 0（未映射官方枚举），后台暂无法按广告位分项聚合，只能靠 `ad_reason` 字符串区分；事件名 `AD_VIDEO_FINISH` 待对照官方 IAA 事件表确认。
- [边界] DN 只验证"看完后事件有没有回传"，定位不了广告拉取失败/延迟；本次三条来自同一台 vivo V2366HA（Android 16 / 微信 8.0.80 / 基础库 3.18.2），不代表设备差异。广告加载侧问题须在看不了的设备抓 `wx.createRewardedVideoAd` 的 `onLoad/onError/onClose` 回调。

## 2026-12-20 左上折叠入口改文字按钮 + 三标签错峰入场动画（交 CC）
- [背景] 原首行三角箭头 ▶/◀ 折叠切换，三标签直接 SetActive 显隐无动画；改为单个文字切换按钮 + 错峰入场/退场动画。
- [落地·CC deepseek-flash] `DepthHUD.cs`：移除 ArrowTri 图片与 `_topEntriesArrow` 字段；首行透明命中板 Button 内放单个 Text（UiFontBold、16 设计 px、居中、色 (0.91,0.957,1,0.92)），展开态「收起」/收起态「展开」即时切换。三标签运行时挂 CanvasGroup：入场 签到→海榜→音乐 错峰下移 16 设计 px、alpha 0→1、scale 0.8→1（EaseOut cubic）；退场反向 音乐→海榜→签到，上移收回、alpha 归零、scale 归 0.8 后 `SetActive(false)`。参数：单标签 0.18s、错峰 0.06s；unscaledTime 协程，可中断重入不叠加，`OnDisable` 复位；动画进行中标签不可点。
- [验证] `dotnet build Assembly-CSharp.csproj --no-incremental` 0 error，9 既有 warning 无新增；无 ArrowTri/`_topEntriesArrow` 残留；未 Play/出包/截图/git。会话 `d52cc5d3-1922-463b-952b-6dbf68af5f98`；任务书 `Docs/CC任务_左上折叠按钮改文字与入场动画.md`；工程台账已由 CC 追加。
- [遗留] 按钮文案切换手感、错峰节奏/位移幅度需编辑器或真机验收；随下一次出包进入调试包。

## 2026-12-20 排行榜水滴一次性奖励显式入账（方案 A，交 CC）
- [背景] RankBridge 采样速率护栏（200 滴/秒 +50 缓冲）把一次性大额广告奖励（宝箱 +200）误判为基线不连续、剔出日/周账本；总榜读生涯总账不受影响，日/周榜会漏记这笔。
- [落地·CC deepseek-flash] `RankBridge.cs` 新增 `RecordDropGain(amount, reason)`：显式累加今日 `dropsGain`（按 `MaxDailyDropsGain` 单日上限裁剪），基线对齐（`cleanupBaseline/_lastCleanupTotal/_lastSampleRealtime`）防下次采样重复记账，不走速率护栏。四类一次性奖励入账时调用：宝箱 `reward-box`、奇观 `wonder`、结算翻倍 `tide-settle-bonus`、签到（沿用传入 reason）；`trash` 为空直写存档分支同样记一笔。局内实时收集/得分（CreditDrops/弹珠 pay/小虾 Reward/+1）与调试入口保留采样护栏，不显式入账。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，既有 warning 无新增；未 Play/出包/截图/git。会话 `edf44842-d60f-4fef-9562-1c13f1449d9a`；任务书 `Docs/CC任务_排行榜水滴奖励显式入账.md`；工程台账已由 CC 追加。
- [遗留] 日/周榜奖励是否完整入账、有无重复累加需编辑器或真机验收；随下一次出包进入调试包。

## 2026-12-20 出调试包真机内测（交 CC，含本轮全部改动）
- [背景] 本轮音乐调试/签到周期/折叠文字按钮/打断反应/广告 A 类修复/奖励显式入账均未进包；用户选调试包（保留 SLEEPBUG_DEV），先关占用工程的 Unity 再 batchmode。
- [执行·CC deepseek-flash] 结束占用本工程 Unity 主进程 53240 及子进程（CrashHandler/PackageManager/ILPP.Runner/AutoQuitter/ShaderCompiler），删残留 `Temp/UnityLockfile`；batchmode `-executeMethod SleepBugBuild.BuildWeChatMinigameWithDebug`，工作目录工程根、日志 `Temp/cc-build-debug.log`，未拉起第二实例。
- [结果] 退出码 0，`Exiting batchmode successfully`、`Build Finished, Result: Success`，DoExport=SUCCEED，0 条 error CS，无致命异常/导出失败/DN 注入失败；SLEEPBUG_DEV 已落盘，产物内检出 `SleepBugDebugHud` 调试面板编入。
- [包体] 主包 1.15MB（≤4M 合格），minigame 合计 21.59MB（wasmcode 4.78 + data-package 15.67），现行总包 ≤30M 合格；`size-report.txt` 仍按旧 20MB 文案打印"超限"，脚本限额文案待另派更新。
- [产物核对] `game.json` 含 cloudfunctionRoot/openDataContext+Layout；`cloudfunctions/sleepbugIdentity`、`sleepbugRank` 在位；`dn-sdk.js` 与模板逐字节一致；无调试符号残留。
- [边界] 未改业务逻辑/广告位/素材，未 git 提交；构建脚本例行改写的角色 prefab/controller 及新建空目录已回滚清理。
- [会话] `0b07b1a8-77c2-4255-b085-e40ae615cbd9`；任务书 `Docs/CC任务_出调试包真机内测.md`；工程台账 CC 已追加。
- [遗留] 真机内测待用户：折叠文字按钮+错峰动画、打断反应、广告五入口兜底/预热、奖励入账、音乐/签到调试入口；验收通过后再出正式包提审；备案未完成仍为上线硬卡点。

## 2026-12-20 排查 identity 云函数 `system app error`（只读核查，未改代码/未出包）
- [现象] 开发者工具 Console 报 `Error: SystemError (appServiceSDKScriptError)`，`scriptCode: .../sleepbugIdentity/index.js:461 system app error`；同屏 `[SleepBugAd] OnClose reason=morph-trial isEnded=True`，皇冠水母试用已生效。
- [CLI 核查] 环境 `sleepbug-cloud-d1gw3ubdc655bc705`；`sleepbugIdentity`、`sleepbugRank` 均 Active、Nodejs16.13、timeout 3s。CLI 仅有 list/info/deploy/inc-deploy/download，无日志命令。
- [云端源码比对] 下载云端两份函数与本地模板逐行一致、无差异：identity 106 行/3372B，rank 170 行/5021B；云端跑的是最新代码，非历史 rank 崩包残留。
- [后台实测·写库正常] `users` 集合 3408 条，最近一条 `lastLoginAt` = 2026-12-20 08:19:15 UTC（北京 16:19:15）被本次调用刷新 → identity 主体 findUser→update 落库成功。`rank` 集合 2 条，最新文档 updatedAt 08:19:14 UTC（depth 296 / droplets 2636 / cleanup 139 / tide 282）→ 排行上传链路正常；首次看到的"rank 空集合"是后台列表未刷新的缓存误判，刷新后有数据。
- [定性] 报错行号 461 不在业务代码（业务仅 106 行），属 SCF 运行时/SDK 包装层位置；本次调用 users 已落库、业务结果未丢，客户端 `doRequestIdentity` fail 仅 warn、`identityStarted=false`、不阻断不爆刷。倾向工具模拟器侧云函数框架/上报层非阻断异常（冷启动边缘或返回包误判）；真机历史 DN 日志有 REGISTER 入库，真机 identity 正常。
- [未拿到·待人工核对] 后台新版控制台日志监控页加载卡死、云函数视图切换不彻底、导航被全屏隐藏编辑器遮挡，自动化读不到调用记录；真实 errMsg 需在「云函数 / 托管 → sleepbugIdentity 调用日志」人工查看。若真机复现 identity 失败，再按云函数日志定位。
- [未覆盖] 广告设备差异（有的设备能看、有的看不了）本轮未定位：后台只能看完播回传，须在看不了的设备抓 `wx.createRewardedVideoAd` 的 `onLoad/onError/onClose` 回调，对比微信版本/基础库/网络。本轮工具 Console 无 `[SleepBugAd]` 记录，尚未进广告位。
- [排查副本] `_tools/cf-dl/identity`、`_tools/cf-dl/rank` 保留下载的 index.js/package.json 比对副本，node_modules 已清理；未 git 提交。

## 2026-12-20 宝箱广告后红错定性：好友榜托管数据 operateWXData system apperror（只读核查）
- [现象·第二份截图] reward-box 流程：`OnClose isEnded=True` → `OnLoad 就绪` ×2 → 🔴 `SystemError (appServiceSDKScriptError)`，`err_code:-1, errMsg:"operateWXData... fail system app error"`；其后 `OnClose reason=signin-makeup attempt=0`、`OnLoad 就绪`、`Show 成功`，宝箱奖励照常入账（drops 1591→1696），未阻断。
- [链路定位] 看完广告 `RankBridge.PushAll`：先 `RankServer.UploadMyRank()`（服务端总榜云函数，后台已验证 users/rank 落库成功），再 `WX.SetUserCloudStorage`（`RankBridge.cs:1020`，开放数据域好友榜托管数据，底层走 operateWXData；`#if UNITY_WEBGL||WEIXINMINIGAME && !UNITY_EDITOR`，工具跑导出包时成立）。
- [定性] 工具模拟器/游客账号态或关系链 scope 未满足时，底层 operateWXData 抛 `system apperror`，未进入 `fail` 回调，被 AppService 框架全局报红；`_pushing` 已由 fail/异常兜底复位，主流程不阻断。服务端总榜不依赖该托管数据。
- [检索依据] `operateWXData:fail invalid scope/-12001` 多为云开发/托管数据 scope 或工具账号态；`err_code:-1 system apperror` 为框架通用兜底（getUserProfile/WeRunData/互动存储同类），开放社区同款报错多为工具判游客/账号态问题。
- [与广告失败无关] 广告 onLoad 就绪、OnClose 正常结束；该红错是看完后的好友榜上报动作，不是广告拉取失败。广告设备差异仍须在问题设备抓 onLoad/onError/onClose 错误码。
- [黄色警告·待评估] 激励视频每次 `wx.createRewardedVideoAd` 新建、未复用/destroy，工具提示"减少实例创建数量、destroy 销毁无用实例"；频繁建实例可能与部分设备广告加载受限相关，待交 CC 评估单实例复用/用完销毁。
- [待真机确认] 真机 Console 是否同样报红（区分工具态独有 vs 真机复现）；好友榜（open-data friendRank）一期是否对外展示，决定 SetUserCloudStorage 保留或在未授权/工具态跳过。

## 2026-12-20 调试面板补「模拟 D3 领取」入口（交 CC，真实发奖验证音乐解锁）
- [背景] 现有调试模拟按钮只铺签到状态位、不调 MusicService.Grant，模拟到 D3 后音乐面板仍锁，无法验证「D3 领奖→音乐解锁」链路。
- [落地·CC deepseek-flash] `SignInService.cs` 新增 `DebugClaimD3()`：按当前 `cycleIndex` 经 `ResolveTier(3, cycle)` 解析 D3 档位，复用 `GrantTier` 发奖（Music 档走 `MusicService.Grant` 真实授予）；写 D3 领取历史/状态并落盘；`GrantTier` 加可选 `emitEvents=true`，调试调用传 `false` 跳过 signin_* 埋点，原调用行为不变；D3 已领幂等不重复 Grant。`SleepBugDebugHud.cs` 签到区加「模拟 D3 领取」按钮，点击调 `DebugClaimD3()`，面板开着重开刷新并打日志。
- [验证] `dotnet build Assembly-CSharp.csproj` 0 error，9 既有 warning 无新增；未 Play/出包/截图/git。任务书 `Docs/CC任务_调试面板补模拟D3领取入口.md`；工程台账 CC 已追加。
- [遗留] 真机/工具验收：点「模拟 D3 领取」后 Console 出 `[MusicService] 获得曲目`，音乐面板对应曲目解锁可切歌；随下一次出包进入调试包。

## 2026-12-20 修复微信包左上「音乐」标签缺「乐」字（字体子集补字）
- [现象] 导出包左上竖排「签到/海榜/音乐」，音乐标签只显示「音」，「乐」不可见；Unity Editor 预览两字正常；签到、海榜完整。
- [根因] 包内子集 `Assets/Resources/Font/XiaolaiSC-Regular.ttf` 生成于 2026-12-10，早于「音乐」入口/面板文案加入工程；子集 cmap 缺「乐 U+4E50」。Editor 动态字体会回退系统字体显示，微信小游戏包无系统字体回退，故丢字。排版无问题：Label 宽 64 设计 px、字号 15、Overflow 不换行，`DepthHUD.cs` 未改。
- [核查] `Tools/subset_xiaolai_font.py` 扫描字符集已含「乐」；母版 `Tools/FontSource/XiaolaiSC-Regular-full.ttf` 含「乐」字形；旧子集缺。
- [落地] 备份旧子集至 `_tools/font-backup/XiaolaiSC-Regular_20261220_before-resubset.ttf`；用 `py -3.12`（fontTools 4.69.1）重跑子集脚本，从母版重新裁切。新子集 502,268 字节（490KB，1417 字形），复核「乐/音」均已在子集；无缺字告警。
- [环境备注] 默认 `python` 为 3.13 未装 fontTools 且 py 启动器未注册；必须用 `py -3.12` 跑该脚本。
- [遗留] 本次为字体资产变更，当前 16:01 调试包仍是旧子集，需下一次出包才带得上；出包后真机/工具确认「音乐」两字完整。业务代码未改、未 Play、未 git。任务书 `Docs/CC任务_音乐入口标签缺字修复.md`。

## 2026-12-20 重打调试测试包（补签预热 + D3 领取入口 + 字体补字一并入包）
- [带入包改动] ①补签位 `signin-makeup` 纳入启动预热（CC 在 `DeepSeaBootstrap.cs` `CoPreloadCommonAds()` 追加 `SleepBugAd.Preload(ReasonSignInMakeup)`，五广告位全预热）；②调试面板「模拟 D3 领取」入口（`SignInService.DebugClaimD3()` 真实发奖，走 `MusicService.Grant`，跳过 signin_* 埋点）；③字体子集补「乐 U+4E50」（新 TTF 502,268B，复核乐/音均在，1368 字形）。
- [出包] batchmode 调 `SleepBugBuild.BuildWeChatMinigameWithDebug`（保留 SLEEPBUG_DEV 调试面板）；日志 `Builds/SleepBug_WX/wx-batch-20261220-4.log`。
- [校验] `DoExport = SUCCEED`；无 error CS / 无 ExportError / 无 Exception；SLEEPBUG_DEV 已落盘；主包 1.15MB（≤4MB 合格），minigame 合计 21.61MB（现行总包 ≤30M，合格）。包体产物 hash：wasm `96bb34f9a2c4e0cb`、data `5fe0c4147043ee2`。
- [口径备注] size-report 仍按旧 20MB 文案打印"超限"，属 P2 文案待更新，实际未超 30M。
- [待真机/工具验收] ①启动后五个广告位（tide-double/tide-stamina/morph-trial/reward-box/signin-makeup）均有预热 OnLoad，补签不再点开才首次拉；②「模拟 D3 领取」后 Console 出 `[MusicService] 获得曲目`，音乐面板曲目解锁可切；③左上「音乐」标签两字完整不截断；④观察 `LifeCycle:Show` 监听数是否随轮次上涨（潜在实例泄漏观察项，本轮未改代码）。
- [状态] 本轮所有改动未 git 提交；正式提审包（清 SLEEPBUG_DEV）尚未出。

## 2026-12-20 出 1.1.0 正式提审包（清调试宏 + 版本号对齐）
- [背景] 已上线应用的版本更新提审；上一条产物为 16:57 调试包（带 SLEEPBUG_DEV），本次出正式包。后台口径：游戏已备案、其余流程此前跑通，仅版本更新。
- [落地·CC deepseek-flash] `Assets/Scripts/Editor/SleepBugBuild.cs` 两处 `bundleVersion` 由 `0.1.0` → `1.1.0`：`BuildTo`（约 557 行）与 `BuildWeChatMinigame` 导出流程前（52 行），确保微信/Android/Windows 三端版本号统一。`Docs/工程工作记录.md` CC 已追加；`dotnet build` 0 error、9 既有 warning 无新增。任务书 `Docs/CC任务_版本号1.1.0正式提审包.md`。
- [出包] batchmode 调 `SleepBugBuild.BuildWeChatMinigame`（导出前 `RemoveScriptingDefine(SLEEPBUG_DEV)`、`StripWxDebugSymbols`、IL2CPP Master、High stripping）；日志 `Builds/SleepBug_WX/wx-batch-20261220-5.log`。`DoExport = SUCCEED`、`Exiting batchmode successfully now!`、return code 0。
- [校验] WebGL `scriptingDefineSymbols` 已无 `SLEEPBUG_DEV`；minigame 内无 `*symbols*` 残留；`ProjectSettings.asset` `bundleVersion: 1.1.0` 落盘。主包根目录约 0.56MB（≤4M 合格），minigame 合计 21.61MB（现行总包 ≤30M 合格）。产物 hash：wasm `9d222d4b6fb6e5ca.webgl.wasm.code.unityweb.wasm.br`（5,006,306B）、data `5b889117235bb8f8.webgl.data.unityweb.bin.br`（16,447,340B）。
- [产物配置在位] `project.config.json`：appid `wx4e527625e15719d1`、compileType=game、cloudfunctionRoot、packOptions 忽略 `.symbols.unityweb(.br)`；`game.json`：portrait 竖屏、openDataContext=open-data、iOSHighPerformance、wasmcode/data-package 双分包 + 并行预加载、UnityPlugin 1.3.13、Layout 1.0.16、workers。
- [后台核对·MP 后台] 线上版本 1.0.9（2026-12-13 13:00 发布）在跑，无审核中版本，开发版本 1.0.9；主体个人、微信认证已认证、类目游戏>休闲游戏、适龄 8+；违规记录暂无数据；流量主账户正常（昨日 5.23 / 近 7 日 21.89 / 累计 24.88 元），五广告位（签到补签/飘浮宝箱/结算双倍/试用皮肤/体力恢复）全部已开启、组件 2026-12-13 13:09 过审；用户隐私保护指引已更新、UGC 场景声明已声明。
- [后台待留意] ①「小程序备案」入口仍显示「去完善」，备案 subApp 在内置浏览器白屏未读到详情；线上 1.0.9 已成功发布并运行，佐证上线必需备案环节当时已过，建议手机端/本地浏览器用管理员微信复核，勿沿旧台账「未完成」判断；②订单中心 path 待设置（休闲无支付，一般可不填）；③优先使用本地版本尚未设置。
- [遗留/待办] ①后台提审填写版本号 `1.1.0`；②本轮代码改动尚未 git 提交；③size-report 仍按旧 20MB 文案打印"超限"，属 P2 文案待更新（实际未超 30M）；④真机/工具验收项沿用调试包清单：五广告位预热 OnLoad、模拟 D3 领取出 `[MusicService] 获得曲目`、音乐标签「乐」字完整、`LifeCycle:Show` 监听数观察。

## 2026-12-20 Git 提交本版本代码（1.1.0）并推送 GitHub
- [仓库] 仓库根 `I:\NewWork2026\SleepBug`，分支 `main`，远程 `origin → https://github.com/bingoo0327/SleepBug.git`；git 身份 bingoo0327 / noreply。提交哈希 `b0226c0`，93 files changed（+5000 / −2863）。
- [入库范围] 工程内代码/资产/文档：38 修改（脚本、控制器、预制体、材质、字体子集、UI 图、ProjectSettings、两份台账）、34 删除（`bgm_draft` 旧音频草稿及 meta）、22 新增（主项目 `Docs/` 3 份 CC 任务书 + 工程内 18 份 CC 任务书 + `ShuiMu/Prefabs.meta`）。
- [排除口径] 工程外本地素材未入库：3D 素材（fbx/png）、成品稿音频 wav、KV/APP 图标/截图/UI 成品稿、`_tools`、导出 HTML 等；按 `.gitignore` 与历史口径本地留档。暂存区已复核无工程外素材混入，无 >1MB 文件入库；待入库文档敏感词（token/secret/密码/身份证/私钥）扫描无命中。
- [备注] 出包产物 `Builds/SleepBug_WX/minigame` 被忽略不入库；git 将旧 `bgm_draft.meta` 删除与新 `Prefabs.meta` 按相似度归为 rename（R077，blob 各自独立）。
- [遗留] ①后台提审填版本号 `1.1.0`；②备案 subApp 真机复核；③size-report 20MB 文案待更新；④真机验收项沿用调试包清单。

## 2026-12-20 调试包日志排查（开发者工具模拟器，只读）
- [来源] 上传日志 `Wechat Lib 3.18.2`，18:11:34 启动；systemInfo brand=`devtools`、model=iPhone 12/13 Pro、memorySize 2048、benchmarkLevel -1。**为模拟器日志**，真机表现需复测。
- [启动时序] 文件系统初始化 487ms（23.26MB/3 文件）、读资源 353ms、下载 wasm 639ms（缓存）、wasm 编译 371ms、callMain 434ms；**游戏启动耗时 1950ms**。首两帧 199/194ms 为资源/纹理/材质集中初始化，属正常启动开销，即用户感知的"开始卡一下然后正常"。
- [链路正常] 隐私授权通过；DN SDK init ok；identity applied（register=false / reactive=false，老用户）；RankServer 四指标 droplets/cleanup/depth/tide 全部 upload ok；五广告位 tide-double/tide-stamina/morph-trial/reward-box/signin-makeup 预热发起且 OnLoad 全部就绪；morph-trial Show 成功、OnClose isEnded=True、OnLoad 复用就绪，皇冠水母试用激活、水滴入账（1915→1920）均正常。
- [问题1·P2] `LifeCycle:Show` 已挂 **31 个 listener**，插件提示潜在内存泄漏。JS 侧 common.js / unity-audio.js / open-data.js / index.js(DN) / framework 多处 `wx.onShow`；framework 在 focus/show 反复挂载桥接回调。C# 业务面板 `OnShown` 是面板委托、并非 `wx.onShow`。下版本结合 SDK/插件生命周期评估挂载与注销。
- [问题2·P2] ETC/ETC2 压缩纹理运行时解压（202/209 行 `ETC UNorm / ETC2 sRGB not supported, decompressing texture`）。WebGL 贴图 `textureFormat=-1` 自动压缩，模拟器 GPU 不支持 ETC 回退 RGBA 解压，占显存、首帧偏慢；真机安卓多支持 ETC2、iOS 不支持需 fallback，待真机核对。
- [提示·可忽略] `Hidden/Universal/HDRDebugView shader is not supported on this GPU`（URP 内置 HDR 调试视图，正常渲染不调用）；开头两条 cloudfunctions 目录静态提示；工具态关闭合法域名/HTTPS 校验（开发版正常）。
- [待真机确认] ①**IndexedDB 不可用告警**（59 行）：但 idbfs 写盘 save.json 成功（908/1797），疑启动早期句柄未就绪；真机若复现告警会导致存档不持久，需复测存档保留。②**DN 初始化早于 identity**：916 缺 openid/unionid，1457 才补 openid；启动/隐私事件在缺 openid 阶段可能归因不上，待 ID Mapping 后真机回流复测。
- [第二份日志·新红错] morph-trial 试用激活后出现 `Error: SystemError (appServiceSDKScriptError) {"err_code":-1,"errMsg":"operateWXDataForAd:fail system apperror"}`（2759 行，截图红框同源）。排查：业务产物 JS 未直接调 `operateWXData`；`WX.SetUserCloudStorage` 失败只走 `fail` warn 回调、不抛红；判定为**广告组件内部数据通道在模拟器的框架兜底错**，与 #344/#1612 同类。业务结果（试用皮肤切换、水滴、广告复用）均未丢。待真机复核：若真机复现，确认是否影响广告奖励归因/托管数据。
- [第二份日志·非业务告警] ①2679 提示接入 `WX.ReportGameStart` 做启动上报（开发阶段提示，不影响线上）；②2692 `[worker] reportRealtimeAction:fail not support`（worker 实时动作上报在当前环境不支持，环境能力缺失）；③2783 切皇冠水母贴图时 `RGBA Compressed ASTC4X4 sRGB not supported, decompressing texture`（模拟器不支持 ASTC，运行时解压，同问题2 纹理压缩口径）。
- [未改代码 / 未出包 / 未提交]。

## 2026-12-20 灰度版本后台数据核对（两台白名单设备测试，只读）
- [CloudBase 数据库] 环境 `sleepbug-cloud-d1gw3ubdc655bc705`，实例 tnt-iwqiie31y。
  - `users` 集合：共 **3468 条**（历史累计，非本次新增）；最新两条 lastLoginAt 北京 19:36:52（openid `o1t9s3SFabT5…`）、19:39:39（openid `o1t9s3VrgyYGs…`），与 rank 两条对应。
  - `rank` 集合：共 **3 条**，三个 openid；最新一条 updatedAt 北京 19:39:14（droplets 2636 / cleanup 139 / depth 304 / tide 282），实时上报链路通。`nickname`/`avatar` 仍全空（已知：昵称兜底「深海旅人」+ 后4位，上传 nickname=""）。
- [DN 腾讯营销] 数据源 1227518365，最近 4 小时（15:40–19:40）共 **345 条**；前 100 条（18:36–19:39）START_APP 50 / REGISTER 22 / AD_VIDEO_FINISH 28，最新 19:39:39，接入方式小游戏SDK。归因结果全部「归因中」、归因账户/营销单元为「-」——灰度自然流量无投放渠道可归因，属正常；接投放点击链路后才会有归因账户。
- [观察] 19:30–19:39 启动事件偏密集（前100条内 50 次 START_APP），疑似两台设备反复进出/刷新；真机稳定后若仍高频 START_APP，需排查是否崩溃重启。
- [未改代码 / 未出包 / 未提交]。

## 2026-12-20 榜单水滴口径改「当前余额」（交 CC，代码已落盘）
- [排查结论] 老存档无消费账号反馈：游戏内 HUD 水滴与排行榜水滴对不上。代码核实：HUD 余额 = 存档 `droplet`（消费减少）；原榜单水滴 = `cleanupTotal`（生涯累计，消费不扣），两套口径必然偏差。另发现云函数 `sleepbugRank.upsertOnce` 四指标重复上传一律取 `Math.max`，历史峰值/调试加水滴残留会留在榜上（榜单 ≥ 本地）；打开面板先 fetch 旧快照、upload 异步覆盖也会短时显示旧值。入账路径（收集/签到/奖励箱/奇观/潮涌井）余额与累计成对更新，未发现漏记累计分支。
- [产品拍板] 总榜水滴改为展示**当前余额**，与 HUD 水滴图标一致；`cleanupTotal` 累计字段保留（账本日/周基线、潮涌解锁判断仍在用），仅水滴榜不再取它。
- [CC 落地] 任务书 `SleepBug_unity/.../Docs/CC任务_榜单水滴口径改当前余额.md`。①`RankBridge.cs`：Droplets 分支总榜 `v.month` 由 `CleanupTotal` 改取 `save.Data.droplet`（Clamp 0–999999），day/week 账本增量不动；枚举注释同步。②云函数两份 `sleepbugRank/index.js`（模板源 + Builds 产物）：仅 `droplets` 覆盖写当前余额，`depth/cleanup/tide` 维持历史最高 Max；昵称头像空值不覆盖逻辑不变。
- [编译/校验] `dotnet build` 0 error，9 个既有 warning 无新增；两份 index.js `node --check` 通过、逐字节一致。偏差：`MaxDroplets` 在 SleepBugSave 为 private const 不可访问，CC 按任务边界未改 SleepBugSave.cs，改用字面量 999999 并加注释。
- [未执行] 未 git 提交、未 Unity 重出包、未云函数 CLI deploy（在线部署与重出包待用户决定）；历史 rank 残留旧高值在下次对应玩家上传后自然覆盖 droplets，灰度测试号可不主动清库。
- [待验收] 用户实机：无消费账号 HUD 余额与本人榜单水滴一致；消费后榜单随余额下降；depth/cleanup/tide 三榜排名口径未变。
## 2026-12-20 深度入账改「真正起跳」时机（方案 A，交 CC，代码已落盘）
- [现象] 灰度真机：连续快速点击时，宠物视觉几乎没上移，顶部深度数值却涨得很快。
- [根因] 深度原在松手瞬间由 `ReleaseHold()` 返回米数、`InputHandler` 直接 `AddDepth`；视觉上浮要等 Charge 播完进 Up（`BeginRise`）角色才被曲线推上去。快按快松未真正起跳就被打断/挂起，深度已记，数值与画面脱节。
- [方案 A] 深度只在本次按压真正开始上浮（`BeginRise`）时入账；太早松开、被打断、挂起、点本体反应、取消等废按一律不计；`ChainRise` 续接重播不重复入账。
- [CC 落地] 任务书 `SleepBug_unity/.../Docs/CC任务_深度入账改起跳时机.md`。①`JellyViewController.BeginRise`：防重入判断通过后、重置 `_riseMul` 前，按当前倍率取米数 `ShortTapMeters * max(1,_riseMul)` 调 `AddDepth`；视觉位移/曲线/海雪不动；`ChainRise` 未加入账；`ReleaseHold` 保留收尾与返回签名，返回值仅供兼容、不再被消费。②`InputHandler` 正常松手与丢帧兜底两处删除 `_drift.AddDepth(meters)`，仅保留 `ReleaseHold()` 收尾调用，其余手势逻辑不变。
- [编译/自检] `dotnet build` 0 error，9 个既有 warning 无新增；业务侧 `AddDepth` 只剩 `BeginRise` 起跳入账与 `DriftSystem` 自动上浮两处；`AddTap` 死代码未动。
- [未执行] 未 git 提交、未 Unity 重出包、未部署云函数、未进 Play 截图。
- [待验收] 用户实机：狂点屏幕未起跳时深度数字不再快速上涨；成功起跳一次深度对应加一段；Up 段内连点重播不重复累计深度。
## 2026-12-20 重出 1.1.0 正式提审包（含榜单水滴口径 + 深度入账时机）
- [出包方式] Unity 2022.3.62f3 batchmode `-executeMethod SleepBugBuild.BuildWeChatMinigame`；导出前退出占用本工程的 Unity 实例；正式包自动移除 `SLEEPBUG_DEV`、Master 优化、High stripping；版本号 `1.1.0`。`DoExport = SUCCEED`、退出码 0。
- [纳入改动] ①榜单水滴总榜取当前余额（RankBridge）+ 云函数 droplets 覆盖写；②深度入账移到 BeginRise 真正起跳（JellyViewController/InputHandler），废按/打断/挂起/反应/ChainRise 不入账。
- [产物校验] game.json openDataContext/Layout provider/portrait 通过；open-data 三件套齐全；game.js hideAfterCallmain:false、iconConfig.visible:false；无 symbols/.br 调试变体；appid `wx4e527625e15719d1`；DN SDK 进包；云函数 identity+rank 进包，rank 产物与模板源 MD5 一致。
- [⚠️包体] minigame 合计 **21.60 MB（22,654,337 字节），超 20 MB 限制约 1.60 MB**；主包 1.15 MB 合格。超限与本轮脚本改动无关（上一版 21.61MB 即已超限），大头在 data-package 15.68MB（奇观剪影图）。提审分包校验可能被卡，需另开体积优化任务。
- [产物路径] `SleepBug_unity/SleepBug_unity/Builds/SleepBug_WX/minigame`；报告 `Builds/SleepBug_WX/build-report-20261220-11.0.0.md`；旧包备份 `Builds/SleepBug_WX_prev_20261220`。
- [未执行] 未 git 提交、未上传提审、未部署云函数到线上。
- [待办] ①`sleepbugRank` 云函数须重新 deploy 到 `sleepbug-cloud-d1gw3ubdc655bc705`，否则线上仍是旧 Max 逻辑、消费后榜单不降；②包体超限待优化；③实机验收：无消费号 HUD 与榜单水滴一致、成功起跳深度加一段、狂点未起跳不刷深度、Up 段重播不重复累计。
## 2026-12-20 包体瘦身：动画曲线压缩 + 打包链路保留瘦身 clip（出 18.77MB 测试包）
- [背景] 上一版 minigame 21.60MB 超 20MB 限制约 1.60MB；data-package 15.68MB 为大头，根源是 7 个上架形态 35 条 .anim 未压缩/高质量曲线/逐帧（磁盘合计 331MB）。
- [瘦身动作]
  - Python 压缩：`_anim_slim_work/slim_anim.py` 压 35 条（Pangxie/Zhangyu/Cannonball/ShuiMu/Crown/Turtle/Mofang），静态通道剔除 + 常量压单键 + 误差有界 Hermite 减帧；`verify_anim.py` 独立校验 ALL_OK，最大连续误差 9.97e-05（容差 1e-4），stopTime/loop/绑定/事件/preamble 不变；磁盘 331.09→18.40MB（5.56%），运行时关键帧 25.36 万→3.81 万。
  - 链路保留（交 CC）：5 个角色 Tool 增加 `rebuildExistingClips` 参数，打包链路传 `false`，不再用 FBX 副本 `CopySerialized` 覆盖已有 .anim；菜单手动重抽传 `true`。
  - 游离目录 `Art/_ShelvedThisBuild`（42.05MB，无引用）归档到工程外 `_archive/ShelvedThisBuild`；32 个贴图 .meta 补 WebGL 512 覆盖/压缩。
- [出包] Unity 2022.3.62f3 batchmode `-executeMethod SleepBugBuild.BuildWeChatMinigame`，`DoExport = SUCCEED`；minigame **18.77MB（19,684,302 B）合格**，较上版 −2.83MB；data-package 12.85 / wasmcode 4.78 / 主包 1.15。
- [产物校验] 8 项通过：appid `wx4e527625e15719d1`；openDataContext/Layout/portrait；open-data 三件套；hideAfterCallmain:false；iconConfig.visible:false；无调试符号；DN SDK + 两云函数进包；rank/identity 产物与模板源 MD5 一致；调试宏 SLEEPBUG_DEV 已剥离。
- [产物路径] `SleepBug_unity/SleepBug_unity/Builds/SleepBug_WX/minigame`；报告 `Builds/SleepBug_WX/build-report-20261220-slim.md`；旧包备份 `Builds/SleepBug_WX_prev_20261220_slim`；动画原版备份 `_anim_slim_work/backup`（35 条）。
- [待办] ① `sleepbugRank` 云函数须重新 deploy 到 `sleepbug-cloud-d1gw3ubdc655bc705`，否则线上仍是旧 Max 逻辑、消费后榜单不降；② 动效手感待实机验收（减帧在 1e-4 容差内，发飘/发僵回 Maya 源调整）；③ 未 git 提交、未提审、未部署云函数到线上。

## 2026-12-20 修复「有节奏点击深度不涨」回归：ChainRise 续接上浮补入账
- [背景] 方案 A 把入账只挂 BeginRise（首次起跳），ChainRise 续接重播被排除；实机有节奏点击第二次常落在上一段 Up 内走 ChainRise，视觉上浮一段但深度不累计，表现为一点不涨；狂点打断重开进 BeginRise 才加，显得快涨。
- [根因] JellyViewController.ChainRise（约 906 行）续接重播无 AddDepth；一次手势仅触发一次 ChainRise，ReleaseHold 不调，无重复入账风险。
- [修复] 交 CC：ChainRise 在 _riseMul=1 之后按与 BeginRise 同口径补短按 1 倍入账（ShortTapMeters * max(1,_riseMul)，空判齐全）；BeginRise/InputHandler/DriftSystem 不动；挂起/取消/Reaction/废按仍不计深度；自动上浮保留。
- [编译] Assembly-CSharp 0 error / 9 既有 warning；业务 AddDepth 调用点：BeginRise 起跳、ChainRise 续接、DriftSystem 自动上浮三处；AddTap 死代码未动。
- [任务书] SleepBug_unity/SleepBug_unity/Docs/CC任务_续接上浮补入账修复节奏点击不涨.md；工程台账 CC 已追加。
- [未执行] 未 git 提交、未 Unity 重出包、未部署云函数、未进 Play 截图。
- [待验收] 用户实机：有节奏点击每次有效起跳/续接都正常累计深度；未起跳废按不刷深度；狂点不再出现位移没动深度先涨的脱节。

## 2026-12-20 贴图 WebGL 压缩改 ASTC：批量脚本落地 + 出 18.98MB 测试包
- [背景] 真机日志（vivo V2366HA，WebGL2 / OpenGL ES 3.2）反复刷 `DXT1|BC1` / `DXT5|BC3 sRGB not supported, decompressing texture`；设备扩展仅 ASTC/ETC/ETC1，无 BC/DXT。当前 WebGL 格式 Automatic 落 BC1/BC3，运行时解压成未压缩纹理，占显存并加重首帧卡顿。Unity 2022.3.62f3 高于 2021，走引擎自带 ASTC；未接微信压缩纹理工具（那套需 AB 分离 + CDN 托管，本项目未具备）。
- [方案] 交 CC 新建 `Assets/Scripts/Editor/SleepBugTextureAstcTool.cs`：遍历白名单目录（Resources/Characters、Art/Characters/Turtle、Art/Wonders2D、Resources/UI、Resources/VFX、Art/UI），排除 `_backup`/Screenshots/TutorialInfo/WebGLTemplates/WX-WASM-SDK-V2/Resources/UI/Generated；按 mipmap 分流——带 mipmap 的 3D/场景/剪影/图鉴图 WebGL override 设 `ASTC_RGBA_6x6`(56)，无 alpha 图 Unity 自动落 `ASTC_RGB_6x6`(50)；无 mipmap 的 UI Sprite 保持 Automatic 不动；其余导入设置（textureType/spriteMode/PPU/边框/sRGB/滤波/mipmap 开关等）一律不改。
- [重导入] batchmode 执行 `SleepBugTextureAstcTool.ApplyWebglAstc`：处理 98 张，跳过 180 张（UI Sprite 157 / 黑名单 23 / 非贴图 0）；Assembly-CSharp-Editor 0 error、9 既有 warning 无新增。抽查角色/剪影 meta：WebGL textureFormat=56/50、overridden=1。
- [出包] batchmode `-executeMethod SleepBugBuild.BuildWeChatMinigame`，`DoExport = SUCCEED`、退出码 0；minigame **18.98MB（19,905,102 B）合格**，较上版 18.77MB +0.21MB；data-package 13.05 / wasmcode 4.78 / 主包 1.15。
- [产物校验] 8 项通过：appid `wx4e527625e15719d1`；game.json openDataContext="open-data"、Layout provider `wx7a727ff7d940bb3f`、deviceOrientation=portrait；open-data 三件套齐全；game.js hideAfterCallmain:false、iconConfig.visible:false；无 symbols/.br 调试变体；DN SDK 进包；cloudfunctions 内 sleepbugIdentity+sleepbugRank 进包，两函数 index.js 与模板源 MD5 一致。
- [已知遗留] ① 58 张 UI 图标历史遗留 WebGL=RGBA32(4) 未压缩（上版备份即如此，本轮脚本未触碰），包体/显存影响有限，下版本评估；② 磁盘独立 .anim 合计 63.62MB（包内 data 未膨胀，磁盘占用问题留待下版本核查瘦身是否被回退）；③ 产物 `USED_TEXTURE_COMPRESSION=false`（未走微信工具，符合预期）。
- [待真机验收] ASTC 在真机硬解是否生效、角色/剪影贴图有无发糊或边缘异常；深度手感（节奏点击累计/废按不刷/狂点不脱节）随本包一并实机确认。
- [产物路径] `SleepBug_unity/SleepBug_unity/Builds/SleepBug_WX/minigame`；日志 `Builds/wx-batch-20261220-astc.log`、`Builds/wx-astc-20261220.log`；旧包备份 `Builds/SleepBug_WX_prev_20261220_astc`；任务书 `Docs/CC任务_贴图WebGL压缩ASTC批量落地.md`。
- [未执行] 未 git 提交、未上传提审、未部署云函数到线上。
- [待办] `sleepbugRank` 云函数须重新 deploy 到 `sleepbug-cloud-d1gw3ubdc655bc705`，否则线上仍是旧 Max 逻辑、消费后榜单不降。

## 2026-12-20 云函数 sleepbugRank 重新部署上线（CLI）
- [背景] 榜单水滴口径已在代码层改好（droplets 覆盖写当前余额、depth/cleanup/tide 维持 Max），但线上 rank 云函数仍是旧 Max 逻辑，消费后榜单不降。
- [本地核对] 模板源 `Assets/WX-WASM-SDK-V2/Editor/template/minigame/cloudfunctions/sleepbugRank/index.js` 与产物 `Builds/SleepBug_WX/minigame/cloudfunctions/sleepbugRank/index.js` MD5 一致（`7B783362C5511AD768D316FCA2E0431F`）；代码 line 42–44 droplets 覆盖写、其余 Max，即为待上线版本。`sleepbugIdentity` 本轮未改，不重新部署。
- [部署] 微信开发者工具 CLI：`cli cloud functions deploy --env sleepbug-cloud-d1gw3ubdc655bc705 -r --names sleepbugRank --project <产物目录>`，云端安装依赖、不上传 node_modules。首次撞上 `当前函数处于 Updating 状态` 瞬时冲突，退避 20s 后 info 回到 Active，二次部署 `success=true`（2 文件 / 2.3KB）。
- [云端核对] list 在线函数：`sleepbugIdentity`、`sleepbugRank`；info 两者均 `Active`、timeout 3、runtime `Nodejs16.13`（region ap-shanghai）。
- [遗留] 未 git 提交；线上 rank 口径已生效，需真机验证消费后榜单水滴随余额下降。

## 2026-12-20　rank 云函数 145 崩溃修复（依赖锁定随包部署）+ 本版真机日志分级
- [现象] 21:47 真机日志：`sleepbugRank` 的 upload（depth/cleanup/tide/droplets，多轮）与 fetch 全部 `-504002 / 145 code exit unexpected`，InitFunction 0ms、业务代码未加载；`sleepbugIdentity` 正常。
- [根因] 上一轮 rank 部署误用 `-r`（云端在线装依赖），云端 npm 浮动解析到新版 typescript/sax（带 wasm/wasi 产物），触发 SCF node16 框架初始化打包异常。此病根 2026-12-19 已闭环过一次，明令禁止 rank 云端在线装依赖。
- [修复] 从备份 `Builds/SleepBug_WX_prev_20261219_worldrank` 取回锁定 node_modules（typescript 7.0.2 / sax 1.6.1 / wx-server-sdk 2.6.3 / @cloudbase/node-sdk 2.9.1 / tcb-admin-node 1.23.0）落到产物 `cloudfunctions/sleepbugRank/`；CLI deploy **不带 -r**，本地依赖随包上传（6513 文件 / 19.6MB）。
- [核对] download 云端函数回临时目录比对：typescript 7.0.2、sax 1.6.1、wx-server-sdk 2.6.3 已上线；云端 index.js MD5 `7B783362…` 与模板/产物一致（droplets 覆盖写口径）；info rank `Active` / Node16.13。临时目录已清理。
- [BC 残留排查] 全量扫描 320 张贴图：ASTC 109（48:11 / 50:80 / 56:18），Automatic(-1) 129，RGBA32(4) 58，无 WebGL 段 24。日志 BC 警告共 3 条（BC3×1、BC1×2），系 Automatic 图打包自动落 BC。
  - 应修漏压：`Resources/Characters/Mofang/Mofang_Palette.png`（3D 角色贴图，`enableMipMap=0` 被上一轮脚本按 mipmap 判据误跳过）；脚本分流应改按 textureType/spriteMode 区分 3D 贴图与 UI Sprite，而非只看 mipmap。
  - 暂缓：80 张 wonder 剪影 + Codex/UI 散图标（UI Sprite，ASTC 对透明边缘可能糊，留待下版本结合真机观感评估）。
  - 无关黑名单：_backup / Screenshots / TutorialInfo / WebGLTemplates / SDK / OpenData / Generated / 两张无引用图，不处理。
- [其他无害项] HDRDebugView shader 不支持（URP 内置调试 shader）；Additional Lights Cookie GrayscaleHigh 回退 RGBA8；backgroundfetch privacy fail；DN no-http2 检测 warn；广告预下载失败；getVolume 权限拒绝；ReportGameStart 未接入（历史待办）；identity 缺 openid/unionid 回喂（历史待办）。
- [待办] ① 真机复测榜单 upload/fetch 不再 145、消费后榜单水滴随余额下降；② 下版本修 Mofang 漏压脚本分流；③ 本轮改动仍未 git 提交。

## 2026-12-20 ASTC 判据修正包出包（1.1.0 真机测试版）
- [背景] 上轮 ASTC 脚本按 mipmap 判 3D/UI，漏压无 mipmap 的 3D 角色贴图 `Mofang_Palette.png`；本轮修正判据并重出包。
- [脚本改动·交 CC] `Assets/Scripts/Editor/SleepBugTextureAstcTool.cs`：分流改为 `textureType==Sprite` 跳过，其余 Default 3D 贴图纳入 ASTC_RGBA_6x6(56)，无 alpha 图 Unity 自动回退 RGB 6x6(50)；编译 0 error、9 条既有 warning 无新增。
- [重导入] batchmode `ApplyWebglAstc`：处理 113 张，跳过 165（UI Sprite 142 / 黑名单 23 / 非贴图 0）；Mofang WebGL 段已 override 为 ASTC 6x6（format 50，无 alpha）。
- [出包] batchmode `BuildWeChatMinigame`，`DoExport=SUCCEED`；运行时 minigame 18.82MB（≤20MB 合格），主包 1.15MB（≤4MB 合格），data-package 12.89MB，wasmcode 4.78MB；磁盘 81.11MB 含 rank 云函数锁定依赖 62.3MB（不占小游戏主包额度）。
- [产物校验 8 项] appid/名称 ✓；game.js/json ✓；云函数（identity 云端在线装、rank 6511 锁定依赖）✓；开放域 22 文件 ✓；DN SDK ✓；无调试符号 ✓；bundleVersion=1.1.0 ✓；rank index.js MD5 `7B783362C5511AD768D316FCA2E0431F` 与模板一致 ✓。
- [依赖补回] DoExport 会清空产物 cloudfunctions 的 node_modules，出包后从备份 `prev_20261220_astc2` 补回 rank 锁定依赖（typescript 7.0.2 / sax 1.6.1 / wx-server-sdk ~2.6.3）。
- [遗留] ① 真机复测榜单 145 消除、消费后榜单水滴随余额下降、3D 贴图 ASTC 无发糊、深度手感；② UI 剪影/图鉴/散图标仍 Sprite 未压 ASTC，留下版本按真机观感评估压缩块大小；③ 本轮改动仍未 git 提交。
- [产物路径] `SleepBug_unity/SleepBug_unity/Builds/SleepBug_WX/minigame`；报告 `Builds/SleepBug_WX/build-report-20261220-fix.md`；日志 `Builds/wx-astc-20261220-fix.log`、`Builds/wx-batch-20261220-fix.log`；备份 `Builds/SleepBug_WX_prev_20261220_astc2`；任务书 `Docs/CC任务_ASTC脚本分流判据修正.md`。

## 2026-12-20 1.1.0 灰度真机日志复盘（日志 EgkiaOLAwJ，48808 字符）
- [已闭环·rank] 145 崩溃消除：boot/open-panel/resume 多轮 upload，depth/cleanup/tide/droplets 四条指标全 `upload ok`，无 -504002/无 145；水滴随当前余额回传 8600→8620→8664→8708→8712→8753→8851；tide-settle-bonus 显式入账 44/69 滴水；depthMax 防刷裁剪多次生效（239.25→238.75、240.5→239.75、240.75→240 等）。
- [已闭环·3D 贴图] 角色 6 张 base color（Cannonball/Crown/Pangxie/ShuiMu/Zhangyu/Mofang）WebGL 全部 ASTC；两张 Art 存疑图 `Art/Characters/未标题-1.png`、`Art/Characters/Pangxie/pangxie_Base_color_1002.png` 文件名与 GUID 均无引用，不进包。
- [P1·残留 BC] 真机 BC1(DXT1)×N / BC3(DXT5)×N 警告全部来自 `Resources/UI` 131 张 Sprite（奇观剪影/图鉴/散图标）；BC3 对应带 alpha 边缘图，BC1 对应无 alpha 实色块。上一轮刻意暂缓：ASTC 压二值刻线与透明小边缘有发糊风险，待真机观感后再定压缩块大小（4x4 最清晰 / 6x6 折中）。
- [P2·广告实例] 5 个 reason（tide-double/tide-stamina/morph-trial/reward-box/signin-makeup）各建激励视频实例、用完未销毁，微信提示「实例过多，请减少创建或 destroy」；伴生一次 `operateVideoPlayer:fail:internal error` errno=4。下版本评估单例复用或切场景 destroy。
- [历史无害·不阻断] getVolume 音量权限拒绝 errno102；HDRDebugView shader 不支持；Additional Lights Cookie GrayscaleHigh 回退 RGBA8；backgroundfetch privacy fail errno4；DN no-http2 检测 warn；ReportGameStart 未接入（开发阶段提示）；identity 缺 openid/unionid 回喂；广告实验 -13903 uv expt not hit（微信侧未命中）。
- [待补测] 本日志仅见 upload、无榜单 fetch 记录；需真机切日/周/总榜各打开一次，核对拉取正常、自身名次与水滴数和 HUD 余额对齐。
- [启动耗时] 启动 2903ms（callMain 427ms + 资源下载 2054ms + 解压 240ms）；首帧卡顿主要在下载/解压，UI Sprite 运行时解压在进场景时叠加。

## 2026-12-20 DN 后台灰度回传核查（只读，无代码改动）
- [链路通] DataNexus 日志查询（数据源 1227518365，AppID wx4e527625e15719d1，小游戏SDK，SDK 1.5.11）：全天 12-20 00:00–22:51 共 1,013 条，三类事件 START_APP / REGISTER / AD_VIDEO_FINISH 均回传；最新 22:44:24，覆盖 21:47 那版（21:46:50 广告看完、21:47:09 启动、21:49:18 注册），retry 0、无上报失败。
- [字段核对] 抽查 JSON：openid、AppID、app_version、app_env_version=release、设备型号/系统/网络/微信版本、场景值、ad_reason（如 tide-stamina）、session_id/device_id/action_id 齐全；1.1.0 新包事件版本号正确。
- [口径疑点·下版本评估] ① REGISTER 的 action_param 为空，未带新客/老客/回流标记，且与 START_APP 多次成对出现；若每次启动都打 REGISTER，注册数会虚高——建议仅身份云函数判定新注册时打，或 param 带 isRegisterUser/isReactiveUser 供后台去重。② 混有 1.0.9 旧版本设备回传（OPPO 一条 REGISTER app_version=1.0.9），白名单内旧包手机属正常，分析时按版本区分。③ install_time/update_time/ad_trace_time 均为 0，客户端未回填安装/更新时间（接 identity 历史缺口），新旧客归因偏弱，投流前最好补。
- [归因状态] 归因结果「归因中」、归因账户/营销单元「-」：灰度自然量未挂广告计划、无归因对象，属正常；接投放后才会挂到广告单元。
- [后台状态] 跳转「营销效果监测」后会话掉线回登录页；汇总图表需重新登录 + 配好转化规则并有投放数据后才出。排行榜/水滴/深度等业务数据走 CloudBase rank 自有库，不在 DN 埋点内。
- [待真机补验] 榜单 fetch（日/周/总榜拉取）后台无记录可查，需真机各打开一次核对列表、名次、昵称头像、水滴与 HUD 对齐。

## 2026-12-21 DN 后台补签广告核查（只读，无代码改动）
- [现象] 灰度账号看视频补签，看完广告但签到格子未补上。
- [DN 侧结论·埋点正常] 全天 12-21 00:00–11:44 共 65 条；补签时段三条 AD_VIDEO_FINISH（11:39:46 / 11:41:19 / 11:41:46）逐条点开核对：同一 openid `o1t9s3SFabT5IrdOwQ6kHJwky6kg`、同一 device_id `1bac1756…`、同一 session `fb0b85ff…`，`action_param.ad_reason` 全部为 `signin-makeup`；app_env_version=release、app_version **1.1.1**、iPhone 15 Pro Max / iOS 27.2.1 / 微信 8.0.81 / lib 3.18.2 / 场景 1089；retry=false、retry_count=0、SDK 1.5.11、数据源 1227518365。即广告「看完」信号已正常回传 DN，无上报失败、无重试。
- [范围边界] 补签是否入账、签到格子是否补上属客户端业务结果，DN 不记录；签到状态走本地存档，rank 云函数只存 depth/cleanup/tide/droplets，不存签到格子，后台查不到补签成败。
- [待客户端核查方向·交 CC 前先定] ① 激励视频 OnClose 回调 isEnded 是否严格判 true 才发奖（提前关闭/异常关也可能触发看完上报）；② 看完回调后补签入账/写存档是否真正执行；③ 补签次数/今日已补签限制是否导致重复观看不再发奖；④ 补签状态改后 UI 是否刷新、存档是否持久化（重启回退）。该账号 2 分钟内连续看 3 次补签广告（11:39:46、11:41:19、11:41:46，间隔约 1.5min/27s），像反复点补签、回调后发奖/状态更新未生效。
- [版本号待核对] 灰度包上报 app_version=1.1.1，与此前记录的 1.1.0 不一致，需确认工程当前版本号设置。

## 2026-12-21 补签链路 CC 只读排查（plan 模式，未改代码）
- [结论] 正常路径代码逻辑通顺，未发现 isEnded 写反、reason 错接、补签资格写反、存档 key 不一致、面板回退这类确定性缺陷。最可疑环节在「广告封装把 OnClose 结果交接给补签业务」的边界与可观测性。
- [P0 最可能] ① 加载超时/票据已消费或不匹配，OnClose 被 `Complete` 静默丢弃，业务回调根本没被调用；② 业务回调 `TryMakeup` 内部抛异常，面板不刷新、不写反馈。两者都会被 `SleepBugAdHost.Update` 的 `finally` 完播上报掩盖——所以后台有 `AD_VIDEO_FINISH` 只能证明 Host 收到 ok=true，**不能证明 TryMakeup 被执行或成功**（`SleepBugAd.cs:584-591`）。
- [P1 次可能] ① `signin-makeup` 是第 5 个常驻激励视频实例（预热新增、新广告位），真机已有「实例过多 / operateVideoPlayer internal error errno4」记录，组件在实例压力下不可靠；② 跨零点/换轮时 `TryMakeup` 用回调时刻 today 重算，missed 变 0 直接失败；③ D3 音乐档已拥有（newly=false）时签到状态只留内存、未无条件落盘。
- [代码证据要点] OnClose 取 `res.isEnded` 原样传 Complete（SleepBugAd.cs:411-416）；Complete 票据/reason 不匹配即 return（169-180）；面板 `!ok` 走 CancelMakeupAttempt+提示，ok 才 TryMakeup（SignInPanel.cs:588-596）；资格判定 BeginMakeupAttempt 与 TryMakeup 同组条件，未写反（SignInService.cs:470-473、622-659、669-760）；入账先改状态再 GrantTier，存档同步写回，无旧档覆盖路径（SignInService.cs:742-752、SleepBugSave.cs:1066-1080）。
- [待真机分流] 后台是否出现 `signin_makeup / signin_tier_claim / signin_success / music_unlock`（仅真正进发奖成功才打，SignInService.cs:826-833、MusicService.cs:153）：有→问题在落盘/刷新；无→根本没进发奖分支，优先查 finally 误发完播与 [SleepBugAd]/[SignIn] 日志。真机控制台关键字：`OnClose reason=signin-makeup isEnded=`、`加载超时(10s)`、`忽略迟到/重复/不匹配的广告回调`、`[SignIn] 发奖成功 makeup=True`、`Flush(signin-makeup-attempt)/Flush(droplet)/Flush(signin-grant)` 及任何 Exception 栈。
- [建议改动·待确认再全权] P0a 全链路加诊断日志（OnClose/丢弃分支/Complete 拒绝/面板出入口/TryMakeup 各 fail 分支），不改行为；P0b 完播埋点从 finally 移到业务回调确认成功之后（口径变严，需投放侧确认）；P1 超时票据归属、常驻实例按需懒加载/闲置销毁、跨天按票据兑现、音乐档无条件落盘。
- [约束] 广告实例/超时改动属广告封装，需主 Agent 明确放行；建议先只加诊断日志跑一次真机，再决定动哪一处。

## 2026-12-21 偶发「角色卡 Idle 不动」CC 只读排查（plan 模式，未改代码）
- [现象] 偶发非必现：其它 UI/收集物可点，点上浮角色卡住一直播 Idle、不上浮；切换角色后恢复正常。
- [主因·高置信] C# `_phase` 与 Animator 状态失配：Charge 中 `CancelPress()`（手指滑到/松在收集物）后，动画 CrossFade 回 Idle，过渡期间 `SyncPhaseFromAnimator()` 见当前状态仍是源状态 Charge，又把刚被 CancelPress 设成 Idle 的 `_phase` 写回 Charge；而「保住 SetTrigger(Go) 后那一帧 Idle」的豁免无条件放过 Charge 且无超时回收，于是永久停在 `_phase=Charge` + Animator `Idle`。后续点击被 `CanAcceptClick()` 挡掉（phase==Charge 拒绝），BeginHold 只挂起、ReleaseHold 不起跳。切角色 `Spawn/RespawnEquipped→BindAnimator` 重建 Animator 并复位 `_phase/_pendingCharge/_holding/_fingerDown` 才恢复。证据：JellyViewController.cs:1199-1208（CancelPress）、1705-1727（Sync inCharge 回写）、1739-1743（Charge 豁免）、812（CanAcceptClick 拒绝）、981-995 / 1137-1148（挂起不起跳）、253-272 / 523-558（切角色复位）；InputHandler.cs:80-87、95-108。
- [同源伴随缺陷] CancelPress 在 Up 态把 `_upStarted` 置 false，过渡中 Sync 见 `inUp && !_upStarted` 会调 `BeginRise()` 从旧 `_basePos` 重启整段上浮（可能回跳/重复入账），非卡 Idle 但同源，应一并修。
- [次因·中置信·时序型] `InterruptToCharge()` 从 Reaction/Up 直接 CrossFade 到 Charge，可能被动画机自带的「源状态退出→Idle」过渡抢占（7 个形态控制器均 m_HasExitTime=1 / ExitTime=1 / Duration 0.15 / InterruptionSource=Source），Animator 落到 Idle 后 Sync 清 `_interruptBlend`，又被 Charge 豁免守住，落入同一死锁；触发窗口窄，符合偶发。
- [潜在缺口·低概率] ① `_pendingCharge` 在 FireGoToCharge 静默 return 时不清、ReleaseHold 也不清，一旦残留 CanAcceptClick 永久拒绝；② `_interruptBlend` 无超时，动画机长期停过渡/Up 则永久拒绝；③ `ClearSuspendedPress()` 只清挂起/重播标记，不清 `_pendingCharge/_phase`。
- [可排除] Reaction 回 Idle 本身可靠（7 形态均有 Idle2/Idle3 与→Idle 过渡，无 StateMachineBehaviour/动画事件依赖）；全局输入屏蔽/OverBlockingUi 未拦住（收集物能点，且切角色不重置 InputHandler 的 _pressing/_jellyStarted）；链路无 try/catch，真抛异常 Unity 会打日志。
- [易误判项] `HitsJellyBody()` 用全部 Renderer 合并 AABB，可能偏大且随形态变化；点本体先走 TryPlayReaction/Interrupt，返回 true 则本次手势不进 BeginHold，观感近似 Idle 永不上浮，换形态改包围盒后「恢复」。真机需区分是状态残留还是点本体拦截/AABB 偏大。
- [建议改动·待确认再全权] P0a CancelPress 置「正在回 Idle」标志，Sync 期间不回写 Charge/Up，稳定 Idle 后清标志，加 ~0.3s 超时兜底 Play("Idle")，顺带修 Up 取消被 BeginRise 重启；P0b Charge 保护加期限（记 `_chargeArmedAt`，Animator 稳定 Idle 超 ~0.2s 即复位并清 `_interruptBlend/_pendingCharge/_upStarted`，仍按住可重试一次）；P1 InterruptToCharge 优先 Play("Charge") 或由看门狗兜底，不先改 7 个 .controller；P1 FireGoToCharge/ReleaseHold 松手清 `_pendingCharge` 并补超时；P2 加可开关诊断日志（[JellyReject]/[JellyCancel]/[JellyInterrupt]/[JellyChargeGuard]）。
- [真机待盯] 卡住瞬间字段 phase/pendingCharge/holding/fingerDown/holdSuspended/upReplayPress/interruptBlend/upStarted，animator 当前/下一状态、IsInTransition、normalizedTime；复现手势重点看是否含「Charge 中滑到收集物 / 松手落收集物」；点空水面若正常、点本体只播反应，则优先查点本体拦截与 AABB。

## 2026-12-21 CC 全权执行：角色卡 Idle 修复 + 补签诊断日志（编译通过，未出包未 git）
- [范围] A 角色卡 Idle 按只读排查 P0（+P1 低风险）全权修复；B 补签链路只加诊断日志，业务/埋点口径/广告实例生命周期/超时阈值一律未动。CC 默认 deepseek-flash，编译 0 error / 9 warning（既有，无新增）。
- [A 改动·JellyViewController.cs] 新增回 Idle 标志 `_cancellingToIdle` 与 0.3s 超时兜底（Play Idle 复位阶段+清过渡/挂起标志）；Charge 保护加 0.2s 期限与 `_chargeArmedAt`，稳定 Idle 超时即复位并清 `_interruptBlend/_pendingCharge/_upStarted`，仍按住可重试一次；Up 态取消以当前位置为新基准，避免被 BeginRise 从旧 `_basePos` 重启整段上浮；`_pendingCharge` 补 0.4s 超时清理，FireGoToCharge/ReleaseHold 松手清残留；InterruptToCharge 改 Play("Charge") 硬切；拒绝/取消/打断/守卫各分支打 `[JellyReject]/[JellyCancel]/[JellyInterrupt]/[JellyChargeGuard]` 诊断日志（含状态快照与 Animator 状态）。InputHandler.cs 未改；未改 7 个 .controller。
- [B 改动·仅日志] SleepBugAd.cs（OnClose/Complete 拒绝/丢弃分支/超时/OnError/创建与 Show 失败，带 reason/isEnded/nonce）、SignInPanel.cs（忙碌/资格/回调入口/取消/TryMakeup 前后）、SignInService.cs（BeginMakeupAttempt 与 TryMakeup 各 fail 分支、发奖成功分支）。关键字 `[SleepBugAd]` `[SignIn]`；未打印凭据/secret_key；未改完播埋点 finally 位置、未新增 DN 事件。
- [未执行] 未跑 Unity、未出包、未 git、未真机验收；工程台账 `Docs/工程工作记录.md` 已由 CC 追加条目。补签业务根因待真机采诊断日志后再定修复项；P0b 埋点口径移位、广告实例懒加载/销毁、跨天兑现、音乐档无条件落盘仍待放行。
- [待出包] 下一步主 Agent 跑 batchmode 出测试包，真机复现卡 Idle 并采集补签日志。

## 2026-12-21 出 Idle 修复 + 补签诊断测试包（batchmode，未 git 未提审）
- [结果] `DoExport = SUCCEED`、退出码 0；产物 `Builds/SleepBug_WX/minigame`。运行时 18.83 MB（≤20）、主包 1.15 MB（≤4）、wasmcode 4.79、data-package 12.89；rank node_modules 62.29 MB 不计额度。
- [校验 8 项] appid `wx4e527625e15719d1`/名称深海助眠；game.js+json；identity 无 node_modules、rank 6511；open-data 22；DN SDK 在位；无调试符号；bundleVersion=1.1.0；rank index.js MD5 `7B783362…` 与模板一致。
- [版本口径] DN `app_version` 取 `wx.getAccountInfoSync().miniProgram.version`（微信后台上传版本），与 Unity `bundleVersion` 是两个字段；灰度上报 1.1.1 来自后台填写，工程内 1.1.0 不影响上报，本轮未改后台版本号。
- [依赖] DoExport 清空产物云函数 node_modules，出包后从备份 `SleepBug_WX_prev_20261221_idlefix/minigame` 补回 rank 锁定依赖 6511 文件。
- [真机待验] ① 角色不再偶发卡 Idle（节奏点击/滑到收集物/打断进 Charge 各路径）；② 补签看完广告后抓控制台 `[SleepBugAd]/[SignIn]` 日志，定位回调丢弃/业务失败环节，再定业务修复；P0b 埋点口径移位、广告实例懒加载/销毁、跨天兑现、音乐档无条件落盘仍待放行。
- [未执行] 未 git、未上传体验版/提审、未进 Play/真机验收。

## 2026-12-21 CC 只读静态复核本轮包（无 P0，4 P1 / 5 P2，未改代码）
- [结论] 编译 0 error / 9 warning（既有，改动文件无新增）；无 P0：无编译错、无凭据泄露、无必现卡死/错发奖；B 块业务与埋点口径零改动已确认。
- [P1 待放行] ① Charge 超时复位漏清挂起/重播标志；② `_chargeRetryUsed` 未在每次新按压重置；③ 取基准未扣残余 `_holdSink` 致下沉/漂移；④ 二次 CancelPress 提前清回 Idle 保护。均为状态机边界隐患，单指常态手势不易复现。
- [P2 可缓] pendingCharge 超时未清按压态；DiagLog release 未宏隔离且 public 可变；B 块日志无统一开关/命名；诊断字符串提前拼接少量分配；nonce/requestId 可截短。
- [已核无问题] 切角色复位覆盖新增守卫；回 Idle 主闭环/pendingCharge 超时/Interrupt 硬切 trigger 清理齐全；既有手感主路径未破坏；B 块日志覆盖全分支、无敏感凭据。
- [待决策] P1 是否本轮一并补闭环、P2 日志开关是否留到正式包前处理，待用户拍板；未改源码、未出包、未 git。

## 2026-12-21 [发版规则][版本号][设置页] 包版本号 1.1.0 → 1.1.1 + 发版同步版本号长期规则
- [改动] 三处包版本号统一升到 1.1.1：`ProjectSettings/ProjectSettings.asset` 的 `bundleVersion`；`SleepBugBuild.cs` 微信专用导出方法与通用 `BuildTo` 内两处 `PlayerSettings.bundleVersion`。设置面板 About 运行时读 `Application.version`，不写死数字，随包版本显示 1.1.1；Prefab 烘焙旧文本由运行时覆盖，未改 Prefab。
- [规则固化] 新增长期发版纪律：每次发版（提审 / 灰度 / 体验版）前必须同步设置页版本号——三处 `bundleVersion` 一并升级，微信后台上传填写版本号须与工程一致；`SleepBugBuild.cs` 开放数据域 Layout 模板 `"version": "1.0.16"` 为 wx 插件版本号，与游戏版本无关，不动。规则副本落仓库根 `README.md`「发版版本号同步纪律」与工程台账 `Docs/工程工作记录.md`。
- [验证] Assets / ProjectSettings grep 确认包版本 `1.1.0` 已清零（仅 Docs 历史记录保留）；CC 编译 0 error / 9 warning（既有不增不减）。未启动 Unity、未出包、未 git、未真机验收；设置页显示 1.1.1 待实机核对。

## 2026-12-21 [出包][1.1.1][测试包] 重出 1.1.1 测试包并校验（未 git 未提审）
- [结果] batchmode `SleepBugBuild.BuildWeChatMinigame`，`DoExport = SUCCEED`、退出码 0；产物 `Builds/SleepBug_WX/minigame`。运行时合计 18.82 MB（≤20）、主包 1.13 MB（≤4）、wasmcode 4.79、data-package 12.89；rank node_modules 62.29 MB（不计额度）。
- [校验 8 项通过] appid `wx4e527625e15719d1` / 深海助眠；game.js+game.json；identity 无 node_modules、rank 6511 文件；open-data 22 文件；DN SDK 在位；无调试符号残留；bundleVersion=1.1.1；rank index.js MD5 `7B783362…` 与模板一致。
- [版本] 三处 `1.1.0 → 1.1.1`；设置页运行时读 `Application.version` 自动跟随；DN `app_version` 取微信后台填写值，与工程 bundleVersion 是两个字段，后台上传时填 1.1.1。
- [依赖补回] DoExport 清空产物云函数 node_modules，出包后从备份 `SleepBug_WX_prev_20261221_ver111/minigame` 补回 rank 锁定依赖 6511 文件。
- [未执行] 未 git 提交、未上传体验版/提审、未进 Play/真机验收；待真机验：设置页显示 1.1.1、角色不再偶发卡 Idle、补签看完后抓 `[SleepBugAd]/[SignIn]` 日志。报告 `Builds/SleepBug_WX/build-report-20261221-ver111.md`。

## 2026-12-21 [设置页][昵称][UID][个人资料] 昵称+UID 资料功能落地（CC 全权，编译通过，未出包未部署）
- [范围] 只做昵称 + UID，头像不做。参考「羊毛铺满地」仅借功能点，不照抄美术。定稿：系统键盘手打昵称（小游戏无 nickname 组件）；UID 前缀 `DG`+8 位数字（不用 SB）；自然周（北京时间周一 00:00）重置每周 1 次，无"首次取名免次数"特判，首次主动取名也占次数；同名提交不占次数；老昵称懒迁移不占次数。
- [改动·新增] `SleepBugNativeUi.cs`（ShowKeyboard/HideKeyboard/键盘三监听+Off 解绑/SetClipboardData 封装，编辑器空实现）、`ProfileServer.cs`（资料 DTO/缓存/FetchProfile/SubmitNickname/校验/调 identity 两 action）、`ProfileSectionView.cs`（资料区视图）。
- [改动·修改] `RankServer.cs`（仅加 `EnsureCloudReady()` 转发 cloud init）、`SettingsContentView.cs`（加 `profileSection`）、`SettingsPanel.cs`（顶部资料区+滑杆下移+旧 Prefab 运行时补建+OnShown 拉资料+OnHidden/OnDestroy 解绑键盘）、`sleepbugIdentity/index.js`（`getProfile`/`updateNickname`；users 加 uid/nickname/lastNicknameAt；新增 `uids` 集合原子占位防重；UTC+8 周限）。`sleepbugRank` 与 rank 集合未动；头像/广告/签到/音量/版本号未碰。
- [自检] identity `node --check` 通过；临时 csproj 编译 Assembly-CSharp / Editor 均 0 error / 9 warning（既有）；去 UNITY_EDITOR 临时 csproj 验证微信 #if 分支 0 error；Node 验周限/跨周/昵称过滤码点计数通过。
- [待跟进] ① identity 云函数未部署、`uids` 集合未建，真机联调前需部署；② `SettingsContent.prefab` 未重新烘焙（运行时已兼容补建，待编辑器烘焙 `profileSection` 引用）；③ 3 个新脚本 .meta 待 Unity 打开自动生成；④ 真机手感待验：键盘拉起/确认收起/剪贴板双提示/资料区与滑杆间距；⑤ 微信后台隐私指引需补录"玩家昵称（用于排行榜展示）"；⑥ 未出包、未 git、未 Play/真机截图。
- [任务书/Prompt] `SleepBug_unity/Docs/CC任务_设置页昵称与UID资料功能.md`、`CC只读Prompt_昵称UID调研.md`、`CC全权Prompt_昵称UID落地.md`；工程台账已由 CC 追加条目。
