using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 潮涌井 Content 引用（挂在 <see cref="UiModalShell"/> 的 contentRoot 下）。
/// 仅潮井中间内容；共用外框是 UiModalShell，不是本 Prefab。
/// 根节点须锁 Content 槽尺寸（菜单：校准潮涌井 Content 根尺寸）；勿整屏拉伸。
/// 调位置也可：SleepBug → 打开潮涌井编辑 Prefab（Shell+Content）。
/// </summary>
public class TideWellContentView : MonoBehaviour
{
    public RectTransform wellIcon;
    public Text bodyText;
    public Text staminaText;
    /// <summary>已停用（旧广告图标），保留字段仅为兼容。</summary>
    public RectTransform adIcon;
    /// <summary>非满体力时 stamina 下方的恢复倒计时（纯文本，不再可点）。</summary>
    public Text regenText;
    /// <summary>（看广告恢复1点体力）文字按钮，13 号粗体纯白。</summary>
    public Text adHint;
    /// <summary>adHint 的透明点击热区。</summary>
    public Button adHintButton;
    /// <summary>旧版绑在倒计时上的按钮，已停用，保留字段为 null。</summary>
    public Button staminaButton;
    public Text hintText;
    public Button playButton;
    public Text playLabel;
    public Button skillsButton;
    public Text skillsLabel;
}
