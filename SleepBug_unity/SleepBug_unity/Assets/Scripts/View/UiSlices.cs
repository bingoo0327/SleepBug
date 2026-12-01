using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI 九宫格资源加载器 —— 对应 Ardot 设计稿《深海助眠》UI Kit 的 Slice Sheet。
///
/// 资源：Assets/Resources/UI/S_*.png，从设计稿 @2x 导出。
/// 导入设置由 Editor/SleepBugUiSliceImporter 一键写入：
///   TextureType = Sprite / pixelsPerUnit = 200 / border = 标称值×2 / 关闭 mipmap
///
/// 坐标：设计稿基准 390×844，Unity 参考分辨率 750×1624，换算系数 K。
/// 写代码时用 D() 包一层设计稿像素值，不要手写死数字。
/// </summary>
public static class UiSlices
{
    public const string Root = "UI/";

    /// <summary>设计稿 390×844 → 参考分辨率 750×1624 的换算系数。</summary>
    public const float K = 1.9231f;

    /// <summary>参考分辨率。宽保持项目原 750，高按全面屏比例重算（844 × K）。</summary>
    public static readonly Vector2 RefRes = new Vector2(750f, 844f * K);

    /// <summary>
    /// 弹窗全屏遮罩色（拾色器 RGBA 5,15,26,210）——比旧版更深、更不透。
    /// </summary>
    public static readonly Color ModalDim = new Color(5f / 255f, 15f / 255f, 26f / 255f, 210f / 255f);

    // —— 资源名常量（与 Slice Sheet 一一对应）——
    // 注释为实际 PNG 尺寸 + 有效 border（须 left+right < w）
    public const string PanelGlass  = "S_PanelGlass";   // 96×96  border 16
    public const string Card        = "S_Card";         // 72×72  border 14
    public const string CardSel     = "S_CardSel";      // 72×72  border 14
    public const string BtnPrimary  = "S_BtnPrimary";   // 78×81  border 14
    public const string BtnGhost    = "S_BtnGhost";     // 78×81  border 14
    public const string Chip        = "S_Chip";         // 112×116 border 16
    public const string BarTrack    = "S_BarTrack";     // 24×24  border 5
    public const string BarFill     = "S_BarFill";      // 24×24  border 5
    public const string SwitchTrack = "S_SwitchTrack";  // 69×42  border 10
    public const string GlowSoft    = "S_GlowSoft";     // 96×96  无切点
    public const string Age8        = "S_Age8";         // 适龄 8+ 官方图样，无切点
    public const string Logo        = "logo";           // 启动页标题「深海助眠」
    public const string DropDot     = "S_DropDot";      // 28×28  无切点
    public const string BubbleDot   = "S_BubbleDot";    // 28×28  无切点（水泡/球数）
    public const string ArrowTri    = "S_ArrowTri";     // 24×28  无切点
    public const string IconGear    = "S_IconGear";     // 设置齿轮（主玩法.psd）
    public const string IconBack    = "S_IconBack";     // 28×28  无切点
    public const string IconVideo   = "S_IconVideo";    // 128×128 看视频站位图（白色播放，无切点）
    public const string IconAd      = "S_IconAd";       // 120×120 广告入口图标（白色占位，待替换）
    public const string IconTrophy  = "S_IconTrophy";   // 右轨顶奖杯 → 排行/里程碑
    public const string IconTide    = "S_IconTide";     // 底栏左 · 四瓣潮涌井入口
    public const string OrnDepth    = "S_OrnDepth";     // 主 HUD 深度下 / 按钮下划线花纹（细长）
    public const string OrnTitle    = "S_OrnTitle";     // 模态标题两侧装饰花边（UiModalShell）
    public const string GlowBeam    = "S_GlowBeam";     // 光柱 Default 贴图（非 UI Sprite）
    public const string Knob        = "S_Knob";         // 24×24  无切点
    public const string PickCard    = "S_PickCard";     // 120×160 border 28 · 潮涌三选一卡片
    public const string ListRow     = "S_ListRow";      // 160×80  border 20 · 列表行（形态/图鉴）
    public const string IconSkillSplit   = "S_IconSkillSplit";   // 128×128 分裂泡（三选一 / 技能库·分裂）
    public const string IconSkillDrop    = "S_IconSkillDrop";    // 128×128 加水滴（三选一 / 技能库·琥珀）
    public const string IconSkillExplosion = "S_IconSkillExplosion"; // 128×128 爆炸（三选一 / 技能库·爆炸，临时沿用吸垃圾图）
    public const string IconPickSuck  = "S_IconPickSuck";  // 128×128 吸垃圾（仅 2D 版磁吸遗留，3D 已不用）
    public const string IconSkillBoost = "S_IconSkillBoost"; // 128×128 技能库·加速浪
    public const string IconSkillBuoy  = "S_IconSkillBuoy";  // 128×128 技能库·上浮力
    public const string RankFrame1     = "S_RankFrame1";     // 第 1 名行背景（含数字）
    public const string RankFrame2     = "S_RankFrame2";     // 第 2 名行背景（含数字）
    public const string RankFrame3     = "S_RankFrame3";     // 第 3 名行背景（含数字）
    public const string RankSep        = "S_RankSep";        // 行底分隔线

