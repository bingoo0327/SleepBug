# CC 任务：图鉴生物图标 → 幻彩闪卡片（材质遮罩 + 流光）

## 背景（只读，不用改）
图鉴（MorphShopPanel）生物行的图标当前是 `Image` + Sprite（`Resources/UI/Codex/T_CodexBio_*`）。
要改成：同一块 UI quad，改挂自定义材质；材质的 alpha 来自一张黑白线稿图（白＝有墨、黑＝镂空），
颜色不再写死在图里，而是材质参数驱动，带"紫蓝 / 紫红"可调的流光、扫光、外发光和投影。

## 工程与环境
- Unity 工程：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`（Unity 2022.3.62f3，URP，Linear）
- 目标平台含微信小游戏（WebGL），shader 必须能在 GLES2/3 编译，禁止 texture2D array、禁止非常量循环、禁止依赖 compute。
- 微信会裁掉未被 Resources 材质引用的 Shader，因此材质会放在 `Assets/Resources/Materials/`（由主 Agent 创建，你不用创建 .mat）。

## 允许改动的文件（严格限定，其余一律不动）
1. 新建 `Assets/Shaders/CodexHoloCard.shader`
2. 修改 `Assets/Scripts/Core/SleepBugShaders.cs`
3. 修改 `Assets/Scripts/View/MorphShopPanel.cs`
4. 修改 `Assets/Scripts/View/MorphShopListRowView.cs`
5. 追加 `Docs/工程工作记录.md` 一条记录

**不许**：改 UGUI 布局/尺寸/字体/文案；改 controller、Prefab、场景；重命名或删除任何资源；改 `.meta`；动 Art/ 下任何文件。

## 一、Shader：`Shader "SleepBug/CodexHoloCard"`

### 必须满足
- URP Unlit 风格，Tag `"RenderPipeline"="UniversalPipeline"`、`"Queue"="Transparent"`、`"RenderType"="Transparent"`、`"IgnoreProjector"="True"`，Pass LightMode `SRPDefaultUnlit`
- `ZWrite Off`、`ZTest LEqual`、`Cull Off`、`Blend SrcAlpha OneMinusSrcAlpha`、`#pragma target 3.0`
- 顶点输入：`POSITION`、`COLOR`、`TEXCOORD0`（UGUI 提供）
- **必须支持 RectMask2D 裁剪**（图鉴列表在 ScrollRect + RectMask2D 里，不做裁剪会溢出到相邻行）：
  - 声明 `_ClipRect` 属性，`#pragma multi_compile_local __ UNITY_UI_CLIP_RECT`
  - 顶点把 `v.vertex` 原样输出为 `worldPosition`（UGUI 的 canvas 局部空间），frag 里 `a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect)`
  - 优先 `#include "UnityUI.cginc"`；若该 include 在 URP 下报错，就删掉 include、内联实现：
    ```hlsl
    inline float UnityGet2DClipping(float2 position, float4 clipRect)
    {
        float2 inside = step(clipRect.xy, position.xy) * step(position.xy, clipRect.zw);
        return inside.x * inside.y;
    }
    ```
- 其它 include 只用 `Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl`，不要引 UnityCG.cginc

### 材质属性（名字必须与下表一字不差，主 Agent 会按这些名字写 .mat）
| 属性 | 类型 | 默认 |
|---|---|---|
| `_MaskTex` | 2D | white |
| `_ColorA` | Color | (0.55,0.75,1,1) |
| `_ColorB` | Color | (0.45,0.35,1,1) |
| `_ColorC` | Color | (0.85,0.60,1,1) |
| `_FlowAngle` | Range(-180,180) | 135 |
| `_FlowScale` | Range(0.2,8) | 2.2 |
| `_FlowSpeed` | Range(0,3) | 0.35 |
| `_Phase` | Range(0,1) | 0 |
| `_HueShift` | Range(-180,180) | 0 |
| `_HueSpeed` | Range(0,1) | 0.06 |
| `_Saturation` | Range(0,2) | 1 |
| `_SheenAngle` | Range(-180,180) | 45 |
| `_SheenWidth` | Range(0.02,0.6) | 0.22 |
| `_SheenIntensity` | Range(0,2) | 0.55 |
| `_SheenSpeed` | Range(0,2) | 0.55 |
| `_GlowColor` | Color | (0.6,0.85,1,1) |
| `_GlowRadius` | Range(0,0.08) | 0.02 |
| `_GlowIntensity` | Range(0,1) | 0.35 |
| `_ShadowColor` | Color | (0,0,0,0.55) |
| `_ShadowOffset` | Vector | (0.02,-0.03,0,0) |
| `_ShadowSoftness` | Range(0,0.15) | 0.03 |
| `_Alpha` | Range(0,1) | 1 |
| `_ClipRect` | Vector (HideInInspector) | (0,0,0,0) |

### 取样与合成
1. 遮罩：`half4 m = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uv);` 取亮度 `half maskA = saturate(m.r);`（图是白墨黑底，白=1）。
   顶点色 alpha 也要乘：`vertexA = i.color.a`。
2. 流光颜色：沿方向 `dir = (cos(rad(_FlowAngle)), sin(rad(_FlowAngle)))`，`t = frac(dot(uv-0.5, dir) * _FlowScale + _Time.y * _FlowSpeed + _Phase)`。
   三段色 `A→B→C→A` 循环（0=.A，0.33=.B，0.66=.C，1=.A），用两段 `lerp` 实现，不要用纹理 LUT。
