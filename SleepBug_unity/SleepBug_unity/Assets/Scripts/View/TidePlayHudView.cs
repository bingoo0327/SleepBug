using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 潮涌井局内常驻 HUD（球数 / 得分 / 返回 / 看视频+1）。
/// Prefab：<c>Resources/UI/Prefabs/TidePlayHud</c>
/// </summary>
public class TidePlayHudView : MonoBehaviour
{
    public const string PrefabResource = "UI/Prefabs/TidePlayHud";

    // 倒计时底边距（参考单位）：2026-12-07 由 60 下移约 60。
    // Canvas 根已由 UiSafeArea 收进安全区，这里再留 8 作最小底边距，
    // 避免贴住 Home 指示条；同时与球数（底边 72）之间保持 12 的清晰间隙。
    const float ClockBottomY = 8f;

    public Button backButton;
    public Button aimVideoButton;
    public Text aimVideoLabel;
    public Text ballsLabel;
    public Text scoreLabel;
    public Text cargoLabel;
    public RectTransform dropIconRt;
    public DropIconAnim dropAnim;
    public Image ballIcon;
    public RectTransform clockRoot;
    public Text clockLabel;
    public Image clockFill;

    public static GameObject CreateHierarchyForPrefab()
    {
        var view = BuildCode(null);
        var go = view.gameObject;
        go.name = "TidePlayHud";
        var rt = go.transform as RectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        return go;
    }

