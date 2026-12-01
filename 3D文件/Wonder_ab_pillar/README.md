# wonder_ab_pillar「暗涌岩柱」低模替身（v4）

Blender 5.3 无头模式程序化生成的 3D 替身，仅资产，未改动 Unity 工程 Assets。

## v4 结构（一整块三峰叠石岩体）
- 尺寸（米）：总高 **3.200**，总宽 **2.400**，进深 **1.400**（高/宽 = 1.33）
- 原点：底部中心 (0, 0, 0)，Z 向上；正面朝 Blender **-Y**
- 三角面：**1526**（上限 1600 / 目标 1300–1550）；顶点 868
- 对象：单个 mesh `wonder_ab_pillar`（3 主峰 + 4 厚岩檐 + 基座 + 18 块石合并）
- `p0` 左主峰：5 段，底径 **0.900**（最大对角）/ X 跨度 0.870，顶径 **0.688**，实测高 **3.200**，层间缩径 9.0% / 10.0% / 9.0% / 10.0%
- `p1` 中部次峰：4 段，底径 **0.700**（最大对角）/ X 跨度 0.676，顶径 **0.578**，实测高 **2.350**，层间缩径 10.0% / 9.0% / 10.0%
- `p2` 右峰：3 段，底径 **0.520**（最大对角）/ X 跨度 0.520，顶径 **0.487**，实测高 **1.700**，层间缩径 9.0% / 10.0%
- 三峰底部 x 区间相互重叠，连成一体；只在上半段留窄缝（正视峰间净缝，p0-p1 最大 0.111 m（≥0.06 m 缝宽在 Z 1.96–2.35）；p1-p2 最大 0.057 m（<0.06 m 发丝缝，视为连体））
- 块段：8–10 边不规则棱柱，层顶挑檐 1.09–1.14，隔层内缩环挖 1–2 道 0.048–0.062 m 横槽
- 断口：三峰顶各一块斜切面，倾角 15°/11°/18°、朝向 28°/157°/286°（互不平行），切面顶点色 ×0.78
- 厚岩檐：**4** 根（左主峰 2 / 中峰 2），根径 0.176–0.192 m，
  轴向长 0.260–0.340 m（最大 ≤0.36），末端斜切、上翘 16.2–21.2°
- 基座：横跨 2.40 的不规则岩台，顶面高度 **0.120–0.316 m**，两端略低
- 主峰根部埋入岩台 **0.171–0.195 m**
- 石块：**18** 块，尺度 0.12–0.32 m，其中半埋 8 块
- 材质：仅 1 个，无贴图；Principled BSDF，Roughness 0.9，Metallic 0，Base Color ← 顶点色 `Col`
- 顶点色：`Col`（FLOAT_COLOR / POINT），R 0.070–0.278、G 0.072–0.288、B 0.078–0.309
- 着色：flat shading（全部硬边）；UV：`UVMap` 平面投影

## 判据自检
- 正视图剪影填充率（几何光栅化，480×640 网格，分母 = 2.40×3.20 包围矩形）：
  **57.16%**（175585 / 307200 格）→ ≥55% **通过**
- 渲染图像素法交叉校验：**58.50%**
- 立柱数量 3（左 3.20 / 中 2.35 / 右 1.70）；横枝 4 根，最大轴向长 0.340 m ≤0.36，根径最小 0.176 m ≥0.16
- 三角面 1526 ≤1600

## 导出参数
### FBX（Unity）
- Apply Unit：off，米制；Forward：-Z，Up：Y
- 顶点色：包含（`colors_type='SRGB'`，实测 LayerElementColor 存在 = True）
- 不导出相机 / 灯光；仅选中 `wonder_ab_pillar`；三角化导出
- 文件：`I:\NewWork2026\SleepBug\3D文件\Wonder_ab_pillar\wonder_ab_pillar.fbx`

### GLB（备用）
- Y-up，包含 COLOR_0 顶点色与 UV；attributes = ['COLOR_0', 'NORMAL', 'POSITION', 'TEXCOORD_0']
- 文件：`I:\NewWork2026\SleepBug\3D文件\Wonder_ab_pillar\wonder_ab_pillar.glb`

## 预览
- 三视图：512×512 PNG，Cycles CPU，32 samples + 降噪，背景 #0A141C
- 三台正交相机 ortho_scale = 3.90，Z = 1.60，距离 6.00 m
- `preview_portrait.png`：1080×1920，正交，sensor_fit=VERTICAL，ortho_scale=5.33（竖向 5.33 m / 横向 3.00 m），相机看向 Z=2.52
- 竖屏像素自检（row 0 = 画面底部）：
  - 模型上边缘 **62.73%**（要求 60%±3% → 通过）
  - 模型底边距画面底部 **2.68%**（要求 ≥2% → 通过）
  - 左右留白 **0.300 m / 0.297 m**（要求各 ≥0.25 m → 通过）
- `portrait_silhouette.png`：同构图，纯黑材质 + 极淡冷色轮廓光

## 输出清单
- `I:\NewWork2026\SleepBug\3D文件\Wonder_ab_pillar\wonder_ab_pillar.blend` — 135810 bytes
- `I:\NewWork2026\SleepBug\3D文件\Wonder_ab_pillar\wonder_ab_pillar.fbx` — 89724 bytes
- `I:\NewWork2026\SleepBug\3D文件\Wonder_ab_pillar\wonder_ab_pillar.glb` — 141160 bytes
- `I:\NewWork2026\SleepBug\3D文件\Wonder_ab_pillar\preview_front.png` — 196585 bytes
- `I:\NewWork2026\SleepBug\3D文件\Wonder_ab_pillar\preview_threequarter.png` — 191732 bytes
- `I:\NewWork2026\SleepBug\3D文件\Wonder_ab_pillar\preview_side.png` — 179984 bytes
- `I:\NewWork2026\SleepBug\3D文件\Wonder_ab_pillar\preview_portrait.png` — 1346393 bytes
- `I:\NewWork2026\SleepBug\3D文件\Wonder_ab_pillar\portrait_silhouette.png` — 1173816 bytes
- `I:\NewWork2026\SleepBug\3D文件\Wonder_ab_pillar\README.md` — 4867 bytes

## 复现
```bat
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P "I:\NewWork2026\SleepBug\_tools\blender_gen\gen_wonder_pillar.py"
```
- 固定随机种子：`random.seed(20261129)` + `mathutils.noise.seed_set(20261129)`
