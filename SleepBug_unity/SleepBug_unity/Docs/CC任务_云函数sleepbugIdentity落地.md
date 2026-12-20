# CC 任务：落地云函数 sleepbugIdentity 与云开发配置（全权执行）

## 工程与背景
- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`；Unity 2022.3.62f3；微信产物 `Builds\SleepBug_WX\minigame`。
- 已开通微信云开发环境：环境名 `sleepbug-cloud`，完整环境 ID `sleepbug-cloud-d1gw3ubdc655bc705`（免费体验）。
- 前端 SDK 骨架已落地：`Assets/Scripts/Core/SleepBugTrack.cs`、`Assets/WX-WASM-SDK-V2/Editor/template/minigame/dn-sdk-minigame/dn-sdk.js`。
- 前端调用：`wx.cloud.init`（envId 非空带 `traceUser: true`）→ `wx.cloud.callFunction({ name: 'sleepbugIdentity', data: {} })` → 返回 `{ openid, isRegisterUser, isReactiveUser }`。
- 已核实：`Builds/SleepBug_WX/minigame/` 每次导出会被递归清空，云函数必须放**自定义导出模板**目录，随构建拷贝；`project.config.json` / `game.json` 走 `mergeJSON`（Key-Value 叶子覆盖/新增，数组整枝替换）。

## 已拍板口径（不要改）
- 集合名：`users`；回流阈值：30 天（与 `dn-sdk.js` 的 `BACK_FLOW_DAY=30` 一致）。
- `isRegisterUser` 极性：`true` = 本次调用首次创建用户记录（前端据此调 `onRegister`）。
- 环境 ID：**显式填**完整 ID `sleepbug-cloud-d1gw3ubdc655bc705`，不依赖默认环境。
- `unionid` 落库；云函数内**不得**出现微信 AppSecret。

## 允许改动 / 新建的文件（仅限以下）

### 1. 新建云函数目录（自定义模板）
目录：`Assets/WX-WASM-SDK-V2/Editor/template/minigame/cloudfunctions/sleepbugIdentity/`

**`index.js`**（CommonJS，`exports.main`）：
- `const cloud = require('wx-server-sdk')`；`cloud.init({ env: cloud.DYNAMIC_CURRENT_ENV })`；`const db = cloud.database()`。
- `exports.main = async (event, context)`：
  1. `cloud.getWXContext()` 取 `OPENID` / `APPID` / `UNIONID`（大写）。
  2. 无 `openid`：`console.warn` 后返回 `{ openid: '', isRegisterUser: false, isReactiveUser: false }`。
  3. `users` 集合 `where({ openid }).limit(1).get()` 查记录：
     - 不存在：`add` 写入 `{ openid, appid, unionid, createdAt: db.serverDate(), lastLoginAt: db.serverDate() }`，`isRegisterUser=true`；并发撞唯一索引时回查，回查到按老用户处理，仍查不到则 `throw` 原错误。
     - 已存在：`isRegisterUser=false`；`lastLoginAt` 距今 `>= 30 天` 则 `isReactiveUser=true`；随后 `doc(user._id).update` 刷新 `lastLoginAt`、`appid`、`unionid`（更新失败只 `console.warn`，不阻断身份结果）。
  4. 返回 `{ openid, isRegisterUser, isReactiveUser }`（原生 boolean / string，不要包成 `data` 外壳；前端能兼容 `res.result` 直接对象）。
- 新用户分支不要重复更新 `lastLoginAt`；`lastLoginAt` 缺失按非回流处理。

**`package.json`**：
```json
{
  "name": "sleepbug-identity",
  "version": "1.0.0",
  "description": "SleepBug 身份云函数：openid + 新注册/回流标记",
  "main": "index.js",
  "dependencies": {
    "wx-server-sdk": "~2.6.3"
  }
}
```

### 2. 模板增量 `project.config.json`
- 路径：`Assets/WX-WASM-SDK-V2/Editor/template/minigame/project.config.json`。
- 先检查该文件是否已存在：
  - 已存在：读取后**合并**新增 `"cloudfunctionRoot": "cloudfunctions/"`，保留原有全部字段；不要整枝替换既有 `packOptions.ignore` 数组。
  - 不存在：新建仅含 `{ "cloudfunctionRoot": "cloudfunctions/" }` 的增量 JSON。
- 不要配 `cloudbaseRoot`；不要加 `miniprogramRoot` 兜底（除非现有文件已有，保持原样）。

### 3. 修改 `Assets/Scripts/Core/SleepBugTrack.cs`
- 第 28 行 `public const string CloudEnvId = "";` 改为：
  `public const string CloudEnvId = "sleepbug-cloud-d1gw3ubdc655bc705";`
- 同步更新该常量上方注释：说明已显式填入该环境 ID，与云控制台 `sleepbug-cloud` 环境一致。
- 其余 C# 逻辑、常量、广告落点一律不动。

## 不要做（禁止项）
- 不 git 提交、不打包导出微信包、不在开发者工具里上传/部署云函数。
- 不修改 `dn-sdk.js` 的身份/上报逻辑（已支持 envId 透传与 traceUser）。
- 不在云函数或客户端放微信 AppSecret；不引入 `code2Session`。
- 不重构、不格式化、不重命名与本任务无关的文件；不动广告位 ID / reason。
- 不新建 `users` 集合或索引（控制台手工项，主 Agent 后续处理）。

## 验收标准（CC 侧保证）
- `node --check` 校验 `index.js` 语法通过；`package.json` 为合法 JSON。
- Unity 编译 **0 error**（warning 不新增与本任务相关的；不进 Play、不截图）。
- 产物预期：模板下 `cloudfunctions/sleepbugIdentity/index.js`、`package.json` 落盘；`project.config.json` 含 `cloudfunctionRoot`；`SleepBugTrack.CloudEnvId` 为完整环境 ID。
- 在 `Docs/工程工作记录.md` 追加一条记录：日期（2026-12-11）、主题（云函数 sleepbugIdentity 落地）、涉及文件清单、要点、验证状态（编译 0 error / node 语法通过 / 未导出未提交）。
