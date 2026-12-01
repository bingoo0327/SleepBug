# 15 · URP 渲染配置与坑位清单

> Unity 2022.3.62f3 · URP 14.0.12
> 版本 v1.0（2026-09-05）
> 适用范围：《深海助眠》水母上浮（深海 · 半透明发光主体 · 粒子环境）

---

## 零、结论先行

| 问题 | 结论 |
|---|---|
| **URP 选得对吗？** | ✅ **对，而且是唯一正确解**。Built-in 在 Unity 2022 已停止演进且微信小游戏适配差；HDRP 在移动端/微信小游戏直接跑不动 |
| **会有问题吗？** | ⚠️ **会，有 3 个配置问题 + 4 个硬限制**，全部可解，但必须提前处理，否则美术效果直接崩 |
| **要不要换管线？** | ❌ **不换**。本作的需求（半透明发光水母 + 指数雾 + Bloom + 粒子）恰好是 URP 最容易翻车的组合，但全部有替代方案 |
| **最致命的坑** | 🔴 **VFX Graph 在 WebGL / 微信小游戏完全不可用**——海雪、气泡、光柱不能用 VFX Graph 做 |

---

## 一、当前工程实测配置（2026-09-05 扫描）

### 1.1 管线与版本

| 项 | 实测值 | 评价 |
|---|---|---|
| Unity 版本 | `2022.3.62f3` | ✅ LTS |
| `com.unity.render-pipelines.universal` | `14.0.12` | ✅ 与 2022.3 匹配 |
| `com.unity.shadergraph` | `14.0.12`（URP 传递依赖，未显式写入 manifest） | ✅ 可用，Package Manager 里可能不显示，不影响使用 |
| Graphics 默认管线 | guid `7b7fd912...` = **URP-HighFidelity** | ⚠️ 见问题 B |

### 1.2 三档 URP Asset 参数对照

| 参数 | Performant | **Balanced（移动端/微信在用）** | HighFidelity（PC 在用） |
|---|---|---|---|
| HDR | **0（关）** ⚠️ | **1（开）** ✅ | 1 ✅ |
| MSAA | 1 | 1 | **4（高）** |
| 深度贴图 `m_RequireDepthTexture` | **0** 🔴 | **0** 🔴 | **0** 🔴 |
| 不透明贴图 `m_RequireOpaqueTexture` | 0 | 0 | 0 |
| 主光阴影 | 关 | 开（1024） | 开（4 cascade） |
| 附加光 | **关** | 开（上限 2） | 开 |
| 软阴影 | 关 | 开 | 开 |
| 色彩分级 LUT | 16 | 32 | 32 |
| Render Scale | 1.0 | 1.0 | 1.0 |
| Renderer Features | 空 | 空 | 空 |
| Native RenderPass | 0 | 0 | 0 |

### 1.3 各平台实际生效的档位

```
QualitySettings:
  m_CurrentQuality : 2        ← Editor 里跑 HighFidelity
  Standalone       : 2        ← PC / Steam  → HighFidelity
  Android          : 1        ← 安卓        → Balanced
  iPhone           : 1        ← iOS         → Balanced
  WebGL            : 1        ← 微信小游戏   → Balanced
```

> ⚠️ `GraphicsSettings.m_CustomRenderPipeline` 绑的是 **HighFidelity**，这是"兜底默认值"。
> 只要 Quality 档位里有显式绑定（目前都有），不会生效；但**一旦新增平台或未覆盖的设备，会掉进 HighFidelity**，性能雪崩。

---

## 二、🔴 三个必须立刻修的配置问题

### 问题 A：深度贴图全局关闭（P0，致命）

```
三份 URP Asset 全部：m_RequireDepthTexture: 0
```

**后果链**：

| 受影响项 | 表现 | 对本项目的影响 |
|---|---|---|
| **软粒子（Soft Particles）** | 粒子与几何体交界出现**硬边切割** | 🔴 海雪穿过水母/礁石时像贴纸，深海氛围全毁 |
| **Shader Graph `Scene Depth` 节点** | 采样不到深度，返回 0 | 🔴 自定义水母 Shader 的深度渐变/Fresnel 深度淡出失效 |
| **深度雾 / 高度雾** | 无法按深度混合 | 🔴 深海"越深越看不见"的层次感做不出来 |
| **DOF（景深）** | 完全不工作 | 🟡 本作文档已决定关 DOF，影响小 |

**修复**：Inspector 路径与 yaml 字段

