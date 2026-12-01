using UnityEngine;
using UnityEngine.UI;

/// <summary>清理排行榜 Content（挂在 UiModalShell.contentRoot）。
/// 布局（位置/字号/尺寸）只在 Prefab 里调；运行时只填文案与绑定点击。
/// 编辑器 Stub 行：挂在 stubRowsParent 下，ScrollRect 上下滑，最多展示前 30 名。</summary>
public class CleanupRankContentView : MonoBehaviour
{
    /// <summary>好友榜最多展示名次（真机 OpenData / 编辑器 Stub 共用）。</summary>
    public const int RankListMax = 30;

    public Text myTotalText;
    public Text myRankHint;
    public RectTransform listFrame;
    public RawImage openDataRaw;
    public Text listHint;
    public RectTransform stubRowsParent;
    public Button inviteButton;
    public Text inviteLabel;
    public Text footText;

    [Header("编辑器 Stub 行（仅无开放域时）")]
    [Tooltip("设计稿像素，运行时 × UiSlices.K；在 Prefab 上改即可")]
    public float stubRowDesignHeight = 72f;
    [Tooltip("行宽设计稿像素；≤0 则拉满父级宽度")]
    public float stubRowDesignWidth = 300f;
}
