# CC 任务：阳光带 7 张按最终构图规范重出后刷新

日期：2026-12-03
工程目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景

上一版是「满宽贴底、左右出框」，不符合定稿规范。已按用户给定的四条规范重出并覆盖：

`Assets/Art/Wonders2D/Shape/wonder_{sl_rock, sl_net, sl_wreck_s, sl_zhenghe, sl_silverfleet, sl_maryrose, sl_coralglow}_shape.png`

规范：512×512、像素仅 {0,255}、左右各留约 8% 黑边不出框、顶部不出框、底部贴底可铺满、整体三角形构图（下重上轻）、装饰化纹样、白占比 30%–39%。

## 需要做的事

1. Unity MCP `AssetDatabase.Refresh()` 重新导入这 7 张。
2. 校验：512×512、像素集合 {0,255}、左右边与顶边无白色像素（触边率 0%）、`.meta` guid 未变。
3. Console 0 error、`error CS` 0。
4. `Docs\工程工作记录.md` 追加：主题「阳光带 7 条按最终构图规范重出（三角形/留边/黑白均衡）」，要点含四条规范、白占比实测区间、脚本 `_shots\finalize_batch1_v8.py`、以及剩余 42 条待重绘。

## 禁止

- 不改 PNG、`.meta`、代码、材质、prefab；不重跑生成器；不进 Play、不截图；不动其余 72 张。
