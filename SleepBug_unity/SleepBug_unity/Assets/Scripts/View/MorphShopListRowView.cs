using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 图鉴列表行（生物 / 事件共用）。
/// 生物行：图标 + 操作；事件行：无图标，名称 + 可折合描述 + 遇见次数，行高随内容。
/// </summary>
public class MorphShopListRowView : MonoBehaviour
{
    public RectTransform root;
    public Image iconBg;
    public Image iconFace;
    public Text nameText;
    public Text descText;
    public Text statusText;
    public Button actionButton;
    public Image actionHit;
    public Text actionLabel;
    public GameObject actionRoot;
    public GameObject statusRoot;

    /// <summary>面板按视口高动态算出的单行高（设计值兜底 D(88)）；SpawnRow 出实例后写入。</summary>
    public float dynamicRowHeight;

    // 行内紧凑尺寸（设计像素），与 MorphShopPanel.BuildListRowHierarchy / ApplyRowLayout 同步
    const float FallbackRowHeightDesign = 88f;
    const float IconSizeDesign = 56f;
    const float IconCenterXDesign = 36f;
    const float TextLeftDesign = 72f;
    const float NameHeightDesign = 22f;
    const float NameFontDesign = 16f;
    const float DescHeightDesign = 28f;
    const float DescFontDesign = 12f;
    const float StatusWidthDesign = 90f;
    const float StatusHeightDesign = 24f;
    const float StatusRightInsetDesign = 12f;
    const float ActionWidthDesign = 66f;
    const float ActionHeightDesign = 32f;
    const float EventLeftDesign = 14f;
    const float EventNameTopDesign = 6f;
    const float EventDescTopDesign = 28f; // EventNameTop 6 + NameHeight 22
    const float EventDescBottomPadDesign = 6f;
    const float BioNameWidthDesign = 152f;
    const float BioDescWidthDesign = 152f;
    const float EventNameWidthDesign = 194f;

    [Header("Holo icon wobble")]
    public float wobbleAmp = 15f;    // 正负 15 度
    public float wobbleHz = 0.11f;   // 每秒约 0.11 个来回，慢

    RectTransform _wobbleRt;
    float _wobblePhase;

    LayoutElement _layout;
    Button _rowButton;
    Image _rowHit;
    string _fullDesc = "";
    bool _revealed;
    bool _expanded;
    bool _foldable;
    bool _isEvent;
    System.Action _onHeightChanged;

    /// <summary>折叠时最多显示的汉字约数（超过则显示「展开」）。</summary>
    const int CollapseMaxChars = 36;

    /// <summary>事件行描述字距（相对字号 em）。0.10em ≈ 12px 字号下 1.2px；调大更疏。</summary>
    const float DescTrackingEm = 0.10f;

    /// <summary>事件行描述行距乘数。1 = 标准行距；1.3 ≈ 两行上下间距加大 30%。</summary>
    const float DescLineSpacing = 1.3f;

    static readonly Color NameOn = new Color(0.91f, 0.957f, 1f, 0.92f);
    static readonly Color NameOff = new Color(0.45f, 0.5f, 0.55f, 0.75f);
    static readonly Color DescOn = new Color(0.72f, 0.83f, 0.89f, 0.88f);
    static readonly Color DescOff = new Color(0.4f, 0.45f, 0.5f, 0.7f);
    static readonly Color StatusOn = new Color(0.55f, 0.88f, 1f, 0.9f);
    static readonly Color StatusOff = new Color(0.4f, 0.45f, 0.5f, 0.7f);
    static readonly Color ActionEquipped = new Color(0.55f, 0.93f, 1f, 1f);      // 使用中：亮青蓝
    static readonly Color ActionOn       = new Color(0.98f, 0.99f, 1f, 0.96f);   // 可装备：白
    static readonly Color ActionOff      = new Color(0.52f, 0.56f, 0.62f, 0.55f); // 未解锁：灰

