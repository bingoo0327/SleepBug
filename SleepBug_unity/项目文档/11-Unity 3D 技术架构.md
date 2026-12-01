# 11 · Unity 3D 技术架构

> 替代 `07-技术架构与项目结构.md`（针对 3D 水母 + Unity 重写）
> 版本 v0.2（2026-09-04）

---

## 一、工程目录

```
 I:\NewWork2026\助眠游戏\
 └── SleepBug_unity/SleepBug_unity/                # Unity 工程根
     ├── Assets/
     │   ├── Art/                      # 美术源文件（FBX/原动画）。不进 Resources，避免打进微信主包
     │   │   ├── Characters/MoonJelly/
     │   │   │   ├── Source/           # MoonJelly_An01.fbx
     │   │   │   ├── Anim/             # Idle/Charge/up 的 FBX + 提取后的 .anim
     │   │   │   └── Animators/        # MoonJelly.controller
     │   │   ├── Environment/          # 礁石等源文件
     │   │   └── VFX/
     │   ├── Resources/                # 运行时正式资源（Resources.Load）
     │   │   ├── Characters/MoonJelly/
     │   │   │   ├── Prefabs/          # MoonJelly.prefab ★运行时只用这一份
     │   │   │   └── Materials/
     │   │   ├── Environment/
     │   │   │   ├── Trash/
     │   │   │   └── Rocks/
     │   │   ├── VFX/
     │   │   ├── UI/
     │   │   └── Audio/
     │   │       ├── Sfx/              # 轻量点击/收集；禁止塞大文件
     │   │       └── Amb/              # 短循环环境音
     │   ├── Scripts/
     │   ├── Scenes/
     │   ├── Settings/                 # URP
     │   └── Shaders/
     ├── ProjectSettings/
     └── Packages/manifest.json
```

> **分层**：Maya 源 → `Assets/Art/...`；进游戏的 Prefab / 材质 / 轻量音频 → `Assets/Resources/...`。  
> **禁止**把 FBX 或大音频放进 `Resources`（微信主包 4MB）。  
> 菜单：`SleepBug → 整理资源目录`。

---

## 二、分层职责（C# 版）

| 层 | 职责 | 依赖 | 禁止 |
|---|---|---|---|
| **Config** | ScriptableObject 配置（数值表、形态表、时段表） | 无 | 禁止逻辑代码 |
| **Util** | 静态工具类（数学、随机、时间、对象池） | 无 | 禁止 import 其他层 |
| **Model** | POCO 数据类 + SaveSystem + 校验 | Config, Util | 禁止继承 MonoBehaviour |
| **Core** | 单例 Manager（GameManager、AudioManager、SaveManager） | Model, Config | 禁止直接拖 GameObject 引用 |
| **View** | MonoBehaviour 组件，表现层 | Core, Model, Config | 禁止写业务规则 |
| **Platform** | 平台抽象（IAP、广告、网络、分享） | 无 | 禁止平台特定代码外漏 |
| **GameBootstrap** | 启动入口、初始化顺序、生命周期 | 全部 | — |

> **依赖方向单向**：`View → Core → Model → Config`，`Util/Platform` 为横切。

---

## 三、核心管理器（Core）

| 类 | 职责 | 关键接口 |
|---|---|---|
| `GameManager` | 全局状态机（BOOT / IDLE / RESTING / SLEEP） | `SetState()`, `On()` |
| `DriftSystem` | 水母漂移：点击脉冲 + 自动漂移 | `OnClick()`, `Update(dt)`, `DepthM` |
| `BreathSystem` | 呼吸节拍周期与脉冲判定 | `GetPhase()`, `IsPulse()` |
| `JellyFactory` | 程序化生成水母 mesh + 应用形态 | `Spawn(morphId)` |
| `EnvironmentSystem` | 水下环境：礁石、漂浮物、雾 | `Update(depth)`, `Recycle()` |
| `TimeSystem` | 深度→夜色映射、时段插值 | `SamplePhase()`, `GetNightFactor()` |
| `AudioManager` | 三层 BGM + SFX + 淡变 | `PlayMelody()`, `FadeTo()`, `PlaySfx()` |
| `SaveManager` | JSON 存档、迁移、校验、防倒退 | `Load()`, `Save()`, `Settle()` |
| `OfflineSystem` | 离线收益结算 | `Settle()` |
| `ShopService` | 购买、解锁、切换 | `Buy()`, `Equip()` |
| `AdService` | 激励视频、频控、静默时段 | `ShowRewarded()`, `CanShow()` |
| `PlatformService` | IAP / 广告 / 分享的平台分发 | `Buy()`, `ShowAd()`, `Share()` |
| `SleepModeSystem` | 睡眠计时、渐暗渐静 | `Start(min)`, `Stop()` |

