using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
using WeChatWASM;
#endif

/// <summary>
/// 深海榜：同一 UiModalShell + RankContent。
/// 指标 Tab：深度 / 水滴 / 清理 / 潮涌；一期仅总榜（日/周周期 Tab 隐藏）。
/// 真机拉取服务端全服总榜（RankServer → 云函数 sleepbugRank）并用主域行列表渲染真实上榜者（不补假人）；
/// 编辑器/非微信走本地 Stub 行看排版；行内带头像位，头像 URL 为空或加载失败时回退首字占位。
/// 开放数据域好友榜通路已停用（开放域 JS 本身不改）。
/// </summary>
public class RankPanel : MonoBehaviour
{
    public const string PrefabRes = "UI/Prefabs/RankContent";
    const string PrefLastWeek = "sb_rank_last_week_key";
    const string PrefLastStubRank = "sb_rank_last_stub_rank";

    // 文案稿 2.4 / 2.5 常量
    public const string TxtSubtitle = "看看好友都浮到了多深处";
    public const string TxtEmptyList = "还没有好友上浮，你先游到前面去";
    public const string TxtSelfUnranked = "再上浮一点，就能上榜了";
    public const string TxtUnranked = "没上榜";

    // Tab / 列表布局（设计稿像素，运行时 × UiSlices.K）
    const float PeriodTabTopDesign = -12f;  // 原 18，再上移 30，拉开与指标 Tab 间距
    const float MetricTabTopDesign = 54f;   // 原 64，再上移 10，保持与周期 Tab 4px 间距
    const float ListTopDesign = 90f;        // 原 100，随 Tab 上提，保持 4px 间距
    const float ListBottomDesign = 104f;
    const int TabFontDesignSize = 18;       // 原 15，放大 20%
    const float StubRowSpacingDesign = 4f;  // 与 EnsureStubLayout 的 spacing 保持一致
    const float StubRowsPerScreen = 9f;
    const float StubScrollAnimDuration = 0.75f; // 点击我的卡定位自身行：固定约 0.75 秒加速快滑
    // 编辑器 Stub 列表滑动滴声（仅主域手势拖动及惯性滚动）
    // 总开关：false 关闭滑动滴声（保留 Tab/按钮点按音）；改回 true 即恢复原滴声
    private const bool EnableScrollTickSfx = false;
    const float StubScrollTickMinInterval = 0.1f;
    const float StubScrollTickVolume = 0.22f;
    const float StubScrollTickPitchMin = 0.94f;
    const float StubScrollTickPitchMax = 1.12f;
    const float StubScrollInertiaStopSpeed = 8f;

    static readonly Color TabActiveColor = new Color(0.91f, 0.957f, 1f, 1f);
    static readonly Color TabInactiveColor = new Color(0.62f, 0.72f, 0.82f, 0.42f);
    public const string TxtLoading = "海流里翻一翻排名…";
    public const string TxtLoadFail = "排名没跟上，稍后再试";
    public const string TxtMilestoneOverpass = "你超过了一位好友";
    public const string TxtMilestoneTop1 = "你现在是好友里浮得最深的";
    public const string TxtMilestoneNewWeek = "新的一周，重新上浮";
    public const string TxtNicknameLink = "（去设置修改昵称）";
    const string NicknameLinkName = "NicknameLink";
    // 改名入口：卡外下方一行（独立 Button，挂内容根）
    const float NicknameLinkWidthDesign = 150f;
    const float NicknameLinkHeightDesign = 20f;
    const int NicknameLinkFontDesign = 13;
    const float NicknameLinkBottomDesign = 4f;  // 入口底边距内容底
    const float MyCardBottomDesign = 30f;       // 卡底 = 入口顶(24) + 间距 6；卡顶 102 < ListBottom 104
    // 自身行高亮与分隔线 Sep 对齐的几何（每侧缩进 / 上下内缩）
    const float RowSideInsetDesign = 8f;
    const float RowPlateVInsetDesign = 2f;

    static RankPanel _instance;

    RankContentView _content;
    bool _pageLive;
    readonly List<GameObject> _stubRows = new List<GameObject>();
    int _stubSelfIndex = -1;
    bool _stubHasSelf;
    float _stubViewportHeightCache;
    bool _stubBuilt;
    RankPeriod _period = RankPeriod.Total;
    RankMetric _metric = RankMetric.Depth;
    bool _serverFetched;
    int _serverMyRank;
    int _serverMyScore;
    string _serverMyOpenid = "";
    int _rankRequestSeq;
    float _nextCardRefresh;
    Coroutine _loadingHide;
    Coroutine _scrollAnim;
    int _stubLastTickRow = -1;
    float _stubLastTickAt = -999f;
    bool _stubGestureActive;
    readonly Dictionary<string, Texture2D> _avatarTextures = new Dictionary<string, Texture2D>();

    public static bool IsOpen => UiModalHost.CurrentId == "rank" || UiModalHost.IsPageActive("rank");

    public static void Open()
    {
        EnsureInstance();
        _instance.Show();
    }

    public static void Close()
    {
        if (IsOpen) UiModalHost.CloseAll(restoreHud: true);
    }

    static void EnsureInstance()
    {
        if (_instance != null) return;
        var host = new GameObject("RankPanelHost");
        DontDestroyOnLoad(host);
        _instance = host.AddComponent<RankPanel>();
    }

    void Show()
    {
        _period = RankPeriod.Total;
        _metric = RankMetric.Depth;
        ResetServerState();
        UiModalHost.Show(new UiModalHost.Page
        {
            Id = "rank",
            Title = "深海榜",
            ShowTabs = false,
            ShowFooter = false,
            Build = parent =>
            {
                _content = BuildOrLoadContent(parent);
                WireContent(_content);
                return _content != null ? _content.gameObject : null;
            },
            OnShown = () =>
            {
                _pageLive = true;
                RefreshTabs();
                RefreshMyCard();
                RefreshMilestoneOnOpen();
                RankBridge.Ensure().OnRankPanelOpened();
                StartCoroutine(ShowFriendListNextFrame());
            },
            OnHidden = () =>
            {
                _pageLive = false;
                StopLoadingCoroutine();
                StopScrollAnim();
                HideOpenData(force: true);
                ClearStubRows();
                _content = null;
            },
        });
    }

    void OnDestroy()
    {
        StopLoadingCoroutine();
        StopScrollAnim();
        HideOpenData(force: true);
        foreach (var kv in _avatarTextures)
            if (kv.Value != null) Destroy(kv.Value);
        _avatarTextures.Clear();
        if (_instance == this) _instance = null;
    }

    void OnApplicationPause(bool pause)
    {
        if (pause)
        {
            HideOpenData(force: true);
        }
        else if (_pageLive)
        {
            StartCoroutine(ShowFriendListNextFrame());
        }
    }

