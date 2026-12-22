using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 每日签到面板：与图鉴/技能/设置共用一个 UiModalShell，只切换 SignInContent。
/// 七格 7 天循环；今日可领/已领取/未到/断签可补/补签按钮/本轮领完 文案对齐设计稿 3.3 / 3.4。
/// 补签只走激励视频（SleepBugAd.ReasonSignInMakeup），无分享入口；弹窗可关闭、不自动播放任何音视频。
/// </summary>
public class SignInPanel : MonoBehaviour
{
    public const string PrefabRes = "UI/Prefabs/SignInContent";

    static readonly Color ClaimLabelColor = new Color(0.92f, 0.97f, 1f, 0.96f);
    static readonly Color MakeupLabelColor = new Color(0.72f, 0.86f, 0.94f, 0.85f);
    static readonly Color ButtonDisabledInk = new Color(0.58f, 0.66f, 0.70f, 0.78f);
    const float ButtonDisabledAlpha = 0.35f;

    // 设计稿基准（390×844）纵向排版（相对 Content 槽顶，槽高 642）：
    // 进度文字/进度线 → 七格 4+3 → 状态/反馈 → 按钮/配额 → hint。
    // 全部区块自上而下按 top 锚定排布（hint 不再贴槽底：安全区压缩 Content 高度时底锚会把 hint 顶到按钮带上）。
    const float ProgressTextTop = 8f;
    const float ProgressBarTop = 26f;
    const float CellW = 78f, CellH = 150f, GapX = 8f, GapY = 14f;
    const float Row1Top = 44f;
    const float StatusTop = 434f;
    const float FeedbackTop = StatusTop + 34f;
    // 进度文字 8..24、进度线 26..31、上排格 44..194、下排格 208..358、状态 434..462、反馈 468..500、
    // 按钮 514..568、配额 578..598、hint 608..628（距槽底 14）。
    const float ButtonTop = 514f;
    const float ButtonHeight = 54f;
    const float ButtonCenterFromTop = ButtonTop + ButtonHeight * 0.5f;
    const float QuotaTop = ButtonTop + ButtonHeight + 10f;
    const float HintTop = QuotaTop + 30f;

    // 并排双按钮：132 + 12 + 184 = 328，整体居中于 342 宽内容槽。
    const float ClaimButtonW = 132f;
    const float MakeupButtonW = 184f;
    const float ButtonGap = 12f;
    const float ButtonPairTotal = ClaimButtonW + ButtonGap + MakeupButtonW;
    const float ButtonPairClaimX = -ButtonPairTotal * 0.5f + ClaimButtonW * 0.5f;
    const float ButtonPairMakeupX = ButtonPairTotal * 0.5f - MakeupButtonW * 0.5f;

    static SignInPanel _instance;

    SignInContentView _content;
    string _feedback = "";
    bool _openTracked;

    public static bool IsOpen => UiModalHost.CurrentId == "signin" || UiModalHost.IsPageActive("signin");

    public static void Open()
    {
        EnsureInstance();
        _instance.Show();
    }

    public static void Close()
    {
        if (!IsOpen) return;
        UiModalHost.Back();
    }

    static void EnsureInstance()
    {
        if (_instance != null) return;
        var host = new GameObject("SignInPanelHost");
        DontDestroyOnLoad(host);
        _instance = host.AddComponent<SignInPanel>();
    }

    void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    void Show()
    {
        _feedback = "";
        UiModalHost.Show(new UiModalHost.Page
        {
            Id = "signin",
            Title = "每日签到",
            ShowFooter = false,
            Build = parent =>
            {
                _content = BuildOrLoadContent(parent);
                return _content != null ? _content.gameObject : null;
            },
            OnShown = () =>
            {
                SignInService.Refresh();
                _feedback = "";
                RefreshAll();
                if (!_openTracked)
                {
                    _openTracked = true;
                    int cycleIndex = 0;
                    var save = SleepBugSave.I;
                    if (save != null && save.SignInState != null)
                        cycleIndex = Mathf.Max(0, save.SignInState.cycleIndex);
                    SleepBugTrack.TrackEvent("signin_panel_open", "open", 0, "none", 0, cycleIndex);
                }
            },
            OnHidden = () =>
            {
                _openTracked = false;
                _content = null;
            },
        });
    }