    public void BindBio(string title, string desc, Sprite icon, bool revealed,
        string actionLabelText, bool actionInteractable, bool equipped, System.Action onClick)
    {
        // 行复用兜底：生物行不加字距，销毁事件行残留的字距组件
        var spacingFx = descText != null ? descText.GetComponent<SurfaceWonderLetterSpacing>() : null;
        if (spacingFx != null) Destroy(spacingFx);

        _isEvent = false;
        _foldable = false;
        _expanded = false;
        _onHeightChanged = null;
        ClearRowClick();

        SetIconVisible(true);
        ApplyBioLayout();
        ApplyCommon(title, desc ?? "", icon, revealed);
        SetRowHeight(ResolveBaseRowHeight());

        if (statusRoot != null) statusRoot.SetActive(false);
        if (actionRoot != null) actionRoot.SetActive(true);

        if (actionLabel != null)
        {
            actionLabel.text = actionLabelText ?? "";
            actionLabel.color = equipped ? ActionEquipped
                : (actionInteractable ? ActionOn : ActionOff);
        }

        if (actionHit != null)
            actionHit.raycastTarget = actionInteractable;

        if (actionButton != null)
        {
            UiButtonPressSound.Attach(actionButton, PressSoundKind.Ui);
            actionButton.onClick.RemoveAllListeners();
            actionButton.interactable = actionInteractable;
            if (actionInteractable && onClick != null)
            {
                actionButton.onClick.AddListener(() =>
                {
                    onClick();
                });
            }
        }
    }

    /// <summary>生物行图标改为幻彩闪卡：白线稿当 alpha 遮罩，颜色由材质驱动。</summary>
    public void ApplyHoloIcon(string formId, bool revealed)
    {
        if (iconFace == null) return;
        var mat = SleepBugShaders.CodexHolo(formId);
        if (mat == null) return;                 // 取不到就保留原 Sprite 兜底
        iconFace.sprite = UiSlices.White();      // quad 用 1x1 白图，纹理由 _MaskTex 提供
        iconFace.preserveAspect = false;
        iconFace.material = mat;
        iconFace.color = revealed ? Color.white : new Color(0.86f, 0.90f, 0.96f, 1f);
        iconFace.raycastTarget = false;
    }

    /// <summary>
    /// 事件图鉴行：无图标；长描述点按折合/展开。
    /// </summary>
    public void BindEvent(string title, string desc, bool revealed, string status,
        System.Action onHeightChanged = null)
    {
        _isEvent = true;
        _revealed = revealed;
        _fullDesc = desc ?? "";
        _expanded = false;
        _onHeightChanged = onHeightChanged;

        if (actionButton != null)
        {
            actionButton.onClick.RemoveAllListeners();
            actionButton.interactable = false;
        }
        if (actionRoot != null) actionRoot.SetActive(false);
        if (statusRoot != null) statusRoot.SetActive(true);

        SetIconVisible(false);
        ApplyEventLayout();

        if (nameText != null)
        {
            nameText.text = title ?? "";
            nameText.color = revealed ? NameOn : NameOff;
        }

        if (statusText != null)
        {
            statusText.text = status ?? "";
            statusText.color = revealed ? StatusOn : StatusOff;
        }

        _foldable = revealed && NeedsFold(_fullDesc);
        RefreshEventDesc();
        WireRowClick();
    }

    public void BindItem(string title, string desc, Sprite icon, bool revealed, string status)
    {
        BindEvent(title, desc, revealed, status, null);
    }

