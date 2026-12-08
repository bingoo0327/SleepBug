# SleepBug 资源规范：Art 出稿 → Resources 上线

> 2026-12-02 定稿 ｜ 与 `.cursor/rules/naming-assets.mdc`、`Docs/水母三态动画规范.md` 配套使用
> 一句话：**Art 是出稿区（你放新东西），Resources 是运行时区（我同步产出）**。Art 原件我不改，只读。

---

## 1. 目录总表：放什么、产出什么

| 资产类型 | Art（你放这里） | Resources（我产出） |
|---|---|---|
| 水母 3D 三态 | `Art/Characters/<Name>/<Name>_{Idle,Charge,Up}.fbx`、`<Name>_Base_color.png`、`<Name>Avatar.asset` | `Resources/Characters/<Name>/<Name>_{Idle,Charge,Up}.anim`、`<Name>.controller`、`<Name>.prefab`、`M_<Name>Gel.mat` |
| 奇观 2D 剪影 | `Art/Wonders2D/Shape/wonder_<区>_<名>_shape.png`、`Art/Wonders2D/Materials/B/M_wonder_<区>_<名>_B.mat` | `Resources/Wonders/Prefab/wonder_<区>_<名>.prefab`、`Resources/UI/Wonders/wonder_<区>_<名>.png` |
| UI 贴图 | 源图可放 `Art/UI...` | `Resources/UI/`（`T_` 大图 / `S_` 控件） |
| 音频 | 无源（直接放运行时） | `Resources/Audio/Sfx`、`Resources/Audio/Amb` |
| 场景道具 / 模型 | `Art/Models/TideWell/*.obj`、`Art/Environment/Trash/*.fbx` | `Resources/TideWell/`、`Resources/Environment/` |
| 字体 | 无源 | `Resources/Font/` |

**只有 Resources 里的东西才进包**（`Resources.Load` 只认这一层）。Art 里的资产能被引用，但那是例外，见 §6。

---

## 2. 各类资产规格

### 2.1 水母角色（3D 三态）

| 项 | 规格 |
|---|---|
| FBX 帧率 | 30fps |
| Idle | 帧 0–90（3.0s），循环 |
| Charge | 帧 0–30（1.0s），不循环 |
| Up | 帧 0–60（2.0s），不循环 |
| 贴图 | `<Name>_Base_color.png`，模型贴图，max 512 |
| 烘焙 `.anim` | `stopTime` **必须 ≈ 末关键帧**（误差 <0.05s）；`Idle.loopTime=1`，`Charge/Up=0` |
| Controller | 三态：`Idle→Charge 0.28`、`Charge→Up 0.18`、`Up→Idle 0.40`；参数 `Go`(Trigger)、`Holding`(Bool) |
| Prefab | 根节点缩放 = `VisualScale × form.ScaleMul`，`m_ApplyRootMotion = 0`（位移由 `JellyViewController` 算，动画不驱动位置） |
| 材质 | 半透明用 `M_<Name>Gel.mat`；不透明角色用 `M_<Name>Lit.mat` |

**接入步骤**：`SleepBug → Scaffold New Morph Character…` → 放三态 FBX + Base_color → `SleepBug → Setup <Name>…` → 把 Console 打的 Form 贴进 `MorphShop.Forms` → `Validate Morph Controllers` 全绿。

### 2.2 奇观 2D 剪影（当前 30 个）

| 项 | 规格 |
|---|---|
| 命名 | `wonder_<区代码>_<英文名>`；区代码：`sf` 浅海 / `sl` 珊瑚 / `tw` 暮光 / `mn` 午夜 / `dn` 深渊 / `ab` 深渊底 / `ut` 超深渊 |
| Shape png | **512×512**，RGBA 透明底，纯黑白二值（无灰阶、无渐变、无网点），`textureType=Default`、`sRGB=0`、mipmap 开、平台 max 512 |
| 材质 | `M_wonder_<id>_B.mat`，着色器 `WonderFade`（`_BaseColor`/`_Opacity`/`_AlphaCut`），Transparent、`CustomRenderQueue=2450` |
| Prefab | 根 `Position (0,0,0)`、`Rotation 0`、`Scale (1,1,1)`；子节点 `layer_body` `(0,0,0)`、`Scale (5,5,1)`；1 个 MeshRenderer，网格为内置 Quad（fileID 10210） |
| UI 图 | `Resources/UI/Wonders/wonder_<id>.png`，**512×512**，Sprite(Single)、`alphaIsTransparency=1`、`sRGB=1`、无 mipmap、max 512 |
| 运行时行为 | X/Z 相对角色恒 0，仅 Y 轴按包围盒底边对齐（`yBelow 2.2–3.6`）；渐入 1.4s 逐 renderer `_Opacity`；`DespawnBelowY = 14` |

**上线三件套**：Shape + B 材质 + Prefab。少一件奇观就是白板；UI 图缺了图鉴/百科是空图（当前缺 9 个，见 §6）。

