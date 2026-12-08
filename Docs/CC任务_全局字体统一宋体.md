# CC 任务 · 全局 UI 字体统一转思源宋体（保留现有粗体/常规判断）

- 日期：2026-12-07
- 工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 一、背景与已核实现状（不要重复调研）

### 1. 字体资源（`Assets/Resources/Font/`）

| 文件 | guid（以 .meta 为准） | 用途 |
|---|---|---|
| `SourceHanSerifSC-Heavy.ttf` | 先读其 `.meta` 取 guid | **目标宋体**，全局唯一中文字体 |
| `NotoSansSC-Medium.otf` | `3305a7b3a64a430ab90cec96bad334a6` | 待替换（无衬线） |
| `NotoSansSC-Regular.otf` | `b0ca8867c3b34b7da0b6c087b1536533` | 待替换（无衬线） |
| 内置 `LegacyRuntime.ttf` | — | 仅调试面板 `SleepBugDebugHud.DebugFont()` 使用，**本轮保留不动** |

### 2. 现有字体入口（`Assets/Scripts/View/DepthHUD.cs`）

- `DepthHUD.UiFont` / `DepthHUD.UiFontBold`：均加载 `Font/SourceHanSerifSC-Heavy`，加载失败兜底 `FallbackFont()`。
- `NewText(...)`：代码运行时建文本，已走宋体；Bold/Regular 共用 Heavy 单字重，**不叠加 Unity 伪粗**（Bold 映射 UiFontBold，其余 UiFont）。
- `ApplyUiFont(Text t)`：用于把 prefab 烘焙成 Noto 的已存在文本改宋体；**当前缺陷**：末尾 `t.fontStyle = FontStyle.Normal` 一刀切，把原本 Bold 的标签压成了常规。

### 3. 现状缺口

- 各 UI prefab 里大量 Text 烘焙的是 Noto Medium/Regular；运行时只有少数被 `ApplyUiFont` 覆盖（DepthHUD 底栏、TideCurtainPanel 体力），其余仍是 Noto。
- 脚本侧 `MakeLabel/MakeText` 工厂多数已接 `DepthHUD.UiFont/UiFontBold`；个别兜底 `LegacyRuntime.ttf` 或未显式设字体（调试面板除外）。

## 二、目标

游戏内**所有正式 UI 文本**统一为思源宋体（SourceHanSerifSC-Heavy）；**粗体/细体按现状保留**：现状是 Bold 的文本仍按粗体宋体处理，现状是 Normal 的用常规宋体；不新增、不叠加伪粗。

## 三、允许修改的文件

- `Assets/Scripts/View/` 下相关面板脚本（DepthHUD、BootstrapCover、BootstrapLoading、MorphShopPanel、SettingsPanel、SurfaceWonderView、TideCurtainPanel、TidePlayHudView、TideSettleHudView、TideSkillPanel、UiModalShell、TidePegPlay、TidePickHudView、TideWellPreview 等，按实际缺口改）。
- `Assets/Resources/UI/Prefabs/` 下引用了 Noto guid 的 prefab。
- `Docs/工程工作记录.md`（工程内 `SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md`，追加本轮条目）。
- **不要改** `SleepBugDebugHud.cs` 的调试字体；不要删除 Noto 字体文件本身（仅解除引用）。

## 四、具体要求

### 1. 修 `ApplyUiFont`：保留现有字重判断，不再一刀切 Normal

- 读取文本原有 `fontStyle`：原本 `Bold` → 字体用 `UiFontBold`；其余 → 字体用 `UiFont`。
- 不强制把 `fontStyle` 改成 `Normal`；沿用 `NewText` 现有口径：Bold 映射 Heavy 后 `fontStyle = Normal`（不叠伪粗），Regular 保留原 `style`。
- 保持 `ApplyUiFont(Text)` 现有签名与调用点兼容；如需保留原样式可在内部判空、判样式，不要破坏既有调用。