```
Project Settings → Quality → 选中每档 → Rendering → URP Asset → 双击打开
  → Lighting 或 Rendering 区段 → ☑ Depth Texture
```

yaml：三个文件里各改一处
```yaml
m_RequireDepthTexture: 0   →   1
```

| 平台 | 建议 |
|---|---|
| PC / Steam（HighFidelity） | ✅ **开**，性能无压力 |
| 移动端 / 微信（Balanced） | ✅ **开**（本作刚需，无法省） |
| 低端兜底（Performant） | ⚠️ **权衡**：若目标机极差可关，但必须同时关软粒子，接受硬边 |

> **代价**：开启后会多一个 Depth Prepass（或 Depth Copy），移动端约 0.3~0.8 ms。
> 对本作是**必付的代价**——不付就没有深海感。

---

### 问题 B：默认管线绑在 HighFidelity（P0）

```
ProjectSettings/GraphicsSettings.asset
  m_CustomRenderPipeline: { guid: 7b7fd9122c28c4d15b667c7040e3b3fd }  ← HighFidelity
```

**风险**：新增平台、WebGL 模板切换、或 Quality 档位被重置时，会掉进 HighFidelity
（HDR + 高 MSAA + 4 级阴影 cascade + 32 LUT），**移动端帧率直接砍半**。

**修复**：
```
Edit → Project Settings → Graphics
  → Scriptable Render Pipeline Settings
  → 改为 URP-Balanced
```

---

### 问题 C：Performant 档 HDR 关闭（P1）

```
URP-Performant.asset:  m_SupportsHDR: 0
```

**后果**：本作视觉命脉是 **Bloom（水母发光/光柱/浮游生物）**。
LDR 下所有像素亮度被 clamp 到 1.0，**Bloom 阈值（0.85）几乎抓不到任何东西 → 光晕消失**，
画面会变成"塑料水母 + 死黑背景"。

> 当前 Balanced / HighFidelity 都是 HDR 开，所以**现在还没爆**。
> 但一旦为了低端机兜底切到 Performant，视觉直接崩。

**修复**：
```yaml
m_SupportsHDR: 0   →   1
m_HDRColorBufferPrecision: 0    # 0 = R11G11B10（推荐，省带宽；1 = R16G16B16A16）
```

**HDR 精度选型**：

| 选项 | 带宽 | 建议 |
|---|---|---|
| `R11G11B10`（值 = 0） | 低 | ✅ **移动端/微信选这个**，无 Alpha 但够用 |
| `R16G16B16A16`（值 = 1） | 高 1.6× | PC 可选，移动端别用 |

---

## 三、🔴 四个 URP 硬限制（会改变你的美术方案）

### 限制 1：VFX Graph 在 WebGL / 微信小游戏不可用（最致命）

| 项 | 说明 |
|---|---|
| 现象 | VFX Graph 依赖 Compute Shader，**WebGL 不支持 Compute Shader**（WebGL2 也不支持） |
| 后果 | 海雪、气泡、光柱、浮游生物**全部不能用 VFX Graph** |
| 排查 | 微信小游戏上 VFX 表现为**完全不显示**，Editor 里正常 → 极难定位 |

**替代方案（三选一）**：

| 方案 | 适用 | 说明 |
|---|---|---|
| **A. 内置 Particle System + GPU Instancing** ⭐ | 海雪 800 点、气泡 | 用 `Renderer` 切 Instanced Mesh，最稳 |
| **B. `Graphics.DrawMeshInstanced` / `DrawMeshInstancedIndirect`** | 大量同构点（海雪） | 一次 DrawCall 画 1023 个，性能最好 |
| **C. 全屏后处理 shader** | 漂浮尘埃的整体扰动 | 用屏幕空间噪声 UV 扰动，零几何体开销 |

> ⚠️ **这条要写进给别的 AI 的开工文档里**，否则它大概率第一反应就是"用 VFX Graph 做海雪"。

---

### 限制 2：URP 没有体积光 / 体积雾

| 想要的效果 | URP 支持 | 替代方案 |
|---|---|---|
| 上方射下的**光柱**（第 4 深度带情绪爆点） | ❌ 无内置 | ✅ **5~8 个 Additive 半透明面片 + 噪声 UV 动画**（文档 13 已采用，正确） |
| **体积雾** | ❌ 无 | ✅ 内置 Exponential 雾 + 分层半透明面片补足 |
| **God Ray / 径向模糊** | ❌ 无内置 | ✅ 自定义 Renderer Feature（径向模糊全屏 pass） |

