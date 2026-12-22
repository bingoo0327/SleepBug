# CC 任务：修正 ASTC 脚本分流判据（3D 贴图纳入 / UI Sprite 跳过）

> 模式：全权模式。不 git 提交、不跑 Unity 出包、不 Play 截图、不改业务运行时代码。
> 工作目录：`I:\NewWork2026\SleepBug\SleepBug_unity\SleepBug_unity`
> 默认模型：deepseek-flash。

## 1. 背景

真机（WebGL2 / OpenGL ES 3.2）只支持 ASTC/ETC/ETC1，不支持 BC1/BC3。现有批量脚本
`Assets/Scripts/Editor/SleepBugTextureAstcTool.cs` 把白名单内带 mipmap 的 3D/场景贴图 WebGL 格式
显式设为 ASTC_RGBA_6x6，无 mipmap 的图按"UI Sprite"跳过。

**缺陷**：第 91–97 行用 `!ti.mipmapEnabled` 作为 3D/UI 分界。这把一张**无 mipmap 的 3D 角色贴图**
`Assets/Resources/Characters/Mofang/Mofang_Palette.png`（`M_Mofang.mat` 的 `_BaseMap`，textureType=Default、
spriteMode=0、enableMipMap=0）误判成 UI 跳过，留在 Automatic，打包落 BC 并在真机运行时解压。

## 2. 允许改动的精确文件

- 仅 `Assets/Scripts/Editor/SleepBugTextureAstcTool.cs` 一个文件。
- 不改任何业务 C#、材质、Prefab、场景、动画、音效、其他 Editor 脚本，不改 `.meta`。

## 3. 改动规则

1. **分流判据改为按贴图类型，不再看 mipmap**：
   - `ti.textureType == TextureImporterType.Sprite` → 视为 UI Sprite，跳过（计入 `skipUiSprite` 清单）。
   - 其余类型（Default 等 3D 贴图）→ 纳入 ASTC 处理。
2. 纳入 ASTC 的图，WebGL 平台设置保持现状：
   - `overridden = true`；
   - `format = TextureImporterFormat.ASTC_RGBA_6x6`（56，带 alpha；无 alpha 图 Unity 自动回退 RGB 6x6）；
   - `crunchedCompression = false`；
   - `allowsAlphaSplitting = false`；
   - `compressionQuality = 50`；
   - `maxTextureSize` 保留原值，不要改。
3. 黑名单段（`_backup` / Screenshots / TutorialInfo / WebGLTemplates / WX-WASM-SDK-V2 /
   `Resources/UI/Generated`）与 Turtle 目录仅放行 `Turtle_Base_color.png` 的规则**保持不变**。
4. 除 WebGL 压缩格式相关项外，其余导入设置一律不动：textureType、spriteMode、PPU、spriteBorder、
   sRGB、filterMode、wrapMode、aniso、mipmap 开关、alphaIsTransparency、isReadable 等。
5. `ASTC_RGBA_6x6` 触发 CS0618 过时提示，沿用现有局部 `#pragma warning disable 0618` 屏蔽，不新增 warning。
6. 日志分类统计保留：处理数 / 跳过 UI Sprite 数 / 跳过黑名单数 / 非贴数数，并列出处理清单与两类跳过清单。
7. 脚本菜单名、静态方法签名 `public static void ApplyWebglAstc()` 保持不变，供 batchmode
   `-executeMethod SleepBugTextureAstcTool.ApplyWebglAstc` 调用。

## 4. 验收标准

- 脚本在 Unity 2022.3.62f3 下编译 **0 error**；不新增 error（既有 warning 不计）。
- 判据落地后：`Mofang_Palette.png` 属于纳入 ASTC 的一类（Default 贴图）；Wonder 剪影与 UI 图标
  （textureType=Sprite）仍属跳过一类。
- 在 `Docs/工程工作记录.md` 追加一条工作记录：日期 2026-12-20、主题「ASTC 脚本分流判据修正」、
  涉及文件、改动要点、编译状态、未执行项（未出包/未 git/未真机）。

## 5. 禁止项

- 不执行 git、不触发 Unity 重新导出、不打包上传体验版、不进 Play 视图截图。
- 不顺手重构脚本其他部分，不改白名单/黑名单目录，不把 UI Sprite 纳入压缩。
- 不修改任何云函数、不改产品数值与事件名。
