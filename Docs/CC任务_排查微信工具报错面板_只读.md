# CC 任务：只读排查微信开发者工具报错面板（不改代码）

## 日期
2026-12-07

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，WebGL/微信小游戏，竖屏）

## 任务性质
**只读排查（plan 模式）**：只允许读/搜/核对，**不得修改任何源码、模板、配置、meta、产物**；不编译、不打包、不进 Play、不提交 git。产出一份归属判断与改动清单（是否需要改、改哪个文件、怎么改），由主 Agent 与用户拍板后再派全权任务。

## 背景：本地开发者工具日志里观察到的条目
日志目录：`C:\Users\Administrator\AppData\Local\微信开发者工具\User Data\2ca4252ffa87560ea1fd48b913e45179\WeappLog\logs\`（注意：这份是 19:02 旧包会话，新包 23:01 导入后日志未落盘，堆栈被工具截断）。

观察到三类条目：
1. **红色 TypeError**：`[cp] eval script,evaluate_id #1,failed,TypeError: Cannot read properties of undefined (reading 'envType')`，出现在 `!!! remote-debug` 上下文之后。
2. **黄色 game.json 告警**：`__warning__: 无效的 game.json ["iOSHighPerformance"]、game.json ["iOSHighPerformance+"]、game.json ["parallelPreloadSubpackages"]`。
3. 工具内部噪音（不必作为问题）：`fetchDevices error / no devices found / iOS usb connect false`（真机未连接）、`runAllAsync error 可以忽略的`（SDK 自标注可忽略）、大量 `backendManager / Fileutils / ReactiveCache` 日志。

## 已做的前置定位（主 Agent 已查，避免重复）
- 工程 `Assets` 全目录检索 `envType / getEnterOptionsSync / getLaunchOptionsSync / EnterOptions / LaunchOptions`：仅命中 `Assets/WebGLTemplates/WXTemplate2022TJ/index.html` 的 `WX_GetEnterOptionsSync()`、`WX_GetLaunchOptionsSync()` 两个桩，均 `return JSON.stringify({})`，不读 `envType`。
- 产物 `Builds/SleepBug_WX/minigame` 全目录检索 `envType`：0 命中。
- 业务 C# 脚本里没有直接读 `envType` 的点。

## 需要你核对并回答的问题
1. **启动参数读取链路**：从 `Assets/Scripts/Core/DeepSeaBootstrap.cs` 及启动相关脚本、`Assets/WebGLTemplates/WXTemplate2022TJ/index.html`、产物 `minigame/game.js` 生成链路（`Assets/Scripts/Editor/SleepBugBuild.cs` 与微信 SDK 包 `Packages/com.qq.weixin.minigame`）梳理：我方代码是否在任何地方读取微信启动/进入参数对象（`wx.getLaunchOptionsSync` / `wx.getEnterOptionsSync` / 插件传入的 options）并访问其字段而未判空？列出文件、行号、代码片段。
2. **`envType` 报错归属判断**：结合上面链路，判断这条 `Cannot read properties of undefined (reading 'envType')` 更可能来自：(a) 我方 C#/JS/模板代码；(b) Unity 微信插件 SDK（`requirePlugin('UnityPlugin')`，provider `wxe5a48f1ed5f544b7`，版本见产物 `game.json` / `unity-sdk`）内部；(c) 开发者工具 remote-debug 求值环境本身。给出依据（哪段代码/哪个产物文件支持该判断）。若属 (b)/(c)，明确说明工程侧无需改代码，不要臆测插件内部实现。
3. **game.json 三个无效字段来源**：定位 `iOSHighPerformance`、`iOSHighPerformance+`、`parallelPreloadSubpackages` 是由 `SleepBugBuild.cs` 哪段配置、还是微信 SDK 包默认生成写进产物 `minigame/game.json` 的；当前开发者工具基础库不认这三个字段是否仅为兼容告警、不影响运行；若要消除告警，可在哪个配置项关闭（只给方案，不改）。
4. **SDK 版本与基础库兼容**：核对产物 `game.json` 里 UnityPlugin 版本、`unity-sdk` 目录版本，以及工程 `Packages/com.qq.weixin.minigame` 版本；判断是否存在 SDK 版本与当前工具基础库不匹配的迹象。
5. **其它我方侧隐患**：顺带扫一遍启动/广告/存档/插件 require 链路，有没有会在微信环境抛未捕获异常、或对 undefined 解引用的我方代码点（只列确有依据的，不泛泛而谈）。

## 输出格式（写在你的最终回复里，不落盘文件）
- **结论一句话**：报错面板里哪些是我方代码问题、哪些是 SDK/工具环境噪音。
- **逐条归属表**：条目 | 归属(a/b/c) | 依据(文件:行号/产物文件) | 是否需要改 | 建议改动。
- **game.json 三字段**：生成位置、是否致命、消除告警的可选方案。
- **待用户/主 Agent 补充的信息**：若定位插件内部报错需要当前 Console 完整堆栈，请明确列出需要用户贴什么（红色报错全文、文件名、堆栈、基础库版本号）。
- **边界声明**：本次只读，未改任何文件；列出若后续要改，精确到文件与改动点的清单。

## 不许做
- 不修改/新建/删除任何工程文件、产物文件、meta、配置。
- 不编译、不打包、不进 Play、不截图、不提交 git。
- 不改动 `SleepBugBuild.cs` 的打包配置本身；不升级/替换 SDK 包。
