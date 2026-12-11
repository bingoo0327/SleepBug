using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 五屏共用模态外框：Dim + 返回 + 标题花纹 + ContentRoot + 可选 Tab/底栏。
/// 优先加载 Prefab；菜单：SleepBug → 生成模态外框 Prefab。
/// </summary>
public static class UiModalShell
{
    public const string PrefabResource = "UI/Prefabs/UiModalShell";
    public const int SortingOrder = 50;

    static readonly Color Ink = new Color(0.91f, 0.957f, 1f, 1f);
    /// <summary>未选中页签字色（比选中明显更暗）。</summary>
    static readonly Color InkQuiet = new Color(0.62f, 0.72f, 0.82f, 0.42f);

    // 设计稿 390×844 · 对照设置/技能/排行稿
    public const float DesignW = 390f;
    public const float DesignH = 844f;
    const float BackCenterY = 72f;
    const float BackLeftX = 28f;
    const float TitleCenterY = 56f;
    const float OrnW = 90f, OrnH = 48f; // S_OrnTitle 228×122 → 设计稿约 90×48
    const float ContentTop = 102f;
    const float ContentBottom = 100f;
    const float TabCenterY = 102f;
    /// <summary>有 Tab 时 Content 顶边：Tab 字底 + 间距，避免与「形态/图鉴」字重叠。</summary>
    const float ContentTopWithTabs = 124f;
    const float FooterCenterY = 780f;
    const float ContentPadX = 24f;

    public struct Options
    {
        public string Title;
        /// <summary>UiSlices 资源名（如 S_IconPickSplit）；空则隐藏标题图标。</summary>
        public string TitleIcon;
        public bool ShowTabs;
        public string Tab0;
        public string Tab1;
        public int ActiveTab;
        public System.Action OnTab0;
        public System.Action OnTab1;
        public bool ShowFooter;
        /// <summary>为 true 时隐藏左上角返回；UiModalHost 现已统一传 true（弹窗一律点空白退出）。</summary>
        public bool HideBack;
        public System.Action OnBack;
        public System.Action OnDim;
    }

    /// <summary>
    /// Content 槽设计尺寸（宽×高，已 ×K），与运行时 contentRoot 一致。
    /// 潮井/设置 Content Prefab 根节点应锁此尺寸，单独打开 Prefab 才和运行时同框。
    /// </summary>
    public static Vector2 ContentSlotSizeDelta(bool showTabs = false, bool showFooter = true)
    {
        float top = showTabs ? ContentTopWithTabs : ContentTop;
        float bot = showFooter ? (DesignH - FooterCenterY + 48f) : ContentBottom;
        float w = DesignW - ContentPadX * 2f;
        float h = DesignH - top - bot;
        return UiSlices.Ds(w, h);
    }

    /// <summary>把 Content Prefab 根 Rect 锁成 Content 槽尺寸（居中，非整屏拉伸）。</summary>
    public static void ApplyContentSlotRoot(RectTransform rt, bool showTabs = false, bool showFooter = true)
    {
        if (rt == null) return;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = ContentSlotSizeDelta(showTabs, showFooter);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    /// <summary>运行时挂进 contentRoot：拉伸铺满槽（槽尺寸已与 Prefab 根一致 → 子物体位置不变）。</summary>
    public static void StretchToContentRoot(RectTransform rt)
    {
        if (rt == null) return;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    /// <summary>打开：Instantiate Shell，填标题/开关，主 HUD 淡出 + Shell 淡入。</summary>
    public static UiModalShellView Open(Options opt)
    {
        EnsureEventSystem();

        UiModalShellView view = null;
        var prefab = Resources.Load<GameObject>(PrefabResource);
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab);
            go.name = "UiModalShell";
            view = go.GetComponent<UiModalShellView>();
            UiSafeArea.Ensure(go);
        }

        if (view == null)
        {
            Debug.LogWarning("[UiModalShell] 无 Prefab，代码构建。请跑：SleepBug → 生成模态外框 Prefab");
            view = BuildCodeRoot().GetComponent<UiModalShellView>();
        }

        ApplyOptions(view, opt);

        // 首帧前先透明，避免闪一下再播过场
        if (view.canvasGroup == null)
            view.canvasGroup = view.GetComponent<CanvasGroup>()
                ?? view.gameObject.AddComponent<CanvasGroup>();
        view.canvasGroup.alpha = 0f;
        view.canvasGroup.blocksRaycasts = true;
        view.canvasGroup.interactable = false;

        var anim = view.GetComponent<UiModalShellAnim>()
            ?? view.gameObject.AddComponent<UiModalShellAnim>();
        anim.PlayOpen(view);
        return view;
    }

