using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 启动页 Prefab 引用表。在 Prefab 里拖调大小/位置，
/// 运行时由 <see cref="BootstrapCover"/> 绑定点击与淡出逻辑。
/// </summary>
public class BootstrapCoverView : MonoBehaviour
{
    [Header("根")]
    public Canvas canvas;
    public CanvasGroup canvasGroup;
    public Button hitFull;

    [Header("Logo / 标题")]
    public RectTransform logo;
    public Text titleFallback;

    [Header("进入提示")]
    public Text enterHint;
    public RectTransform enterUnderline;

    [Header("适龄")]
    public RectTransform ageBadge;
    public Text ageHint;

    [Header("健康游戏忠告")]
    public Text adviceTitle;
    public Text adviceBody;
    public Text version;
}
