using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 到达提示 UI（深度带 / 破水面 / 离线等共用）。
/// Prefab：<c>Resources/UI/Prefabs/SurfaceWonder</c> —— 同一动画，只换文案。
/// </summary>
public class SurfaceWonderView : MonoBehaviour
{
    public const string PrefabResource = "UI/Prefabs/SurfaceWonder";
    public const string PlayState = "Play";

    /// <summary>
    /// 描述正文的字距（相对字号 em），标题不加。0.12em ≈ 设计 18px 字号下 2.2px。
    /// 调大更疏、调小更密；只改正文，不动字号/颜色/对齐/文案。
    /// </summary>
    public const float BodyTrackingEm = 0.12f;

    /// <summary>
    /// 描述正文行距乘数（1 = 标准行距）。1.25 ≈ 行距 +25%；标题不加。
    /// 只改正文，不动字号/颜色/对齐/文案/字距。
    /// </summary>
    public const float BodyLineSpacing = 1.25f;

    public CanvasGroup group;
    public Animator animator;
    public Text titleText;
    public Text bodyText;
    /// <summary>暗化遮罩图（SurfaceWonder 按条目改透明度；奇观用更轻的值）。</summary>
    public Image dimImage;

    public void ApplyCopy(string title, string body)
    {
        if (titleText != null) titleText.text = title ?? "";
        if (bodyText != null) bodyText.text = body ?? "";
    }

    /// <summary>从头播一次 Play 状态；无 Animator 时返回 false。</summary>
    public bool TryPlayAnimator()
    {
        if (animator == null || animator.runtimeAnimatorController == null)
            return false;
        animator.enabled = true;
        animator.Rebind();
        animator.Update(0f);
        animator.Play(PlayState, 0, 0f);
        animator.Update(0f);
        return true;
    }

    public float AnimatorLengthOr(float fallback)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
            return fallback;
        var clips = animator.runtimeAnimatorController.animationClips;
        if (clips == null || clips.Length == 0) return fallback;
        float max = 0f;
        for (int i = 0; i < clips.Length; i++)
            if (clips[i] != null) max = Mathf.Max(max, clips[i].length);
        return max > 0.05f ? max : fallback;
    }

    public static GameObject CreateHierarchyForPrefab()
    {
        var view = BuildCode(null);
        var go = view.gameObject;
        go.name = "SurfaceWonder";
        return go;
    }

    public static SurfaceWonderView BuildCode(Transform parent)
    {
        var root = new GameObject("SurfaceWonder");
        if (parent != null) root.transform.SetParent(parent, false);

        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = UiSlices.RefRes;
        scaler.matchWidthOrHeight = 1f;   // 高度优先：纵向按屏高缩放，iPad 竖屏不裁上下
        root.AddComponent<GraphicRaycaster>();
        root.AddComponent<UiSafeArea>();

        var group = root.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        group.alpha = 0f;

        var rt = root.GetComponent<RectTransform>();
        if (rt == null) rt = root.AddComponent<RectTransform>();
        UiSafeArea.StretchFull(rt);

        var dim = new GameObject("Dim");
        dim.transform.SetParent(root.transform, false);
        var dimRt = dim.AddComponent<RectTransform>();
        dimRt.anchorMin = Vector2.zero;
        dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero;
        dimRt.offsetMax = Vector2.zero;
        var dimImg = dim.AddComponent<Image>();
        dimImg.sprite = UiSlices.White();
        dimImg.color = new Color(0.02f, 0.08f, 0.12f, 0.35f);
        dimImg.raycastTarget = false;
        UiSafeArea.StretchToScreen(dimRt);

        var title = MakeLabel(root.transform, "Title", "奇迹", 36, FontStyle.Bold,
            new Vector2(0f, UiSlices.D(40f)), UiSlices.Ds(520f, 56f));
        title.color = new Color(1f, 0.92f, 0.55f, 1f);

        if (UiSlices.Has(UiSlices.OrnTitle))
        {
            var ornL = UiSlices.NewImage(root.transform, "OrnL", UiSlices.OrnTitle, false);
            ornL.color = new Color(1f, 1f, 1f, 0.55f);
            ornL.preserveAspect = true;
            // 中心枢轴 + 镜像：左右与标题等距（边缘枢轴镜像会让右侧偏心 → 视觉发歪）
            UiSlices.Anchor(ornL.rectTransform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-UiSlices.D(135f), UiSlices.D(40f)), UiSlices.Ds(90f, 48f));

            var ornR = UiSlices.NewImage(root.transform, "OrnR", UiSlices.OrnTitle, false);
            ornR.color = new Color(1f, 1f, 1f, 0.55f);
            ornR.preserveAspect = true;
            UiSlices.Anchor(ornR.rectTransform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(UiSlices.D(135f), UiSlices.D(40f)), UiSlices.Ds(90f, 48f));
            ornR.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        }

        var body = MakeLabel(root.transform, "Body", "", 18, FontStyle.Normal,
            new Vector2(0f, UiSlices.D(-30f)), UiSlices.Ds(480f, 90f));
        body.color = new Color(0.85f, 0.93f, 1f, 0.95f);

        var anim = root.AddComponent<Animator>();

        var view = root.AddComponent<SurfaceWonderView>();
        view.group = group;
        view.animator = anim;
        view.titleText = title;
        view.bodyText = body;
        view.dimImage = dimImg;
        return view;
    }

    static Text MakeLabel(Transform parent, string name, string text, int size, FontStyle style,
        Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        var t = go.AddComponent<Text>();
        if (style == FontStyle.Bold && DepthHUD.UiFontBold != null)
        {
            t.font = DepthHUD.UiFontBold;
            t.fontStyle = FontStyle.Normal;
        }
        else
        {
            t.font = DepthHUD.UiFont != null
                ? DepthHUD.UiFont
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontStyle = style;
        }
        t.fontSize = Mathf.RoundToInt(UiSlices.D(size));
        t.alignment = TextAnchor.MiddleCenter;
        t.color = Color.white;
        t.text = text;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}

