using UnityEngine;
using UnityEngine.UI;

/// <summary>每日签到 Content 引用（挂在 UiModalShell.contentRoot 下）。</summary>
public class SignInContentView : MonoBehaviour
{
    public Text subtitleText;
    public Text statusText;
    public Text feedbackText;
    public Text makeupQuotaText;
    public Text hintText;
    public Text progressText;
    public Image progressTrack;
    public Image progressFill;
    public SignInCellView[] cells;
    public Button claimButton;
    public Text claimLabel;
    public Button makeupButton;
    public Text makeupLabel;
}