    void RefreshEventDesc()
    {
        if (descText == null) return;

        string body;
        if (!_revealed)
        {
            body = string.IsNullOrEmpty(_fullDesc) ? "尚未遇见" : _fullDesc;
            descText.color = DescOff;
        }
        else if (_foldable && !_expanded)
        {
            body = Truncate(_fullDesc, CollapseMaxChars) + "  展开 ›";
            descText.color = DescOn;
        }
        else if (_foldable && _expanded)
        {
            body = _fullDesc + "\n‹ 收起";
            descText.color = DescOn;
        }
        else
        {
            body = _fullDesc;
            descText.color = DescOn;
        }

        descText.supportRichText = false;
        descText.horizontalOverflow = HorizontalWrapMode.Wrap;
        descText.verticalOverflow = VerticalWrapMode.Overflow;
        descText.alignment = TextAnchor.UpperLeft;
        descText.lineSpacing = DescLineSpacing;
        descText.text = body;

        // 左上对齐：逐字右移、不做整行补偿，行首字保持原位
        SurfaceWonderLetterSpacing.Ensure(descText, DescTrackingEm, false);

        float left = UiSlices.D(EventLeftDesign);
        // 右侧让出状态列 D(90) + 间隙 D(12)，描述止步于状态列左侧并自然换行
        float rightInset = UiSlices.D(StatusWidthDesign) + UiSlices.D(StatusRightInsetDesign);
        float rowW = root != null ? root.rect.width : UiSlices.D(310f);
        float descW = Mathf.Max(UiSlices.D(140f), rowW - left - rightInset);

        var descRt = descText.rectTransform;
        descRt.anchorMin = new Vector2(0f, 1f);
        descRt.anchorMax = new Vector2(0f, 1f);
        descRt.pivot = new Vector2(0f, 1f);
        descRt.sizeDelta = new Vector2(descW, 8f);

        // preferredHeight 已按当前字号/换行给出本地位高，勿再除 scaleFactor
        float descH = Mathf.Max(UiSlices.D(DescHeightDesign), descText.preferredHeight + UiSlices.D(2f));
        descRt.sizeDelta = new Vector2(descW, descH);

        // 行高沿用动态行高（兜底 D(88)）；描述较短时把名称+描述整体垂直居中，
        // 描述较长时按内容自适应加高（顶部 28 + 描述 + 底部 6）。
        float contentH = UiSlices.D(EventDescTopDesign) + descH + UiSlices.D(EventDescBottomPadDesign);
        float minRow = ResolveBaseRowHeight();
        float rowH = Mathf.Max(contentH, minRow);
        float topShift = (rowH - contentH) * 0.5f;

        descRt.anchoredPosition = new Vector2(left, -(UiSlices.D(EventDescTopDesign) + topShift));
        if (nameText != null)
            nameText.rectTransform.anchoredPosition = new Vector2(left, -(UiSlices.D(EventNameTopDesign) + topShift));
        SetRowHeight(rowH);
    }

    void ToggleExpand()
    {
        if (!_foldable) return;
        _expanded = !_expanded;
        RefreshEventDesc();
        _onHeightChanged?.Invoke();
    }

    void WireRowClick()
    {
        ClearRowClick();
        if (!_foldable || root == null) return;

        _rowHit = root.GetComponent<Image>();
        if (_rowHit == null)
        {
            _rowHit = root.gameObject.AddComponent<Image>();
            _rowHit.sprite = UiSlices.White();
            _rowHit.color = new Color(1f, 1f, 1f, 0.001f);
        }
        _rowHit.raycastTarget = true;

        _rowButton = root.GetComponent<Button>();
        if (_rowButton == null)
            _rowButton = root.gameObject.AddComponent<Button>();
        _rowButton.transition = Selectable.Transition.None;
        _rowButton.targetGraphic = _rowHit;
        _rowButton.onClick.RemoveAllListeners();
        _rowButton.onClick.AddListener(ToggleExpand);
        _rowButton.interactable = true;
        UiButtonPressSound.Attach(_rowButton, PressSoundKind.Ui);
    }

    void ClearRowClick()
    {
        if (_rowButton != null)
        {
            _rowButton.onClick.RemoveAllListeners();
            _rowButton.interactable = false;
        }
        if (_rowHit != null && !_isEvent)
            _rowHit.raycastTarget = false;
    }

    void SetIconVisible(bool on)
    {
        if (root != null)
        {
            var iconTf = root.Find("Icon");
            if (iconTf != null) iconTf.gameObject.SetActive(on);
        }
        if (iconBg != null)
        {
            iconBg.gameObject.SetActive(on);
            if (!on)
            {
                iconBg.sprite = UiSlices.White();
                iconBg.color = Color.clear;
            }
        }
        if (iconFace != null)
        {
            iconFace.gameObject.SetActive(on);
            if (!on)
            {
                iconFace.sprite = UiSlices.White();
                iconFace.color = Color.clear;
            }
        }
    }

    void Update()
    {
        if (_wobbleRt == null) return;
        if (!_wobbleRt.gameObject.activeInHierarchy) return;
        float t = Time.unscaledTime * wobbleHz * 2f * Mathf.PI + _wobblePhase;
        _wobbleRt.localRotation = Quaternion.Euler(0f, Mathf.Sin(t) * wobbleAmp, 0f);
    }

