using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 图鉴：同一 <see cref="UiModalShell"/>，Tab「生物图鉴 / 事件图鉴」，中间 MorphShopContent。
/// 事件图鉴通栏：垃圾/瓶子在上，再环境遇见（小虾），奇观按深度带从海底→海面；事件行无图标，长描述可折合。
/// 列表行来自 <c>UI/Prefabs/MorphShopListRow</c>；运行时只填数据。
/// </summary>
public class MorphShopPanel : MonoBehaviour
{
    public const string ListRowResPath = "UI/Prefabs/MorphShopListRow";

    // 列表节拍：首屏约 5 行；行内紧凑尺寸（设计像素）
    const float RowSpacingDesign = 6f;
    const float RowsPerScreen = 5f;
    const float FallbackRowHeightDesign = 88f;
    const float RowWidthDesign = 310f;
    const float IconSizeDesign = 56f;
    const float IconCenterXDesign = 36f; // 左留 8，56 宽，右缘 64
    const float TextLeftDesign = 72f;    // 图标右缘 64 + 间距 8
    const float NameHeightDesign = 22f;
    const float NameFontDesign = 16f;
    const float DescHeightDesign = 28f;
    const float DescFontDesign = 12f;
    const float StatusWidthDesign = 90f;
    const float StatusHeightDesign = 24f;
    const float StatusRightInsetDesign = 12f;
    const float ActionWidthDesign = 66f;
    const float ActionHeightDesign = 32f;

    static MorphShopPanel _instance;
    float _rowViewportHeightCache;

    MorphShopContentView _content;
    TrashSpawner _trash;
    int _tab; // 0 生物图鉴 / 1 事件图鉴
    UiModalHost.Page _page;
    MorphShopListRowView _rowPrefab;

    // 广告随机试用：确认遮罩 + 倒计时节流
    // 确认窗是静态的：HUD 可在图鉴面板未打开（_instance == null）时直接发起试用。
    static GameObject _trialAdConfirm;
    static string _trialPickId;
    float _nextTrialUiAt;

    public static bool IsOpen => UiModalHost.CurrentId == "morph";

    /// <summary>列表 viewport 顶部（设计稿 y）：试用横幅 52 + Hint 20 + 间距 6，整体随壳头上移。</summary>
    static float TrialListTop => -UiSlices.D(78f);

    public static void Open()
    {
        if (_instance == null)
        {
            var host = new GameObject("MorphShopPanelHost");
            _instance = host.AddComponent<MorphShopPanel>();
        }
        _instance.Show();
    }

    public static void Close()
    {
        if (IsOpen) UiModalHost.CloseAll(restoreHud: true);
    }

    void Show()
    {
        _tab = 0;
        _page = new UiModalHost.Page
        {
            Id = "morph",
            Title = "图鉴",
            ShowTabs = true,
            Tab0 = "生物图鉴",
            Tab1 = "事件图鉴",
            ActiveTab = 0,
            ShowFooter = true,
            OnTab0 = () => SetTab(0),
            OnTab1 = () => SetTab(1),
            Build = parent =>
            {
                _content = BuildOrLoadContent(parent);
                return _content != null ? _content.gameObject : null;
            },
            OnShown = () =>
            {
                _trash = Object.FindObjectOfType<TrashSpawner>();
                CacheRowPrefab();
                EnsureTrialBanner(_content);
                HideLegacyEventSubBar();
                RebuildList();
                RefreshFooterDrops();
                ClearHint();
                RefreshTrialBanner();
            },
            OnHidden = () =>
            {
                DestroyTrialAdConfirm();
                _content = null;
            },
        };
        UiModalHost.Show(_page);
    }

    void SetTab(int tab)
    {
        if (_tab == tab && _content != null && _content.listRoot != null
            && _content.listRoot.childCount > 0)
            return;
        _tab = tab;
        if (_page != null)
        {
            _page.ActiveTab = tab;
            UiModalHost.RefreshChrome(_page);
        }
        RebuildList();
        ClearHint();
    }

    void Update()
    {
        if (!IsOpen || _content == null) return;
        if (Time.unscaledTime < _nextTrialUiAt) return;
        _nextTrialUiAt = Time.unscaledTime + 1f;
        RefreshTrialBanner();
    }

    /// <summary>旧版若残留「垃圾/瓶子/奇观」子栏，直接拆掉，避免挡列表/叠字。</summary>
    void HideLegacyEventSubBar()
    {
        if (_content == null) return;
        // 可能挂在 Content 根，或被误挂到 Viewport 上
        DestroyNamedDeep(_content.transform, "EventSubBar");
        DestroyNamedDeep(_content.transform, "SubTrash");
        DestroyNamedDeep(_content.transform, "SubBottle");
        DestroyNamedDeep(_content.transform, "SubWonder");

        if (_content.listViewport != null)
        {
            var off = _content.listViewport.offsetMax;
            // 与 BuildContentCodeStatic + 试用横幅一致：列表顶到横幅下方
            _content.listViewport.offsetMax = new Vector2(off.x, TrialListTop);
        }
    }

