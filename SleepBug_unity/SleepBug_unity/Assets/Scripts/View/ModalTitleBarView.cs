using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 模态页签标题条：图标 + 标题文字。Prefab：<c>Resources/UI/Prefabs/ModalTitleBar</c>。
/// 技能库等页可带图标；无图标页只显示文字。
/// </summary>
public class ModalTitleBarView : MonoBehaviour
{
    public Image icon;
    public Text titleText;

    public void Apply(string title, Sprite iconSprite)
    {
        if (titleText != null)
            titleText.text = title ?? "";
        if (icon != null)
        {
            bool on = iconSprite != null;
            icon.gameObject.SetActive(on);
            if (on)
            {
                icon.sprite = iconSprite;
                icon.preserveAspect = true;
                icon.color = Color.white;
            }
        }
    }
}
