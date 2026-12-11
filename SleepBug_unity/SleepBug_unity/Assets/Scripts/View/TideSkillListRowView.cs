using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 技能库列表行。布局只在 Prefab 里调；运行时只填图标 / 文案 / 升级点击。
/// Prefab：<c>Resources/UI/Prefabs/TideSkillListRow</c>
/// </summary>
public class TideSkillListRowView : MonoBehaviour
{
    public RectTransform root;
    public Image icon;
    public Text nameText;
    public Text descText;
    public GameObject fullRoot;
    public Text fullText;
    public GameObject upgradeRoot;
    public Button upgradeButton;
    public Image upgradeHit;
    public Text costText;

    /// <summary>整行透明热区（运行时补挂，盖住整栏可点）。</summary>
    Button _rowButton;
    Image _rowHit;

    static readonly Color NameCol = new Color(0.91f, 0.957f, 1f, 0.92f);
    static readonly Color DescCol = new Color(0.72f, 0.83f, 0.89f, 0.88f);
    static readonly Color FullCol = new Color(0.5f, 0.9f, 1f, 0.9f);
    static readonly Color CostCol = new Color(0.8f, 0.95f, 1f, 0.92f);
    /// <summary>水滴不足时费用用红色。</summary>
    static readonly Color CostShortageCol = new Color(1f, 0.42f, 0.45f, 0.95f);

    public void Bind(string title, string desc, Sprite iconSp, bool maxed, int cost, int drops, System.Action onUpgrade)
    {
        if (root == null)
            root = transform as RectTransform;

        if (nameText != null)
        {
            nameText.text = title ?? "";
            nameText.color = NameCol;
        }
        if (descText != null)
        {
            descText.text = desc ?? "";
            descText.color = DescCol;
        }
        if (icon != null)
        {
            icon.sprite = iconSp != null ? iconSp : UiSlices.White();
            icon.preserveAspect = true;
            icon.color = Color.white;
            icon.gameObject.SetActive(iconSp != null);
        }

        if (fullRoot != null) fullRoot.SetActive(maxed);
        if (upgradeRoot != null) upgradeRoot.SetActive(!maxed);

        // 右边费用区只展示，点击改由整行热区承接
        if (upgradeHit != null)
            upgradeHit.raycastTarget = false;
        if (upgradeButton != null)
        {
            upgradeButton.onClick.RemoveAllListeners();
            upgradeButton.interactable = false;
        }

        EnsureFullRowHit();

        if (maxed)
        {
            if (fullText != null)
            {
                fullText.text = "满级";
                fullText.color = FullCol;
            }
            if (_rowButton != null)
            {
                _rowButton.onClick.RemoveAllListeners();
                _rowButton.interactable = false;
            }
            if (_rowHit != null)
                _rowHit.raycastTarget = false;
            return;
        }

        if (costText != null)
        {
            costText.text = cost + " 水滴";
            costText.color = drops >= cost ? CostCol : CostShortageCol;
        }

        if (_rowButton != null)
        {
            _rowButton.onClick.RemoveAllListeners();
            bool can = onUpgrade != null;
            _rowButton.interactable = can;
            if (_rowHit != null)
                _rowHit.raycastTarget = can;
            if (can)
            {
                _rowButton.onClick.AddListener(() =>
                {
                    onUpgrade();
                });
            }
        }
    }

    /// <summary>在行根上铺满透明 Button，整栏可点打开升级确认。</summary>
    void EnsureFullRowHit()
    {
        if (root == null) return;

        if (_rowHit == null)
        {
            var existing = root.Find("RowHit");
            if (existing != null)
            {
                _rowHit = existing.GetComponent<Image>();
                _rowButton = existing.GetComponent<Button>();
            }
        }

        if (_rowHit == null)
        {
            var go = new GameObject("RowHit");
            go.transform.SetParent(root, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            _rowHit = go.AddComponent<Image>();
            _rowHit.sprite = UiSlices.White();
            _rowHit.color = new Color(1f, 1f, 1f, 0f);
            _rowButton = go.AddComponent<Button>();
            _rowButton.transition = Selectable.Transition.None;
            _rowButton.targetGraphic = _rowHit;
        }

        // 盖在最上层，整行接收点击；费用字仍可见（透明 Image）
        _rowHit.transform.SetAsLastSibling();
        _rowHit.raycastTarget = true;
        if (_rowButton != null)
        {
            _rowButton.targetGraphic = _rowHit;
            UiButtonPressSound.Attach(_rowButton, PressSoundKind.Ui);
        }
    }
}
