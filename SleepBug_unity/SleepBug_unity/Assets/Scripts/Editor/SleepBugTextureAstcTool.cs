using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 批量把进包的 3D/场景贴图在 WebGL 平台的压缩格式显式改为 ASTC_RGBA_6x6。
/// 真机（WebGL2 / OpenGL ES 3.2）只支持 ASTC，不支持 BC1/BC3，
/// 原 Automatic 会落 DXT1/DXT5 并在运行时被解压，导致显存膨胀与首帧卡顿。
///
/// 分流规则：按贴图类型分流——textureType == Sprite 视为 UI Sprite 跳过；
/// 其余类型（Default 等 3D/场景贴图）一律纳入 ASTC（不再以 mipmap 开关作为判据）。
/// 只改 WebGL 平台压缩格式相关项，其余导入设置一律不动。
/// 用法：菜单栏 SleepBug/纹理压缩-WebGL ASTC（批量）
/// 或 batchmode：-executeMethod SleepBugTextureAstcTool.ApplyWebglAstc
/// </summary>
public static class SleepBugTextureAstcTool
{
    static readonly string[] WhiteDirs =
    {
        "Assets/Resources/Characters",
        "Assets/Art/Characters/Turtle",
        "Assets/Art/Wonders2D",
        "Assets/Resources/UI",
        "Assets/Resources/VFX",
        "Assets/Art/UI",
    };

    /// <summary>路径任一段命中即跳过。</summary>
    static readonly string[] BlacklistSegments =
    {
        "_backup",
        "Screenshots",
        "TutorialInfo",
        "WebGLTemplates",
        "WX-WASM-SDK-V2",
    };

    const string GeneratedUiDir = "Assets/Resources/UI/Generated";
    const string TurtleDir = "Assets/Art/Characters/Turtle";
    const string TurtleOnlyFile = "Turtle_Base_color.png";

    [MenuItem("SleepBug/纹理压缩-WebGL ASTC（批量）")]
    public static void ApplyWebglAstc()
    {
        // 枚举到的全部贴图路径（去重）
        var paths = new HashSet<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", WhiteDirs))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!string.IsNullOrEmpty(path))
                paths.Add(path);
        }

        int processed = 0;
        int skipUiSprite = 0;
        int skipBlacklist = 0;
        int skipNonTexture = 0;
        var processedList = new List<string>();
        var skipUiList = new List<string>();
        var skipBlacklistList = new List<string>();

        var sortedPaths = new List<string>(paths);
        sortedPaths.Sort(System.StringComparer.Ordinal);

        foreach (var path in sortedPaths)
        {
            // 1) 黑名单（含 Resources/UI/Generated）
            if (IsBlacklisted(path))
            {
                skipBlacklist++;
                skipBlacklistList.Add(path);
                continue;
            }

            // 2) Turtle 目录白名单：仅 Turtle_Base_color.png
            if (IsUnderDir(path, TurtleDir) &&
                !string.Equals(System.IO.Path.GetFileName(path), TurtleOnlyFile, System.StringComparison.OrdinalIgnoreCase))
            {
                skipBlacklist++;
                skipBlacklistList.Add(path);
                continue;
            }

            // 3) 非贴图资产
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                skipNonTexture++;
                continue;
            }

            // 4) textureType = Sprite 视为 UI Sprite / 图标，保持不动
            if (ti.textureType == TextureImporterType.Sprite)
            {
                skipUiSprite++;
                skipUiList.Add(path);
                continue;
            }

            // 5) 只改 WebGL 平台压缩格式相关项
            var ps = ti.GetPlatformTextureSettings("WebGL");
            ps.overridden = true;
#pragma warning disable 0618 // ASTC_RGBA_6x6 (56) 带 alpha 通道；按约定显式使用，避免别名歧义
            ps.format = TextureImporterFormat.ASTC_RGBA_6x6;
#pragma warning restore 0618
            ps.crunchedCompression = false;
            ps.allowsAlphaSplitting = false;
            ps.compressionQuality = 50;
            // maxTextureSize 保留原值，不要改
            ti.SetPlatformTextureSettings(ps);
            EditorUtility.SetDirty(ti);
            ti.SaveAndReimport();

            processed++;
            processedList.Add(path);
        }

        var sb = new System.Text.StringBuilder();
        sb.Append("[TextureAstc] WebGL ASTC 批量处理完成：处理 ").Append(processed).Append(" 张；跳过 ")
            .Append(skipUiSprite + skipBlacklist + skipNonTexture).Append(" 张")
            .Append("（UI Sprite ").Append(skipUiSprite)
            .Append(" / 黑名单 ").Append(skipBlacklist)
            .Append(" / 非贴图 ").Append(skipNonTexture).Append("）。");

        sb.Append("\n[TextureAstc] 已处理（ASTC_RGBA_6x6）：");
        if (processedList.Count == 0)
            sb.Append("\n  (无)");
        else
            foreach (var p in processedList)
                sb.Append("\n  ").Append(p);

        sb.Append("\n[TextureAstc] 跳过-UI Sprite（textureType=Sprite）：");
        if (skipUiList.Count == 0)
            sb.Append("\n  (无)");
        else
            foreach (var p in skipUiList)
                sb.Append("\n  ").Append(p);

        sb.Append("\n[TextureAstc] 跳过-黑名单：");
        if (skipBlacklistList.Count == 0)
            sb.Append("\n  (无)");
        else
            foreach (var p in skipBlacklistList)
                sb.Append("\n  ").Append(p);

        Debug.Log(sb.ToString());
    }

    static bool IsBlacklisted(string path)
    {
        if (IsUnderDir(path, GeneratedUiDir))
            return true;

        var segments = path.Split('/');
        foreach (var seg in segments)
        {
            foreach (var bad in BlacklistSegments)
            {
                if (string.Equals(seg, bad, System.StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }
        return false;
    }

    static bool IsUnderDir(string path, string dir)
    {
        return path == dir || path.StartsWith(dir + "/", System.StringComparison.OrdinalIgnoreCase);
    }
}
