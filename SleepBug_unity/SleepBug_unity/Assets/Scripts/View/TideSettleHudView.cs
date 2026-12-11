using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 潮涌井局内「结算」HUD。
/// Prefab：<c>Resources/UI/Prefabs/TideSettleHud</c>
/// </summary>
public class TideSettleHudView : MonoBehaviour
{
    public const string PrefabResource = "UI/Prefabs/TideSettleHud";

    // 结算双按钮下划线统一尺寸（设计 px）；与 TideWellPreview 结算下划线/水滴尺寸必须一致。
    const float SettleUnderlineW = 105f;
    const float SettleUnderlineH = 14f;
    const float SettleUnderlineOffY = 2f;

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
        // 遮罩即根对象自身 Image：外扩到物理屏幕，避免刘海 / Home 条一侧露出未遮罩条。
        UiSafeArea.StretchToScreen(rt);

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
        dropRt.sizeDelta = new Vector2(124f, 124f);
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
            grt.sizeDelta = new Vector2(216f, 216f);
            glow.transform.SetSiblingIndex(dropGo.transform.GetSiblingIndex());
        }

        var score = MakeLabel(rt, "Score", "0", 96, FontStyle.Bold);
        score.alignment = TextAnchor.MiddleCenter;
        var sr = score.rectTransform;
        sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
        sr.pivot = new Vector2(0.5f, 0.5f);
        sr.anchoredPosition = new Vector2(0f, -40f);
        sr.sizeDelta = new Vector2(400f, 110f);

        // —— 操作按钮：分数下方中部（红框位），「确定」单按钮水平居中，字号 52 ——
        // 看广告双倍入口暂隐藏（广告位未就绪），构建与双倍链路保留，待接回时恢复镜像排布。
        Text confirmLabel, doubleLabel;
        var confirmBtn = MakeOpenBtn(rt, "Confirm", "确定",
            new Vector2(0f, -280f), new Vector2(300f, 120f), 52, out confirmLabel);
        var doubleBtn = MakeOpenBtn(rt, "Double", "看广告双倍",
            new Vector2(170f, -280f), new Vector2(300f, 120f), 52, out doubleLabel);
        doubleBtn.gameObject.SetActive(false);

        // 双倍文字与「确定」按钮内标签同一 Rect（MakeOpenBtn 已统一居中），保证同一基线。
        doubleLabel.alignment = TextAnchor.MiddleCenter;
        // 两条下划线均由 MakeOpenBtn 统一设为同宽/同高/同偏移，不随各按钮文字 preferredWidth 缩放。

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
        view.adIcon = null;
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
        // 标签 Rect 收窄到文字行高（=字号）并在按钮内垂直居中：
        // MiddleCenter 文字中心即矩形中心，矩形底边自然贴近文字下沿，下划线随底边贴字。
        var lrt = labelText.rectTransform;
        lrt.anchorMin = new Vector2(0f, 0.5f);
        lrt.anchorMax = new Vector2(1f, 0.5f);
        lrt.pivot = new Vector2(0.5f, 0.5f);
        lrt.offsetMin = new Vector2(0f, -fontSize * 0.5f);
        lrt.offsetMax = new Vector2(0f, fontSize * 0.5f);

        UiOpenStyle.AddOrnDepthUnderline(labelText.transform,
            SettleUnderlineW, SettleUnderlineH, SettleUnderlineOffY);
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
