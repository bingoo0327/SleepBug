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
}
