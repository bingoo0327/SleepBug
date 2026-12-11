using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 潮涌井门帘：与技能/设置共用一个 <see cref="UiModalShell"/>，只切换 Content。
/// </summary>
public class TideCurtainPanel : MonoBehaviour
{
    static TideCurtainPanel _instance;

    TideWellContentView _content;
    bool _pageLive;
    bool _closing;
    string _stickyHint;
    float _stickyHintUntil;
    GameObject _adConfirm;

    public static bool IsOpen => UiModalHost.IsPageActive("tide");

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
        var host = new GameObject("TideCurtainPanelHost");
        DontDestroyOnLoad(host);
        _instance = host.AddComponent<TideCurtainPanel>();
    }

    void Show()
    {
        DestroyAdConfirm();   // 跨页面残留的确认窗一并清掉
        UiModalHost.Show(new UiModalHost.Page
        {
            Id = "tide",
            Title = "潮涌井",
            ShowFooter = false,
            HideBack = true, // 点空白即退出，不要左上角返回
            OnDim = () =>
            {
                Close();
            },
            Build = parent =>
            {
                _content = BuildOrLoadContent(parent);
                WireContent(_content);
                EnsureBlankExitCatcher(_content);
                return _content != null ? _content.gameObject : null;
            },
            OnShown = () =>
            {
                _pageLive = true;
                _stickyHint = null;
                RefreshLabels();
                RefreshFooterDrops();
                SetChromePassthrough(true);
                NewbieGuide.Ensure().OnTidePanelShown(_content);
            },
            OnHidden = () =>
            {
                _pageLive = false;
                _stickyHint = null;
                DestroyAdConfirm();
                SetChromePassthrough(false);
                _content = null;
            },
        });
    }

    void Hide()
    {
        UiModalHost.CloseAll(restoreHud: true);
    }

    void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    TideWellContentView BuildOrLoadContent(RectTransform parent)
    {
        const string res = "UI/Prefabs/TideWellContent";
        var prefab = Resources.Load<GameObject>(res);
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab, parent, false);
            go.name = "TideWellContent";
            UiModalShell.StretchToContentRoot(go.transform as RectTransform);
            var view = go.GetComponent<TideWellContentView>();
            if (view != null) return view;
        }

        return BuildContentCode(parent);
    }

    /// <summary>供编辑器烘焙 TideWellContent Prefab。</summary>
    public static GameObject CreateContentHierarchyForPrefab()
    {
        var host = new GameObject("_TideWellContentBake");
        var rt = host.AddComponent<RectTransform>();
        UiModalShell.ApplyContentSlotRoot(rt, showTabs: false, showFooter: true);
        var view = BuildContentCodeStatic(rt);
        var go = view.gameObject;
        go.transform.SetParent(null, false);
        go.name = "TideWellContent";
        UiModalShell.ApplyContentSlotRoot(go.transform as RectTransform, showTabs: false, showFooter: true);
        Object.DestroyImmediate(host);
        return go;
    }

    TideWellContentView BuildContentCode(RectTransform parent)
    {
        return BuildContentCodeStatic(parent);
    }

    static TideWellContentView BuildContentCodeStatic(RectTransform parent)
    {
        var root = new GameObject("TideWellContent");
        root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        // 烘焙时父级已是 Content 槽尺寸；运行时代码回退时父级是 contentRoot → 铺满
        UiModalShell.StretchToContentRoot(rt);

        float y = -UiSlices.D(8f);

        // 井口光晕
        Image well = null;
        if (UiSlices.Has(UiSlices.GlowSoft))
        {
            well = UiSlices.NewImage(rt, "WellGlow", UiSlices.GlowSoft, false);
            well.color = new Color(0.35f, 0.82f, 0.95f, 0.5f);
            well.preserveAspect = true;
            UiSlices.Anchor(well.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, y), UiSlices.Ds(140f, 140f));
            if (UiSlices.Has(UiSlices.IconTide))
            {
                var tip = UiSlices.NewImage(well.rectTransform, "TideIcon", UiSlices.IconTide, false);
                tip.color = Color.white;
                tip.preserveAspect = true;
                UiSlices.Anchor(tip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(56f, 56f));
            }
            else if (UiSlices.Has(UiSlices.DropDot))
            {
                var tip = UiSlices.NewImage(well.rectTransform, "Dot", UiSlices.DropDot, false);
                tip.color = new Color(0.55f, 0.95f, 1f, 1f);
                tip.preserveAspect = true;
                UiSlices.Anchor(tip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, UiSlices.Ds(48f, 48f));
            }
            y -= UiSlices.D(148f);
        }

        var body = MakeLabel(rt, "Body",
            "水母在井底轻轻吐出一颗水泡。\n按住瞄准，松手向上弹。\n撞到的都会变成水滴，不会亏。",
            14, FontStyle.Normal, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, y), UiSlices.Ds(320f, 80f));
        body.color = new Color(0.72f, 0.83f, 0.89f, 0.92f);
        y -= UiSlices.D(88f);

        var stamina = MakeLabel(rt, "Stamina",
            "体力  " + SleepBugSave.TideStaminaMax + "/" + SleepBugSave.TideStaminaMax,
            16, FontStyle.Bold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, y), UiSlices.Ds(280f, 28f));
        stamina.color = new Color(0.5f, 0.9f, 1f, 1f);
        y -= UiSlices.D(28f);

        var regen = MakeLabel(rt, "Regen", "",
            12, FontStyle.Normal, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, y), UiSlices.Ds(280f, 22f));
        regen.color = new Color(0.5f, 0.82f, 0.95f, 0.9f);
        regen.gameObject.SetActive(false);
        y -= UiSlices.D(26f);

        var adHint = MakeLabel(rt, "AdHint", "（看广告恢复1点体力）",
            13, FontStyle.Bold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, y), UiSlices.Ds(320f, 24f));
        adHint.color = Color.white;
        adHint.raycastTarget = false;
        y -= UiSlices.D(26f);

        var hint = MakeLabel(rt, "Hint", TideSession.WindowHint(),
            12, FontStyle.Normal, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, y), UiSlices.Ds(320f, 36f));
        hint.color = new Color(0.54f, 0.66f, 0.72f, 0.95f);
        y -= UiSlices.D(48f);

        // 开始游戏（对照 小玩法.psd）
        Button playBtn;
        Text playLabel;
        y = AddMenuButton(rt, y, "Play", "开始游戏", true, out playBtn, out playLabel);
        y -= UiSlices.D(12f);
        Button skillsBtn;
        Text skillsLabel;
        y = AddMenuButton(rt, y, "Skills", "升级技能", false, out skillsBtn, out skillsLabel);

        var view = root.AddComponent<TideWellContentView>();
        view.wellIcon = well != null ? well.rectTransform : null;
        view.bodyText = body;
        view.staminaText = stamina;
        view.regenText = regen;
        view.staminaButton = null;
        view.adHint = adHint;
        view.adHintButton = null;
        view.hintText = hint;
        view.playButton = playBtn;
        view.playLabel = playLabel;
        view.skillsButton = skillsBtn;
        view.skillsLabel = skillsLabel;
        return view;
    }

    void WireContent(TideWellContentView c)
    {
        if (c == null) return;
        // 面板体力数字统一小赖简体（prefab 可能烘焙旧字体）
        DepthHUD.ApplyUiFont(c.staminaText);
        EnsureBlankExitCatcher(c);
        EnsureRegenAndStaminaHit(c);
        EnsureAdHint(c);
        EnsureHint(c);
        // 正式广告位已就绪：「（看广告恢复1点体力）」文字 + 透明热区常驻，
        // 点击走 EnsureAdHint 里已绑的 ShowAdConfirm（tide-stamina）。
        if (c.adHint != null) c.adHint.gameObject.SetActive(true);
        // 非功能区不拦点击，让空白退出热区 / 遮罩接到
        DisableDecorativeRaycasts(c);
        if (c.playButton != null)
        {
            UiButtonPressSound.Attach(c.playButton, PressSoundKind.Ui);
            c.playButton.onClick.RemoveAllListeners();
            c.playButton.onClick.AddListener(() =>
            {
                TryEnterPlay();
            });
            c.playButton.transform.SetAsLastSibling();
        }
        if (c.skillsButton != null)
        {
            UiButtonPressSound.Attach(c.skillsButton, PressSoundKind.Ui);
            c.skillsButton.onClick.RemoveAllListeners();
            c.skillsButton.onClick.AddListener(() =>
            {
                TideSkillPanel.Open();
            });
            c.skillsButton.transform.SetAsLastSibling();
        }
        // 倒计时已改纯文本：不再挂点击；看广告入口由体力右侧图标接管
        if (c.staminaText != null)
            c.staminaText.transform.SetAsLastSibling();
        if (c.regenText != null)
            c.regenText.transform.SetAsLastSibling();
    }

    /// <summary>Content 铺满透明热区：点非按钮空白 → 退出门帘。</summary>
    void EnsureBlankExitCatcher(TideWellContentView c)
    {
        if (c == null) return;
        var root = c.transform as RectTransform;
        if (root == null) return;

        Transform existing = root.Find("BlankExit");
        GameObject go;
        if (existing != null) go = existing.gameObject;
        else
        {
            go = new GameObject("BlankExit");
            go.transform.SetParent(root, false);
            var rt = go.AddComponent<RectTransform>();
            Stretch(rt);
            var img = go.AddComponent<Image>();
            img.sprite = UiSlices.White();
            img.color = new Color(1f, 1f, 1f, 0f);
            img.raycastTarget = true;
            var btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = img;
        }

        go.transform.SetAsFirstSibling();
        var catchBtn = go.GetComponent<Button>();
        if (catchBtn != null)
        {
            UiButtonPressSound.Attach(catchBtn, PressSoundKind.Ui);
            catchBtn.onClick.RemoveAllListeners();
            catchBtn.onClick.AddListener(() =>
            {
                Hide();
            });
        }
    }

    static void DisableDecorativeRaycasts(TideWellContentView c)
    {
        if (c == null) return;
        SetGraphicRaycast(c.wellIcon, false);
        SetGraphicRaycast(c.bodyText, false);
        SetGraphicRaycast(c.hintText, false);
        // stamina / regen 均为纯文本，不拦点击；广告入口由体力右侧图标承接
        SetGraphicRaycast(c.staminaText, false);
    }

    static void SetGraphicRaycast(Component c, bool on)
    {
        if (c == null) return;
        var g = c.GetComponent<Graphic>();
        if (g != null) g.raycastTarget = on;
        var imgs = c.GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < imgs.Length; i++)
        {
            // 按钮热区自己管
            if (imgs[i].GetComponentInParent<Button>() != null) continue;
            imgs[i].raycastTarget = on;
        }
    }

    /// <summary>标题/底栏装饰不拦截点击，空白点到遮罩即可退出。</summary>
    static void SetChromePassthrough(bool passthrough)
    {
        var shell = UiModalHost.Shell;
        if (shell == null) return;
        bool raycast = !passthrough;
        if (shell.titleText != null) shell.titleText.raycastTarget = raycast;
        if (shell.titleIcon != null) shell.titleIcon.raycastTarget = raycast;
        if (shell.titleOrnLeft != null)
        {
            var g = shell.titleOrnLeft.GetComponent<Graphic>();
            if (g != null) g.raycastTarget = raycast;
        }
        if (shell.titleOrnRight != null)
        {
            var g = shell.titleOrnRight.GetComponent<Graphic>();
            if (g != null) g.raycastTarget = raycast;
        }
        if (shell.footerDropText != null) shell.footerDropText.raycastTarget = raycast;
        if (shell.footerDropIcon != null)
        {
            var g = shell.footerDropIcon.GetComponent<Graphic>();
            if (g != null) g.raycastTarget = raycast;
        }
        if (shell.titleBar != null)
        {
            var graphics = shell.titleBar.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
                graphics[i].raycastTarget = raycast;
        }
    }

    /// <summary>Prefab 缺 regen / 体力点击区时运行时补上。</summary>
    static void EnsureRegenAndStaminaHit(TideWellContentView c)
    {
        if (c == null || c.staminaText == null) return;
        var parent = c.staminaText.transform.parent as RectTransform;
        if (parent == null) return;

        if (c.regenText == null)
        {
            var existing = parent.Find("Regen");
            if (existing != null) c.regenText = existing.GetComponent<Text>();
        }
        if (c.regenText == null)
        {
            var stamRt = c.staminaText.rectTransform;
            float y = stamRt.anchoredPosition.y - UiSlices.D(28f);
            c.regenText = MakeLabel(parent, "Regen", "",
                12, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0f, y), UiSlices.Ds(280f, 22f));
            c.regenText.color = new Color(0.5f, 0.82f, 0.95f, 0.9f);
            c.regenText.gameObject.SetActive(false);
            // 把 Hint 往下挤一点，避免叠字（若 Hint 紧贴 stamina）
            if (c.hintText != null)
            {
                var h = c.hintText.rectTransform;
                if (h.anchoredPosition.y > y - UiSlices.D(8f))
                    h.anchoredPosition = new Vector2(h.anchoredPosition.x, y - UiSlices.D(26f));
            }
        }

        // 倒计时是纯文本，不再承接点击
        c.regenText.raycastTarget = false;

        // 旧 Prefab 上的整块体力点击区会挡住倒计时，关掉
        var oldHit = parent.Find("StaminaHit");
        if (oldHit != null)
        {
            var oldBtn = oldHit.GetComponent<Button>();
            if (oldBtn != null) oldBtn.interactable = false;
            var oldImg = oldHit.GetComponent<Image>();
            if (oldImg != null) oldImg.raycastTarget = false;
        }
    }

    /// <summary>「（看广告恢复1点体力）」文字按钮：无图标、无底板，只在文字上压一层透明热区。</summary>
    void EnsureAdHint(TideWellContentView c)
    {
        if (c == null || c.staminaText == null) return;
        var parent = c.staminaText.transform.parent as RectTransform;
        if (parent == null) return;

        // 旧版运行时补的广告图标：隐藏，不再参与布局与点击
        var legacy = parent.Find("AdIcon");
        if (legacy != null) legacy.gameObject.SetActive(false);

        if (c.adHint == null)
        {
            var existing = parent.Find("AdHint");
            if (existing != null) c.adHint = existing.GetComponent<Text>();
        }
        if (c.adHint == null)
        {
            float y = c.regenText != null
                ? c.regenText.rectTransform.anchoredPosition.y - UiSlices.D(26f)
                : c.staminaText.rectTransform.anchoredPosition.y - UiSlices.D(54f);
            c.adHint = MakeLabel(parent, "AdHint", "（看广告恢复1点体力）",
                13, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0f, y), UiSlices.Ds(320f, 24f));
            c.adHint.color = Color.white;
        }
        c.adHint.raycastTarget = false;

        var hit = c.adHint.transform.Find("Hit") as RectTransform;
        if (hit == null)
        {
            var go = new GameObject("Hit");
            go.transform.SetParent(c.adHint.transform, false);
            hit = go.AddComponent<RectTransform>();
            hit.anchorMin = hit.anchorMax = new Vector2(0.5f, 0.5f);
            hit.pivot = new Vector2(0.5f, 0.5f);
            hit.anchoredPosition = Vector2.zero;
            hit.sizeDelta = UiSlices.Ds(240f, 44f);
            var img = go.AddComponent<Image>();
            img.sprite = UiSlices.White();
            img.color = new Color(1f, 1f, 1f, 0f);
            img.raycastTarget = true;
            var b = go.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = img;
            b.onClick.AddListener(ShowAdConfirm);
        }
        c.adHintButton = c.adHint.GetComponentInChildren<Button>(true);
        UiButtonPressSound.Attach(c.adHintButton, PressSoundKind.Ui);
    }

    /// <summary>旧 Prefab 没有 Hint 节点：补一个提示行，供「看广告恢复了 1 点体力。」等文案使用。</summary>
    static void EnsureHint(TideWellContentView c)
    {
        if (c == null || c.staminaText == null) return;
        if (c.hintText != null) return;
        var parent = c.staminaText.transform.parent as RectTransform;
        if (parent == null) return;
        var existing = parent.Find("Hint");
        if (existing != null) c.hintText = existing.GetComponent<Text>();
        if (c.hintText != null) return;

        float y = c.adHint != null
            ? c.adHint.rectTransform.anchoredPosition.y - UiSlices.D(30f)
            : (c.regenText != null
                ? c.regenText.rectTransform.anchoredPosition.y - UiSlices.D(56f)
                : c.staminaText.rectTransform.anchoredPosition.y - UiSlices.D(84f));
        c.hintText = MakeLabel(parent, "Hint", TideSession.WindowHint(),
            12, FontStyle.Normal, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, y), UiSlices.Ds(320f, 36f));
        c.hintText.color = new Color(0.54f, 0.66f, 0.72f, 0.95f);
    }

    /// <summary>看广告恢复 1 点体力的确认窗（黑 92% 遮罩 + 取消/确定文字按钮）。</summary>
    void ShowAdConfirm()
    {
        if (SleepBugAd.Busy) return;   // 广告播放中不重复弹确认窗

        var save = SleepBugSave.Ensure();
        int s = save != null ? save.TideStamina : SleepBugSave.TideStaminaMax;
        if (s >= SleepBugSave.TideStaminaMax)
        {
            SetStickyHint("体力已满。", 2.5f);
            return;
        }

        if (_adConfirm != null)
        {
            _adConfirm.transform.SetAsLastSibling();
            return;
        }

        Transform parent = UiModalHost.Shell != null && UiModalHost.Shell.canvas != null
            ? UiModalHost.Shell.canvas.transform
            : _content.transform;
        var go = new GameObject("AdConfirmOverlay");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        Stretch(rt);
        go.transform.SetAsLastSibling();

        // 全屏遮罩：纯黑 92%，点遮罩 = 取消
        var dimGo = new GameObject("Dim");
        dimGo.transform.SetParent(rt, false);
        var dimRt = dimGo.AddComponent<RectTransform>();
        Stretch(dimRt);
        var dimImg = dimGo.AddComponent<Image>();
        dimImg.sprite = UiSlices.White();
        dimImg.color = new Color(0f, 0f, 0f, 0.92f);
        dimImg.raycastTarget = true;
        var dimBtn = dimGo.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.targetGraphic = dimImg;
        UiButtonPressSound.Attach(dimBtn, PressSoundKind.Ui);
        dimBtn.onClick.AddListener(CancelAdConfirm);

        // Msg + 取消/确定 落在「白天潮涌已开」与「开始游戏」之间的空白带；Msg 保持两行
        MakeAdText(rt, "Msg", "想通过看广告\n获得 1 点体力吗？", 26,
            new Color(0.91f, 0.957f, 1f, 0.95f),
            new Vector2(0f, UiSlices.D(30f)), new Vector2(560f, 100f));

        MakeAdConfirmBtn(rt, "Cancel", "取消",
            new Vector2(-UiSlices.D(78f), -UiSlices.D(14f)),
            new Color(0.72f, 0.86f, 0.94f, 0.88f), CancelAdConfirm);
        MakeAdConfirmBtn(rt, "Confirm", "确定",
            new Vector2(UiSlices.D(78f), -UiSlices.D(14f)),
            new Color(0.91f, 0.957f, 1f, 0.95f), ConfirmAdConfirm);

        _adConfirm = go;
    }

    void CancelAdConfirm()
    {
        DestroyAdConfirm();
    }

    void ConfirmAdConfirm()
    {
        DestroyAdConfirm();
        SleepBugAd.ShowRewarded("tide-stamina", ok =>
        {
            if (!ok)
            {
                SetStickyHint("需要看完整支广告才能恢复体力。", 2.5f);
                RefreshLabels();
                return;
            }
            var save = SleepBugSave.Ensure();
            if (save != null && save.TryGrantTideStaminaFromVideo())
            {
                SetStickyHint("看广告恢复了 1 点体力。", 2.5f);
                RefreshLabels();
            }
            else SetStickyHint("体力已满。", 2.5f);
        });
    }

    void DestroyAdConfirm()
    {
        if (_adConfirm == null) return;
        if (Application.isPlaying) Object.Destroy(_adConfirm);
        else Object.DestroyImmediate(_adConfirm);
        _adConfirm = null;
    }

    /// <summary>确认窗纯文字按钮：透明热区 200×72 + 52 号文字 + 按文字实际宽度的花纹下划线。</summary>
    static void MakeAdConfirmBtn(RectTransform parent, string name, string label,
        Vector2 anchoredPos, Color color, System.Action onClick)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(200f, 72f);

        var img = go.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = true;
        var btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = img;
        UiButtonPressSound.Attach(btn, PressSoundKind.Ui);
        btn.onClick.AddListener(() => onClick());

        var t = MakeAdText(rt, "T", label, 52, color, Vector2.zero, new Vector2(260f, 100f));
        Canvas.ForceUpdateCanvases();
        float pw = t.preferredWidth;
        if (pw <= 1f) pw = label.Length * 52f;          // 兜底：CJK 约等于字号宽
        // 两个按钮统一文字块高度与 anchoredPosition，保证同一基线；下划线偏移/高度一致
        const float TextH = 80f;
        t.rectTransform.sizeDelta = new Vector2(pw, TextH);
        t.rectTransform.anchoredPosition = Vector2.zero;
        // 下划线比文字略宽，高度/偏移与结算页两道下划线同一口径（22 / 3）
        UiOpenStyle.AddOrnDepthUnderline(t.transform, (pw + 20f) / UiSlices.K, 22f, 3f);
    }

    /// <summary>确认窗文本：字号按参考像素直接给（与 Shell 标题同一坐标口径）。</summary>
    static Text MakeAdText(RectTransform parent, string name, string text, int fontSize,
        Color color, Vector2 anchoredPos, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        var t = go.AddComponent<Text>();
        if (DepthHUD.UiFontBold != null)
        {
            t.font = DepthHUD.UiFontBold;
            t.fontStyle = FontStyle.Normal;
        }
        else
        {
            t.font = DepthHUD.UiFont != null
                ? DepthHUD.UiFont
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontStyle = FontStyle.Normal;
        }
        t.fontSize = fontSize;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = color;
        t.text = text;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    void SetStickyHint(string msg, float seconds)
    {
        _stickyHint = msg;
        _stickyHintUntil = Time.unscaledTime + seconds;
        if (_content != null && _content.hintText != null)
            _content.hintText.text = msg;
    }

    void TryEnterPlay()
    {
        if (!TideSession.PlayHoursOpen)
        {
            SetStickyHint("夜里井口合上了。技能库仍可打开。", 3f);
            return;
        }
        var save = SleepBugSave.Ensure();
        if (save == null || save.TideStamina < 1)
        {
            SetStickyHint("体力不足，稍后再来。", 3f);
            RefreshLabels();
            return;
        }
        if (!save.TrySpendTideStamina())
        {
            SetStickyHint("体力不足。", 2.5f);
            RefreshLabels();
            return;
        }

        NewbieGuide.Ensure().OnTidePlayClicked();

        bool goScene = Application.CanStreamedLevelBeLoaded(TideWellPreview.SceneName);
        if (_closing || !IsOpen) return;
        _closing = true;
        // 切 3D 潮涌井：不把主 HUD 淡回来；回退弹窗局则恢复 HUD
        UiModalHost.CloseAll(restoreHud: !goScene, onComplete: () =>
        {
            _closing = false;
            _pageLive = false;
            _content = null;
            if (goScene)
                SceneManager.LoadScene(TideWellPreview.SceneName);
            else
            {
                Debug.LogWarning("Build Settings 缺 TideWell，回退旧弹窗局。菜单：SleepBug/潮涌井/打开或创建 3D 预览场景");
                TidePegPlay.StartRun();
            }
        });
    }

    void RefreshLabels()
    {
        if (_content == null) return;
        var save = SleepBugSave.Ensure();
        int s = save != null ? save.TideStamina : SleepBugSave.TideStaminaMax;
        if (_content.staminaText != null)
            _content.staminaText.text = "体力  " + s + "/" + SleepBugSave.TideStaminaMax;

        bool notFull = s < SleepBugSave.TideStaminaMax;
        if (_content.regenText != null)
        {
            _content.regenText.gameObject.SetActive(notFull);
            _content.regenText.raycastTarget = false;   // 倒计时是纯文本，不再可点
            if (notFull && save != null)
                _content.regenText.text = "恢复  " + SleepBugSave.FormatTideStaminaRegen(
                    save.TideStaminaRegenRemainSeconds());
        }
        if (_content.adHint != null)
        {
            bool full = s >= SleepBugSave.TideStaminaMax;
            _content.adHint.color = full ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            if (_content.adHintButton != null) _content.adHintButton.interactable = !full;
        }

        if (_content.hintText != null)
        {
            if (!string.IsNullOrEmpty(_stickyHint) && Time.unscaledTime < _stickyHintUntil)
                _content.hintText.text = _stickyHint;
            else
            {
                _stickyHint = null;
                _content.hintText.text = TideSession.WindowHint();
            }
        }

        bool nightClosed = !TideSession.PlayHoursOpen;
        if (_content.playButton != null)
            _content.playButton.interactable = !nightClosed && s > 0;
        if (_content.playLabel != null)
            _content.playLabel.text = nightClosed ? "夜间已合上"
                : (s < 1 ? "体力不足" : "开始游戏");
    }

    void RefreshFooterDrops()
    {
        // 权威值优先存档（结算→回门帘时 spawner 可能尚未从存档初始化，读到 0）；
        // spawner 就绪时以其实时值为准，两者最终一致（AddDrops→NotifyDroplets 全量同步存档）
        int n;
        var trash = Object.FindObjectOfType<TrashSpawner>();
        if (trash != null) n = trash.WaterDrops;
        else
        {
            var save = SleepBugSave.Ensure();
            n = (save != null && save.Data != null) ? save.Data.droplet : 0;
        }
        UiModalHost.RefreshFooterDrops(n);
    }

    float _footerNextAt;

    void Update()
    {
        if (!_pageLive) return;
        RefreshLabels();
        // 门帘常驻期间周期刷新底部水滴总数（OnShown 只刷一次会漏掉晚到的存档初始化）
        if (Time.unscaledTime >= _footerNextAt)
        {
            _footerNextAt = Time.unscaledTime + 0.5f;
            RefreshFooterDrops();
        }
    }

    /// <summary>开放式菜单项：文字 + 常显细线（对照小玩法.psd）。</summary>
    static float AddMenuButton(RectTransform parent, float y, string name, string label,
        bool primary, out Button btn, out Text labelText)
    {
        var hit = new GameObject(name);
        hit.transform.SetParent(parent, false);
        var hitRt = hit.AddComponent<RectTransform>();
        UiSlices.Anchor(hitRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, y), UiSlices.Ds(280f, 56f));
        var hitImg = hit.AddComponent<Image>();
        hitImg.sprite = UiSlices.White();
        hitImg.color = new Color(1f, 1f, 1f, 0f);
        hitImg.raycastTarget = true;

        labelText = MakeLabel(hitRt, "L", label, primary ? 18 : 17, FontStyle.Bold,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 0.55f), Vector2.zero, UiSlices.Ds(240f, 36f));
        labelText.color = primary
            ? new Color(0.91f, 0.957f, 1f, 0.95f)
            : new Color(0.72f, 0.86f, 0.94f, 0.88f);

        UiOpenStyle.AddOrnDepthUnderline(labelText.transform, 160f, 18f, 4f);

        btn = hit.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hitImg;
        UiButtonPressSound.Attach(btn, PressSoundKind.Ui);
        return y - UiSlices.D(72f);
    }

    static Text MakeLabel(Transform parent, string name, string text, int designSize, FontStyle style,
        TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, Mathf.Approximately(anchor.y, 1f) ? 1f : 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var t = go.AddComponent<Text>();
        if (style == FontStyle.Bold && DepthHUD.UiFontBold != null)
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

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