---

## 四、3D 水母渲染（Jelly3D 系统）

### 4.1 程序化低面数水母

```
 JellyFactory.Spawn(morphId)
       │
       ├── 读取 JellyMorphs[morphId]（ScriptableObject）
       │     ├── bellWidth, bellHeight
       │     ├── tentacles: TentacleSpec[]
       │     │     ├── knotOffsets (3D)
       │     │     ├── sampleCount
       │     │     ├── radiusRoot / radiusTip
       │     │     └── draw: 'beads' | 'ribbon'
       │     └── color, opacity
       │
       ├── buildBell() → 半球网格（UV 球上半部，60~120 三角形）
       │
       ├── for each tentacle:
       │     ├── 沿 3D 样条（Spline3D）采样 14 点
       │     ├── 生成管状网格（沿法线方向挤出一个圆环）
       │     └── 计算 taper（radiusRoot → radiusTip）
       │
       └── attach to GameObject (MeshRenderer + MeshFilter + URP/Lit 材质)
```

### 4.2 Spline3D 工具（复用 Cocos 的零 GC Catmull-Rom）

```csharp
public class Spline3D {
    public Vector3[] knots;     // 控制点（预分配）
    public Vector3[] samples;   // 采样输出（预分配）

    public void SetKnot(int i, Vector3 p) { knots[i] = p; }
    public Vector3[] Sample(int count);   // Catmull-Rom，零 GC
}
```

> 系数与 Unity 内置 `AnimationCurve` + `Mathf.Lerp` 一致；用于 3D 触手沿样条变形的管状网格。
> 直接从 Cocos `Spline3D.ts` 算法移植（C# 版）。

### 4.3 形态配置（ScriptableObject）

```csharp
[CreateAssetMenu(menuName = "Jelly/Morph")]
public class JellyMorph : ScriptableObject {
    public string id;
    public float bellWidth, bellHeight;
    public Color baseColor, tipColor;
    public TentacleSpec[] tentacles;
}

[Serializable]
public struct TentacleSpec {
    public Vector3[] knotOffsets;   // 相对于伞盖的偏移
    public int sampleCount;         // 默认 14
    public float radiusRoot;
    public float radiusTip;
    public TentacleDraw draw;       // 'beads' | 'ribbon'
}
```

### 4.4 三种首发形态（沿用 v0.1 配置）

| ID | 名字 | 伞盖宽 | 触手数 | 触手类型 |
|---|---|---|---|---|
| `moon` | 月光水母 | 0.50 | 8 | 4 ribbon + 4 beads |
| `lion` | 狮鬃水母 | 0.56 | 8 | 6 ribbon + 2 beads |
| `lantern` | 灯塔水母 | 0.42 | 5 | 1 ribbon + 4 beads |

---

## 五、URP 渲染管线

### 5.1 三档配置（per-platform）

| 配置 | 适用平台 | 关键参数 |
|---|---|---|
| `URP-HighFidelity` | Steam / 高端 iOS / Android | HDR、Bloom、HBAO、TAA、FSR |
| `URP-Balanced` | 标准移动端 | LDR、Bloom（轻量）、FXAA |
| `URP-Performant` | 微信小游戏、弱机 | **关闭后处理**、纯 Forward、几何简化 |

### 5.2 Volume Profile（场景后期配置）

| Volume Component | 默认值 | 作用 |
|---|---|---|
| **Fog** | Type=Exponential Squared, Density=0.04, Color=`#0E1526` | 深海雾，远处吞没 |
| **Bloom** | Threshold=0.85, Intensity=0.6 | 光晕呼吸效果 |
| **Color Adjustments** | Saturation=-15, PostExposure=-0.3 | 整体压暗、降饱和 |
| **Vignette** | Intensity=0.4 | 边缘暗角（包裹感） |
| **Depth Of Field** | FocusDistance=8, Aperture=0.5 | 远处虚化（弱） |
| **Motion Blur** | Intensity=0.3 | 慢速漂移感 |

### 5.3 雾 + 雾色按深度调整（关键脚本）

