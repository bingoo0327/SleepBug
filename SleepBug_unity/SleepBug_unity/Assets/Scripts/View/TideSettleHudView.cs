using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 潮涌井局内「结算」HUD。
/// Prefab：<c>Resources/UI/Prefabs/TideSettleHud</c>
/// </summary>
public class TideSettleHudView : MonoBehaviour
{
    public const string PrefabResource = "UI/Prefabs/TideSettleHud";

    public Button backButton;
    public Button confirmButton;
    public Button doubleButton;
    public Text titleText;
    public Text scoreText;
    public Text confirmLabel;
    public Text doubleLabel;
    public Image adIcon;
    public RectTransform dropIconRt;
    public DropIconAnim dropAnim;

    public static GameObject CreateHierarchyForPrefab()
    {
        var view = BuildCode(null);
        var go = view.gameObject;
        go.name = "TideSettleHud";
        var rt = go.transform as RectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        return go;
    }

    public static TideSettleHudView BuildCode(Transform parent)
    {
        var root = new GameObject("TideSettleHud");
        if (parent != null) root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var dim = root.AddComponent<Image>();
        dim.sprite = UiSlices.White();
        dim.color = UiSlices.ModalDim;
        dim.raycastTarget = true;

        // —— 标题「结算」+ 两侧花边（放大、下移，勿贴顶）——
        var title = MakeLabel(rt, "Title", "结算", 72, FontStyle.Bold);
        title.alignment = TextAnchor.MiddleCenter;
        var tr = title.rectTransform;
        tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 1f);
        tr.pivot = new Vector2(0.5f, 1f);
        tr.anchoredPosition = new Vector2(0f, -140f);
        tr.sizeDelta = new Vector2(320f, 96f);

        if (UiSlices.Has(UiSlices.OrnTitle))
        {
            // 中心枢轴 + 镜像：左右与标题等距（边缘枢轴镜像会让右侧偏心 → 视觉发歪）
            var ornL = UiSlices.NewImage(rt, "OrnL", UiSlices.OrnTitle, false);
            ornL.color = new Color(1f, 1f, 1f, 0.75f);
            ornL.preserveAspect = true;
            UiSlices.Anchor(ornL.rectTransform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(-270f, -188f), new Vector2(200f, 100f));

            var ornR = UiSlices.NewImage(rt, "OrnR", UiSlices.OrnTitle, false);
            ornR.color = new Color(1f, 1f, 1f, 0.75f);
            ornR.preserveAspect = true;
            UiSlices.Anchor(ornR.rectTransform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(270f, -188f), new Vector2(200f, 100f));
            ornR.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        }

        // —— 中央水滴 + 分数 ——
        var dropGo = new GameObject("Drop");
        dropGo.transform.SetParent(rt, false);
        var dropRt = dropGo.AddComponent<RectTransform>();
        dropRt.anchorMin = dropRt.anchorMax = new Vector2(0.5f, 0.5f);
        dropRt.pivot = new Vector2(0.5f, 0.5f);
        dropRt.anchoredPosition = new Vector2(0f, 120f);
        dropRt.sizeDelta = new Vector2(160f, 160f);
        var dropImg = dropGo.AddComponent<Image>();
        dropImg.color = Color.white;
        dropImg.preserveAspect = true;
        dropImg.raycastTarget = false;
        var dropAnim = dropGo.AddComponent<DropIconAnim>();
        dropAnim.Init();

