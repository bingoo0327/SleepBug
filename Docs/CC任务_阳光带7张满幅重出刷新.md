# CC 任务：阳光带 7 张按「满幅贴底」重出后刷新

日期：2026-12-03
工程目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景

上一轮 7 张是「四周留黑边的悬浮构图」，已按现行规范重出并重新覆盖：

`Assets/Art/Wonders2D/Shape/wonder_{sl_rock, sl_net, sl_wreck_s, sl_zhenghe, sl_silverfleet, sl_maryrose, sl_coralglow}_shape.png`

新规范：512×512、像素仅 {0,255}、宽度铺满画幅（地面/水线左右贯到画框、底部贴底）、主体完整、纯白主体+黑刻线、无灰度无渐变。

## 需要做的事

1. Unity MCP `AssetDatabase.Refresh()` 重新导入这 7 张。
2. 校验：7 张均为 512×512、像素集合 {0,255}；`.meta` guid 未变。
3. 读 Console 确认 0 error、`error CS` 0。
4. 在 `Docs\工程工作记录.md` 追加一条：主题「阳光带 7 条按满幅贴底规范重出」，
   要点含「修正上一版四周黑边悬浮构图」「宽度铺满、底部贴底、地面线贯到左右框」「512 / 纯 0-255 / 无灰阶」「导图脚本 `_shots\finalize_bleed_v5.py`」。

## 禁止

- 不改 PNG 内容、`.meta`、代码、材质、prefab；不重跑生成器；不进 Play、不截图；不动其余 72 张。
