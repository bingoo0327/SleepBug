using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 主界面 HUD —— 对齐 <c>UI/主玩法.psd</c>（开放式：无 Chip 实底）。
///
/// 布局（2026-09-22）：
///   · 顶中：深度数字 + 花纹分割线
///   · 右侧竖轨：细线进度 + 圆点 + 百分比
///   · 底栏：潮涌井（四瓣） / 水滴（形态商城） / 设置齿轮
///
/// 设计基准 390×844，Unity 参考分辨率 750×1624，换算系数 UiSlices.K。
/// 对外接口（DeepSeaBootstrap / TrashSpawner 依赖，勿改签名）：
///   Build() / Refresh(drift, zones, trash) / OnCollected(n)
/// </summary>
public class DepthHUD : MonoBehaviour
{
    // —— 设计稿坐标（390×844 · 主玩法.psd）——
    const float DesignH      = 844f;
    const float DepthCenterY = 67.0f;
    const float DepthSize    = 28f;   // 对照 PSD「90000.00M」字高 ~26
    const float OrnCenterY   = 93.0f;
    const float OrnW         = 158.4f, OrnH = 20f;

    const float BarInsetR    = 45f;   // 竖轨中心距右
    const float BarW         = 2f;    // 细窄竖轨
    const float BarTop       = 186f;
    const float BarBottom    = 687f;
    const float KnobSize     = 12f;
    const float PctW         = 48f, PctGap = 8f, PctSize = 11f;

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
    /// <summary>全局 UI 字体：小赖简体（单字重）；加载失败兜底 LegacyRuntime。</summary>
    public static Font UiFont
    {
        get
        {
            if (_uiFont == null)
            {
                _uiFont = Resources.Load<Font>("Font/XiaolaiSC-Regular");
                if (_uiFont == null) _uiFont = FallbackFont();
            }
            return _uiFont;
        }
        set { _uiFont = value; }
    }