        if (UiSlices.Has(UiSlices.GlowSoft))
        {
            var glow = UiSlices.NewImage(rt, "DropGlow", UiSlices.GlowSoft, false);
            glow.color = new Color(0.4f, 0.85f, 1f, 0.35f);
            glow.raycastTarget = false;
            var grt = glow.rectTransform;
            grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0.5f);
            grt.pivot = new Vector2(0.5f, 0.5f);
            grt.anchoredPosition = new Vector2(0f, 120f);
            grt.sizeDelta = new Vector2(280f, 280f);
            glow.transform.SetSiblingIndex(dropGo.transform.GetSiblingIndex());
        }

        var score = MakeLabel(rt, "Score", "0", 96, FontStyle.Bold);
        score.alignment = TextAnchor.MiddleCenter;
        var sr = score.rectTransform;
        sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
        sr.pivot = new Vector2(0.5f, 0.5f);
        sr.anchoredPosition = new Vector2(0f, -40f);
        sr.sizeDelta = new Vector2(400f, 110f);

        // —— 操作按钮：分数下方中部（红框位），两侧统一字号 52 ——
        Text confirmLabel, doubleLabel;
        var confirmBtn = MakeOpenBtn(rt, "Confirm", "确定",
            new Vector2(-180f, -280f), new Vector2(280f, 120f), 52, out confirmLabel);
        var doubleBtn = MakeOpenBtn(rt, "Double", "看广告双倍",
            new Vector2(200f, -280f), new Vector2(420f, 120f), 52, out doubleLabel);

        // Double 按钮内右侧广告图标；文字块左侧留位、右侧留出图标空间
        var doubleRt = doubleBtn.transform as RectTransform;
        var doubleLabelRt = doubleLabel.rectTransform;
        doubleLabel.alignment = TextAnchor.MiddleCenter;
        // 纵向与「确定」按钮同一 Rect（MakeOpenBtn：bottom 16 / top 0），保证同一基线
        doubleLabelRt.offsetMin = new Vector2(10f, 16f);
        doubleLabelRt.offsetMax = new Vector2(-76f, 0f);   // 右侧只留图标 ~50 + 内边距 16 + 间隙
        Canvas.ForceUpdateCanvases();
        // 两道下划线同口径：宽度 = 各自文字 preferredWidth，高度 = D(22)
        var confirmUnderline = confirmLabel.rectTransform.Find("Underline") as RectTransform;
        if (confirmUnderline != null && confirmLabel.preferredWidth > 1f)
            confirmUnderline.sizeDelta = new Vector2(confirmLabel.preferredWidth, UiSlices.D(22f));
        var doubleUnderline = doubleLabelRt.Find("Underline") as RectTransform;
        if (doubleUnderline != null && doubleLabel.preferredWidth > 1f)
            doubleUnderline.sizeDelta = new Vector2(doubleLabel.preferredWidth, UiSlices.D(22f));

        var icon = UiSlices.NewImage(doubleRt, "AdIcon", UiSlices.IconAd, false);
        icon.color = Color.white;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        var irt = icon.rectTransform;
        irt.anchorMin = irt.anchorMax = new Vector2(1f, 0.5f);
        irt.pivot = new Vector2(1f, 0.5f);
        irt.anchoredPosition = new Vector2(-16f, 0f);
        // 结算 HUD Canvas 参考 1080×1920（scale=1）；50 单位 = 与门帘图标相同的 50px 显示尺寸
        irt.sizeDelta = new Vector2(50f, 50f);

        // 底角花边（设计稿）
        if (UiSlices.Has(UiSlices.OrnTitle))
        {
            AddCornerOrn(rt, "OrnBL", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(48f, 48f), new Vector2(140f, 74f), false, false);
            AddCornerOrn(rt, "OrnBR", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-48f, 48f), new Vector2(140f, 74f), true, false);
        }

        var view = root.AddComponent<TideSettleHudView>();
        view.backButton = null;
        view.confirmButton = confirmBtn;
        view.doubleButton = doubleBtn;
        view.titleText = title;
        view.scoreText = score;
        view.confirmLabel = confirmLabel;
        view.doubleLabel = doubleLabel;
        view.adIcon = icon;
        view.dropIconRt = dropRt;
        view.dropAnim = dropAnim;
        return view;
    }

    static void AddCornerOrn(Transform parent, string name, Vector2 anchor, Vector2 pivot,
        Vector2 pos, Vector2 size, bool flipX, bool flipY)
    {
        var img = UiSlices.NewImage(parent, name, UiSlices.OrnTitle, false);
        img.color = new Color(1f, 1f, 1f, 0.4f);
        img.preserveAspect = true;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        float sx = flipX ? -1f : 1f;
        float sy = flipY ? -1f : 1f;
        rt.localScale = new Vector3(sx, sy, 1f);
    }

    static Button MakeOpenBtn(Transform parent, string name, string label,
        Vector2 anchoredPos, Vector2 size, int fontSize, out Text labelText)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        var img = go.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = true;
        var btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = img;

        labelText = MakeLabel(rt, "T", label, fontSize, FontStyle.Bold);
        labelText.alignment = TextAnchor.MiddleCenter;
        var lrt = labelText.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(0f, 16f);
        lrt.offsetMax = Vector2.zero;

        UiOpenStyle.AddOrnDepthUnderline(labelText.transform, size.x * 0.72f, 22f, 3f);
        return btn;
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
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}
