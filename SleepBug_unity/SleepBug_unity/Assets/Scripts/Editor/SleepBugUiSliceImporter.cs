using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 把 Assets/Resources/UI/S_*.png 批量配置成 UGUI 九宫格 Sprite。
///
/// 当前占位 PNG 尺寸小于设计稿标称（如按钮实际 78×81，不是 104×108）。
/// BorderPx 按「实际贴图像素」写死，并在导入时再 clamp，保证
/// left+right &lt; width、top+bottom &lt; height，避免九宫格中心区为负导致裁剪/变形。
///
/// pixelsPerUnit 固定 100（与 Canvas referencePixelsPerUnit 一致，九宫格边在 UI 里不会被压成细线）。
/// Mesh Type 必须 Full Rect：Tight 会裁透明边，Sliced 按钮会出现裁剪/变形。
/// 用法：菜单栏 SleepBug/导入 UI 九宫格资源
/// </summary>
public static class SleepBugUiSliceImporter
{
    const string Dir = "Assets/Resources/UI";
    const float Ppu = 100f;

    /// <summary>九宫格 border（贴图像素）。未列出 = 无切点。</summary>
    static readonly Dictionary<string, int> BorderPx = new Dictionary<string, int>
    {
        { "S_PanelGlass",  16 },
        { "S_Card",        14 },
        { "S_CardSel",     14 },
        { "S_BtnPrimary",  14 },
        { "S_BtnGhost",    14 },
        { "S_Chip",        16 },
        { "S_BarTrack",     5 },
        { "S_BarFill",      5 },
        { "S_SwitchTrack", 10 },
        { "S_PickCard",    28 },
        { "S_ListRow",     20 },
    };

    [MenuItem("SleepBug/UI/导入九宫格", false, 30)]
    public static void Apply()
    {
        int count = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Dir }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var name = Path.GetFileNameWithoutExtension(path);
            if (!name.StartsWith("S_")) continue;
            // 3D 光柱贴图，不要强改成 Sprite（会让 GodRayRig 采成白片）
            if (name == "S_GlowBeam") continue;

            if (ApplyOne(path, name))
                count++;
        }

        AssetDatabase.Refresh();
        Debug.Log("已配置 " + count + " 个 UI 九宫格资源。");
    }

    /// <summary>只重导技能/三选一圆形图标（200×200 素材换图后点这个）。</summary>
    [MenuItem("SleepBug/UI/重新导入技能圆形图标", false, 31)]
    public static void ReimportSkillIcons()
    {
        string[] names =
        {
            "S_IconSkillSplit", "S_IconSkillDrop", "S_IconSkillExplosion",
            "S_IconPickSuck", "S_IconSkillBoost", "S_IconSkillBuoy",
        };
        int count = 0;
        foreach (var name in names)
        {
            var path = Dir + "/" + name + ".png";
            if (!File.Exists(path.Replace('\\', '/')))
            {
                // Unity 路径相对工程
                if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), path)))
                {
                    Debug.LogWarning("[UI Slice] 缺文件：" + path);
                    continue;
                }
            }
            if (ApplyOne(path, name))
                count++;
        }
        AssetDatabase.Refresh();
        // 清运行时 Sprite 缓存（编辑器域重载也会清；同会话 Play 前强制）
        Debug.Log("[UI Slice] 已重导 " + count + " 个圆形技能图标（200×200 Sprite / FullRect / 透明）。");
    }

    static bool ApplyOne(string path, string name)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return false;

        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = Ppu;
        ti.spritePivot = new Vector2(0.5f, 0.5f);
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Bilinear;
        ti.textureCompression = TextureImporterCompression.Compressed;
        ti.npotScale = TextureImporterNPOTScale.None;
        // 排行横幅较宽，其余图标 256 足够
        int maxSize = name.StartsWith("S_Rank") ? 1024 : 256;
        ti.maxTextureSize = maxSize;

        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.sRGBTexture = true;
        settings.alphaIsTransparency = true;
        ti.SetTextureSettings(settings);

        int desired;
        BorderPx.TryGetValue(name, out desired);
        int border = ClampBorder(path, desired);
        ti.spriteBorder = new Vector4(border, border, border, border);

        var webgl = new TextureImporterPlatformSettings
        {
            name = "WebGL",
            overridden = true,
            maxTextureSize = maxSize,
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
            maxTextureSize = maxSize,
            format = TextureImporterFormat.Automatic,
            compressionQuality = 50,
        };
        ti.SetPlatformTextureSettings(def);

        EditorUtility.SetDirty(ti);
        ti.SaveAndReimport();
        Debug.Log("[UI Slice] " + name + "   border=" + border + "   ppu=" + Ppu);
        return true;
    }

    /// <summary>保证中心区至少 2px，避免 border 大于贴图一半。</summary>
    static int ClampBorder(string assetPath, int desired)
    {
        if (desired <= 0) return 0;
        int w = 0, h = 0;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (tex != null)
        {
            w = tex.width;
            h = tex.height;
        }
        else
        {
            // 未导入完成时用文件头读尺寸不可靠，保守按 desired 再靠 meta 二次导入
            return desired;
        }
        int maxB = Mathf.Min((w - 2) / 2, (h - 2) / 2);
        if (maxB < 0) maxB = 0;
        int b = Mathf.Clamp(desired, 0, maxB);
        if (b != desired)
            Debug.LogWarning("[UI Slice] " + Path.GetFileNameWithoutExtension(assetPath) +
                             " border " + desired + " → " + b + "（贴图 " + w + "×" + h + "）");
        return b;
    }

    [MenuItem("SleepBug/UI/检查九宫格", false, 31)]
    public static void Verify()
    {
        var missing = new List<string>();
        var broken = new List<string>();
        string[] all =
        {
            "S_PanelGlass", "S_Card", "S_CardSel", "S_BtnPrimary", "S_BtnGhost",
            "S_Chip", "S_BarTrack", "S_BarFill", "S_SwitchTrack", "S_GlowSoft",
            "S_DropDot", "S_BubbleDot", "S_ArrowTri", "S_IconGear", "S_IconBack", "S_Knob",
            "S_PickCard", "S_ListRow", "S_IconSkillSplit", "S_IconSkillDrop", "S_IconSkillExplosion",
            "S_IconSkillBoost", "S_IconSkillBuoy",
            "S_OrnDepth", "S_OrnTitle", "S_IconTrophy", "S_IconTide",
            "S_RankFrame1", "S_RankFrame2", "S_RankFrame3", "S_RankSep",
        };
        foreach (var n in all)
        {
            var path = Dir + "/" + n + ".png";
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null)
            {
                missing.Add(n);
                continue;
            }
            var b = sp.border;
            float cx = sp.rect.width - b.x - b.z;
            float cy = sp.rect.height - b.y - b.w;
            if (cx <= 0f || cy <= 0f)
                broken.Add(n + "(" + sp.rect.width + "x" + sp.rect.height + " b=" + b.x + ")");
        }
        // 光柱是 Default 贴图，单独验 Texture2D
        var beamPath = Dir + "/S_GlowBeam.png";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(beamPath) == null)
            missing.Add("S_GlowBeam(Texture2D)");
        if (missing.Count == 0 && broken.Count == 0)
            Debug.Log("UI 资源齐全，九宫格 border 均有效（共 " + all.Length + " 个）。");
        else
        {
            if (missing.Count > 0)
                Debug.LogWarning("缺少 " + missing.Count + " 个：" + string.Join(", ", missing.ToArray()));
            if (broken.Count > 0)
                Debug.LogError("border 非法（中心区≤0）：" + string.Join(", ", broken.ToArray()));
        }
    }
}