    void Update()
    {
        if (!_pageLive) return;
        UpdateStubScrollGesture();
        if (Time.unscaledTime >= _nextCardRefresh)
        {
            _nextCardRefresh = Time.unscaledTime + 1f;
            RefreshMyCard();
        }
#if UNITY_ANDROID || UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SleepBugAudio.I?.Ui();
            Close();
        }
#endif
    }

    RankContentView BuildOrLoadContent(RectTransform parent)
    {
        var prefab = Resources.Load<GameObject>(PrefabRes);
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab, parent, false);
            go.name = "RankContent";
            UiModalShell.StretchToContentRoot(go.transform as RectTransform);
            var view = go.GetComponent<RankContentView>();
            if (view != null) return view;
        }
        return BuildContentCode(parent);
    }

    void WireContent(RankContentView c)
    {
        if (c == null) return;
        if (c.listFrame != null && c.listFrame.GetComponent<RectMask2D>() == null)
            c.listFrame.gameObject.AddComponent<RectMask2D>();
        if (c.subtitleText != null)
        {
            c.subtitleText.text = "";
            c.subtitleText.gameObject.SetActive(false);
        }
        if (c.milestoneText != null)
        {
            c.milestoneText.text = "";
            c.milestoneText.gameObject.SetActive(false);
        }
        if (c.myRankHint != null)
        {
            c.myRankHint.text = "";
            c.myRankHint.gameObject.SetActive(false);
        }
        if (c.dayTabLabel != null) c.dayTabLabel.text = "日";
        if (c.weekTabLabel != null) c.weekTabLabel.text = "周";
        if (c.monthTabLabel != null) c.monthTabLabel.text = "总";
        if (c.depthTabLabel != null) c.depthTabLabel.text = "深度";
        if (c.dropTabLabel != null) c.dropTabLabel.text = "水滴";
        if (c.cleanupTabLabel != null) c.cleanupTabLabel.text = "清理";
        EnsureTideTab(c);
        if (c.tideTabLabel != null) c.tideTabLabel.text = "潮涌";

        ApplyTabLayout(c);
        c.dayTabUnderline = EnsureTabUnderline(c.dayTab);
        c.weekTabUnderline = EnsureTabUnderline(c.weekTab);
        c.monthTabUnderline = EnsureTabUnderline(c.monthTab);
        c.myCardButton = EnsureMyCardButton(c);
        EnsureNicknameEditLink(c);

        // 一期只做总榜：隐藏日/周周期 Tab（纯表现，逻辑上固定 RankPeriod.Total）。
        if (c.dayTab != null) c.dayTab.gameObject.SetActive(false);
        if (c.weekTab != null) c.weekTab.gameObject.SetActive(false);
        BindTab(c.dayTab, () => OnPeriodTab(RankPeriod.Day));
        BindTab(c.weekTab, () => OnPeriodTab(RankPeriod.Week));
        BindTab(c.monthTab, () => OnPeriodTab(RankPeriod.Total));
        BindTab(c.depthTab, () => OnMetricTab(RankMetric.Depth));
        BindTab(c.dropTab, () => OnMetricTab(RankMetric.Droplets));
        BindTab(c.cleanupTab, () => OnMetricTab(RankMetric.Cleanup));
        BindTab(c.tideTab, () => OnMetricTab(RankMetric.Tide));
        BindTab(c.myCardButton, OnMyCardClicked);
        WireStubScrollTicks(c);
    }

    void WireStubScrollTicks(RankContentView c)
    {
        if (c == null || c.scroll == null) return;
        c.scroll.onValueChanged.RemoveListener(OnStubScrollValueChanged);
        c.scroll.onValueChanged.AddListener(OnStubScrollValueChanged);
        ResetStubScrollTick();
    }

    /// <summary>旧 Prefab 不含第四项指标 Tab：运行时按同一套 MakeTabButton 动态补建「潮涌」。</summary>
    static void EnsureTideTab(RankContentView c)
    {
        if (c == null) return;
        if (c.tideTab == null)
        {
            var root = c.transform as RectTransform;
            if (root == null) return;
            Text label;
            c.tideTab = MakeTabButton(root, "TideTab", "潮涌", 144f, MetricTabTopDesign, out label);
            c.tideTabLabel = label;
        }
        else if (c.tideTabLabel == null)
        {
            c.tideTabLabel = c.tideTab.GetComponentInChildren<Text>(true);
        }
    }

    static void ApplyTabLayout(RankContentView c)
    {
        SetTopAnchoredY(c.dayTab, -UiSlices.D(PeriodTabTopDesign));
        SetTopAnchoredY(c.weekTab, -UiSlices.D(PeriodTabTopDesign));
        // 仅保留「总」周期 Tab，居中显示。
        SetTopAnchoredPos(c.monthTab, 0f, -UiSlices.D(PeriodTabTopDesign));
        // 四枚指标 Tab 横排均分：-144 / -48 / 48 / 144
        SetTopAnchoredPos(c.depthTab, -UiSlices.D(144f), -UiSlices.D(MetricTabTopDesign));
        SetTopAnchoredPos(c.dropTab, -UiSlices.D(48f), -UiSlices.D(MetricTabTopDesign));
        SetTopAnchoredPos(c.cleanupTab, UiSlices.D(48f), -UiSlices.D(MetricTabTopDesign));
        SetTopAnchoredPos(c.tideTab, UiSlices.D(144f), -UiSlices.D(MetricTabTopDesign));

        ApplyTabFont(c.dayTabLabel);
        ApplyTabFont(c.weekTabLabel);
        ApplyTabFont(c.monthTabLabel);
        ApplyTabFont(c.depthTabLabel);
        ApplyTabFont(c.dropTabLabel);
        ApplyTabFont(c.cleanupTabLabel);
        ApplyTabFont(c.tideTabLabel);

        if (c.listFrame != null)
        {
            c.listFrame.offsetMin = new Vector2(UiSlices.D(2f), UiSlices.D(ListBottomDesign));
            c.listFrame.offsetMax = new Vector2(-UiSlices.D(2f), -UiSlices.D(ListTopDesign));
        }
    }

    static void SetTopAnchoredY(RectTransform rt, float y)
    {
        if (rt == null) return;
        var p = rt.anchoredPosition;
        p.y = y;
        rt.anchoredPosition = p;
    }

    static void SetTopAnchoredPos(RectTransform rt, float x, float y)
    {
        if (rt == null) return;
        rt.anchoredPosition = new Vector2(x, y);
    }

    static void SetTopAnchoredPos(Button btn, float x, float y)
    {
        SetTopAnchoredPos(btn != null ? btn.transform as RectTransform : null, x, y);
    }

    static void SetTopAnchoredY(Button btn, float y)
    {
        SetTopAnchoredY(btn != null ? btn.transform as RectTransform : null, y);
    }

    static void ApplyTabFont(Text label)
    {
        if (label == null) return;
        label.fontSize = Mathf.RoundToInt(UiSlices.D(TabFontDesignSize));
    }

    static Image EnsureTabUnderline(Button tab)
    {
        if (tab == null) return null;
        var tr = tab.transform as RectTransform;
        var child = tab.transform.Find("Underline") as RectTransform;
        if (child == null)
        {
            var go = new GameObject("Underline");
            go.transform.SetParent(tab.transform, false);
            child = go.AddComponent<RectTransform>();
        }
        var img = child.GetComponent<Image>();
        if (img == null) img = child.gameObject.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.raycastTarget = false;
        img.color = TabActiveColor;
        float tabW = tr != null && tr.sizeDelta.x > 1f ? tr.sizeDelta.x : UiSlices.D(84f);
        child.anchorMin = new Vector2(0.5f, 0f);
        child.anchorMax = new Vector2(0.5f, 0f);
        child.pivot = new Vector2(0.5f, 0.5f);
        child.anchoredPosition = new Vector2(0f, UiSlices.D(1f));
        child.sizeDelta = new Vector2(tabW * 0.6f, Mathf.Max(1f, UiSlices.D(2f)));
        child.gameObject.SetActive(false);
        return img;
    }

    static Button EnsureMyCardButton(RankContentView c)
    {
        if (c == null) return null;
        var cardRt = c.transform.Find("MyCard") as RectTransform;
        if (cardRt == null) return null;
        var hit = cardRt.GetComponent<Image>();
        if (hit == null)
        {
            hit = cardRt.gameObject.AddComponent<Image>();
            hit.sprite = UiSlices.White();
        }
        hit.color = new Color(1f, 1f, 1f, 0.001f);
        hit.raycastTarget = true;
        foreach (var g in cardRt.GetComponentsInChildren<Graphic>(true))
        {
            if (g != null && g != hit) g.raycastTarget = false;
        }
        var btn = cardRt.GetComponent<Button>();
        if (btn == null) btn = cardRt.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hit;
        return btn;
    }

    static void BindTab(Button btn, System.Action onClick)
    {
        if (btn == null) return;
        UiButtonPressSound.Attach(btn, PressSoundKind.Ui);
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => onClick?.Invoke());
    }

    /// <summary>供编辑器烘焙 RankContent Prefab。</summary>
    public static GameObject CreateContentHierarchyForPrefab()
    {
        var host = new GameObject("_RankContentBake");
        var rt = host.AddComponent<RectTransform>();
        UiModalShell.ApplyContentSlotRoot(rt, showTabs: false, showFooter: false);
        var view = BuildContentCodeStatic(rt);
        var go = view.gameObject;
        go.transform.SetParent(null, false);
        go.name = "RankContent";
        UiModalShell.ApplyContentSlotRoot(go.transform as RectTransform, showTabs: false, showFooter: false);
        Object.DestroyImmediate(host);
        return go;
    }

    RankContentView BuildContentCode(RectTransform parent)
    {
        return BuildContentCodeStatic(parent);
    }

    static RankContentView BuildContentCodeStatic(RectTransform parent)
    {
        var root = new GameObject("RankContent");
        root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        UiModalShell.StretchToContentRoot(rt);

        var view = root.AddComponent<RankContentView>();

        var subtitle = MakeLabel(rt, "Subtitle", TxtSubtitle, 13, FontStyle.Normal, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -UiSlices.D(2f)), UiSlices.Ds(320f, 22f));
        subtitle.color = new Color(0.72f, 0.83f, 0.89f, 0.95f);
        view.subtitleText = subtitle;

        var milestone = MakeLabel(rt, "Milestone", "", 12, FontStyle.Normal, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -UiSlices.D(24f)), UiSlices.Ds(320f, 20f));
        milestone.color = new Color(0.78f, 0.725f, 0.522f, 0.95f);
        view.milestoneText = milestone;

        // 周期 Tab：日 / 周 / 总
        float periodY = PeriodTabTopDesign;
        view.dayTab = MakeTabButton(rt, "DayTab", "日", -84f, periodY, out var dayLbl);
        view.weekTab = MakeTabButton(rt, "WeekTab", "周", 0f, periodY, out var weekLbl);
        view.monthTab = MakeTabButton(rt, "MonthTab", "总", 84f, periodY, out var monthLbl);
        view.dayTabLabel = dayLbl;
        view.weekTabLabel = weekLbl;
        view.monthTabLabel = monthLbl;
        view.dayTabUnderline = EnsureTabUnderline(view.dayTab);
        view.weekTabUnderline = EnsureTabUnderline(view.weekTab);
        view.monthTabUnderline = EnsureTabUnderline(view.monthTab);

        // 指标 Tab：深度 / 水滴 / 清理 / 潮涌（四枚均分 -144 / -48 / 48 / 144）
        float metricY = MetricTabTopDesign;
        view.depthTab = MakeTabButton(rt, "DepthTab", "深度", -144f, metricY, out var depthLbl);
        view.dropTab = MakeTabButton(rt, "DropTab", "水滴", -48f, metricY, out var dropLbl);
        view.cleanupTab = MakeTabButton(rt, "CleanupTab", "清理", 48f, metricY, out var cleanupLbl);
        view.tideTab = MakeTabButton(rt, "TideTab", "潮涌", 144f, metricY, out var tideLbl);
        view.depthTabLabel = depthLbl;
        view.dropTabLabel = dropLbl;
        view.cleanupTabLabel = cleanupLbl;
        view.tideTabLabel = tideLbl;

        // 列表区
        var listGo = new GameObject("ListFrame");
        listGo.transform.SetParent(rt, false);
        var listRt = listGo.AddComponent<RectTransform>();
        listRt.anchorMin = new Vector2(0f, 0f);
        listRt.anchorMax = new Vector2(1f, 1f);
        listRt.offsetMin = new Vector2(UiSlices.D(2f), UiSlices.D(ListBottomDesign));
        listRt.offsetMax = new Vector2(-UiSlices.D(2f), -UiSlices.D(ListTopDesign));
        listRt.pivot = new Vector2(0.5f, 0.5f);
        var frameHit = listGo.AddComponent<Image>();
        frameHit.sprite = UiSlices.White();
        frameHit.color = new Color(1f, 1f, 1f, 0.001f);
        frameHit.raycastTarget = true;
        listGo.AddComponent<RectMask2D>();
        view.listFrame = listRt;

        var openRawGo = new GameObject("OpenData");
        openRawGo.transform.SetParent(listRt, false);
        var openRaw = openRawGo.AddComponent<RawImage>();
        var ort = openRaw.rectTransform;
        ort.anchorMin = Vector2.zero;
        ort.anchorMax = Vector2.one;
        ort.offsetMin = Vector2.zero;
        ort.offsetMax = Vector2.zero;
        openRaw.color = Color.white;
        openRaw.raycastTarget = false;
        openRawGo.SetActive(false);
        view.openDataRaw = openRaw;

        var stubGo = new GameObject("StubRows");
        stubGo.transform.SetParent(listRt, false);
        var stubRt = stubGo.AddComponent<RectTransform>();
        stubRt.anchorMin = new Vector2(0f, 1f);
        stubRt.anchorMax = new Vector2(1f, 1f);
        stubRt.pivot = new Vector2(0.5f, 1f);
        stubRt.anchoredPosition = Vector2.zero;
        stubRt.sizeDelta = new Vector2(0f, 0f);
        view.stubRowsParent = stubRt;

        var loading = MakeLabel(listRt, "Loading", TxtLoading, 13, FontStyle.Normal, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(300f, 60f));
        loading.color = new Color(0.54f, 0.66f, 0.72f, 0.95f);
        loading.gameObject.SetActive(false);
        view.loadingText = loading;

        var hint = MakeLabel(listRt, "ListHint", "", 13, FontStyle.Normal, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(300f, 80f));
        hint.color = new Color(0.54f, 0.66f, 0.72f, 0.95f);
        hint.gameObject.SetActive(false);
        view.listHint = hint;

        var scroll = listGo.AddComponent<ScrollRect>();
        scroll.content = stubRt;
        scroll.viewport = listRt;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.elasticity = 0.1f;
        scroll.inertia = true;
        scroll.decelerationRate = 0.135f;
        scroll.scrollSensitivity = 48f;
        view.scroll = scroll;

        // 我的卡
        var card = new GameObject("MyCard");
        card.transform.SetParent(rt, false);
        var cardRt = card.AddComponent<RectTransform>();
        UiSlices.Anchor(cardRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, UiSlices.D(MyCardBottomDesign)), UiSlices.Ds(312f, 72f));
        var cardHit = card.AddComponent<Image>();
        cardHit.sprite = UiSlices.White();
        cardHit.color = new Color(1f, 1f, 1f, 0.001f);
        cardHit.raycastTarget = true;
        var cardBtn = card.AddComponent<Button>();
        cardBtn.transition = Selectable.Transition.None;
        cardBtn.targetGraphic = cardHit;
        view.myCardButton = cardBtn;
        var plate = UiOpenStyle.AddFlatPlate(cardRt, "Plate", UiOpenStyle.CardFill);
        Stretch(plate.rectTransform);
        plate.raycastTarget = false;
        UiOpenStyle.AddCornerBrackets(cardRt, UiSlices.D(7f), UiSlices.D(12f),
            Mathf.Max(1.2f, UiSlices.D(1f)));

        var myTitle = MakeLabel(cardRt, "MyTitle", "我的深度 · 日榜", 11, FontStyle.Normal,
            TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(UiSlices.D(14f), -UiSlices.D(8f)),
            UiSlices.Ds(180f, 20f));
        myTitle.color = new Color(0.5f, 0.9f, 1f, 0.88f);
        view.myTitleText = myTitle;

        var myValue = MakeLabel(cardRt, "MyValue", "0 米", 20, FontStyle.Bold,
            TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(UiSlices.D(14f), UiSlices.D(8f)),
            UiSlices.Ds(200f, 32f));
        myValue.color = new Color(0.91f, 0.957f, 1f, 0.95f);
        view.myValueText = myValue;

        var myHint = MakeLabel(cardRt, "MyHint", TxtSubtitle, 11, FontStyle.Normal,
            TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-UiSlices.D(12f), 0f),
            UiSlices.Ds(120f, 40f));
        myHint.color = new Color(0.54f, 0.66f, 0.72f, 0.92f);
        view.myRankHint = myHint;

        return view;
    }

    static Button MakeTabButton(RectTransform parent, string name, string label,
        float centerX, float topY, out Text labelText)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        UiSlices.Anchor(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(UiSlices.D(centerX), -UiSlices.D(topY)), UiSlices.Ds(84f, 32f));
        var hit = go.AddComponent<Image>();
        hit.sprite = UiSlices.White();
        hit.color = new Color(1f, 1f, 1f, 0f);
        hit.raycastTarget = true;
        var btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hit;

        var t = MakeLabel(rt, "Label", label, TabFontDesignSize, FontStyle.Bold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(84f, 30f));
        t.color = new Color(0.91f, 0.957f, 1f, 0.55f);
        labelText = t;
        return btn;
    }

    // ——————————————————— Tab / 刷新 ———————————————————

    void OnPeriodTab(RankPeriod p)
    {
        // 一期只做总榜：忽略日/周切换。
        if (p != RankPeriod.Total) return;
        if (_period == p) return;
        StopScrollAnim();
        ResetStubScrollTick();
        _period = p;
        RefreshTabs();
        RefreshStubOrOpenData();
    }

    void OnMetricTab(RankMetric m)
    {
        if (_metric == m) return;
        StopScrollAnim();
        ResetStubScrollTick();
        _metric = m;
        RefreshTabs();
        RefreshStubOrOpenData();
    }

    void RefreshStubOrOpenData()
    {
        ResetServerState();
        RefreshMyCard();
        if (!_pageLive) return;
        if (IsServerRankRuntime())
        {
            // 真机走服务端全服总榜（主域行列表）；统一走同一入口
            StartCoroutine(ShowFriendListNextFrame());
        }
        else
        {
            HideOpenData(force: true);
            BuildStubRows();
        }
    }

    static bool IsWeChatRuntime()
    {
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        return true;
#else
        return false;
#endif
    }

    static bool IsServerRankRuntime()
    {
        return Application.platform == RuntimePlatform.WebGLPlayer || IsWeChatRuntime();
    }

    void ResetServerState()
    {
        _serverFetched = false;
        _serverMyRank = 0;
        _serverMyScore = 0;
        _serverMyOpenid = "";
        _rankRequestSeq++;
    }

    void RefreshTabs()
    {
        if (_content == null) return;
        SetTabState(_content.dayTabLabel, _content.dayTabUnderline, _period == RankPeriod.Day);
        SetTabState(_content.weekTabLabel, _content.weekTabUnderline, _period == RankPeriod.Week);
        SetTabState(_content.monthTabLabel, _content.monthTabUnderline, _period == RankPeriod.Total);
        SetTabState(_content.depthTabLabel, null, _metric == RankMetric.Depth);
        SetTabState(_content.dropTabLabel, null, _metric == RankMetric.Droplets);
        SetTabState(_content.cleanupTabLabel, null, _metric == RankMetric.Cleanup);
        SetTabState(_content.tideTabLabel, null, _metric == RankMetric.Tide);
    }

    static void SetTabState(Text label, Image underline, bool active)
    {
        if (label != null)
            label.color = active ? TabActiveColor : TabInactiveColor;
        if (underline != null)
        {
            underline.color = TabActiveColor;
            underline.gameObject.SetActive(active);
        }
    }

    void RefreshMyCard()
    {
        if (_content == null) return;
        var bridge = RankBridge.Ensure();
        bool serverMode = IsServerRankRuntime();
        int localValue = bridge.GetMyValue(_metric, _period);
        int value = serverMode && _serverFetched ? _serverMyScore : localValue;
        if (_content.myTitleText != null)
            _content.myTitleText.text = "我的" + RankBridge.MetricLabel(_metric) +
                " · " + PeriodLabel(_period);
        if (_content.myValueText != null)
            _content.myValueText.text = FormatScore(value) + " " + RankBridge.UnitFor(_metric);
        if (_content.myRankHint != null)
        {
            if (serverMode)
            {
                if (_serverFetched)
                {
                    _content.myRankHint.text = _serverMyRank > 0
                        ? "第 " + _serverMyRank + " 名"
                        : TxtUnranked;
                    _content.myRankHint.gameObject.SetActive(true);
                }
                else
                {
                    _content.myRankHint.text = "";
                    _content.myRankHint.gameObject.SetActive(false);
                }
            }
            else
            {
                bool unranked = _stubBuilt ? !_stubHasSelf : localValue <= 0;
                if (unranked)
                {
                    _content.myRankHint.text = TxtUnranked;
                    _content.myRankHint.gameObject.SetActive(true);
                }
                else
                {
                    _content.myRankHint.text = "";
                    _content.myRankHint.gameObject.SetActive(false);
                }
            }
        }
    }

    static string PeriodLabel(RankPeriod p)
    {
        switch (p)
        {
            case RankPeriod.Day: return "日榜";
            case RankPeriod.Week: return "周榜";
            default: return "总榜";
        }
    }

    void RefreshMilestoneOnOpen()
    {
        if (_content == null || _content.milestoneText == null) return;
        int today = SignInService.TodayKey();
        int weekKey = RankBridge.WeekStartDayKey(today);
        PlayerPrefs.SetInt(PrefLastWeek, weekKey);
        PlayerPrefs.Save();
        _content.milestoneText.gameObject.SetActive(false);
    }

    void RefreshFooterDrops()
    {
        var trash = Object.FindObjectOfType<TrashSpawner>();
        int n = trash != null ? trash.WaterDrops : 0;
        UiModalHost.RefreshFooterDrops(n);
    }

    // ——————————————————— 服务端全服榜 / Stub ———————————————————

    IEnumerator ShowFriendListNextFrame()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        yield return null;
        if (_pageLive) ShowFriendList();
    }

    void ShowFriendList()
    {
        if (_content == null) return;
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        FetchServerRank();
#else
        if (_content.openDataRaw != null) _content.openDataRaw.gameObject.SetActive(false);
        HideHint();
        BuildStubRows();
#endif
    }

    void FetchServerRank()
    {
        if (_content == null) return;
        HideHint();
        HideOpenData(force: true);
        ClearStubRows();
        ShowLoading(TxtLoading);
        int reqSeq = ++_rankRequestSeq;
        var metric = _metric;
        RankServer.FetchRank(metric, RankServer.DefaultTopN, (rows, myRank) =>
        {
            if (!_pageLive || _content == null) return;
            if (reqSeq != _rankRequestSeq || metric != _metric) return;
            _serverFetched = true;
            _serverMyRank = Mathf.Max(0, myRank);
            _serverMyScore = Mathf.Max(0, RankServer.LastMyScore);
            _serverMyOpenid = RankServer.LastMyOpenid ?? "";
            ApplyServerRows(rows, _serverMyRank, _serverMyOpenid);
        });
    }

    void ApplyServerRows(List<RankServer.RankRow> rows, int myRank, string myOpenid)
    {
        StopScrollAnim();
        ClearStubRows();
        StopLoadingCoroutine();
        if (_content == null || _content.stubRowsParent == null || _content.listFrame == null) return;
        if (_content.loadingText != null) _content.loadingText.gameObject.SetActive(false);
        if (_content.openDataRaw != null) _content.openDataRaw.gameObject.SetActive(false);

        var display = new List<(string name, int score, bool isMe, string avatar)>();
        if (rows != null)
        {
            int realCount = Mathf.Min(rows.Count, RankContentView.RankListMax);
            for (int i = 0; i < realCount; i++)
            {
                var r = rows[i];
                bool isMe = !string.IsNullOrEmpty(myOpenid)
                    ? r.openid == myOpenid
                    : (myRank > 0 && myRank <= realCount && i == myRank - 1);
                display.Add((DisplayName(r.nickname, r.openid), Mathf.Max(0, r.score), isMe, r.avatar ?? ""));
            }
        }

        // 真机 / 调试包一律只渲染服务端返回的真实上榜者，不补任何假人占位；空榜走下方空提示。
        if (display.Count == 0)
        {
            _stubBuilt = true;
            RefreshMyCard();
            ShowHint(TxtEmptyList);
            return;
        }

        EnsureStubLayout(_content.stubRowsParent);
        int selfIdx = -1;
        for (int i = 0; i < display.Count; i++)
        {
            if (display[i].isMe) { selfIdx = i; break; }
        }
        _stubSelfIndex = selfIdx;
        _stubHasSelf = selfIdx >= 0;
        for (int i = 0; i < display.Count; i++)
        {
            _stubRows.Add(MakeStubRow(_content, i, display[i].name, display[i].score,
                display[i].isMe, display[i].avatar));
        }

        var content = _content.stubRowsParent;
        if (content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        Canvas.ForceUpdateCanvases();
        if (_content.scroll != null)
            _content.scroll.verticalNormalizedPosition = 1f;
        if (_content.listHint != null) _content.listHint.gameObject.SetActive(false);
        _stubBuilt = true;
        RefreshMyCard();
        RefreshStubMilestone(display);
    }

    static string DisplayName(string nickname, string openid)
    {
        if (!string.IsNullOrEmpty(nickname)) return nickname;
        if (!string.IsNullOrEmpty(openid) && openid.Length >= 4)
            return "深海旅人" + openid.Substring(openid.Length - 4);
        return "深海旅人";
    }

    void HideOpenData(bool force = false)
    {
        _ = force;
        if (_content != null && _content.openDataRaw != null)
        {
            _content.openDataRaw.texture = null;
            _content.openDataRaw.gameObject.SetActive(false);
        }
    }

    void ShowHint(string text)
    {
        StopLoadingCoroutine();
        if (_content == null) return;
        if (_content.loadingText != null) _content.loadingText.gameObject.SetActive(false);
        if (_content.listHint != null)
        {
            _content.listHint.gameObject.SetActive(true);
            _content.listHint.text = text ?? "";
        }
    }

    void HideHint()
    {
        if (_content != null && _content.listHint != null)
            _content.listHint.gameObject.SetActive(false);
    }

    void ShowLoading(string text)
    {
        StopLoadingCoroutine();
        if (_content == null || _content.loadingText == null) return;
        _content.loadingText.text = text ?? TxtLoading;
        _content.loadingText.gameObject.SetActive(true);
        _loadingHide = StartCoroutine(HideLoadingAfter(1.4f));
    }

    void StopLoadingCoroutine()
    {
        if (_loadingHide != null)
        {
            StopCoroutine(_loadingHide);
            _loadingHide = null;
        }
        StopScrollAnim();
    }

    void StopScrollAnim()
    {
        if (_scrollAnim != null)
        {
            StopCoroutine(_scrollAnim);
            _scrollAnim = null;
        }
        ResetStubScrollTick();
    }

    IEnumerator HideLoadingAfter(float sec)
    {
        yield return new WaitForSecondsRealtime(sec);
        _loadingHide = null;
        if (_content != null && _content.loadingText != null)
            _content.loadingText.gameObject.SetActive(false);
    }

    // ——————————————————— 编辑器 Stub ———————————————————

    void BuildStubRows()
    {
        StopScrollAnim();
        ClearStubRows();
        if (_content == null || _content.stubRowsParent == null || _content.listFrame == null) return;
        EnsureStubLayout(_content.stubRowsParent);
        var bridge = RankBridge.Ensure();
        int myScore = bridge.GetMyValue(_metric, _period);
        var fake = BuildStubRankData(myScore, _metric, _period);
        int n = Mathf.Min(fake.Count, RankContentView.RankListMax);
        _stubSelfIndex = -1;
        _stubHasSelf = false;
        for (int i = 0; i < n; i++)
        {
            if (fake[i].isMe)
            {
                _stubSelfIndex = i;
                _stubHasSelf = true;
            }
            _stubRows.Add(MakeStubRow(_content, i, fake[i].name, fake[i].score, fake[i].isMe, fake[i].avatar));
        }

        var content = _content.stubRowsParent;
        if (content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        Canvas.ForceUpdateCanvases();
        if (_content.scroll != null)
            _content.scroll.verticalNormalizedPosition = 1f;
        _content.openDataRaw?.gameObject.SetActive(false);
        if (_content.listHint != null) _content.listHint.gameObject.SetActive(false);
        _stubBuilt = true;
        RefreshMyCard();
        RefreshStubMilestone(fake);
    }

    void RefreshStubMilestone(List<(string name, int score, bool isMe, string avatar)> rows)
    {
        if (_content == null || _content.milestoneText == null) return;
        int myRank = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].isMe) { myRank = i + 1; break; }
        }
        if (myRank > 0)
        {
            PlayerPrefs.SetInt(PrefLastStubRank, myRank);
            PlayerPrefs.Save();
        }
        _content.milestoneText.gameObject.SetActive(false);
    }

    static List<(string name, int score, bool isMe, string avatar)> BuildStubRankData(
        int myScore, RankMetric metric, RankPeriod period)
    {
        var names = new[]
        {
            "海盐汽水", "深蓝漫游者", "小章鱼丸", "珊瑚骑士",
            "潮汐旅人", "夜光海葵", "雾灯船长", "碎浪少年", "深渊信使",
            "贝壳收藏家", "暖流信标", "银鳍游侠", "月落灯塔", "盐晶猎人",
            "潜航诗人", "蓝洞守望", "鲸落拾荒", "雾港渔灯", "星砂旅伴",
            "暗流测绘员", "浮冰邮差", "珊瑚园丁", "潮声记账", "海雾邮差",
            "灯塔学徒", "浪尖信使", "深渊画师", "礁石守夜人",
        };
        int baseScore;
        switch (metric)
        {
            case RankMetric.Depth: baseScore = period == RankPeriod.Day ? 320 : (period == RankPeriod.Week ? 1600 : 5200); break;
            case RankMetric.Droplets: baseScore = period == RankPeriod.Day ? 120 : (period == RankPeriod.Week ? 760 : 2800); break;
            case RankMetric.Tide: baseScore = period == RankPeriod.Day ? 60 : (period == RankPeriod.Week ? 120 : 200); break;
            default: baseScore = period == RankPeriod.Day ? 24 : (period == RankPeriod.Week ? 150 : 1800); break;
        }
        int step = Mathf.Max(1, baseScore / 45);
        var list = new List<(string name, int score, bool isMe, string avatar)>(RankContentView.RankListMax);
        if (myScore > 0) list.Add(("我", myScore, true, ""));
        for (int i = 0; i < names.Length && list.Count < RankContentView.RankListMax; i++)
        {
            int sc = Mathf.Max(0, baseScore - i * step - (i % 5) * Mathf.Max(1, step / 5));
            list.Add((names[i], sc, false, ""));
        }
        list.Sort((a, b) => b.score.CompareTo(a.score));
        if (list.Count > RankContentView.RankListMax)
            list.RemoveRange(RankContentView.RankListMax, list.Count - RankContentView.RankListMax);
        return list;
    }

    static void EnsureStubLayout(RectTransform content)
    {
        var vlg = content.GetComponent<VerticalLayoutGroup>();
        if (vlg == null) vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.spacing = UiSlices.D(StubRowSpacingDesign);
        vlg.padding = new RectOffset(0, 0, (int)UiSlices.D(4f), (int)UiSlices.D(8f));

        var csf = content.GetComponent<ContentSizeFitter>();
        if (csf == null) csf = content.gameObject.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, 0f);
    }

    float ResolveStubRowHeight(RankContentView view)
    {
        float viewportH = view != null && view.listFrame != null ? view.listFrame.rect.height : 0f;
        if (viewportH > 1f) _stubViewportHeightCache = viewportH;
        else viewportH = _stubViewportHeightCache;
        if (viewportH <= 1f)
            return UiSlices.D(view != null && view.stubRowDesignHeight > 1f ? view.stubRowDesignHeight : 64f);
        // 单屏约 9 行：行高 + 间距 ≈ 视口高 / 9
        float spacing = UiSlices.D(StubRowSpacingDesign);
        float h = viewportH / StubRowsPerScreen - spacing;
        return Mathf.Max(UiSlices.D(40f), h);
    }

    GameObject MakeStubRow(RankContentView view, int index, string name, int score, bool isMe,
        string avatarUrl = "")
    {
        int rank = index + 1;
        var go = new GameObject("StubRow_" + index);
        go.transform.SetParent(view.stubRowsParent, false);
        var rt = go.AddComponent<RectTransform>();
        float h = ResolveStubRowHeight(view);
        float w = view.stubRowDesignWidth > 1f ? UiSlices.D(view.stubRowDesignWidth) : 0f;
        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = h;
        le.minHeight = h;
        if (w > 1f) { le.preferredWidth = w; le.flexibleWidth = 0f; }
        else le.flexibleWidth = 1f;
        rt.sizeDelta = new Vector2(w, h);

        // 自己行：淡青蓝高亮底（先建，置于文字之下）
        if (isMe)
        {
            var selfPlate = UiOpenStyle.AddFlatPlate(rt, "SelfPlate", new Color(0.2f, 0.42f, 0.5f, 0.18f));
            var prt = selfPlate.rectTransform;
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.one;
            prt.pivot = new Vector2(0.5f, 0.5f);
            // 与 Sep 同一套栏框：左右缩进一致，上下内缩，不顶到相邻行
            prt.offsetMin = new Vector2(UiSlices.D(RowSideInsetDesign), UiSlices.D(RowPlateVInsetDesign));
            prt.offsetMax = new Vector2(-UiSlices.D(RowSideInsetDesign), -UiSlices.D(RowPlateVInsetDesign));
            selfPlate.raycastTarget = false;
        }

        // 自己行字号 16 设计 px（原 15），其余行保持 13 不变
        int rowTextSize = isMe ? 16 : 13;

        var rankT = MakeLabel(rt, "Rank", "第 " + rank + " 名", rowTextSize, FontStyle.Bold, TextAnchor.MiddleLeft,
            new Vector2(0f, 0.5f), new Vector2(UiSlices.D(10f), 0f), UiSlices.Ds(72f, 30f));
        if (isMe)
            rankT.color = rank <= 3
                ? new Color(0.92f, 0.86f, 0.62f, 1f)
                : new Color(0.91f, 0.957f, 1f, 0.98f);
        else
            rankT.color = rank <= 3
                ? new Color(0.78f, 0.725f, 0.522f, 0.95f)
                : new Color(0.72f, 0.86f, 0.94f, 0.85f);

        // 头像位：URL 为空或加载失败时保留首字占位兜底。
        var avatarGo = new GameObject("Avatar");
        avatarGo.transform.SetParent(rt, false);
        var avatarRt = avatarGo.AddComponent<RectTransform>();
        avatarRt.anchorMin = new Vector2(0f, 0.5f);
        avatarRt.anchorMax = new Vector2(0f, 0.5f);
        avatarRt.pivot = new Vector2(0f, 0.5f);
        avatarRt.anchoredPosition = new Vector2(UiSlices.D(84f), 0f);
        avatarRt.sizeDelta = UiSlices.Ds(24f, 24f);
        var avatarRaw = avatarGo.AddComponent<RawImage>();
        avatarRaw.texture = Texture2D.whiteTexture;
        avatarRaw.color = isMe
            ? new Color(0.2f, 0.42f, 0.5f, 0.95f)
            : new Color(0.16f, 0.34f, 0.42f, 0.9f);
        avatarRaw.raycastTarget = false;
        string initial = string.IsNullOrEmpty(name) ? "深" : name.Substring(0, 1);
        var avatarInitial = MakeLabel(avatarRt, "Initial", initial, 11, FontStyle.Bold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(24f, 24f));
        avatarInitial.color = new Color(0.91f, 0.957f, 1f, 0.95f);
        if (!string.IsNullOrEmpty(avatarUrl))
            BeginLoadAvatar(avatarUrl, avatarRaw, avatarInitial);

        // 自己行昵称框略加宽（同行内，15 号字 + 「（我）」不易换行）；score 框保持不变
        var nameT = MakeLabel(rt, "Name", isMe ? name + "（我）" : name,
            rowTextSize, isMe ? FontStyle.Bold : FontStyle.Normal, TextAnchor.MiddleLeft,
            new Vector2(0f, 0.5f), new Vector2(UiSlices.D(114f), 0f),
            UiSlices.Ds(isMe ? 112f : 100f, 30f));
        nameT.color = isMe
            ? new Color(0.91f, 0.957f, 1f, 1f)
            : new Color(0.91f, 0.957f, 1f, 0.88f);

        var scoreT = MakeLabel(rt, "Score",
            FormatScore(score) + " " + RankBridge.UnitFor(_metric),
            rowTextSize, FontStyle.Bold, TextAnchor.MiddleRight,
            new Vector2(1f, 0.5f), new Vector2(-UiSlices.D(10f), 0f), UiSlices.Ds(110f, 30f));
        scoreT.color = isMe
            ? new Color(0.5f, 0.9f, 1f, 1f)
            : new Color(0.72f, 0.86f, 0.94f, 0.9f);

        var sep = UiOpenStyle.AddFlatPlate(rt, "Sep", new Color(1f, 1f, 1f, 0.12f));
        var srt = sep.rectTransform;
        srt.anchorMin = new Vector2(0f, 0f);
        srt.anchorMax = new Vector2(1f, 0f);
        srt.pivot = new Vector2(0.5f, 0f);
        srt.anchoredPosition = new Vector2(0f, 0f);
        srt.sizeDelta = new Vector2(-UiSlices.D(RowSideInsetDesign * 2f), Mathf.Max(1f, UiSlices.D(1f)));
        return go;
    }

    void BeginLoadAvatar(string url, RawImage target, Text placeholder)
    {
        if (target == null || string.IsNullOrEmpty(url)) return;
        System.Uri uri;
        if (!System.Uri.TryCreate(url, System.UriKind.Absolute, out uri)
            || (uri.Scheme != System.Uri.UriSchemeHttp && uri.Scheme != System.Uri.UriSchemeHttps))
            return;
        Texture2D cached;
        if (_avatarTextures.TryGetValue(url, out cached) && cached != null)
        {
            target.texture = cached;
            target.color = Color.white;
            if (placeholder != null) placeholder.gameObject.SetActive(false);
            return;
        }
        StartCoroutine(LoadAvatarRoutine(uri, url, target, placeholder));
    }

    IEnumerator LoadAvatarRoutine(System.Uri uri, string url, RawImage target, Text placeholder)
    {
        using (var req = UnityWebRequestTexture.GetTexture(uri, true))
        {
            req.timeout = 5;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("[RankPanel] avatar load fail: " + req.error);
                yield break;
            }
            var tex = DownloadHandlerTexture.GetContent(req);
            if (tex == null) yield break;
            Texture2D existing;
            if (_avatarTextures.TryGetValue(url, out existing) && existing != null)
            {
                Destroy(tex);
                tex = existing;
            }
            else
            {
                _avatarTextures[url] = tex;
            }
            if (target != null)
            {
                target.texture = tex;
                target.color = Color.white;
                if (placeholder != null) placeholder.gameObject.SetActive(false);
            }
        }
    }

    void ClearStubRows()
    {
        foreach (var r in _stubRows)
            if (r != null) Destroy(r);
        _stubRows.Clear();
        _stubSelfIndex = -1;
        _stubHasSelf = false;
        _stubBuilt = false;
        ResetStubScrollTick();
    }

    void OnMyCardClicked()
    {
        if (_content == null) return;
        // 真机主域服务端列表与编辑器 Stub 共用同一行渲染通路，均可定位自身行。
        ScrollToStubSelfRow();
    }

    /// <summary>
    /// 我的卡正下方一行「（去设置修改昵称）」入口。挂内容根（与 MyCard 同级），不再是卡内子元素，
    /// 命中区与 myCardButton 不重叠：点入口只走改名跳转，点卡片只定位自身行。与是否上榜无关，始终展示。
    /// 同时把卡上移到入口之上（卡底 30 设计 px），保证入口不被 ContentBottom 裁切。
    /// 运行时创建（Prefab 未烘焙也可用），幂等：已存在则只重绑事件；旧版卡内入口残留会被移除。
    /// </summary>
    void EnsureNicknameEditLink(RankContentView c)
    {
        if (c == null) return;
        var root = c.transform as RectTransform;
        var cardRt = c.transform.Find("MyCard") as RectTransform;
        if (root == null || cardRt == null) return;

        var cardPos = cardRt.anchoredPosition;
        cardPos.y = UiSlices.D(MyCardBottomDesign);
        cardRt.anchoredPosition = cardPos;

        var oldLink = cardRt.Find(NicknameLinkName);
        if (oldLink != null) Object.Destroy(oldLink.gameObject);

        var linkTf = root.Find(NicknameLinkName) as RectTransform;
        if (linkTf == null)
        {
            var linkGo = new GameObject(NicknameLinkName);
            linkGo.transform.SetParent(root, false);
            linkTf = linkGo.AddComponent<RectTransform>();
            UiSlices.Anchor(linkTf, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, UiSlices.D(NicknameLinkBottomDesign)),
                UiSlices.Ds(NicknameLinkWidthDesign, NicknameLinkHeightDesign));
            var hit = linkGo.AddComponent<Image>();
            hit.sprite = UiSlices.White();
            hit.color = new Color(1f, 1f, 1f, 0.001f);
            linkGo.AddComponent<Button>().transition = Selectable.Transition.None;

            var label = MakeLabel(linkTf, "Label", TxtNicknameLink, NicknameLinkFontDesign, FontStyle.Normal,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero,
                UiSlices.Ds(NicknameLinkWidthDesign, NicknameLinkHeightDesign));
            label.color = new Color(0.72f, 0.86f, 0.94f, 0.98f);
        }

        var linkBtn = linkTf.GetComponent<Button>();
        var hitImg = linkTf.GetComponent<Image>();
        if (hitImg != null) hitImg.raycastTarget = true;
        if (linkBtn != null) BindTab(linkBtn, OnNicknameEditLinkClicked);
    }

    void OnNicknameEditLinkClicked()
    {
        if (_content == null) return;
        RankPanel.Close();
        SettingsPanel.OpenAndEditNickname();
    }

    void ResetStubScrollTick()
    {
        _stubLastTickRow = -1;
        _stubLastTickAt = -999f;
        _stubGestureActive = false;
    }

    bool IsStubScrollTickActive()
    {
        if (_content == null || _content.scroll == null) return false;
        if (_content.openDataRaw != null && _content.openDataRaw.gameObject.activeSelf) return false;
        return _stubBuilt && _stubRows.Count > 0;
    }

    bool IsPointerInStubList(Vector2 screenPos)
    {
        if (_content == null || _content.listFrame == null) return false;
        var canvas = _content.listFrame.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        return RectTransformUtility.RectangleContainsScreenPoint(_content.listFrame, screenPos, cam);
    }

    void BeginStubUserGesture()
    {
        _stubGestureActive = true;
        _stubLastTickRow = CurrentStubRowIndex();
        _stubLastTickAt = -999f;
    }

    void UpdateStubScrollGesture()
    {
        bool pointerHeld = false;
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began && IsPointerInStubList(touch.position))
                    BeginStubUserGesture();
                if (touch.phase == TouchPhase.Began || touch.phase == TouchPhase.Moved
                    || touch.phase == TouchPhase.Stationary)
                    pointerHeld = true;
            }
        }
        if (Input.GetMouseButtonDown(0) && IsPointerInStubList(Input.mousePosition))
            BeginStubUserGesture();
        if (Input.GetMouseButton(0)) pointerHeld = true;

        if (_stubGestureActive && !pointerHeld)
        {
            var scroll = _content != null ? _content.scroll : null;
            if (scroll == null || scroll.velocity.sqrMagnitude <
                StubScrollInertiaStopSpeed * StubScrollInertiaStopSpeed)
                _stubGestureActive = false;
        }
    }

    int CurrentStubRowIndex()
    {
        if (_content == null || _content.scroll == null
            || _content.stubRowsParent == null || _content.listFrame == null) return -1;
        int count = _stubRows.Count;
        if (count <= 0) return -1;
        var content = _content.stubRowsParent;
        float viewportH = _content.listFrame.rect.height;
        float contentH = content.rect.height;
        float travel = contentH - viewportH;
        if (travel <= 1f) return 0;
        float rowH = ResolveStubRowHeight(_content);
        var vlg = content.GetComponent<VerticalLayoutGroup>();
        float spacing = vlg != null ? vlg.spacing : UiSlices.D(StubRowSpacingDesign);
        float padTop = vlg != null && vlg.padding != null ? vlg.padding.top : 0f;
        float step = rowH + spacing;
        if (step <= 0.01f) return -1;
        float offset = Mathf.Clamp01(1f - _content.scroll.verticalNormalizedPosition) * travel;
        // 越过半格（行高+间距的一半）才切换到下一行索引
        int idx = Mathf.FloorToInt((offset - padTop + step * 0.5f) / step);
        return Mathf.Clamp(idx, 0, count - 1);
    }

    void OnStubScrollValueChanged(Vector2 value)
    {
        // 仅玩家手势拖动及其惯性滚动发声；代码定位 / 回顶 / 切 Tab 重建均不响
        if (!_stubGestureActive || _scrollAnim != null) return;
        if (!IsStubScrollTickActive()) return;
        int row = CurrentStubRowIndex();
        if (row < 0 || row == _stubLastTickRow) return;
        float now = Time.unscaledTime;
        if (now - _stubLastTickAt < StubScrollTickMinInterval) return;
        _stubLastTickRow = row;
        _stubLastTickAt = now;
        // 滑动滴声总开关：关闭时不播 SfxDrop（手势判定/行索引/节流等逻辑原样保留）
        bool scrollTickSfxEnabled = EnableScrollTickSfx;
        if (!scrollTickSfxEnabled) return;
        SleepBugAudio.I?.PlaySfx(SleepBugAssets.SfxDrop, StubScrollTickVolume,
            UnityEngine.Random.Range(StubScrollTickPitchMin, StubScrollTickPitchMax));
    }

    void ScrollToStubSelfRow()
    {
        if (_content == null || _content.scroll == null
            || _content.stubRowsParent == null || _content.listFrame == null) return;
        if (_stubSelfIndex < 0 || _stubSelfIndex >= _stubRows.Count) return;
        ResetStubScrollTick();
        var content = _content.stubRowsParent;
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        Canvas.ForceUpdateCanvases();
        float viewportH = _content.listFrame.rect.height;
        float contentH = content.rect.height;
        float travel = contentH - viewportH;
        if (travel <= 1f)
        {
            _content.scroll.StopMovement();
            _content.scroll.verticalNormalizedPosition = 1f;
            return;
        }
        float rowH = ResolveStubRowHeight(_content);
        var vlg = content.GetComponent<VerticalLayoutGroup>();
        float spacing = vlg != null ? vlg.spacing : 0f;
        float padTop = vlg != null && vlg.padding != null ? vlg.padding.top : 0f;
        float rowCenterFromTop = padTop + _stubSelfIndex * (rowH + spacing) + rowH * 0.5f;
        // 让自身行落在可视区中上位置（约 32% 处）。
        float offset = Mathf.Clamp(rowCenterFromTop - viewportH * 0.32f, 0f, travel);
        float target = 1f - offset / travel;
        var scroll = _content.scroll;
        StopScrollAnim();
        scroll.StopMovement();
        float from = scroll.verticalNormalizedPosition;
        _scrollAnim = StartCoroutine(AnimateStubScroll(scroll, from, target, StubScrollAnimDuration));
    }

    IEnumerator AnimateStubScroll(ScrollRect scroll, float from, float target, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (scroll == null || _content == null || _content.scroll != scroll)
            {
                _scrollAnim = null;
                yield break;
            }
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // 加速快滑（easeInOutQuad）：起步加速、中段最快、临近目标减速停靠
            float eased = t < 0.5f
                ? 2f * t * t
                : 1f - (-2f * t + 2f) * (-2f * t + 2f) * 0.5f;
            scroll.verticalNormalizedPosition = Mathf.Lerp(from, target, eased);
            yield return null;
        }
        if (scroll != null)
            scroll.verticalNormalizedPosition = target;
        _scrollAnim = null;
    }

    static string FormatScore(int v)
    {
        return Mathf.Max(0, v).ToString("#,##0", CultureInfo.InvariantCulture);
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Text MakeLabel(Transform parent, string name, string text, int designSize, FontStyle style,
        TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(
            Mathf.Approximately(anchor.x, 0f) ? 0f : (Mathf.Approximately(anchor.x, 1f) ? 1f : 0.5f),
            Mathf.Approximately(anchor.y, 1f) ? 1f : (Mathf.Approximately(anchor.y, 0f) ? 0f : 0.5f));
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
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
        t.fontSize = Mathf.RoundToInt(UiSlices.D(designSize));
        t.alignment = align;
        t.color = Color.white;
        t.text = text;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}