    /// <summary>排行榜前三名背景（1→Frame1）；越界返回 null。</summary>
    public static string RankFrameSlice(int rankOneBased)
    {
        switch (rankOneBased)
        {
            case 1: return RankFrame1;
            case 2: return RankFrame2;
            case 3: return RankFrame3;
            default: return null;
        }
    }

    /// <summary>技能库 id → 圆形图标资源名。</summary>
    public static string SkillIconSlice(string skillId)
    {
        switch (skillId)
        {
            case "boost": return IconSkillBoost;
            case "split": return IconSkillSplit;
            case "magnet": return IconPickSuck;       // 2D 版磁吸遗留图标
            case "buoy": return IconSkillBuoy;
            case "drop": return IconSkillDrop;
            case "explosion": return IconSkillExplosion;
            default: return IconSkillSplit;
        }
    }

    static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

    public static Sprite Get(string name)
    {
        Sprite s;
        if (Cache.TryGetValue(name, out s) && s != null) return s;

        s = Resources.Load<Sprite>(Root + name);
        if (s == null)
        {
            Debug.LogWarning("[UiSlices] 缺少 " + Root + name +
                             " —— 回退白图。请先把 PNG 放进 Resources/UI 并运行菜单 SleepBug/导入 UI 九宫格资源。");
            s = White();
        }
        Cache[name] = s;
        return s;
    }

    public static bool Has(string name)
    {
        return Resources.Load<Sprite>(Root + name) != null;
    }

    /// <summary>设计稿像素 → Unity 参考分辨率下的像素。</summary>
    public static float D(float designPx) { return designPx * K; }

    /// <summary>设计稿尺寸 → Unity 尺寸。</summary>
    public static Vector2 Ds(float w, float h) { return new Vector2(w * K, h * K); }

    static Sprite _white;

    public static Sprite White()
    {
        if (_white != null) return _white;
        var tex = Texture2D.whiteTexture;
        _white = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return _white;
    }

    /// <summary>
    /// 新建一个 Image。sliced=true 用九宫格（面板/按钮/条），false 用 Simple（图标/固定资源）。
    /// </summary>
    public static Image NewImage(Transform parent, string goName, string slice, bool sliced = true)
    {
        var go = new GameObject(goName);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.sprite = Get(slice);
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>锚定到父级某个角落的通用 RectTransform 配置。</summary>
    public static RectTransform Anchor(RectTransform rt,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static void ClearCache()
    {
        Cache.Clear();
        _white = null;
    }
}