    /// <summary>全局 UI 字体：小赖简体（单字重，粗体与常规同一款，不叠加 Unity 伪粗）。</summary>
    public static Font UiFontBold
    {
        get
        {
            if (_uiFontBold == null) _uiFontBold = Resources.Load<Font>("Font/XiaolaiSC-Regular");
            if (_uiFontBold == null) _uiFontBold = FallbackFont();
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
    RectTransform _msRoot;
    Text _msZone;
    Text _msDesc;
    CanvasGroup _msGroup;
    float _msT;
    DropIconAnim _dropIcon;
    RectTransform _tideIcon, _gearIcon, _dropIconIcon;
    Text _wellStamina;
    Button _tideBtn, _dropBtn, _gearBtn;
    Button _signInBtn, _rankBtn, _musicBtn;
    Image _signInDot;
    float _signInDotTimer;
    RectTransform _topEntriesRoot;
    Button _topEntriesToggleBtn;
    Text _topEntriesToggleLabel;
    bool _topEntriesExpanded = true;

    // —— 左上三标签错峰入场/退场动画 ——
    const float TopEntryAnimDuration = 0.18f;    // 单标签时长（秒，unscaled）
    const float TopEntryAnimStagger  = 0.06f;    // 相邻标签错峰间隔（秒）
    const float TopEntryAnimUpPx     = 16f;      // 起始位置相对固定槽位上移（设计 px）
    const float TopEntryAnimScale    = 0.8f;     // 起始 scale（退场终点同值）

    sealed class TopEntryItem
    {
        public Button button;
        public RectTransform rect;
        public CanvasGroup group;
        public Vector2 basePos;
        public Vector3 baseScale;
    }

    List<TopEntryItem> _topEntries;
    Coroutine _topEntriesAnim;

    DriftSystem _drift;
    DepthZoneSystem _zones;
    TrashSpawner _trash;

    int _pop;
    float _popT;

    // —— 宝箱水滴入账收获动画（仅显示层，不碰真实水滴数值）——
    // 滴答音 sfx_wheel_tick 实测 2.064s、20 次等距滴答（约 0.10s 一次）；
    // 数字跳加与音效共用同一时间轴，总时长取 AudioClip.length，按 20 拍均分。
    // 图标脉冲次数已与数字档位解耦：数字仍 20 档，图标只做 10 次来回（观感减半）。
    const int GainPulseCount = 20;            // 音效滴答次数 = 数字跳加档位（数字侧不动）
    const int GainPulseRounds = 10;           // 图标脉冲来回次数（= GainPulseCount × 0.5）
    const float GainPulsePeak = 1.2f;         // 图标脉冲峰值（1.0 ↔ 1.2）
    const float GainFallbackDuration = 1f;    // 音效缺失时的兜底总时长
    const int GainNumberStepMin = 5;          // 数字每档最小步长：100 → +5，200 → +10
    bool _gainActive;
    float _gainStart;
    float _gainDuration;
    int _gainFrom;
    int _gainTo;
    int _gainStep;
    bool _gainIconDirty;                      // 动画开始/中断后需要把图标缩放归 1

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
            UiSafeArea.Ensure(go);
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
        EnsureTopEntries(view);

        // 门控默认关：未达水滴门槛前不显示潮涌井
        SetTideWellVisible(false);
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
        scaler.matchWidthOrHeight = 1f;   // 高度优先：纵向按屏高缩放，iPad 竖屏不裁上下
        canvasGo.AddComponent<GraphicRaycaster>();
        canvasGo.AddComponent<UiSafeArea>();

        // 根归一化为整屏（根 Canvas 无父矩形，走单点锚 + 尺寸/中心写法）。
        var rootRt = canvasGo.GetComponent<RectTransform>() ?? canvasGo.AddComponent<RectTransform>();
        UiSafeArea.StretchFull(rootRt);

        MakeDepthText(canvasGo.transform);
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
        _tideIcon = view.tideIcon;
        _gearIcon = view.gearIcon;
        _dropIconIcon = view.dropIconRect;
        if (_dropIconIcon == null && _dropBtn != null)
            _dropIconIcon = _dropBtn.transform.Find("Icon") as RectTransform;
        _gearBtn = view.gearButton;
        _signInBtn = view.signInButton;
        _rankBtn = view.rankButton;
        _signInDot = view.signInDot;
        _msRoot = view.milestoneRoot;
        _msGroup = view.milestoneGroup;
        _msZone = view.milestoneZone;
        _msDesc = view.milestoneDesc;

        // 到达提示已并入 SurfaceWonder Prefab，隐藏 HUD 内旧 Milestone
        if (_msRoot != null)
            _msRoot.gameObject.SetActive(false);

        // prefab 可能烘焙旧字体：水滴数字 / 潮涌井体力数字统一改小赖简体
        ApplyUiFont(_drops);
        ApplyUiFont(_wellStamina);
        EnsureGearLabel();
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
        BindClick(_tideBtn, () => OnHudTap(_tideIcon, () => TideCurtainPanel.Open()));
        BindClick(_dropBtn, () => OnHudTap(_dropIconIcon, OnDropChipClicked));
        BindClick(_gearBtn, () => OnHudTap(_gearIcon, () => SettingsPanel.Open()));
    }

    /// <summary>
    /// 顶部入口：左上竖排，「签到」在上、「海榜」在下。
    /// Prefab 未烘焙字段时在运行时补建；旧 RankBtn 节点保持停用。
    /// </summary>
    void EnsureTopEntries(DepthHudView view)
    {
        // 统一父容器：左上锚定，顶部较原 topInset=44 下移 50 → 94 设计 px（经 UiSlices.D 换算）。
        const float leftInset = 18f;
        const float topInset = 44f + 50f;
        const float arrowRowH = 44f;
        const float entryW = 64f;
        const float entryH = 44f;
        const float entryGap = 10f;
        const float totalH = arrowRowH + entryGap + 3f * entryH + 2f * entryGap;
        if (_topEntriesRoot == null && _canvas != null)
        {
            var rootGo = new GameObject("TopEntriesRoot");
            rootGo.transform.SetParent(_canvas.transform, false);
            _topEntriesRoot = rootGo.AddComponent<RectTransform>();
            UiSlices.Anchor(_topEntriesRoot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(UiSlices.D(leftInset), -UiSlices.D(topInset)),
                UiSlices.Ds(entryW, totalH));
            EnsureTopEntriesToggle(_topEntriesRoot, arrowRowH);
        }

        if (view != null && _signInBtn == null) _signInBtn = view.signInButton;
        if (view != null && _rankBtn == null) _rankBtn = view.rankButton;
        if (_signInBtn == null)
            _signInBtn = MakeTopEntry("SignInEntry", "签到", 0, false, out _signInDot);
        // 签到待领提示点已下线：不再生成 Dot；若 Prefab 仍引用残留 Dot 节点则停用隐藏，并停止刷新驱动
        if (_signInDot != null) _signInDot.gameObject.SetActive(false);
        if (view != null && view.signInDot != null) view.signInDot.gameObject.SetActive(false);
        _signInDot = null;
        if (_rankBtn == null)
            _rankBtn = MakeTopEntry("RankEntry", "海榜", 1, false, out _);
        if (_musicBtn == null)
            _musicBtn = MakeTopEntry("MusicEntry", "音乐", 2, false, out _);
        if (view != null)
        {
            view.signInButton = _signInBtn;
            view.rankButton = _rankBtn;
            view.signInDot = null;
        }
        BindClick(_signInBtn, () => OnHudTap(null, () => SignInPanel.Open()));
        BindClick(_rankBtn, () => OnHudTap(null, () => RankPanel.Open()));
        BindClick(_musicBtn, () => OnHudTap(null, () => MusicPanel.Open()));
        HideNamedChild(_canvas != null ? _canvas.transform : null, "RankBtn");

        CacheTopEntries();

        // 每次进入主界面默认展开，不写存档（首次直接落到展开态，不播动画）。
        _topEntriesExpanded = true;
        ApplyTopEntriesState(false);
    }

    /// <summary>折叠按钮：容器内第一行，透明命中板 + 单个文字按钮（展开「收起」/ 收起「展开」）。</summary>
    void EnsureTopEntriesToggle(RectTransform parent, float rowH)
    {
        var hit = MakeClearHit(parent, "TopEntriesToggle");
        UiSlices.Anchor(hit.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            Vector2.zero, UiSlices.Ds(64f, rowH));
        var btn = hit.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hit;
        _topEntriesToggleBtn = btn;

        // 字体比三标签稍粗一档：走 UiFontBold（小赖单字重，NewText 不叠 Unity 伪粗），字号 16。
        var label = NewText(hit.transform, "Label", Mathf.RoundToInt(UiSlices.D(16f)),
            FontStyle.Bold, TextAnchor.MiddleCenter);
        UiSlices.Anchor(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(64f, rowH));
        label.color = new Color(0.91f, 0.957f, 1f, 0.92f);
        label.text = "收起";
        _topEntriesToggleLabel = label;

        BindClick(_topEntriesToggleBtn, ToggleTopEntries);
    }

    /// <summary>收集三标签动画节点：运行时挂/复用 CanvasGroup，记录固定槽位与基础缩放。</summary>
    void CacheTopEntries()
    {
        _topEntries = new List<TopEntryItem>();
        AddTopEntry(_signInBtn);
        AddTopEntry(_rankBtn);
        AddTopEntry(_musicBtn);
    }

    void AddTopEntry(Button btn)
    {
        if (btn == null) return;
        var rt = btn.transform as RectTransform;
        if (rt == null) return;
        var group = btn.GetComponent<CanvasGroup>();
        if (group == null) group = btn.gameObject.AddComponent<CanvasGroup>();
        _topEntries.Add(new TopEntryItem
        {
            button = btn,
            rect = rt,
            group = group,
            basePos = rt.anchoredPosition,
            baseScale = rt.localScale,
        });
    }

    void ToggleTopEntries()
    {
        _topEntriesExpanded = !_topEntriesExpanded;
        ApplyTopEntriesState(true);
    }

    void UpdateTopEntriesToggleLabel()
    {
        if (_topEntriesToggleLabel != null)
            _topEntriesToggleLabel.text = _topEntriesExpanded ? "收起" : "展开";
    }

    /// <summary>按目标状态立即复位三标签（无动画）。</summary>
    void SnapTopEntries(bool expanded)
    {
        if (_topEntries == null) return;
        Vector2 up = new Vector2(0f, UiSlices.D(TopEntryAnimUpPx));
        for (int i = 0; i < _topEntries.Count; i++)
        {
            var it = _topEntries[i];
            if (it.button == null) continue;
            bool active = expanded;
            it.button.gameObject.SetActive(active);
            it.rect.anchoredPosition = active ? it.basePos : it.basePos + up;
            it.rect.localScale = active ? it.baseScale : it.baseScale * TopEntryAnimScale;
            it.group.alpha = active ? 1f : 0f;
            it.group.blocksRaycasts = active;
            it.group.interactable = active;
            it.button.interactable = active;
        }
    }

    /// <summary>展开/收起：文案即时切换；animated=false 时直接落到目标态。</summary>
    void ApplyTopEntriesState(bool animated)
    {
        UpdateTopEntriesToggleLabel();
        if (_topEntriesAnim != null)
        {
            StopCoroutine(_topEntriesAnim);
            _topEntriesAnim = null;
        }
        if (_topEntries == null || _topEntries.Count == 0 || !animated)
        {
            SnapTopEntries(_topEntriesExpanded);
            return;
        }
        _topEntriesAnim = StartCoroutine(CoAnimateTopEntries(_topEntriesExpanded));
    }

    /// <summary>
    /// 三标签错峰动画（unscaledTime）：展开 签到→海榜→音乐 自上而下落入槽位；
    /// 收起 音乐→海榜→签到 反向错峰收回，结束后 SetActive(false) 并关闭交互。
    /// </summary>
    System.Collections.IEnumerator CoAnimateTopEntries(bool expand)
    {
        int n = _topEntries.Count;
        Vector2 up = new Vector2(0f, UiSlices.D(TopEntryAnimUpPx));

        // 复位到本次动画起点：展开从隐藏态起；收起先把所有标签复位为完全展开态作退场起点。
        for (int i = 0; i < n; i++)
        {
            var it = _topEntries[i];
            it.button.gameObject.SetActive(true);
            it.group.blocksRaycasts = false;
            it.group.interactable = false;
            it.button.interactable = false;
            if (expand)
            {
                it.rect.anchoredPosition = it.basePos + up;
                it.rect.localScale = it.baseScale * TopEntryAnimScale;
                it.group.alpha = 0f;
            }
            else
            {
                it.rect.anchoredPosition = it.basePos;
                it.rect.localScale = it.baseScale;
                it.group.alpha = 1f;
            }
        }

        float elapsed = 0f;
        while (true)
        {
            elapsed += Time.unscaledDeltaTime;
            bool allDone = true;
            for (int i = 0; i < n; i++)
            {
                var it = _topEntries[i];
                int order = expand ? i : (n - 1 - i);
                float delay = order * TopEntryAnimStagger;
                float t = Mathf.Clamp01((elapsed - delay) / TopEntryAnimDuration);
                float e = 1f - Mathf.Pow(1f - t, 3f);   // EaseOut cubic
                if (expand)
                {
                    it.group.alpha = e;
                    it.rect.localScale = Vector3.LerpUnclamped(it.baseScale * TopEntryAnimScale, it.baseScale, e);
                    it.rect.anchoredPosition = Vector2.LerpUnclamped(it.basePos + up, it.basePos, e);
                }
                else
                {
                    it.group.alpha = 1f - e;
                    it.rect.localScale = Vector3.LerpUnclamped(it.baseScale, it.baseScale * TopEntryAnimScale, e);
                    it.rect.anchoredPosition = Vector2.LerpUnclamped(it.basePos, it.basePos + up, e);
                }
                it.group.blocksRaycasts = false;
                it.group.interactable = false;
                it.button.interactable = false;
                if (t < 1f) allDone = false;
            }
            if (allDone) break;
            yield return null;
        }

        for (int i = 0; i < n; i++)
        {
            var it = _topEntries[i];
            if (expand)
            {
                it.group.alpha = 1f;
                it.rect.localScale = it.baseScale;
                it.rect.anchoredPosition = it.basePos;
                it.group.blocksRaycasts = true;
                it.group.interactable = true;
                it.button.interactable = true;
            }
            else
            {
                it.group.alpha = 0f;
                it.rect.localScale = it.baseScale * TopEntryAnimScale;
                it.rect.anchoredPosition = it.basePos + up;
                it.group.blocksRaycasts = false;
                it.group.interactable = false;
                it.button.interactable = false;
                it.button.gameObject.SetActive(false);
            }
        }
        _topEntriesAnim = null;
    }

    Button MakeTopEntry(string goName, string label, int slot, bool withDot, out Image dot)
    {
        dot = null;
        // 左上竖排：挂在 TopEntriesRoot 内，箭头行（44）之下按槽位向下排（设计 px，经 UiSlices.D 换算）。
        const float arrowRowH = 44f;
        const float entryW = 64f;
        const float entryH = 44f;
        const float entryGap = 10f;
        Transform parent = _topEntriesRoot != null ? (Transform)_topEntriesRoot : _canvas.transform;
        var go = new GameObject(goName);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        UiSlices.Anchor(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, -UiSlices.D(arrowRowH + entryGap + slot * (entryH + entryGap))),
            UiSlices.Ds(entryW, entryH));
        var hit = go.AddComponent<Image>();
        hit.sprite = UiSlices.White();
        hit.color = new Color(1f, 1f, 1f, 0f);
        hit.raycastTarget = true;
        var btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hit;

        var t = NewText(rt, "Label", Mathf.RoundToInt(UiSlices.D(15f)), FontStyle.Bold,
            TextAnchor.MiddleCenter);
        UiSlices.Anchor(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(0f, UiSlices.D(3f)), UiSlices.Ds(64f, 28f));
        t.color = new Color(0.91f, 0.957f, 1f, 0.92f);
        t.text = label;

        if (withDot)
        {
            if (UiSlices.Has(UiSlices.DropDot))
            {
                dot = UiSlices.NewImage(rt, "Dot", UiSlices.DropDot, false);
                dot.color = new Color(1f, 0.78f, 0.42f, 1f);
            }
            else
            {
                dot = UiOpenStyle.AddFlatPlate(rt, "Dot", new Color(1f, 0.78f, 0.42f, 1f));
                dot.sprite = UiSlices.White();
            }
            dot.preserveAspect = true;
            dot.raycastTarget = false;
            UiSlices.Anchor(dot.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(-UiSlices.D(8f), -UiSlices.D(8f)),
                UiSlices.Ds(11f, 11f));
            dot.gameObject.SetActive(false);
        }
        return btn;
    }