    /// <summary>关闭：Shell 淡出 + 主 HUD 淡入，结束后销毁。</summary>
    public static void Close(UiModalShellView view, System.Action onComplete = null, bool restoreHud = true)
    {
        if (view == null)
        {
            onComplete?.Invoke();
            return;
        }

        var anim = view.GetComponent<UiModalShellAnim>()
            ?? view.gameObject.AddComponent<UiModalShellAnim>();
        anim.PlayClose(view, () =>
        {
            if (view != null) Object.Destroy(view.gameObject);
            onComplete?.Invoke();
        }, restoreHud);
    }

    public static GameObject CreateHierarchyForPrefab()
    {
        return BuildCodeRoot();
    }

    static GameObject BuildCodeRoot()
    {
        var root = new GameObject("UiModalShell");
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = UiSlices.RefRes;
        scaler.matchWidthOrHeight = 1f;   // 高度优先：纵向按屏高缩放，iPad 竖屏不裁上下
        root.AddComponent<GraphicRaycaster>();
        root.AddComponent<UiSafeArea>();

        var rootRt = root.GetComponent<RectTransform>() ?? root.AddComponent<RectTransform>();
        // 根 Canvas 无父 RectTransform，统一走安全区组件提供的整屏写法，避免 stretch 解析成 0 尺寸。
        UiSafeArea.StretchFull(rootRt);

        var group = root.AddComponent<CanvasGroup>();
        group.alpha = 1f;
        group.blocksRaycasts = true;

        // Dim
        var dimGo = new GameObject("Dim");
        dimGo.transform.SetParent(root.transform, false);
        var dimRt = dimGo.AddComponent<RectTransform>();
        StretchFull(dimRt);
        var dimImg = dimGo.AddComponent<Image>();
        dimImg.sprite = UiSlices.White();
        dimImg.color = UiSlices.ModalDim;
        dimImg.raycastTarget = true;
        var dimBtn = dimGo.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;

        // Back：图标 + 「返回」文字
        var backHit = MakeClearHit(root.transform, "Back");
        PlaceTopLeft(backHit.rectTransform, BackLeftX + 40f, BackCenterY, 96f, 44f);
        var backIcon = UiSlices.Has(UiSlices.IconBack)
            ? UiSlices.NewImage(backHit.rectTransform, "Icon", UiSlices.IconBack, false)
            : null;
        if (backIcon != null)
        {
            backIcon.color = Ink;
            backIcon.preserveAspect = true;
            UiSlices.Anchor(backIcon.rectTransform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(UiSlices.D(4f), 0f), UiSlices.Ds(22f, 22f));
        }
        var backLabel = MakeText(backHit.rectTransform, "Label", 16f, FontStyle.Normal,
            TextAnchor.MiddleLeft, Ink);
        UiSlices.Anchor(backLabel.rectTransform,
            new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(UiSlices.D(28f), 0f), new Vector2(0f, UiSlices.D(28f)));
        backLabel.text = "返回";
        var backBtn = backHit.gameObject.AddComponent<Button>();
        backBtn.transition = Selectable.Transition.None;
        backBtn.targetGraphic = backHit;

        // Title
        var title = MakeText(root.transform, "Title", 28f, FontStyle.Bold,
            TextAnchor.MiddleCenter, Ink);
        PlaceCenterY(title.rectTransform, TitleCenterY, 200f, 40f);
        title.text = "设置";

        RectTransform ornL = null, ornR = null;
        if (UiSlices.Has(UiSlices.OrnTitle))
        {
            // 标题两侧装饰花边（S_OrnTitle）；勿用 S_OrnDepth（那是深度/按钮下划线）
            var l = UiSlices.NewImage(root.transform, "OrnL", UiSlices.OrnTitle, false);
            l.color = new Color(1f, 1f, 1f, 0.65f);
            l.preserveAspect = true;
            ornL = l.rectTransform;
            PlaceAt(ornL, 195f - 108f, TitleCenterY, OrnW, OrnH);
            var r = UiSlices.NewImage(root.transform, "OrnR", UiSlices.OrnTitle, false);
            r.color = new Color(1f, 1f, 1f, 0.65f);
            r.preserveAspect = true;
            ornR = r.rectTransform;
            PlaceAt(ornR, 195f + 108f, TitleCenterY, OrnW, OrnH);
            // 右花边镜像：密卷在外侧，茎朝向标题
            ornR.localScale = new Vector3(-1f, 1f, 1f);
        }

        // Tab bar（默认隐藏）
        var tabBar = new GameObject("TabBar");
        tabBar.transform.SetParent(root.transform, false);
        var tabRt = tabBar.AddComponent<RectTransform>();
        PlaceCenterY(tabRt, TabCenterY, 280f, 36f);
        var tab0 = MakeText(tabBar.transform, "Tab0", 16f, FontStyle.Bold, TextAnchor.MiddleCenter, Ink);
        UiSlices.Anchor(tab0.rectTransform, new Vector2(0.25f, 0.5f), new Vector2(0.25f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(120f, 32f));
        tab0.text = "海洋生物";
        var tab1 = MakeText(tabBar.transform, "Tab1", 16f, FontStyle.Bold, TextAnchor.MiddleCenter, InkQuiet);
        UiSlices.Anchor(tab1.rectTransform, new Vector2(0.75f, 0.5f), new Vector2(0.75f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(120f, 32f));
        tab1.text = "事件图鉴";
        var tab0Btn = tab0.gameObject.AddComponent<Button>();
        tab0Btn.transition = Selectable.Transition.None;
        var tab1Btn = tab1.gameObject.AddComponent<Button>();
        tab1Btn.transition = Selectable.Transition.None;
        // Tab 下划线已去掉（开放式只靠字色区分选中）
        RectTransform uRt = null;
        tabBar.SetActive(false);

        // Content
        var contentGo = new GameObject("ContentRoot");
        contentGo.transform.SetParent(root.transform, false);
        var content = contentGo.AddComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 0f);
        content.anchorMax = new Vector2(1f, 1f);
        content.offsetMin = new Vector2(UiSlices.D(ContentPadX), UiSlices.D(DesignH - FooterCenterY + 40f));
        content.offsetMax = new Vector2(-UiSlices.D(ContentPadX), -UiSlices.D(ContentTop));

        // Footer drop（默认隐藏）· 静态 S_DropDot + 收集闪白
        var footer = new GameObject("Footer");
        footer.transform.SetParent(root.transform, false);
        var fRt = footer.AddComponent<RectTransform>();
        // 底栏改底边锚定（原底距 28 设计稿 px < 40），安全区上移根底后跟随根底。
        UiSlices.Anchor(fRt,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, UiSlices.D(DesignH - FooterCenterY - 36f)),
            UiSlices.Ds(120f, 72f));
        RectTransform dropIconRt = null;
        DropIconAnim dropAnim = null;
        {
            var dropGo = new GameObject("Drop");
            dropGo.transform.SetParent(footer.transform, false);
            dropIconRt = dropGo.AddComponent<RectTransform>();
            UiSlices.Anchor(dropIconRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -UiSlices.D(18f)), UiSlices.Ds(36f, 36f));
            var di = dropGo.AddComponent<Image>();
            di.color = Color.white;
            di.preserveAspect = true;
            di.raycastTarget = false;
            dropAnim = dropGo.AddComponent<DropIconAnim>();
            dropAnim.Init();
        }
        var dropTxt = MakeText(footer.transform, "DropCount", 14f, FontStyle.Bold,
            TextAnchor.MiddleCenter, Ink);
        UiSlices.Anchor(dropTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f), new Vector2(0f, 0f), UiSlices.Ds(100f, 24f));
        dropTxt.text = "0";
        footer.SetActive(false);

        var view = root.AddComponent<UiModalShellView>();
        view.canvas = canvas;
        view.canvasGroup = group;
        view.dimButton = dimBtn;
        view.backButton = backBtn;
        view.backLabel = backLabel;
        view.titleText = title;
        view.titleOrnLeft = ornL;
        view.titleOrnRight = ornR;
        view.tabBar = tabBar;
        view.tab0Button = tab0Btn;
        view.tab1Button = tab1Btn;
        view.tab0Label = tab0;
        view.tab1Label = tab1;
        view.tabUnderline = uRt;
        view.contentRoot = content;
        view.footer = footer;
        view.footerDropIcon = dropIconRt;
        view.footerDropAnim = dropAnim;
        view.footerDropText = dropTxt;
        return root;
    }

    /// <summary>按 Options 填标题 / 标题图标 / Tab / Footer，并校正 contentRoot 留白（编辑 Prefab 与运行时共用）。</summary>
    public static void ApplyOptions(UiModalShellView view, Options opt)
    {
        if (view == null) return;
        EnsureTitleChrome(view, opt.Title, opt.TitleIcon);

        if (view.tabBar != null)
        {
            view.tabBar.SetActive(opt.ShowTabs);
            // Tab 位置/大小以 Prefab 为准，禁止 PlaceCenterY 写死覆盖
            if (opt.ShowTabs)
            {
                if (view.tab0Label != null && !string.IsNullOrEmpty(opt.Tab0))
                    view.tab0Label.text = opt.Tab0;
                if (view.tab1Label != null && !string.IsNullOrEmpty(opt.Tab1))
                    view.tab1Label.text = opt.Tab1;
                EnsureTabUnderlines(view);
                WireTab(view.tab0Button, view.tab0Label, opt.OnTab0, opt.ActiveTab == 0);
                WireTab(view.tab1Button, view.tab1Label, opt.OnTab1, opt.ActiveTab == 1);
                SetTabUnderline(view, opt.ActiveTab);
            }
        }

        if (view.footer != null)
            view.footer.SetActive(opt.ShowFooter);

        // Prefab 与代码构建根统一：底栏改底边锚定（原底距 28 设计稿 px < 40）。
        PinFooterBottom(view);

        // 遮罩铺到物理屏幕，避免安全区根缩进后上下留未遮罩条。
        UiSafeArea.StretchToScreen(view.dimButton != null ? view.dimButton.transform as RectTransform : null);

        EnsureFooterDropAnim(view);

        // Content 顶/底留白：数值来自 Shell Prefab 上的 UiModalShellView 字段（可调），
        // 仅按 ShowTabs / ShowFooter 选用，不再用代码常量强行 Place Tab。
        if (view.contentRoot != null)
        {
            float topDesign = opt.ShowTabs
                ? (view.contentTopWithTabsDesign > 1f ? view.contentTopWithTabsDesign : ContentTopWithTabs)
                : (view.contentTopDesign > 1f ? view.contentTopDesign : ContentTop);
            float padX = view.contentPadXDesign > 0.1f ? view.contentPadXDesign : ContentPadX;
            float botDesign;
            if (opt.ShowFooter)
            {
                float footerY = view.footerCenterYDesign > 1f ? view.footerCenterYDesign : FooterCenterY;
                botDesign = DesignH - footerY + 48f;
            }
            else
            {
                botDesign = view.contentBottomDesign > 1f ? view.contentBottomDesign : ContentBottom;
            }
            view.contentRoot.offsetMin = new Vector2(UiSlices.D(padX), UiSlices.D(botDesign));
            view.contentRoot.offsetMax = new Vector2(-UiSlices.D(padX), -UiSlices.D(topDesign));
        }

        if (view.backButton != null)
        {
            UiButtonPressSound.Attach(view.backButton, PressSoundKind.Ui);
            view.backButton.gameObject.SetActive(!opt.HideBack);
            view.backButton.onClick.RemoveAllListeners();
            if (!opt.HideBack)
            {
                var cb = opt.OnBack;
                view.backButton.onClick.AddListener(() =>
                {
                    cb?.Invoke();
                });
            }
        }

        if (view.dimButton != null)
        {
            UiButtonPressSound.Attach(view.dimButton, PressSoundKind.Ui);
            var dimImg = view.dimButton.targetGraphic as Image
                         ?? view.dimButton.GetComponent<Image>();
            if (dimImg != null) dimImg.color = UiSlices.ModalDim;
            view.dimButton.onClick.RemoveAllListeners();
            // 未指定 OnDim 时：遮罩只拦截点击，不关闭（勿回退到 OnBack）
            if (opt.OnDim != null)
            {
                var dim = opt.OnDim;
                view.dimButton.onClick.AddListener(() => dim.Invoke());
            }
        }
    }

    /// <summary>
    /// 标题文字 + 可选页签图标。有 <see cref="ModalTitleBarView"/> Prefab 时优先用整条标题条；
    /// 否则在 titleText 旁补一个 TitleIcon。
    /// </summary>
    static void EnsureTitleChrome(UiModalShellView view, string title, string titleIconSlice)
    {
        Sprite iconSp = null;
        if (!string.IsNullOrEmpty(titleIconSlice) && UiSlices.Has(titleIconSlice))
            iconSp = UiSlices.Get(titleIconSlice);

        // 优先：独立 ModalTitleBar Prefab（可在 Project 里调图标/字号）
        if (view.titleBar == null)
        {
            var existing = view.transform.Find("ModalTitleBar");
            if (existing != null)
                view.titleBar = existing.GetComponent<ModalTitleBarView>();
        }
        if (view.titleBar == null && iconSp != null)
        {
            var prefab = Resources.Load<GameObject>("UI/Prefabs/ModalTitleBar");
            if (prefab != null)
            {
                var go = Object.Instantiate(prefab, view.transform, false);
                go.name = "ModalTitleBar";
                view.titleBar = go.GetComponent<ModalTitleBarView>();
                // 对齐原 Title 的锚点高度
                var barRt = go.transform as RectTransform;
                if (barRt != null && view.titleText != null)
                {
                    var src = view.titleText.rectTransform;
                    barRt.anchorMin = src.anchorMin;
                    barRt.anchorMax = src.anchorMax;
                    barRt.pivot = new Vector2(0.5f, 0.5f);
                    barRt.anchoredPosition = src.anchoredPosition;
                    if (barRt.sizeDelta.sqrMagnitude < 1f)
                        barRt.sizeDelta = new Vector2(UiSlices.D(220f), src.sizeDelta.y);
                }
            }
        }

        if (view.titleBar != null)
        {
            if (iconSp != null)
            {
                view.titleBar.gameObject.SetActive(true);
                view.titleBar.Apply(title, iconSp);
                if (view.titleText != null)
                    view.titleText.gameObject.SetActive(false);
                return;
            }
            // 无图标页：关标题条，恢复默认 Title 字
            view.titleBar.gameObject.SetActive(false);
            if (view.titleIcon != null)
                view.titleIcon.gameObject.SetActive(false);
        }

        // 回退：散落 titleText + titleIcon
        if (view.titleText != null)
        {
            view.titleText.gameObject.SetActive(true);
            view.titleText.text = string.IsNullOrEmpty(title) ? "" : title;
        }

        if (iconSp == null)
        {
            if (view.titleIcon != null)
                view.titleIcon.gameObject.SetActive(false);
            return;
        }

        if (view.titleIcon == null && view.titleText != null)
        {
            var parent = view.titleText.transform.parent;
            var go = new GameObject("TitleIcon");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            view.titleIcon = img;

            var titleRt = view.titleText.rectTransform;
            rt.anchorMin = titleRt.anchorMin;
            rt.anchorMax = titleRt.anchorMax;
            rt.pivot = new Vector2(1f, 0.5f);
            float halfW = titleRt.sizeDelta.x * 0.5f;
            rt.anchoredPosition = titleRt.anchoredPosition + new Vector2(-halfW - UiSlices.D(6f), 0f);
            rt.sizeDelta = UiSlices.Ds(28f, 28f);
        }

        if (view.titleIcon != null)
        {
            view.titleIcon.gameObject.SetActive(true);
            view.titleIcon.sprite = iconSp;
            view.titleIcon.preserveAspect = true;
            view.titleIcon.color = Color.white;
        }
    }

    static void WireTab(Button btn, Text label, System.Action onClick, bool active)
    {
        if (label != null)
        {
            // Button 点检测依赖 Graphic.raycastTarget；Prefab 若关掉会导致 Tab 点不动
            label.raycastTarget = true;
            label.color = active ? Ink : InkQuiet;
        }
        if (btn != null)
        {
            UiButtonPressSound.Attach(btn, PressSoundKind.Ui);
            btn.onClick.RemoveAllListeners();
            if (onClick != null)
            {
                btn.onClick.AddListener(() =>
                {
                    onClick.Invoke();
                });
            }
        }
    }

    /// <summary>
    /// 为每个页签字挂花纹下划线（S_OrnDepth）；并关掉 TabBar 下旧的平铺 Image/Image(1)。
    /// </summary>
    static void EnsureTabUnderlines(UiModalShellView view)
    {
        if (view == null || view.tabBar == null) return;

        // Prefab 里 TabBar 下常有两张平铺 Image（左右各一条），改为按选中态控制
        HideLooseTabBarImages(view.tabBar.transform);

        if (view.tab0Label != null)
            view.tab0Underline = EnsureLabelUnderline(view.tab0Label.transform, view.tab0Underline);
        if (view.tab1Label != null)
            view.tab1Underline = EnsureLabelUnderline(view.tab1Label.transform, view.tab1Underline);

        // 旧的单条共享下划线不再使用
        if (view.tabUnderline != null)
        {
            view.tabUnderline.gameObject.SetActive(false);
            view.tabUnderline = null;
        }
    }

    static void HideLooseTabBarImages(Transform tabBar)
    {
        for (int i = 0; i < tabBar.childCount; i++)
        {
            var c = tabBar.GetChild(i);
            if (c == null) continue;
            // 只藏 Tab 字以外的装饰 Image（名称 Image / Image (1) / Underline）
            string n = c.name;
            if (n == "Tab0" || n == "Tab1") continue;
            if (n.StartsWith("Image") || n == "Underline")
                c.gameObject.SetActive(false);
        }
    }

    static RectTransform EnsureLabelUnderline(Transform label, RectTransform existing)
    {
        if (existing != null) return existing;
        var found = label.Find("Underline");
        if (found != null) return found as RectTransform;

        var img = UiOpenStyle.AddOrnDepthUnderline(label, 88f, 14f, 2f);
        return img != null ? img.rectTransform : null;
    }

    /// <summary>仅选中页签显示下划线。</summary>
    public static void SetTabUnderline(UiModalShellView view, int tab)
    {
        if (view == null) return;
        if (view.tab0Underline != null)
            view.tab0Underline.gameObject.SetActive(tab == 0);
        if (view.tab1Underline != null)
            view.tab1Underline.gameObject.SetActive(tab == 1);
    }

    /// <summary>旧 Prefab 补挂水滴图标组件（静态 S_DropDot + 收集闪白）。</summary>
    public static void EnsureFooterDropAnim(UiModalShellView view)
    {
        if (view == null) return;
        var iconRt = view.footerDropIcon;
        if (iconRt == null && view.footer != null)
        {
            var t = view.footer.transform.Find("Drop");
            if (t != null) iconRt = t as RectTransform;
            view.footerDropIcon = iconRt;
        }
        if (iconRt == null) return;

        var img = iconRt.GetComponent<Image>();
        if (img == null) img = iconRt.gameObject.AddComponent<Image>();
        img.raycastTarget = false;
        img.preserveAspect = true;
        if (img.color.a < 0.01f) img.color = Color.white;

        var anim = view.footerDropAnim != null
            ? view.footerDropAnim
            : iconRt.GetComponent<DropIconAnim>();
        if (anim == null) anim = iconRt.gameObject.AddComponent<DropIconAnim>();
        view.footerDropAnim = anim;
        anim.Init();
    }

    static void EnsureEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    static Image MakeClearHit(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        var img = go.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = true;
        return img;
    }

    static Text MakeText(Transform parent, string goName, float designSize,
        FontStyle style, TextAnchor align, Color color)
    {
        var go = new GameObject(goName);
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
            t.font = DepthHUD.UiFont ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontStyle = style;
        }
        t.fontSize = Mathf.RoundToInt(UiSlices.D(designSize));
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
    }

    static void PlaceCenterY(RectTransform rt, float designCenterY, float designW, float designH)
    {
        UiSlices.Anchor(rt,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -UiSlices.D(designCenterY)),
            UiSlices.Ds(designW, designH));
    }

    /// <summary>
    /// 底栏改底边锚定：按 footerCenterYDesign 反推同一位置，无安全区时观感不变；
    /// 安全区把根底上移后，底栏随根底留在安全区内。
    /// </summary>
    static void PinFooterBottom(UiModalShellView view)
    {
        if (view == null || view.footer == null) return;
        var rt = view.footer.transform as RectTransform;
        if (rt == null) return;
        float footerY = view.footerCenterYDesign > 1f ? view.footerCenterYDesign : FooterCenterY;
        float heightDesign = UiSlices.K > 0f ? rt.sizeDelta.y / UiSlices.K : 72f;
        float bottomDesign = DesignH - footerY - heightDesign * 0.5f;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, UiSlices.D(bottomDesign));
    }

    static void PlaceTopLeft(RectTransform rt, float designCenterX, float designCenterY,
        float designW, float designH)
    {
        UiSlices.Anchor(rt,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(UiSlices.D(designCenterX), -UiSlices.D(designCenterY)),
            UiSlices.Ds(designW, designH));
    }

    static void PlaceAt(RectTransform rt, float designCenterX, float designCenterY,
        float designW, float designH)
    {
        UiSlices.Anchor(rt,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(UiSlices.D(designCenterX - 195f), -UiSlices.D(designCenterY)),
            UiSlices.Ds(designW, designH));
    }
}
