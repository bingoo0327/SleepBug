# CC 任务：贴图 WebGL 压缩改 ASTC（批量 Editor 脚本落地）

## 背景与目标
真机日志（vivo V2366HA，WebGL2 / OpenGL ES 3.2）反复刷：
- `RGB Compressed DXT1|BC1 sRGB format is not supported, decompressing texture`
- `RGBA Compressed DXT5|BC3 sRGB format is not supported, decompressing texture`

设备扩展只含 `WEBGL_compressed_texture_astc / etc / etc1`，**无 BC/DXT 扩展**。当前 WebGL 平台纹理格式为 Automatic（打包落 BC1/BC3），运行时被解压成未压缩纹理，占显存并加重首帧卡顿。

目标：把**进包的 3D/场景贴图**的 WebGL 平台压缩格式显式改成 ASTC（真机硬解），消除上述解压警告、降显存与首帧卡顿。本项目 Unity 2022.3.62f3，高于 2021，走引擎自带 ASTC，**不接微信压缩纹理工具**（那套要 AB 分离 + CDN 托管，本项目未具备）。

## 允许改动的文件（仅这一个新建文件）
- 新建：`Assets/Scripts/Editor/SleepBugTextureAstcTool.cs`

**除上述新建文件外，不允许改任何业务脚本、材质、Prefab、场景、动画、音效、现有 .meta。** 不手写 .meta，统一由脚本在 Unity 内 `SaveAndReimport()` 落盘。

## 脚本要求
### 1. 入口
- `[MenuItem("SleepBug/纹理压缩-WebGL ASTC（批量）")]`
- 暴露 `public static void ApplyWebglAstc()`（供 batchmode `-executeMethod SleepBugTextureAstcTool.ApplyWebglAstc` 调用）。
- 类用 `UnityEditor` 命名空间习惯写法（参考同目录 `SleepBugUiSliceImporter.cs` / `WonderSilhouetteImporter.cs` 的 using 与结构）。

### 2. 枚举（已对照本机 Unity 2022.3.62f3 程序集反射确认，直接用）
- 带 alpha / 3D 贴图：`TextureImporterFormat.ASTC_RGBA_6x6`（枚举值 56）。
- **不要**用 `ASTC_RGB_6x6`(50) 或别名 `ASTC_6x6`(50)，那是无 alpha 通道；本项目水母/剪影多带半透明，统一 RGBA。

### 3. 枚举贴图（用 AssetDatabase，不要手动 Directory 扫描）
白名单目录（相对 `Assets/`）：
- `Resources/Characters`
- `Art/Characters/Turtle`（仅 `Turtle_Base_color.png`；`Art/Characters` 下 `pangxie_Base_color_1002.png`、`未标题-1.png` 无引用，必须跳过）
- `Art/Wonders2D`
- `Resources/UI`（排除 `Resources/UI/Generated`）
- `Resources/VFX`
- `Art/UI`

枚举方式：`AssetDatabase.FindAssets("t:Texture2D", whiteDirs)`，再 `AssetDatabase.GUIDToAssetPath(guid)` 取路径。

黑名单（路径任一段命中即跳过）：`_backup`、`Screenshots`、`TutorialInfo`、`WebGLTemplates`、`WX-WASM-SDK-V2`、`Resources/UI/Generated`，以及非贴图资产。

### 4. 分流规则（关键：UI 小图保持不动，避免 ASTC 糊边缘）
对每张取到的 `TextureImporter ti`：
- **`ti.mipmapEnabled == true`**（3D/场景/剪影，带 mipmap）：纳入处理。
- **`ti.mipmapEnabled == false`**（Sprite / UI 图标）：跳过，不改格式，统计里计入“UI Sprite 跳过”。

### 5. 写回 WebGL 平台设置（仅压缩格式相关项）
对纳入处理的贴图：
```
var ps = ti.GetPlatformTextureSettings("WebGL");
ps.overridden = true;
ps.format = TextureImporterFormat.ASTC_RGBA_6x6;
ps.crunchedCompression = false;
ps.allowsAlphaSplitting = false;
ps.compressionQuality = 50;
// maxTextureSize 保留原值，不要改
ti.SetPlatformTextureSettings(ps);
EditorUtility.SetDirty(ti);
ti.SaveAndReimport();
```

### 6. 严禁改动的导入设置（一条都不许动）
textureType、spriteMode、spriteImportMode、spritePixelsPerUnit、spritePivot、spriteBorder、sRGBTexture、linearTexture、filterMode、wrapMode、aniso、mipmap 开关本身、alphaIsTransparency、isReadable、maxTextureSize、npotScale、spriteMeshType。

### 7. 统计日志
脚本末尾 `Debug.Log` 汇总：处理张数、跳过张数（分“UI Sprite / 黑名单 / 非贴图”三类原因），并逐张列出被处理贴图的相对路径，便于主 Agent 复核。

## 验收标准
1. Editor 脚本编译 0 error：`dotnet build Assembly-CSharp-Editor.csproj --no-incremental`（既有 9 条 warning 原样保留，不新增）。
2. 脚本只改 WebGL 平台压缩格式；其余导入设置与现有资产不变。
3. 产出统计日志（处理/跳过清单）。

## CC 明确不许做
- 不打开 UnityEditor、不进 Play、不触发重新出包、不上传体验版/提审、不部署云函数、不执行任何 git 命令。
- 不顺手重构无关 Editor 工具、不改业务代码、不整理/归档/删除任何贴图。
- 不换模型（默认 flash）。

## 备注（供主 Agent，不必写进脚本）
- 脚本需在 Unity batchmode 内执行 `ApplyWebglAstc()` 才会重导入落盘；CC 落盘后由主 Agent 跑 batchmode 重导入 + 出包验证。
- 桌面浏览器 / 微信开发者工具不支持 ASTC，会软解 RGBA32（官方预期行为）；真机安卓/iOS 支持 ASTC 硬解。
- 若 Unity 编译报 ASTC 枚举或格式不支持，把原始报错回喂，在同会话修复。
