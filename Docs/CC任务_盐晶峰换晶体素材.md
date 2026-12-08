# CC 任务：盐晶峰换用现成晶体素材（二进制替换 + 文案同步）

日期：2026-12-03
目标工程目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景

现有 30 条奇观里，`wonder_ut_brinepool`（现名「盐晶峰」，暗流带 L2）用的是**山脉剪影**，与名字不符。
已确认仓库里唯一可复用的母题是封存素材 `Assets/Art/_ShelvedThisBuild/Wonders/wonder_dn_icecrystal.png`（冰晶簇构图）。
按该构图重出了一张符合现行规范的 512 直方二值剪影（纯白主体 + 黑色镂空刻线 + 纯黑底，无灰度），成品已放在：

- **源文件（已就绪，直接取用）**：`I:\NewWork2026\SleepBug\_shots\wonder_ut_brinepool_shape_new.png`
  （512×512，像素值仅 0/255，主体居中、四周留黑边）

## 允许改的内容（只此两处）

### 1) 替换贴图（保留 meta，不移动 guid）

用上面的成品**覆盖写入**：

`Assets\Art\Wonders2D\Shape\wonder_ut_brinepool_shape.png`

要求：
- 只覆盖这一个 PNG 的二进制内容；
- `wonder_ut_brinepool_shape.png.meta` **原样不动**（guid 必须保持，否则 `M_wonder_ut_brinepool_B.mat` 的引用会断）；
- 覆盖后在 Unity 里 `AssetDatabase.Refresh()`，让贴图重新导入；
- 覆盖后校验：像素值只允许 0 与 255，尺寸 512×512，meta 的 guid 与改前一致。

### 2) `WonderCodex.cs` 里 `wonder_ut_brinepool` 的 Desc

第 38 行，`Title = "盐晶峰"`、`Level = 2`、`ZoneIndex = 2`、`UnlocksForm = ""` 全部**不变**，只把 Desc 换成：

`卤水里立起一片盐晶，最高的那根朝天，棱面干净得像刚切开。它们一年长不到一毫米，卤水一涨一落，就把结晶重新磨一遍。你碰到的地方，是几千年攒下来的白。`

（原 Desc 是「一座盐垒成的山……岩层一层压一层……」，与晶体画面不符，必须替换。）

## 验收

1. `Library\ScriptAssemblies\Assembly-CSharp.dll` 时间戳刷新，`Editor.log` 中 `error CS` 为 0。
2. `wonder_ut_brinepool_shape.png` 像素集合 = {0,255}，尺寸 512×512，MD5 与 `_shots\wonder_ut_brinepool_shape_new.png` 一致（应为 `C7A73B53B0B399C527DFA31A12906880`）。
3. `wonder_ut_brinepool_shape.png.meta` 的 guid 与改前完全相同：`4678a0648737c96408756d83517e92da`（不要改动 meta）。
   旧 PNG 的 MD5 应为 `4D534F05A645182BB2662E42FE985634`（可用于确认替换前状态）。
4. `WonderCodex.cs` 只有 `wonder_ut_brinepool` 这一行的 Desc 变化，其余 29 条一字未动。
5. 在 `Docs\工程工作记录.md` 追加 2026-12-03 记录：主题「盐晶峰换用晶体簇素材」。

## 不要做的事

- 不要删/改 `Assets/Art/_ShelvedThisBuild/` 下的任何文件（只读母题）。
- 不要改 `Resources/UI/Wonders/`（该 Id 本来就没有兜底 PNG，保持没有）。
- 不要改 prefab、材质 `.mat`、shader。
- 不要进 Play、不要截图。
- 不要重跑 WonderPrefabGenerator / WonderFadeB 全量生成。
