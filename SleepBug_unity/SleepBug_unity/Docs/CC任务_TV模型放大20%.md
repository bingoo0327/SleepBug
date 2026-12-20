# CC 任务：TV 电视漂浮物模型等比放大 20%

> 模式：全权模式，严格限定单文件。不 git 提交、不打包、不导出微信包。
> 工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
> 默认模型：deepseek-flash。

## 1. 目标

只改一个文件：`Assets/Resources/Environment/AdFloat/TV.prefab`。

把电视漂浮物 **Model 子节点**的模型等比放大 20%：

- 节点 `Model`（prefab 内 `m_Name: Model`）的 `m_LocalScale`：
  - 原值：`{x: 0.05909821, y: 0.05909821, z: 0.05909821}`
  - 改为：`{x: 0.0709179, y: 0.0709179, z: 0.0709179}`（原值 ×1.2，三轴等比）

## 2. 保持不变

- 根节点 `TV`（`m_Name: TV`）的 `m_LocalScale` 保持 `{x:1, y:1, z:1}`，位置保持 `{x:0, y:0, z:0}`。
- `Model` 节点的 `m_LocalPosition` 不动。
- **不要改** `Assets/Resources/Environment/AdFloat/Box.prefab`（宝箱）；不要改 `Assets/Resources/Environment/Trash/` 下任何垃圾 Prefab；不改材质、不改模型 mesh、不改脚本。
- 不调整 TV 的漂浮动画、路径、速度、材质参数。

## 3. 验收

1. 仅 `TV.prefab` 一处缩放数值变更，其余字段与原值一致。
2. Unity 脚本编译 0 error（本次为 prefab 数值改动，不涉及脚本）。
3. 在 `Docs/工程工作记录.md` 追加一条记录：日期 2026-12-12、主题「TV 电视漂浮物模型放大 20%」、涉及文件 `TV.prefab`、要点（Model 节点缩放 0.05909821→0.0709179，等比 ×1.2；Box/垃圾未动）、验证状态（编译 0 error；未提交/未打包/未实机验收）。

## 4. 禁止项

- 不顺手重构、优化、调色、改其他漂浮物尺寸；不碰备份目录与 `Builds/`。
- 不执行 git 命令；不导出微信包。
