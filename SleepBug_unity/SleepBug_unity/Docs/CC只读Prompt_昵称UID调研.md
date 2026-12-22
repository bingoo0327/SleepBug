你是只读调研角色（plan 模式，禁止修改/新建/删除任何文件）。

先完整阅读任务书：`Docs/CC任务_设置页昵称与UID资料功能.md`（相对工程根 `I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`）。

工程背景：Unity 2022.3.62f3 微信小游戏 WASM 导出；现有微信桥先例见 `Assets/Scripts/Core/SleepBugAd.cs`、`SleepBugTrack.cs`、`RankServer.cs`；云函数在 `Assets/WX-WASM-SDK-V2/Editor/template/minigame/cloudfunctions/`（sleepbugIdentity / sleepbugRank）。

请只读扫描后，逐条回答任务书第四节的 5 个问题，输出一份「改动清单 + 可行性结论」，要求：

1. WeChatWASM SDK / 工程模板里是否已有原生 input、nickname 填写器、剪贴板（setClipboardData）的 C# 封装？给出类型名与文件路径；没有则参照现有 `SleepBugDn` JS 桥给出最小注入方案（覆盖层 input 如何创建/定位/显隐/销毁、文本如何回传 C#）。
2. 资料字段（uid/nickname/lastNicknameAt）落库建议：方案甲（users / sleepbugIdentity 新增 getProfile、updateNickname）还是方案乙（并入 rank 文档 / sleepbugRank 新增 action）？给出推荐、理由、涉及的云函数 action 与字段名、与现有 fetch/upload 链路的衔接点。
3. 预计改动的精确文件清单：逐个列出路径（C# 视图 / 服务端 / 云函数 JS / 模板 JS / Prefab），每个文件是新增还是修改、改什么；本地缓存键名建议。
4. 风险点与规避：原生覆盖层 input 与 Canvas Modal 的显隐/层级、自然周跨天/时区判定（北京时间周一 00:00 重置）、昵称超长截断、编辑器与非微信平台降级、UID 生成碰撞重试。
5. 明确本次不触碰：头像 avatar 链路、广告、签到补签、榜单既有成绩口径、音乐/音量既有逻辑。

约束：只读，不写代码；结论里区分「SDK 已现成」「需走 JS 桥」「需新增云函数」三类；引用的文件路径必须真实存在，不要臆造 API。最后给出一份可直接执行的全权实施步骤摘要（按文件顺序）。
