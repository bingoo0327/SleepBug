# SleepBug · 深海助眠

深海题材的治愈系休闲小游戏。玩家操控水母在深海中上浮，清理并收集垃圾，靠"水滴"经济逐步下潜，配合奇观收集与排行榜。节奏慢、无对抗、无失败惩罚，定位是睡前放松。

- 引擎：Unity **2022.3.62f3**
- 目标平台：微信小游戏（团结引擎转换）
- 主语言：C#（113 个脚本）
- 正式名称（备案用名）：**深海助眠**

---

## 目录结构

```
SleepBug/
├── SleepBug_unity/
│   ├── SleepBug_unity/            # Unity 工程本体
│   │   ├── Assets/
│   │   │   ├── Scripts/           # Core / View / Editor
│   │   │   ├── Art/               # 美术资源
│   │   │   ├── Resources/         # 运行时加载资源（音频、UI 图）
│   │   │   ├── WX-OpenData/       # 微信开放数据域（排行榜）
│   │   │   ├── WX-WASM-SDK-V2/    # 微信 SDK 接入层
│   │   │   ├── WebGLTemplates/    # 小游戏导出模板
│   │   │   ├── Scenes/ Shaders/ Settings/ UI/
│   │   ├── ProjectSettings/
│   │   ├── Packages/              # 只提交 manifest.json / packages-lock.json
│   │   └── Docs/                  # 工程内文档（任务书、工作记录）
│   ├── 项目文档/                   # 设计/规格/备案/软著文档主目录
│   ├── Tools/
│   └── unity-mcp/                 # 本地工具克隆，不入库
├── 3D文件/                         # 模型与材质源文件（.spp/.zpr 不入库）
├── UI/  UI参考/  水母UI_Layers/     # 设计稿与切图
├── 奇观素材/  wonder_silhouettes/   # 奇观剪影素材
├── 软署/                           # 软著与备案提交材料（本地留档）
├── _shots/                         # 验收截图（文档中引用的证据）
├── _tools/                         # 辅助脚本
└── README.md
```

---

## 快速开始

1. 用 Unity **2022.3.62f3** 打开 `SleepBug_unity/SleepBug_unity`。
2. 恢复微信 SDK 包（该目录体积大且有独立 git 源，未入库）：

   ```powershell
   cd SleepBug_unity\SleepBug_unity\Packages
   git clone https://gitee.com/wechat-minigame/minigame-tuanjie-transform-sdk.git com.qq.weixin.minigame
   ```

   `Packages/manifest.json` 中以 `file:com.qq.weixin.minigame` 引用它，缺这个目录 Unity 会报包找不到。

3. 微信侧插件授权（首次导出前必须做，否则小游戏启动黑屏、卡在"页面加载中"）：
   - 登录微信公众平台，在小游戏后台分别添加并授权：
     - **UnityPlugin（Unity适配）** `wxe5a48f1ed5f544b7`
     - **Layout（开放数据域渲染库）** `wx7a727ff7d940bb3f`
   - 开放数据域代码 `Assets/WX-OpenData/open-data/index.js` 硬依赖 `requirePlugin('Layout')`。
   - 插件未授权时的完整排查记录见 `项目文档/29-微信小游戏启动失败·插件未授权排查与修复方案.md`。

4. 导出：`Assets/Scripts/Editor/SleepBugBuild.cs` 是构建入口，产物输出到 `Builds/SleepBug_WX/minigame`（`Builds/` 不入库）。

### 发版版本号同步纪律（长期规则）

每次发版（提审 / 灰度 / 体验版）前，必须同步游戏内设置面板底部 About 的版本号：

- About 文案由 `SettingsPanel` 运行时拼接 `"深海助眠 · 版本 " + Application.version`，**版本号取自包版本 `Application.version`，不在代码 / Prefab 里写死数字**。
- 发版时把包版本 `bundleVersion` 一并升到新版本号，共三处：`ProjectSettings/ProjectSettings.asset` 的 `bundleVersion`，以及 `SleepBugBuild.cs` 微信专用方法与通用 `BuildTo` 内两处 `PlayerSettings.bundleVersion`；改完设置页自动跟随显示新号。
- 微信后台上传时填写的版本号，必须与工程 `bundleVersion` 一致（DN 上报 `app_version` 取后台填写值，与工程是两个字段，互不影响）。
- 注意：`SleepBugBuild.cs` 里开放数据域 Layout 模板的 `"version": "1.0.16"` 是 wx openData 插件版本号，**与游戏版本无关，不要改动**。

---

## 未入库内容

仓库刻意排除了生成物与大型源文件，克隆后需要本地补齐的部分：

| 内容 | 体积 | 处理方式 |
|---|---|---|
| `Library/`、`Temp/`、`Logs/` | 约 2.8 GB | Unity 首次打开自动重建 |
| `Builds/` | 约 154 MB | 重新构建生成 |
| `Packages/com.qq.weixin.minigame` | 约 169 MB | 按上文 git clone |
| `SleepBug_unity.7z` 备份包 | 1.0 GB | 仅本地备份 |
| `*.psd` / `*.psb`（UI 源稿） | 约 244 MB | 本地留档 |
| `*.spp` / `*.zpr`（Substance 材质源） | 约 375 MB | 本地留档 |
| `TextToolDatas/`、`_backup_source/`、`_draft/` | 约 35 MB | 工具临时数据 |
| `软署/申请签章*.pdf` | 约 19 MB | **含签名与身份证等个人信息，禁止入库**，由 `.gitignore` 拦截 |

入库主体是：Unity 源码与资产（约 201 MB）+ 项目文档 + 软著材料截图 + 设计切图（奇观素材、剪影）+ 验收截图，合计约 363 MB / 2887 个文件。

> 注意：本仓库为公开仓库。涉及签名、身份证、营业执照、后台密钥等材料一律不得提交；新增此类文件前先确认它落在 `.gitignore` 规则内。

---

## 文档入口

- `SleepBug_unity/项目文档/00-项目总览.md` —— 从这里开始读
- `SleepBug_unity/项目文档/17-工程工作记录.md` —— 文档索引；完整正文在 `SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md`
- `SleepBug_unity/项目文档/11-Unity 3D 技术架构.md` —— 技术架构
- `SleepBug_unity/项目文档/15-URP渲染配置与坑位清单.md` —— 渲染配置与已知坑
- `SleepBug_unity/项目文档/29-微信小游戏启动失败·插件未授权排查与修复方案.md` —— 插件问题排查
- `SleepBug_unity/项目文档/30-游戏改名设计与关键词策略.md`、`31-命名策略复核与候选名评估.md` —— 命名与搜索词策略

---

*仓库初始化：2026-12-01*
