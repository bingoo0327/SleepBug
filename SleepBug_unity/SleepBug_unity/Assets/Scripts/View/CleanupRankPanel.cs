using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
using WeChatWASM;
#endif

/// <summary>
/// 海洋清理总量好友榜：同一 <see cref="UiModalShell"/> + CleanupRankContent。
/// 我的状态卡 = 本地 CleanupTotal；好友列表 = 开放域 sharedCanvas（编辑器 Stub）。
/// </summary>
public class CleanupRankPanel : MonoBehaviour
{
    static CleanupRankPanel _instance;

    CleanupRankContentView _content;
    Texture2D _openTex;
    bool _pageLive;
    bool _openDataShown;
    readonly List<GameObject> _stubRows = new List<GameObject>();

    public static bool IsOpen => UiModalHost.CurrentId == "rank";

    public static void Open()
    {
        if (_instance == null)
        {
            var host = new GameObject("CleanupRankPanelHost");
            _instance = host.AddComponent<CleanupRankPanel>();
        }
        _instance.Show();
    }

    public static void Close()
    {
        if (IsOpen) UiModalHost.CloseAll(restoreHud: true);
    }

    void Show()
    {
        UiModalHost.Show(new UiModalHost.Page
        {
            Id = "rank",
            Title = "排行榜",
            ShowFooter = true,
            Build = parent =>
            {
                _content = BuildOrLoadContent(parent);
                WireContent(_content);
                return _content != null ? _content.gameObject : null;
            },
            OnShown = () =>
            {
                _pageLive = true;
                RefreshMyCard();
                RefreshFooterDrops();
                CleanupRankBridge.Ensure().OnRankPanelOpened();
                // 等一帧再绑开放域，避免 Content 布局未结算时 rect 为 0 → 花屏
                StartCoroutine(ShowFriendListNextFrame());
            },
            OnHidden = () =>
            {
                _pageLive = false;
                HideOpenData(force: true);
                ClearStubRows();
                _content = null;
            },
        });
    }

