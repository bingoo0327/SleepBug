# CC 任务：TV/BOX 漂浮物材质改为不透明 Opaque 材质球

## 一、目标目录
- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 只改 TV/BOX 两个材质的 shader 与参数；不动模型、预制体结构、脚本、开奖逻辑。

## 二、背景（已摸底，直接采信）
上一轮把 TV/BOX 材质对齐到了垃圾的 `SleepBug/TrashUnlit`，但该 shader 本质是**透明通道**（Queue=Transparent、ZWrite Off、Blend One OneMinusSrcAlpha），实机观感仍是半透明。用户要求改成**不透明的那类材质球**（实体、不透、不发亮）。

工程内现成的 Opaque 3D 实体球是 `SleepBug/CharacterGlow`（GUID `b4e8a1c07d3f5e9a2c6d8f0b1e3a5c7d`），螃蟹/章鱼 Lit 材质在用：
- 参照材质：`Assets/Resources/Characters/Pangxie/M_PangxieLit.mat`、`Assets/Resources/Characters/Zhangyu/M_ZhangyuLit.mat`
- shader 口径：Queue=Geometry、RenderType=Opaque、ZWrite On、Cull Off、Blend One Zero、alpha 恒 1。
- 属性：`_BaseMap`、`_BaseColor`、`_EmissionColor`、`_EmissionIntensity`、`_FresnelColor`、`_FresnelPower`、`_FresnelIntensity`、`_BloomCarry`。

待改材质：
- `Assets/Resources/Materials/AdFloat/M_TV_lambert1.mat`
- `Assets/Resources/Materials/AdFloat/M_Box_lambert1.mat`

## 三、要做的改动

### 1. shader 换成 Opaque 实体球
两个材质的 shader 从 `SleepBug/TrashUnlit`（GUID `f8a2c1d4e5b64789a0c1d2e3f4a5b6c7`）换成 `SleepBug/CharacterGlow`（GUID `b4e8a1c07d3f5e9a2c6d8f0b1e3a5c7d`）。

### 2. 配置为不发光、不边缘光、纯色深蓝
在 CharacterGlow 下按下面配置（TV / BOX 同口径）：
- `_BaseColor` = `(0.19607843, 0.2901961, 0.5137255, 1)`（深蓝低饱和，沿用上一轮已定基准）
- `_EmissionIntensity` = `0`（关掉自发光，去掉橙红发光与 Bloom 白团）
- `_FresnelIntensity` = `0`（关掉边缘光）
- `_FresnelPower` = `5`（强度为 0 时无效，保留 shader 默认）
- `_BloomCarry` = `0.85`（Emission=0 时不产生 bloom，保留默认）
- `_EmissionColor`、`_FresnelColor` 置低饱和灰蓝（强度 0 不影响观感，避免残留暖橙）
- `_BaseMap` = null（无贴图）

### 3. 清理旧透明 shader 残留
换 shader 后，旧 TrashUnlit 的无效属性（`_MidColor`、`_Glow`、`_Wrap`、`_Cutoff`、`_AlphaClip`、`_Alpha` 等新 shader 不识别的字段）在材质保存时不要保留为悬空引用；以 CharacterGlow 实际属性为准。

### 4. 回退口径
若 CharacterGlow 套到无贴图低模上出现残留发光、异常描边或材质报错，回退到内置 `Universal Render Pipeline/Unlit`（纯色 Opaque、ZWrite On、Blend One Zero），只设 `_BaseColor` 深蓝；并在简报里说明用了哪个 shader、为什么回退。

## 四、允许改动的文件（不要越界）
修改：
- `Assets/Resources/Materials/AdFloat/M_TV_lambert1.mat`（+ `.meta` 如需）
- `Assets/Resources/Materials/AdFloat/M_Box_lambert1.mat`（+ `.meta` 如需）
- `Docs/工程工作记录.md`（追加本次记录）

## 五、明确不做（边界）
- 不改 `Assets/Shaders/` 下任何 shader 本体（队列/混合/发光逻辑保持原样）。
- 不改 FBX 模型、不改预制体网格/缩放/轴心、不改任何 C# 脚本、不改开奖概率与广告链路。
- 不动垃圾、角色、奇观、水母/小虾等现有材质；不新增材质文件。
- 不进 Play、不截图、不做观感验收（由用户实机验收）。
- 不提交 git、不打包。

## 六、验收标准
1. 编译 `dotnet build Assembly-CSharp.csproj --no-incremental -v:m -nologo` 0 error；存量豁免 warning（`TideWellPreview.cs` CS0649×7、`WxEditor` CS0414×1）不得新增。
2. 两个材质 shader = `SleepBug/CharacterGlow`（或按第四节回退 `Universal Render Pipeline/Unlit`）；RenderType=Opaque、ZWrite On、Blend One Zero；`_BaseColor` 为深蓝；`_EmissionIntensity=0`、`_FresnelIntensity=0`。
3. `Resources.Load("Environment/AdFloat/TV")` / `(".../Box")` 正常，材质槽有效引用、无丢失材质、无贴图。
4. 在 `Docs/工程工作记录.md` 追加一条：日期 + 主题 + 涉及文件 + 要点 + 验证状态（编译 0 error、所用 shader、存量 warning 清单、待实机验收项）。
5. 简报写清改了什么、落在哪些路径、可否回滚；未通过项贴原始报错。