    void RefreshSignInDot()
    {
        if (_signInDot == null) return;
        if (Time.unscaledTime < _signInDotTimer) return;
        _signInDotTimer = Time.unscaledTime + 2f;
        bool pending = false;
        try { pending = SignInService.HasPendingReward(); }
        catch { pending = false; }
        if (_signInDot.gameObject.activeSelf != pending)
            _signInDot.gameObject.SetActive(pending);
    }

    /// <summary>底栏按钮统一反馈：图标放大回弹 + 原打开逻辑；点击音由 UiButtonPressSound 在 PointerDown 播。</summary>
    void OnHudTap(RectTransform icon, UnityEngine.Events.UnityAction action)
    {
        if (icon != null) StartCoroutine(IconPunch(icon));
        action?.Invoke();
    }

    /// <summary>图标放大回弹（中心 pivot，unscaled 时间）；每次点击重新计时，不叠加叠加态。</summary>
    System.Collections.IEnumerator IconPunch(RectTransform icon)
    {
        const float Peak = 1.18f;      // 放大峰值
        const float Up = 0.07f;        // 快速放大时长
        const float Down = 0.18f;      // 回弹时长
        Vector3 from = icon.localScale;
        // 放大段
        for (float t = 0f; t < Up; t += Time.unscaledDeltaTime)
        {
            icon.localScale = Vector3.LerpUnclamped(from, Vector3.one * Peak, t / Up);
            yield return null;
        }
        // 回弹段
        for (float t = 0f; t < Down; t += Time.unscaledDeltaTime)
        {
            icon.localScale = Vector3.LerpUnclamped(Vector3.one * Peak, Vector3.one, t / Down);
            yield return null;
        }
        icon.localScale = Vector3.one;
    }

