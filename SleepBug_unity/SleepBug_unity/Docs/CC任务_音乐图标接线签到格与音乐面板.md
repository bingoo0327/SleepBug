# CC任务：音乐奖励图标接线（签到 D3 格 + 音乐面板曲目行）

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景与已定口径
背景音乐收藏切换功能（#322）已落地。本次把定稿音乐徽章图标接到两处：签到第 3 天音乐奖励格、音乐面板曲目列表。图标对所有曲目（`default` / `guzheng` / `streambird`）通用同一枚，不按曲目区分。

### 素材（已落盘，不要重新生成或改动）
- `Assets\Resources\UI\Codex\T_CodexBio_Music.png`：512² 透明底白线条徽章（三旋涡卷云纹 + 边框），spriteMode=1、alphaIsTransparency=1、PPU100，可直接作为 UI Image Sprite。
- Resources 加载路径：`UI/Codex/T_CodexBio_Music`；用 `UiSlices.Get("Codex/T_CodexBio_Music")` / `UiSlices.Has("Codex/T_CodexBio_Music")` 取图（`UiSlices.Root = "UI/"`）。
- 同目录 `Masks\T_CodexMask_Music.png` 是黑底 Holo 备用稿，本次**不引用、不删除、不改动**。

## 允许改的文件
### 修改
- `Assets\Scripts\View\SignInCellView.cs`：签到格图标分支。
- `Assets\Scripts\View\MusicPanel.cs`：曲目行左侧加图标位。

## 实现要求

### 1. 签到格（SignInCellView.ApplyIcon）
- 新增常量 `public const string IconMusicRes = "Codex/T_CodexBio_Music";`。
- 在现有 Holo 皮肤分支之后、兜底（Drops / SkinSlot）之前，新增 `SignInRewardType.Music` 分支：
  - 清掉可能残留的 Holo 材质（`icon.material = null`）；`icon.preserveAspect = true`。
  - `UiSlices.Has(IconMusicRes)` 为真则挂 `UiSlices.Get(IconMusicRes)` 并激活图标；否则清空 sprite 并隐藏图标，避免空图占位。
  - 直接 `return`，不再落到水滴/占位分支。
- Music 格属于 `specialReward`（≠Drops），`Bind` 已把图标色置为亮白 `IconClear`，本次不要额外压灰、不要改 glow/plate/文字颜色。
- 不要改 `IsHoloSkinForm`、D7 皮肤 Holo 链路、水滴格逻辑。

### 2. 音乐面板（MusicPanel.MakeRow）
- 每行左侧新增一个图标 Image：
  - 锚定行内垂直居中，左边距约 12px（设计 px），图标约 40×40（设计 px），`preserveAspect = true`，`raycastTarget = false`。
  - Sprite 挂 `IconMusicRes` 同一枚；三行（default / guzheng / streambird）全部复用，不按曲目切换。
- 现有名称 `Name`、来源 `Source` 文案左锚点从 x=16 右移到 x≈64（避让图标，间距一致）；右侧 `Action` 按钮位置不动。
- 图标颜色：已拥有亮白（沿用现有 InkOn / ActionOwned 体系），未拥有灰锁态压暗（沿用现有 `InkDim`）。
- 图标必须在 `if (!owned) return;` 之前创建，未拥有行也要显示灰锁图标。
- 行点击热区、按钮绑定、`OnRowClicked`、切换逻辑保持现状不动。

## 验收标准
- Unity 编译 **0 error**，不新增既有 warning。
- 签到 D3 音乐格显示音乐徽章；音乐面板三行左侧均显示同一枚音乐徽章，未拥有为灰锁、已拥有为亮白。
- 不进 Play 截图、不做 UI 实机验收（验收由用户真机进行）。

## 禁止项
- 不重构 MorphShop、签到 D7 周期逻辑、榜单/补签/广告/切歌/持久化逻辑；不动现有音效素材与包体清单。
- 不新增素材、不改已落盘的 `T_CodexBio_Music.png` 及其 `.meta`；不引用 `Masks\T_CodexMask_Music.png`。
- 不扩展试听播放、商城购买、曲目分级图标等未要求功能；不顺手加未要求的字段/埋点。

## 回滚
两个脚本可由版本控制还原；无新增持久化键。

## 工作记录
完成后在 `Docs\工程工作记录.md` 追加：图标资源路径、改动文件清单、签到格/面板接线口径、编译结果。
