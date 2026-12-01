using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 深度奇观剪影：Resources/UI/Wonders/*.png 统一正方 512×512。
/// 导入：Sprite / MaxSize 512 / 无 mip / Clamp / 透明。
/// 美术规范：画布必须 512×512，主体可偏构图，透明边填充；勿出非正方形。
/// </summary>
public static class WonderSilhouetteImporter
{
    const string Dir = "Assets/Resources/UI/Wonders";
    const int MaxSize = 512;

    [MenuItem("SleepBug/奇观/导入剪影设置 (512)", false, 60)]
    public static void ApplyAll()
    {
        if (!Directory.Exists(Dir))
        {
            Debug.LogWarning("[Wonder] 目录不存在：" + Dir);
            return;
        }

        int n = 0;
        foreach (var path in Directory.GetFiles(Dir, "*.png"))
        {
            string asset = path.Replace('\\', '/');
            if (ApplyOne(asset)) n++;
        }
        AssetDatabase.Refresh();
        Debug.Log("[Wonder] 已配置剪影导入 " + n + " 张（Sprite / MaxSize " + MaxSize + "）。");
    }

    [MenuItem("SleepBug/奇观/检查剪影尺寸", false, 61)]
    public static void VerifySizes()
    {
        if (!Directory.Exists(Dir))
        {
            Debug.LogWarning("[Wonder] 目录不存在：" + Dir);
            return;
        }

        int ok = 0;
        var bad = new System.Collections.Generic.List<string>();
        foreach (var path in Directory.GetFiles(Dir, "*.png"))
        {
            string asset = path.Replace('\\', '/');
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(asset);
            if (tex == null)
            {
                bad.Add(Path.GetFileName(asset) + "(load fail)");
                continue;
            }
            // Texture2D.width 可能被 MaxSize 限制；用 importer 源尺寸更准
            var ti = AssetImporter.GetAtPath(asset) as TextureImporter;
            if (ti != null)
            {
                int w, h;
                ti.GetSourceTextureWidthAndHeight(out w, out h);
                if (w == MaxSize && h == MaxSize) ok++;
                else bad.Add(Path.GetFileName(asset) + " " + w + "x" + h);
            }
            else if (tex.width == MaxSize && tex.height == MaxSize) ok++;
            else bad.Add(Path.GetFileName(asset) + " " + tex.width + "x" + tex.height);
        }

        if (bad.Count == 0)
            Debug.Log("[Wonder] 全部 " + ok + " 张源图均为 " + MaxSize + "×" + MaxSize + "。");
        else
            Debug.LogWarning("[Wonder] 非正方 " + MaxSize + "：" + string.Join(", ", bad.ToArray()) +
                             "\n请运行 Tools/normalize_wonder_to_256.py 或按 512 画布重导。");
    }

    static bool ApplyOne(string assetPath)
    {
        var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (ti == null) return false;

        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 100f;
        ti.spritePivot = new Vector2(0.5f, 0.5f);
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Bilinear;
        ti.textureCompression = TextureImporterCompression.Compressed;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.maxTextureSize = MaxSize;
        ti.spriteBorder = Vector4.zero;

        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.sRGBTexture = true;
        settings.alphaIsTransparency = true;
        ti.SetTextureSettings(settings);

        var webgl = new TextureImporterPlatformSettings
        {
            name = "WebGL",
            overridden = true,
            maxTextureSize = MaxSize,
            format = TextureImporterFormat.Automatic,
            compressionQuality = 50,
            allowsAlphaSplitting = false,
            crunchedCompression = false,
        };
        ti.SetPlatformTextureSettings(webgl);

        var def = new TextureImporterPlatformSettings
        {
            name = "DefaultTexturePlatform",
            overridden = false,
            maxTextureSize = MaxSize,
            format = TextureImporterFormat.Automatic,
            compressionQuality = 50,
        };
        ti.SetPlatformTextureSettings(def);

        EditorUtility.SetDirty(ti);
        ti.SaveAndReimport();
        return true;
    }

    /// <summary>新丢进 Wonders 目录的 PNG 自动套用导入设置。</summary>
    class Postprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.StartsWith(Dir + "/", System.StringComparison.OrdinalIgnoreCase))
                return;
            if (!p.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase))
                return;

            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100f;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = MaxSize;
        }
    }
}