    static void BindClick(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        UiButtonPressSound.Attach(btn, PressSoundKind.Tap);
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
        RefreshSignInDot();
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

    /// <summary>潮涌井底栏按钮（新手高亮用）。</summary>
    public Button TideWellButton => _tideBtn;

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
        MorphShopPanel.Open();
    }

    // ——————————————————— 底栏右 · 设置齿轮 ———————————————————
    void MakeGearButton(Transform parent)
    {
        // 与水滴 / 潮涌井同构：底边锚 hit + 图标 slot，避免两套锚定体系。
        var hit = MakeBottomEntry(parent, "GearBtn", 390f - GearCenterX, true,
            SideIconSize, SideIconSize, out var iconSlot);

        if (UiSlices.Has(UiSlices.IconGear))
        {
            var icon = iconSlot.gameObject.AddComponent<Image>();
            icon.sprite = UiSlices.Get(UiSlices.IconGear);
            icon.type = Image.Type.Simple;
            icon.color = Color.white;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }

        // 代码兜底路径（无 prefab / 编辑器烘焙）不经 ApplyView 时也要有文字；
        // ApplyView 的 EnsureGearLabel 会按名字找到它并统一字体，不会重复创建。
        MakeBottomLabel(hit.rectTransform, "GearLabel", "设置", SideIconSize);

        var btn = hit.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hit;
        _gearBtn = btn;
    }