3. 色相：`hue = _HueShift + _HueSpeed * _Time.y`，用 YIQ 近似做 hue 旋转（不引第三方库），再 `Saturation` 调整灰度，最后 clamp。
4. 扫光：`sdir` 同 2，`p = frac(_Time.y * _SheenSpeed) * 1.6 - 0.8`，`band = saturate(1 - abs(dot(uv-0.5,sdir) - p) / max(_SheenWidth,1e-3))`，`col += _SheenIntensity * band`（乘 maskA 后加，避免溢出到镂空里）。
5. 外发光：以 uv 为中心取 8 个方向的偏移采样（半径 `_GlowRadius`），取 max 得 `haloMask`，`halo = saturate(haloMask - maskA)`，`col += _GlowColor.rgb * halo * _GlowIntensity`，alpha 不加 halo 的实心，只在发光处 `a += halo * _GlowIntensity * 0.5`（保持柔和，别做成硬边）。
6. 投影：`sm = SAMPLE_TEXTURE2D(_MaskTex, sampler, uv + _ShadowOffset)`，再取 4 个 ±`_ShadowSoftness` 的偏移取平均，得 `shadowMask`。
7. 最终（阴影在字形背后，先字形后合成）：
   ```
   half a  = maskA * _Alpha * vertexA;
   half sa = shadowMask * _ShadowColor.a * _Alpha * vertexA;
   half outA = a + sa * (1 - a);
   half3 outC = (col * a + _ShadowColor.rgb * sa * (1 - a)) / max(outA, 1e-4);
   ```
   然后 `outA *= clipFactor`（RectMask2D），`clip(outA - 0.001)` 防止透明像素写入。
   注意：`col` 里已经包含 halo/sheen 的加色，合成时用 `col * a` 之外 halo 部分不要再乘 mask（halo 自身已在镂空外，a 为 0 会被吃掉），所以 halo 贡献单独按 `halo * _GlowIntensity` 直接加到 `outC` 上、并计入 `outA`。

> halo 与 outA 的具体系数你可以按上面思路微调，只要满足：镂空处不出现实心色块、边缘发光柔和、投影落在字形右下、整体不越出 quad。

## 二、`SleepBugShaders.cs`（追加，不改已有方法）
```csharp
/// <summary>图鉴幻彩闪卡材质：按生物 Id 取 Resources/Materials/M_CodexHolo_*。</summary>
public static Material CodexHolo(string formId)
{
    string key = CodexHoloKey(formId);
    return Make("Materials/M_CodexHolo_" + key, "SleepBug/CodexHoloCard");
}

public static string CodexHoloKey(string formId)
{
    switch (formId)
    {
        case "CannonJelly": return "Cannonball";
        case "CrownJelly":  return "Crown";
        case "ShuiMu":      return "ShuiMu";
        case "Zhangyu":     return "Zhangyu";
        case "Pangxie":     return "Pangxie";
        default:            return "Locked";
    }
}
```

## 三、`MorphShopListRowView.cs`
新增公开方法（放在 `BindBio` 后面即可）：
```csharp
/// <summary>生物行图标改为幻彩闪卡：白线稿当 alpha 遮罩，颜色由材质驱动。</summary>
public void ApplyHoloIcon(string formId, bool revealed)
{
    if (iconFace == null) return;
    var mat = SleepBugShaders.CodexHolo(formId);
    if (mat == null) return;                 // 取不到就保留原 Sprite 兜底
    iconFace.sprite = UiSlices.White();      // quad 用 1x1 白图，纹理由 _MaskTex 提供
    iconFace.preserveAspect = false;
    iconFace.material = mat;
    iconFace.color = revealed ? Color.white : new Color(0.86f, 0.90f, 0.96f, 1f);
    iconFace.raycastTarget = false;
}
```
不要改 `ApplyCommon`、`SetIconVisible` 的既有逻辑。

## 四、`MorphShopPanel.cs`
在 `AddMorphCard` 里 `row.BindBio(...)` 之后追加一行：
```csharp
row.ApplyHoloIcon(unlocked && owned ? form.Id : (unlocked ? form.Id : "Locked"), unlocked);
```
简化为：`row.ApplyHoloIcon(unlocked ? form.Id : "Locked", unlocked);`（`unlocked` 已含 owned 判断，直接用）。
`BindBio` 传 sprite 那段保持不变（作为材质缺失时的兜底）。

## 五、验收（必须逐条自检并写在汇报里）
1. Unity 编译 0 error（`Library/ScriptAssemblies/Assembly-CSharp.dll` 时间戳刷新）；Shader 无 import/编译报错（检查 `%LOCALAPPDATA%\Unity\Editor\Editor.log` 与 Console，出现 "Shader error" / "Compilation failed" 即失败）。
2. 不进入 Play 模式、不截图（用户在游戏内验收）。
3. 在 `Docs/工程工作记录.md` 追加一条：日期 2026-12-03、主题「图鉴图标改幻彩闪卡材质」、涉及文件、要点（遮罩/流光/投影/RectMask2D 裁剪）、验证状态（编译通过，未实机验收）。
4. 汇报里给出：新增/修改文件绝对路径、Shader 名称、贴图属性名清单，以及任何你偏离本文档的地方（必须显式说明，不许静默改方案）。
