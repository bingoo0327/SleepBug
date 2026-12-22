using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 设置：与潮井/技能共用一个 <see cref="UiModalShell"/>，只换 SettingsContent。
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    // 等待旧壳（排行榜）收起动画的上限 / 等待资料回包的上限（ProfileServer 超时为 10s，留余量）
    const float ShellCloseWaitSeconds = 2f;
    const float ProfileWaitSeconds = 12f;

    static SettingsPanel _instance;

    SettingsContentView _content;
    ProfileServer.ProfileResult _profile;
    bool _editing;
    bool _submitting;
    int _pageToken;
    bool _profileFetched;   // 本次打开后 FetchProfile 是否已回包（含失败回落缓存）
    bool _jumpPending;      // 排行榜「去修改昵称」跳转等待中

    public static bool IsOpen => UiModalHost.CurrentId == "settings";

    public static void Open()
    {
        if (_instance == null)
        {
            var host = new GameObject("SettingsPanelHost");
            _instance = host.AddComponent<SettingsPanel>();
        }
        _instance.Show();
    }

    /// <summary>
    /// 排行榜入口：打开设置，待资料回包（_profile 就绪）后直接展开昵称编辑条并弹键盘。
    /// 复用 OnModifyNicknameClicked 同一条键盘/提交链路；重复调用在等待中时忽略。
    /// </summary>
    public static void OpenAndEditNickname()
    {
        if (_instance == null)
        {
            var host = new GameObject("SettingsPanelHost");
            _instance = host.AddComponent<SettingsPanel>();
        }
        if (_instance._jumpPending) return;
        _instance._jumpPending = true;
        _instance.StartCoroutine(_instance.CoOpenAndEditNickname());
    }

    IEnumerator CoOpenAndEditNickname()
    {
        // 排行榜刚 Close：旧壳收起动画未结束前不开新壳，避免两层叠显与 HUD 闪动
        float guard = Time.unscaledTime + ShellCloseWaitSeconds;
        while (UiModalShellAnim.IsBusy && Time.unscaledTime < guard) yield return null;
        if (!_jumpPending) yield break;

        _profileFetched = false;
        Show();
        int token = _pageToken;

        float deadline = Time.unscaledTime + ProfileWaitSeconds;
        while (token == _pageToken && !IsProfileEditReady() && Time.unscaledTime < deadline)
            yield return null;
        // 期间已关闭/重开：CancelProfileInteraction 已清 _jumpPending，直接退出
        if (token != _pageToken) yield break;
        _jumpPending = false;

        if (_content == null || _content.profileSection == null) yield break;
        var section = _content.profileSection;
        if (_editing || _submitting) yield break;

        if (!_profileFetched)
        {
            // 回包超时兜底：仅当本地缓存里有合法昵称时才用它作 initial；否则不弹键盘，绝不用空值覆盖已有昵称
            string normalized, error;
            if (!ProfileServer.ValidateNickname(_profile.nickname, out normalized, out error))
            {
                section.SetFeedback("资料还在加载，请稍后再点修改", true);
                yield break;
            }
        }
        BeginNicknameEdit(section);
    }

    bool IsProfileEditReady() => _profileFetched && _content != null && _content.profileSection != null;

    public static void Close()
    {
        if (IsOpen) UiModalHost.CloseAll(restoreHud: true);
    }

    void Show()
    {
        _pageToken++;
        _editing = false;
        _submitting = false;
        SleepBugNativeUi.CancelKeyboard();
        UiModalHost.Show(new UiModalHost.Page
        {
            Id = "settings",
            Title = "设置",
            ShowFooter = false,
            Build = parent =>
            {
                _content = BuildOrLoadContent(parent);
                WireContent(_content);
                return _content != null ? _content.gameObject : null;
            },
            OnShown = () =>
            {
                RefreshFromAudio();
                RefreshFooterDrops();
                RefreshProfileFromServer();
            },
            OnHidden = () =>
            {
                CancelProfileInteraction();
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
        CancelProfileInteraction();
        if (_instance == this) _instance = null;
    }

    /// <summary>关闭 / 销毁 / 重开设置页时统一收尾：解绑键盘监听、收起键盘、清理回调并作废在途请求。</summary>
    void CancelProfileInteraction()
    {
        _editing = false;
        _submitting = false;
        _jumpPending = false;
        _pageToken++;
        SleepBugNativeUi.CancelKeyboard();
        if (_content != null && _content.profileSection != null)
            _content.profileSection.HideEditStrip();
    }

    SettingsContentView BuildOrLoadContent(RectTransform parent)
    {
        const string res = "UI/Prefabs/SettingsContent";
        var prefab = Resources.Load<GameObject>(res);
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab, parent, false);
            go.name = "SettingsContent";
            UiModalShell.StretchToContentRoot(go.transform as RectTransform);
            var view = go.GetComponent<SettingsContentView>();
            if (view != null) return view;
        }

        return BuildContentCode(parent);
    }

    /// <summary>供编辑器烘焙 SettingsContent Prefab。</summary>
    public static GameObject CreateContentHierarchyForPrefab()
    {
        var host = new GameObject("_SettingsContentBake");
        var rt = host.AddComponent<RectTransform>();
        UiModalShell.ApplyContentSlotRoot(rt, showTabs: false, showFooter: true);
        var view = BuildContentCodeStatic(rt);
        var go = view.gameObject;
        go.transform.SetParent(null, false);
        go.name = "SettingsContent";
        UiModalShell.ApplyContentSlotRoot(go.transform as RectTransform, showTabs: false, showFooter: true);
        Object.DestroyImmediate(host);
        return go;
    }

    SettingsContentView BuildContentCode(RectTransform parent)
    {
        return BuildContentCodeStatic(parent);
    }

    static SettingsContentView BuildContentCodeStatic(RectTransform parent)
    {
        var root = new GameObject("SettingsContent");
        root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        UiModalShell.StretchToContentRoot(rt);

        var profile = ProfileSectionView.Create(rt);

        // 资料区顶置：滑杆整体下移到资料区下方（预留 8 设计 px 间距）。
        float y = -UiSlices.D(8f + ProfileSectionView.SectionHeightDesign + 8f);

        Slider master, bgm, sfx;
        y = AddSliderRow(rt, y, "总音量", out master);
        y = AddSliderRow(rt, y, "环境音", out bgm);
        y = AddSliderRow(rt, y, "音效", out sfx);

        y -= UiSlices.D(20f);
        var about = MakeLabel(rt, "About",
            AboutText(),
            13, FontStyle.Normal, TextAnchor.UpperCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, y), UiSlices.Ds(300f, AboutSingleLineHeightDesign));
        about.color = new Color(0.54f, 0.66f, 0.72f, 0.9f);

        var view = root.AddComponent<SettingsContentView>();
        view.masterSlider = master;
        view.bgmSlider = bgm;
        view.sfxSlider = sfx;
        view.aboutText = about;
        view.resetButton = null;
        view.resetLabel = null;
        view.guideButton = null;
        view.guideLabel = null;
        view.profileSection = profile;
        view.masterBarStyle = master != null ? master.GetComponent<UiGlowBarStyle>() : null;
        view.bgmBarStyle = bgm != null ? bgm.GetComponent<UiGlowBarStyle>() : null;
        view.sfxBarStyle = sfx != null ? sfx.GetComponent<UiGlowBarStyle>() : null;
        return view;
    }

    /// <summary>About 单行高度（设计稿 px）：Prefab 旧烘焙高度 D(56) 是两行用的。</summary>
    const float AboutSingleLineHeightDesign = 28f;

    static string AboutText()
    {
        return "深海助眠 · 版本 " + Application.version;
    }

    /// <summary>无论 Prefab 还是代码构建，About 都只显示包版本一行并收窄为单行高度。</summary>
    static void ApplyAboutText(SettingsContentView c)
    {
        if (c == null || c.aboutText == null) return;
        c.aboutText.text = AboutText();
        var rt = c.aboutText.rectTransform;
        if (rt == null) return;
        var size = rt.sizeDelta;
        rt.sizeDelta = new Vector2(size.x, UiSlices.D(AboutSingleLineHeightDesign));
    }

    void WireContent(SettingsContentView c)
    {
        if (c == null) return;

        ApplyAboutText(c);
        HideLegacySwitchRows(c);
        HideLegacyResetButton(c);
        HideLegacyGuideButton(c);
        EnsureProfileSection(c);
        WireProfileSection(c);
        // 入口已去掉静音/深夜静默：清掉旧档可能留下的静音，避免无声
        if (SleepBugAudio.I != null)
        {
            if (SleepBugAudio.I.Muted) SleepBugAudio.I.SetMuted(false);
            if (SleepBugAudio.I.NightQuiet) SleepBugAudio.I.SetNightQuiet(false);
        }

        if (c.masterSlider != null)
        {
            // Prefab 已烘焙时只刷新 Style 引用；旧 Prefab 才升级结构
            EnsureSliderVisual(c.masterSlider);
            c.masterBarStyle = c.masterSlider.GetComponent<UiGlowBarStyle>();
            c.masterSlider.onValueChanged.RemoveAllListeners();
            c.masterSlider.onValueChanged.AddListener(v => SleepBugAudio.I?.SetMaster(v));
        }
        if (c.bgmSlider != null)
        {
            EnsureSliderVisual(c.bgmSlider);
            c.bgmBarStyle = c.bgmSlider.GetComponent<UiGlowBarStyle>();
            c.bgmSlider.onValueChanged.RemoveAllListeners();
            c.bgmSlider.onValueChanged.AddListener(v => SleepBugAudio.I?.SetBgmVolume(v));
        }
        if (c.sfxSlider != null)
        {
            EnsureSliderVisual(c.sfxSlider);
            c.sfxBarStyle = c.sfxSlider.GetComponent<UiGlowBarStyle>();
            c.sfxSlider.onValueChanged.RemoveAllListeners();
            c.sfxSlider.onValueChanged.AddListener(v => SleepBugAudio.I?.SetSfxVolume(v));
        }

        // 正式设置：不提供重置 / 再看引导（仅 SleepBugDebugHud）
        c.resetButton = null;
        c.resetLabel = null;
        c.guideButton = null;
        c.guideLabel = null;
    }

    /// <summary>旧 Prefab 没有资料区时运行时补建节点，并把原有滑杆/About 整体下移。</summary>
    static void EnsureProfileSection(SettingsContentView c)
    {
        if (c == null) return;
        if (c.profileSection == null)
        {
            var existing = c.transform.Find("ProfileSection");
            if (existing != null)
            {
                var view = existing.GetComponent<ProfileSectionView>();
                if (view != null) c.profileSection = view;
            }
        }
        if (c.profileSection != null) return;

        c.profileSection = ProfileSectionView.Create(c.GetComponent<RectTransform>());
        float delta = UiSlices.D(ProfileSectionView.SectionHeightDesign);
        for (int i = 0; i < c.transform.childCount; i++)
        {
            var ch = c.transform.GetChild(i);
            if (ch == null || ch == c.profileSection.transform) continue;
            if (!ch.gameObject.activeSelf) continue;
            var rt = ch as RectTransform;
            if (rt == null) continue;
            var p = rt.anchoredPosition;
            rt.anchoredPosition = new Vector2(p.x, p.y - delta);
        }
    }

    void WireProfileSection(SettingsContentView c)
    {
        if (c == null || c.profileSection == null) return;
        var s = c.profileSection;

        _profile = ProfileServer.LoadCachedProfile();
        RefreshProfileView(c);

        if (s.modifyButton != null)
        {
            UiButtonPressSound.Attach(s.modifyButton, PressSoundKind.Ui);
            s.modifyButton.onClick.RemoveAllListeners();
            s.modifyButton.onClick.AddListener(OnModifyNicknameClicked);
        }
        if (s.copyButton != null)
        {
            UiButtonPressSound.Attach(s.copyButton, PressSoundKind.Ui);
            s.copyButton.onClick.RemoveAllListeners();
            s.copyButton.onClick.AddListener(OnCopyUidClicked);
        }
        if (s.cancelButton != null)
        {
            UiButtonPressSound.Attach(s.cancelButton, PressSoundKind.Ui);
            s.cancelButton.onClick.RemoveAllListeners();
            s.cancelButton.onClick.AddListener(OnCancelEditClicked);
        }
        s.HideEditStrip();
        s.SetFeedback("", false);
    }

    void RefreshProfileView(SettingsContentView c)
    {
        if (c == null || c.profileSection == null) return;
        c.profileSection.RefreshDisplay(_profile.nickname, _profile.uid, _profile.remaining);
    }

    void RefreshProfileFromServer()
    {
        int token = _pageToken;
        ProfileServer.FetchProfile(res =>
        {
            if (token != _pageToken) return;
            _profile = res;
            _profileFetched = true;
            if (_content != null) RefreshProfileView(_content);
        });
    }

    void OnModifyNicknameClicked()
    {
        if (_content == null || _content.profileSection == null) return;
        if (_submitting) return;
        BeginNicknameEdit(_content.profileSection);
    }

    void BeginNicknameEdit(ProfileSectionView section)
    {
        if (section == null) return;
        string initial;
        if (section.IsEditing)
        {
            initial = section.EditValue;
        }
        else
        {
            string normalized, error;
            initial = ProfileServer.ValidateNickname(_profile.nickname, out normalized, out error) ? normalized : "";
        }

        bool started = SleepBugNativeUi.ShowTextKeyboard(initial, SleepBugNativeUi.KeyboardMaxLength,
            OnKeyboardInput, OnKeyboardConfirm, OnKeyboardCancel);
        if (!started)
        {
            Debug.Log("[SettingsPanel] native keyboard unavailable in current platform");
            section.SetFeedback("当前环境不支持修改昵称", true);
            return;
        }
        _editing = true;
        section.ShowEditStrip(initial);
        section.SetFeedback("", false);
    }

    void OnKeyboardInput(string value)
    {
        if (!_editing) return;
        if (_content == null || _content.profileSection == null) return;
        _content.profileSection.SetEditValue(value);
    }

    void OnKeyboardConfirm(string value)
    {
        if (!_editing) return;
        _editing = false;
        if (_content == null || _content.profileSection == null) return;
        _content.profileSection.SetEditValue(value);
        SubmitNickname(value);
    }

    void OnKeyboardCancel(string value)
    {
        _editing = false;
        if (_content == null || _content.profileSection == null) return;
        _content.profileSection.HideEditStrip();
    }

    void OnCancelEditClicked()
    {
        _editing = false;
        SleepBugNativeUi.CancelKeyboard();
        if (_content != null && _content.profileSection != null)
            _content.profileSection.HideEditStrip();
    }

    void SubmitNickname(string raw)
    {
        if (_content == null || _content.profileSection == null) return;
        if (_submitting) return;

        string normalized, error;
        if (!ProfileServer.ValidateNickname(raw, out normalized, out error))
        {
            _content.profileSection.SetFeedback(error, true);
            return;
        }

        _submitting = true;
        _content.profileSection.SetFeedback("保存中…", false);
        int token = _pageToken;
        ProfileServer.SubmitNickname(normalized, res =>
        {
            if (token != _pageToken) return;
            _submitting = false;
            if (_content == null || _content.profileSection == null) return;
            HandleSubmitResult(res);
        });
    }

    void HandleSubmitResult(ProfileServer.NicknameSubmitResult res)
    {
        if (_content == null || _content.profileSection == null) return;
        var section = _content.profileSection;

        if (res.ok)
        {
            string nick = !string.IsNullOrEmpty(res.nickname) ? res.nickname : _profile.nickname;
            _profile = new ProfileServer.ProfileResult
            {
                ok = true,
                uid = res.uid,
                nickname = nick,
                lastNicknameAt = res.lastNicknameAt,
                remaining = res.remaining,
                weekResetAt = res.weekResetAt,
            };
            RefreshProfileView(_content);
            section.HideEditStrip();
            section.SetFeedback(res.changed ? "昵称已更新" : "昵称未修改", false);
            return;
        }

        if (res.code == "weekly_limit")
        {
            _profile.remaining = 0;
            if (!string.IsNullOrEmpty(res.uid)) _profile.uid = res.uid;
            if (res.weekResetAt > 0) _profile.weekResetAt = res.weekResetAt;
            RefreshProfileView(_content);
            section.HideEditStrip();
            section.SetFeedback("本周昵称已修改，下周一起可再改", false);
            return;
        }

        if (res.code == "invalid_nickname")
        {
            string msg = string.IsNullOrEmpty(res.message) ? "昵称需为 2~12 个字符" : res.message;
            section.SetFeedback(msg, true);
            return;
        }

        string failMsg = string.IsNullOrEmpty(res.message) ? "保存失败，请稍后重试" : res.message;
        section.SetFeedback(failMsg, true);
    }

    void OnCopyUidClicked()
    {
        if (_content == null || _content.profileSection == null) return;
        string uid = ProfileServer.DisplayUid(_profile.uid);
        SleepBugNativeUi.SetClipboard(uid, ok =>
        {
            if (_content == null || _content.profileSection == null) return;
            _content.profileSection.SetFeedback(ok ? "UID 已复制" : "复制失败，请重试", !ok);
        });
    }

    /// <summary>旧 Prefab / 运行时补挂的「重置进度」一律藏掉。</summary>
    static void HideLegacyResetButton(SettingsContentView c)
    {
        if (c == null) return;
        if (c.resetButton != null)
            c.resetButton.gameObject.SetActive(false);
        HideChildNamed(c.transform, "ResetProgress");
    }

    /// <summary>旧 Prefab / 运行时补挂的「再看引导」一律藏掉。</summary>
    static void HideLegacyGuideButton(SettingsContentView c)
    {
        if (c == null) return;
        if (c.guideButton != null)
            c.guideButton.gameObject.SetActive(false);
        HideChildNamed(c.transform, "ReplayGuide");
    }

    static void HideChildNamed(Transform t, string name)
    {
        if (t == null || string.IsNullOrEmpty(name)) return;
        for (int i = 0; i < t.childCount; i++)
        {
            var ch = t.GetChild(i);
            if (ch != null && ch.name == name)
                ch.gameObject.SetActive(false);
        }
    }

    /// <summary>旧 Prefab 里可能还有静音/深夜行，运行时藏掉。</summary>
    static void HideLegacySwitchRows(SettingsContentView c)
    {
        HideSwitchRow(c.muteTrack);
        HideSwitchRow(c.nightTrack);
        // 按名再扫一遍（字段未绑定时）
        var t = c.transform;
        for (int i = 0; i < t.childCount; i++)
        {
            var ch = t.GetChild(i);
            if (ch.name.StartsWith("Sw_静音") || ch.name.StartsWith("Sw_深夜")
                || ch.name == "Sw_静音" || ch.name == "Sw_深夜静默")
                ch.gameObject.SetActive(false);
        }
    }

    static void HideSwitchRow(Image track)
    {
        if (track == null) return;
        var row = track.transform.parent;
        if (row != null) row.gameObject.SetActive(false);
        else track.gameObject.SetActive(false);
    }

    /// <summary>已有 Core+UiGlowBarStyle 则只 Apply 颜色；否则升级结构（兼容旧 Prefab）。</summary>
    static void EnsureSliderVisual(Slider slider)
    {
        if (slider == null) return;
        bool baked = slider.fillRect != null
                     && slider.fillRect.Find("Core") != null
                     && slider.GetComponent<UiGlowBarStyle>() != null;
        if (baked)
        {
            var style = slider.GetComponent<UiGlowBarStyle>();
            style.Apply();
        }
        else
        {
            UiGlowBar.ApplyToSlider(slider);
        }
        EnsureSliderHitArea(slider);
    }

    /// <summary>设置页滑杆整根都可点/可拖；透明命中层不改变视觉。</summary>
    static void EnsureSliderHitArea(Slider slider)
    {
        if (slider == null) return;
        var img = slider.GetComponent<Image>();
        if (img == null) img = slider.gameObject.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.type = Image.Type.Simple;
        img.color = new Color(1f, 1f, 1f, 0f);
        img.preserveAspect = false;
        img.raycastTarget = true;
    }

    void RefreshFromAudio()
    {
        var audio = SleepBugAudio.I;
        if (_content == null) return;
        if (_content.masterSlider != null)
            _content.masterSlider.SetValueWithoutNotify(audio != null ? audio.Master : 1f);
        if (_content.bgmSlider != null)
            _content.bgmSlider.SetValueWithoutNotify(audio != null ? audio.BgmVolume : 0.55f);
        if (_content.sfxSlider != null)
            _content.sfxSlider.SetValueWithoutNotify(audio != null ? audio.SfxVolume : 0.7f);
    }

    void RefreshFooterDrops()
    {
        var trash = Object.FindObjectOfType<TrashSpawner>();
        int n = trash != null ? trash.WaterDrops : 0;
        UiModalHost.RefreshFooterDrops(n);
    }

    static float AddSliderRow(RectTransform parent, float y, string label, out Slider slider)
    {
        var row = new GameObject("Row_" + label);
        row.transform.SetParent(parent, false);
        var rt = row.AddComponent<RectTransform>();
        UiSlices.Anchor(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, y), UiSlices.Ds(340f, 64f));

        MakeLabel(rt, "L", label, 16, FontStyle.Normal, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(UiSlices.D(8f), -UiSlices.D(2f)), UiSlices.Ds(120f, 28f))
            .color = new Color(0.72f, 0.83f, 0.89f, 1f);

        // 设置页滑杆根加高到 D(38)：整条可点区域更厚，便于手指点中。
        slider = MakeSlider(rt, new Vector2(UiSlices.D(8f), -UiSlices.D(32f)), UiSlices.Ds(310f, 38f));
        return y - UiSlices.D(78f);
    }

    static Text MakeLabel(Transform parent, string name, string text, int designSize, FontStyle style,
        TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor.x < 0.1f ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 1f);
        if (Mathf.Approximately(anchor.y, 0.5f)) rt.pivot = new Vector2(0f, 0.5f);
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

    static Slider MakeSlider(Transform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject("Slider");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var track = UiGlowBar.BuildTrack(go.transform, "Track");
        var trt = track.rectTransform;
        trt.anchorMin = new Vector2(0f, 0.46f);
        trt.anchorMax = new Vector2(1f, 0.54f);
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        var fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(go.transform, false);
        var far = fillArea.AddComponent<RectTransform>();
        far.anchorMin = new Vector2(0f, 0.46f);
        far.anchorMax = new Vector2(1f, 0.54f);
        far.offsetMin = new Vector2(4f, 0f);
        far.offsetMax = new Vector2(-4f, 0f);

        var fill = UiGlowBar.BuildHorizontalFill(fillArea.transform, "Fill");

        var handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(go.transform, false);
        var har = handleArea.AddComponent<RectTransform>();
        // 仅设置页放大旋钮；不改 UiGlowBar.DefaultKnobDesign 这一全局常量。
        const float knobDesign = 22f;
        float knob = UiSlices.D(knobDesign);
        har.anchorMin = new Vector2(0f, 0.5f);
        har.anchorMax = new Vector2(1f, 0.5f);
        har.pivot = new Vector2(0.5f, 0.5f);
        har.sizeDelta = new Vector2(-knob, knob);
        har.anchoredPosition = Vector2.zero;

        var handle = UiGlowBar.CreateKnob(handleArea.transform, "Handle", knobDesign);
        handle.raycastTarget = true;
        var hr = handle.rectTransform;

        var slider = go.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = hr;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        UiGlowBar.BindHorizontal(go, track, fill, handle);
        EnsureSliderHitArea(slider);
        return slider;
    }
}