> **不要装体积光插件**（如 Aura / Volumetric Fog）：要么不支持 WebGL，要么性能在移动端爆炸。
> 面片假造在深海这种"雾很浓、光很散"的场景里效果反而更好，且零性能负担。

---

### 限制 3：自定义 Shader Graph 不吃 URP 内置雾

**现象**：URP 的雾是内置在 Lit / SimpleLit / Particles 着色器里的。
**自建 Shader Graph 默认完全不受雾影响** → 水母会"浮在雾外面"，跟背景割裂，非常出戏。

**修复**：Shader Graph 里必须手动接 Fog

```
[Fog Node]  (URP → Input → Fog)
   ├─ Fog Color  ─┐
   └─ Fog Factor ─┴─→ [Lerp] → Base Color
                       └→ (可选) Alpha 也乘 Fog Factor

关键设置：
  Graph Inspector → Graph Settings
    ☑ Fog                      ← 必须勾
    ☑ Alpha Clipping（按需）
```

> 水母是半透明物体，建议：**Base Color 混雾色，Alpha 也乘 `(1 - FogFactor)`**，
> 这样深处的水母会自然"溶进"背景里。

---

### 限制 4：半透明排序（水母自穿插）

**现象**：水母伞盖 + 触手都是 `ZWrite Off` 的半透明。
URP 透明队列按 **RenderQueue → 距离相机远近** 排序，
**同一 Mesh 内部的三角面不排序** → 伞盖和触手会随机前后翻转，出现闪烁/穿插。

**三种解法（按推荐度）**：

| 方案 | 做法 | 评价 |
|---|---|---|
| **A. 拆 Mesh + 手动 RenderQueue** ⭐ | 伞盖 `Queue=3000`、触手 `Queue=3001`，各自独立 Mesh | 最稳，且能让触手始终在伞盖后面 |
| **B. Dithered Alpha（抖动透明）** | `ZWrite On` + `Alpha Clip` + 抖动图案 | 排序问题彻底消失，但近看有颗粒感（lowpoly 深海反而合适） |
| **C. 双 Pass（PrePass 写深度）** | 第一个 Pass 只写深度不写颜色，第二个 Pass 正常渲染 | 开销翻倍，不推荐移动端 |

> **推荐 A**：把 `MoonJelly_An01.fbx` 的伞盖/触手在建模软件里拆成两个 Mesh（或 Unity 里用 Mesh 拆分脚本），
> 分别挂材质、设 RenderQueue。

---

## 四、微信小游戏平台的三个额外雷（URP 特有）

### 雷 1：后处理每个 Pass 都是全屏，WASM 上很贵

| 后处理 | PC | 微信小游戏建议 |
|---|---|---|
| **Bloom** | ✅ 保留 | ✅ **保留**（视觉命脉），但降为**半分辨率** |
| **Vignette** | ✅ 保留 | ✅ 保留（极便宜，且深海氛围刚需） |
| **Color Grading** | ✅ 保留 | ❌ **砍掉**（32 LUT 生成 + 采样在 WASM 上很贵），改用材质直出色调 |
| **Motion Blur** | 🟡 0.15 | ❌ **砍掉**（WASM 上性价比极低） |
| **DOF** | ❌ 已关 | ❌ 保持关闭 |
| **Film Grain** | — | ❌ 不要用 |

### 雷 2：SRP Batcher 在 WebGL 上收益有限

URP 的 SRP Batcher 在 WebGL/WASM 上的提升远不如原生平台（WASM 的 uniform buffer 更新开销大）。

**对策**：
- 海雪/气泡用 **GPU Instancing**（`DrawMeshInstanced`），不要靠 SRP Batcher
- 材质数量控制在 **≤ 12 个**
- 所有环境物件共用 2~3 个材质（靠顶点色/Instanced 属性区分颜色）

### 雷 3：Shader Variant 爆炸（构建时长 + 包体）

URP 的默认着色器变体数万级，微信构建会拖到 20~40 分钟。

**对策**：

```
Project Settings → Graphics → Shader Stripping
   ☑ Strip Unused Variants（默认开）
   → 确保 Instancing Variants 设为 Strip Unused（不需要就不留）

URP Global Settings（Assets/Settings 同级，若无则新建）
   → 关闭：Terrain Holes、Decal、Screen Space Shadows、Render Graph（14 无）

自建 Shader Graph 时：
   → Graph Settings 里关掉不需要的：Shadow Casting、Receive Shadows、
     Motion Vectors、Alpha Clipping（若不用）
   → 每个 Keyword 都要问一句"真的需要吗"
```

