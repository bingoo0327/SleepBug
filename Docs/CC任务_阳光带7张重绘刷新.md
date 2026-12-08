# CC 任务：刷新阳光带 7 张重绘剪影并记录

日期：2026-12-03
目标工程目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景

奇观素材里，阳光带 7 条未实装条目原先用的是 `_ShelvedThisBuild` 的 256 灰度旧稿，已按现役规范重绘并覆盖到：

`Assets/Art/Wonders2D/Shape/wonder_{sl_rock, sl_net, sl_wreck_s, sl_zhenghe, sl_silverfleet, sl_maryrose, sl_coralglow}_shape.png`

这 7 个文件已由主 Agent 写好（512×512、纯 0/255、主体占幅 86%、黑底白主体），`.meta` 未动。

## 需要做的事

1. 用 Unity MCP 触发 `AssetDatabase.Refresh()`，让 7 张贴图重新导入。
2. 校验：7 个 PNG 尺寸均为 512×512，像素集合均为 {0,255}；对应 `.meta` 的 guid 与刷新前一致（不得改动 meta）。
3. 读 Unity Console，确认无 error；`error CS` 计数 0。
4. 在 `Docs\工程工作记录.md` 追加 2026-12-03 记录：主题「阳光带 7 条剪影按现役规范重绘」，
   要点写：重绘对象（礁石小洞 / 漂流的渔网 / 小沉船残骸 / 郑和宝船残影 / 金银舰队沉箱 / 玛丽玫瑰号 / 珊瑚环礁光晕）、
   规范（512、纯白主体+黑刻线、无灰度、占幅 86%）、以及「其余 42 条仍为封存旧稿，分批重绘中」。

## 禁止

- 不要改任何 PNG 内容、`.meta`、`WonderCodex.cs`、材质、prefab。
- 不要重跑生成器、不要进 Play、不要截图。
- 不要动其余 72 张剪影。

## 验收

- 7 个文件 512×512、{0,255}；
- Console 0 error、`error CS` 0；
- 工作记录已追加。
