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
