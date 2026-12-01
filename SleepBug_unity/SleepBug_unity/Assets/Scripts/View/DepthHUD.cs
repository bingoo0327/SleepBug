using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 主界面 HUD —— 对齐 <c>UI/主玩法.psd</c>（开放式：无 Chip 实底）。
///
/// 布局（2026-09-22）：
///   · 顶中：深度数字 + 花纹分割线
///   · 右侧竖轨：奖杯（排行）→ 细线进度 + 圆点 + 百分比
///   · 底栏：潮涌井（四瓣） / 水滴（形态商城） / 设置齿轮
///
/// 设计基准 390×844，Unity 参考分辨率 750×1624，换算系数 UiSlices.K。
/// 对外接口（DeepSeaBootstrap / TrashSpawner 依赖，勿改签名）：
///   Build() / Refresh(drift, zones, trash) / OnCollected(n)
/// </summary>
public class DepthHUD : MonoBehaviour
{
    // —— 设计稿坐标（390×844 · 主玩法.psd）——
    const float DepthCenterY = 71.9f;
    const float DepthSize    = 28f;   // 对照 PSD「90000.00M」字高 ~26
    const float OrnCenterY   = 97.9f;
    const float OrnW         = 176f, OrnH = 20f;

    const float BarInsetR    = 45f;   // 竖轨中心距右
    const float BarW         = 2f;    // 细窄竖轨
    const float BarTop       = 186f;
    const float BarBottom    = 687f;
    const float KnobSize     = 12f;
    const float PctW         = 48f, PctGap = 8f, PctSize = 11f;

    const float TrophyCenterY = 156.3f;
    const float TrophySize    = 52f;

    // 底栏：对照 主玩法.psd + 右侧打钩稿（图标更大，底边齐、字一排）
    const float BottomCenterY = 738.8f; // 侧栏图标中心距顶
    const float TideCenterX   = 60.9f;
    const float GearCenterX   = 332.4f;
    const float BottomLabelY  = 782.7f;
    const float BottomLabelSize = 14f;

    /// <summary>潮涌 / 齿轮边长（PSD ≈54–56）。</summary>
    const float SideIconSize = 56f;
    /// <summary>水滴略高，视觉重心（打钩稿）。</summary>
    const float DropIconW = 44f, DropIconH = 44f;
    /// <summary>触控命中（透明）。</summary>
    const float HitSize = 68f;

    const float MsTop         = 452f;
    public static Font UiFont
    {
        get
        {
            if (_uiFont == null)
            {
                _uiFont = Resources.Load<Font>("Font/NotoSansSC-Regular");
                if (_uiFont == null) _uiFont = Resources.Load<Font>("Font/NotoSansSC-Medium");
            }
            return _uiFont;
        }
        set { _uiFont = value; }
    }

    /// <summary>加粗字重（Medium）。设计稿的 SemiBold 用这一档，避免 Unity 伪粗。</summary>
    public static Font UiFontBold
    {
        get
        {
            if (_uiFontBold == null) _uiFontBold = Resources.Load<Font>("Font/NotoSansSC-Medium");
            return _uiFontBold;
        }
        set { _uiFontBold = value; }
    }

    static Font _uiFont, _uiFontBold;

    public const string PrefabResource = "UI/Prefabs/DepthHUD";

    Canvas _canvas;
    CanvasGroup _rootGroup;
    Text _depth;
    Text _drops;
    Text _pct;
    Image _barFill;
    RectTransform _barMarker;
    RectTransform _msRoot;
    Text _msZone;
    Text _msDesc;
    CanvasGroup _msGroup;
    float _msT;
    DropIconAnim _dropIcon;
    Text _wellStamina;
    Button _rankBtn, _tideBtn, _dropBtn, _gearBtn;

    DriftSystem _drift;
    DepthZoneSystem _zones;
    TrashSpawner _trash;

    int _pop;
    float _popT;