---

## 五、《深海助眠》推荐 URP 配置（直接抄）

### 5.1 三档配置表

| 参数 | PC / Steam | 移动端 / 微信 | 低端兜底 | 理由 |
|---|---|---|---|---|
| **HDR** | ✅ 开 | ✅ 开 | ✅ 开 | 🔴 Bloom 依赖，绝不能关 |
| **HDR 精度** | R16G16B16A16 | **R11G11B10** | R11G11B10 | 移动端省带宽 |
| **Depth Texture** | ✅ 开 | ✅ 开 | ⚠️ 视机型 | 软粒子 + 深度雾刚需 |
| **Opaque Texture** | ❌ 关 | ❌ 关 | ❌ 关 | 本作不用折射，开了白付 copy 开销 |
| **MSAA** | 4× | **关（用 FXAA 或 RenderScale）** | 关 | 移动端 MSAA 带宽太贵 |
| **Render Scale** | 1.0 | **0.85~1.0** | 0.7 | 降分辨率比降后处理划算 |
| **主光阴影** | 开（2048） | **关** | 关 | 深海几乎无直射光，阴影没意义 |
| **附加光** | 开（4） | **关** | 关 | 水母发光走 Emission + Bloom，不用真光源 |
| **软阴影** | 开 | 关 | 关 | 同上 |
| **Color Grading LUT** | 32 | **16** | 16 | 或直接砍掉 |
| **Renderer Features** | 无 | 无 | 无 | 光柱走面片，不需要自定义 Feature |
| **Native RenderPass** | — | ✅ **建议开** | ✅ 开 | 移动端 tile-based GPU 上显著省带宽 |

> **Native RenderPass 说明**：`m_UseNativeRenderPass: 1` 在移动端（Vulkan/Metal/GLES3）可减少
> render target 的读写回传，深海这种"全屏雾 + 全屏后处理"场景收益明显。
> 当前三档都是 0，建议移动端档改为 1。

### 5.2 深海专属：雾与后处理

```
Lighting → Scene → Other Settings
  ☑ Fog
  Mode           : Exponential
  Fog Color      : 由 DepthZone 脚本动态驱动（见文档 02）
  Density        : 0.02 ~ 0.12（由深度带驱动，越深越浓）

Volume Profile（Global Volume）
  Bloom      : Threshold 0.85 / Intensity 0.8~1.8（深带更强）/ 半分辨率
  Vignette   : Intensity 0.35 / Smoothness 0.4
  Color Adjustments : Post Exposure 由深度带驱动（-2.0 深渊 → +0.3 水面）
  ❌ 不加 Motion Blur / DOF / Film Grain / Chromatic Aberration
```

---

## 六、验收清单（交给 AI 前逐条确认）

- [ ] 三份 URP Asset 的 `m_RequireDepthTexture` 至少 Balanced 档已改为 `1`
- [ ] `GraphicsSettings.m_CustomRenderPipeline` 已改为 URP-Balanced
- [ ] `URP-Performant.asset` 的 `m_SupportsHDR` 已改为 `1`
- [ ] **项目内零 VFX Graph 资源**（海雪/气泡/光柱全部用 Particle System 或 DrawMeshInstanced）
- [ ] 水母 Shader Graph 已勾选 `Fog` 且接了 `Fog Node`
- [ ] 水母伞盖/触手已拆 Mesh + RenderQueue 3000/3001
- [ ] 场景内无 PointLight/SpotLight（发光全靠 Emission + Bloom）
- [ ] 材质总数 ≤ 12
- [ ] Graphics → Shader Stripping → Strip Unused Variants 已开
- [ ] 微信构建下 Bloom 为半分辨率、Color Grading 已移除

---

## 七、一句话给别的 AI

> 本作**必须用 URP 14.0.12**，但：
> **① 禁止使用 VFX Graph（WebGL 不支持）；② 禁止使用 PointLight 做发光（走 Emission+Bloom）；
> ③ 自定义 Shader Graph 必须手动接 Fog 节点；④ 半透明主体必须拆 Mesh + 手动 RenderQueue。**
> 违反任意一条，微信小游戏上都会出现"Editor 里正常、真机全黑/全崩"的问题。

---

## 变更记录

| 日期 | 版本 | 内容 |
|---|---|---|
| 2026-09-05 | v1.0 | 基于工程实测（URP 14.0.12 / 三档配置 / 平台绑定）建立 |
