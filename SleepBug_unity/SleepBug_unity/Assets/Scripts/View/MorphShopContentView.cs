using UnityEngine;
using UnityEngine.UI;

/// <summary>图鉴 Content（挂在 UiModalShell.contentRoot；Tab 在 Shell 上）。
/// 列表行布局在 <see cref="MorphShopListRowView"/> Prefab 上调。</summary>
public class MorphShopContentView : MonoBehaviour
{
    public Text hintText;
    public RectTransform listViewport;
    public RectTransform listRoot;
    public ScrollRect scroll;
    [Tooltip("图鉴列表行 Prefab（MorphShopListRow）")]
    public MorphShopListRowView rowPrefab;

    [Header("广告随机试用横幅（Prefab 缺节点时运行时补建）")]
    public RectTransform trialBanner;
    /// <summary>已停用，保留字段仅为兼容。</summary>
    public Image trialIcon;
    public Text trialText;
    /// <summary>试用横幅第二行（看广告获得试用），15 号粗体纯白。</summary>
    public Text trialSubLabel;
    public Button trialButton;
    /// <summary>已停用，保留字段仅为兼容。</summary>
    public Text trialButtonLabel;
}
