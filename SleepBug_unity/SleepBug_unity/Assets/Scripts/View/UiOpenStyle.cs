using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 开放式 UI 拼装：L1 极低透平涂、四角括号、常显细线（doc26 §3.7）。
/// </summary>
public static class UiOpenStyle
{
    public static readonly Color CardFill = new Color(0.45f, 0.62f, 0.72f, 0.15f);
    public static readonly Color Bracket = new Color(0.91f, 0.957f, 1f, 0.55f);
    public static readonly Color UnderlineIdle = new Color(0.55f, 0.85f, 1f, 0.38f);

    public static Image AddFlatPlate(Transform parent, string name, Color? fill = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        var img = go.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.type = Image.Type.Simple;
        img.color = fill ?? CardFill;
        img.raycastTarget = false;
        return img;
    }

    public static void AddCornerBrackets(Transform parent, float inset, float leg, float thickness, Color? color = null)
    {
        var c = color ?? Bracket;
        PlaceLeg(parent, "TL_H", c, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(inset, -inset), new Vector2(leg, thickness));
        PlaceLeg(parent, "TL_V", c, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(inset, -inset), new Vector2(thickness, leg));
        PlaceLeg(parent, "TR_H", c, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-inset, -inset), new Vector2(leg, thickness));
        PlaceLeg(parent, "TR_V", c, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-inset, -inset), new Vector2(thickness, leg));
        PlaceLeg(parent, "BL_H", c, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(inset, inset), new Vector2(leg, thickness));
        PlaceLeg(parent, "BL_V", c, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(inset, inset), new Vector2(thickness, leg));
        PlaceLeg(parent, "BR_H", c, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-inset, inset), new Vector2(leg, thickness));
        PlaceLeg(parent, "BR_V", c, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-inset, inset), new Vector2(thickness, leg));
    }

    static void PlaceLeg(Transform parent, string name, Color c,
        Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var img = AddFlatPlate(parent, name, c);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    /// <summary>文字下方常显细线（触屏拍板 C→①）。纯色条，非花纹。</summary>
    public static Image AddStaticUnderline(Transform parent, float designWidth, float designOffsetY = 4f)
    {
        var line = AddFlatPlate(parent, "Underline", UnderlineIdle);
        var rt = line.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -UiSlices.D(designOffsetY));
        rt.sizeDelta = new Vector2(UiSlices.D(designWidth), Mathf.Max(1f, UiSlices.D(1.5f)));
        return line;
    }

    /// <summary>
    /// 文字下方花纹划线（<c>S_OrnDepth</c>）。启动页「任意点击」等用此图。
    /// 高度按花纹比例，勿用 1.5px 白条——否则 Inspector 里拖上 Sprite 也会被压扁看不见。
    /// </summary>
    public static Image AddOrnDepthUnderline(Transform parent,
        float designWidth = 180f, float designHeight = 20f, float designOffsetY = 6f)
    {
        Image line;
        if (UiSlices.Has(UiSlices.OrnDepth))
        {
            line = UiSlices.NewImage(parent, "Underline", UiSlices.OrnDepth, false);
            line.color = new Color(1f, 1f, 1f, 0.7f);
            line.preserveAspect = true;
            line.raycastTarget = false;
        }
        else
        {
            line = AddFlatPlate(parent, "Underline", UnderlineIdle);
        }
        var rt = line.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -UiSlices.D(designOffsetY));
        rt.sizeDelta = UiSlices.Ds(designWidth, designHeight);
        return line;
    }

    /// <summary>潮涌三选一：平涂 + 括号，无渐变九宫格。</summary>
    public static RectTransform BuildSkillPickCard(Transform parent, string name,
        Vector2 anchoredPos, float width, float height, out Image hitImage)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(width, height);

        hitImage = AddFlatPlate(rt, "Plate", CardFill);
        Stretch(hitImage.rectTransform);
        hitImage.raycastTarget = true;

        float inset = width * 0.06f;
        float leg = Mathf.Min(width, height) * 0.11f;
        float thick = Mathf.Max(1.5f, width * 0.006f);
        AddCornerBrackets(rt, inset, leg, thick);

        return rt;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
