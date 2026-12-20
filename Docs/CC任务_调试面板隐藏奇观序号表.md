# CC 任务：调试面板去掉「奇观序号表」与「新增 9 条快捷按钮」

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，WebGL）

## 背景
游戏内调试 HUD 脚本 `Assets/Scripts/View/SleepBugDebugHud.cs`（由 `#if SLEEPBUG_DEV` 挂载）。
面板里「新增 9 条快捷触发按钮」和「79 条奇观序号表长文本块」现在占空间、调试时用不上，需要从面板构建中去掉；其余调试按钮与功能全部保留。

## 允许修改的文件（仅此一个）
`Assets/Scripts/View/SleepBugDebugHud.cs`

## 具体改动

### 1. 删除「新增 9 条快捷触发」整块
- 删除标题标签 `WonderNewTitle`（文案「新增 9 条（实际编号见按钮）」）。
- 删除 `newWonderTitles` 数组及其 for 循环生成的 9 个快捷按钮（化石珊瑚林 / 盐晶峰 / 青铜神树 / 背向的石像 / 碟形残骸 / 蛇颈龙骨 / 偕老同穴 / 甲烷冰丘 / 齿轮残件）。
- 删除对应的 `y -= 102f` 游标位移。

### 2. 删除「奇观序号表」文本块
- 删除 `catalogH = WonderCount * 18f + 8f` 计算。
- 删除 `BuildWonderCatalogBlock(...)` 调用（79 行序号长文本）。
- 删除对应的 `y -= catalogH + 12f` 游标位移。

### 3. 关联清理（避免空引用 / 未使用告警）
- 字段 `_wonderCatalogLabel` 删除（不再赋值、不再使用）。
- `RefreshWonderPickLabel()` 末尾对 `HighlightCatalogLine(one)` 的调用移除。
- 私有方法 `BuildWonderCatalogBlock`、`HighlightCatalogLine` 删除（已无调用方）。
- **保留** `BuildWonderCatalogText`：它仍被「打印序号表到日志」按钮的 `DebugLogWonderCatalog` 使用，不要删。
- 其余按钮（编号输入框、− / +、解锁+剪影、解锁全部奇观、刷出当前编号、打印序号表到日志、已上浮滑块、音乐、跳深度带、垃圾、水滴、潮涌井、存档/引导、表情池预览等）原样保留，不改文案与逻辑。

### 4. 布局
- 后续按钮的 `y` 游标随被删两块自然上移，不要手算硬编码坐标；面板高度仍由现有 contentH / ScrollRect 自适应，无需改尺寸逻辑。

## 不许做
- 不改 `#if SLEEPBUG_DEV` 包裹结构、不改 `DeepSeaBootstrap.cs` 及任何其他脚本。
- 不改 `.meta`、场景、ProjectSettings、Packages；不提交 git、不保存场景、不进 Play、不截图、不打包。
- 不顺手重构、不重排无关控件、不改配色字号。

## 验收标准
- 编译 0 error CS、0 新增 warning CS（存量豁免：TideWellPreview.cs CS0162、CS0414×3 等既有告警）。
- 调试面板内不再出现 9 条新增按钮与 79 行序号表；其余调试按钮齐全、点击逻辑不变。
- `BuildWonderCatalogText` 仍可被「打印序号表到日志」正常调用，无空引用。

## 工作记录
完成后在 `Docs/工程工作记录.md` 追加一条：日期 2026-12-19，主题「调试面板去掉奇观序号表与新增9条按钮」，列出涉及文件、改动要点、编译通过待实机验收。只追加该文件，勿碰同目录其它工作记录。
