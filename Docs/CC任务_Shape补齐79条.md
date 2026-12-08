# CC 任务：刷新 Shape 目录新增的 49 张占位剪影并记录

日期：2026-12-03
目标工程目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景

`奇观素材核对表` 共 79 条（30 实装 + 49 未实装）。已把 49 条未实装条目在 `Assets/Art/_ShelvedThisBuild/Wonders/` 下的旧稿，
按 `<Id>_shape.png` 命名复制进 `Assets/Art/Wonders2D/Shape/`（只复制，未改动源文件），现该目录共 79 张 PNG。

## 需要做的事（只做这些）

1. 用 Unity MCP 触发 `AssetDatabase.Refresh()`，让 49 个新 PNG 完成导入（新增会自动生成 `.meta`）。
2. 导入后统计 `Assets/Art/Wonders2D/Shape/` 下 `*.png` 与 `*.png.meta` 的数量，期望均为 79。
3. 读取 Unity Console，确认导入过程无 error（warning 若与本批无关可忽略，但要列出来）。
4. 在 `Docs\工程工作记录.md` 追加 2026-03-03 记录（写 2026-12-03）：主题「Shape 目录补齐表内 79 条剪影」，
   要点写明「30 张为现行 512 二值稿、49 张为 `_ShelvedThisBuild` 的 256 灰度旧稿（占位/对照用，非现行规范）」，
   以及涉及目录与数量。

## 禁止

- 不要修改、删除、重命名任何 PNG 或 `.meta`（包括 30 张正式稿）。
- 不要为新增的 49 张生成材质 / prefab / 兜底 PNG，不要动 `WonderCodex.cs`、`Resources/` 下任何资源。
- 不要重跑 `WonderPrefabGenerator` / `WonderFadeB` 的全量生成。
- 不要进 Play、不要截图。

## 验收

- Shape 目录 `*.png` = 79，`*.png.meta` = 79。
- `WonderCodex` 仍为 30 条（未变）。
- Console 无 error；`error CS` 计数 0。
- 工作记录已追加。
