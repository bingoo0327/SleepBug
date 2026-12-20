# CC任务：背景音乐收藏与切换（音乐面板 + 签到 D3 送音乐）

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景与已定口径
玩家可在「音乐」面板查看已拥有背景音乐、点选切换当前 BGM。签到第 3 天改为赠送一首音乐（取消原水滴×175），第二首音乐走第二周签到。参照现有 MorphShop（形态拥有态/装备态）与 SignInPanel/RankPanel（UiModalHost 面板）的既有范式实现，风格、间距、配色与现有面板保持一致。

### 曲目登记表（3 条）
| Id | 显示名 | Resources 路径 | 初始拥有 | 来源 |
|---|---|---|---|---|
| `default` | 深海摇篮曲 | `Audio/Amb/amb_bgm`（回退链 whispers→water，沿用现有 LoadMainBgm） | 是 | 自带 |
| `guzheng` | 古筝流水 | `Audio/Amb/bgm_g_guzheng` | 否 | 首周签到 D3 |
| `streambird` | 流水鸟鸣 | `Audio/Amb/bgm_h_streambird` | 否 | 第二周签到 D3 |

### 资产（先落资源，再写代码引用）
- 复制 `Assets\Resources\Audio\Amb\bgm_draft\bgm_G_古筝流水_128k.mp3` → `Assets\Resources\Audio\Amb\bgm_g_guzheng.mp3`（连同生成 .meta）。
- 复制 `Assets\Resources\Audio\Amb\bgm_draft\bgm_H_流水鸟鸣_128k.mp3` → `Assets\Resources\Audio\Amb\bgm_h_streambird.mp3`（连同生成 .meta）。
- draft 原件保持不动；不引入 wav 母带进 Resources。
- 新音频导入设置与 Amb 目录现有 mp3 一致（立体声/压缩/默认），无需 mipmap。

## 允许改/新增的文件
### 新增
- `Assets\Scripts\Core\MusicService.cs`
- `Assets\Scripts\View\MusicPanel.cs`

### 修改
- `Assets\Scripts\Core\SleepBugAssets.cs`：新增两首曲目的 Resources 路径常量（`AmbBgmGuzheng` / `AmbBgmStreambird`）。
- `Assets\Scripts\Core\SleepBugAudio.cs`：按当前选用曲目加载/切换主 BGM。
- `Assets\Scripts\Core\SignInRewardConfig.cs`：新增音乐奖励类型与 D3 按周期解析。
- `Assets\Scripts\Core\SignInService.cs`：音乐奖励落账分支。
- `Assets\Scripts\Core\SleepBugSave.cs`（或现有清档/重置流程）：重置进度时一并清音乐拥有态/选用态（参照 MorphShop 重置）。
- `Assets\Scripts\View\DepthHUD.cs`：左上竖排入口加第三个「音乐」按钮。
- `Assets\Scripts\View\SignInPanel.cs`：仅在音乐类型反馈/格子文案需要补分支时改动，不重构既有签到 UI。

## 实现要求

### 1. MusicService（静态，仿 MorphShop 范式）
- 曲目表：上表 Id / 显示名 / 路径 / 来源文案 / 是否默认。
- 持久化 PlayerPrefs：
  - `sb_music_owned`：逗号分隔 Id，初始含 `default`。
  - `sb_music_current`：当前选用 Id，初始 `default`。
- 方法：`Catalog()`、`IsOwned(id)`、`Grant(id)`（幂等，写入 owned 并落盘，返回是否新获得）、`CurrentId()`、`SetCurrent(id)`（校验已拥有后写 current 落盘）。
- 未知/被下架 Id 回退 `default`。

### 2. SleepBugAudio 切歌
- 启动时按 `MusicService.CurrentId()` 解析 clip 作为 `_ambBgm.clip`（default 沿用现有 LoadMainBgm 回退链；guzheng/streambird 用 SleepBugAudio.Load 加载对应路径，加载失败回退 default）。
- 新增 `ApplyBgmTrack(string id)`：更换 `_ambBgm.clip`、重播；`_tideBgmClip` 同步为同一 clip。保持现有循环、音量渐变、暂停/静音逻辑不变。
- `MusicService.SetCurrent` 成功后调用该接口即时生效。

### 3. 签到配置与落账
- `SignInRewardType` 新增 `Music = 3`；`RewardTypeKey` 加 `music`。
- D3 在 `ResolveTier(day, cycleIndex)` 按周期解析（**只动 D3，不动 D7 既有周期逻辑**）：
  - cycleIndex 1：Type=Music，FormId=`guzheng`，文案「古筝流水」；
  - cycleIndex 2：Type=Music，FormId=`streambird`，文案「流水鸟鸣」；
  - cycleIndex ≥3：兜底 Drops×175（与原 D3 水滴档一致）。
- `GrantTier`：Music 分支调 `MusicService.Grant(tier.FormId)`，幂等；反馈文案用曲目名；埋点 `RewardTypeKey` 记 `music`。
- 已拥有重复签到（如重复周期）不报错、不重复发。

### 4. 音乐面板 MusicPanel（仿 SignInPanel）
- `UiModalHost.Show` Page：Id=`music`、Title=`音乐`、ShowFooter=false。
- 列表逐首渲染：曲目名 + 来源文案；
  - 已拥有：显示「使用中」标记或可点选按钮；点已拥有条目 → `SetCurrent` 切歌并刷新标记。
  - 未拥有：灰锁态 + 来源文案（guzheng「首周签到第 3 天」、streambird「第二周签到第 3 天」），不可点选。
- 面板打开时刷新拥有态/当前选用态；关闭走 `UiModalHost.Back()`。
- 排版、字号、配色、行高参照 SignInPanel/RankContent 既有样式，不另起视觉风格。

### 5. 入口 DepthHUD
- `EnsureTopEntries` 在槽位 0 签到、1 海榜下方加槽位 2「音乐」按钮，沿用 `MakeTopEntry` 的样式与锚定；点击 `MusicPanel.Open()`。
- 不改动签到/海榜按钮既有绑定与提示点逻辑。

## 验收标准
- Unity 编译 **0 error**，不新增既有 warning。
- 首周 D3 领取后 `guzheng` 进拥有态；音乐面板可切换 default/guzheng，BGM 即时切换；第二周 D3 解锁 streambird；未拥有曲目锁定显示来源。
- 重启后拥有态、当前选用保持；清档后音乐态一并重置。
- 不进 Play 截图、不做 UI 实机验收（验收由用户真机进行）。

## 禁止项
- 不重构 MorphShop、签到 D7 周期逻辑、榜单/补签/广告逻辑；不改现有音效素材与包体清单。
- 不引入 wav 母带进 Resources；不动 draft 原件。
- 不扩展到商城购买、试听播放（本次只做已拥有切换 + 锁定来源）；不顺手加未要求的字段/埋点。
- 中文文件名不进 Resources 路径（曲目资源用上述英文 Id 文件名）。

## 回滚
新增两个脚本可删除；修改项可由版本控制还原；PlayerPrefs 键可清除。

## 工作记录
完成后在 `Docs\工程工作记录.md` 追加：曲目表、改动文件清单、切歌/解锁/持久化口径、编译结果。