    public static TidePlayHudView BuildCode(Transform parent)
    {
        var root = new GameObject("TidePlayHud");
        if (parent != null) root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // —— 退出游戏（右下角，纯文字；2026-11-28 移到右下并放大，接管原看视频加球位）——
        var backHit = new GameObject("BackMain");
        backHit.transform.SetParent(rt, false);
        var backRt = backHit.AddComponent<RectTransform>();
        backRt.anchorMin = backRt.anchorMax = new Vector2(1f, 0f);
        backRt.pivot = new Vector2(1f, 0f);
        backRt.anchoredPosition = new Vector2(-14f, 36f);
        backRt.sizeDelta = new Vector2(280f, 120f);
        var backImg = backHit.AddComponent<Image>();
        backImg.sprite = UiSlices.White();
        backImg.color = new Color(1f, 1f, 1f, 0f);
        backImg.raycastTarget = true;
        var backBtn = backHit.AddComponent<Button>();
        backBtn.transition = Selectable.Transition.None;
        backBtn.targetGraphic = backImg;

        // 无图标：仅一段放大的白色文字，居中占满点击区
        var backLabel = MakeLabel(backRt, "T", "退出游戏", 54, FontStyle.Bold);
        backLabel.alignment = TextAnchor.MiddleCenter;
        backLabel.color = new Color(0.96f, 0.98f, 1f, 1f);
        var blrt = backLabel.rectTransform;
        blrt.anchorMin = Vector2.zero;
        blrt.anchorMax = Vector2.one;
        blrt.offsetMin = Vector2.zero;
        blrt.offsetMax = Vector2.zero;

        // —— 球数（气泡下方；仅数字，运行时定位）——
        var ballsBar = new GameObject("BallsBar");
        ballsBar.transform.SetParent(rt, false);
        var bbrt = ballsBar.AddComponent<RectTransform>();
        bbrt.anchorMin = bbrt.anchorMax = new Vector2(0.5f, 0f);
        bbrt.pivot = new Vector2(0.5f, 0f);
        bbrt.anchoredPosition = new Vector2(0f, 72f);   // 2026-12-07 与倒计时整体下移 60
        bbrt.sizeDelta = new Vector2(280f, 80f);

        var ballsLabel = MakeLabel(ballsBar.transform, "BallsNum", "5/5", 56, FontStyle.Bold);
        ballsLabel.alignment = TextAnchor.MiddleCenter;
        var bnrt = ballsLabel.rectTransform;
        bnrt.anchorMin = bnrt.anchorMax = new Vector2(0.5f, 0.5f);
        bnrt.pivot = new Vector2(0.5f, 0.5f);
        bnrt.anchoredPosition = Vector2.zero;
        bnrt.sizeDelta = new Vector2(280f, 80f);

        // —— 本局水滴（中上；图标在上、数字在下，运行时统一重排）——
        var side = new GameObject("SideStats");
        side.transform.SetParent(rt, false);
        var sideRt = side.AddComponent<RectTransform>();
        sideRt.anchorMin = sideRt.anchorMax = sideRt.pivot = new Vector2(0.5f, 1f);
        sideRt.anchoredPosition = new Vector2(0f, -20f);   // 2026-12-07 上移 60，靠近顶边（Canvas 已裁在安全区内）
        sideRt.sizeDelta = new Vector2(420f, 210f);

        var dropRow = new GameObject("DropRow");
        dropRow.transform.SetParent(side.transform, false);
        var drrt = dropRow.AddComponent<RectTransform>();
        drrt.anchorMin = Vector2.zero;
        drrt.anchorMax = Vector2.one;
        drrt.offsetMin = Vector2.zero;
        drrt.offsetMax = Vector2.zero;

        var dropIconGo = new GameObject("Icon");
        dropIconGo.transform.SetParent(dropRow.transform, false);
        var dropIcon = dropIconGo.AddComponent<Image>();
        dropIcon.color = Color.white;
        dropIcon.preserveAspect = true;
        dropIcon.raycastTarget = false;
        var dirt = dropIcon.rectTransform;
        // 顶边锚点定位，但 pivot 居中，保证 DropIconAnim 缩放轴心正确
        dirt.anchorMin = dirt.anchorMax = new Vector2(0.5f, 1f);
        dirt.pivot = new Vector2(0.5f, 0.5f);
        dirt.sizeDelta = new Vector2(96f, 96f);
        dirt.anchoredPosition = new Vector2(0f, -6f - 48f);
        var dropAnim = dropIconGo.AddComponent<DropIconAnim>();
        dropAnim.Init();

        var score = MakeLabel(dropRow.transform, "Num", "0", 60, FontStyle.Bold);   // 2026-12-07 水滴数字缩两号 72→60
        score.alignment = TextAnchor.MiddleCenter;
        var srt = score.rectTransform;
        srt.anchorMin = new Vector2(0f, 0f);
        srt.anchorMax = new Vector2(1f, 0f);
        srt.pivot = new Vector2(0.5f, 0f);
        srt.anchoredPosition = new Vector2(0f, 4f);
        srt.sizeDelta = new Vector2(0f, 88f);

        // —— 泡内数字（跟球，运行时改位置）——
        var cargo = MakeLabel(rt, "Cargo", "0", 28, FontStyle.Bold);
        cargo.alignment = TextAnchor.MiddleCenter;
        cargo.color = new Color(1f, 1f, 1f, 0.98f);
        var crt = cargo.rectTransform;
        crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
        crt.anchoredPosition = Vector2.zero;
        crt.sizeDelta = new Vector2(48f, 48f);

        // —— 看视频加一球：2026-11-28 下线，不再创建按钮节点 ——

        var view = root.AddComponent<TidePlayHudView>();
        view.backButton = backBtn;
        view.aimVideoButton = null;   // 看视频加球已下线
        view.aimVideoLabel = null;
        view.ballsLabel = ballsLabel;
        view.scoreLabel = score;
        view.cargoLabel = cargo;
        view.dropIconRt = dirt;
        view.dropAnim = dropAnim;
        view.ballIcon = null;   // 球数条已去图标，仅保留数字
        view.AttachClock();
        return view;
    }

