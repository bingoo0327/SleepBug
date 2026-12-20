# CC 任务：排查内测调试包"资源下载失败 / 分包超时"弹窗（只读）

## 一、背景与现象

- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 产物包：`Builds\SleepBug_WX\minigame`（调试版，含 SLEEPBUG_DEV 调试面板）
- 现象：该包在微信开发者工具里启动后弹白色弹窗：
  - 标题「资源下载失败」
  - 副文「长时间未完成资源包下载」
  - 按钮「重启游戏」
- 控制台可见本游戏日志：RankServer 上传 score、`[SleepBugMini] identity applied, register=false, reactive=false`、`[PLUGIN MONITOR] frame=167; cost=170ms; runtime=4479ms`、Save 存档 `depth=8995 rose=35 drops=1435 clear=0`。

## 二、主 Agent 已核事实（避免重复劳动，可直接采信）

1. `data-package/06384830bba72727.webgl.data.unityweb.bin.br` 15.99MB、`wasmcode/e5ed9c44aaa4c746.webgl.wasm.code.unityweb.wasm.br` 4.88MB，与 `webgl/` 中间产物逐字节一致，拷贝无损。
2. br 文件名 MD5 前缀与 `minigame/game.js` 的 `DATA_FILE_MD5` / `CODE_FILE_MD5` 一致。
3. `game.json` 已声明分包 `wasmcode`、`data-package`，并配 `parallelPreloadSubpackages` 并行预加载。
4. `game.js` 的 `loadDataPackageFromSubpackage: true`、`compressDataPackage: true`、`DATA_CDN: ''`，与 12-19 能跑的历史包 `Builds\SleepBug_WX_prev_20261219_worldrank\minigame\game.js` 配置结构一致。
5. 工程资源全部走 `Resources.Load` 本地打包，未发现远程 CDN 按需下载逻辑；`DATA_CDN` 为空。
6. 本轮出包无 SDK「资源文件过大」LogError，未降级 CDN，data-package 正常在位；无调试符号残留。
7. 弹窗中文文案「长时间未完成资源包下载 / 重启游戏」**不在本地产物任何 .js 内**（已全量检索），判断来自远程 UnityPlugin 插件（`requirePlugin('UnityPlugin')`，provider `wxe5a48f1ed5f544b7`，版本 1.3.13）的启动加载层。

## 三、CC 排查范围（只读，不改业务代码 / 素材 / 产物）

请在工程与产物内静态梳理，重点对照以下来源：

- 产物：`Builds\SleepBug_WX\minigame\game.js`、`game.json`、`events.js`、`check-version.js`、`unity-namespace.js`、`webgl.wasm.framework.unityweb.js`、`unity-sdk\*`、`dn-sdk-minigame\*`。
- 官方模板：`Assets\WX-WASM-SDK-V2\Editor\template\minigame`（对照模板应有的分包/加载配置与文件）。
- 历史合格包：`Builds\SleepBug_WX_prev_20261219_worldrank\minigame`（12-19 可正常跑）。
- 出包脚本：`Assets\Scripts\Editor\SleepBugBuild.cs`（`assetLoadType`、`compressDataPackage`、加载页补丁等写入点）。

### 需要回答的问题

1. 分包（data-package / wasmcode）从声明、预加载、下载、解压到读取的完整链路是怎样的？插件启动层在哪一步会判定"资源包下载超时/失败"并弹此窗？
2. 当前包与 12-19 合格包之间，逐项比对任何差异：配置项、文件缺失/多余、资源路径、MD5、`DATA_FILE_SIZE` 取值与原始/压缩包关系、压缩开关、预加载列表、缓存目录、SDK/插件版本、open-data 与插件依赖是否缺文件。
3. `DATA_FILE_SIZE: '23081334'`（22.01MB）与 br 实际 15.99MB、`webgl/Build/webgl.data` 22.54MB 三者口径关系是什么？该字段若被插件用于进度/校验，是否存在对不上而触发失败的风险？
4. `checkVersion()` 是否存在拦截启动、导致插件未正常加载分包的可能？
5. 给出根因假设排序，并把每条假设归类为：**A. 产物/配置问题（可在工程内修）** / **B. 开发者工具缓存或环境问题（清缓存/重编译/真机可验证）** / **C. 模拟器解压性能问题（真机正常即可）**。

## 四、验收标准

- 产出一份结构化结论：链路梳理 + 当前包 vs 合格包差异表 + 根因假设排序（A/B/C 归类）+ 每条假设对应的验证方法。
- 若判断为 A 类产物问题，必须给出**精确修复点**（文件路径、字段/配置、期望值），但本轮**只定位、不修改**。
- 结论写入工程台账 `Docs\工程工作记录.md`（追加本次排查小节，标注只读、未改代码）。

## 五、硬约束

- 只读模式：不改任何业务代码、素材、meta、产物文件；不进 Play、不出包、不截图、不上传发布。
- 不顺手重构无关文件；不扩展到广告回调、埋点、榜单等其他模块。
- 编译/运行时验收不在本轮范围；若发现明显代码缺陷，只记录不修复。
- 工程内若存在 `Temp/UnityLockfile` 或 Unity 进程占用，不要结束进程，仅报告。
