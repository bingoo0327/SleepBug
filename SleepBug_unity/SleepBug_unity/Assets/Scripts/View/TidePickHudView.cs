using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 潮涌井局内「三选一」技能 HUD。
/// Prefab：<c>Resources/UI/Prefabs/TidePickHud</c> —— 调位置/大小用菜单「生成/打开三选一技能 HUD」。
/// </summary>
public class TidePickHudView : MonoBehaviour
{
    public const string PrefabResource = "UI/Prefabs/TidePickHud";

    public Button splitButton;
    public Button explosionButton;
    public Button dropButton;
    public Text splitDesc;
    public Text explosionDesc;
    public Text dropDesc;
    public Text hintText;

    /// <summary>供编辑器烘焙；根节点全屏拉伸（对齐 TidePreviewHud 1080×1920）。</summary>
    public static GameObject CreateHierarchyForPrefab()
    {
        var view = BuildCode(null);
        var go = view.gameObject;
        go.name = "TidePickHud";
        var rt = go.transform as RectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        return go;
    }

    public static TidePickHudView BuildCode(Transform parent)
    {
        var root = new GameObject("TidePickHud");
        if (parent != null) root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // 2026-12-08：遮罩拆成独立 Dim 子节点并外扩到物理屏幕。
        // 挂在根上会随安全区根矩形只铺满安全区，刘海 / Home 指示条一带露出海底场景。
        var dimGo = new GameObject("Dim");
        dimGo.transform.SetParent(root.transform, false);
        var dimRt = dimGo.AddComponent<RectTransform>();
        dimRt.anchorMin = Vector2.zero;
        dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero;
        dimRt.offsetMax = Vector2.zero;
        var dim = dimGo.AddComponent<Image>();
        dim.sprite = UiSlices.White();
        dim.color = UiSlices.ModalDim;
        dim.raycastTarget = true;
        UiSafeArea.StretchToScreen(dimRt);

        // 竖屏口径：参考分辨率 750×1623（UiSlices.RefRes，高度优先缩放），
        // 20:9 手机上可用宽度约 730；三卡行宽 = 3×200 + 2×16 = 632，左右仍有余量。
        const float cardW = 200f;
        const float cardH = 340f;
        const float gap = 16f;
        float step = cardW + gap;
        float rowY = 20f;

        Text splitDesc, explosionDesc, dropDesc;
        var splitBtn = MakeCard(rt, "Pick_Split", "分裂泡",
            new Vector2(-step, rowY), cardW, cardH, UiSlices.IconSkillSplit, out splitDesc);
        var explosionBtn = MakeCard(rt, "Pick_Explosion", "爆炸球",
            new Vector2(0f, rowY), cardW, cardH, UiSlices.IconSkillExplosion, out explosionDesc);
        var dropBtn = MakeCard(rt, "Pick_Drop", "黄金水滴",
            new Vector2(step, rowY), cardW, cardH, UiSlices.IconSkillDrop, out dropDesc);

        var hint = MakeLabel(rt, "Hint",
            "选技能后：白虚线圈可摆放，灰虚线已占用不可再挂", 22, FontStyle.Normal);
        hint.alignment = TextAnchor.MiddleCenter;
        hint.color = new Color(0.7f, 0.86f, 0.94f, 0.75f);
        var hr = hint.rectTransform;
        hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0f);
        hr.pivot = new Vector2(0.5f, 0f);
        hr.anchoredPosition = new Vector2(0f, 48f);
        hr.sizeDelta = new Vector2(660f, 40f);

        var view = root.AddComponent<TidePickHudView>();
        view.splitButton = splitBtn;
        view.explosionButton = explosionBtn;
        view.dropButton = dropBtn;
        view.splitDesc = splitDesc;
        view.explosionDesc = explosionDesc;
        view.dropDesc = dropDesc;
        view.hintText = hint;
        return view;
    }

    static Button MakeCard(Transform parent, string name, string title,
        Vector2 pos, float w, float h, string iconSlice, out Text desc)
    {
        Image hit;
        var cardRt = UiOpenStyle.BuildSkillPickCard(parent, name, pos, w, h, out hit);
        // 2026-12-07：四角 L 形描边 1.5 在竖屏高缩放下偏细，加粗到 2.5（与 Prefab 烘焙值一致）
        SetBracketThickness(cardRt, 2.5f);
        var btn = hit.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hit;

        const float iconSize = 96f;
        var icon = UiSlices.NewImage(cardRt, "Icon", iconSlice, false);
        icon.color = Color.white;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        UiSlices.Anchor(icon.rectTransform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -28f), new Vector2(iconSize, iconSize));

        var t = MakeLabel(cardRt, "Title", title, 32, FontStyle.Bold);
        t.alignment = TextAnchor.MiddleCenter;
        var tr = t.rectTransform;
        tr.anchorMin = new Vector2(0f, 1f);
        tr.anchorMax = new Vector2(1f, 1f);
        tr.pivot = new Vector2(0.5f, 1f);
        tr.anchoredPosition = new Vector2(0f, -152f);
        tr.sizeDelta = new Vector2(-28f, 44f);

        desc = MakeLabel(cardRt, "Desc", "", 22, FontStyle.Normal);
        desc.alignment = TextAnchor.UpperCenter;
        desc.supportRichText = true;
        desc.color = new Color(0.88f, 0.93f, 0.96f, 0.92f);
        var dr = desc.rectTransform;
        dr.anchorMin = new Vector2(0f, 0f);
        dr.anchorMax = new Vector2(1f, 1f);
        dr.offsetMin = new Vector2(14f, 32f);
        dr.offsetMax = new Vector2(-14f, -204f);
        return btn;
    }

    /// <summary>四角 L 形描边线宽：BuildSkillPickCard 默认 1.5，竖屏高缩放下偏细；与 Prefab 同步为 2.5。</summary>
    static void SetBracketThickness(RectTransform cardRt, float thickness)
    {
        for (int i = 0; i < cardRt.childCount; i++)
        {
            var child = cardRt.GetChild(i) as RectTransform;
            if (child == null) continue;
            string n = child.name;
            bool horizontal = n.EndsWith("_H");
            if (!horizontal && !n.EndsWith("_V")) continue;
            var size = child.sizeDelta;
            if (horizontal) size.y = thickness;
            else size.x = thickness;
            child.sizeDelta = size;
        }
    }

    static Text MakeLabel(Transform parent, string name, string text, int size, FontStyle style)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        var t = go.AddComponent<Text>();
        bool wantBold = style == FontStyle.Bold;
        if (wantBold && DepthHUD.UiFontBold != null)
        {
            t.font = DepthHUD.UiFontBold;
            t.fontStyle = FontStyle.Normal;
        }
        else
        {
            t.font = DepthHUD.UiFont != null
                ? DepthHUD.UiFont
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontStyle = style;
        }
        t.fontSize = size;
        t.color = new Color(0.91f, 0.957f, 1f, 0.95f);
        t.text = text;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}