```csharp
public class NightPhaseVolume : MonoBehaviour {
    public VolumeProfile dayProfile;
    public VolumeProfile nightProfile;

    void Update() {
        var depthM = DriftSystem.Instance.DepthM;
        var t = TimeSystem.Instance.GetNightFactor(depthM);
        
        var fog = volumeProfile.components.Find(c => c is Fog);
        if (fog is Fog f) {
            f.color.value = Color.Lerp(dayFogColor, nightFogColor, t);
            f.density.value = Mathf.Lerp(0.02f, 0.06f, t);
        }
        // ... 同理 Bloom / Color Adjustments
    }
}
```

---

## 六、Addressables 资源管理

| Group | 内容 | 加载时机 |
|---|---|---|
| `core` | 主场景 + URP 材质 + 启动音频 | 启动同步 |
| `jelly_morphs` | 3 种水母形态 ScriptableObject | 主菜单后预载 |
| `environment` | 礁石 / 漂浮物 Prefab | 场景生成时按需 |
| `audio_bgm` | BGM 完整曲目（4 首） | 进入主场景后 |
| `audio_sfx` | 全部 SFX（12 个） | 启动同步 |
| `shaders` | 自定义 shader | 启动同步 |

> **主包只放 `core` + `audio_sfx` + `shaders`**，其余走远程 CDN（通过 Addressables Remote Build 配置）。

### 6.1 加载策略

```csharp
public async Task<GameObject> LoadJellyAsync(string morphId) {
    var handle = Addressables.LoadAssetAsync<GameObject>($"jelly_morphs/{morphId}");
    await handle.Task;
    return handle.Result;
}
```

- 启动时同步加载 `core` group
- 进入主场景后**预下载** `audio_bgm`（Loading 页面后台跑）
- 运行时按需加载 `environment` / `jelly_morphs`

---

## 七、平台差异宏（关键）

```csharp
#if UNITY_MINI_GAME
    // 微信小游戏：禁用后处理、强制 Built-in 着色器
    #define DISABLE_POSTPROCESSING
    #define FORCE_BUILTIN_SHADER
    #define AUDIO_OGG_64KBPS_MONO
    #define MAX_TRIANGLES 30000
    #define DISABLE_HBAO
#elif UNITY_IOS || UNITY_ANDROID
    // 移动端：URP-Balanced + Bloom 轻量
    #define USE_URP_BALANCED
    #define AUDIO_OGG_128KBPS_STEREO
    #define MAX_TRIANGLES 80000
#else
    // Steam：URP-HighFidelity 全开
    #define USE_URP_HIGHDELITY
    #define AUDIO_OGG_192KBPS_STEREO
    #define MAX_TRIANGLES 150000
#endif
```

---

## 八、性能预算

| 指标 | Steam | iOS / Android | 微信小游戏 |
|---|---|---|---|
| 帧率 | 60 FPS | 60 FPS | 30 FPS |
| 三角形 | ≤ 150K | ≤ 80K | ≤ 30K |
| DrawCall | ≤ 50 | ≤ 30 | ≤ 15 |
| 内存 | ≤ 800 MB | ≤ 300 MB | ≤ 150 MB |
| 包体（主包） | 不限 | 不限 | **≤ 4 MB** |
| 启动耗时 | ≤ 5 s | ≤ 4 s | ≤ 3 s |

### 8.1 三角形预算分配（程序化低面数水母）

| 部位 | 三角形 | 形态数 | 总预算 |
|---|---|---|---|
| 伞盖（半球） | 60~120 | × 3 | ≈ 240 |
| 触手管（沿 3D 样条） | 每条 24~40 | × 9 触手 | ≈ 600 |
| 礁石 / 漂浮物 | 平均 100 | × 12 | ≈ 1200 |
| **首屏总计** | | | **< 2.5K 三角形** |

> 极轻量。瓶颈不在面数，而在**每帧 mesh.reset 重建的 GC** — PoC 阶段已写完，后续要改顶点缓冲原地更新。

---

## 九、与 Cocos 工程的复用清单

| 可复用 | 内容 |
|---|---|
| ✅ | 设计支柱 P1~P4（机制层完全适用）|
| ✅ | 昼夜曲线、调色板、音频分层概念 |
| ✅ | `JellyMorphs.ts` 的形态数据（直译到 C# ScriptableObject）|
| ✅ | `Spline3D.ts` 的 Catmull-Rom 算法（直译到 C#）|
| ✅ | 微信小游戏适配经验（分包、广告、存档、深夜静默）|
| ✅ | 美术生产流程（9 宫格 → 量产 → pixian.ai → 命名规范）|
| ❌ | Cocos 的 TypeScript 代码（不通用）|
| ❌ | 2D 水彩美术资源（不使用）|
| ❌ | Cocos 性能数据（API 不同）|

