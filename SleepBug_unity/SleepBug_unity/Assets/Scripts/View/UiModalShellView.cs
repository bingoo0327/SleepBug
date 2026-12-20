using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 五屏共用模态外框引用表（返回 / 标题花边 / Tab / Content / 底栏水滴）。
/// Prefab：Resources/UI/Prefabs/UiModalShell —— 复用外框；各屏中间内容是独立 *Content Prefab。
/// 标题两侧花边用 <c>S_OrnTitle</c>（勿用 S_OrnDepth）。
/// </summary>
public class UiModalShellView : MonoBehaviour
{
    [Header("根")]
    public Canvas canvas;
    public CanvasGroup canvasGroup;
    public Button dimButton;

    [Header("顶栏")]
    public Button backButton;
    public Text backLabel;
    public Text titleText;
    /// <summary>页签标题旁图标（技能库等）；可空。</summary>
    public Image titleIcon;
    /// <summary>可选：整条标题 Prefab 实例（图标+字），优先于散落的 titleText/titleIcon。</summary>
    public ModalTitleBarView titleBar;
    public RectTransform titleOrnLeft;
    public RectTransform titleOrnRight;

    [Header("Tab（可关）")]
    public GameObject tabBar;
    public Button tab0Button;
    public Button tab1Button;
    public Text tab0Label;
    public Text tab1Label;
    /// <summary>旧：单条共享下划线（已废弃，运行时改挂在各 Tab 字下）。</summary>
    public RectTransform tabUnderline;
    /// <summary>「生物图鉴」字下花纹线；仅选中时显示。</summary>
    public RectTransform tab0Underline;
    /// <summary>「事件图鉴」字下花纹线；仅选中时显示。</summary>
    public RectTransform tab1Underline;

    [Header("内容槽 · 各屏 Content 挂这里")]
    public RectTransform contentRoot;

    [Header("内容槽留白（设计稿像素；运行时按是否有 Tab/底栏选用）")]
    [Tooltip("无 Tab 时 Content 顶边距")]
    public float contentTopDesign = 78f;
    [Tooltip("有 Tab 时 Content 顶边距")]
    public float contentTopWithTabsDesign = 100f;
    [Tooltip("无底栏时 Content 底边距")]
    public float contentBottomDesign = 100f;
    [Tooltip("有底栏时：底栏中心 Y（设计稿），用于推算 Content 底边")]
    public float footerCenterYDesign = 780f;
    [Tooltip("左右边距")]
    public float contentPadXDesign = 24f;

    [Header("底栏水滴（可关）")]
    public GameObject footer;
    public RectTransform footerDropIcon;
    public DropIconAnim footerDropAnim;
    public Text footerDropText;

    /// <summary>共用弹窗遮罩色：近黑深海冷调 + alpha 0.95，压住背景 3D 角色与装饰且保留一点深海氛围。</summary>
    public static readonly Color DimTone = new Color(0.5f / 255f, 2f / 255f, 5f / 255f, 0.95f);

    /// <summary>仅覆写 Dim 背景 Image 的颜色/透明度，不触碰其它弹窗外框逻辑。</summary>
    public void ApplyDimTone()
    {
        if (dimButton == null) return;
        var dimImg = dimButton.targetGraphic as Image;
        if (dimImg == null) dimImg = dimButton.GetComponent<Image>();
        if (dimImg != null) dimImg.color = DimTone;
    }
}