    /// <summary>
    /// 优先加载 Prefab（可在编辑器里调元素大小/位置）；没有则代码构建。
    /// 生成：Unity 菜单 SleepBug → 生成主界面 HUD Prefab。
    /// </summary>
    public void Build()
    {
        EnsureEventSystem();

        DepthHudView view = null;
        var prefab = Resources.Load<GameObject>(PrefabResource);
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab);
            go.name = "DepthHUD";
            view = go.GetComponent<DepthHudView>();
        }

        if (view == null)
        {
            Debug.LogWarning("[DepthHUD] 未找到 Resources/" + PrefabResource +
                             "，回退代码构建。请跑菜单：SleepBug → 生成主界面 HUD Prefab");
            view = BuildCodeRoot().GetComponent<DepthHudView>();
        }

        ApplyView(view);
        if (_dropIcon != null)
            _dropIcon.Init();
        WireInteractions();

        // 门控默认关：未达水滴/进度门槛前不显示潮涌井、排行
        SetTideWellVisible(false);
        SetRankVisible(false);
        NewbieGuide.Ensure().ApplyHudGates();

        if (BootstrapLoading.IsVisible || BootstrapCover.IsVisible)
            SetHudVisible(false);
    }

    /// <summary>供编辑器菜单烘焙 Prefab。</summary>
    public static GameObject CreateHierarchyForPrefab()
    {
        var host = new GameObject("_DepthHudBakeHost");
        var hud = host.AddComponent<DepthHUD>();
        var root = hud.BuildCodeRoot();
        var view = root.GetComponent<DepthHudView>();
        if (view == null) view = root.AddComponent<DepthHudView>();
        hud.FillView(view);
#if UNITY_EDITOR
        Object.DestroyImmediate(host);
#else
        Object.Destroy(host);
#endif
        return root;
    }

    GameObject BuildCodeRoot()
    {
        var canvasGo = new GameObject("DepthHUD");
        _canvas = canvasGo.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 20;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = UiSlices.RefRes;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        MakeDepthText(canvasGo.transform);
        MakeRiseBar(canvasGo.transform);
        MakeDropChip(canvasGo.transform);
        MakeGearButton(canvasGo.transform);
        MakeTideWell(canvasGo.transform);
        MakeMilestone(canvasGo.transform);

        var view = canvasGo.GetComponent<DepthHudView>();
        if (view == null) view = canvasGo.AddComponent<DepthHudView>();
        FillView(view);
        return canvasGo;
    }

    void FillView(DepthHudView view)
    {
        if (view == null) return;
        view.canvas = _canvas;
        view.rootGroup = _rootGroup != null ? _rootGroup : EnsureRootGroup();
        view.depthText = _depth;
        if (_depth != null && _depth.transform.parent != null)
        {
            var orn = _depth.transform.parent.Find("DepthOrn");
            if (orn != null) view.depthOrn = orn as RectTransform;
        }
        view.barFill = _barFill;
        view.barMarker = _barMarker;
        view.pctText = _pct;
        view.rankButton = _rankBtn;
        if (_barFill != null && _barFill.transform.parent != null)
            view.riseBarStyle = _barFill.transform.parent.GetComponent<UiGlowBarStyle>();
        view.tideButton = _tideBtn;
        view.wellStaminaText = _wellStamina;
        view.wellRegenText = null;
        view.dropButton = _dropBtn;
        view.dropsText = _drops;
        view.dropIcon = _dropIcon;
        view.gearButton = _gearBtn;
        if (_tideBtn != null)
        {
            var t = _tideBtn.transform.Find("Icon");
            if (t != null) view.tideIcon = t as RectTransform;
        }
        if (_dropIcon != null)
            view.dropIconRect = _dropIcon.transform as RectTransform;
        if (_gearBtn != null)
        {
            var g = _gearBtn.transform.Find("Icon");
            if (g != null) view.gearIcon = g as RectTransform;
        }
        view.milestoneRoot = _msRoot;
        view.milestoneGroup = _msGroup;
        view.milestoneZone = _msZone;
        view.milestoneDesc = _msDesc;
    }

    void ApplyView(DepthHudView view)
    {
        if (view == null) return;
        _canvas = view.canvas != null ? view.canvas : view.GetComponent<Canvas>();
        _rootGroup = view.rootGroup;
        EnsureRootGroup();
        _depth = view.depthText;
        _barFill = UiGlowBar.UpgradeVerticalFill(view.barFill);
        view.barFill = _barFill;
        _barMarker = view.barMarker;
        if (_barMarker == null && _barFill != null && _barFill.transform.parent != null)
        {
            var m = _barFill.transform.parent.Find("Marker");
            if (m != null) _barMarker = m as RectTransform;
        }
        if (_barMarker != null)
        {
            UiGlowBar.StyleKnob(_barMarker, KnobSize);
            view.barMarker = _barMarker;
        }
        else if (_barFill != null && _barFill.transform.parent != null)
        {
            var knob = UiGlowBar.CreateKnob(_barFill.transform.parent, "Marker", KnobSize);
            _barMarker = knob.rectTransform;
            _barMarker.anchorMin = _barMarker.anchorMax = new Vector2(0.5f, 0f);
            _barMarker.pivot = new Vector2(0.5f, 0.5f);
            knob.raycastTarget = false;
            view.barMarker = _barMarker;
        }
        _pct = view.pctText;
        _rankBtn = view.rankButton;
        _tideBtn = view.tideButton;
        _wellStamina = view.wellStaminaText;
        // 主界面入口不显示恢复倒计时（仅潮涌井面板内保留）
        HideHudTideRegen(view, _tideBtn);
        _dropBtn = view.dropButton;
        _drops = view.dropsText;
        _dropIcon = view.dropIcon;
        if (_dropIcon == null && view.dropIconRect != null)
        {
            _dropIcon = view.dropIconRect.GetComponent<DropIconAnim>()
                ?? view.dropIconRect.gameObject.AddComponent<DropIconAnim>();
            view.dropIcon = _dropIcon;
        }
        if (_dropIcon == null && _dropBtn != null)
        {
            var icon = _dropBtn.transform.Find("Icon");
            if (icon != null)
            {
                _dropIcon = icon.GetComponent<DropIconAnim>()
                    ?? icon.gameObject.AddComponent<DropIconAnim>();
                view.dropIcon = _dropIcon;
                view.dropIconRect = icon as RectTransform;
            }
        }
        _gearBtn = view.gearButton;
        _msRoot = view.milestoneRoot;
        _msGroup = view.milestoneGroup;
        _msZone = view.milestoneZone;
        _msDesc = view.milestoneDesc;

        // 到达提示已并入 SurfaceWonder Prefab，隐藏 HUD 内旧 Milestone
        if (_msRoot != null)
            _msRoot.gameObject.SetActive(false);
    }

    /// <summary>主 HUD 根 CanvasGroup（弹窗交叉淡入淡出用）。</summary>
    public CanvasGroup EnsureRootGroup()
    {
        if (_rootGroup != null) return _rootGroup;
        if (_canvas == null) return null;
        _rootGroup = _canvas.GetComponent<CanvasGroup>();
        if (_rootGroup == null)
            _rootGroup = _canvas.gameObject.AddComponent<CanvasGroup>();
        return _rootGroup;
    }

    public static CanvasGroup TryGetRootCanvasGroup()
    {
        var hud = Object.FindObjectOfType<DepthHUD>();
        return hud != null ? hud.EnsureRootGroup() : null;
    }

    void WireInteractions()
    {
        BindClick(_rankBtn, () => { SleepBugAudio.I?.Ui(); CleanupRankPanel.Open(); });
        BindClick(_tideBtn, () => { SleepBugAudio.I?.Ui(); TideCurtainPanel.Open(); });
        BindClick(_dropBtn, OnDropChipClicked);
        BindClick(_gearBtn, () => { SleepBugAudio.I?.Ui(); SettingsPanel.Open(); });
    }

    static void BindClick(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    static void EnsureEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    void Update()
    {
        if (_drift == null) _drift = FindObjectOfType<DriftSystem>();
        if (_zones == null) _zones = FindObjectOfType<DepthZoneSystem>();
        if (_trash == null) _trash = FindObjectOfType<TrashSpawner>();
        if (_drift != null)
            Refresh(_drift, _zones, _trash);
    }

    /// <summary>启动首屏显隐：false 时整层 HUD 不挡场景。
    /// 规则：同屏只显示一个 HUD——模态 Shell（潮涌井/技能/设置）开着时主 HUD 强制保持隐藏，
    /// 防止「结算→回潮涌井开始界面」这类 Shell 先开、HUD 后被 Bootstrap 拉起的时序造成重叠。</summary>
    public void SetHudVisible(bool visible)
    {
        if (visible && UiModalHost.HasShell)
        {
            // Shell 开着：Canvas 保持激活（关 Shell 时 UiModalShellAnim 要能找到并淡回），
            // 但整组立即透明、不可交互——视觉上等于隐藏
            if (_canvas != null)
                _canvas.gameObject.SetActive(true);
            var g0 = EnsureRootGroup();
            if (g0 != null)
            {
                g0.alpha = 0f;
                g0.blocksRaycasts = false;
                g0.interactable = false;
            }
            return;
        }
        if (_canvas != null)
            _canvas.gameObject.SetActive(visible);
        if (visible)
        {
            var g = EnsureRootGroup();
            if (g != null)
            {
                g.alpha = 1f;
                g.blocksRaycasts = true;
                g.interactable = true;
            }
            NewbieGuide.Ensure().ApplyHudGates();
        }
    }

    public bool IsTideWellVisible =>
        _tideBtn != null && _tideBtn.gameObject.activeSelf;

    public bool IsRankVisible =>
        _rankBtn != null && _rankBtn.gameObject.activeSelf;

    /// <summary>潮涌井底栏按钮（新手高亮用）。</summary>
    public Button TideWellButton => _tideBtn;

    /// <summary>排行奖杯按钮（新手高亮用）。</summary>
    public Button RankButton => _rankBtn;

    /// <summary>潮涌井底栏入口：未达水滴门槛前隐藏。</summary>
    public void SetTideWellVisible(bool visible)
    {
        if (_tideBtn != null)
            _tideBtn.gameObject.SetActive(visible);
        if (_wellStamina != null)
            _wellStamina.gameObject.SetActive(visible);
    }

    /// <summary>藏掉主界面潮涌井入口下的倒计时（旧运行时节点 / Prefab 引用）。</summary>
    static void HideHudTideRegen(DepthHudView view, Button tideBtn)
    {
        if (view != null && view.wellRegenText != null)
            view.wellRegenText.gameObject.SetActive(false);
        if (tideBtn == null) return;
        HideNamedChild(tideBtn.transform, "Regen");
        HideNamedChild(tideBtn.transform, "TideWellRegen");
        if (tideBtn.transform.parent != null)
        {
            HideNamedChild(tideBtn.transform.parent, "Regen");
            HideNamedChild(tideBtn.transform.parent, "TideWellRegen");
        }
    }

    static void HideNamedChild(Transform parent, string name)
    {
        if (parent == null) return;
        var t = parent.Find(name);
        if (t != null) t.gameObject.SetActive(false);
    }

    /// <summary>排行奖杯：未达上浮进度门槛前隐藏。</summary>
    public void SetRankVisible(bool visible)
    {
        if (_rankBtn != null)
            _rankBtn.gameObject.SetActive(visible);
    }

    // ——————————————————— 深度数字 + 花纹分割线 ———————————————————
    void MakeDepthText(Transform parent)
    {
        _depth = NewText(parent, "Depth", Mathf.RoundToInt(UiSlices.D(DepthSize)),
            FontStyle.Bold, TextAnchor.MiddleCenter);
        PlaceCenterY(_depth.rectTransform, DepthCenterY, 340f, DepthSize + 16f);
        _depth.color = new Color(0.91f, 0.957f, 1f, 1f);   // #E8F4FF
        _depth.text = "90000.00M";

        var glow = _depth.gameObject.AddComponent<Shadow>();
        glow.effectColor = new Color(0.31f, 0.765f, 0.91f, 0.55f);
        glow.effectDistance = Vector2.zero;

        if (UiSlices.Has(UiSlices.OrnDepth))
        {
            // S_OrnDepth：深度数字下划线花纹（细长）；模态标题花边请用 S_OrnTitle
            var orn = UiSlices.NewImage(parent, "DepthOrn", UiSlices.OrnDepth, false);
            orn.color = Color.white;
            orn.preserveAspect = true;
            orn.raycastTarget = false;
            PlaceCenterY(orn.rectTransform, OrnCenterY, OrnW, OrnH);
        }
    }

    // ——————————————————— 右侧竖轨：奖杯 + 光感细线进度 + 圆点 + 百分比 ———————————————————
    void MakeRiseBar(Transform parent)
    {
        var track = UiGlowBar.BuildTrack(parent, "RiseBar",
            new Color(0.45f, 0.52f, 0.62f, 0.4f));
        var rt = track.rectTransform;
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.offsetMin = new Vector2(-UiSlices.D(BarInsetR + BarW * 0.5f), UiSlices.D(844f - BarBottom));
        rt.offsetMax = new Vector2(-UiSlices.D(BarInsetR - BarW * 0.5f), -UiSlices.D(BarTop));

        _barFill = UiGlowBar.BuildVerticalFill(rt, "Fill");
        var frt = _barFill.rectTransform;
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = new Vector2(1f, 0f);
        frt.pivot = new Vector2(0.5f, 0f);
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = new Vector2(0f, 0f);

        var knob = UiGlowBar.CreateKnob(rt, "Marker", KnobSize);
        _barMarker = knob.rectTransform;
        _barMarker.anchorMin = new Vector2(0.5f, 0f);
        _barMarker.anchorMax = new Vector2(0.5f, 0f);
        _barMarker.pivot = new Vector2(0.5f, 0.5f);
        _barMarker.anchoredPosition = Vector2.zero;
        knob.raycastTarget = false;

        UiGlowBar.BindVertical(track.gameObject, track, _barFill, knob);

        _pct = NewText(rt, "Pct", Mathf.RoundToInt(UiSlices.D(PctSize)),
            FontStyle.Bold, TextAnchor.MiddleRight);
        var prt = _pct.rectTransform;
        prt.anchorMin = new Vector2(0f, 0f);
        prt.anchorMax = new Vector2(0f, 0f);
        prt.pivot = new Vector2(1f, 0.5f);
        prt.sizeDelta = UiSlices.Ds(PctW, PctSize + 8f);
        prt.anchoredPosition = new Vector2(-UiSlices.D(PctGap + KnobSize * 0.5f), 0f);
        _pct.color = new Color(0.91f, 0.957f, 1f, 0.95f);

        MakeRankButton(parent);
    }

    // ——————————————————— 右轨顶奖杯 → 排行榜 ———————————————————
    void MakeRankButton(Transform parent)
    {
        var hit = MakeClearHit(parent, "RankBtn");
        PlaceCenter(hit.rectTransform, BarInsetR, TrophyCenterY, HitSize, HitSize, fromRight: true);

        if (UiSlices.Has(UiSlices.IconTrophy))
        {
            var icon = UiSlices.NewImage(hit.rectTransform, "Icon", UiSlices.IconTrophy, false);
            icon.color = Color.white;
            icon.preserveAspect = true;
            StretchCenter(icon.rectTransform, TrophySize, TrophySize);
        }

        var btn = hit.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hit;
        _rankBtn = btn;
        // 默认隐藏，等上浮约 5% 再揭开
        hit.gameObject.SetActive(false);
    }

    // ——————————————————— 底栏中 · 水滴 → 形态商城 ———————————————————
    void MakeDropChip(Transform parent)
    {
        var hit = MakeBottomEntry(parent, "DropChip", 195f, false, DropIconW, DropIconH, out var iconSlot);

        var dot = iconSlot.gameObject.AddComponent<Image>();
        dot.raycastTarget = false;
        dot.preserveAspect = true;
        _dropIcon = iconSlot.gameObject.AddComponent<DropIconAnim>();
        // Init 在 Build/Apply 后统一调，烘焙 Prefab 时不要播动画

        _drops = MakeBottomLabel(hit.rectTransform, "DropCount", "0", DropIconH);

        var btn = hit.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hit;
        _dropBtn = btn;
    }

    /// <summary>水滴芯片点击 → 角色（形态 / 图鉴）。</summary>
    void OnDropChipClicked()
    {
        SleepBugAudio.I?.Ui();
        MorphShopPanel.Open();
    }

    // ——————————————————— 底栏右 · 设置齿轮 ———————————————————
    void MakeGearButton(Transform parent)
    {
        var hit = MakeClearHit(parent, "GearBtn");
        PlaceCenter(hit.rectTransform, 390f - GearCenterX, BottomCenterY, HitSize, HitSize, fromRight: true);

        if (UiSlices.Has(UiSlices.IconGear))
        {
            var icon = UiSlices.NewImage(hit.rectTransform, "Icon", UiSlices.IconGear, false);
            icon.color = Color.white;
            icon.preserveAspect = true;
            StretchCenter(icon.rectTransform, SideIconSize, SideIconSize);
        }

        var btn = hit.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hit;
        _gearBtn = btn;
    }

    // ——————————————————— 底栏左 · 潮涌井（四瓣 + 5/5） ———————————————————
    void MakeTideWell(Transform parent)
    {
        var hit = MakeBottomEntry(parent, "TideWell", TideCenterX, false, SideIconSize, SideIconSize, out var iconSlot);

        if (UiSlices.Has(UiSlices.IconTide))
        {
            var icon = iconSlot.gameObject.AddComponent<Image>();
            icon.sprite = UiSlices.Get(UiSlices.IconTide);
            icon.type = Image.Type.Simple;
            icon.color = Color.white;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }

        _wellStamina = MakeBottomLabel(hit.rectTransform, "Stamina",
            SleepBugSave.TideStaminaMax + "/" + SleepBugSave.TideStaminaMax, SideIconSize);
        _wellStamina.color = new Color(0.55f, 0.9f, 1f, 0.95f);

        var btn = hit.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hit;
        _tideBtn = btn;
        // 默认隐藏，等水滴达门槛再由 NewbieGuide 揭开
        hit.gameObject.SetActive(false);
    }

    /// <summary>
    /// 底栏「图标 + 下方数字」：侧栏与水滴底边齐平，数字中心 = BottomLabelY。
    /// </summary>
    static Image MakeBottomEntry(Transform parent, string name, float designCenterX, bool fromRight,
        float iconW, float iconH, out RectTransform iconSlot)
    {
        var hit = MakeClearHit(parent, name);
        float iconForBlock = Mathf.Max(iconH, SideIconSize);
        float blockH = BottomLabelY - BottomCenterY + iconForBlock;
        float midY = (BottomCenterY + BottomLabelY) * 0.5f;
        if (fromRight)
        {
            UiSlices.Anchor(hit.rectTransform,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(-UiSlices.D(designCenterX), -UiSlices.D(midY)),
                UiSlices.Ds(HitSize, blockH));
        }
        else if (Mathf.Approximately(designCenterX, 195f))
        {
            UiSlices.Anchor(hit.rectTransform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -UiSlices.D(midY)),
                UiSlices.Ds(HitSize + 20f, blockH));
        }
        else
        {
            UiSlices.Anchor(hit.rectTransform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(UiSlices.D(designCenterX), -UiSlices.D(midY)),
                UiSlices.Ds(HitSize, blockH));
        }

        var iconGo = new GameObject("Icon");
        iconGo.transform.SetParent(hit.rectTransform, false);
        iconSlot = iconGo.AddComponent<RectTransform>();
        // 底边对齐：底 = BottomCenterY + SideIconSize/2；水滴更高则中心上移
        float iconBottomY = BottomCenterY + SideIconSize * 0.5f;
        float iconCenterY = iconBottomY - iconH * 0.5f;
        float iconOffsetFromBlockTop = (midY - iconCenterY) + iconH * 0.5f;
        UiSlices.Anchor(iconSlot,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -UiSlices.D(iconOffsetFromBlockTop)),
            UiSlices.Ds(iconW, iconH));
        return hit;
    }

    static Text MakeBottomLabel(Transform parent, string name, string initial, float iconH)
    {
        var t = NewText(parent, name, Mathf.RoundToInt(UiSlices.D(BottomLabelSize)),
            FontStyle.Bold, TextAnchor.MiddleCenter);
        float midY = (BottomCenterY + BottomLabelY) * 0.5f;
        float iconForBlock = Mathf.Max(iconH, SideIconSize);
        float blockH = BottomLabelY - BottomCenterY + iconForBlock;
        float labelFromBottom = (midY + blockH * 0.5f) - BottomLabelY;
        UiSlices.Anchor(t.rectTransform,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, UiSlices.D(labelFromBottom)),
            UiSlices.Ds(96f, BottomLabelSize + 8f));
        t.color = new Color(0.91f, 0.957f, 1f, 0.95f);
        t.raycastTarget = false;
        t.text = initial;
        return t;
    }

    /// <summary>透明命中板：可点、完全看不见（开放式无按钮底）。</summary>
    static Image MakeClearHit(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        var img = go.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.color = new Color(1f, 1f, 1f, 0f); // 全透明，仍可 raycast
        img.raycastTarget = true;
        return img;
    }

    static void PlaceCenterY(RectTransform rt, float designCenterY, float designW, float designH)
    {
        UiSlices.Anchor(rt,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -UiSlices.D(designCenterY)),
            UiSlices.Ds(designW, designH));
    }

    /// <summary>fromRight=true 时 designX 表示距右边缘的中心距；否则为距左。</summary>
    static void PlaceCenter(RectTransform rt, float designX, float designCenterY,
        float designW, float designH, bool fromRight)
    {
        if (fromRight)
        {
            UiSlices.Anchor(rt,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(-UiSlices.D(designX), -UiSlices.D(designCenterY)),
                UiSlices.Ds(designW, designH));
        }
        else
        {
            UiSlices.Anchor(rt,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(UiSlices.D(designX), -UiSlices.D(designCenterY)),
                UiSlices.Ds(designW, designH));
        }
    }

    static void StretchCenter(RectTransform rt, float designW, float designH)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = UiSlices.Ds(designW, designH);
    }

    // ——————————————————— 里程碑态：水母下方文字，3s 后淡出，无按钮 ———————————————————
    void MakeMilestone(Transform parent)
    {
        var root = new GameObject("Milestone");
        root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        UiSlices.Anchor(rt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -UiSlices.D(MsTop)),
            new Vector2(0f, UiSlices.D(160f)));
        _msGroup = root.AddComponent<CanvasGroup>();
        _msGroup.alpha = 0f;
        _msGroup.blocksRaycasts = false;

        var v = root.AddComponent<VerticalLayoutGroup>();
        v.spacing = UiSlices.D(8f);
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = false;
        v.childControlHeight = false;
        v.childForceExpandWidth = false;
        v.childForceExpandHeight = false;

        var small = NewText(rt, "MsSmall", Mathf.RoundToInt(UiSlices.D(12f)),
            FontStyle.Normal, TextAnchor.MiddleCenter);
        small.text = "已 抵 达";
        small.color = new Color(0.541f, 0.659f, 0.722f, 1f);   // #8AA8B8
        small.GetComponent<RectTransform>().sizeDelta = UiSlices.Ds(342f, 24f);

        _msZone = NewText(rt, "MsZone", Mathf.RoundToInt(UiSlices.D(32f)),
            FontStyle.Bold, TextAnchor.MiddleCenter);
        _msZone.color = new Color(0.91f, 0.957f, 1f, 1f);
        _msZone.GetComponent<RectTransform>().sizeDelta = UiSlices.Ds(342f, 56f);
        var zg = _msZone.gameObject.AddComponent<Shadow>();
        zg.effectColor = new Color(0.498f, 0.91f, 1f, 0.6f);
        zg.effectDistance = Vector2.zero;

        _msDesc = NewText(rt, "MsDesc", Mathf.RoundToInt(UiSlices.D(15f)),
            FontStyle.Normal, TextAnchor.MiddleCenter);
        _msDesc.color = new Color(0.722f, 0.831f, 0.894f, 1f);  // #B8D4E4
        _msDesc.GetComponent<RectTransform>().sizeDelta = UiSlices.Ds(342f, 34f);

        _msRoot = rt;
    }

    /// <summary>
    /// 到达提示：统一走 <see cref="SurfaceWonder"/> Prefab 动画（深度带 / 离线等）。
    /// HUD 内旧 Milestone 条已停用。
    /// </summary>
    public void ShowMilestone(string zoneName, string desc)
    {
        if (SurfaceWonder.I != null)
            SurfaceWonder.I.PlayCustom(zoneName, desc);
        else
            Debug.LogWarning("[DepthHUD] SurfaceWonder 未就绪，跳过到达提示：" + zoneName);
    }

    // ——————————————————— 每帧刷新 ———————————————————
    public void Refresh(DriftSystem drift, DepthZoneSystem zones, TrashSpawner trash)
    {
        if (_depth == null || drift == null) return;

        // 对照设计稿「90000.00M」：显示绝对深度（米）+ 两位小数 + M
        _depth.text = Mathf.Abs(drift.Depth).ToString("0.00", CultureInfo.InvariantCulture) + "M";

        float p = Mathf.Clamp01(drift.Rose / DriftSystem.TotalSpan);
        NewbieGuide.I?.OnRiseProgress(p);
        if (_barFill != null)
        {
            var frt = _barFill.rectTransform;
            float h = frt.parent.GetComponent<RectTransform>().rect.height;
            frt.offsetMax = new Vector2(0f, h * p);
            _barFill.enabled = p > 0.0005f;

            if (_barMarker != null)
            {
                _barMarker.anchorMin = new Vector2(0.5f, p);
                _barMarker.anchorMax = new Vector2(0.5f, p);
                _barMarker.anchoredPosition = Vector2.zero;
            }
            if (_pct != null)
            {
                _pct.rectTransform.anchorMin = new Vector2(0f, p);
                _pct.rectTransform.anchorMax = new Vector2(0f, p);
                _pct.rectTransform.anchoredPosition =
                    new Vector2(-UiSlices.D(PctGap + KnobSize * 0.5f), 0f);
                _pct.text = (p * 100f).ToString("0.00", CultureInfo.InvariantCulture) + "%";
            }
        }

        if (_drops != null)
        {
            string drop = FormatDropCount(trash != null ? trash.WaterDrops : 0);
            if (_pop > 0 && Time.time < _popT) drop += "  +" + _pop;
            _drops.text = drop;
            _drops.transform.localScale = Time.time < _popT
                ? Vector3.one * (1f + 0.12f * Mathf.Sin((_popT - Time.time) * 12f))
                : Vector3.one;
        }

        if (_wellStamina != null)
        {
            int s = SleepBugSave.I != null ? SleepBugSave.I.TideStamina : SleepBugSave.TideStaminaMax;
            _wellStamina.text = s + "/" + SleepBugSave.TideStaminaMax;
        }
    }

    public void OnCollected(int n)
    {
        _pop = n;
        _popT = Time.time + 0.6f;
        // 水滴闪白由飞行进度提前触发（TrashSpawner / Xia），此处只刷新数字跳动
    }

    /// <summary>水滴图标屏幕坐标（供垃圾飞向芯片）。</summary>
    public Vector3 DropIconScreenPosition()
    {
        if (_dropIcon == null)
            return new Vector3(Screen.width * 0.5f, Screen.height * 0.12f, 0f);
        return RectTransformUtility.WorldToScreenPoint(null, _dropIcon.transform.position);
    }

    /// <summary>水滴数量：对照稿「100.22M」风格；小数字直接显示，大数缩写。</summary>
    static string FormatDropCount(int n)
    {
        if (n >= 1000000)
            return (n / 1000000.0).ToString("0.00", CultureInfo.InvariantCulture) + "M";
        if (n >= 10000)
            return (n / 1000.0).ToString("0.00", CultureInfo.InvariantCulture) + "K";
        return n.ToString(CultureInfo.InvariantCulture);
    }

    // ——————————————————— 工具 ———————————————————
    static Text NewText(Transform parent, string goName, int size, FontStyle style, TextAnchor align)
    {
        var go = new GameObject(goName);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        var t = go.AddComponent<Text>();
        // 真字重优先：Bold → Medium 字重本体，不让 Unity 做伪粗（伪粗在 44px 大数字上很难看）
        bool wantBold = style == FontStyle.Bold;
        Font bf = UiFontBold;
        if (wantBold && bf != null)
        {
            t.font = bf;
            t.fontStyle = FontStyle.Normal;
        }
        else
        {
            t.font = UiFont ?? FallbackFont();
            t.fontStyle = style;
        }
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static Font _fallback;

    /// <summary>
    /// 最后的兜底：只用 Unity 自带的 LegacyRuntime.ttf。
    ///
    /// ⚠️ 这里曾经引用过 Microsoft YaHei / SimHei / PingFang SC，已删除，请勿改回。
    ///    原因：微软雅黑版权归方正电子、苹方归 Apple、SimHei 归中易，
    ///    随 Windows/macOS 的授权只覆盖"在系统内显示"，不含再分发。
    ///    而 Unity 动态字体默认勾选 Include Font Data，WebGL / 微信小游戏平台
    ///    更会忽略该设置、强制把字体数据内嵌进包 —— 等于分发雅黑，属侵权。
    ///
    ///    LegacyRuntime 只有拉丁字形（中文会缺），但它是 Unity 官方允许随 build 分发的。
    ///    正常流程不会走到这里：UiFont 会优先加载打进包的 Noto Sans SC 子集。
    /// </summary>
    static Font FallbackFont()
    {
        if (_fallback != null) return _fallback;
        _fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return _fallback;
    }
}
