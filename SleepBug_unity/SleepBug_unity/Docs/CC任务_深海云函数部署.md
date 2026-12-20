# CC 任务：深海助眠 sleepbugIdentity 云函数本地就绪 + CLI 部署

> 模式：全权模式。不 git 提交、不 Unity 导出、不打包。
> 工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
> 默认模型：deepseek-flash。

## 1. 背景

深海助眠（Unity 2022.3.62f3，AppID `wx4e527625e15719d1`）身份云函数 `sleepbugIdentity` 源码已在 Unity 自定义导出模板内，但当前微信产物是旧导出，尚未带上 `cloudfunctions`，产物 `project.config.json` 也没有 `cloudfunctionRoot`。本次把云函数在产物目录就绪，并用微信开发者工具 CLI 部署到云环境 `sleepbug-cloud-d1gw3ubdc655bc705`（云端安装依赖）。

## 2. 精确文件清单

- 模板源（先改这里）：
  - `Assets\WX-WASM-SDK-V2\Editor\template\minigame\cloudfunctions\sleepbugIdentity\index.js`
  - `Assets\WX-WASM-SDK-V2\Editor\template\minigame\cloudfunctions\sleepbugIdentity\package.json`
- 产物目标（同步副本，排除 `.meta`）：
  - `Builds\SleepBug_WX\minigame\cloudfunctions\sleepbugIdentity\index.js`
  - `Builds\SleepBug_WX\minigame\cloudfunctions\sleepbugIdentity\package.json`
- 产物配置：`Builds\SleepBug_WX\minigame\project.config.json`

## 3. 动作

### 3.1 模板云函数补「自动建集合」兜底

参照摆摊王已落地写法（`I:\NewWork2026\我是摆摊王小游戏\KingOfSales\cloudfunctions\dnIdentity\index.js`），在深海 `index.js` 的 `add` 失败分支补一层兜底：

- `db.collection(COLLECTION).add(...)` 抛错后：尝试 `await db.createCollection(COLLECTION)`，再 `add` 重试一次；
- 建集合/重试仍失败只 `console.warn`，不阻断身份结果；
- 重试成功后按新用户返回；回查逻辑保留。

必须保留深海现有字段语义，不得改成摆摊王字段名：
- 集合名 `users`；记录字段 `openid / appid / unionid / createdAt / lastLoginAt`；
- 返回原生 `{ openid, isRegisterUser, isReactiveUser }`，无 `data` 外壳；
- 已存在用户：`isRegisterUser=false`；`lastLoginAt` 距今 ≥30 天 `isReactiveUser=true`；随后刷新 `lastLoginAt/appid/unionid`，更新失败仅 warn；
- `getWXContext()` 无 openid 时返回空 openid + 双 false。

### 3.2 同步到产物目录

- 把改好的模板 `index.js`、`package.json` 复制到产物 `cloudfunctions\sleepbugIdentity\`；不复制 `.meta` 文件。
- 产物 `project.config.json` 合并 `"cloudfunctionRoot": "cloudfunctions/"`；保留现有 `setting / appid / projectname / compileType / packOptions / condition` 等全部字段，不覆盖、不删项。

### 3.3 本地校验

- `node --check index.js` 通过；
- `package.json` 为合法 JSON，依赖保持 `wx-server-sdk: "~2.6.3"`；
- 产物目录内云函数文件齐全。

### 3.4 CLI 部署（云端安装依赖）

CLI 路径：`C:\Program Files (x86)\Tencent\微信web开发者工具\cli.bat`
执行（`-r` 表示云端安装依赖，不上传 node_modules）：

```
cli cloud functions deploy --env sleepbug-cloud-d1gw3ubdc655bc705 -r --names sleepbugIdentity --project "I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity\Builds\SleepBug_WX\minigame"
```

若 CLI 提示需先开启服务端口或未登录，如实记录原始报错，不要自行改开发者工具设置。

### 3.5 云端核对

- `cli cloud functions list --env sleepbug-cloud-d1gw3ubdc655bc705 --project <产物目录>`
- `cli cloud functions info --env sleepbug-cloud-d1gw3ubdc655bc705 --names sleepbugIdentity --project <产物目录>`

确认云端已存在 `sleepbugIdentity`，把 list/info 返回的关键信息记录下来。

### 3.6 工作记录

在 `Docs\工程工作记录.md` 追加一条：日期 2026-12-12、主题「深海 sleepbugIdentity 云函数部署」、涉及文件（模板/产物云函数、产物 project.config.json）、要点（补自动建集合兜底、cloudfunctionRoot、CLI deploy 云端装依赖、云端核对结果）、验证状态（CLI 返回结果；`users` 集合 openid 唯一索引与「所有用户不可读写」权限待云控制台设置；未 git 提交/未 Unity 导出/未实机联调）。

## 4. 禁止项

- 不改任何 C# 脚本、不改游戏 wasm/素材/预制体/材质；不碰 `Builds\` 下其他 `_prev_*` 备份目录。
- 不执行 git 命令；不触发 Unity 重新导出；不打包上传体验版。
- 不擅自创建数据库索引或修改集合权限（CLI 无此能力，留待云控制台人工设置）。
- 不顺手重构云函数、不改事件名/广告位/前端埋点逻辑。
