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
    const string VersionLine = "深海助眠 · V1.0";

    const string AdviceBody =
        "抵制不良游戏，拒绝盗版游戏。\n" +
        "注意自我保护，谨防受骗上当。\n" +
        "适度游戏益脑，沉迷游戏伤身。\n" +
        "合理安排时间，享受健康生活。";

    const float FadeSec = 0.45f;
    const float ClickArmSec = 0.55f;

    // 对照 启动界面.psd @ 390×844（仅代码回退布局用）
    const float LogoCenterY = 209.4f;
    const float LogoDesignW = 293f;
    const float LogoDesignH = 172f;
    const float EnterHintCenterY = 579.6f;
    const float AgeCenterY = 623.4f;
    const float AgeSize = 44.5f;
    const float AgeHintCenterY = 660f;
    const float AdviceTitleCenterY = 706.9f;
    const float AdviceTopY = 726f;
    const float AdviceDesignH = 87f;

    static readonly Color Ink = new Color(0.91f, 0.957f, 1f, 1f);
    static readonly Color InkAdvice = new Color(0.91f, 0.957f, 1f, 0.72f);
    static readonly Color InkQuiet = new Color(0.91f, 0.957f, 1f, 0.5f);
    static readonly Color InkFaint = new Color(0.91f, 0.957f, 1f, 0.35f);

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
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        var rootRt = root.GetComponent<RectTransform>() ?? root.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;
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

        var ageHint = MakeText(root.transform, "AgeHint", 11f, FontStyle.Normal,
            TextAnchor.MiddleCenter, InkQuiet);
        PlaceRow(ageHint.rectTransform, AgeHintCenterY, 200f, 20f);
        ageHint.text = AgeLabel;

        var adviceTitle = MakeText(root.transform, "AdviceTitle", 11f, FontStyle.Normal,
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

        var ver = MakeText(root.transform, "Version", 10f, FontStyle.Normal,
            TextAnchor.MiddleCenter, InkFaint);
        PlaceRow(ver.rectTransform, AdviceTopY + AdviceDesignH + 8f, 260f, 18f);
        ver.text = VersionLine;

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
        view.version = ver;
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
