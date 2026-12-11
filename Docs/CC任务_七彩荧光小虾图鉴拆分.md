# CC 任务：七彩/荧光小虾图鉴拆分 + 七彩降概率

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3）

## 背景
代码上普通荧光小虾（`_pool`，DropReward=2）与七彩稀有小虾（`_rare`，RareDropReward=8，挂 RainbowXiaColorizer）已分槽位/分奖励/分颜色器；但事件图鉴只有一条 `xia` 条目，且两种虾收集都并入同一存档计数 `xiaMeet`。现要在图鉴/事件层面拆成两种独立条目，给七彩配罕见描述文案，并进一步降低七彩出现频率。

## 允许修改的文件（仅限这 4 个）
1. `Assets/Scripts/Core/SleepBugSave.cs`
2. `Assets/Scripts/Core/TrashCodex.cs`
3. `Assets/Scripts/View/MorphShopPanel.cs`
4. `Assets/Scripts/View/XiaSwimmerField.cs`

## 具体改动

### A. 存档 SleepBugSave.cs
- 数据类新增字段 `public int xiaRareMeet;`（七彩小虾累计次数），注释口径对齐现有 `xiaMeet`。
- 新增 `public int GetXiaRareMeetCount()`：返回 clamp 后 `xiaRareMeet`，写法同 `GetXiaMeetCount()`。
- 新增 `public void NotifyXiaRareCollected(int amount = 1)`：`SafeAdd` 到 `xiaRareMeet`，置 `_dirty=true`，`Flush("codex-xia-rare")`。
- 先在文件里定位 `xiaMeet` 出现的全部位置（旧存档迁移兜底、清零段、clamp/校验段），按完全相同模式逐处补齐 `xiaRareMeet`：迁移默认 0、清零置 0、clamp 到 ≥0。

### B. 图鉴 TrashCodex.cs
- 在现有 `xia` 条目之后新增一条 Life 类目条目：
  - `Id = "xiaRare"`
  - `Title = "七彩小虾"`
  - `Desc = "深海里难得一见的颜色。它游过时像藏起一小片彩虹；能遇见它，是很稀少的运气。"`
  - `KindIndex = -3`（新哨兵，勿与 -1 黄金、-2 小虾冲突）
  - `Cat = Category.Life`
- 现有 `xia`（荧光小虾）条目标题、描述、计数逻辑保持不变。

### C. 面板 MorphShopPanel.cs
- `AddCodexCard` 的 Life 分支按 `entry.Id` 取独立计数：
  - `Id == "xia"` → `save.GetXiaMeetCount()`
  - `Id == "xiaRare"` → `save.GetXiaRareMeetCount()`
  - 其余 Life 兜底按 `GetXiaMeetCount()`。
- 解锁判定、title/desc/countText 口径沿用现有 Life 分支（count>0 解锁；未解锁显示 `???` / `尚未遇见`；已解锁 `遇见 ×N`），两条各自独立解锁。

### D. 收集链路 XiaSwimmerField.cs
- 收集入账处按 rare 标志分流：普通虾收集调 `NotifyXiaCollected(1)`；七彩稀有虾收集调 `NotifyXiaRareCollected(1)`。当前两种都并入 `NotifyXiaCollected`，需区分。
- 七彩出现频率进一步下调：`RareSpawnIntervalMin` 由 `90f` 调到 `180f`，`RareSpawnIntervalMax` 由 `150f` 调到 `300f`（3–5 分钟一只，更罕有）。
- 普通虾间隔、奖励、`MaxXia`/`MaxRareXia`、`RareDropReward=8` 均不动。

## 不许做
- 不改 `NewbieGuide.cs`（首次荧光虾弹窗仍只绑 `xia`）。
- 不改七彩奖励水滴数、不改普通虾任何数值、不改颜色器/材质。
- 不重构无关文件、不提交 git、不保存场景、不进 Play 截图。
- 不新增音效或 UI 控件。

## 验收标准
- Unity 编译 0 error CS、0 新增 warning CS（存量豁免：`TideWellPreview.cs` CS0162、CS0414×3）。
- 旧版本存档反序列化不报错，`xiaRareMeet` 默认 0。
- 图鉴通栏 Life 段出现两条：荧光小虾、七彩小虾，各自独立计数与解锁。

## 工作记录
完成后在 `Docs/工程工作记录.md` 追加一条：日期 2026-12-08，主题「七彩/荧光小虾图鉴拆分 + 七彩降概率」，列出涉及文件、要点、编译通过待实机验收。只追加该文件，勿碰同目录其它工作记录。
