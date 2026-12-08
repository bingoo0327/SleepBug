# CC 任务：暮光/晨光 6 张剪影返工后刷新导入与记录补登

日期：2026-12-03
工程目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景

按用户验收意见返工 6 张剪影，PNG 已由主 Agent 定稿覆盖到工程目录，`.meta` 未改动：

`Assets/Art/Wonders2D/Shape/wonder_<id>_shape.png`

- `tw_cablenet` 锈蚀缆网幕：绳丛顶端改为参差不齐自然散开，去掉齐平截断边，上半部留黑
- `tw_plane` 失事客机残骸：改为黑底白线，补蒙皮分缝/翼肋/引擎细节，黑白对比平衡
- `tw_blackbeard` 黑胡子·安妮女王复仇号：改为黑底白线，补炮口排孔/索具/栏杆细节，对比平衡
- `tw_lighthouse` 沉没的灯塔基座：改为黑底白线，补砖缝/窗洞/崩口，对比平衡
- `tw_bermuda` 百慕大迷雾舰队：由三船舰队改为一艘潜艇 + 一艘货轮交叉斜插海床
- `dn_rope` 缠绕的旧缆绳：绳端自然散落，去掉顶部齐平切口，上半部留黑

定稿规范：512×512；像素集合恰为 {0,255}；左右与顶部不出框、底部贴底；下宽上窄；白占比 24.3%–36.0%。定稿脚本 `_shots\finalize_general.py`，校验脚本 `_shots\verify6.py`。

## 需要做的事

1. Unity MCP `AssetDatabase.Refresh()` 重新导入上述 6 张 PNG。
2. 逐张校验：512×512、像素 RGB 仅含 0 与 255、`.meta` guid 与刷新前一致。
3. Console 0 error、`error CS` 0。
4. `Docs\工程工作记录.md` 追加一条：日期 2026-12-03；主题「暮光/晨光 6 张剪影按验收意见返工覆盖并刷新导入」；要点含 6 个 id 与各自返工点、白占比实测区间、脚本路径、guid 未变；验证状态：导入刷新完成、512/{0,255}/guid 校验通过、Console 0 error。

## 禁止

- 不改 PNG、`.meta`、代码、材质、prefab；不重跑生成器；不进 Play、不截图；不动其余剪影。
