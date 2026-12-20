using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 微信小游戏会裁掉未被场景引用的 Shader，Shader.Find 常返回 null。
/// 先从 Resources 材质拿，再 Find，最后兜底，禁止 new Material(null)。
/// </summary>
public static class SleepBugShaders
{
    /// <summary>从 Resources/Materials/M_JellyGel 克隆；改该材质即改水母外观，不再用代码硬刷颜色。</summary>
    public static Material JellyGel()
    {
        return Make("Materials/M_JellyGel", "SleepBug/JellyGel");
    }

    public static bool IsSleepBugJellyShader(Material mat)
    {
        if (mat == null || mat.shader == null) return false;
        string n = mat.shader.name;
        return n == "SleepBug/JellyGel" || n == "SleepBug/SoftGlow" || n == "SleepBug/CharacterGlow";
    }

    public static Material SoftGlow()
    {
        return Make("Materials/M_JellyGlow", "SleepBug/SoftGlow");
    }

    public static Material CharacterGlow()
    {
        return Make("Characters/Zhangyu/M_ZhangyuLit", "SleepBug/CharacterGlow");
    }

    /// <summary>主玩法体积光柱：直接克隆 M_MarineSnow（与场景手摆同一份）。</summary>
    public static Material GlowBeam()
    {
        return Make("Materials/M_MarineSnow", "SleepBug/MarineSnow");
    }

    public static Material BubbleSprite()
    {
        return Make("Materials/M_Bubble", "SleepBug/Bubble");
    }

    /// <summary>技能钉端面半透明圆形图标片。</summary>
    public static Material IconSprite()
    {
        return Make("Materials/M_IconSprite", "SleepBug/IconSprite");
    }

    public static Material MarineSnow()
    {
        return Make("Materials/M_MarineSnow", "SleepBug/MarineSnow");
    }

    public static Material DeepBackdrop()
    {
        return Make("Materials/M_DeepBackdrop", "SleepBug/DeepBackdrop");
    }

    public static Material SpritesDefault()
    {
        return Make(null, "Sprites/Default");
    }

    public static Material ColorUnlit()
    {
        return Make("Materials/M_ColorUnlit", "SleepBug/ColorUnlit");
    }

    public static Material TrashUnlit()
    {
        return Make("Materials/M_TrashUnlit", "SleepBug/TrashUnlit");
    }

    public static Material Unlit()
    {
        return Make("Materials/M_ColorUnlit", "SleepBug/ColorUnlit");
    }

    // 图鉴列表每次重建都会逐行取材质；按 key 缓存，同一 formId 只克隆一次，避免材质实例越积越多。
    static readonly Dictionary<string, Material> CodexHoloCache = new Dictionary<string, Material>();

    /// <summary>图鉴幻彩闪卡材质：按生物 Id 取 Resources/Materials/M_CodexHolo_*，同一 formId 复用同一份克隆。</summary>
    public static Material CodexHolo(string formId)
    {
        string key = CodexHoloKey(formId);
        if (CodexHoloCache.TryGetValue(key, out var cached) && cached != null)
            return cached;

        var mat = Make("Materials/M_CodexHolo_" + key, "SleepBug/CodexHoloCard");
        if (mat != null) CodexHoloCache[key] = mat;
        return mat;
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
            case "Turtle":      return "Turtle"; // 资源保留；MorphShop 中 Shelved 运行时不可见
            case "Mofang":      return "Mofang";
            default:            return "Locked";
        }
    }

    static Material Make(string resourceMat, string shaderName)
    {
        if (!string.IsNullOrEmpty(resourceMat))
        {
            var src = Resources.Load<Material>(resourceMat);
            if (src != null && src.shader != null)
                return new Material(src);
        }

        if (!string.IsNullOrEmpty(shaderName))
        {
            var sh = Shader.Find(shaderName);
            if (sh != null) return new Material(sh);
        }

        var fallback = Shader.Find("Sprites/Default");
        if (fallback == null) fallback = Shader.Find("Hidden/InternalErrorShader");
        if (fallback == null)
        {
            Debug.LogError("找不到任何可用 Shader：" + shaderName);
            return null;
        }
        Debug.LogWarning("Shader 缺失，已兜底：" + shaderName);
        return new Material(fallback);
    }
}