    /// <summary>设置齿轮下方「设置」标签：与底栏另两处标签同一行；prefab / 代码两条路径都由 ApplyView 调到。</summary>
    void EnsureGearLabel()
    {
        // 正常路径：标签挂在 GearBtn hit 内、底边锚，与 DropCount / Stamina 完全同构。
        // 旧实现挂在根 Canvas 且用顶部锚，安全区上移根底后两套坐标系 Y 解析不同 → 「设置」偏移。
        if (_gearBtn != null)
        {
            var hit = _gearBtn.transform;
            var existing = hit.Find("GearLabel");
            if (existing != null)
            {
                var old = existing.GetComponent<Text>();
                if (old != null)
                {
                    ApplyUiFont(old);
                    old.text = "设置";
                }
                return;
            }

            MakeBottomLabel(hit, "GearLabel", "设置", SideIconSize);
            return;
        }

        // 临时兜底：仅当 GearBtn 尚未绑定（异常路径）时保留旧的挂根写法，避免空引用。
        if (_canvas == null) return;
        var fallback = _canvas.transform.Find("GearLabel");
        if (fallback != null)
        {
            var old = fallback.GetComponent<Text>();
            if (old != null)
            {
                ApplyUiFont(old);
                old.text = "设置";
            }
            return;
        }

        var t = NewText(_canvas.transform, "GearLabel",
            Mathf.RoundToInt(UiSlices.D(BottomLabelSize)), FontStyle.Bold, TextAnchor.MiddleCenter);
        PlaceCenter(t.rectTransform, 390f - GearCenterX, BottomLabelY, 96f, 22f, fromRight: true);
        t.color = new Color(0.91f, 0.957f, 1f, 0.95f);
        t.raycastTarget = false;
        t.text = "设置";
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
        // 底边锚定：安全区把根底上移后整组底栏随根底留在安全区内
        // （原顶部定位在 iPhone 安全区下会掉进 Home Indicator 区）。
        float centerFromBottom = DesignH - midY;
        if (fromRight)
        {
            UiSlices.Anchor(hit.rectTransform,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(-UiSlices.D(designCenterX), UiSlices.D(centerFromBottom)),
                UiSlices.Ds(HitSize, blockH));
        }
        else if (Mathf.Approximately(designCenterX, 195f))
        {
            UiSlices.Anchor(hit.rectTransform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, UiSlices.D(centerFromBottom)),
                UiSlices.Ds(HitSize + 20f, blockH));
        }
        else
        {
            UiSlices.Anchor(hit.rectTransform,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(UiSlices.D(designCenterX), UiSlices.D(centerFromBottom)),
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

        if (_drops != null)
        {
            // 宝箱入账动画：与滴答音同一时间轴推进。
            bool gainAnimating = _gainActive;
            float gainK = 1f;
            if (gainAnimating)
            {
                gainK = (Time.unscaledTime - _gainStart) / Mathf.Max(0.01f, _gainDuration);
                if (gainK >= 1f)
                {
                    // 动画结束：本帧起回到真实值（真实值即 _gainTo），图标缩放归 1。
                    gainK = 1f;
                    gainAnimating = false;
                    _gainActive = false;
                }
            }

            // 数字：入账动画期间显示逐档跳加值，结束后直接显示真实值。
            int shown = gainAnimating ? GainDisplayValue(gainK) : (trash != null ? trash.WaterDrops : 0);
            string drop = FormatDropCount(shown);
            if (_pop > 0 && Time.time < _popT) drop += "  +" + _pop;
            _drops.text = drop;

            // 数字只保留垃圾/小虾收集的原有脉冲；宝箱入账不再放大数字文本。
            _drops.transform.localScale = Time.time < _popT
                ? Vector3.one * (1f + 0.12f * Mathf.Sin((_popT - Time.time) * 12f))
                : Vector3.one;

            // 水滴图标：跟随滴答节拍 1.0↔1.8 激烈脉冲；结束或中断时归 1。
            // 非宝箱动画期间不写 localScale，避免盖掉 DropIconAnim 的收集脉冲。
            var icon = ResolveGainIcon();
            if (icon != null)
            {
                if (gainAnimating)
                {
                    icon.localScale = Vector3.one * GainPulseScale(gainK);
                    _gainIconDirty = true;
                }
                else if (_gainIconDirty)
                {
                    _gainIconDirty = false;
                    icon.localScale = Vector3.one;
                }
            }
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

    /// <summary>
    /// 宝箱水滴入账表现（仅显示层）：箱子飞抵水滴图标、滴答音响起时调用。
    /// 数字从 <paramref name="from"/> 逐档跳加到 <paramref name="to"/>（100 → +5、200 → +10，
    /// 一拍一档），图标同步 1.0↔1.8 脉冲；两者总时长都取滴答音 clip.length。
    /// 真实水滴已由 <see cref="TrashSpawner.AddDrops"/> 一次性入账，这里不改任何真实数值/存档。
    /// 服务端口径：奇观分支（GrantWonder / GrantWonderEntry）不要调用本方法。
    /// </summary>
    public void OnDropsGranted(int from, int to)
    {
        if (to < from) to = from;

        _gainFrom = from;
        _gainTo = to;
        _gainStep = ResolveGainStep(to - from);
        _gainDuration = ResolveDropTickLength();
        _gainStart = Time.unscaledTime;
        _gainActive = true;
        _gainIconDirty = true;
    }

    /// <summary>
    /// 数字步长：以音效滴答次数为档位基准，取 5 的整数倍。
    /// 实测 20 拍时 100 → +5（20 档）、200 → +10（20 档）；其他增量取最接近的 5 的倍数，最低 +5。
    /// </summary>
    static int ResolveGainStep(int delta)
    {
        if (delta <= 0) return GainNumberStepMin;
        int preferred = Mathf.RoundToInt(delta / (float)GainPulseCount);
        int step = Mathf.RoundToInt(preferred / (float)GainNumberStepMin) * GainNumberStepMin;
        return Mathf.Max(GainNumberStepMin, step);
    }

    /// <summary>当前显示值：按时间轴逐拍跳加；最后一拍直接落到真实新值，避免停在中间档。</summary>
    int GainDisplayValue(float k)
    {
        int steps = Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(k) * GainPulseCount + 0.5f),
            0, GainPulseCount);
        if (steps >= GainPulseCount) return _gainTo;
        return Mathf.Min(_gainTo, _gainFrom + steps * _gainStep);
    }

    /// <summary>滴答音时长（动画总时长对齐 AudioClip.length）；素材缺失回退常量。</summary>
    static float ResolveDropTickLength()
    {
        var clip = Resources.Load<AudioClip>(SleepBugAssets.SfxDropTick);
        return clip != null && clip.length > 0.01f ? clip.length : GainFallbackDuration;
    }

    /// <summary>收获动画作用的水滴图标（优先 HUD 记录的图标矩形，回退 DropIconAnim 节点）。</summary>
    RectTransform ResolveGainIcon()
    {
        return _dropIconIcon != null
            ? _dropIconIcon
            : (_dropIcon != null ? _dropIcon.transform as RectTransform : null);
    }

    /// <summary>图标缩放归 1（HUD 隐藏中断动画时兜底）。</summary>
    void ResetGainIconScale()
    {
        var icon = ResolveGainIcon();
        if (icon != null) icon.localScale = Vector3.one;
        _gainIconDirty = false;
    }

    /// <summary>
    /// 图标脉冲曲线：按图标轮次 GainPulseRounds 均分，1.0↔1.2 来回；每轮一个完整脉冲，
    /// k=0 / k=1 均为 1.0，确保结束归位。与数字共用同一 k 时间轴（总时长不变）。
    /// </summary>
    static float GainPulseScale(float k)
    {
        k = Mathf.Clamp01(k);
        return 1f + (GainPulsePeak - 1f) * Mathf.Abs(Mathf.Sin(k * Mathf.PI * GainPulseRounds));
    }

    void OnDisable()
    {
        // HUD 被整体隐藏时动画随之中断；真实水滴已入账，重新显示时直接落到真实值。
        _gainActive = false;
        ResetGainIconScale();
        // 三标签动画中断并复位到当前目标状态（展开/收起），避免停在中间帧。
        if (_topEntriesAnim != null)
        {
            StopCoroutine(_topEntriesAnim);
            _topEntriesAnim = null;
        }
        UpdateTopEntriesToggleLabel();
        SnapTopEntries(_topEntriesExpanded);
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
    /// <summary>把已存在的 Text 统一到小赖简体（单字重，不叠伪粗）。
    /// 用途：prefab 里烘焙了旧字体的文本，运行时改字体不改字号/颜色/对齐。
    /// 字重口径与 <see cref="NewText"/> 一致：原 Bold → UiFontBold 且 fontStyle 归 Normal（不叠 Unity 伪粗）；
    /// 其余保留原 fontStyle（通常 Normal），只换字体。</summary>
    public static void ApplyUiFont(Text t)
    {
        if (t == null) return;
        bool wantBold = t.fontStyle == FontStyle.Bold;
        Font f = wantBold ? UiFontBold : UiFont;
        if (f == null) f = wantBold ? UiFont : UiFontBold;
        if (f != null) t.font = f;
        if (wantBold) t.fontStyle = FontStyle.Normal;
    }

    static Text NewText(Transform parent, string goName, int size, FontStyle style, TextAnchor align)
    {
        var go = new GameObject(goName);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        var t = go.AddComponent<Text>();
        // 全局 UI 字体为小赖简体（单字重）：粗体与常规共用同一款，不让 Unity 做伪粗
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
    ///    正常流程不会走到这里：UiFont 会优先加载打进包的小赖简体（TTF，OFL 1.1）。
    /// </summary>
    static Font FallbackFont()
    {
        if (_fallback != null) return _fallback;
        _fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return _fallback;
    }
}