    float ResolveBaseRowHeight()
    {
        return dynamicRowHeight > 1f ? dynamicRowHeight : UiSlices.D(FallbackRowHeightDesign);
    }

    void ApplyBioLayout()
    {
        // 图标尺寸/位置兜底：prefab 行也要吃到 56 的紧凑尺寸
        if (root != null)
        {
            var iconTf = root.Find("Icon") as RectTransform;
            if (iconTf != null)
            {
                iconTf.anchorMin = new Vector2(0f, 0.5f);
                iconTf.anchorMax = new Vector2(0f, 0.5f);
                iconTf.pivot = new Vector2(0.5f, 0.5f);
                iconTf.anchoredPosition = new Vector2(UiSlices.D(IconCenterXDesign), 0f);
                iconTf.sizeDelta = UiSlices.Ds(IconSizeDesign, IconSizeDesign);

                // prefab 里 Face 固定尺寸，这里强制拉伸铺满 Icon，遮罩才会画在 56 的 quad 上
                var faceTf = iconTf.Find("Face") as RectTransform;
                if (faceTf != null)
                {
                    faceTf.anchorMin = Vector2.zero;
                    faceTf.anchorMax = Vector2.one;
                    faceTf.offsetMin = Vector2.zero;
                    faceTf.offsetMax = Vector2.zero;
                }
            }

            _wobbleRt = iconTf;
            _wobblePhase = (root != null ? Mathf.Abs(root.GetSiblingIndex()) : 0) * 0.9f;
        }

        float left = UiSlices.D(TextLeftDesign);
        float rowH = ResolveBaseRowHeight();
        float textBlockH = UiSlices.D(NameHeightDesign) + UiSlices.D(DescHeightDesign);
        float textTop = Mathf.Max(UiSlices.D(2f), (rowH - textBlockH) * 0.5f);
        if (nameText != null)
        {
            var rt = nameText.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(left, -textTop);
            rt.sizeDelta = new Vector2(UiSlices.D(BioNameWidthDesign), UiSlices.D(NameHeightDesign));
            nameText.fontSize = Mathf.RoundToInt(UiSlices.D(NameFontDesign));
        }
        if (descText != null)
        {
            descText.horizontalOverflow = HorizontalWrapMode.Wrap;
            descText.verticalOverflow = VerticalWrapMode.Truncate;
            var rt = descText.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(left, -(textTop + UiSlices.D(NameHeightDesign)));
            rt.sizeDelta = new Vector2(UiSlices.D(BioDescWidthDesign), UiSlices.D(DescHeightDesign));
            descText.fontSize = Mathf.RoundToInt(UiSlices.D(DescFontDesign));
        }
        if (statusRoot != null)
        {
            var srt = statusRoot.transform as RectTransform;
            if (srt != null)
            {
                srt.anchorMin = new Vector2(1f, 0.5f);
                srt.anchorMax = new Vector2(1f, 0.5f);
                srt.pivot = new Vector2(1f, 0.5f);
                srt.anchoredPosition = new Vector2(-UiSlices.D(StatusRightInsetDesign), 0f);
                srt.sizeDelta = UiSlices.Ds(StatusWidthDesign, StatusHeightDesign);
            }
        }
        if (statusText != null)
            statusText.rectTransform.sizeDelta = UiSlices.Ds(StatusWidthDesign, StatusHeightDesign);

        // Action 尺寸/字号（prefab 行也保证生效）：宽度铺满名称/描述列右缘到行右缘的 66 设计 px，
        // 13 号字下价格两行（数字 / 水滴）放得下；关闭自动换行，仅按 \n 分行，整体居中。
        if (actionRoot != null)
        {
            var art = actionRoot.transform as RectTransform;
            if (art != null)
            {
                art.anchorMin = new Vector2(1f, 0.5f);
                art.anchorMax = new Vector2(1f, 0.5f);
                art.pivot = new Vector2(1f, 0.5f);
                art.anchoredPosition = Vector2.zero;
                art.sizeDelta = UiSlices.Ds(ActionWidthDesign, ActionHeightDesign);
            }
        }
        if (actionLabel != null)
        {
            actionLabel.fontSize = Mathf.RoundToInt(UiSlices.D(13f));
            actionLabel.alignment = TextAnchor.MiddleCenter;
            actionLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            actionLabel.verticalOverflow = VerticalWrapMode.Overflow;
            var lrt = actionLabel.rectTransform;
            lrt.anchorMin = new Vector2(0.5f, 0.5f);
            lrt.anchorMax = new Vector2(0.5f, 0.5f);
            lrt.pivot = new Vector2(0.5f, 0.5f);
            lrt.anchoredPosition = Vector2.zero;
            lrt.sizeDelta = UiSlices.Ds(ActionWidthDesign, ActionHeightDesign);
        }

        // 分隔线居中收窄
        if (root != null)
        {
            var div = root.Find("Divider");
            if (div != null)
            {
                var drt = div as RectTransform;
                if (drt != null) drt.sizeDelta = new Vector2(UiSlices.D(290f), drt.sizeDelta.y);
            }
        }
    }

