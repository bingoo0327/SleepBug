using UnityEngine;
using UnityEngine.UI;

/// <summary>设置页 Content 引用（挂在 UiModalShell.contentRoot 下）。
/// mute/night 字段仅兼容旧 Prefab，运行时会隐藏。</summary>
public class SettingsContentView : MonoBehaviour
{
    public Slider masterSlider;
    public Slider bgmSlider;
    public Slider sfxSlider;
    public Image muteTrack;
    public RectTransform muteKnob;
    public Image nightTrack;
    public RectTransform nightKnob;
    public Text aboutText;
    /// <summary>兼容旧 Prefab；正式设置会隐藏。</summary>
    public Button resetButton;
    public Text resetLabel;
    /// <summary>兼容旧 Prefab；正式设置会隐藏。</summary>
    public Button guideButton;
    public Text guideLabel;
    /// <summary>顶部个人资料区块（昵称 + UID）；旧 Prefab 无此引用时运行时补建。</summary>
    public ProfileSectionView profileSection;

    [Header("划杆样式（可选，一般在各 Slider 上的 UiGlowBarStyle）")]
    public UiGlowBarStyle masterBarStyle;
    public UiGlowBarStyle bgmBarStyle;
    public UiGlowBarStyle sfxBarStyle;
}
