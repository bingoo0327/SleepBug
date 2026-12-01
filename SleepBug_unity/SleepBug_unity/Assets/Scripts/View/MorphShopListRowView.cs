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

    static readonly Color NameOn = new Color(0.91f, 0.957f, 1f, 0.92f);
    static readonly Color NameOff = new Color(0.45f, 0.5f, 0.55f, 0.75f);
    static readonly Color DescOn = new Color(0.72f, 0.83f, 0.89f, 0.88f);
    static readonly Color DescOff = new Color(0.4f, 0.45f, 0.5f, 0.7f);
    static readonly Color StatusOn = new Color(0.55f, 0.88f, 1f, 0.9f);
    static readonly Color StatusOff = new Color(0.4f, 0.45f, 0.5f, 0.7f);
    static readonly Color ActionEquipped = new Color(0.5f, 0.9f, 1f, 0.9f);
    static readonly Color ActionOn = new Color(0.8f, 0.95f, 1f, 0.92f);
    static readonly Color ActionOff = new Color(0.55f, 0.62f, 0.68f, 0.55f);

    public void BindBio(string title, string desc, Sprite icon, bool revealed,
        string actionLabelText, bool actionInteractable, bool equipped, System.Action onClick)
    {
        _isEvent = false;
        _foldable = false;
        _expanded = false;
        _onHeightChanged = null;
        ClearRowClick();

        SetIconVisible(true);
        ApplyBioLayout();
        ApplyCommon(title, desc ?? "", icon, revealed);
        SetRowHeight(UiSlices.D(108f));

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
            actionButton.onClick.RemoveAllListeners();
            actionButton.interactable = actionInteractable;
            if (actionInteractable && onClick != null)
            {
                actionButton.onClick.AddListener(() =>
                {
                    SleepBugAudio.I?.Ui();
                    onClick();
                });
            }
        }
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
        descText.text = body;

        float left = UiSlices.D(14f);
        float rightPad = UiSlices.D(14f);
        float descW = Mathf.Max(UiSlices.D(200f),
            (root != null ? root.rect.width : UiSlices.D(310f)) - left - rightPad);
        if (descW < UiSlices.D(200f)) descW = UiSlices.D(280f);

        var descRt = descText.rectTransform;
        descRt.anchorMin = new Vector2(0f, 1f);
        descRt.anchorMax = new Vector2(0f, 1f);
        descRt.pivot = new Vector2(0f, 1f);
        descRt.anchoredPosition = new Vector2(left, -UiSlices.D(42f));
        descRt.sizeDelta = new Vector2(descW, 8f);

        // preferredHeight 已按当前字号/换行给出本地位高，勿再除 scaleFactor
        float descH = Mathf.Max(UiSlices.D(28f), descText.preferredHeight + UiSlices.D(2f));
        descRt.sizeDelta = new Vector2(descW, descH);

        float total = UiSlices.D(42f) + descH + UiSlices.D(16f);
        float minRow = UiSlices.D(84f);
        if (total < minRow) total = minRow;
        SetRowHeight(total);
    }

    void ToggleExpand()
    {
        if (!_foldable) return;
        SleepBugAudio.I?.Ui();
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

    void ApplyBioLayout()
    {
        float left = UiSlices.D(92f);
        if (nameText != null)
        {
            var rt = nameText.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(left, -UiSlices.D(12f));
            rt.sizeDelta = new Vector2(UiSlices.D(120f), UiSlices.D(28f));
        }
        if (descText != null)
        {
            descText.horizontalOverflow = HorizontalWrapMode.Wrap;
            descText.verticalOverflow = VerticalWrapMode.Truncate;
            var rt = descText.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(left, -UiSlices.D(42f));
            rt.sizeDelta = new Vector2(UiSlices.D(118f), UiSlices.D(48f));
        }
        if (statusRoot != null)
        {
            var srt = statusRoot.transform as RectTransform;
            if (srt != null)
            {
                srt.anchorMin = new Vector2(1f, 0.5f);
                srt.anchorMax = new Vector2(1f, 0.5f);
                srt.pivot = new Vector2(1f, 0.5f);
                srt.anchoredPosition = new Vector2(-UiSlices.D(12f), 0f);
                srt.sizeDelta = UiSlices.Ds(100f, 28f);
            }
        }
    }

    void ApplyEventLayout()
    {
        float left = UiSlices.D(14f);
        if (nameText != null)
        {
            var rt = nameText.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(left, -UiSlices.D(10f));
            rt.sizeDelta = new Vector2(UiSlices.D(180f), UiSlices.D(28f));
        }
        if (statusRoot != null)
        {
            var srt = statusRoot.transform as RectTransform;
            if (srt != null)
            {
                srt.anchorMin = new Vector2(1f, 1f);
                srt.anchorMax = new Vector2(1f, 1f);
                srt.pivot = new Vector2(1f, 1f);
                srt.anchoredPosition = new Vector2(-UiSlices.D(12f), -UiSlices.D(10f));
                srt.sizeDelta = UiSlices.Ds(110f, 28f);
            }
        }
        if (statusText != null)
            statusText.alignment = TextAnchor.MiddleRight;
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
