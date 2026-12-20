using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 设置：与潮井/技能共用一个 <see cref="UiModalShell"/>，只换 SettingsContent。
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    static SettingsPanel _instance;

    SettingsContentView _content;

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

    public static void Close()
    {
        if (IsOpen) UiModalHost.CloseAll(restoreHud: true);
    }

    void Show()
    {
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
            },
            OnHidden = () =>
            {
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

        float y = -UiSlices.D(8f);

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
