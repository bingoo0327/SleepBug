# CC 任务：SleepBug 微信小游戏云函数 sleepbugIdentity 落地方案（只读，不写文件）

## 背景
- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`；Unity 2022.3.62f3；微信产物 `Builds\SleepBug_WX\minigame`。
- 已开通微信云开发环境：环境名 `sleepbug-cloud`，完整环境 ID `sleepbug-cloud-d1gw3ubdc655bc705`（免费体验环境）。
- 前端 SDK 骨架已落地：`Assets/Scripts/Core/SleepBugTrack.cs`、`Assets/WX-WASM-SDK-V2/Editor/template/minigame/dn-sdk-minigame/dn-sdk.js`。
- 前端调用契约：`wx.cloud.init`（envId 留空=默认环境）→ `wx.cloud.callFunction({ name: 'sleepbugIdentity' })` → 返回 `{ openid, isRegisterUser, isReactiveUser }`。

## 只读核实（不要改任何文件、不提交、不打包）

1. **插件导出模板与构建拷贝机制**
   - `Assets/WX-WASM-SDK-V2/Editor/template/minigame/` 目录结构；
   - `Assets/Scripts/Editor/SleepBugBuild.cs`、`SleepBugWxLifeCycle.cs` 如何把模板/文件注入导出产物；重新导出时哪些文件会被覆盖、哪些目录会保留；
   - 新增 `cloudfunctions` 目录应放哪里，才能在 Unity 重新导出微信包后仍被开发者工具识别（`cloudfunctionRoot` 指向哪里）。

2. **云函数最小落地配置**
   - 小游戏根目录 `Builds/SleepBug_WX/minigame/project.config.json` 当前无 `cloudfunctionRoot`；核实需要加什么字段、目录约定（`cloudfunctions/<函数名>/index.js` + `package.json`）；
   - `wx-server-sdk` 依赖版本、云函数入口签名（`exports.main`）、`getWXContext()` 取 `OPENID` / `APPID` / `UNIONID` 的写法；
   - `users` 集合：openid 唯一索引、新注册 / 30 天回流判断、`lastLoginAt` 更新逻辑草案。

3. **前后端一致性核对**
   - 核对前端现有云函数调用名、环境 ID 留空方式，确认云函数名、返回字段与 `dn-sdk.js` / `SleepBugTrack.cs` 一致；列出任何不一致。

## 输出（写在回复里，不落盘）

- 新建文件清单（路径 + 作用）、需要改的配置文件与字段、放在工程哪一侧才能随导出保留。
- 云函数 `index.js` 与 `package.json` 内容草案。
- `project.config.json` 建议改动（含 `cloudfunctionRoot` 值）。
- 待主 Agent / 用户确认项（集合名、回流天数、`isRegisterUser` 极性等）。

## 禁止项
- 不写文件、不改源码、不 git 提交、不打包导出。
- 不在客户端 / 云函数里放微信 AppSecret。
- 不重构与本任务无关的文件。