---

## 十、当前工程实际状态

> 📌 **本节已于 2026-09-05 用实测数据重写**。v0.2（9/4）写的是"只有默认模板内容"，现已过时。

### 10.1 已就位 ✅

| 项 | 路径 / 值 | 状态 |
|---|---|---|
| **Unity 版本** | `2022.3.62f3 (96770f904ca7)` | ✅ LTS 正确 |
| **URP 配置** | `Assets/Settings/URP-{Performant,Balanced,HighFidelity}.asset` | ✅ 3 档齐全 |
| **水母模型** | `Assets/Art/Characters/MoonJelly/Source/MoonJelly_An01.fbx` | ✅ 已导入 |
| **水母 Prefab** | `Assets/Resources/Characters/MoonJelly/Prefabs/MoonJelly.prefab` | ✅ 运行时只用这一份 |
| **水母动画** | `Assets/Art/Characters/MoonJelly/Anim/MoonJelly_{Idle,Charge,up}.anim` | ✅ 三态 Clip |
| **编辑器脚本** | `Assets/Scripts/Editor/MoonJellyPreview.cs` | ✅ 已存在 |
| **微信 SDK** | `Assets/WX-WASM-SDK-V2/`（Runtime + Editor） | ✅ 已安装 |
| **WebGL 模板** | `Assets/WebGLTemplates/` | ⚠️ **4 个，需删 3 个**（见 10.3）|
| **构建产物** | `Builds/SleepBug_Win`（72 MB）、`Builds/SleepBug_WX`（49 MB） | ✅ 已跑通 |

### 10.2 ProjectSettings 实测值

| 参数 | 实测值 | 评价 |
|---|---|---|
| `stripEngineCode` | `1` | ✅ 已开启 |
| `webGLCompressionFormat` | `2`（Gzip） | ⚠️ 但产物是 `.br`，实际已 Brotli |
| `webGLMemorySize` | `32` | ✅ 合理 |
| `webGLLinkerTarget` | `1`（WASM） | ✅ 正确 |
| `apiCompatibilityLevel` | `6`（.NET Standard 2.1） | ✅ 合理 |
| `managedStrippingLevel` | **空**（未设置） | ⚠️ **需设为 High** |
| `mipStripping` | `0`（关闭） | ⚠️ 建议开启 |
| `targetDevice` | `2` | ✅ |

### 10.3 ⚠️ 待处理（构建前必做）

| 优先级 | 问题 | 动作 |
|---|---|---|
| **P0** | **符号表 5.4 MB 未剔除** | `Player Settings → Publishing → Debug Symbols → Off` |
| **P0** | **4 个 WebGL 模板冗余** | 只留 `WXTemplate2022`，删 `WXTemplate`/`WXTemplate2020`/`WXTemplate2022TJ` |
| **P0** | `Managed Stripping Level` 未设 | 设为 **High** |
| **P1** | `SampleScene.unity` 是模板场景 | 删除或改名为主场景 |
| **P1** | `Assets/Scripts/` 业务代码为空 | 按 `13` §6.1 建 8 个脚本 |
| **P1** | `Packages/manifest.json` | 补 Addressables |
| **P2** | `mipStripping` | 建议开启 |

### 10.4 实测包体（修正 v0.2 的错误估算）

v0.2 未给出包体估算。`12-多平台发布策略.md` 曾写"微信主包引擎 ~2.0 MB、主包 ~2.9 MB"——**该估算错误，已作废**。

**实测（2026-09-05）**：

| 项 | 实测 | 归属 |
|---|---|---|
| 主包 JS | **0.56 MB** | 主包 |
| 微信 unity-sdk | 0.40 MB | 主包 |
| **主包小计** | **≈ 1.86 MB** | ✅ 距 4 MB 有 2.1 MB 余量 |
| WASM 引擎代码 | **4.30 MB** | **分包**（不占主包）|
| 调试符号表 | 5.40 MB | ❌ 必须关闭 |

> 详见 `12` §3.1 与 `14-决策日志 v3.md` §二。

---

*文档版本 v0.2 · 2026-09-04 · 待评审*