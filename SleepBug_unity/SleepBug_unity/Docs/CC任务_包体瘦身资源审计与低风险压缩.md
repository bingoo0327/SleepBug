# CC 任务：包体瘦身——资源审计 + 低风险压缩（先出测试包看体积）

## 背景与目标
- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 当前正式包：`Builds/SleepBug_WX/minigame`，minigame 合计 **21.60 MB（22,654,337 字节）**，超微信 20MB 限制约 1.60MB；主包 1.15MB 合格。`data-package` 15.68MB 为主要构成。
- 资源审计现状（主 Agent 已扫）：
  - `Assets/Resources/Characters` 上架 7 形态（ShuiMu/Zhangyu/Pangxie/Cannonball/Crown/Mofang/Turtle），35 条 `.anim` 磁盘合计 **323.33MB**（单条 Idle 16–25MB，`m_Compressed:0`、`m_UseHighQualityCurve:1`、24fps 逐帧、明文 YAML 曲线+切线+权重）；FBX 网格 0 个（网格动画已烘焙成 .anim）。
  - `Assets/Art/Characters` 是源 FBX（每条动画一个 fbx，约 1.2MB）；`Assets/Art/_ShelvedThisBuild` 40.10MB 是 3 个本版不上架角色（Chrysaora / PacificSeaNettle / MoonJellyfish_01）旧版，已核查**无脚本/Prefab/场景引用**（仅 `SleepBugBuild.cs:169` 注释提及）。
  - 贴图：`Resources/UI` 176 张 PNG 2.52MB；角色 Base_color 各 130KB 上下。
  - 音频：`Resources/Audio` mp3 5.76MB + wav 1.25MB。
  - 上架角色清单以 `Assets/Scripts/Core/MorphShop.cs` 的 `Forms` 为准；Xia、BigFish 为图鉴/背景鱼，**有引用，保留**。

## 允许改动范围（按优先级，低风险直接执行；高风险只列方案不动手）

### A. 引用审计（先做，只读）
1. 对 `Assets/Resources` 下资产做 GUID 引用核查（脚本字符串路径、Prefab、场景、控制器、材质互相引用），列出「未被任何上架链路引用」的资产清单（路径 + 大小 + 引用判定依据）。
2. 输出分类：①确定废弃可归档；②存疑待主 Agent 确认；③在用保留。**未被确认废弃的，一律不删不移。**

### B. 游离目录归档（确定无引用后执行）
1. 将 `Assets/Art/_ShelvedThisBuild` **整个目录（含全部 .meta）移出 Assets**，备份到工程外：`I:\NewWork2026\SleepBug\_archive\ShelvedThisBuild\`（保持内部相对结构与 .meta）。
2. 归档前再次确认无 `.cs/.prefab/.unity/.asset/.controller` 引用其 GUID；归档后检查 `SleepBugBuild.cs` 等脚本没有写死该目录路径。
3. 此目录在 Art 下、非 Resources，按理本就不进包；归档目的是清工程冗余、防误打包，**不要指望它直接减当前包体**。

### C. 贴图导入设置复核（低风险，不改图片内容）
1. 复核 `Resources/UI`、`Resources/Characters`、`Resources/Wonders` 下 PNG 的 **WebGL 平台覆盖**导入设置：`maxTextureSize` 不超过 512（UI 图标/角色贴图均可 512），保持 `textureCompression:1`（压缩），`compressionQuality:50` 上下。
2. 顶层 `maxTextureSize:2048` 且 WebGL 覆盖缺失的，补上 WebGL 512 覆盖；已有 WebGL 512 的不动。
3. 不重绘、不裁切、不替换图片；不改动 sprite 边框/轴心/PPU。

### D. 音频排查（先标记，不删除）
1. 核查 `Resources/Audio` 下每个 mp3/wav/ogg 是否被脚本引用（含工具生成的 controller/配置）。
2. 列出未被引用的音频清单（路径 + 大小 + 判定）；**本轮不删除**，也不强行转码；若某 BGM 在导入设置里可调低采样率/码率且不影响播放，记录可选项即可。

### E. 动画体积（高风险，保守处理）
1. 先读现有角色工具（如 `PangxieTool.cs`、`ZhangyuTool.cs` 等）与对应 FBX 导入设置，定位 35 条 .anim 膨胀的真正来源：是 FBX 导入采样率/高质量曲线，还是工具导出独立 clip 时写死了 `m_UseHighQualityCurve:1` / 未压缩。
2. **安全层可做**：在不删减关键帧、不改变采样率、不改动作形态的前提下，对独立 clip 关闭 `m_UseHighQualityCurve`（高质量曲线切线权重）并启用曲线压缩；若该字段在独立 clip 上不被打包流程采纳，如实记录「设置未生效」，不要伪造收益。
3. **禁止**：降采样帧率、合并 Idle1/2/3、删减关键帧、改动角色动作姿态——这些有动效手感风险，本轮只在工作记录里列成「待确认候选」，不动手。

## 明确禁止
- 不删除、不覆盖任何在用角色/贴图/音频/脚本/场景/Prefab/材质；不删 .meta 之外的引用链。
- 不重构无关代码、不顺手格式化无关文件；不改广告位 ID、云环境、DN 配置、存档字段、榜单口径。
- 不执行 git 命令；不触发 Unity 出包；不进 Play 模式截图。
- 不动 `Assets/WX-WASM-SDK-V2`、`Assets/WX-OpenData`、`Assets/Art/Characters` 内上架角色源 FBX。

## 验收标准（缺一不可）
- `dotnet build Assembly-CSharp.csproj --no-incremental` 通过，**0 error**；既有 warning 不新增、不减少。
- 产出两份清单写进 `Docs/工程工作记录.md`：①资源引用审计结果（废弃/存疑/保留）；②本轮已执行的瘦身项、路径、预期减包幅度；③高风险待确认项（动画降采样/合并 Idle、音频剔除等）及风险说明。
- 归档目录在工程外备份完整，Assets 内不再存在 `_ShelvedThisBuild`。
- 汇报：改了什么、路径、能否回滚、编译状态、估算包体变化。

## 回滚
- 归档资源从 `I:\NewWork2026\SleepBug\_archive\ShelvedThisBuild\` 原样移回 `Assets/Art/_ShelvedThisBuild`；贴图/音频/动画设置改动对照 .meta 与工作记录逐项还原。
