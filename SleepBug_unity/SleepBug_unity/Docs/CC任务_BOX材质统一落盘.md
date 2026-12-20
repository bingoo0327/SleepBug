# CC 任务：BOX 材质统一到 TV 同款不透明球，并确保落盘

## 一、目标目录
- 工程根：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
- 只改 `M_Box_lambert1.mat` 一个材质文件；不改预制体、模型、脚本、广告位、其它材质。

## 二、根因（已核对落盘文件，直接采信）
现场两个问题：① 材质球不统一；② BOX 仍透。
- TV 材质 `Assets/Resources/Materials/AdFloat/M_TV_lambert1.mat` 落盘已是正确的 `SleepBug/CharacterGlow`（GUID `b4e8a1c07d3f5e9a2c6d8f0b1e3a5c7d`），Opaque、发光/边缘光关闭、深蓝纯色。
- BOX 材质 `Assets/Resources/Materials/AdFloat/M_Box_lambert1.mat` **落盘仍是 `SleepBug/TrashUnlit`（GUID `f8a2c1d4e5b64789a0c1d2e3f4a5b6c7`）**。该 shader 是透明通道：`Queue=Transparent`、`RenderType=Transparent`、`ZWrite Off`、`Blend One OneMinusSrcAlpha`，所以实机仍透。
- 上一轮通过 Unity 桥接的改动只停在编辑器内存态，没写进 .mat 文件。**本次必须直接编辑 .mat 的 YAML 文本，并在改完后回读文件核对落盘结果。**

## 三、要做的改动（以 TV mat 为模板，逐字段对齐）

把 `Assets/Resources/Materials/AdFloat/M_Box_lambert1.mat` 改成与 `M_TV_lambert1.mat` 完全一致的 CharacterGlow Opaque 配置：

1. `m_Shader` 改为 GUID `b4e8a1c07d3f5e9a2c6d8f0b1e3a5c7d`（SleepBug/CharacterGlow）。
2. `m_CustomRenderQueue: 2000`；`stringTagMap: RenderType: Opaque`。
3. `m_Floats` 仅保留：
   - `_BloomCarry: 0.85`
   - `_EmissionIntensity: 0`
   - `_FresnelIntensity: 0`
   - `_FresnelPower: 5`
4. `m_Colors`：
   - `_BaseColor: {r: 0.19607843, g: 0.2901961, b: 0.5137255, a: 1}`（深蓝低饱和）
   - `_EmissionColor: {r: 0.28, g: 0.34, b: 0.44, a: 1}`
   - `_FresnelColor: {r: 0.28, g: 0.34, b: 0.44, a: 1}`
5. `m_TexEnvs` 的 `_BaseMap` 保持 `m_Texture: {fileID: 0}`（无贴图）。
6. **删除 TrashUnlit 残留字段**：`_Alpha`、`_AlphaClip`、`_Cutoff`、`_Glow`、`_Wrap`、`_MidColor`，这些在 CharacterGlow 下无效，不要留在文件里。

## 四、落盘核对（必做，不能只靠编辑器内存态）
改完后直接 Read / Grep 回读 `M_Box_lambert1.mat`，确认：
- `m_Shader` GUID = `b4e8a1c07d3f5e9a2c6d8f0b1e3a5c7d`；
- `RenderType: Opaque`、`m_CustomRenderQueue: 2000`；
- 文件中**不存在** `_Alpha`、`_AlphaClip`、`_Cutoff`、`_Glow`、`_Wrap`、`_MidColor`；
- 与 `M_TV_lambert1.mat` 字段集合一致。

## 五、明确不做（边界）
- 不改 `TV.prefab` / `Box.prefab`、FBX 模型、Mesh、任何 C# 脚本、广告位常量与调用方。
- 不动垃圾、角色、奇观、水母/小虾等现有材质；不新增材质文件。
- 不进 Play、不截图、不提交 git、不打包。

## 六、验收标准
1. `dotnet build Assembly-CSharp.csproj --no-incremental -v:m -nologo` 0 error；存量豁免 warning（`TideWellPreview.cs` CS0649×7、`WxEditor` CS0414×1）不得新增。
2. 回读 `M_Box_lambert1.mat` 满足第四节全部核对项；TV/BOX 两材质 shader 与字段一致。
3. 在 `Docs/工程工作记录.md` 追加一条：日期 + 主题 + 涉及文件 + 要点 + 落盘核对结果（shader guid、Opaque、残留字段已清）+ 编译状态 + 待实机验收项。
4. 简报写清改了什么、落盘核对结果；未通过项贴原始文件内容/报错。
