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

    static MorphShopPanel _instance;

    MorphShopContentView _content;
    TrashSpawner _trash;
    int _tab; // 0 生物图鉴 / 1 事件图鉴
    UiModalHost.Page _page;
    MorphShopListRowView _rowPrefab;

    public static bool IsOpen => UiModalHost.CurrentId == "morph";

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
                HideLegacyEventSubBar();
                RebuildList();
                RefreshFooterDrops();
                ClearHint();
            },
            OnHidden = () =>
            {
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
            // 与 BuildContentCodeStatic 一致：紧贴 Hint 下方
            _content.listViewport.offsetMax = new Vector2(off.x, -UiSlices.D(36f));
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

        float y = -UiSlices.D(4f);
        var hint = MakeLabel(rt, "Hint", "", 13, FontStyle.Normal, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, y), UiSlices.Ds(320f, 28f));
        hint.color = new Color(0.54f, 0.66f, 0.72f, 0.95f);
        y -= UiSlices.D(32f);

        var viewportGo = new GameObject("ListViewport");
        viewportGo.transform.SetParent(rt, false);
        var viewport = viewportGo.AddComponent<RectTransform>();
        viewport.anchorMin = new Vector2(0f, 0f);
        viewport.anchorMax = new Vector2(1f, 1f);
        viewport.offsetMin = new Vector2(UiSlices.D(4f), UiSlices.D(8f));
        viewport.offsetMax = new Vector2(-UiSlices.D(4f), y);
        viewport.pivot = new Vector2(0.5f, 1f);
        var vpHit = viewportGo.AddComponent<Image>();
        vpHit.color = new Color(1f, 1f, 1f, 0.01f);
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
        vlg.spacing = UiSlices.D(8f);
        vlg.padding = new RectOffset(0, 0, 0, (int)UiSlices.D(8f));

        var csf = list.GetComponent<ContentSizeFitter>();
        if (csf == null)
            csf = list.gameObject.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    static GameObject BuildListRowHierarchy(Transform parent)
    {
        float rowH = UiSlices.D(108f);
        float rowW = UiSlices.D(310f);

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
        UiSlices.Anchor(iconRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(UiSlices.D(8f), 0f), UiSlices.Ds(72f, 72f));
        var iconBg = iconGo.AddComponent<Image>();
        iconBg.sprite = UiSlices.White();
        iconBg.color = new Color(1f, 1f, 1f, 0.08f);
        iconBg.raycastTarget = false;

        var faceGo = new GameObject("Face");
        faceGo.transform.SetParent(iconGo.transform, false);
        var faceRt = faceGo.AddComponent<RectTransform>();
        Stretch(faceRt);
        faceRt.offsetMin = new Vector2(UiSlices.D(6f), UiSlices.D(6f));
        faceRt.offsetMax = new Vector2(-UiSlices.D(6f), -UiSlices.D(6f));
        var iconFace = faceGo.AddComponent<Image>();
        iconFace.sprite = UiSlices.White();
        iconFace.preserveAspect = true;
        iconFace.raycastTarget = false;

        float textL = UiSlices.D(92f);
        var nameT = MakeLabel(rowRt, "Name", "名称", 16, FontStyle.Bold, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(textL, -UiSlices.D(12f)), UiSlices.Ds(120f, 28f));
        nameT.color = new Color(0.91f, 0.957f, 1f, 0.92f);

        var descT = MakeLabel(rowRt, "Desc", "描述文案", 12, FontStyle.Normal, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(textL, -UiSlices.D(42f)), UiSlices.Ds(118f, 48f));
        descT.color = new Color(0.72f, 0.83f, 0.89f, 0.88f);

        // Status (事件图鉴)
        var statusGo = new GameObject("Status");
        statusGo.transform.SetParent(rowRt, false);
        var statusRt = statusGo.AddComponent<RectTransform>();
        UiSlices.Anchor(statusRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-UiSlices.D(12f), 0f), UiSlices.Ds(100f, 28f));
        var statusT = MakeLabel(statusRt, "T", "未发现", 12, FontStyle.Normal, TextAnchor.MiddleRight,
            new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(100f, 28f));
        statusT.color = new Color(0.4f, 0.45f, 0.5f, 0.7f);

        // Action (生物图鉴)
        var actionGo = new GameObject("Action");
        actionGo.transform.SetParent(rowRt, false);
        var actionRt = actionGo.AddComponent<RectTransform>();
        UiSlices.Anchor(actionRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-UiSlices.D(14f), 0f), UiSlices.Ds(100f, 48f));
        var actionHit = actionGo.AddComponent<Image>();
        actionHit.sprite = UiSlices.White();
        actionHit.color = new Color(1f, 1f, 1f, 0f);
        actionHit.raycastTarget = true;
        var actionBtn = actionGo.AddComponent<Button>();
        actionBtn.transition = Selectable.Transition.None;
        actionBtn.targetGraphic = actionHit;
        var actionLabel = MakeLabel(actionRt, "T", "装备", 14, FontStyle.Bold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.55f), Vector2.zero, UiSlices.Ds(96f, 28f));
        actionLabel.color = new Color(0.8f, 0.95f, 1f, 0.92f);

        var div = new GameObject("Divider");
        div.transform.SetParent(rowRt, false);
        var divRt = div.AddComponent<RectTransform>();
        UiSlices.Anchor(divRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 0f), new Vector2(UiSlices.D(300f), Mathf.Max(1f, UiSlices.D(1f))));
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
        return row;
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
            AddMorphCard(list, MorphShop.Forms[i]);
    }

    void AddMorphCard(RectTransform list, MorphShop.Form form)
    {
        bool owned = MorphShop.IsOwned(form.Id);
        bool equipped = MorphShop.IsEquipped(form.Id);
        bool unlocked = string.IsNullOrEmpty(form.RequiresWonder) || MorphShop.IsUnlocked(form.Id) || owned;

        string btnText;
        if (equipped) btnText = "使用中";
        else if (owned) btnText = "装备";
        else if (!unlocked) btnText = "遇见后解锁";
        else if (form.Cost < 0) btnText = "奇迹";
        else btnText = form.Cost <= 0 ? "领取" : form.Cost + " 水滴";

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

    static void RebindFollowers(JellyViewController jelly)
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
        if (_instance == this) _instance = null;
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
