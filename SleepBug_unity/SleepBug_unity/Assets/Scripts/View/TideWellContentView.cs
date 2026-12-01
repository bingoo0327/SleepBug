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
    /// <summary>体力数值右侧的广告入口图标（运行时补节点；Prefab 没有也不报错）。</summary>
    public RectTransform adIcon;
    /// <summary>非满体力时 stamina 下方的恢复倒计时（纯文本，不再可点）。</summary>
    public Text regenText;
    /// <summary>旧版绑在倒计时上的按钮，已停用，保留字段为 null。</summary>
    public Button staminaButton;
    public Text hintText;
    public Button playButton;
    public Text playLabel;
    public Button skillsButton;
    public Text skillsLabel;
}
