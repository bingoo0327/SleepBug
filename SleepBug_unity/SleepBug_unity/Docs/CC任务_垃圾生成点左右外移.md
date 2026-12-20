# CC 任务：垃圾刷新生成点左右方向再外移

> 模式：全权模式，严格限定单脚本。不 git 提交、不打包、不导出微信包。
> 工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
> 默认模型：deepseek-flash。

## 1. 背景

`Assets/Scripts/View/TrashSpawner.cs` 负责海洋垃圾（bottle / can / bag / driftBottle）刷新。
当前垃圾在视野左右边缘外侧 `margin = 0.35f` 处出生，实机观感生成点偏近、两侧留白不够，需要在左右方向再往视野外侧移开一些。

## 2. 改动（只改这一处常数）

在 `SpawnKind(int kind)` 方法内：

- 出生点距视野边缘的外移量：
  - 原值：`float margin = 0.35f;`
  - 改为：`float margin = 0.8f;`

出生 x 公式保持不变：
`x = fromLeft ? -(halfW + margin) : (halfW + margin);`

在注释里写明：该常数是垃圾出生点相对视野左右边缘的外移量（世界单位）。

## 3. 保持不变

- 不改回收边界 `edgeX = halfW + 1.2f`（脱离视野后的清理逻辑）。
- 不改水平漂移速度 `DriftSpeedMin/Max`、下沉速度 `SinkSpeedMin/Max`、z 层 `SpawnZ`、初始高度随机区间。
- 不改垃圾 Prefab、材质、缩放、旋转随机；不碰 `Assets/Resources/Environment/AdFloat/` 下的 `TV.prefab`、`Box.prefab`。
- 不调整收集飞向水滴的逻辑与反馈。

## 4. 验收

1. 仅 `TrashSpawner.cs` 的 `margin` 常数由 `0.35f` 改为 `0.8f`，其余逻辑不变。
2. 脚本编译 0 error（本次为常数调整）。
3. 在 `Docs/工程工作记录.md` 追加一条记录：日期 2026-12-12、主题「垃圾刷新生成点左右外移」、涉及文件 `TrashSpawner.cs`、要点（margin 0.35→0.8，出生点相对视野边缘外移；回收/漂移/TV/BOX 未动）、验证状态（编译 0 error；未提交/未打包/未实机验收）。

## 5. 禁止项

- 不顺手重构、改漂移手感、调其他漂浮物位置；不碰备份目录与 `Builds/`。
- 不执行 git 命令；不导出微信包。
- 备注：`margin=0.8f` 为暂定幅度，实机若仍偏近或过远，由主 Agent 再调该常数，不要自行改其他参数。
