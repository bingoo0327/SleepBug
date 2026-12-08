# CC 任务：P0 四角色反应音 + 感叹号提示音/图标接入

## 一、目标
把 P0 音效与感叹号图标接进引擎：补齐章鱼/螃蟹/炮弹球/皇冠四个角色的点戳反应音，新增感叹号提示音与头顶图标飘标。工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，URP，WebGL/微信小游戏）。

## 二、已确认口径（主 Agent 已与用户确认，不得更改）
1. **上浮 Up 不角色化**：现有全局 `_up` 水流音保持不动，本轮不新增 `sb_up_*`。
2. **蓄力三档音节 / 二段强化属 P1**：本轮**不做** `sb_charge_tone_*`、`sb_charge_boost`，不改 `PlayCharge`。
3. **反应音每角色单条**：不做多变体随机播放，pitch 固定 1.0。
4. **感叹号**：一条独立提示音 `sb_ui_alert` + 一个头顶图标飘标 `T_AlertMark_00`，与角色反应音分开。
5. **待机角色专属低频**：不做，沿用统一 `amb_idle`。
6. **纯 DSP 口径**：新音效由 `_tools/sfx_gen/gen_sfx.py` 正弦+滤波白噪合成，不引入外部采样；不直接把样音目录的 04/05 拷入 Resources 当正式素材。

## 二补、只读扫描澄清口径（与前文冲突时以本节为准）

1. **感叹号五形态都出**：提示音与头顶图标在 `TryPlayReaction()` 成功时对**所有五形态**触发（含 ShuiMu），不只四个新反应音角色；提示音为全局统一体系，不按角色分化。
2. **工具链路径基准**：`gen_sfx.py` 位于仓库根 `I:\NewWork2026\SleepBug\_tools\sfx_gen\gen_sfx.py`（不在 Unity 工程根内）。渲染命令在仓库根 `I:\NewWork2026\SleepBug` 下执行 `py -3 _tools/sfx_gen/gen_sfx.py`；输出 `_tools/sfx_gen/out/`。Unity 资产仍以工程根 `SleepBug_unity\SleepBug_unity` 为基准。
3. **.meta 口径**：新增 wav / png / cs 资源允许由 Unity Editor 生成其 `.meta`；验收「`.meta` 0 改动」仅指**不改既有资源的 `.meta`**，不为新增资源手工拼 guid。图标 `T_AlertMark_00.png.meta` 按 `T_DropIcon_Idle_00.png.meta` 同类设置补齐（Sprite 模式）。
4. **存量 warning 豁免**：`SleepBugAudio.cs` 内 `_sfxSuspectSilent` 赋值未读取属存量 CS0414 类 warning，**不顺手清理**；验收只要求**本次改动新增 0 warning**，存量 warning 不计入。
5. **工作区基线**：仓库已有上一轮未提交改动（ShuiMu 反应音、amb_idle 等）；落地时只归属本轮新增/修改，回执需区分，不提交 git、不回滚既有改动。

## 三、现状链路（已摸底，引用为准）
- 五形态（`Assets/Scripts/Core/MorphShop.cs` `Forms[]`）：

| formId | 中文名 | 目录 | 命名后缀 |
| --- | --- | --- | --- |
| `ShuiMu` | 蓝水母 | `Characters/ShuiMu/ShuiMu` | shuimu（反应音已接，不动） |
| `Zhangyu` | 小章鱼 | `Characters/Zhangyu/Zhangyu` | zhangyu |
| `Pangxie` | 螃蟹 | `Characters/Pangxie/Pangxie` | pangxie |
| `CannonJelly` | 炮弹水母/海胆球 | `Characters/Cannonball/Cannonball` | cannon |
| `CrownJelly` | 皇冠水母 | `Characters/Crown/Crown` | crown |