### 2.3 UI 贴图

| 项 | 规格 |
|---|---|
| 前缀 | `T_`（大图/插图，如 Codex 200×200）、`S_`（界面控件）、`M_`（材质） |
| Import | Texture Type = Sprite (Single)、`alphaIsTransparency=1`、`sRGB=1`、无 mipmap、平台 max 512 |
| 命名 | 全英文，禁止 `01`、拼音、中文（`Qipao01`、`An01` 这种不许进 Resources） |

### 2.4 音频

| 项 | 规格 |
|---|---|
| 前缀 | `sfx_` 短音效 / `amb_` 环境音与 BGM / `sb_` 柔和交互音 |
| 格式 | 短音效 `wav`（≤1s）；BGM/长音 `mp3`/`ogg` |
| Import | `loadType=DecompressOnLoad`、preload 开、保持原采样率 |

### 2.5 模型 / 道具

- `Art/Models/TideWell/Peg_<Type>_<yup|zaxis>.obj`：同一网格两套朝向，**都要给**；`Type ∈ Common/Drop/Explosion/Split/IconPlate`。
- `Art/Environment/Trash/*.fbx`：低模道具，尺寸以场景内实际高度为准，不做缩放补偿。

---

## 3. 我每次同步的固定流程（6 步）

1. **扫差异**：对比 Art 与 Resources 的文件清单 + mtime，列出「新增 / 改动 / 同名不同内容」，先给你一张差异表。
2. **命名与规格校验**：前缀、扩展名、尺寸、色彩空间、透明、FBX 帧数、`.anim` 的 `stopTime/lastKey`、有无中文/`01`。
3. **生成 Resources 侧**：贴图按 §2 的 Import 参数落地；动画按 FBX 重新烘焙并保持时长；Prefab 缺失才新建，已存在只替换引用、**不动层级与尺寸**；材质保持 shader 与参数。
4. **引用校验**：全工程 guid 扫描，确认 0 悬空引用；被新版取代的 Art 副本移入 `Art/_ShelvedThisBuild/_sync_<日期>/`。
5. **编译与日志**：`Assembly-CSharp.dll` 更新、`Editor.log` 无 error；除非动到手感/UI，不进 Play、不截图（验收你自己在游戏里做）。
6. **交付**：同步报告（改了哪些、校验结果、遗留缺口）+ 追加 `Docs/工程工作记录.md` 一条。

**我同步时不做的事**：不改 Art 源文件名、不删 Art 源、不覆盖你正在改的稿、不自动删 Resources 里没被引用的资产（只报告）、不动 Prefab 层级。

---

## 4. 你放稿时的建议姿势

- 一批一次放完，**先定名再放**；放完跟我说一句「同步 <目录>」即可。
- 角色进 `Art/Characters/<Name>/`，三态 FBX 齐全再叫我，缺一态我只能先接一半。
- 奇观进 `Art/Wonders2D/Shape` + `Materials/B`，两个都齐才上线。
- UI 源图随便放，但**成品名要先定**（`S_/T_` 前缀）。
- 别手动删 `.meta`；重命名请在 Unity 里改，否则引用会断。

---

## 5. 当前基线（2026-12-02）

| 指标 | 数值 |
|---|---|
| Resources | 262 个文件 / 85.5MB（其中 17 个烘焙 `.anim` 占 73.8MB） |
| Art | 487 个文件（含归档区） |
| 已归档 | `Art/_ShelvedThisBuild/_sync_2026-12-02/` 165 个文件 |
| 奇观 | 30 Prefab / 30 Shape / **21 UI 图**（缺 9） |
| 水母形态 | ShuiMu、Zhangyu、Pangxie、Cannonball、Crown 共 5 套 |

---

## 6. 需要你拍板的两件事

**① 奇观材质与剪影现在在 Art 下，却被运行时 Prefab 直接引用**（30/30 Prefab → `Art/Wonders2D/Materials/B` → `Art/Wonders2D/Shape`）。这违反 naming-assets.mdc 的「Art 不进包」，但实际会跟着进包。两个选项：

- A. 保持现状，在规范里登记为**唯一例外**（改动 0，风险是以后有人清理 Art 会连坐）；
- B. 迁到 `Resources/Wonders/Materials/B` + `Resources/UI/Wonders/Shape`，一次性改 30 个 Prefab 的引用（合规，但要重导 30 组资产，约 1 次同步的量）。

**② 30 个奇观缺 9 张 UI 图**：`ab_gears`、`ab_glasssponge`、`ab_hydrate`、`mn_disc`、`mn_moai`、`mn_plesiosaur`、`ut_brinepool`、`ut_bronzetree`、`ut_coral_fossil`。其中 moai / plesiosaur / bronzetree / brinepool / coralfossil 的 Shape 本身还是白色占位——要不要我把这 9 张列成下一批出图清单（先补 Shape，再出 512 UI 图）？
