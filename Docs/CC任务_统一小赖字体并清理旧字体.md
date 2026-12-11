# CC 任务：统一为小赖简体一款字体，并清理旧字体减包体

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
上一步已把代码收口（`DepthHUD.UiFont/UiFontBold`）切到小赖简体，但一批 Prefab 烘焙的 `Text` 组件仍直接挂着旧字体（思源宋体 / NotoSans）的 GUID；这些文本运行时未被 `ApplyUiFont` 覆盖，导致包里**新旧两种字体混用、风格不统一**。本次要求：
1. 所有 UI 文本统一挂小赖简体一款；
2. 从工程移除旧字体文件，减包体（旧字体合计约 4.1MB）；
3. 保留授权协议留底，不删 OFL 文本。

## 字体 GUID（已核对 meta）
- 小赖（目标，保留）：`b6d1c886f5bcf1c4d9704d1136af935e`（`Assets/Resources/Font/XiaolaiSC-Regular.ttf`）
- 旧字体（待移除）：
  - 思源宋体 Heavy：`cfd27b83bbf510f49938cb8fefeed417`（`SourceHanSerifSC-Heavy.ttf`）
  - NotoSansSC Regular：`b0ca8867c3b34b7da0b6c087b1536533`（`NotoSansSC-Regular.otf`）
  - NotoSansSC Medium：`3305a7b3a64a430ab90cec96bad334a6`（`NotoSansSC-Medium.otf`）

## 引用旧字体的 Prefab（13 个，已定位）
`Assets/Resources/UI/Prefabs/` 下：
1. MorphShopContent.prefab
2. ModalTitleBar.prefab
3. DepthHUD.prefab
4. BootstrapCover.prefab
5. UiModalShell.prefab
6. TideWellContent.prefab
7. TidePickHud.prefab
8. TideSkillListRow.prefab
9. SurfaceWonder.prefab
10. SettingsContent.prefab
11. MorphShopListRow.prefab
12. TideSettleHud.prefab
13. TidePlayHud.prefab

Prefab 内字体引用格式：`m_Font: {fileID: 12800000, guid: <旧GUID>, type: 3}`。

## 改动要求
### 一、Prefab 字体统一替换
1. 上述 13 个 Prefab 内，`m_Font` 的三个旧 GUID 全部替换为小赖 GUID `b6d1c886f5bcf1c4d9704d1136af935e`；`fileID: 12800000`、`type: 3` 保持不变，只换 GUID。
2. 复核 `Assets/**/*.unity`（场景）、`**/*.asset`、其他 Prefab/资源里是否还残留旧三个 GUID；有则一并替换。
3. 替换后确认没有任何资源再引用被删的旧字体 GUID（避免丢字体引用变成缺失引用）。

### 二、移除旧字体文件
从 `Assets/Resources/Font/` 删除（文件 + 对应 `.meta`）：
- `SourceHanSerifSC-Heavy.ttf` + `.meta`
- `NotoSansSC-Regular.otf` + `.meta`
- `NotoSansSC-Medium.otf` + `.meta`
- 协议存档 `OFL-SourceHanSerifSC.txt`(+`.meta`)、`OFL-NotoSansSC.txt`(+`.meta`) **不要删除文本内容**：移动到 `Docs/字体授权存档/` 留底（保留原协议正文与文件名），使其不再随包打进 Resources。
- 保留：`XiaolaiSC-Regular.ttf`(+`.meta`)、`OFL-XiaolaiSC.txt`(+`.meta`)。

### 三、代码注释口径更新
- `DepthHUD.cs` 第 267、795 行；`TideCurtainPanel.cs` 第 226 行：注释里「NotoSansSC / 思源宋体」的旧表述更新为「小赖简体」；逻辑代码与兜底链路（`FallbackFont` → `LegacyRuntime.ttf`）保持不变。
- 代码中已无 `Resources.Load` 旧字体文件名；若复核发现仍有残留加载点，一并改为小赖路径。

### 四、子集字符复验
1. 重新扫描全部 `*.cs` / `*.prefab` / `*.unity` / `*.json` 文本，确认小赖子集无缺字。
2. 若发现子集未收录的字，重跑 `python Tools/subset_xiaolai_font.py` 重新生成 `Assets/Resources/Font/XiaolaiSC-Regular.ttf`（字符集动态扫描，不硬编码全量汉字）。

## 不许做
- 不动任何字号、颜色、布局、锚点、间距、层级；不改动其他 UI 元素。
- 不改广告、存档、玩法、音效等无关逻辑；不顺手重构无关代码。
- 不删除 OFL 协议正文（只移目录留底）。
- 不进 Play 截图、不做运行时 UI 验收（实机由用户自己看）；不提交 git。

## 验收标准
- 编译 **0 error CS、0 新增 warning CS**。存量豁免：`TideWellPreview.cs` CS0162、CS0414×3、CS0649×7；`WxEditor` CS0414×1。
- `Assets/Resources/Font/` 下仅剩小赖 ttf(+meta) 与 `OFL-XiaolaiSC.txt`(+meta)；旧三款字体及其 meta 不在 `Assets/Resources/` 内。
- 全 Assets 扫描不到三个旧字体 GUID 的残留引用。
- 工程工作记录 `SleepBug_unity/SleepBug_unity/Docs/工程工作记录.md` 追加一条：日期 2026-12-10、主题「统一小赖字体并清理思源/NotoSans 旧字体」、涉及文件、要点（13 Prefab 换 GUID、移除旧字体约 4.1MB、子集复验）、验证状态（编译通过 / 待实机验收）。
