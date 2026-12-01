using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 加载页：透出主玩法深海场景（气泡 + 普通水母 Idle），叠 logo + 进度条。
/// 流程：Loading（进度）→ Cover（同场景 + 忠告/适龄）→ 点击进正式玩法。
/// </summary>
[DefaultExecutionOrder(-510)]
public class BootstrapLoading : MonoBehaviour
{
    public static bool IsVisible { get; private set; }

    const float MinShowSec = 1.6f;
    const float FadeSec = 0.35f;
    // 对照 加载界面.psd @ 390×844（无 logo，仅底部进度细线 + 文案；中部留给 3D 水母）
    const float BarCenterY = 685.8f;
    const float BarDesignW = 313f;
    const float BarDesignH = 2.6f;
    const float TipCenterY = 706.9f;

    static readonly Color Ink = new Color(0.91f, 0.957f, 1f, 1f);
    static readonly Color InkQuiet = new Color(0.91f, 0.957f, 1f, 0.62f);

    CanvasGroup _group;
    Image _barFill;
    RectTransform _barKnob;
    float _barMaxW;
    Text _tip;
    float _progress;
    float _displayProgress;
    float _shownAt;
    bool _closing;
    System.Action _onFinished;

    void Awake()
    {
        IsVisible = true;
        BootstrapCover.Suspending = true;
        AudioListener.volume = 0f;
        _shownAt = Time.unscaledTime;
        Build();
        Debug.Log("[Loading] 透出深海场景 + Idle 水母；进度条完成后进启动页");
        StartCoroutine(HideHudWhileLoading());
    }

    IEnumerator HideHudWhileLoading()
    {
        for (int i = 0; i < 40 && IsVisible; i++)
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

    void Update()
    {
        if (_closing) return;
        if (AudioListener.volume > 0f)
            AudioListener.volume = 0f;

        _displayProgress = Mathf.MoveTowards(
            _displayProgress, Mathf.Clamp01(_progress),
            Time.unscaledDeltaTime * 0.85f);

        if (_barFill != null)
        {
            var sd = _barFill.rectTransform.sizeDelta;
            sd.x = _barMaxW * _displayProgress;
            _barFill.rectTransform.sizeDelta = sd;
            if (_barKnob != null)
            {
                _barKnob.anchoredPosition = new Vector2(sd.x, 0f);
                _barKnob.gameObject.SetActive(_displayProgress > 0.001f);
            }
        }
    }

    public void SetProgress(float p, string tip = null)
    {
        _progress = Mathf.Clamp01(Mathf.Max(_progress, p));
        _displayProgress = _progress;
        if (tip != null && _tip != null)
            _tip.text = tip;
    }

    /// <summary>引导完成：等最短展示 + 进度条跑满后淡出，再回调挂启动页。</summary>
    public void Finish(System.Action onFinished)
    {
        if (_closing) return;
        _onFinished = onFinished;
        SetProgress(1f, "游戏加载中…");
        StartCoroutine(FinishRoutine());
    }

    IEnumerator FinishRoutine()
    {
        while (_displayProgress < 0.995f)
            yield return null;

        float left = MinShowSec - (Time.unscaledTime - _shownAt);
        if (left > 0f)
            yield return new WaitForSecondsRealtime(left);

        _closing = true;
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

        IsVisible = false;
        var cb = _onFinished;
        if (_group != null)
            Destroy(_group.gameObject);
        Destroy(this);
        cb?.Invoke();
    }

    void Build()
    {
        var root = new GameObject("BootstrapLoading");
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120; // 高于 Cover(100) / HUD(20)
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

        _group = root.AddComponent<CanvasGroup>();
        _group.alpha = 1f;
        _group.blocksRaycasts = true;

        if (FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // 透出深海：不画 logo / 实心底；中部留给 3D 水母 Idle
        // 光感细线进度条
        _barMaxW = UiSlices.D(BarDesignW);
        var track = UiGlowBar.BuildTrack(root.transform, "BarTrack",
            new Color(0.45f, 0.52f, 0.62f, 0.4f));
        PlaceRow(track.rectTransform, BarCenterY, BarDesignW, BarDesignH);

        _barFill = UiGlowBar.BuildHorizontalFill(track.transform, "BarFill", stretch: false);
        var frt = _barFill.rectTransform;
        frt.anchorMin = new Vector2(0f, 0.5f);
        frt.anchorMax = new Vector2(0f, 0.5f);
        frt.pivot = new Vector2(0f, 0.5f);
        frt.anchoredPosition = Vector2.zero;
        frt.sizeDelta = new Vector2(0f, UiSlices.D(BarDesignH));

        var knob = UiGlowBar.CreateKnob(track.transform, "BarKnob", 10f);
        _barKnob = knob.rectTransform;
        _barKnob.anchorMin = _barKnob.anchorMax = new Vector2(0f, 0.5f);
        _barKnob.pivot = new Vector2(0.5f, 0.5f);
        _barKnob.anchoredPosition = Vector2.zero;
        knob.raycastTarget = false;
        knob.gameObject.SetActive(false);

        UiGlowBar.BindHorizontal(track.gameObject, track, _barFill, knob);

        _tip = MakeText(root.transform, "Tip", 12f, FontStyle.Normal, TextAnchor.MiddleCenter, InkQuiet);
        PlaceRow(_tip.rectTransform, TipCenterY, 200f, 28f);
        _tip.text = "游戏加载中…";
        var tipOutline = _tip.gameObject.AddComponent<Outline>();
        tipOutline.effectColor = new Color(0f, 0.05f, 0.1f, 0.5f);
        tipOutline.effectDistance = UiSlices.Ds(1f, -1f);
    }

    static Image MakeSolid(Transform parent, string name, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        var img = go.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static void PlaceRow(RectTransform rt, float designCenterY, float designW, float designH)
    {
        UiSlices.Anchor(rt,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -UiSlices.D(designCenterY)),
            UiSlices.Ds(designW, designH));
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

    void OnDestroy()
    {
        if (IsVisible)
            IsVisible = false;
    }
}