- 反应触发：`Assets/Scripts/View/JellyViewController.cs` `TryPlayReaction()`（约 535 行）：Idle 态随机播 Idle2/Idle3 单次，调 `SleepBugAudio.I?.PlayReaction(_form.Id)`；**当前无任何飘标/图标实例化**。
- 反应音映射：`Assets/Scripts/Core/SleepBugAudio.cs` `PlayReaction(string formId)`（约 580 行）：`switch` 仅 `case "ShuiMu"` → `SfxReactShuimu`，其余 `default: return` 静默；`PlaySfx(clip, 0.42f, 1f)`。
- 预热：`SleepBugAudio.Init()` 约 136 行 `LoadSfxCached(SleepBugAssets.SfxReactShuimu)`；`WarmTideSfx()` 名单在约 151 行。
- 常量登记：`Assets/Scripts/Core/SleepBugAssets.cs` 音效段约 35–63 行，Resources 路径集中登记，禁止魔法字符串散落。
- 图标已就位：`Assets/Resources/UI/T_AlertMark_00.png`（128×128 透明 PNG，白色实心 + 黑色粗描边，扁平无渐变无投影）。**尚未导入为 Sprite**，需在 Editor 侧确认导入设置。
- 世界空间精灵材质可复用：`SleepBugShaders.IconSprite()`（`M_IconSprite` / `SleepBug/IconSprite`）；参照 `MarineSnow.cs` 贴图加载段（约 281–298 行）。
- 音频工具链：`_tools/sfx_gen/gen_sfx.py`（Python 3.12，numpy 2.4.6 / scipy 1.18.0 / soundfile 就绪）；输出默认 `_tools/sfx_gen/out/`。现有工程 `Resources/Audio/Sfx/` 内 11 条 `sb_*` 是独立拷贝，**不要覆盖**。

## 四、允许改动文件（白名单，仅此清单）
1. `Assets/Scripts/Core/SleepBugAssets.cs` —— 新增音效与图标路径常量。
2. `Assets/Scripts/Core/SleepBugAudio.cs` —— `PlayReaction` 补四角色 case；新增 `PlayUiAlert()`；新 clip 预热缓存。
3. `Assets/Scripts/View/JellyViewController.cs` —— 反应态显示/隐藏感叹号飘标。
4. 新增 `Assets/Scripts/View/ReactionAlertMark.cs` —— （可选）头顶感叹号飘标组件；若直接在 ViewController 内建节点可不新增文件。
5. `_tools/sfx_gen/gen_sfx.py` —— 新增音效合成条目；渲染后把**新增** wav 拷入 `Assets/Resources/Audio/Sfx/`。
6. `Docs/工程工作记录.md` —— 末尾追加本轮记录（日期+主题+涉及文件+要点+验证状态）。

**禁止改动**：`SleepBugSave.cs`、`MorphShop.cs`、`InputHandler.cs`、`WonderDirector.cs`、`NewbieGuide.cs`、`TrashSpawner.cs`、`XiaSwimmerField.cs`、`FishSilhouetteField.cs`、`RainbowXiaColorizer.cs`；所有 `.prefab / .mat / .shader / .anim / .fbx`；现有 `sfx_*` 第三方回退素材不删不改名；其余脚本一律不动。不顺手重构、不改名、不动既有方法签名（新增方法/常量除外）。

## 五、实现要求

### 5.1 音频素材规格（5 条新 wav）

技术规格对齐 `gen_sfx.py` 现有基线：44100 Hz、单声道、PCM16、峰值 -6.0 dBFS、8ms 上升余弦淡入淡出、末尾 80ms 平滑收静（最后 50ms < -80 dBFS）、30Hz 高通阻断去直流、>6kHz 空气能量占比 <0.5%、纯 DSP 无外部采样。

| 资源名（Resources/Audio/Sfx/） | formId | 时长 | 音色构成（DSP 层） | 起音/衰减 | 播放基础音量 |
| --- | --- | --- | --- | --- | --- |
| `sb_react_zhangyu.wav` | Zhangyu | 0.7–0.9s | 中低频 200–600Hz 软糯「啵」（吸盘离贴）+ 湿润滑音尾，可叠一声低柔咕哝 | 软起 / 短衰减 | 0.42 |
| `sb_react_pangxie.wav` | Pangxie | 0.6–0.8s | 甲壳轻碰体音 + 螯钳短促「咔」+ 沙粒薄层摩擦 | 硬快起 / 短衰减 | 0.42 |
| `sb_react_cannon.wav` | CannonJelly | 0.7–0.9s | 低频 90–300Hz 弹拨体音 + 回弹「咚嗡」+ 刺球轻颤薄层 | 快起 / 中衰减 | 0.42 |
| `sb_react_crown.wav` | CrownJelly | 0.8–1.0s | 两到三个上行水铃分音（中高频 800–2000Hz）+ 玻璃泛音尾 | 缓起 / 中长衰减 | 0.42 |
| `sb_ui_alert.wav` | （通用） | 0.12–0.20s | 短脆水晶「叮/啵」，单分音 + 极轻气泡尾；不与角色反应音重叠 | 快起 / 短衰减 | 0.36 |

