using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 启动首屏：游戏场景 + Idle 水母作底，叠 logo / 忠告 / 适龄 / 进入提示。
/// Prefab：可调 logo / 任意点击 / Underline（S_OrnDepth）/ 适龄 / 忠告。
/// Underline 用花纹图，勿再用 1.5px 白条；手工改 Sprite 后勿无「生成启动页 Prefab」覆盖。
/// </summary>
[DefaultExecutionOrder(-500)]
public class BootstrapCover : MonoBehaviour
{
    public static bool IsVisible { get; private set; }

    /// <summary>加载页 / 启动页期间为 true。全局音量由启动流程独占。</summary>
    public static bool Suspending { get; set; }

    public const string PrefabResource = "UI/Prefabs/BootstrapCover";

    const string PrefFirst = "sb_cover_first";
    const string EnterHint = "任意点击开上浮";
    const string AgeLabel = "适龄提示 8+";

    const string AdviceBody =
        "抵制不良游戏，拒绝盗版游戏。\n" +
        "注意自我保护，谨防受骗上当。\n" +
        "适度游戏益脑，沉迷游戏伤身。\n" +
        "合理安排时间，享受健康生活。";

    const float FadeSec = 0.45f;
    const float ClickArmSec = 0.55f;

    // 对照 启动界面.psd @ 390×844（仅代码回退布局用）
    // Logo 原 209.4；EnterHint 原 579.6，先后上移到 555.6 → 523.6。
    // 最近一次依据 Play 实测：安全区压缩后下划线可视底缘 763.0px、8+ 徽章可视顶缘
    // 825.3px（1284×2778 / scale 1.7115），仍有 18.9 设计 px 重叠，故再上移 32 设计 px。
    const float LogoCenterY = 196.4f;
    const float LogoDesignW = 293f;
    const float LogoDesignH = 172f;
    const float EnterHintCenterY = 523.6f;
    const float AgeCenterY = 623.4f;
    const float AgeSize = 44.5f;
    const float AgeHintCenterY = 660f;
    const float AdviceTitleCenterY = 706.9f;
    const float AdviceTopY = 726f;
    const float AdviceDesignH = 87f;
    /// <summary>适龄提示 / 忠告标题字号（设计稿 px）：11 → 12，提升审批可见性。</summary>
    const float SubCaptionDesignSize = 12f;
    /// <summary>设计稿屏高（390×844）。</summary>
    const float DesignScreenH = 844f;
    const string BottomGroupName = "BottomGroup";
    /// <summary>健康忠告正文底边距（设计稿 px）：844 − (726 + 87) = 31，BottomGroup 底边即锚在此处。</summary>
    const float AdviceBottomMargin = 31f;

    // —— BottomGroup 组内坐标（设计稿 px，相对组底边）——
    /// <summary>AdviceBody 底边：与组底重合。</summary>
    const float GroupBodyBottom = 0f;
    /// <summary>AdviceTitle 中心：844 − 706.9 − 31。</summary>
    const float GroupTitleCenter = DesignScreenH - AdviceTitleCenterY - AdviceBottomMargin;
    /// <summary>代码回退路径 AgeBadge / AgeHint 中心距组底（各自沿用代码常量现状）。</summary>
    const float GroupAgeCenterCode = DesignScreenH - AgeCenterY - AdviceBottomMargin;
    const float GroupAgeHintCenterCode = DesignScreenH - AgeHintCenterY - AdviceBottomMargin;
    /// <summary>Prefab 烘焙现状 AgeBadge / AgeHint 中心距组底：参考 px 距根顶 ÷K 后折算。</summary>
    const float GroupAgeCenterPrefab = DesignScreenH - 1248f / UiSlices.K - AdviceBottomMargin;
    const float GroupAgeHintCenterPrefab = DesignScreenH - 1318.3854f / UiSlices.K - AdviceBottomMargin;

    static readonly Color Ink = new Color(0.91f, 0.957f, 1f, 1f);
    static readonly Color InkAdvice = new Color(0.91f, 0.957f, 1f, 0.72f);
    static readonly Color InkQuiet = new Color(0.91f, 0.957f, 1f, 0.5f);

    CanvasGroup _group;
    bool _closing;
    bool _holdingSilence = true;
    bool _clickArmed;
    bool _restored;

    void Awake()
    {
        IsVisible = true;
        Suspending = true;
        AudioListener.volume = 0f;

        Build();
        Debug.Log("[Cover] 启动页：透出深海 + 普通水母 Idle；任意点击开上浮");

        StartCoroutine(HoldSilence());
        StartCoroutine(ArmClicks());
        StartCoroutine(HideHudWhileCover());
    }

