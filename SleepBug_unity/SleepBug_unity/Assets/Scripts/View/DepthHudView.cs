using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 主界面 HUD Prefab 上的引用表。在 Prefab 里拖调 RectTransform / 图标大小后，
/// 运行时由 <see cref="DepthHUD"/> 绑定逻辑（刷新数字、按钮点击）。
/// </summary>
public class DepthHudView : MonoBehaviour
{
    [Header("根")]
    public Canvas canvas;
    public CanvasGroup rootGroup;

    [Header("顶部 · 深度")]
    public Text depthText;
    public RectTransform depthOrn;

    [Header("右侧竖轨")]
    public Image barFill;
    public RectTransform barMarker;
    public Text pctText;
    public Button rankButton;
    public UiGlowBarStyle riseBarStyle;

    [Header("底栏 · 可在 Prefab 里直接拖 RectTransform 调大小/位置")]
    public Button tideButton;
    public RectTransform tideIcon;
    public Text wellStaminaText;
    /// <summary>兼容旧 Prefab；主界面入口不再显示恢复倒计时。</summary>
    public Text wellRegenText;
    public Button dropButton;
    public RectTransform dropIconRect;
    public Text dropsText;
    public DropIconAnim dropIcon;
    public Button gearButton;
    public RectTransform gearIcon;

    [Header("里程碑")]
    public RectTransform milestoneRoot;
    public CanvasGroup milestoneGroup;
    public Text milestoneZone;
    public Text milestoneDesc;
}