- 合成优先复用现有 synth 族，映射建议（只读扫描已核对）：

| 新资源 | 复用 synth | 关键调参方向 |
| --- | --- | --- |
| `sb_react_zhangyu` | `synth_water_drop` | 滑音 600→220Hz、glide 90ms、low 180Hz/amp 0.45、dur≈0.8、decay≈280 |
| `sb_react_pangxie` | `synth_hit_soft` | contact 1400–1800Hz、tex 500–2200Hz/amp 0.15、attack 5ms、dur≈0.7、decay≈150 |
| `sb_react_cannon` | `synth_burst_soft` | rumble 90–300Hz、sub 90Hz、mid 600–900Hz、dur≈0.8、decay 350–450（缩短以过尾部静音检查） |
| `sb_react_crown` | `synth_complete_soft`（备选 `synth_skill_bloom`） | 三音 800/1000/1250Hz、dur≈0.9、decay 450–600、peak -6dBFS；3.01× 泛音不超 ~4kHz，避免 >6kHz 超标 |
| `sb_ui_alert` | `synth_score_soft` | tone1 1400–1800Hz、tone2 2800–3200Hz/amp 0.04、dur≈0.16、decay≈100；需气泡尾可叠 `synth_ui_tap` 薄层 |

- 新增条目必须同时进 `SOUND_SPECS` 与 `SYNTHS`（只加前者会 KeyError）；每条 `seed` 唯一。
- 渲染命令在**仓库根** `I:\NewWork2026\SleepBug` 下执行：`py -3 _tools/sfx_gen/gen_sfx.py`；自检报告须全部 `[OK]`（峰值不爆、尾部 50ms 静音、>6kHz 占比 <0.5%）。不达标调 `decay_ms/tail_ms/partial_amps`，不放宽检查阈值。
- **只把上述 5 条新增 wav 拷入** `Assets/Resources/Audio/Sfx/`；`out/` 重渲染产生的现有条目不要覆盖工程内现有 11 条 `sb_*`；不要拷贝 `sb_react_shuimu`（脚本不生成，工程内已有独立拷贝）。
- 螃蟹反应音为 DSP 新合成，**不**直接采用样音 `05_反应_螃蟹.wav`；样音 04 通用回退本轮不入库，`PlayReaction` 无映射时维持静默返回。

### 5.2 常量登记（SleepBugAssets.cs）
在音效段新增：
```
SfxReactZhangyu = "Audio/Sfx/sb_react_zhangyu"
SfxReactPangxie = "Audio/Sfx/sb_react_pangxie"
SfxReactCannon  = "Audio/Sfx/sb_react_cannon"
SfxReactCrown   = "Audio/Sfx/sb_react_crown"
SfxUiAlert      = "Audio/Sfx/sb_ui_alert"
AlertSprite     = "UI/T_AlertMark_00"
```
每条补中文 `<summary>` 注释，风格与现有条目一致。

### 5.3 反应音映射（SleepBugAudio.cs）
- `PlayReaction(string formId)` 的 `switch` 补齐：
  - `Zhangyu` → `SfxReactZhangyu`
  - `Pangxie` → `SfxReactPangxie`
  - `CannonJelly` → `SfxReactCannon`
  - `CrownJelly` → `SfxReactCrown`
  - `ShuiMu` 保持现状；`default` 仍静默返回，不报错。
- 新增 `public void PlayUiAlert()`：先用 `LoadSfxCached(SfxUiAlert)` 判空，缺失回退 `LoadSfxCached(SfxUi)`；两者都空直接 `return`（**不要直接走 `PlaySfx`**，其缺失会 `LogWarning`）。命中后 `OneShot(clip, 0.36f, 1f)`。
- 预热：`Init()` 阶段对四条新反应音 + `SfxUiAlert` 调 `LoadSfxCached`（可并入 `WarmTideSfx` 名单或在 136 行附近追加），避免首次触发才异步解码哑火。

### 5.4 感叹号飘标（JellyViewController.cs / 新增组件）
**实现方式（只读扫描已确认）**：世界空间单节点复用，`SpriteRenderer` + `SleepBugShaders.IconSprite()` 材质，参照 `WaterDropView.cs` 的世界精灵 + billboard 做法。