    System.Collections.IEnumerator ShowFriendListNextFrame()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        yield return null;
        if (_pageLive) ShowFriendList();
    }

    void OnApplicationPause(bool pause)
    {
        if (pause)
        {
            // 进后台 / 调试器切走：必须卸掉 OpenData hook，否则回前台主域纹理花屏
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
        RefreshMyCard();
#if UNITY_ANDROID || UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SleepBugAudio.I?.Ui();
            Close();
        }
#endif
    }

    void OnDestroy()
    {
        HideOpenData(force: true);
        if (_openTex != null)
        {
            Destroy(_openTex);
            _openTex = null;
        }
        if (_instance == this) _instance = null;
    }

    CleanupRankContentView BuildOrLoadContent(RectTransform parent)
    {
        const string res = "UI/Prefabs/CleanupRankContent";
        var prefab = Resources.Load<GameObject>(res);
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab, parent, false);
            go.name = "CleanupRankContent";
            // 仅铺满 contentRoot；子节点位置/大小一律以 Prefab 为准，禁止再改
            UiModalShell.StretchToContentRoot(go.transform as RectTransform);
            var view = go.GetComponent<CleanupRankContentView>();
            if (view != null) return view;
        }
        Debug.LogWarning("[CleanupRank] 缺少 Prefab UI/Prefabs/CleanupRankContent，回退代码构建（布局勿依赖此路径）");
        return BuildContentCode(parent);
    }

    /// <summary>供编辑器烘焙 CleanupRankContent Prefab。</summary>
    public static GameObject CreateContentHierarchyForPrefab()
    {
        var host = new GameObject("_CleanupRankContentBake");
        var rt = host.AddComponent<RectTransform>();
        UiModalShell.ApplyContentSlotRoot(rt, showTabs: false, showFooter: true);
        var view = BuildContentCodeStatic(rt);
        var go = view.gameObject;
        go.transform.SetParent(null, false);
        go.name = "CleanupRankContent";
        UiModalShell.ApplyContentSlotRoot(go.transform as RectTransform, showTabs: false, showFooter: true);
        Object.DestroyImmediate(host);
        return go;
    }

    CleanupRankContentView BuildContentCode(RectTransform parent)
    {
        return BuildContentCodeStatic(parent);
    }

    static CleanupRankContentView BuildContentCodeStatic(RectTransform parent)
    {
        var root = new GameObject("CleanupRankContent");
        root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        UiModalShell.StretchToContentRoot(rt);

        float y = -UiSlices.D(4f);

        // 我的状态卡
        var card = new GameObject("MyCard");
        card.transform.SetParent(rt, false);
        var cardRt = card.AddComponent<RectTransform>();
        UiSlices.Anchor(cardRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, y), UiSlices.Ds(310f, 88f));
        var plate = UiOpenStyle.AddFlatPlate(cardRt, "Plate", UiOpenStyle.CardFill);
        Stretch(plate.rectTransform);
        plate.raycastTarget = false;
        UiOpenStyle.AddCornerBrackets(cardRt, UiSlices.D(8f), UiSlices.D(14f),
            Mathf.Max(1.5f, UiSlices.D(1.2f)));

        MakeLabel(cardRt, "Tip", "我的清理总量", 12, FontStyle.Normal, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(UiSlices.D(16f), -UiSlices.D(12f)), UiSlices.Ds(160f, 22f))
            .color = new Color(0.5f, 0.9f, 1f, 0.9f);

        var myTotal = MakeLabel(cardRt, "Total", "0 滴", 22, FontStyle.Bold, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(UiSlices.D(16f), -UiSlices.D(38f)), UiSlices.Ds(200f, 40f));
        myTotal.color = new Color(0.91f, 0.957f, 1f, 0.95f);

        var myRank = MakeLabel(cardRt, "RankHint", "好友排名见下方列表", 12, FontStyle.Normal,
            TextAnchor.MiddleRight,
            new Vector2(1f, 0.5f), new Vector2(-UiSlices.D(14f), 0f), UiSlices.Ds(140f, 56f));
        myRank.color = new Color(0.54f, 0.66f, 0.72f, 0.95f);

        y -= UiSlices.D(100f);

        // 列表区：底边留给邀请按钮+脚注，并加遮罩避免 stub 行画出框外
        const float listBottomPad = 120f;
        var listGo = new GameObject("ListFrame");
        listGo.transform.SetParent(rt, false);
        var listRt = listGo.AddComponent<RectTransform>();
        listRt.anchorMin = new Vector2(0f, 0f);
        listRt.anchorMax = new Vector2(1f, 1f);
        listRt.offsetMin = new Vector2(UiSlices.D(4f), UiSlices.D(listBottomPad));
        listRt.offsetMax = new Vector2(-UiSlices.D(4f), y);
        listRt.pivot = new Vector2(0.5f, 0.5f);
        listGo.AddComponent<RectMask2D>();

        var openRaw = new GameObject("OpenData").AddComponent<RawImage>();
        openRaw.transform.SetParent(listRt, false);
        var ort = openRaw.rectTransform;
        ort.anchorMin = Vector2.zero;
        ort.anchorMax = Vector2.one;
        ort.offsetMin = Vector2.zero;
        ort.offsetMax = Vector2.zero;
        openRaw.color = Color.white;
        openRaw.raycastTarget = false;
        openRaw.gameObject.SetActive(false);

        var listHint = MakeLabel(listRt, "StubHint", "", 13, FontStyle.Normal, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(300f, 80f));
        listHint.color = new Color(0.54f, 0.66f, 0.72f, 0.95f);

        var stubRoot = new GameObject("StubRows");
        stubRoot.transform.SetParent(listRt, false);
        var stubRt = stubRoot.AddComponent<RectTransform>();
        stubRt.anchorMin = new Vector2(0f, 1f);
        stubRt.anchorMax = new Vector2(1f, 1f);
        stubRt.pivot = new Vector2(0.5f, 1f);
        stubRt.anchoredPosition = Vector2.zero;
        stubRt.sizeDelta = new Vector2(0f, UiSlices.D(520f));
        stubRt.offsetMin = new Vector2(0f, 0f);
        stubRt.offsetMax = new Vector2(0f, -UiSlices.D(8f));

        // 底：邀请按钮贴底（无脚注小字）
        Text foot = null;

        var inviteHit = new GameObject("Invite");
        inviteHit.transform.SetParent(rt, false);
        var inviteRt = inviteHit.AddComponent<RectTransform>();
        UiSlices.Anchor(inviteRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, UiSlices.D(10f)), UiSlices.Ds(280f, 44f));
        var inviteImg = inviteHit.AddComponent<Image>();
        inviteImg.sprite = UiSlices.White();
        inviteImg.color = new Color(1f, 1f, 1f, 0f);
        inviteImg.raycastTarget = true;
        var inviteLabel = MakeLabel(inviteRt, "T", "分享", 15, FontStyle.Bold,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 0.55f), Vector2.zero, UiSlices.Ds(260f, 32f));
        inviteLabel.color = new Color(0.8f, 0.95f, 1f, 0.95f);
        UiOpenStyle.AddOrnDepthUnderline(inviteLabel.transform, 200f, 16f, 2f);
        var inviteBtn = inviteHit.AddComponent<Button>();
        inviteBtn.transition = Selectable.Transition.None;
        inviteBtn.targetGraphic = inviteImg;

        var view = root.AddComponent<CleanupRankContentView>();
        view.myTotalText = myTotal;
        view.myRankHint = myRank;
        view.listFrame = listRt;
        view.openDataRaw = openRaw;
        view.listHint = listHint;
        view.stubRowsParent = stubRt;
        view.inviteButton = inviteBtn;
        view.inviteLabel = inviteLabel;
        view.footText = foot;
        return view;
    }

    void WireContent(CleanupRankContentView c)
    {
        if (c == null) return;
        if (c.listFrame != null && c.listFrame.GetComponent<RectMask2D>() == null)
            c.listFrame.gameObject.AddComponent<RectMask2D>();
        // Prefab 文案也统一：去掉脚注小字，邀请改为「分享」
        if (c.footText != null)
        {
            c.footText.text = "";
            c.footText.gameObject.SetActive(false);
        }
        if (c.inviteLabel != null)
            c.inviteLabel.text = "分享";
        if (c.inviteButton == null) return;
        c.inviteButton.onClick.RemoveAllListeners();
        c.inviteButton.onClick.AddListener(OnInvite);
    }

    void RefreshMyCard()
    {
        if (_content == null || _content.myTotalText == null) return;
        int n = SleepBugSave.I != null ? SleepBugSave.I.CleanupTotal : 0;
        _content.myTotalText.text = n.ToString("#,##0", CultureInfo.InvariantCulture) + " 滴";
    }

    void RefreshFooterDrops()
    {
        var trash = Object.FindObjectOfType<TrashSpawner>();
        int n = trash != null ? trash.WaterDrops : 0;
        UiModalHost.RefreshFooterDrops(n);
    }

    void ShowFriendList()
    {
        if (_content == null) return;
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        if (_content.listHint != null)
        {
            _content.listHint.text = "";
            _content.listHint.gameObject.SetActive(false);
        }
        ClearStubRows();
        // 先卸旧 hook，再重新 Show，避免调试器来回切时纹理错乱
        HideOpenData(force: true);

        if (_content.openDataRaw == null) return;
        Canvas.ForceUpdateCanvases();
        var rect = GetScreenRect(_content.openDataRaw.rectTransform);
        if (rect.width < 2f || rect.height < 2f)
        {
            Debug.LogWarning("[CleanupRank] OpenData rect 无效，跳过 ShowOpenData");
            return;
        }

        EnsureOpenTexture(Mathf.CeilToInt(rect.width), Mathf.CeilToInt(rect.height));
        _content.openDataRaw.texture = _openTex;
        _content.openDataRaw.color = Color.white;
        _content.openDataRaw.gameObject.SetActive(true);
        try
        {
            int x = Mathf.Max(0, (int)rect.x);
            int y = Mathf.Max(0, (int)rect.y);
            int w = Mathf.Max(2, (int)rect.width);
            int h = Mathf.Max(2, (int)rect.height);
            WX.ShowOpenData(_openTex, x, y, w, h);
            _openDataShown = true;
            var ctx = WX.GetOpenDataContext();
            ctx.PostMessage("{\"type\":\"showFriendsRank\",\"key\":\"" + CleanupRankBridge.RankKey + "\"}");
        }
        catch (System.Exception e)
        {
            _openDataShown = false;
            if (_content.openDataRaw != null)
                _content.openDataRaw.gameObject.SetActive(false);
            if (_content.listHint != null)
            {
                _content.listHint.gameObject.SetActive(true);
                _content.listHint.text = "排行榜暂不可用\n" + e.Message;
            }
            Debug.LogWarning("[CleanupRank] ShowOpenData fail: " + e.Message);
        }
#else
        if (_content.openDataRaw != null)
            _content.openDataRaw.gameObject.SetActive(false);
        // 编辑器不显示 Stub 提示文案（挡视线、也容易挡拖动）
        if (_content.listHint != null)
        {
            _content.listHint.text = "";
            _content.listHint.gameObject.SetActive(false);
        }
        BuildStubRows();
#endif
    }

    void BuildStubRows()
    {
        ClearStubRows();
        if (_content == null || _content.stubRowsParent == null || _content.listFrame == null) return;

        EnsureStubScroll(_content);
        EnsureStubRowsLayout(_content.stubRowsParent);

        int my = SleepBugSave.I != null ? SleepBugSave.I.CleanupTotal : 0;
        var fake = BuildStubRankData(my);
        int n = Mathf.Min(fake.Count, CleanupRankContentView.RankListMax);
        for (int i = 0; i < n; i++)
            _stubRows.Add(MakeStubRow(_content, i, fake[i].name, fake[i].score, fake[i].isMe));

        var content = _content.stubRowsParent;
        var scroll = _content.listFrame.GetComponent<ScrollRect>();
        if (content != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        Canvas.ForceUpdateCanvases();
        if (scroll != null)
            scroll.verticalNormalizedPosition = 1f;
    }

    /// <summary>编辑器 Stub：凑满前 30 名假数据（含自己），按分排序。</summary>
    static List<(string name, int score, bool isMe)> BuildStubRankData(int myScore)
    {
        var names = new[]
        {
            "海盐汽水", "深蓝漫游者", "小章鱼丸", "珊瑚骑士", "小章鱼",
            "潮汐旅人", "夜光海葵", "雾灯船长", "碎浪少年", "深渊信使",
            "贝壳收藏家", "暖流信标", "银鳍游侠", "月落灯塔", "盐晶猎人",
            "潜航诗人", "蓝洞守望", "鲸落拾荒", "雾港渔灯", "星砂旅伴",
            "暗流测绘员", "浮冰邮差", "珊瑚园丁", "潮声记账", "海雾邮差",
            "灯塔学徒", "浪尖信使", "深渊画师", "礁石守夜人",
        };
        var list = new List<(string name, int score, bool isMe)>(CleanupRankContentView.RankListMax);
        list.Add(("我", myScore, true));
        for (int i = 0; i < names.Length && list.Count < CleanupRankContentView.RankListMax; i++)
            list.Add((names[i], 4200 - i * 97 - (i % 5) * 13, false));
        list.Sort((a, b) => b.score.CompareTo(a.score));
        if (list.Count > CleanupRankContentView.RankListMax)
            list.RemoveRange(CleanupRankContentView.RankListMax, list.Count - CleanupRankContentView.RankListMax);
        return list;
    }

    /// <summary>listFrame = Viewport + ScrollRect；stubRowsParent = 可增高 Content。</summary>
    static void EnsureStubScroll(CleanupRankContentView view)
    {
        var viewport = view.listFrame;
        var content = view.stubRowsParent;
        if (viewport == null || content == null) return;

        if (viewport.GetComponent<RectMask2D>() == null)
            viewport.gameObject.AddComponent<RectMask2D>();

        // ScrollRect 需要可射线目标才能拖；透明 Image 接住滑动
        var hit = viewport.GetComponent<Image>();
        if (hit == null) hit = viewport.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0.001f);
        hit.raycastTarget = true;

        var scroll = viewport.GetComponent<ScrollRect>();
        if (scroll == null) scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.elasticity = 0.1f;
        scroll.inertia = true;
        scroll.decelerationRate = 0.135f;
        scroll.scrollSensitivity = 48f;
        scroll.viewport = viewport;

        content.SetParent(viewport, false);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        // Prefab 里 StubRows 高度曾是负/接近 0，必须清掉，否则 ContentSizeFitter 拉不高、拖不动
        content.sizeDelta = new Vector2(0f, 0f);
        content.offsetMin = new Vector2(0f, 0f);
        content.offsetMax = new Vector2(0f, 0f);

        var csf = content.GetComponent<ContentSizeFitter>();
        if (csf == null) csf = content.gameObject.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.content = content;
    }

    static void EnsureStubRowsLayout(RectTransform parent)
    {
        var vlg = parent.GetComponent<VerticalLayoutGroup>();
        if (vlg == null) vlg = parent.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.spacing = UiSlices.D(6f);
        vlg.padding = new RectOffset(0, 0, 0, (int)UiSlices.D(8f));
    }

    GameObject MakeStubRow(CleanupRankContentView view, int index, string name, int score, bool isMe)
    {
        // 同一套行：1–3 显示 Frame（含数字）+ Sep + Name + Score；4+ 无 Frame，文字名次
        int rank = index + 1;
        var go = new GameObject("StubRow_" + index);
        go.transform.SetParent(view.stubRowsParent, false);
        var rt = go.AddComponent<RectTransform>();
        float h = UiSlices.D(view.stubRowDesignHeight > 1f ? view.stubRowDesignHeight : 72f);
        float w = view.stubRowDesignWidth > 1f ? UiSlices.D(view.stubRowDesignWidth) : 0f;
        var le = go.AddComponent<LayoutElement>();
        le.preferredHeight = h;
        le.minHeight = h;
        if (w > 1f)
        {
            le.preferredWidth = w;
            le.flexibleWidth = 0f;
        }
        else
            le.flexibleWidth = 1f;
        rt.sizeDelta = new Vector2(w, h);

        bool top3 = rank <= 3;
        var frameSlice = UiSlices.RankFrameSlice(rank);
        if (top3 && !string.IsNullOrEmpty(frameSlice) && UiSlices.Has(frameSlice))
        {
            var frame = new GameObject("Frame").AddComponent<Image>();
            frame.transform.SetParent(rt, false);
            Stretch(frame.rectTransform);
            frame.sprite = UiSlices.Get(frameSlice);
            frame.type = Image.Type.Simple;
            frame.preserveAspect = false;
            frame.raycastTarget = false;
            frame.color = Color.white;
        }

        if (!top3)
        {
            var rankT = MakeLabel(rt, "Rank", rank.ToString(CultureInfo.InvariantCulture),
                16, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.55f), new Vector2(UiSlices.D(6f), 0f), UiSlices.Ds(44f, 32f));
            rankT.color = isMe
                ? new Color(0.91f, 0.957f, 1f, 0.95f)
                : new Color(0.72f, 0.86f, 0.94f, 0.9f);
        }

        float nameX = UiSlices.D(top3 ? 58f : 52f);
        var nameT = MakeLabel(rt, "Name", isMe ? name + "（我）" : name,
            14, isMe ? FontStyle.Bold : FontStyle.Normal, TextAnchor.MiddleLeft,
            new Vector2(0f, 0.58f), new Vector2(nameX, 0f), UiSlices.Ds(150f, 30f));
        nameT.color = new Color(0.91f, 0.957f, 1f, 0.92f);

        var scoreT = MakeLabel(rt, "Score",
            score.ToString("#,##0", CultureInfo.InvariantCulture) + " 滴",
            13, FontStyle.Bold, TextAnchor.MiddleRight,
            new Vector2(1f, 0.58f), new Vector2(-UiSlices.D(10f), 0f), UiSlices.Ds(110f, 30f));
        scoreT.color = isMe
            ? new Color(0.5f, 0.9f, 1f, 0.95f)
            : new Color(0.72f, 0.86f, 0.94f, 0.9f);

        if (UiSlices.Has(UiSlices.RankSep))
        {
            var sep = new GameObject("Sep").AddComponent<Image>();
            sep.transform.SetParent(rt, false);
            var srt = sep.rectTransform;
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(1f, 0f);
            srt.pivot = new Vector2(0.5f, 0f);
            srt.anchoredPosition = new Vector2(0f, UiSlices.D(2f));
            srt.sizeDelta = new Vector2(-UiSlices.D(16f), UiSlices.D(4f));
            sep.sprite = UiSlices.Get(UiSlices.RankSep);
            sep.type = Image.Type.Simple;
            sep.raycastTarget = false;
            sep.color = Color.white;
        }

        return go;
    }

    void ClearStubRows()
    {
        foreach (var r in _stubRows)
            if (r != null) Destroy(r);
        _stubRows.Clear();
    }

    void HideOpenData(bool force = false)
    {
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        // 文档：仅藏 RawImage 而不 HideOpenData → 主域纹理错乱/花屏
        // force：后台切走时即使 flag 丢失也再调一次
        if (_openDataShown || force)
        {
            try { WX.HideOpenData(); }
            catch (System.Exception e) { Debug.LogWarning("[CleanupRank] HideOpenData: " + e.Message); }
        }
#endif
        _openDataShown = false;
        if (_content != null && _content.openDataRaw != null)
        {
            _content.openDataRaw.texture = null;
            _content.openDataRaw.gameObject.SetActive(false);
        }
    }

    void EnsureOpenTexture(int w, int h)
    {
        w = Mathf.Clamp(w, 2, 2048);
        h = Mathf.Clamp(h, 2, 2048);
        if (_openTex != null && (_openTex.width != w || _openTex.height != h))
        {
            Destroy(_openTex);
            _openTex = null;
        }
        if (_openTex != null) return;
        _openTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        _openTex.wrapMode = TextureWrapMode.Clamp;
        _openTex.filterMode = FilterMode.Bilinear;
        var clear = new Color[w * h];
        for (int i = 0; i < clear.Length; i++) clear[i] = Color.clear;
        _openTex.SetPixels(clear);
        _openTex.Apply(false, false);
    }

    static Rect GetScreenRect(RectTransform rt)
    {
        var corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        float xMin = corners[0].x;
        float yMin = Screen.height - corners[2].y;
        float w = corners[2].x - corners[0].x;
        float h = corners[2].y - corners[0].y;
        return new Rect(xMin, yMin, w, h);
    }

    void OnInvite()
    {
        SleepBugAudio.I?.Ui();
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        try
        {
            WX.ShareAppMessage(new ShareAppMessageOption
            {
                title = "一起清理海洋漂浮物吧",
                imageUrl = "",
                query = "from=cleanup_rank"
            });
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[CleanupRank] ShareAppMessage: " + e.Message);
        }
#else
        Debug.Log("[CleanupRank][Stub] ShareAppMessage 分享");
#endif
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
        else if (Mathf.Approximately(anchor.x, 1f))
            rt.pivot = new Vector2(1f, 0.5f);
        else if (Mathf.Approximately(anchor.x, 0f))
            rt.pivot = new Vector2(0f, 0.5f);
        else if (Mathf.Approximately(anchor.y, 0f))
            rt.pivot = new Vector2(0.5f, 0f);
        else
            rt.pivot = new Vector2(0.5f, 0.5f);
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