    /// <summary>
    /// 局内球数下方倒计时（括号数字）：无节点则运行时创建；
    /// 有节点则按 T / Bar/Fill 兜底绑定。旧 Prefab 也能显示。
    /// </summary>
    public void AttachClock()
    {
        var rootRt = transform as RectTransform;
        if (rootRt == null) return;

        var existing = rootRt.Find("RunClock") as RectTransform;
        if (existing == null)
        {
            var go = new GameObject("RunClock");
            go.transform.SetParent(rootRt, false);
            existing = go.AddComponent<RectTransform>();
            existing.anchorMin = existing.anchorMax = new Vector2(0.5f, 0f);
            existing.pivot = new Vector2(0.5f, 0f);
            existing.anchoredPosition = new Vector2(0f, ClockBottomY);
            existing.sizeDelta = new Vector2(240f, 52f);

            var label = MakeLabel(existing, "T", "(1:00)", 34, FontStyle.Bold);
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(0.72f, 0.90f, 0.95f, 1f);
            var lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(0f, 0f);
            lrt.offsetMax = Vector2.zero;
        }
        else
        {
            existing.anchorMin = existing.anchorMax = new Vector2(0.5f, 0f);
            existing.pivot = new Vector2(0.5f, 0f);
            existing.anchoredPosition = new Vector2(0f, ClockBottomY);
            existing.sizeDelta = new Vector2(240f, 52f);
        }

        clockRoot = existing;
        var tTf = existing.Find("T");
        if (tTf == null)
        {
            // 旧 Prefab 有 RunClock 但缺 T：补建文字节点，避免倒计时不显示
            var label = MakeLabel(existing, "T", "(1:00)", 34, FontStyle.Bold);
            tTf = label.transform;
        }
        clockLabel = tTf.GetComponent<Text>();
        if (clockLabel == null)
            clockLabel = existing.GetComponentInChildren<Text>(true);
        if (clockLabel != null)
        {
            clockLabel.gameObject.SetActive(true);
            clockLabel.alignment = TextAnchor.MiddleCenter;
            clockLabel.fontSize = 40;
            if (DepthHUD.UiFontBold != null)
            {
                clockLabel.font = DepthHUD.UiFontBold;
                clockLabel.fontStyle = FontStyle.Normal;
            }
            clockLabel.color = new Color(0.72f, 0.90f, 0.95f, 1f);
            var crt = clockLabel.rectTransform;
            crt.anchorMin = Vector2.zero;
            crt.anchorMax = Vector2.one;
            crt.offsetMin = new Vector2(0f, 0f);
            crt.offsetMax = Vector2.zero;
        }

        // 进度条下线（2026-11-28）：不再创建；旧节点若残留则隐藏
        var barOld = existing.Find("Bar");
        if (barOld != null) barOld.gameObject.SetActive(false);
        clockFill = null;
    }

    /// <summary>看视频加一球按钮：顶部白色图标（S_IconVideo 站位图）+ 下方文字，无下划线。</summary>
    static Button MakeVideoPlusBtn(Transform parent, string name,
        Vector2 anchor, Vector2 anchoredPos, Vector2 size,
        int fontSize, out Text labelText)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        var img = go.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = true;
        var btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = img;

        // 顶部白色图标（S_IconVideo 站位图；缺失时退化为白色圆点）
        var iconGo = new GameObject("VideoIcon");
        iconGo.transform.SetParent(rt, false);
        var iconImg = iconGo.AddComponent<Image>();
        var sp = UiSlices.Get(UiSlices.IconVideo);
        if (sp != null) { iconImg.sprite = sp; iconImg.preserveAspect = true; }
        else iconImg.color = new Color(1f, 1f, 1f, 0.92f);
        iconImg.raycastTarget = false;
        var irt = iconImg.rectTransform;
        irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 1f);
        irt.anchoredPosition = new Vector2(0f, -6f);
        irt.sizeDelta = new Vector2(64f, 64f);

        labelText = MakeLabel(rt, "T", "看视频加一球", fontSize, FontStyle.Bold);
        labelText.alignment = TextAnchor.MiddleCenter;
        var lrt = labelText.rectTransform;
        lrt.anchorMin = new Vector2(0f, 0f);
        lrt.anchorMax = new Vector2(1f, 0f);
        lrt.pivot = new Vector2(0.5f, 0f);
        lrt.anchoredPosition = Vector2.zero;
        lrt.sizeDelta = new Vector2(0f, 44f);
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
