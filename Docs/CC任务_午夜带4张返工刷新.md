# CC 任务：午夜带 4 张剪影返工后刷新导入与记录补登

日期：2026-12-03
工程目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景

按用户验收意见返工 4 张午夜带剪影，PNG 已由主 Agent 定稿覆盖到工程目录，`.meta` 未改动：

`Assets/Art/Wonders2D/Shape/wonder_<id>_shape.png`

- `mn_brokenchain` 断裂锚链：原构图过简，改为盘绕堆叠的双链断口 + 散落链环，前后错落
- `mn_probe` 失落探测舱：补观察窗、舱壳分瓣、螺栓圈、天线、侧置推进器、编号板与断脐电缆细节
- `mn_titanchest` 泰坦沉箱：箱体比例改为端正近立方、拱顶，锁扣与卷草/回纹刻饰重新梳理
- `mn_cablearray` 海底电缆阵列：电缆收在中央偏下，左右留黑边，不再伸到左右画框

定稿规范：512×512；像素集合恰为 {0,255}；左右与顶部不出框、底部贴底；下宽上窄；白占比 25.1%–34.7%。定稿脚本 `_shots\finalize_general.py`，校验脚本 `_shots\verify4b.py`。

## 需要做的事

1. Unity MCP `AssetDatabase.Refresh()` 重新导入上述 4 张 PNG。
2. 逐张校验：512×512、像素 RGB 仅含 0 与 255、`.meta` guid 与刷新前一致。
3. Console 0 error、`error CS` 0。
4. `Docs\工程工作记录.md` 追加一条：日期 2026-12-03；主题「午夜带 4 张剪影按验收意见返工覆盖并刷新导入」；要点含 4 个 id 与各自返工点、白占比实测区间、脚本路径、guid 未变；验证状态：导入刷新完成、512/{0,255}/guid 校验通过、Console 0 error。

## 禁止

- 不改 PNG、`.meta`、代码、材质、prefab；不重跑生成器；不进 Play、不截图；不动其余剪影。