    SignInContentView BuildOrLoadContent(RectTransform parent)
    {
        var prefab = Resources.Load<GameObject>(PrefabRes);
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab, parent, false);
            go.name = "SignInContent";
            UiModalShell.StretchToContentRoot(go.transform as RectTransform);
            var view = go.GetComponent<SignInContentView>();
            if (view != null)
            {
                WireContent(view);
                return view;
            }
        }
        var built = BuildContentCode(parent);
        WireContent(built);
        return built;
    }

    void WireContent(SignInContentView c)
    {
        if (c == null) return;
        if (c.claimButton != null)
        {
            UiButtonPressSound.Attach(c.claimButton, PressSoundKind.Ui);
            c.claimButton.onClick.RemoveAllListeners();
            c.claimButton.onClick.AddListener(OnClaimClicked);
        }
        if (c.makeupButton != null)
        {
            UiButtonPressSound.Attach(c.makeupButton, PressSoundKind.Ui);
            c.makeupButton.onClick.RemoveAllListeners();
            c.makeupButton.onClick.AddListener(OnMakeupClicked);
        }
    }

    /// <summary>供编辑器烘焙 SignInContent Prefab。</summary>
    public static GameObject CreateContentHierarchyForPrefab()
    {
        var host = new GameObject("_SignInContentBake");
        var rt = host.AddComponent<RectTransform>();
        UiModalShell.ApplyContentSlotRoot(rt, showTabs: false, showFooter: false);
        var view = BuildContentCodeStatic(rt);
        var go = view.gameObject;
        go.transform.SetParent(null, false);
        go.name = "SignInContent";
        UiModalShell.ApplyContentSlotRoot(go.transform as RectTransform, showTabs: false, showFooter: false);
        Object.DestroyImmediate(host);
        return go;
    }

    SignInContentView BuildContentCode(RectTransform parent)
    {
        return BuildContentCodeStatic(parent);
    }

    static SignInContentView BuildContentCodeStatic(RectTransform parent)
    {
        var root = new GameObject("SignInContent");
        root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        UiModalShell.StretchToContentRoot(rt);

        var view = root.AddComponent<SignInContentView>();

        // 背景点缀：最先创建，绘制在内容之下
        AddBackgroundDecor(rt);

        // 进度区：七格上方（文字在上，细线在下）
        var progressText = MakeLabel(rt, "ProgressText", "", 11, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -UiSlices.D(ProgressTextTop)),
            UiSlices.Ds(300f, 16f));
        progressText.color = new Color(0.62f, 0.72f, 0.82f, 0.85f);
        view.progressText = progressText;

        view.progressTrack = MakeProgressBar(rt, ProgressBarTop, out var progressFill);
        view.progressFill = progressFill;

        // 七格：上排 4 个（D1–D4），下排 3 个居中（D5–D7）
        const float cellW = CellW, cellH = CellH, gapX = GapX, gapY = GapY;
        float row1Top = Row1Top;
        float row2Top = row1Top + cellH + gapY;
        float row1Total = 4 * cellW + 3 * gapX;
        float row2Total = 3 * cellW + 2 * gapX;
        var cells = new SignInCellView[SignInRewardConfig.CycleDays];
        for (int d = 1; d <= SignInRewardConfig.CycleDays; d++)
        {
            float centerX, topY;
            if (d <= 4)
            {
                centerX = -row1Total * 0.5f + cellW * 0.5f + (d - 1) * (cellW + gapX);
                topY = row1Top;
            }
            else
            {
                int i = d - 5;
                centerX = -row2Total * 0.5f + cellW * 0.5f + i * (cellW + gapX);
                topY = row2Top;
            }
            cells[d - 1] = MakeCell(rt, d, centerX, topY, cellW, cellH);
        }
        view.cells = cells;

        float statusTop = StatusTop;
        var status = MakeLabel(rt, "Status", "", 14, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -UiSlices.D(statusTop)), UiSlices.Ds(320f, 28f));
        status.color = new Color(0.78f, 0.725f, 0.522f, 0.98f);
        view.statusText = status;

        var feedback = MakeLabel(rt, "Feedback", "", 14, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -UiSlices.D(FeedbackTop)), UiSlices.Ds(320f, 32f));
        feedback.color = new Color(0.55f, 0.93f, 1f, 0.95f);
        feedback.lineSpacing = 1f;
        view.feedbackText = feedback;

        float btnY = -UiSlices.D(ButtonCenterFromTop);
        view.claimButton = MakePrimaryButton(rt, "ClaimButton", "领取",
            new Vector2(UiSlices.D(ButtonPairClaimX), btnY),
            UiSlices.Ds(ClaimButtonW, ButtonHeight), out var claimLabel);
        view.claimLabel = claimLabel;

        view.makeupButton = MakeTextButton(rt, "MakeupButton", "看视频补签",
            new Vector2(UiSlices.D(ButtonPairMakeupX), btnY),
            UiSlices.Ds(MakeupButtonW, ButtonHeight), out var makeupLabel);
        view.makeupLabel = makeupLabel;

        var quota = MakeLabel(rt, "MakeupQuota", "", 10, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -UiSlices.D(QuotaTop)), UiSlices.Ds(240f, 20f));
        quota.color = new Color(0.54f, 0.66f, 0.72f, 0.6f);
        view.makeupQuotaText = quota;

        var hint = MakeLabel(rt, "Hint", "奖励每天 0 点刷新", 10, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -UiSlices.D(HintTop)), UiSlices.Ds(260f, 20f));
        hint.color = new Color(0.54f, 0.66f, 0.72f, 0.6f);
        view.hintText = hint;

        return view;
    }

    static void AddBackgroundDecor(RectTransform parent)
    {
        // 背景装饰小圆点已移除，保留空方法以维持调用点。
    }

    static Image MakeProgressBar(RectTransform parent, float top, out Image fill)
    {
        // 与启动加载页同一套 UiGlowBar 构建链：扁平 Track + 渐变 Fill(Core) + 隐藏 Knob，渐变贴图由 UiGlowBarStyle 烘焙。
        var track = UiGlowBar.BuildTrack(parent, "BarTrack", new Color(0.45f, 0.52f, 0.62f, 0.4f));
        var trackRt = track.rectTransform;
        UiSlices.Anchor(trackRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -UiSlices.D(top)), UiSlices.Ds(240f, 5f));
        track.raycastTarget = false;

        fill = UiGlowBar.BuildHorizontalFill(track.transform, "BarFill", stretch: false);
        fill.raycastTarget = false;
        var fillRt = fill.rectTransform;
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(0f, 1f);
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;

        var knob = UiGlowBar.CreateKnob(track.transform, "BarKnob", 10f);
        var knobRt = knob.rectTransform;
        knobRt.anchorMin = knobRt.anchorMax = new Vector2(0f, 0.5f);
        knobRt.pivot = new Vector2(0.5f, 0.5f);
        knobRt.anchoredPosition = Vector2.zero;
        knob.raycastTarget = false;
        knob.gameObject.SetActive(false);

        UiGlowBar.BindHorizontal(track.gameObject, track, fill, knob);

        fill.gameObject.SetActive(false);
        return track;
    }

    static SignInCellView MakeCell(RectTransform parent, int day, float centerX, float topY,
        float designW, float designH)
    {
        var go = new GameObject("Cell_D" + day);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        UiSlices.Anchor(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(UiSlices.D(centerX), -UiSlices.D(topY)),
            UiSlices.Ds(designW, designH));

        // 底板：七格统一细框（S_CardSel Sliced），颜色/alpha 由 SignInCellView 按状态分档写入。
        var plate = UiSlices.NewImage(rt, "Plate", UiSlices.CardSel, true);
        plate.type = Image.Type.Sliced;
        plate.color = new Color(0.62f, 0.72f, 0.82f, 0.12f);
        Stretch(plate.rectTransform);
        plate.raycastTarget = false;

        // 格内五行（CellH=150）：Day 8..24、Divider 30..31.5、Glow 22..98、Icon 36..84、
        // Reward 92..126（高 34，两行不裁切）、State 130..146、底 4。
        var glow = UiSlices.NewImage(rt, "Glow", UiSlices.GlowSoft, false);
        var glowRt = glow.rectTransform;
        UiSlices.Anchor(glowRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -UiSlices.D(60f)), UiSlices.Ds(76f, 76f));
        glow.color = new Color(0.55f, 0.85f, 0.95f, 0.34f);
        glow.preserveAspect = true;
        glow.raycastTarget = false;
        glow.gameObject.SetActive(day == 7);

        // 标号下方短分隔线：宽 36、高 1.5、浅青 alpha 0.25，占设计 y 30..31.5。
        var divider = UiOpenStyle.AddFlatPlate(rt, "Divider", new Color(0.55f, 0.85f, 1f, 0.25f));
        UiSlices.Anchor(divider.rectTransform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -UiSlices.D(30.75f)), UiSlices.Ds(36f, 1.5f));
        divider.raycastTarget = false;

        // 图标区 48×48 铺满格内图标位（y 36..84）：皮肤格由 Holo 材质 quad 铺满，水滴/占位为 Sprite。
        var icon = UiSlices.NewImage(rt, "Icon", SignInCellView.IconDropRes, false);
        var iconRt = icon.rectTransform;
        UiSlices.Anchor(iconRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -UiSlices.D(60f)), UiSlices.Ds(48f, 48f));
        icon.color = Color.white;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        var dayT = MakeLabel(rt, "Day", "第" + day + "天", 10, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -UiSlices.D(8f)), UiSlices.Ds(designW - 8f, 16f));
        dayT.color = new Color(0.78f, 0.725f, 0.522f, 1f);

        var rewardT = MakeLabel(rt, "Reward", SignInRewardConfig.CellLabelFor(day), 11,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -UiSlices.D(92f)),
            UiSlices.Ds(designW - 6f, 34f));
        rewardT.color = new Color(0.91f, 0.957f, 1f, 0.95f);
        rewardT.horizontalOverflow = HorizontalWrapMode.Wrap;
        rewardT.lineSpacing = 1f;

        var stateT = MakeLabel(rt, "State", "", 9, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0f, UiSlices.D(4f)), UiSlices.Ds(designW - 6f, 16f));
        stateT.color = new Color(0.62f, 0.72f, 0.82f, 0.55f);

        var cell = go.AddComponent<SignInCellView>();
        cell.plate = plate;
        cell.glow = glow;
        cell.icon = icon;
        cell.dayText = dayT;
        cell.rewardText = rewardT;
        cell.stateText = stateT;
        return cell;
    }

    static Button MakePrimaryButton(RectTransform parent, string name, string label,
        Vector2 pos, Vector2 size, out Text labelText)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        UiSlices.Anchor(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            pos, size);

        var hit = go.AddComponent<Image>();
        hit.sprite = UiSlices.White();
        hit.color = new Color(1f, 1f, 1f, 0f);
        hit.raycastTarget = true;
        var btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hit;

        var t = MakeLabel(rt, "Label", label, 18, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, size);
        t.color = ClaimLabelColor;
        t.fontStyle = FontStyle.Bold;
        labelText = t;
        return btn;
    }

    static Button MakeTextButton(RectTransform parent, string name, string label,
        Vector2 pos, Vector2 size, out Text labelText)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        UiSlices.Anchor(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            pos, size);

        var hit = go.AddComponent<Image>();
        hit.sprite = UiSlices.White();
        hit.color = new Color(1f, 1f, 1f, 0f);
        hit.raycastTarget = true;
        var btn = go.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hit;

        var t = MakeLabel(rt, "Label", label, 18, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, size);
        t.color = MakeupLabelColor;
        t.fontStyle = FontStyle.Bold;
        labelText = t;
        return btn;
    }

    // ——————————————————— 刷新 ———————————————————

    void RefreshAll()
    {
        if (_content == null) return;
        var save = SleepBugSave.I != null ? SleepBugSave.I : SleepBugSave.Ensure();
        var snap = SignInService.GetSnapshot(save);

        int cycle = Mathf.Max(1, snap.CycleIndex);
        if (_content.cells != null)
        {
            for (int i = 0; i < _content.cells.Length && i < SignInRewardConfig.CycleDays; i++)
            {
                var cell = _content.cells[i];
                if (cell == null) continue;
                int day = i + 1;
                bool claimed = (snap.ClaimedMask & (1 << i)) != 0;
                bool isToday = snap.TodayDayIndex == day;
                bool isMissed = snap.TodayDayIndex > day && !claimed;
                string rewardLabel = SignInRewardConfig.CellLabelFor(day, cycle);
                var tier = SignInRewardConfig.ResolveTier(day, cycle);
                SignInRewardType rewardType = tier != null ? tier.Type : SignInRewardType.Drops;
                string formId = tier != null ? (tier.FormId ?? "") : "";
                SignInCellView.CellState style;
                string state;
                if (claimed)
                {
                    style = SignInCellView.CellState.Claimed;
                    state = "已领取";
                }
                else if (isToday)
                {
                    style = SignInCellView.CellState.Today;
                    state = "今日";
                }
                else if (isMissed)
                {
                    style = SignInCellView.CellState.Missed;
                    state = snap.CanMakeup ? "断签可补" : "已漏签";
                }
                else
                {
                    style = SignInCellView.CellState.Locked;
                    state = "明天再来";
                }
                cell.Bind(day, rewardLabel, state, style, rewardType, formId);
            }
        }

        if (_content.progressText != null)
            _content.progressText.text = BuildProgressText(snap);
        if (_content.statusText != null)
            _content.statusText.text = BuildStatusText(snap);
        if (_content.feedbackText != null)
            _content.feedbackText.text = _feedback ?? "";

        if (_content.progressFill != null)
        {
            int mask = snap.ClaimedMask & 0x7F;
            int claimed = 0;
            for (int b = 0; b < SignInRewardConfig.CycleDays; b++)
                if ((mask & (1 << b)) != 0) claimed++;
            float progress = Mathf.Clamp01(claimed / (float)SignInRewardConfig.CycleDays);
            var fillRt = _content.progressFill.rectTransform;
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(progress, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            _content.progressFill.gameObject.SetActive(progress > 0f);
        }

        bool showClaim = snap.CanClaimToday;
        bool showMakeup = snap.CanMakeup;
        if (_content.claimButton != null) _content.claimButton.gameObject.SetActive(showClaim);
        if (_content.makeupButton != null) _content.makeupButton.gameObject.SetActive(showMakeup);
        SetButtonEnabled(_content.claimButton, _content.claimLabel, ClaimLabelColor, showClaim);
        SetButtonEnabled(_content.makeupButton, _content.makeupLabel, MakeupLabelColor, showMakeup);
        LayoutButtons(showClaim, showMakeup);

        if (_content.makeupQuotaText != null)
        {
            _content.makeupQuotaText.text = "本轮补签 " + snap.MakeupUsed + "/" + snap.MakeupMax;
            _content.makeupQuotaText.gameObject.SetActive(snap.Broken || snap.MakeupUsed > 0);
        }
    }

    static void SetButtonEnabled(Button btn, Text label, Color enabledInk, bool enabled)
    {
        if (btn == null) return;
        btn.interactable = enabled;
        var cg = btn.GetComponent<CanvasGroup>();
        if (cg == null && !enabled) cg = btn.gameObject.AddComponent<CanvasGroup>();
        if (cg != null) cg.alpha = enabled ? 1f : ButtonDisabledAlpha;
        if (label != null) label.color = enabled ? enabledInk : ButtonDisabledInk;
    }

    static string BuildProgressText(SignInService.SignInSnapshot snap)
    {
        int cycle = Mathf.Max(1, snap.CycleIndex);
        string text = "连续 " + Mathf.Max(0, snap.ConsecutiveDays) + " 天 · 第 " + cycle + " 轮";
        if (snap.TodayDayIndex >= 1 && snap.TodayDayIndex <= SignInRewardConfig.CycleDays)
            text += " 第 " + snap.TodayDayIndex + " 天";
        return text;
    }

    string BuildStatusText(SignInService.SignInSnapshot snap)
    {
        if (snap.Restricted) return "存档受限，请联系客服";
        if (snap.TimeBlocked) return "时间异常，请校准系统时间后再签到";
        if (snap.CycleComplete) return "本轮已领完，明天开启新的一轮";
        if (snap.Broken) return "";
        if (snap.TodayClaimed) return "";
        if (snap.CanClaimToday) return "";
        return "";
    }

    void LayoutButtons(bool showClaim, bool showMakeup)
    {
        if (_content == null) return;
        float y = -UiSlices.D(ButtonCenterFromTop);
        if (showClaim && _content.claimButton != null && showMakeup && _content.makeupButton != null)
        {
            SetButtonCenterX(_content.claimButton, UiSlices.D(ButtonPairClaimX), y);
            SetButtonCenterX(_content.makeupButton, UiSlices.D(ButtonPairMakeupX), y);
        }
        else
        {
            if (_content.claimButton != null) SetButtonCenterX(_content.claimButton, 0f, y);
            if (_content.makeupButton != null) SetButtonCenterX(_content.makeupButton, 0f, y);
        }
    }

    static void SetButtonCenterX(Button btn, float x, float y)
    {
        if (btn == null) return;
        var rt = btn.transform as RectTransform;
        if (rt == null) return;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
    }

    void OnClaimClicked()
    {
        if (UiModalHost.IsBusy) return;
        var res = SignInService.TryClaimToday(null, System.Guid.NewGuid().ToString("N"));
        if (!res.Success)
        {
            _feedback = string.IsNullOrEmpty(res.Error) ? "领取失败，请稍后再试" : res.Error;
            RefreshAll();
            return;
        }
        _feedback = res.AlreadyClaimed ? "今日已领取" : BuildClaimFeedback(res);
        RefreshAll();
    }

    void OnMakeupClicked()
    {
        if (UiModalHost.IsBusy)
        {
            Debug.Log("[SignIn] OnMakeupClicked ignored: modal-busy");
            return;
        }
        if (SleepBugAd.Busy)
        {
            Debug.Log("[SignIn] OnMakeupClicked ignored: ad-busy reason=" + SleepBugAd.ReasonSignInMakeup);
            _feedback = "广告加载中，请稍后再试";
            RefreshAll();
            return;
        }
        var snap = SignInService.GetSnapshot();
        if (!snap.CanMakeup)
        {
            Debug.Log("[SignIn] OnMakeupClicked rejected: cannot-makeup makeupUsed=" + snap.MakeupUsed +
                      "/" + snap.MakeupMax + " missedDay=" + snap.MissedDayIndex +
                      " restricted=" + snap.Restricted + " timeBlocked=" + snap.TimeBlocked +
                      " broken=" + snap.Broken);
            _feedback = snap.MakeupUsed >= snap.MakeupMax ? "本轮补签次数已用完" : "没有可补签的日期";
            RefreshAll();
            return;
        }
        string beginError;
        string requestId = SignInService.BeginMakeupAttempt(null, out beginError);
        if (string.IsNullOrEmpty(requestId))
        {
            Debug.Log("[SignIn] OnMakeupClicked BeginMakeupAttempt failed: " +
                      (string.IsNullOrEmpty(beginError) ? "unknown" : beginError));
            _feedback = string.IsNullOrEmpty(beginError) ? "补签失败，请稍后再试" : beginError;
            RefreshAll();
            return;
        }
        Debug.Log("[SignIn] OnMakeupClicked start ad reason=" + SleepBugAd.ReasonSignInMakeup +
                  " requestId=" + requestId);
        // 补签只走激励视频；回调票据由广告封装校验并一次性消费，业务侧再校验本次预约。
        SleepBugAd.ShowRewarded(SleepBugAd.ReasonSignInMakeup, (ok, nonce) =>
        {
            Debug.Log("[SignIn] makeup ad callback ok=" + ok + " nonce=" + (nonce ?? "null") +
                      " requestId=" + requestId);
            if (!ok || string.IsNullOrEmpty(nonce))
            {
                SignInService.CancelMakeupAttempt(requestId);
                Debug.Log("[SignIn] makeup cancelled(未看完/无票据) ok=" + ok +
                          " nonce=" + (nonce ?? "null") + " requestId=" + requestId);
                _feedback = "需要看完整支广告才能补签";
                RefreshAll();
                return;
            }
            Debug.Log("[SignIn] TryMakeup begin requestId=" + requestId + " nonce=" + nonce);
            var res = SignInService.TryMakeup(null, requestId);
            Debug.Log("[SignIn] TryMakeup result success=" + res.Success +
                      " alreadyClaimed=" + res.AlreadyClaimed +
                      " newlyGranted=" + res.NewlyGranted +
                      " day=" + res.DayIndex + " cycle=" + res.CycleIndex +
                      " rewardType=" + (res.RewardTypeKey ?? "") +
                      " rewardName=" + (res.RewardName ?? "") +
                      " error=" + (res.Error ?? "") +
                      " requestId=" + requestId);
            if (!res.Success)
            {
                _feedback = string.IsNullOrEmpty(res.Error) ? "补签失败，请稍后再试" : res.Error;
            }
            else
            {
                _feedback = res.AlreadyClaimed ? "今日已领取" : BuildClaimFeedback(res);
            }
            RefreshAll();
        });
    }

    static string BuildClaimFeedback(SignInService.SignInClaimResult res)
    {
        string name = res.RewardName ?? "";
        if (res.RewardType == SignInRewardType.Drops)
            return "收下啦 · " + name + " · 水滴已存入";
        return "收下啦 · " + name;
    }

    void RefreshFooterDrops()
    {
        var trash = Object.FindObjectOfType<TrashSpawner>();
        int n = trash != null ? trash.WaterDrops : 0;
        UiModalHost.RefreshFooterDrops(n);
    }

    static Transform ResolveOverlayParent()
    {
        if (UiModalHost.Shell != null && UiModalHost.Shell.canvas != null)
            return UiModalHost.Shell.canvas.transform;
        var hudGroup = DepthHUD.TryGetRootCanvasGroup();
        if (hudGroup != null)
        {
            var c = hudGroup.GetComponent<Canvas>();
            if (c != null) return c.transform;
        }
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

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Text MakeLabel(Transform parent, string name, string text, int designSize,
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
        t.font = DepthHUD.UiFont != null
            ? DepthHUD.UiFont
            : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontStyle = FontStyle.Normal;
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
