# CC 任务：奇观文案对齐现有图 + 两张礁图换回 + 深渊之握提稀有度

日期：2026-12-03
目标工程目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景

奇观 30 条的 prefab→材质→贴图链路已逐一核对，**接线没有错**，问题全部是「画面内容与标题/文案不符」。
本轮只改文案（保持现有美术不动），另外把两张礁类图换回各自该在的位置，并把章鱼触手那条提到最稀有档。

## 允许改的文件（只允许这 3 个，别碰别的）

1. `Assets/Scripts/Core/WonderCodex.cs`
2. `Assets/Scripts/View/SleepBugDebugHud.cs`
3. `Assets/Art/Wonders2D/Shape/wonder_sl_coral_shape.png` 与 `Assets/Art/Wonders2D/Shape/wonder_sl_reefflat_shape.png`（只互换这两个文件的二进制内容）

**禁止**：改 `Assets/Resources/UI/Wonders/` 下任何 PNG；改材质 `.mat`；改 prefab；改 shader；动 `WonderSilhouetteField.cs`；重构无关代码。

## 改动一：WonderCodex.cs 的 6 条文案（逐字替换）

字段顺序保持 `Id / Title / Level / ZoneIndex / UnlocksForm / Desc` 不变，只改 Title、Level（仅第 5 条）、Desc。

### 1) 第 28 行 `wonder_dn_buoy`（原「沉降的浮标」，图是坍塌的多层楼体）
- Title：`沉没的楼阁`
- Level：1（不变）  ZoneIndex：4（不变）  UnlocksForm：""（不变）
- Desc：`一整栋楼塌进海里，几层还立着，窗一格一格开着，里面积满了水。栏杆断在半空，楼梯从这头错到那头。它不是在岸边倒的，是被整块搬下来的。`

### 2) 第 34 行 `wonder_tw_pirate`（原「幽灵海盗船(防撞栏)」，图是断船+大蟹）
- Title：`沉船上的大蟹`
- Level：5（不变）  ZoneIndex：3（不变）  UnlocksForm：`CannonJelly`（不变，不要改）
- Desc：`一条船断成两截横在暮光里，桅杆只剩半根，甲板上的栏杆还立着，全裹着藤壶。一只大蟹守在断口正中，钳子举着，把这里当成了城门。船骸上头悬着一群透明的伞，谁靠近，它们就往下沉一寸。`

### 3) 第 38 行 `wonder_ut_brinepool`（原「海底盐湖」，图是一座山脉）
- Title：`盐晶峰`
- Level：2（不变）  ZoneIndex：2（不变）  UnlocksForm：""（不变）
- Desc：`一座盐垒成的山从卤水里升起来，岩层一层压一层，白得像落满了雪。它不融，也不再长高——卤水从山脚一遍遍渗上来，重新结晶，把这座山一直修在原来的形状里。`

### 4) 第 43 行 `wonder_mn_saltsnow`（原「盐雪沉积带」，图是铺满贝壳的盐盘）
- Title：`盐壳贝冢`
- Level：1（不变）  ZoneIndex：1（不变）  UnlocksForm：""（不变）
- Desc：`一层盐壳把几万只贝壳封在同一块板结的盐里，螺、扇贝、珊瑚碎枝，全朝上摊着。盐一年长一层，它们一年沉一点。这块地不像海底，像一本合上的书。`

### 5) 第 52 行 `wonder_ab_nodule`（原「深渊结核带」，图是交叠的章鱼触手）—— 提稀有度
- Title：`深渊之握`
- **Level：2 → 5**（`WeightOf(5)=1`，无光深渊池总权重 137，该条概率约 0.73%）
- ZoneIndex：0（不变）  UnlocksForm：""（不变）
- Desc：`黑暗里伸出几段腕足，交叠成一张网，比人高得多。你看不到它连着哪里，只看到吸盘一环一环亮起来，又慢慢合下去。它没有动，也没有睡。这里离所有光都太远了。`

### 6) 第 55 行 `wonder_ab_heart`（原「深渊之心」，图是多孔裂纹巨石）—— 标题不变，只改文案
- Title：`深渊之心`（不变）  Level：5（不变）  ZoneIndex：0（不变）  UnlocksForm：""（不变）
- Desc：`一块多孔的石头卧在黑暗正中央，孔洞边缘光滑，不像被水凿的，更像是从里面顶开的。它一起一伏地涨缩，很深，很慢。你贴上去，能听见石头里有什么在呼吸。`

## 改动二：SleepBugDebugHud.cs 的标题索引表

第 210–215 行 `string[] newWonderTitles` 里，把 `"海底盐湖"` 改成 `"盐晶峰"`。
该数组是按 **Title 字符串** 反查条目编号，标题改了必须同步，否则那个调试按钮会静默消失。
其余 8 个标题（化石珊瑚林 / 青铜神树 / 背向的石像 / 碟形残骸 / 蛇颈龙骨 / 偕老同穴 / 甲烷冰丘 / 齿轮残件）不要动。

## 改动三：两张礁图互换（保留 meta，不移动 guid）

现状：`wonder_sl_coral`（璀璨珊瑚礁，L5）拿到的是低平礁盘图；`wonder_sl_reefflat`（晨曦礁盘，L1）拿到的是大型分枝珊瑚图，两者放反了。

做法：
1. 把 `Assets/Art/Wonders2D/Shape/wonder_sl_coral_shape.png` 与 `Assets/Art/Wonders2D/Shape/wonder_sl_reefflat_shape.png` **互换成对方的内容**；
2. 两个 `.png.meta` **原地不动**（guid 不能跟着文件走，否则材质引用的还是同一张图，等于没换）；
3. 完成后在 Unity 里 `AssetDatabase.Refresh()`，让贴图重新导入。

互换后应为：`sl_coral_shape` = 大型分枝珊瑚+贝壳的珊瑚城构图；`sl_reefflat_shape` = 低平礁盘+小鱼构图。

## 验收（缺一不算完成）

1. `Library\ScriptAssemblies\Assembly-CSharp.dll` 时间戳刷新，`Editor.log` 中 `error CS` 计数为 0。
2. 回读 `WonderCodex.cs`：6 条新 Title 与 Desc 全部落到位；`wonder_ab_nodule` 的 `Level = 5`；其余 24 条的 Id/Title/Level/Zone/UnlocksForm/Desc **一字未变**（可对比改前快照）。
3. 用 MD5 验证：互换后 `wonder_sl_coral_shape.png` 的哈希 == 改前 `wonder_sl_reefflat_shape.png` 的哈希，反之亦然；两个 `.meta` 的 guid 与改前一致。
4. `SleepBugDebugHud.cs` 已无 `"海底盐湖"` 字样。
5. 在 `Docs\工程工作记录.md` 追加一条 2026-12-03 记录：主题「奇观文案与现有画面对齐」，涉及文件、要点、验证状态。

## 不要做的事

- 不要进 Play 模式、不要截图（UI 由用户自己验收）。
- 不要顺手重命名资源文件、不要动 `Resources/UI/Wonders` 下的兜底 PNG、不要重跑 WonderPrefabGenerator / WonderFadeB 全量生成。
- 不要扩展成「把其他奇观也重画」。
