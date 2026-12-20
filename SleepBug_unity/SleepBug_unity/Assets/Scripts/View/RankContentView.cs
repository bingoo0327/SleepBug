using UnityEngine;
using UnityEngine.UI;

/// <summary>深海榜 Content 引用（挂在 UiModalShell.contentRoot 下）。</summary>
public class RankContentView : MonoBehaviour
{
    /// <summary>好友榜最多展示名次（真机开放数据域 / 编辑器 Stub 共用）。</summary>
    public const int RankListMax = 99;

    [Header("标题")]
    public Text subtitleText;
    public Text milestoneText;

    [Header("周期 Tab")]
    public Button dayTab;
    public Button weekTab;
    public Button monthTab;
    public Text dayTabLabel;
    public Text weekTabLabel;
    public Text monthTabLabel;
    public Image dayTabUnderline;
    public Image weekTabUnderline;
    public Image monthTabUnderline;

    [Header("指标 Tab")]
    public Button depthTab;
    public Button dropTab;
    public Button cleanupTab;
    public Button tideTab;
    public Text depthTabLabel;
    public Text dropTabLabel;
    public Text cleanupTabLabel;
    public Text tideTabLabel;

    [Header("列表区")]
    public RectTransform listFrame;
    public RawImage openDataRaw;
    public Text listHint;
    public Text loadingText;
    public RectTransform stubRowsParent;
    public ScrollRect scroll;

    [Header("我的卡")]
    public Button myCardButton;
    public Text myTitleText;
    public Text myValueText;
    public Text myRankHint;

    [Header("编辑器 Stub 行")]
    [Tooltip("设计稿像素，运行时 × UiSlices.K")]
    public float stubRowDesignHeight = 64f;
    [Tooltip("行宽设计稿像素；≤0 则拉满父级宽度")]
    public float stubRowDesignWidth = 300f;
}
