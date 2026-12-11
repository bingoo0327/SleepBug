# CC 任务：接入小赖简体字体（全局 UI 主字体替换）

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
游戏现有全局 UI 主字体为思源宋体 SC Heavy（legacy `UnityEngine.UI.Text`，非 TMP）。本次将全局 UI 主字体替换为**小赖简体（Xiaolai，比例版，v3.126，SIL OFL 1.1）**，圆润呆萌手写风，贴合深海治愈休闲气质。小赖全字符集母版 22.2MB，**禁止整包进 Resources**；必须先按游戏实际用字子集化裁剪到小体积，再接入。

## 现状定位（只读梳理结论）
- 全局字体收口在 `Assets/Scripts/View/DepthHUD.cs` 两个静态属性：
  - `UiFont`（第 56 行）：`Resources.Load<Font>("Font/SourceHanSerifSC-Heavy")`
  - `UiFontBold`（第 69 行）：`Resources.Load<Font>("Font/SourceHanSerifSC-Heavy")`
  - `ApplyUiFont(Text)` 与 `NewText(...)` 是新建/改挂字体的统一收口；单字重，Bold 不叠 Unity 伪粗（`fontStyle` 归 Normal），该口径保持不变。
- 其余 View（BootstrapCover / BootstrapLoading / MorphShopPanel / SettingsPanel / SurfaceWonderView / TideCurtainPanel / TidePickHudView / TidePegPlay / TidePlayHudView / TideSettleHudView / TideSkillPanel / TideWellPreview / UiModalShell / SleepBugDebugHud 等）全部引用 `DepthHUD.UiFont / UiFontBold`，**不要逐个改**。
- 唯一额外直接 Load 思源的位置：`Assets/Scripts/View/TideSkillPanel.cs` 第 71 行 `_serifFont = Resources.Load<Font>("Font/SourceHanSerifSC-Heavy")`，第 72 行回退 `DepthHUD.UiFont`。
- 兜底链路：`DepthHUD.FallbackFont()` → `LegacyRuntime.ttf`（Unity 官方允许随包分发），**保持不动**。
- 字体目录：`Assets/Resources/Font/`（现有 `SourceHanSerifSC-Heavy.ttf`、`NotoSansSC-Regular.otf`、`NotoSansSC-Medium.otf` 及对应 OFL 存档，**全部保留，不删除、不替换**）。

## 已就位的资产（主 Agent 备妥，勿重复下载）
- 母版全量：`Tools/FontSource/XiaolaiSC-Regular-full.ttf`（22,220,806 字节，v3.126 比例版）
- 授权存档：`Assets/Resources/Font/OFL-XiaolaiSC.txt`（OFL 1.1）；母版旁 `Tools/FontSource/OFL-XiaolaiSC.txt` 留底
- 母版必须留在 `Tools/FontSource/`，**禁止拷进 `Assets/Resources/`**（Resources 下资源会被整包打进微信包）。

## 允许修改 / 新增的文件
1. `Assets/Scripts/View/DepthHUD.cs`（仅两处 Load 路径 + 相关注释口径）
2. `Assets/Scripts/View/TideSkillPanel.cs`（第 71 行独立 Load，最小改动）
3. 新增 `Tools/subset_xiaolai_font.py`（字符收集 + pyftsubset 子集脚本）
4. 脚本产物：`Assets/Resources/Font/XiaolaiSC-Regular.ttf`（子集 ttf）

## 改动要求
### 一、字体子集化（先做，产物进 Resources）
1. 本机 Python 3.13，先 `pip install fonttools`（未装 fontTools）。
2. 收集游戏实际用字，覆盖范围：
   - `Assets/Scripts/**/*.cs` 字符串字面量中的全部字符（中文 + 字母数字 + 标点）；
   - `Assets/Resources/**/*.json`、`**/*.prefab`、`**/*.unity` 内 `Text.text` / 标签文本（YAML 解析或正则提取，图鉴名、奇观名、角色名、按钮文案都要覆盖）；
   - 兜底字符集：ASCII 可打印字符（0x20–0x7E）+ 常用中文标点（，。！？：；、“”‘’（）《》〈〉…·—％%、/-_）。
3. 用 `pyftsubset` 从母版 `Tools/FontSource/XiaolaiSC-Regular-full.ttf` 裁出子集，输出 `Assets/Resources/Font/XiaolaiSC-Regular.ttf`；保留必要 layout feature 与字形名，确保简体常用字、数字、字母、标点不缺字。
4. 体积目标：子集 ttf 尽量控制在 **1MB 以内（几百 KB 量级）**；若明显偏大，复核是否混入了未使用的大字符集。
5. 脚本可重复执行：字符集由扫描动态生成，不把全量汉字硬编码进脚本。

### 二、代码接入
1. `DepthHUD.cs`：
   - `UiFont`、`UiFontBold` 的 Load 路径由 `Font/SourceHanSerifSC-Heavy` 改为 `Font/XiaolaiSC-Regular`。
   - 同步更新注释中「思源宋体 SC Heavy」的表述为「小赖简体」；单字重、不叠伪粗、`FallbackFont` 兜底逻辑保持不变。
2. `TideSkillPanel.cs` 第 71 行：独立 Load 路径同样改为 `Font/XiaolaiSC-Regular`（最小改动；若直接复用 `DepthHUD.UiFont` 更简洁也可，但回退链路不能断）。
3. 其余 View 不逐个改，继续走 `DepthHUD.UiFont/UiFontBold`。

## 不许做
- 不动任何字号、颜色、布局、锚点、间距、层级；不改动其他 UI 元素。
- 不删除、不覆盖现有思源宋体 / NotoSans 字体文件及其 OFL 存档。
- 不把 22.2MB 母版 full.ttf 拷进 `Assets/Resources/`。
- 不顺手重构无关代码、不改广告/存档/玩法逻辑。
- 不进 Play 截图、不做运行时 UI 验收（实机由用户自己看）；不提交 git。

## 验收标准
- 编译 **0 error CS、0 新增 warning CS**。存量豁免：`TideWellPreview.cs` CS0162、CS0414×3、CS0649×7；`WxEditor` CS0414×1。
- `Assets/Resources/Font/XiaolaiSC-Regular.ttf` 落盘且体积合理；`Assets/Resources/` 下不存在 22.2MB 母版。
- 工程工作记录 `SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md` 追加一条：日期 2026-12-10、主题「接入小赖简体字体（全局 UI 主字体）」、涉及文件、要点（子集裁剪 + DepthHUD/TideSkillPanel 换字体路径，兜底保留）、验证状态（编译通过 / 待实机验收）。