    void ApplyEventLayout()
    {
        float left = UiSlices.D(EventLeftDesign);
        if (nameText != null)
        {
            var rt = nameText.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(left, -UiSlices.D(EventNameTopDesign));
            // 名称列与描述列同宽，止步于右侧状态列之前
            rt.sizeDelta = new Vector2(UiSlices.D(EventNameWidthDesign), UiSlices.D(NameHeightDesign));
            nameText.fontSize = Mathf.RoundToInt(UiSlices.D(NameFontDesign));
        }
        if (descText != null)
            descText.fontSize = Mathf.RoundToInt(UiSlices.D(DescFontDesign));
        if (statusRoot != null)
        {
            var srt = statusRoot.transform as RectTransform;
            if (srt != null)
            {
                // 右侧状态在整行内垂直居中（与右侧按钮同口径）
                srt.anchorMin = new Vector2(1f, 0.5f);
                srt.anchorMax = new Vector2(1f, 0.5f);
                srt.pivot = new Vector2(1f, 0.5f);
                srt.anchoredPosition = new Vector2(-UiSlices.D(StatusRightInsetDesign), 0f);
                srt.sizeDelta = UiSlices.Ds(StatusWidthDesign, StatusHeightDesign);
            }
        }
        if (statusText != null)
        {
            statusText.alignment = TextAnchor.MiddleRight;
            statusText.fontSize = Mathf.RoundToInt(UiSlices.D(DescFontDesign));
            statusText.rectTransform.sizeDelta = UiSlices.Ds(StatusWidthDesign, StatusHeightDesign);
        }
    }

    void ApplyCommon(string title, string desc, Sprite icon, bool revealed)
    {
        if (nameText != null)
        {
            nameText.text = title ?? "";
            nameText.color = revealed ? NameOn : NameOff;
        }
        if (descText != null)
        {
            descText.text = desc ?? "";
            descText.color = revealed ? DescOn : DescOff;
        }
        if (iconFace != null && iconFace.gameObject.activeInHierarchy)
        {
            iconFace.sprite = icon != null ? icon : UiSlices.White();
            iconFace.preserveAspect = true;
            iconFace.color = revealed
                ? Color.white
                : new Color(0.55f, 0.6f, 0.65f, 0.85f);
        }
    }

    void SetRowHeight(float h)
    {
        if (root == null) root = transform as RectTransform;
        if (root == null) return;

        if (_layout == null)
            _layout = root.GetComponent<LayoutElement>();
        if (_layout == null)
            _layout = root.gameObject.AddComponent<LayoutElement>();

        float w = UiSlices.D(310f);
        _layout.minWidth = w;
        _layout.preferredWidth = w;
        _layout.minHeight = h;
        _layout.preferredHeight = h;
        _layout.flexibleWidth = 0f;
        _layout.flexibleHeight = 0f;
        _layout.ignoreLayout = false;

        root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, w);
        root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, h);
    }

    static bool NeedsFold(string s)
    {
        if (string.IsNullOrEmpty(s)) return false;
        return s.Length > CollapseMaxChars || s.IndexOf('\n') >= 0;
    }

    static string Truncate(string s, int maxChars)
    {
        if (string.IsNullOrEmpty(s) || s.Length <= maxChars) return s ?? "";
        return s.Substring(0, maxChars) + "…";
    }
}
