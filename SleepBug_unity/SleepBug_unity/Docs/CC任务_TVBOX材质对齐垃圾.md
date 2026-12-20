# CC 任务：TV/BOX 漂浮物材质对齐垃圾（深蓝低饱和、不透明观感、去亮蓝 rim）

## 一、目标目录
- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 只调材质参数；不动模型、脚本、预制体结构、shader 本体。

## 二、背景（已摸底，直接采信）
上一轮接入的两个 3D 漂浮物：
- `Assets/Resources/Environment/AdFloat/TV.prefab`（试用电视）
- `Assets/Resources/Environment/AdFloat/Box.prefab`（奖励箱）

对应材质：
- `Assets/Resources/Materials/AdFloat/M_TV_lambert1.mat`
- `Assets/Resources/Materials/AdFloat/M_Box_lambert1.mat`

当前问题（实机截图可见）：材质底读了 FBX 内嵌中性灰 `0.735`，边缘光用了亮蓝白（`_FresnelColor 0.7/0.92/1`、`_MidColor 0.55/0.75/0.9`），`_FresnelIntensity 1.1`、`_Glow 0.22` 偏高，导致模型发白、发亮、偏通透，与垃圾漂浮物不统一。

## 三、基准：垃圾现有材质口径（对齐到这套）
参照垃圾材质 `Assets/Resources/Materials/Trash/M_Bag.mat`（shader `SleepBug/TrashUnlit`），参数基准：
- `_BaseColor` = `(0.19607843, 0.2901961, 0.5137255, 1)`（深蓝低饱和）
- `_FresnelColor` = `(0.2264151, 0.2264151, 0.2264151, 1)`（暗灰，不要亮蓝白）
- `_MidColor` = `(0.26415092, 0.26415092, 0.26415092, 1)`（暗灰）
- `_FresnelIntensity` = `0.75`
- `_FresnelPower` = `2.8`
- `_Glow` = `0.12`
- `_Wrap` = `0.55`
- `_Alpha` = `1`（顶满，不透明观感）
- `_AlphaClip` = `0`
- `_Cutoff` = `0.519`

## 四、要做的改动
1. 两个 AdFloat 材质 shader 保持 `SleepBug/TrashUnlit`，**不要换成 Opaque/Unlit 或其它 shader**。
2. 把两个材质的颜色与边缘光参数对齐第三节垃圾基准：
   - `_BaseColor` 照搬垃圾深蓝；
   - `_FresnelColor` / `_MidColor` 去掉亮蓝白，改为垃圾暗灰口径；
   - `_FresnelIntensity`、`_Glow` 压到垃圾偏弱区间（基准 0.75 / 0.12），消除当前 1.1 / 0.22 的亮边通透感；
   - `_Alpha=1`、`_AlphaClip=0`，保证不透明观感；`_Wrap`、`_FresnelPower`、`_Cutoff` 对齐基准。
3. TV 与 BOX 用同一套深蓝低饱和口径（两者同色，不做各自固有色保留）。
4. 改完在 Unity 内保存材质，确认两个预制体的 Renderer 材质引用有效、无丢失材质、无贴图。

## 五、允许改动的文件（不要越界）
修改：
- `Assets/Resources/Materials/AdFloat/M_TV_lambert1.mat`（+ `.meta` 如需）
- `Assets/Resources/Materials/AdFloat/M_Box_lambert1.mat`（+ `.meta` 如需）
- `Docs/工程工作记录.md`（追加本次记录）

## 六、明确不做（边界）
- 不改 `Assets/Shaders/TrashUnlit.shader` 本体（队列/混合/透明度逻辑保持原样）。
- 不改 FBX 模型、不改预制体网格/缩放/轴心、不改任何 C# 脚本、不改开奖概率与广告链路。
- 不新增材质文件、不复制垃圾 .mat 进 AdFloat；不换 Opaque shader。
- 不动其它垃圾/水母/小虾材质；不进 Play、不截图、不做观感验收（由用户实机验收）。
- 不提交 git、不打包。

## 七、验收标准
1. 编译 `dotnet build Assembly-CSharp.csproj --no-incremental -v:m -nologo` 0 error；存量豁免 warning（`TideWellPreview.cs` CS0649×7、`WxEditor` CS0414×1）不得新增。
2. 两个材质 shader = `SleepBug/TrashUnlit`；`_BaseColor` 为垃圾深蓝；`_FresnelColor`/`_MidColor` 非亮蓝白；`_Alpha=1`；Fresnel/Glow 落在垃圾偏弱区间。
3. `Resources.Load("Environment/AdFloat/TV")` / `(".../Box")` 正常，材质已赋、无碰撞体、无贴图引用。
4. 在 `Docs/工程工作记录.md` 追加一条：日期 + 主题 + 涉及文件 + 要点 + 验证状态（编译 0 error、存量 warning 清单、待实机验收项）。
5. 简报写清改了什么、落在哪些路径、可否回滚；未通过项贴原始报错。