    IEnumerator ArmClicks()
    {
        yield return new WaitForSecondsRealtime(ClickArmSec);
        _clickArmed = true;
    }

    IEnumerator HoldSilence()
    {
        while (_holdingSilence)
        {
            if (AudioListener.volume > 0f)
                AudioListener.volume = 0f;
            yield return null;
        }
    }

    IEnumerator HideHudWhileCover()
    {
        for (int i = 0; i < 30 && IsVisible; i++)
        {
            var hud = FindObjectOfType<DepthHUD>();
            if (hud != null)
            {
                hud.SetHudVisible(false);
                yield break;
            }
            yield return null;
        }
    }

    void Build()
    {
        EnsureEventSystem();

        BootstrapCoverView view = null;
        var prefab = Resources.Load<GameObject>(PrefabResource);
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab);
            go.name = "BootstrapCover";
            view = go.GetComponent<BootstrapCoverView>();
            UiSafeArea.Ensure(go);
        }

        if (view == null)
        {
            Debug.LogWarning("[Cover] 未找到 Resources/" + PrefabResource +
                             "，回退代码构建。请跑：SleepBug → 生成启动页 Prefab");
            view = BuildCodeRoot().GetComponent<BootstrapCoverView>();
        }

        ApplyView(view);
        WireHit(view);
    }

    /// <summary>供编辑器菜单烘焙 Prefab。</summary>
    public static GameObject CreateHierarchyForPrefab()
    {
        var host = new GameObject("_CoverBakeHost");
        host.SetActive(false); // 延后 Awake，避免再 Build 一遍
        var cover = host.AddComponent<BootstrapCover>();
        var root = cover.BuildCodeRoot();
        Object.DestroyImmediate(host);
        return root;
    }

    GameObject BuildCodeRoot()
    {
        var root = new GameObject("BootstrapCover");

        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = UiSlices.RefRes;
        scaler.matchWidthOrHeight = 1f;   // 高度优先：纵向按屏高缩放，iPad 竖屏不裁上下
        root.AddComponent<GraphicRaycaster>();
        root.AddComponent<UiSafeArea>();

        var rootRt = root.GetComponent<RectTransform>() ?? root.AddComponent<RectTransform>();
        UiSafeArea.StretchFull(rootRt);
        rootRt.localScale = Vector3.one;

        _group = root.AddComponent<CanvasGroup>();
        _group.alpha = 1f;
        _group.blocksRaycasts = true;
        _group.interactable = true;

        var hitGo = new GameObject("HitFull");
        hitGo.transform.SetParent(root.transform, false);
        var hit = hitGo.AddComponent<Image>();
        hit.sprite = UiSlices.White();
        hit.color = new Color(0f, 0f, 0f, 0.01f);
        hit.raycastTarget = true;
        StretchFull(hit.rectTransform);
        UiSafeArea.StretchToScreen(hit.rectTransform);
        var hitBtn = hitGo.AddComponent<Button>();
        hitBtn.transition = Selectable.Transition.None;

        Image logoImg = null;
        Text titleFallback = null;
        if (UiSlices.Has(UiSlices.Logo))
        {
            logoImg = UiSlices.NewImage(root.transform, "Logo", UiSlices.Logo, false);
            logoImg.color = Color.white;
            logoImg.preserveAspect = true;
            PlaceRow(logoImg.rectTransform, LogoCenterY, LogoDesignW, LogoDesignH);
        }
        else
        {
            titleFallback = MakeText(root.transform, "TitleFallback", 34f, FontStyle.Bold,
                TextAnchor.MiddleCenter, Ink);
            PlaceRow(titleFallback.rectTransform, 110f, 320f, 48f);
            titleFallback.text = "深海助眠";
        }

        var hint = MakeText(root.transform, "EnterHint", 15f, FontStyle.Normal,
            TextAnchor.MiddleCenter, Ink);
        PlaceRow(hint.rectTransform, EnterHintCenterY, 220f, 28f);
        hint.text = EnterHint;
        var hintOutline = hint.gameObject.AddComponent<Outline>();
        hintOutline.effectColor = new Color(0f, 0.05f, 0.1f, 0.55f);
        hintOutline.effectDistance = UiSlices.Ds(1f, -1f);
        var underline = UiOpenStyle.AddOrnDepthUnderline(hint.transform, 180f, 20f, 6f);

        Image ageImg = null;
        if (UiSlices.Has(UiSlices.Age8))
        {
            ageImg = UiSlices.NewImage(root.transform, "AgeBadge", UiSlices.Age8, false);
            ageImg.color = new Color(1f, 1f, 1f, 0.9f);
            PlaceRow(ageImg.rectTransform, AgeCenterY, AgeSize, AgeSize);
        }

        var ageHint = MakeText(root.transform, "AgeHint", SubCaptionDesignSize, FontStyle.Normal,
            TextAnchor.MiddleCenter, InkQuiet);
        PlaceRow(ageHint.rectTransform, AgeHintCenterY, 200f, 20f);
        ageHint.text = AgeLabel;

        var adviceTitle = MakeText(root.transform, "AdviceTitle", SubCaptionDesignSize, FontStyle.Normal,
            TextAnchor.MiddleCenter, InkQuiet);
        PlaceRow(adviceTitle.rectTransform, AdviceTitleCenterY, 300f, 18f);
        adviceTitle.text = "《健康游戏忠告》";

        var advice = MakeText(root.transform, "AdviceBody", 10f, FontStyle.Normal,
            TextAnchor.UpperCenter, InkAdvice);
        advice.text = AdviceBody;
        advice.lineSpacing = 1.4f;
        advice.horizontalOverflow = HorizontalWrapMode.Wrap;
        advice.verticalOverflow = VerticalWrapMode.Overflow;
        PlaceRowTop(advice.rectTransform, AdviceTopY, 340f, AdviceDesignH);
        // 不再单独底边锚定：底部 4 个元素统一收进 BottomGroup。
        // 版本号整行已移除，不再创建。

        BuildBottomGroup(root.transform,
            ageImg != null ? ageImg.rectTransform : null,
            ageHint, adviceTitle, advice, false);

        var view = root.AddComponent<BootstrapCoverView>();
        view.canvas = canvas;
        view.canvasGroup = _group;
        view.hitFull = hitBtn;
        view.logo = logoImg != null ? logoImg.rectTransform : null;
        view.titleFallback = titleFallback;
        view.enterHint = hint;
        view.enterUnderline = underline != null ? underline.rectTransform : null;
        view.ageBadge = ageImg != null ? ageImg.rectTransform : null;
        view.ageHint = ageHint;
        view.adviceTitle = adviceTitle;
        view.adviceBody = advice;
        // view.version 保持 null（字段保留，避免 Prefab 序列化 missing 引用）
        return root;
    }

    void ApplyView(BootstrapCoverView view)
    {
        if (view == null) return;
        _group = view.canvasGroup != null ? view.canvasGroup : view.GetComponent<CanvasGroup>();
        if (_group == null)
        {
            _group = view.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 1f;
            _group.blocksRaycasts = true;
            _group.interactable = true;
        }

        // Prefab 与代码构建根统一：底部 4 个元素收进同一个底边锚定容器，
        // 安全区把根底上移时整组一起上移，组内不再错位重叠。
        BuildBottomGroup(view.transform, view.ageBadge, view.ageHint,
            view.adviceTitle, view.adviceBody, true);
        // 版本号整行下线：Prefab 里仍保留 Version 节点（避免序列化悬空），运行时销毁。
        if (view.version != null)
        {
            Destroy(view.version.gameObject);
            view.version = null;
        }
        // 全屏点击板铺到物理屏幕（Prefab 与代码构建根一致）。
        UiSafeArea.StretchToScreen(view.hitFull != null ? view.hitFull.transform as RectTransform : null);
    }

    void WireHit(BootstrapCoverView view)
    {
        if (view == null || view.hitFull == null) return;
        view.hitFull.onClick.RemoveAllListeners();
        view.hitFull.onClick.AddListener(RequestEnter);
        view.hitFull.transition = Selectable.Transition.None;
    }

    static void EnsureEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    void RequestEnter()
    {
        if (!_clickArmed) return;
        ForceEnter();
    }

    void ForceEnter()
    {
        if (_closing) return;
        _closing = true;
        if (PlayerPrefs.GetInt(PrefFirst, 1) == 1)
        {
            PlayerPrefs.SetInt(PrefFirst, 0);
            PlayerPrefs.Save();
        }
        StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        if (_group != null)
            _group.blocksRaycasts = false;

        float t = 0f;
        float start = _group != null ? _group.alpha : 1f;
        while (t < FadeSec)
        {
            t += Time.unscaledDeltaTime;
            if (_group != null)
                _group.alpha = Mathf.Lerp(start, 0f, Mathf.Clamp01(t / FadeSec));
            yield return null;
        }

        RestoreAudio();
        var hud = FindObjectOfType<DepthHUD>();
        if (hud != null) hud.SetHudVisible(true);

        if (_group != null)
            Destroy(_group.gameObject);
        Destroy(this);
    }

    void RestoreAudio()
    {
        if (_restored) return;
        _restored = true;
        _holdingSilence = false;
        IsVisible = false;
        Suspending = false;
        AudioListener.volume = (SleepBugAudio.I != null && SleepBugAudio.I.Muted) ? 0f : 1f;
    }

    void OnDestroy()
    {
        bool needHud = IsVisible || _closing;
        RestoreAudio();
        if (needHud)
        {
            var hud = FindObjectOfType<DepthHUD>();
            if (hud != null) hud.SetHudVisible(true);
        }
    }

    static void PlaceRow(RectTransform rt, float designCenterY, float designW, float designH)
    {
        UiSlices.Anchor(rt,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -UiSlices.D(designCenterY)),
            UiSlices.Ds(designW, designH));
    }

    static void PlaceRowTop(RectTransform rt, float designTopY, float designW, float designH)
    {
        UiSlices.Anchor(rt,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -UiSlices.D(designTopY)),
            UiSlices.Ds(designW, designH));
    }

    /// <summary>
    /// 把适龄徽章、适龄提示、忠告标题、四行正文收进同一个底边锚定容器
    /// （BottomGroup，anchor/pivot 均在根底边）。安全区根底上移时整组一起上移，
    /// 组内相对顺序与间距不变，不再出现「上半截顶锚 + 下半截底锚」的错位重叠。
    /// 组底 = 忠告正文底边（距根底 31 设计 px），版本号已下线、不再入组。
    /// </summary>
    /// <param name="prefabMetrics">
    /// true：Prefab 实例化路径，AgeBadge / AgeHint 沿用烘焙现状；
    /// false：代码回退路径，沿用设计稿常量。<see cref="ApplyView"/> 对已建组直接跳过，
    /// 两条路径不会互相覆盖。
    /// </param>
    static void BuildBottomGroup(Transform root, RectTransform badge, Text ageHint,
        Text adviceTitle, Text adviceBody, bool prefabMetrics)
    {
        // 以忠告正文判空：版本号移除后它才是底部组的必填元素。
        if (root == null || adviceBody == null) return;
        if (root.Find(BottomGroupName) != null) return; // 代码路径已建好，勿二次搬运

        var go = new GameObject(BottomGroupName);
        go.transform.SetParent(root, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, UiSlices.D(AdviceBottomMargin));

        float ageCenter = prefabMetrics ? GroupAgeCenterPrefab : GroupAgeCenterCode;
        float ageHintCenter = prefabMetrics ? GroupAgeHintCenterPrefab : GroupAgeHintCenterCode;

        // 容器高度只需覆盖徽章顶边，组内子元素各自按底边定位。
        rt.sizeDelta = UiSlices.Ds(390f, ageCenter + AgeSize * 0.5f);

        AttachToGroupBottom(rt, badge, ageCenter, true);
        AttachToGroupBottom(rt, ageHint != null ? ageHint.rectTransform : null,
            ageHintCenter, true);
        AttachToGroupBottom(rt, adviceTitle != null ? adviceTitle.rectTransform : null,
            GroupTitleCenter, true);
        AttachToGroupBottom(rt, adviceBody != null ? adviceBody.rectTransform : null,
            GroupBodyBottom, false);
    }

    /// <summary>子元素统一改挂组内底边：centerAnchored=true 按中心定位，否则按底边定位。</summary>
    static void AttachToGroupBottom(RectTransform group, RectTransform child,
        float designY, bool centerAnchored)
    {
        if (group == null || child == null) return;
        child.SetParent(group, false);
        child.anchorMin = new Vector2(0.5f, 0f);
        child.anchorMax = new Vector2(0.5f, 0f);
        child.pivot = new Vector2(0.5f, centerAnchored ? 0.5f : 0f);
        child.anchoredPosition = new Vector2(0f, UiSlices.D(designY));
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
    }

    static Text MakeText(Transform parent, string goName, float designSize,
        FontStyle style, TextAnchor align, Color color)
    {
        var go = new GameObject(goName);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        var t = go.AddComponent<Text>();
        bool wantBold = style == FontStyle.Bold;
        Font bf = DepthHUD.UiFontBold;
        if (wantBold && bf != null)
        {
            t.font = bf;
            t.fontStyle = FontStyle.Normal;
        }
        else
        {
            t.font = DepthHUD.UiFont;
            t.fontStyle = style;
        }
        t.fontSize = Mathf.RoundToInt(UiSlices.D(designSize));
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = false;
        return t;
    }
}