/// <summary>
/// legacy Text 的字距补丁（项目用 UnityEngine.UI.Text，没有原生字距属性）。
/// 项目字体 XiaolaiSC 不含 U+2009/U+200A 窄空格，且正文行宽已贴近 Body 框（再插空格会多断行），
/// 因此改为网格层逐字平移：只挪顶点、不改 text 字符串 → 自动换行与居中都不受影响。
/// 每行内第 k 个字右移 k*spacing，整行再左移总量的一半，行中心保持不变。
/// 换行判定：字块左边界比上一个更靠左（MiddleCenter 下新行首字必然 < 上一行末字左边界）。
/// </summary>
[RequireComponent(typeof(Text))]
public class SurfaceWonderLetterSpacing : BaseMeshEffect
{
    /// <summary>字距（相对字号 em）。0 = 不处理。</summary>
    public float trackingEm = SurfaceWonderView.BodyTrackingEm;

    /// <summary>
    /// true（默认）= 原居中补偿：整行左移半量，行中心不变，供 MiddleCenter 正文使用。
    /// false = 左上对齐模式：不做整行补偿，行首字保持原位，逐字仅右移。
    /// </summary>
    public bool centerAlign = true;

    /// <summary>幂等地挂到正文上；标题传入 null 即可。单参版保持居中补偿行为。</summary>
    public static void Ensure(Text body)
    {
        Ensure(body, SurfaceWonderView.BodyTrackingEm, true);
    }

    /// <summary>幂等地挂到正文上，并设置字距与对齐补偿模式。</summary>
    public static void Ensure(Text body, float trackingEm, bool centerAlign)
    {
        if (body == null) return;
        var fx = body.GetComponent<SurfaceWonderLetterSpacing>();
        if (fx == null)
            fx = body.gameObject.AddComponent<SurfaceWonderLetterSpacing>();
        fx.trackingEm = trackingEm;
        fx.centerAlign = centerAlign;
    }

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || trackingEm <= 0f) return;
        int quadCount = vh.currentVertCount / 4;   // Text 每字一个 quad（空格/换行不产生 quad）
        if (quadCount < 2) return;

        var text = GetComponent<Text>();
        if (text == null || text.fontSize <= 0) return;
        float spacing = text.fontSize * trackingEm; // 顶点与 fontSize 同为 canvas 单位
        if (spacing < 0.01f) return;

        var quadLeft = new float[quadCount];
        UIVertex vert = default(UIVertex);
        for (int q = 0; q < quadCount; q++)
        {
            float left = float.MaxValue;
            for (int k = 0; k < 4; k++)
            {
                vh.PopulateUIVertex(ref vert, q * 4 + k);
                if (vert.position.x < left) left = vert.position.x;
            }
            quadLeft[q] = left;
        }

        int lineStart = 0;
        for (int q = 1; q <= quadCount; q++)
        {
            bool lineEnd = q == quadCount || quadLeft[q] < quadLeft[q - 1] - 0.01f;
            if (!lineEnd) continue;

            int n = q - lineStart;
            if (n > 1)
            {
                // 居中：补偿前半行累计右移，保持行中心；左上对齐：不补偿，行首字不动
                float shiftAll = centerAlign ? -(n - 1) * spacing * 0.5f : 0f;
                for (int k = 0; k < n; k++)
                {
                    float dx = shiftAll + k * spacing;
                    int i0 = (lineStart + k) * 4;
                    for (int c = 0; c < 4; c++)
                    {
                        vh.PopulateUIVertex(ref vert, i0 + c);
                        vert.position.x += dx;
                        vh.SetUIVertex(vert, i0 + c);
                    }
                }
            }
            lineStart = q;
        }
    }
}