    static void DestroyNamedDeep(Transform root, string name)
    {
        if (root == null || string.IsNullOrEmpty(name)) return;
        var all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].name == name)
                Object.Destroy(all[i].gameObject);
        }
    }

    void ClearHint()
    {
        if (_content != null && _content.hintText != null)
            _content.hintText.text = "";
    }

    void SetHint(string msg)
    {
        if (_content != null && _content.hintText != null)
            _content.hintText.text = msg ?? "";
    }

    MorphShopContentView BuildOrLoadContent(RectTransform parent)
    {
        const string res = "UI/Prefabs/MorphShopContent";
        var prefab = Resources.Load<GameObject>(res);
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab, parent, false);
            go.name = "MorphShopContent";
            UiModalShell.StretchToContentRoot(go.transform as RectTransform);
            var view = go.GetComponent<MorphShopContentView>();
            if (view != null) return view;
        }
        return BuildContentCode(parent);
    }

    /// <summary>供编辑器烘焙 MorphShopContent Prefab。</summary>
    public static GameObject CreateContentHierarchyForPrefab()
    {
        var host = new GameObject("_MorphShopContentBake");
        var rt = host.AddComponent<RectTransform>();
        UiModalShell.ApplyContentSlotRoot(rt, showTabs: true, showFooter: true);
        var view = BuildContentCodeStatic(rt);
        var go = view.gameObject;
        go.transform.SetParent(null, false);
        go.name = "MorphShopContent";
        UiModalShell.ApplyContentSlotRoot(go.transform as RectTransform, showTabs: true, showFooter: true);
        Object.DestroyImmediate(host);
        return go;
    }

    /// <summary>供编辑器烘焙 MorphShopListRow Prefab。</summary>
    public static GameObject CreateListRowHierarchyForPrefab()
    {
        var go = BuildListRowHierarchy(null);
        go.name = "MorphShopListRow";
        return go;
    }

    MorphShopContentView BuildContentCode(RectTransform parent)
    {
        return BuildContentCodeStatic(parent);
    }

    static MorphShopContentView BuildContentCodeStatic(RectTransform parent)
    {
        var root = new GameObject("MorphShopContent");
        root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        UiModalShell.StretchToContentRoot(rt);

        float y = -UiSlices.D(54f);
        var hint = MakeLabel(rt, "Hint", "", 13, FontStyle.Normal, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, y), UiSlices.Ds(320f, 20f));
        hint.color = new Color(0.54f, 0.66f, 0.72f, 0.95f);
        y = TrialListTop;

        var viewportGo = new GameObject("ListViewport");
        viewportGo.transform.SetParent(rt, false);
        var viewport = viewportGo.AddComponent<RectTransform>();
        viewport.anchorMin = new Vector2(0f, 0f);
        viewport.anchorMax = new Vector2(1f, 1f);
        viewport.offsetMin = new Vector2(UiSlices.D(4f), UiSlices.D(8f));
        viewport.offsetMax = new Vector2(-UiSlices.D(4f), y);
        viewport.pivot = new Vector2(0.5f, 1f);
        var vpHit = viewportGo.AddComponent<Image>();
        vpHit.color = new Color(0f, 0f, 0f, 0f);
        vpHit.raycastTarget = true;
        viewportGo.AddComponent<RectMask2D>();

        var listGo = new GameObject("List");
        listGo.transform.SetParent(viewport, false);
        var listRt = listGo.AddComponent<RectTransform>();
        listRt.anchorMin = new Vector2(0.5f, 1f);
        listRt.anchorMax = new Vector2(0.5f, 1f);
        listRt.pivot = new Vector2(0.5f, 1f);
        listRt.anchoredPosition = Vector2.zero;
        listRt.sizeDelta = UiSlices.Ds(310f, 900f);
        EnsureListLayout(listRt);

        var scroll = viewportGo.AddComponent<ScrollRect>();
        scroll.content = listRt;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 42f;

        var view = root.AddComponent<MorphShopContentView>();
        view.hintText = hint;
        view.listViewport = viewport;
        view.listRoot = listRt;
        view.scroll = scroll;
        return view;
    }

    static void EnsureListLayout(RectTransform list)
    {
        var vlg = list.GetComponent<VerticalLayoutGroup>();
        if (vlg == null)
            vlg = list.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperCenter;
        // preferredHeight 驱动行高，避免描述溢出叠到下一行
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        // 行高按视口高 / 5 - 间距 动态计算（首屏约 5 行），行间距压缩为 6 设计像素
        vlg.spacing = UiSlices.D(RowSpacingDesign);
        vlg.padding = new RectOffset(0, 0, 0, (int)UiSlices.D(8f));

        var csf = list.GetComponent<ContentSizeFitter>();
        if (csf == null)
            csf = list.gameObject.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    static GameObject BuildListRowHierarchy(Transform parent)
    {
        float rowH = UiSlices.D(FallbackRowHeightDesign);
        float rowW = UiSlices.D(RowWidthDesign);

        var row = new GameObject("MorphShopListRow");
        if (parent != null) row.transform.SetParent(parent, false);
        var rowRt = row.AddComponent<RectTransform>();
        UiSlices.Anchor(rowRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(rowW, rowH));

        var le = row.AddComponent<LayoutElement>();
        le.preferredWidth = rowW;
        le.preferredHeight = rowH;
        le.minHeight = rowH;

        // Icon bg
        var iconGo = new GameObject("Icon");
        iconGo.transform.SetParent(rowRt, false);
        var iconRt = iconGo.AddComponent<RectTransform>();
        UiSlices.Anchor(iconRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(UiSlices.D(IconCenterXDesign), 0f), UiSlices.Ds(IconSizeDesign, IconSizeDesign));
        var iconBg = iconGo.AddComponent<Image>();
        iconBg.sprite = UiSlices.White();
        iconBg.color = new Color(1f, 1f, 1f, 0.08f);
        iconBg.raycastTarget = false;

        var faceGo = new GameObject("Face");
        faceGo.transform.SetParent(iconGo.transform, false);
        var faceRt = faceGo.AddComponent<RectTransform>();
        Stretch(faceRt);
        faceRt.offsetMin = Vector2.zero;
        faceRt.offsetMax = Vector2.zero;
        var iconFace = faceGo.AddComponent<Image>();
        iconFace.sprite = UiSlices.White();
        iconFace.preserveAspect = true;
        iconFace.raycastTarget = false;

        float textL = UiSlices.D(TextLeftDesign);
        // 兜底行高 88 下，名称 + 描述（22 + 28 = 50）整体垂直居中：上留 19
        float top = (FallbackRowHeightDesign - NameHeightDesign - DescHeightDesign) * 0.5f;
        var nameT = MakeLabel(rowRt, "Name", "名称", (int)NameFontDesign, FontStyle.Bold, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(textL, -UiSlices.D(top)), UiSlices.Ds(152f, NameHeightDesign));
        nameT.color = new Color(0.91f, 0.957f, 1f, 0.92f);

        var descT = MakeLabel(rowRt, "Desc", "描述文案", (int)DescFontDesign, FontStyle.Normal, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(textL, -UiSlices.D(top + NameHeightDesign)), UiSlices.Ds(152f, DescHeightDesign));
        descT.color = new Color(0.72f, 0.83f, 0.89f, 0.88f);

        // Status (事件图鉴)
        var statusGo = new GameObject("Status");
        statusGo.transform.SetParent(rowRt, false);
        var statusRt = statusGo.AddComponent<RectTransform>();
        UiSlices.Anchor(statusRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-UiSlices.D(StatusRightInsetDesign), 0f), UiSlices.Ds(StatusWidthDesign, StatusHeightDesign));
        var statusT = MakeLabel(statusRt, "T", "未发现", 12, FontStyle.Normal, TextAnchor.MiddleRight,
            new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(StatusWidthDesign, StatusHeightDesign));
        statusT.color = new Color(0.4f, 0.45f, 0.5f, 0.7f);

        // Action (生物图鉴)：占名称/描述列右缘（92+152=244）到行右缘（310）的整段 66 宽，
        // 不侵入左侧名称/描述区；价格拆两行（数字 / 水滴），13 号字下 6 位数字单行放得下。
        var actionGo = new GameObject("Action");
        actionGo.transform.SetParent(rowRt, false);
        var actionRt = actionGo.AddComponent<RectTransform>();
        UiSlices.Anchor(actionRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            Vector2.zero, UiSlices.Ds(ActionWidthDesign, ActionHeightDesign));
        var actionHit = actionGo.AddComponent<Image>();
        actionHit.sprite = UiSlices.White();
        actionHit.color = new Color(1f, 1f, 1f, 0f);
        actionHit.raycastTarget = true;
        var actionBtn = actionGo.AddComponent<Button>();
        actionBtn.transition = Selectable.Transition.None;
        actionBtn.targetGraphic = actionHit;
        var actionLabel = MakeLabel(actionRt, "T", "装备", 13, FontStyle.Bold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(ActionWidthDesign, ActionHeightDesign));
        actionLabel.color = new Color(0.8f, 0.95f, 1f, 0.92f);
        // 关闭自动换行，仅按文案里的 \n 分成两行：数字行不折行，整体 MiddleCenter 居中
        actionLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        actionLabel.verticalOverflow = VerticalWrapMode.Overflow;

        var div = new GameObject("Divider");
        div.transform.SetParent(rowRt, false);
        var divRt = div.AddComponent<RectTransform>();
        UiSlices.Anchor(divRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 0f), new Vector2(UiSlices.D(290f), Mathf.Max(1f, UiSlices.D(1f))));
        var divImg = div.AddComponent<Image>();
        divImg.sprite = UiSlices.White();
        divImg.color = new Color(1f, 1f, 1f, 0.12f);
        divImg.raycastTarget = false;

        var view = row.AddComponent<MorphShopListRowView>();
        view.root = rowRt;
        view.iconBg = iconBg;
        view.iconFace = iconFace;
        view.nameText = nameT;
        view.descText = descT;
        view.statusText = statusT;
        view.statusRoot = statusGo;
        view.actionRoot = actionGo;
        view.actionButton = actionBtn;
        view.actionHit = actionHit;
        view.actionLabel = actionLabel;

        // 默认显示生物行（Action 开 / Status 关）
        statusGo.SetActive(false);
        actionGo.SetActive(true);

        return row;
    }

    void CacheRowPrefab()
    {
        if (_content != null && _content.rowPrefab != null)
        {
            _rowPrefab = _content.rowPrefab;
            return;
        }
        var go = Resources.Load<GameObject>(ListRowResPath);
        if (go != null)
            _rowPrefab = go.GetComponent<MorphShopListRowView>();
    }

    MorphShopListRowView SpawnRow(RectTransform list, string name)
    {
        MorphShopListRowView row;
        if (_rowPrefab != null)
        {
            row = Object.Instantiate(_rowPrefab, list, false);
            row.gameObject.name = name;
        }
        else
        {
            var go = BuildListRowHierarchy(list);
            go.name = name;
            row = go.GetComponent<MorphShopListRowView>();
        }
        ApplyRowLayout(row);
        return row;
    }

    /// <summary>
    /// 参照榜单 ResolveStubRowHeight：取视口高 / 5 - 行间距 作为单行高；取不到视口高回退设计值 88。
    /// </summary>
    float ResolveRowHeight()
    {
        float viewportH = _content != null && _content.listViewport != null
            ? _content.listViewport.rect.height : 0f;
        if (viewportH > 1f) _rowViewportHeightCache = viewportH;
        else viewportH = _rowViewportHeightCache;
        if (viewportH <= 1f)
            return UiSlices.D(FallbackRowHeightDesign);
        float h = viewportH / RowsPerScreen - UiSlices.D(RowSpacingDesign);
        return Mathf.Max(UiSlices.D(60f), h);
    }

    /// <summary>
    /// 逐行套用动态行高，并强制重设 prefab 实例的行根 LayoutElement 与行内子元素紧凑布局，
    /// 避免 prefab 内烘焙的旧大尺寸把行顶回去。
    /// </summary>
    void ApplyRowLayout(MorphShopListRowView row)
    {
        if (row == null) return;
        float rowH = ResolveRowHeight();
        float rowW = UiSlices.D(RowWidthDesign);
        row.dynamicRowHeight = rowH;

        var root = row.root != null ? row.root : row.transform as RectTransform;
        if (root != null)
        {
            row.root = root;
            var le = root.GetComponent<LayoutElement>();
            if (le == null) le = root.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = rowW;
            le.minWidth = rowW;
            le.preferredHeight = rowH;
            le.minHeight = rowH;
            le.flexibleWidth = 0f;
            le.flexibleHeight = 0f;
            root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rowW);
            root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rowH);

            var iconTf = root.Find("Icon") as RectTransform;
            if (iconTf != null)
            {
                iconTf.anchorMin = new Vector2(0f, 0.5f);
                iconTf.anchorMax = new Vector2(0f, 0.5f);
                iconTf.pivot = new Vector2(0.5f, 0.5f);
                iconTf.anchoredPosition = new Vector2(UiSlices.D(IconCenterXDesign), 0f);
                iconTf.sizeDelta = UiSlices.Ds(IconSizeDesign, IconSizeDesign);
                var faceTf = iconTf.Find("Face") as RectTransform;
                if (faceTf != null)
                {
                    faceTf.anchorMin = Vector2.zero;
                    faceTf.anchorMax = Vector2.one;
                    faceTf.offsetMin = Vector2.zero;
                    faceTf.offsetMax = Vector2.zero;
                }
            }

            var div = root.Find("Divider") as RectTransform;
            if (div != null)
                div.sizeDelta = new Vector2(UiSlices.D(290f), Mathf.Max(1f, UiSlices.D(1f)));
        }

        if (row.nameText != null)
            row.nameText.fontSize = Mathf.RoundToInt(UiSlices.D(NameFontDesign));
        if (row.descText != null)
            row.descText.fontSize = Mathf.RoundToInt(UiSlices.D(DescFontDesign));

        if (row.statusRoot != null)
        {
            var srt = row.statusRoot.transform as RectTransform;
            if (srt != null)
            {
                srt.anchorMin = new Vector2(1f, 0.5f);
                srt.anchorMax = new Vector2(1f, 0.5f);
                srt.pivot = new Vector2(1f, 0.5f);
                srt.anchoredPosition = new Vector2(-UiSlices.D(StatusRightInsetDesign), 0f);
                srt.sizeDelta = UiSlices.Ds(StatusWidthDesign, StatusHeightDesign);
            }
        }
        if (row.statusText != null)
            row.statusText.rectTransform.sizeDelta = UiSlices.Ds(StatusWidthDesign, StatusHeightDesign);

        if (row.actionRoot != null)
        {
            var art = row.actionRoot.transform as RectTransform;
            if (art != null)
            {
                art.anchorMin = new Vector2(1f, 0.5f);
                art.anchorMax = new Vector2(1f, 0.5f);
                art.pivot = new Vector2(1f, 0.5f);
                art.anchoredPosition = Vector2.zero;
                art.sizeDelta = UiSlices.Ds(ActionWidthDesign, ActionHeightDesign);
            }
        }
        if (row.actionLabel != null)
            row.actionLabel.rectTransform.sizeDelta = UiSlices.Ds(ActionWidthDesign, ActionHeightDesign);
    }

    void RebuildList()
    {
        if (_content == null || _content.listRoot == null) return;
        var list = _content.listRoot;
        EnsureListLayout(list);
        HideLegacyEventSubBar();

        for (int i = list.childCount - 1; i >= 0; i--)
            Object.Destroy(list.GetChild(i).gameObject);

        if (_tab == 0) RebuildMorphCards(list);
        else RebuildEventCards(list);

        RelayoutList();
        if (_content.scroll != null)
            _content.scroll.verticalNormalizedPosition = 1f;
        RefreshTrialBanner();
    }

    void RelayoutList()
    {
        if (_content == null || _content.listRoot == null) return;
        float keep = _content.scroll != null ? _content.scroll.verticalNormalizedPosition : 1f;
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_content.listRoot);
        if (_content.scroll != null)
            _content.scroll.verticalNormalizedPosition = Mathf.Clamp01(keep);
    }

    void RebuildMorphCards(RectTransform list)
    {
        MorphShop.EnsureLoaded();
        for (int i = 0; i < MorphShop.Forms.Length; i++)
        {
            if (MorphShop.Forms[i].Shelved) continue; // 本版下架形态不在商城展示
            AddMorphCard(list, MorphShop.Forms[i]);
        }
    }

    void AddMorphCard(RectTransform list, MorphShop.Form form)
    {
        bool owned = MorphShop.IsOwned(form.Id);
        bool equipped = MorphShop.IsEquipped(form.Id);
        bool unlocked = string.IsNullOrEmpty(form.RequiresWonder) || MorphShop.IsUnlocked(form.Id) || owned;
        // 赠送形态（如 Mofang）：未拥有时不显示水滴价格/购买按钮，改标获取途径；已拥有后走正常装备切换
        bool giftLocked = form.IsGift && !owned;

        string btnText;
        if (giftLocked) btnText = "";
        else if (equipped) btnText = "使用中";
        else if (owned) btnText = "装备";
        else if (!unlocked) btnText = "遇见后解锁";
        else if (form.Cost < 0) btnText = "奇迹";
        else btnText = form.Cost <= 0 ? "领取" : form.Cost + "\n水滴";

        bool canClick = !equipped && unlocked && (owned || form.Cost >= 0);
        string id = form.Id;

        var row = SpawnRow(list, "Card_" + form.Id);
        row.BindBio(
            owned || unlocked ? form.Name : "???",
            owned || unlocked ? form.Desc : "还没遇见过。",
            LoadCodexSprite(owned || unlocked ? BioIconPath(form.Id) : "UI/Codex/T_CodexBio_Locked"),
            owned || unlocked,
            btnText,
            canClick,
            equipped,
            () => OnCardAction(id));
        row.ApplyHoloIcon(unlocked ? form.Id : "Locked", unlocked);

        if (giftLocked)
        {
            // 隐藏购买/领取按钮，在右侧状态位标注获取途径
            if (row.actionRoot != null) row.actionRoot.SetActive(false);
            if (row.statusRoot != null)
            {
                row.statusRoot.SetActive(true);
                var srt = row.statusRoot.transform as RectTransform;
                if (srt != null)
                {
                    srt.anchorMin = srt.anchorMax = new Vector2(1f, 0.5f);
                    srt.pivot = new Vector2(1f, 0.5f);
                    srt.anchoredPosition = new Vector2(-UiSlices.D(StatusRightInsetDesign), 0f);
                    srt.sizeDelta = UiSlices.Ds(StatusWidthDesign, StatusHeightDesign);
                }
            }
            if (row.statusText != null)
            {
                row.statusText.text = "签到第 7 天获取";
                row.statusText.fontSize = Mathf.RoundToInt(UiSlices.D(11f));
                row.statusText.alignment = TextAnchor.MiddleRight;
                row.statusText.color = new Color(0.55f, 0.88f, 1f, 0.9f);
            }
            // 描述列让出右侧状态位，避免叠字
            if (row.descText != null)
                row.descText.rectTransform.sizeDelta = new Vector2(UiSlices.D(104f), UiSlices.D(DescHeightDesign));
        }
    }

    /// <summary>
    /// 事件通栏：垃圾 → 瓶子（含黄金悬念）→ 环境遇见（小虾）→ 奇观（ZoneIndex 升序＝海底→海面）。
    /// </summary>
    void RebuildEventCards(RectTransform list)
    {
        var save = SleepBugSave.I;

        // 1) 垃圾
        for (int i = 0; i < TrashCodex.Entries.Length; i++)
        {
            var e = TrashCodex.Entries[i];
            if (e.Cat == TrashCodex.Category.Trash)
                AddCodexCard(list, e, save);
        }
        // 2) 瓶子 + Mystery
        for (int i = 0; i < TrashCodex.Entries.Length; i++)
        {
            var e = TrashCodex.Entries[i];
            if (e.Cat == TrashCodex.Category.Bottle || e.Cat == TrashCodex.Category.Mystery)
                AddCodexCard(list, e, save);
        }
        // 3) 环境遇见（荧光小虾）
        for (int i = 0; i < TrashCodex.Entries.Length; i++)
        {
            var e = TrashCodex.Entries[i];
            if (e.Cat == TrashCodex.Category.Life)
                AddCodexCard(list, e, save);
        }
        // 4) 奇观：深→浅
        var wonders = SortedWondersSeabedToSurface();
        for (int i = 0; i < wonders.Length; i++)
            AddWonderCard(list, wonders[i]);
    }

    static WonderCodex.Entry[] SortedWondersSeabedToSurface()
    {
        var src = WonderCodex.Entries;
        var arr = new WonderCodex.Entry[src.Length];
        System.Array.Copy(src, arr, src.Length);
        System.Array.Sort(arr, (a, b) =>
        {
            int z = a.ZoneIndex.CompareTo(b.ZoneIndex); // 0 深渊 … 6 水面
            if (z != 0) return z;
            int l = a.Level.CompareTo(b.Level);
            if (l != 0) return l;
            return string.CompareOrdinal(a.Id, b.Id);
        });
        return arr;
    }

    void AddWonderCard(RectTransform list, WonderCodex.Entry entry)
    {
        bool unlocked = WonderCodexProgress.IsDiscovered(entry.Id);
        int count = WonderCodexProgress.CountOf(entry.Id);
        string title = unlocked ? entry.Title : "???";
        string desc;
        if (!unlocked)
            desc = "尚未遇见";
        else if (string.IsNullOrEmpty(entry.Desc))
            desc = "更深处的秘密，尚未揭晓。";
        else
            desc = entry.Desc;
        string countText = unlocked ? ("遇见 ×" + count) : "未解锁";

        var row = SpawnRow(list, "Wonder_" + entry.Id);
        row.BindEvent(title, desc, unlocked, countText, RelayoutList);
    }

    void AddCodexCard(RectTransform list, TrashCodex.Entry entry, SleepBugSave save)
    {
        bool unlocked;
        int count = 0;
        string title;
        string desc;
        string countText;

        if (entry.IsMystery)
        {
            unlocked = save != null && save.IsGoldenRevealed();
            title = unlocked ? "黄金水母" : "???";
            desc = unlocked
                ? "你一直游到了光能到达的地方。"
                : "尚未遇见";
            countText = unlocked ? "遇见 ×1" : "未解锁";
        }
        else if (entry.Cat == TrashCodex.Category.Life)
        {
            if (entry.Id == "xia")
                count = save != null ? save.GetXiaMeetCount() : 0;
            else if (entry.Id == "xiaRare")
                count = save != null ? save.GetXiaRareMeetCount() : 0;
            else
                count = save != null ? save.GetXiaMeetCount() : 0;
            unlocked = count > 0;
            title = unlocked ? entry.Title : "???";
            desc = unlocked ? entry.Desc : "尚未遇见";
            countText = unlocked ? ("遇见 ×" + count) : "未解锁";
        }
        else
        {
            count = save != null ? save.GetTrashCount(entry.KindIndex) : 0;
            unlocked = count > 0;
            title = unlocked ? entry.Title : "???";
            desc = unlocked ? entry.Desc : "尚未遇见";
            countText = unlocked ? ("遇见 ×" + count) : "未解锁";
        }

        var row = SpawnRow(list, "Codex_" + entry.Id);
        row.BindEvent(title, desc, unlocked, countText, RelayoutList);
    }

    static string BioIconPath(string formId)
    {
        switch (formId)
        {
            case "ShuiMu": return "UI/Codex/T_CodexBio_ShuiMu";
            case "Zhangyu": return "UI/Codex/T_CodexBio_Zhangyu";
            case "Pangxie": return "UI/Codex/T_CodexBio_Pangxie";
            case "CannonJelly": return "UI/Codex/T_CodexBio_Cannonball";
            case "CrownJelly": return "UI/Codex/T_CodexBio_Crown";
            case "Turtle": return "UI/Codex/T_CodexBio_Turtle";
            case "Mofang": return "UI/Codex/T_CodexBio_Mofang";
            default: return "UI/Codex/T_CodexBio_Locked";
        }
    }

    static string ItemIconPath(string entryId)
    {
        switch (entryId)
        {
            case "bottle": return "UI/Codex/T_CodexItem_Bottle";
            case "can": return "UI/Codex/T_CodexItem_Can";
            case "bag": return "UI/Codex/T_CodexItem_Bag";
            case "driftBottle": return "UI/Codex/T_CodexItem_DriftBottle";
            case "golden": return "UI/Codex/T_CodexItem_Golden";
            default: return "UI/Codex/T_CodexBio_Locked";
        }
    }

    static Sprite LoadCodexSprite(string path)
    {
        var sp = Resources.Load<Sprite>(path);
        if (sp != null) return sp;
        var tex = Resources.Load<Texture2D>(path);
        if (tex != null)
            return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f);
        return UiSlices.White();
    }

    void OnCardAction(string id)
    {
        MorphShop.EnsureLoaded();
        string err;
        if (_trash == null) _trash = Object.FindObjectOfType<TrashSpawner>();

        if (!MorphShop.IsOwned(id))
        {
            if (!MorphShop.TryBuy(id, _trash, out err))
            {
                SetHint(err);
                return;
            }
            SetHint("已解锁");
            RefreshFooterDrops();
        }

        if (!MorphShop.Equip(id, out err))
        {
            SetHint(err);
            return;
        }

        // 永久装备优先：清掉临时试用，避免试用 Id 继续覆盖刚装备的永久皮肤
        MorphShop.ClearTrial();

        var jelly = Object.FindObjectOfType<JellyViewController>();
        if (jelly != null)
        {
            jelly.RespawnEquipped();
            RebindFollowers(jelly);
        }

        RebuildList();
        RefreshFooterDrops();
    }

    void RefreshFooterDrops()
    {
        if (_trash == null) _trash = Object.FindObjectOfType<TrashSpawner>();
        int n = _trash != null ? _trash.WaterDrops : 0;
        UiModalHost.RefreshFooterDrops(n);
    }

    // —————————————— 广告随机试用（15 分钟）——————————————

    /// <summary>常驻监测调用：试用到期 / 被清除时刷新已打开的图鉴列表与横幅。</summary>
    public static void NotifyTrialChanged()
    {
        if (_instance == null || !IsOpen) return;
        _instance.RebuildList();
        _instance.RefreshTrialBanner();
    }

    /// <summary>横幅按钮入口（面板内）保留原调用点。</summary>
    void OnTrialButton()
    {
        StartTrialFlow();
    }

    /// <summary>
    /// 公开静态试用入口：主界面 HUD 气泡与面板内横幅共用。
    /// 面板未打开时 _instance/_content 为空，确认窗挂到 Shell/当前 Canvas，提示走 Debug.Log，不抛空引用。
    /// </summary>
    public static void StartTrialFlow()
    {
        if (SleepBugAd.Busy)
        {
            HintOrLog("广告加载中，请稍后再试。");
            return;
        }

        if (MorphShop.IsTrialActive)
        {
            var form = MorphShop.Find(MorphShop.TrialFormId);
            HintOrLog("试用中：" + (string.IsNullOrEmpty(form.Name) ? MorphShop.TrialFormId : form.Name)
                      + " · 剩余 " +
                      SleepBugSave.FormatTideStaminaRegen(MorphShop.TrialRemainSeconds()));
            return;
        }

        var pick = MorphShop.PickRandomTrial();
        if (string.IsNullOrEmpty(pick.Id))
        {
            HintOrLog("已全部拥有，无需试用。");
            return;
        }
        ShowTrialAdConfirm(pick);
    }

    /// <summary>有面板就写面板 Hint；无面板（HUD 直连）退回 Debug.Log，不做任何实例解引用。</summary>
    static void HintOrLog(string msg)
    {
        if (_instance != null && _instance._content != null && _instance._content.hintText != null)
        {
            _instance._content.hintText.text = msg ?? "";
            return;
        }
        Debug.Log("[MorphShop] " + (msg ?? ""));
    }

    /// <summary>看广告确认窗（黑 92% 遮罩 + 取消/看广告文字按钮），参照潮涌井广告确认窗。</summary>
    static void ShowTrialAdConfirm(MorphShop.Form pick)
    {
        if (SleepBugAd.Busy)
        {
            HintOrLog("广告加载中，请稍后再试。");
            return;
        }
        if (_trialAdConfirm != null)
        {
            _trialAdConfirm.transform.SetAsLastSibling();
            return;
        }

        Transform parent = ResolveTrialOverlayParent();
        if (parent == null)
        {
            Debug.LogWarning("[MorphShop] 没有可用的 Canvas，试用确认窗无法显示。");
            return;
        }
        _trialPickId = pick.Id;

        var go = new GameObject("TrialAdConfirmOverlay");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        Stretch(rt);
        go.transform.SetAsLastSibling();

        var dimGo = new GameObject("Dim");
        dimGo.transform.SetParent(rt, false);
        var dimRt = dimGo.AddComponent<RectTransform>();
        Stretch(dimRt);
        // 2026-12-12：遮罩外扩到物理屏幕，避免安全区上下两侧漏背景（与宝箱确认窗一致）。
        UiSafeArea.StretchToScreen(dimRt);
        var dimImg = dimGo.AddComponent<Image>();
        dimImg.sprite = UiSlices.White();
        dimImg.color = new Color(0f, 0f, 0f, 0.92f);
        dimImg.raycastTarget = true;
        var dimBtn = dimGo.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.targetGraphic = dimImg;
        UiButtonPressSound.Attach(dimBtn, PressSoundKind.Ui);
        dimBtn.onClick.AddListener(CancelTrialAdConfirm);

        string msg = "随机抽到「" + pick.Name + "」\n看完广告可试用 15 分钟";
        if (MorphShop.IsTrialActive)
            msg += "\n将替换当前试用并重新计时";
        var msgText = MakeLabel(rt, "Msg", msg, 18, FontStyle.Normal, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, UiSlices.D(30f)), UiSlices.Ds(320f, 150f));
        msgText.color = new Color(0.91f, 0.957f, 1f, 0.95f);
        // 2026-12-12：字号略收后拉开字距与行距，缓解多行拥挤（对齐/颜色/文案不变）。
        msgText.lineSpacing = 1.2f;
        // 2026-12-12：字距在 0.09 基础上再放宽 50%（0.09 × 1.5 = 0.135），行距与字号不动。
        SurfaceWonderLetterSpacing.Ensure(msgText, 0.135f, true);

        // 2026-12-12：按钮整体 ×1.2。两按钮间距等比放大（36 → 43.2），
        // 中心横移 ±(144 + 43.2) / 2 = ±93.6；纵向下移 4.4 使按钮顶边保持在原位，不压提示文字。
        MakeTrialAdButton(rt, "Cancel", "取消",
            new Vector2(-UiSlices.D(93.6f), -UiSlices.D(64.4f)),
            new Color(0.72f, 0.86f, 0.94f, 0.88f), CancelTrialAdConfirm);
        MakeTrialAdButton(rt, "Confirm", "看广告",
            new Vector2(UiSlices.D(93.6f), -UiSlices.D(64.4f)),
            new Color(0.91f, 0.957f, 1f, 0.95f), ConfirmTrialAd, adIcon: true);

        _trialAdConfirm = go;
    }

    static void CancelTrialAdConfirm()
    {
        DestroyTrialAdConfirm();
    }

    static void ConfirmTrialAd()
    {
        if (SleepBugAd.Busy)
        {
            HintOrLog("广告加载中，请稍后再试。");
            return;
        }
        string id = _trialPickId;
        DestroyTrialAdConfirm();
        if (string.IsNullOrEmpty(id)) return;

        SleepBugAd.ShowRewarded("morph-trial", ok =>
        {
            if (!ok)
            {
                HintOrLog("需要看完整支广告才能试用。");
                if (_instance != null) _instance.RefreshTrialBanner();
                return;
            }

            MorphShop.BeginTrial(id, MorphShop.TrialDurationSeconds);
            var jelly = Object.FindObjectOfType<JellyViewController>();
            if (jelly != null)
            {
                jelly.Spawn(id);
                RebindFollowers(jelly);
            }
            var form = MorphShop.Find(id);
            HintOrLog("试用开始：" + (string.IsNullOrEmpty(form.Name) ? id : form.Name) + " · 15 分钟");
            if (_instance != null)
            {
                _instance.RebuildList();
                _instance.RefreshTrialBanner();
            }
        });
    }

    static void DestroyTrialAdConfirm()
    {
        if (_trialAdConfirm == null) return;
        if (Application.isPlaying) Object.Destroy(_trialAdConfirm);
        else Object.DestroyImmediate(_trialAdConfirm);
        _trialAdConfirm = null;
        _trialPickId = null;
    }

    /// <summary>
    /// 确认窗父节点：优先模态 Shell Canvas；面板打开时用内容根；否则回退当前可用 Canvas（HUD 根）。
    /// </summary>
    static Transform ResolveTrialOverlayParent()
    {
        if (UiModalHost.Shell != null && UiModalHost.Shell.canvas != null)
            return UiModalHost.Shell.canvas.transform;

        if (_instance != null && _instance._content != null)
            return _instance._content.transform;

        // HUD 根 Canvas（无 Shell / 无面板时由主界面直连发起）
        var hudGroup = DepthHUD.TryGetRootCanvasGroup();
        if (hudGroup != null)
        {
            var hudCanvas = hudGroup.GetComponent<Canvas>();
            if (hudCanvas != null) return hudCanvas.transform;
        }

        // 最后回退：任意可用的屏幕空间 Canvas
        var canvases = Object.FindObjectsOfType<Canvas>();
        Canvas best = null;
        for (int i = 0; i < canvases.Length; i++)
        {
            var c = canvases[i];
            if (c == null || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            if (!c.isActiveAndEnabled || c.GetComponent<GraphicRaycaster>() == null) continue;
            if (best == null || c.sortingOrder > best.sortingOrder) best = c;
        }
        return best != null ? best.transform : null;
    }

    static void MakeTrialAdButton(RectTransform parent, string name, string label,
        Vector2 anchoredPos, Color color, System.Action onClick, bool adIcon = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = UiSlices.Ds(144f, 52.8f); // 2026-12-12：120×44 ×1.2

        var img = go.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = true;
        var btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = img;
        UiButtonPressSound.Attach(btn, PressSoundKind.Ui);
        btn.onClick.AddListener(() => onClick());

        var t = MakeLabel(rt, "T", label, 24, FontStyle.Bold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(144f, 52.8f)); // 2026-12-12：字号 20 ×1.2
        t.color = color;

        if (adIcon)
        {
            // 2026-12-12：文字在左、图标在右。文字贴左侧并整体左移，图标贴按钮右侧；
            // 左右偏移取对称值，整组在按钮内保持原视觉居中。
            var trt = t.rectTransform;
            trt.anchorMin = trt.anchorMax = new Vector2(0f, 0.5f);
            trt.pivot = new Vector2(0f, 0.5f);
            trt.anchoredPosition = new Vector2(-UiSlices.D(19.2f), 0f); // 2026-12-12：16 ×1.2

            var icon = UiSlices.NewImage(rt, "AdIcon", UiSlices.IconAd, false);
            icon.color = Color.white;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var irt = icon.rectTransform;
            irt.anchorMin = irt.anchorMax = new Vector2(1f, 0.5f);
            irt.pivot = new Vector2(1f, 0.5f);
            irt.anchoredPosition = new Vector2(-UiSlices.D(20.4f), 0f); // 2026-12-12：17 ×1.2
            irt.sizeDelta = UiSlices.Ds(28.8f, 28.8f); // 2026-12-12：24 ×1.2
        }
    }

    /// <summary>
    /// 在 Hint 下方补建整宽试用横幅，并把列表顶到横幅下方。
    /// 烘焙 Prefab 尚无该节点时运行时补建；已有引用则只校正列表顶部。
    /// </summary>
    static void EnsureTrialBanner(MorphShopContentView view)
    {
        if (view == null) return;
        if (view.listViewport != null)
        {
            var off = view.listViewport.offsetMax;
            if (off.y > TrialListTop)
                view.listViewport.offsetMax = new Vector2(off.x, TrialListTop);
        }
        if (view.trialBanner != null) return;

        var parent = view.transform as RectTransform;
        if (parent == null) return;

        var go = new GameObject("TrialBanner");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -UiSlices.D(4f));
        rt.sizeDelta = new Vector2(-UiSlices.D(8f), UiSlices.D(52f));

        var bg = go.AddComponent<Image>();
        bg.sprite = UiSlices.White();
        bg.color = new Color(1f, 1f, 1f, 0f);   // 纯文字，不再显示底板
        bg.raycastTarget = false;
        view.trialBanner = rt;

        // 透明点击热区：无底板、无图标，只承接按钮点击
        var hitGo = new GameObject("Hit");
        hitGo.transform.SetParent(rt, false);
        var hitRt = hitGo.AddComponent<RectTransform>();
        UiSlices.Anchor(hitRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, UiSlices.Ds(240f, 52f));
        var hitImg = hitGo.AddComponent<Image>();
        hitImg.sprite = UiSlices.White();
        hitImg.color = new Color(1f, 1f, 1f, 0f);
        hitImg.raycastTarget = true;
        var btn = hitGo.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hitImg;
        UiButtonPressSound.Attach(btn, PressSoundKind.Ui);
        btn.onClick.AddListener(() =>
        {
            if (_instance != null) _instance.OnTrialButton();
        });
        view.trialButton = btn;

        var text = MakeLabel(rt, "Text", "", 13, FontStyle.Normal, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
        var trt = text.rectTransform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.sizeDelta = UiSlices.Ds(320f, 22f);
        trt.anchoredPosition = new Vector2(0f, -UiSlices.D(4f));
        text.color = new Color(0.81f, 0.88f, 0.93f, 0.95f);
        view.trialText = text;

        var sub = MakeLabel(rt, "Sub", "（看广告获得试用）", 15, FontStyle.Bold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
        var subRt = sub.rectTransform;
        subRt.anchorMin = subRt.anchorMax = new Vector2(0.5f, 1f);
        subRt.pivot = new Vector2(0.5f, 1f);
        subRt.sizeDelta = UiSlices.Ds(320f, 24f);
        subRt.anchoredPosition = new Vector2(0f, -UiSlices.D(26f));
        sub.color = Color.white;
        view.trialSubLabel = sub;

        view.trialIcon = null;
        view.trialButtonLabel = null;
    }

    void RefreshTrialBanner()
    {
        if (_content == null) return;
        EnsureTrialBanner(_content);
        if (_content.trialBanner == null) return;

        if (MorphShop.IsTrialActive)
        {
            var form = MorphShop.Find(MorphShop.TrialFormId);
            if (_content.trialText != null)
                _content.trialText.text = form.Name + " · 试用剩余 " +
                    SleepBugSave.FormatTideStaminaRegen(MorphShop.TrialRemainSeconds());
            if (_content.trialSubLabel != null) _content.trialSubLabel.text = "（试用中）";
            if (_content.trialButton != null) _content.trialButton.interactable = false;
        }
        else
        {
            if (_content.trialText != null)
                _content.trialText.text = "随机体验一只生物 · 15 分钟";
            if (_content.trialSubLabel != null) _content.trialSubLabel.text = "（看广告获得试用）";
            if (_content.trialButton != null) _content.trialButton.interactable = true;
        }
    }

    /// <summary>换形态后把海雪 / 鱼群 / 小虾 / 背景重新绑到新水母实例。</summary>
    public static void RebindFollowers(JellyViewController jelly)
    {
        var t = jelly.Jelly;
        if (t == null) return;
        var zones = Object.FindObjectOfType<DepthZoneSystem>();
        var snow = Object.FindObjectOfType<MarineSnow>();
        snow?.Bind(t, zones);
        JellyGlowHalo.StripFrom(t);
        var fish = Object.FindObjectOfType<FishSilhouetteField>();
        fish?.Bind(t, zones);
        var xia = Object.FindObjectOfType<XiaSwimmerField>();
        xia?.Bind(t);
        var backdrop = Object.FindObjectOfType<DeepBackdrop>();
        backdrop?.Bind(zones, t);
    }

    void OnDestroy()
    {
        if (_instance != this) return;
        _instance = null;
        // 确认窗是静态的：面板宿主销毁时一并收掉，避免留下无主遮罩。
        DestroyTrialAdConfirm();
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
        if (Mathf.Approximately(anchor.x, 0f) && Mathf.Approximately(anchor.y, 1f))
            rt.pivot = new Vector2(0f, 1f);
        else if (Mathf.Approximately(anchor.x, 1f) && Mathf.Approximately(anchor.y, 1f))
            rt.pivot = new Vector2(1f, 1f);
        else if (Mathf.Approximately(anchor.x, 1f) && Mathf.Approximately(anchor.y, 0.5f))
            rt.pivot = new Vector2(1f, 0.5f);
        else if (Mathf.Approximately(anchor.x, 0.5f) && Mathf.Approximately(anchor.y, 0.5f))
            rt.pivot = new Vector2(0.5f, 0.5f);
        else
            rt.pivot = new Vector2(0.5f, 1f);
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