- **触发**：`TryPlayReaction()` 返回 true 的同一流程，`ShowAlertMark()` 显示头顶图标，并调 `SleepBugAudio.I?.PlayUiAlert()`。五形态都触发。
- **挂载**：懒创建一个子节点挂到 `_instance` 下；精灵 `Resources.Load<Sprite>(SleepBugAssets.AlertSprite)`。
- **朝向（billboard）**：根节点 `rotation = Euler(0, FaceYaw=90, 0)`，直接挂子节点的 SpriteRenderer 会侧对相机；须在 `LateUpdate`（或等效更新点）把飘标世界旋转设为 `Camera.main.transform.rotation`，始终面向相机。
- **缩放补偿**：子节点继承 `VisualScale * ScaleMul`（ShuiMu 0.765 / Zhangyu·Pangxie·Cannon 0.5 / Crown 0.35），Sprite 默认 128px/100PPU≈1.28 世界单位；需按「目标世界尺寸 ÷ 父 lossyScale」补偿 `localScale`，保证各形态图标视觉大小一致，不要直接用默认缩放。
- **头顶高度**：不要写死局部 Y。缓存角色 Renderer 合并 Bounds 的 `max.y`（排除 alert 自身），显示时取 `worldHeadY + margin` 再转局部坐标，避免穿模/贴脸。
- **贴图防御**：该 Shader 走 `_BaseMap`；显式手动 `_BaseMap = sprite.texture`（`_MainTex` 一并设，参照 `TideWellPreview`/`WonderSilhouetteField`），避免 WebGL 退化成白色方块。该 Shader 无顶点色语义，`SpriteRenderer.color` 不生效；本轮飘标静态显示，不做淡出/染色。
- **隐藏与复用**：单节点懒创建，反应态结束（`Update` 内 `SyncPhaseFromAnimator()` 之后，`_phase != Phase.Reaction`）`SetActive(false)` 复用；随 `_instance` 销毁而重建。隐藏务必 `SetActive(false)`，避免激活的 alert Renderer 扩大 `InputHandler.HitsJellyBody` 的点击 Bounds。
- **安全**：材质/贴图/精灵任一加载失败静默跳过，不抛异常；飘标不参与 UI 射线拦截。
- **图标导入设置**：`T_AlertMark_00.png` 以 Sprite 模式导入（textureType=8 Sprite、spriteMode=1 Single、pivot 0.5/0.5、PPU=100、alphaIsTransparency=1、mipmap 关、Wrap Clamp、filter Bilinear、maxSize 256）；meta 缺失按 `T_DropIcon_Idle_00.png.meta` 同类补齐。注：`preserveAspect` 是运行时 `Image` 属性，不是贴图导入字段，128×128 方形无需设置。

### 5.5 边界与一致性
- 不改 `PlayCharge` / `PlayUp` / `StopAnimSfx` 现有逻辑；不上浮角色化、不加蓄力音节。
- 反应音与感叹号提示音分属两条 OneShot 通道，不叠成一条；提示音不盖过反应音。
- WebGL 安全：新 clip 走预热/缓存路径，禁止「换 clip 再 Play()」的哑火写法。
- 不在反应循环里重复播提示音/反应音；一次点戳只触发一次。

## 六、验收标准（缺一项不算完成）
1. 编译 **0 error CS**；本次改动文件 **0 warning CS**（存量旧文件 warning 不计）。
2. 5 条新 wav 落 `Assets/Resources/Audio/Sfx/`，文件名/时长/自检数值（峰值 dBFS、尾部 50ms 峰值、>6kHz 占比）与 §5.1 规格相符；现有 11 条 `sb_*` 未被覆盖。
3. `T_AlertMark_00.png` 以 Sprite 模式可被 `Resources.Load<Sprite>` 加载；白名单外 0 文件改动；**既有** `.prefab/.mat/.shader/.anim/.meta/.fbx` 0 改动（新增 wav/png/cs 资源随附生成其 `.meta` 属允许范围）。
4. 代码回读：四角色 case 已补、`PlayUiAlert` 已接、预热已登记；`PlayReaction` 无映射仍静默返回不报错。
5. 不进 Play、不截图；UI/画面与听感由用户在游戏内验收。
6. `Docs/工程工作记录.md` 末尾追加：日期、主题、涉及文件、要点、编译与复核状态。

## 七、回执要求
完成后回报：改动文件清单（含新增）、关键方法/字段位置、编译结果（error/warning 计数与原文）、5 条 wav 清单及自检数值、图标 Sprite 导入设置结论、以及任何与本任务书不一致的取舍说明。
