# CC任务：调整四类垃圾收集水滴奖励（瓶/袋 +1，罐/漂流瓶 +2）

## 日期
2026-12-08

## 背景
主玩法海洋垃圾分四类，当前每类收集奖励水滴不一致（`Drops = {3,5,8,15}`）。用户要求下调奖励并按类区分：塑料瓶、塑料袋 +1；易拉罐、漂流瓶 +2。其它逻辑保持一致。

## 目标目录
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 分类与奖励映射（务必按此顺序，Kind 与 `Names` 一一对应）
`Assets/Scripts/View/TrashSpawner.cs` 第 32 行：
`Names = { "bottle", "can", "bag", "driftBottle" }`

| Kind | 名称 | 奖励水滴（新） |
|---|---|---|
| 0 | bottle 塑料瓶 | **1** |
| 1 | can 易拉罐 | **2** |
| 2 | bag 塑料袋 | **1** |
| 3 | driftBottle 漂流瓶 | **2** |

## 改动内容
仅修改 `Assets/Scripts/View/TrashSpawner.cs` 第 33 行奖励数组：
- 旧：`static readonly int[] Drops = { 3, 5, 8, 15 };`
- 新：`static readonly int[] Drops = { 1, 2, 1, 2 };`

取值链路（第 400 行 `int gain = Drops[Mathf.Clamp(f.Kind, 0, Drops.Length - 1)];`）与入账、存档、闪白反馈、分类计数 `NotifyTrashCollected(f.Kind)` 等一律不动。

## 明确不要做
- 不改分类数量、权重 `Weights`、刷新概率/保底/封顶、外观素材、漂移下沉速度。
- 不动潮涌井（TideWellPreview）、小虾（XiaSwimmerField）、调试面板等其它 `AddDrops`/奖励链路。
- 不改存档结构、图鉴/新手引导按 Kind 计数的逻辑。
- 不重构无关代码，不提交 git。

## 验收标准
1. `Drops = { 1, 2, 1, 2 }`，Kind 0/2 得 1 滴、Kind 1/3 得 2 滴。
2. 编译 0 error（CS），无新增 warning CS；存量豁免 warning（`TideWellPreview.cs` CS0162、CS0414×3）维持原状。
3. `Docs/工程工作记录.md` 末尾追加：日期 + 主题 + 涉及文件 + 要点（四类新奖励映射）+ 验证状态。
4. 不进 Play 截图、不保存场景；实机数值由用户验收。
