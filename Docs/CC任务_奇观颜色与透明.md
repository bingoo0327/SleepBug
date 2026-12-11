# CC 任务：奇观剪影基色改深蓝黑 + 透明 0.75（整套 79 个 B 材质）

## 背景
奇观（Wonder）B 方案剪影材质当前基色统一为深灰 `#1F1F1F`（r=g=b=0.121569，a=1），`_Opacity=1`（完全不透明）。
现按用户在编辑器拾色器里选定的目标：基色改深蓝黑 `#0A0A1E`（RGB 10/10/30），并增加一点透明，整体不透明度 `_Opacity=0.75`（对应拾色器 A190）。

## 工程根
`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`

## 允许改的文件（仅限以下两类）

### 1. 编辑器生成脚本 `Assets/Editor/WonderFadeB.cs`
保证以后重新生成材质球时颜色/透明与本次一致：
- `BaseColor` 常量（当前 `new Color(0.121569f, 0.121569f, 0.121569f, 1f)`）改为：
  - r = 10/255 ≈ `0.039216f`，g = 10/255 ≈ `0.039216f`，b = 30/255 ≈ `0.117647f`，a = `1f`
  - 即 `new Color(0.039216f, 0.039216f, 0.117647f, 1f)`
- `CreateOrUpdateMaterial` 内 `mat.SetFloat("_Opacity", 1f)` 改为 `0.75f`（建议抽成 `const float Opacity = 0.75f;` 与 BaseColor 并列，注释标明对应拾色器 A190）。
- 注释里凡提到旧基色值的，同步更新。

### 2. 现有 79 个 B 材质 `Assets/Art/Wonders2D/Materials/B/M_wonder_*_B.mat`
逐个批量写回（YAML 文本直改，保持 Unity 序列化格式）：
- `_BaseColor: {r: 0.039216, g: 0.039216, b: 0.117647, a: 1}`
- `- _Opacity: 0.75`
- `_BaseColor.a` 必须保持 `1`，透明只走 `_Opacity` 通道（与 `WonderSilhouetteField.ReadOpacity/WriteOpacity` 主通道一致；脚本渐入只读写 `_Opacity`，不覆写 `_BaseColor.a`）。

## 严禁改动
- `Assets/Art/Wonders2D/Materials/`（非 B 目录）下的原材质 `M_wonder_*.mat`：只读复用，不动。
- WonderFade.shader 着色器、`WonderSilhouetteField.cs` 渐入逻辑、Prefab、贴图、Ramp 一律不动。
- 每个 mat 其余字段保持原样：`_AlphaCut 0.025`、`_FadeStart 0`、`_FadeEnd 1`、`_FadePower 1`、`_SrcBlend 5`、`_DstBlend 10`、`_ZWrite 0`、`_Cull 0`、renderQueue 2450、两张贴图 GUID 都不得改。
- 不顺手重构、不调整无关材质或 UI 图标。

## 验收标准（缺一项不算完成）
1. 先全量扫描 B 目录：报告材质总数（应为 79）；逐个核对是否还有基色/Opacity 非统一的存量例外，一并改齐。
2. 改完抽样回读 ≥5 个 mat，确认 rgb=0A0A1E、a=1、Opacity=0.75，其余字段未变。
3. 编译 `Assembly-CSharp.csproj`：0 error CS；存量 warning 豁免（TideWellPreview.cs CS0162/CS0414×3/CS0649×7、WxEditor CS0414×1），不得新增 warning。
4. 在 `Docs/工程工作记录.md` 追加一条：日期（2026-12-10）+ 主题（奇观剪影基色改深蓝黑+透明0.75）+ 涉及文件 + 要点 + 验证状态（编译 0 error、抽样回读结果）。
5. 不提交 git、不进 Play 截图、不改调试面板宏；UI/真机观感由用户自行验收。

## 回滚说明
79 个 mat 与 WonderFadeB.cs 的旧值为 `#1F1F1F / Opacity 1`；如需回滚，按上述旧值写回即可。
