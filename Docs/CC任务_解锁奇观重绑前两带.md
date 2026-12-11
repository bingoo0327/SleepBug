# CC 任务：四只生物解锁奇观重绑到开局两带（章鱼/炮口 L3，螃蟹/皇冠 L4）

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 背景
玩家每局从最深的 **Zone0 无光深渊** 上浮，经 Zone1 午夜带 → Zone2 暗流 → Zone3 暮光 → Zone4 晨光 → Zone5 阳光。很多玩家玩不到晨光/阳光带，因此把四只生物的解锁奇观**集中到开局两带：Zone0 无光深渊、Zone1 午夜带**。
- 章鱼、炮口水母 → 绑这两带里的 **L3** 奇观（权重 14）
- 螃蟹、皇冠水母 → 绑这两带里的 **L4** 奇观（权重 5）
- 新绑定奇观的**等级保持其原有 L3/L4 不变**，不要改等级数值；只改 `UnlocksForm`。

## 改动文件
1. `Assets/Scripts/Core/WonderCodex.cs`
2. `Assets/Scripts/Core/MorphShop.cs`（同步 `RequiresWonder` 奇观 Id，与目录对齐）

## 一、WonderCodex.cs 新绑定（UnlocksForm 改为对应生物 Id，等级/带/标题/描述不动）

| 奇观 Id | 标题 | 带 | 原 Level | 新 UnlocksForm |
|---|---|---|---|---|
| `wonder_mn_titanchest` | 泰坦沉箱 | Zone1 午夜带 | 3（不变） | **Zhangyu**（章鱼） |
| `wonder_ab_seashell` | 远古巨贝壳遗迹 | Zone0 无光深渊 | 3（不变） | **CannonJelly**（炮口水母） |
| `wonder_ab_leviabone` | 远古巨兽骸骨 | Zone0 无光深渊 | 4（不变） | **Pangxie**（螃蟹） |
| `wonder_mn_atlantis` | 阿特兰蒂斯门阙 | Zone1 午夜带 | 4（不变） | **CrownJelly**（皇冠水母） |

## 二、WonderCodex.cs 旧四条解绑 + 等级还原 L5
下列四条不再承担解锁职责：`UnlocksForm` 清空为 `""`，并把 `Level` 还原为原始 **5**（上一轮临时降到 4，现归位）。

| 奇观 Id | 标题 | 带 | 还原后 Level | UnlocksForm |
|---|---|---|---|---|
| `wonder_sl_coral` | 璀璨珊瑚礁 | Zone5 阳光带 | **5** | `""` |
| `wonder_dn_irongang` | 沉船·铁钢一号 | Zone4 晨光带 | **5** | `""` |
| `wonder_tw_pirate` | 沉船上的大蟹 | Zone3 暮光带 | **5** | `""` |
| `wonder_ut_volcano` | 海底火山轮廓 | Zone2 暗流带 | **5** | `""` |

## 三、MorphShop.cs 同步 RequiresWonder
把每只生物的 `RequiresWonder` 改为上面新绑定的奇观 Id（与 WonderCodex 对齐）：

| 生物 Id | 名称 | 新 RequiresWonder |
|---|---|---|
| Zhangyu | 小章鱼 | `wonder_mn_titanchest` |
| Pangxie | 螃蟹 | `wonder_ab_leviabone` |
| CannonJelly | 炮口水母 | `wonder_ab_seashell` |
| CrownJelly | 皇冠水母 | `wonder_mn_atlantis` |

## 严禁
- 不改 `WeightOf / DropRewardOf / LevelAlpha` 等查表；不改其他 71 条奇观的等级与绑定。
- 不改生物价格、解锁/试用/拥有/装备逻辑、存档键、其他界面、音效、动画。
- 不重构无关代码，不顺手扩展任务。

## 验收
1. 新四条 UnlocksForm 分别为 Zhangyu / CannonJelly / Pangxie / CrownJelly，等级保持 3/3/4/4；旧四条 UnlocksForm 为空、Level=5。
2. MorphShop 四个 RequiresWonder 与新绑定奇观 Id 一致。
3. `Assembly-CSharp.csproj` **0 error CS**；存量豁免：`TideWellPreview.cs` CS0162 / CS0414×3 / CS0649×7、`WxEditor` CS0414×1，不新增 warning。
4. 在 `Docs/工程工作记录.md` 追加一条：2026-12-10 + 四只生物解锁奇观重绑开局两带（章鱼/炮口 L3、螃蟹/皇冠 L4），旧四条解绑还原 L5 + 涉及文件 + 验证状态（编译 0 error）。
5. 不提交 git、不进 Play 截图、不打包；绑定题材以用户验收为准。
