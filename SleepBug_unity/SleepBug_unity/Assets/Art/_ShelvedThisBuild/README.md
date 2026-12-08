# 本版不上架 · 已从 Resources 挪出

路径：`Assets/Art/_ShelvedThisBuild/`  
目的：不进小游戏包；源文件保留，下版可再拷回 `Resources`。

## 内容

| 目录 | 说明 |
|------|------|
| `Characters/MoonJellyfish_01` | 海月水母（本版 MorphShop 未上架） |
| `Characters/Chrysaora` | 煎蛋/遗留形态 |
| `Characters/PacificSeaNettle` | 斑点/遗留形态 |
| `Characters/WaterDrop` | 旧水滴序列 Prefab（现用 `S_DropDot`） |
| `UI/DropIcon` | 旧水滴序列帧图集（Idle 01–59、Up 00–29 仍留此处；运行时水滴图标实际使用 `S_DropDot`，这套旧帧未启用，本次未删除） |
| `UI/S_OrnTitle_02.png` `UI'.png` | 杂项/误放图 |
| `Wonders/*.png` | 奇观核对表「暂未实装」共 49 张 |

## 已归位到 Resources/UI

- `UI/01.png` → `Assets/Resources/UI/S_SkillRowFrame.png`：已规范命名并归位，作为 `TideSkillListRow.prefab` 的描边装饰框（565×156，Simple 整图，非九宫格，spriteBorder=0）。
- `UI/DropIcon/Idle/T_DropIcon_Idle_00.png` → `Assets/Resources/UI/T_DropIcon_Idle_00.png`：文件名不变归位。

以上两图均随 `.meta` 一起移动并保留原 GUID，预制体引用无需改动。DropIcon 其余旧序列帧（Idle 01–59、Up 00–29）仍留在搁置目录，本次未删除。

## 本版仍留在 Resources 的角色

`ShuiMu` / `Zhangyu` / `Pangxie` / `Cannonball` / `Crown` / `BigFish` / `Xia`

## 本版仍留在 Resources 的奇观

核对表状态=实装，共 21 张（见 `WonderCodex.Entries`）。

恢复某资源：把文件移回对应 `Assets/Resources/...` 目录，再在 Unity 里 Refresh。