### 2. prefab 烘焙的 Noto 文本统一替换为宋体

- 两种落地方式任选稳妥的一种，CC 自行判断：
  - **方式 A（推荐，彻底）**：直接把 prefab 里所有 Text 的 `m_Font` guid 从两个 Noto guid 改为宋体 `.meta` guid；保留各文本原有 `m_FontStyle`、字号、颜色、对齐。
  - **方式 B（运行时兜底）**：在各面板 Build/Apply 阶段遍历根节点下所有 `Text`，调统一字体工具按第 1 条口径替换；并补齐目前漏调 `ApplyUiFont` 的面板。
- 覆盖范围：`BootstrapCover / DepthHUD / ModalTitleBar / MorphShopContent / MorphShopListRow / SettingsContent / SurfaceWonder / TidePlayHud / TideSettleHud / TideSkillListRow / TidePickHud / TideWellContent / UiModalShell` 及其它引用了 Noto guid 的 prefab。
- 注意：prefab 里 `m_FontStyle` 为 Bold 的文本，替换字体后不要被改成 Normal。

### 3. 脚本侧兜底字体接入宋体

- 除调试面板外，脚本里直接 `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`、未显式设字体、或仍引用 Noto 的文本，统一接入 `DepthHUD.UiFont / UiFontBold` 入口；按现有 Bold/Regular 判断选 UiFontBold 或 UiFont。
- 各 `MakeLabel/MakeText` 工厂若已接宋体，不要重复改动；只补缺口。

### 4. 字重口径（重要）

- 工程目前只有 Heavy 一款宋体，没有独立 Regular 字重文件。所谓「粗体宋体 / 普通宋体」在本工程都映射到同一款 Heavy：Bold 文本走 UiFontBold、Regular 走 UiFont，**不使用 Unity 伪粗（bold simulation）**。
- 不要为了「细体」去引入新的外部字体文件；如后续需要真正细体宋体，另行提资源需求。

## 五、明确不改

- 不改任何文本的字号、颜色、对齐、文案、行距、布局坐标与尺寸。
- 不改玩法、相机、音效、存档、广告、角色/奇观资源。
- 不重构无关逻辑，不顺手扩展任务范围。
- 不删除 `NotoSansSC-*.otf` 字体文件。

## 六、验收标准（CC 自验后回报）

1. 编译 0 条 `error CS`；0 条新增 `warning CS`。存量豁免：`TideWellPreview.cs` CS0162、CS0414×3。
2. 静态/回读核对：
   - 正式 UI prefab 中不再残留两个 Noto guid 的 Text 引用（调试面板除外）。
   - 原本 Bold 的标签字体映射 UiFontBold、未被压成 Normal；Regular 文本映射 UiFont。
   - `ApplyUiFont` 不再强制 `fontStyle = Normal`。
3. 产物：`Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳新于被改源码；记录 error/warning 计数。
4. 在工程内 `Docs/工程工作记录.md` 尾部追加条目（UTF-8 BOM 保持；认准本文件，**勿碰** `深海弹珠工作记录.md`）：
   - `### 2026-12-07（CC 执行）`
   - `#### 全局 UI 字体统一思源宋体，保留现有粗体/常规判断`
   - `- 涉及文件：`（列出实际改动的脚本/prefab）
   - `- 要点：`（写清替换的两个 Noto guid、目标宋体、ApplyUiFont 保留字重、Bold/Regular 映射口径、调试面板除外）
   - `- 验证状态：`（0 error、0 新增 warning、dll 时间戳 vs 源码、未进 Play、未截图、未保存场景、未提交 git）
5. **不要**进 Play、不要截图交付、不要保存场景、不要 git commit/push。

## 七、回报格式

- 结果摘要（2–4 行）；改了什么、路径、能否回滚。
- 编译结果：error/warning 条数、dll 时间戳、被改源码时间戳。
- 若编译报错，贴原始报错原文，不要自行换模型或跳过验收。
