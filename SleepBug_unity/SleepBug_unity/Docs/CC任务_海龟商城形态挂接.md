# CC 任务：Turtle 商城形态挂接（Forms + 图标 + Holo 遮罩）

> 日期：2026-12-17 ｜ 执行：小X（Codex，deepseek-flash）
> 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3）

## 1. 背景与目标

海龟五段动画与 `TurtleTool.cs` 生成器已落位（见 `Docs/CC任务_海龟角色引擎接入.md`）。
本次把 Turtle 挂进商城形态表，使调试「解锁全部角色」后列表里能看到小海龟，并补齐图鉴彩色图标与 Holo 遮罩剪影。

**前置依赖（不在本次 shell 内完成）**：`Assets/Resources/Characters/Turtle/` 下的五段 `.anim` / `Turtle.controller` / `Turtle.prefab` / `M_TurtleLit.mat` / `M_TurtleGel.mat`，由用户在已开 Unity 编辑器点菜单 `SleepBug/角色/上架/Turtle 海龟` 生成。本次只改形态表、图标映射、图标/遮罩资源与 Holo 材质。

## 2. 代码改动（3 处 switch + 1 条 Form）

### 2.1 `Assets/Scripts/Core/MorphShop.cs`
在 `Forms` 数组末尾（`Mofang` 条目之后）追加一条 Turtle，字段参照 `Pangxie`（`UseGel=false` 不透明 Lit）：

```csharp
new Form
{
    Id = "Turtle",
    Name = "小海龟",
    Desc = "桨状前鳍划水，深海里慢吞吞的小航海家。",
    Cost = 0,
    Prefab = "Characters/Turtle/Turtle",
    Controller = "Characters/Turtle/Turtle",
    UpClip = "Turtle_Up",
    ChargeClip = "Turtle_Charge",
    ScaleMul = 1f,
    UseGel = false,
    RequiresWonder = "",
},
```

> Cost=0 / RequiresWonder="" 是调试占位，方便解锁全部后直接可见；正式定价、解锁奇观前置、Desc 文案由用户后续定稿。`IsGift` 不填（默认 false）。

### 2.2 `Assets/Scripts/View/MorphShopPanel.cs`
`BioIconPath` switch 追加：
```csharp
case "Turtle": return "UI/Codex/T_CodexBio_Turtle";
```

### 2.3 `Assets/Scripts/Core/SleepBugShaders.cs`
`CodexHoloKey` switch 追加：
```csharp
case "Turtle": return "Turtle";
```

## 3. 图标与遮罩资源（PIL 生成，参照 Pangxie 同名样板）

### 3.1 彩色图鉴 Bio 图
- 源图：`I:\NewWork2026\SleepBug\奇观素材\卡通角色海龟512\T_CodexBio_Turtle_Arcane_Top.png`（512×512 RGBA 透明底）
- 产出：`Assets/Resources/UI/Codex/T_CodexBio_Turtle.png`，**200×200 RGBA**，LANCZOS 等比缩放居中，保留透明底。
- `.meta` 仿 `T_CodexBio_Pangxie.png.meta`：textureType=8（Sprite Single）、spriteMode=1、alphaIsTransparency=1、sRGB=1、无 mipmap、maxTextureSize=512；**新生成独立 guid**。

### 3.2 Holo 遮罩剪影 Mask
- 产出：`Assets/Resources/UI/Codex/Masks/T_CodexMask_Turtle.png`，**512×512**，黑底白形二值：alpha>128 的轮廓像素取白(255)，其余取黑(0)，RGB 三通道同值，**alpha 通道全 255**（实底，仿 Pangxie Mask）。
- `.meta` 仿 `T_CodexMask_Pangxie.png.meta`：textureType=0（Default）、sRGB=0、alphaIsTransparency=0、无 mipmap、maxTextureSize=256；**新生成独立 guid**，并在下面 Holo 材质里引用这个 guid。

### 3.3 Holo 闪卡材质
- 产出：`Assets/Resources/Materials/M_CodexHolo_Turtle.mat`，复制 `M_CodexHolo_Pangxie.mat` 结构：
  - `m_Name: M_CodexHolo_Turtle`
  - `_MaskTex` 引用 3.2 的 Turtle Mask 贴图 guid（fileID 2800000, type 3）
  - 配色改绿系：`_ColorA` 浅叶绿、`_ColorB` 青绿、`_ColorC` 浅黄绿，`_GlowColor` 淡青；其余浮光/辉光参数沿用 Pangxie 默认值。
  - shader guid 保持 Pangxie 所用 `SleepBug/CodexHoloCard`（31c4be6424bc95c4a8ade4a64aba26e6）。

## 4. 边界（明确不做）

- 不生成/烘焙 `Resources/Characters/Turtle/` 下任何模型/动画/材质资产（菜单生成，见 §1 前置）。
- 不改 `JellyViewController`、不改场景、不改其他角色的 Form / 图标 / 材质。
- 不进 Play、不截图；不调整 Turtle 模型缩放与动作幅度（真机预览后再调）。
- 不在 shell 伪造 Unity 烘焙结果。

## 5. 自检与交付

1. 代码：三处 switch 条目与 Form 字段逐项核对；无语法错误；Form 数组逗号/括号闭合。
2. 资源：Bio 图 200×200 RGBA；Mask 512×512 黑底白形、alpha 全 255；Holo 材质 Mask guid 与 Turtle Mask `.meta` guid 一致。
3. 台账：`Docs/工程工作记录.md` 顶部时间线与详记区各追加一条，关键词 `[海龟][商城形态][Turtle]`，记录：Form 条目字段、Bio/Mask/Holo 落位、Resources 模型侧待菜单生成、定价/前置/文案为占位。
4. 输出验收提示：
   - 先在 Unity 点菜单生成 `Resources/Characters/Turtle/` 模型侧；
   - 编译通过后开调试面板「解锁全部角色」，图鉴列表应出现「小海龟」卡片与海龟轮廓；
   - 若卡片轮廓仍是锁形，回查 `M_CodexHolo_Turtle.mat` 的 `_MaskTex` guid 与 Mask meta 是否一致。

## 6. 参照样板（同工程，可读）

- `Assets/Scripts/Core/MorphShop.cs`（Forms 数组，Pangxie 条目）
- `Assets/Scripts/View/MorphShopPanel.cs`（`BioIconPath`）
- `Assets/Scripts/Core/SleepBugShaders.cs`（`CodexHoloKey` / `CodexHolo`）
- `Assets/Resources/UI/Codex/T_CodexBio_Pangxie.png(.meta)`、`Masks/T_CodexMask_Pangxie.png(.meta)`
- `Assets/Resources/Materials/M_CodexHolo_Pangxie.mat`
