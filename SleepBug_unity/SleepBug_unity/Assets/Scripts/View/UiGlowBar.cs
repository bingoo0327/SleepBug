using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 通用进度条 / 划杆组装：细窄 Track + 锋利渐变 Fill + <c>S_Knob</c>。
/// 渐变色由挂在根节点的 <see cref="UiGlowBarStyle"/> 控制（Prefab Inspector 可调）。
/// </summary>
public static class UiGlowBar
{
    public static readonly Color Track = new Color(0.42f, 0.48f, 0.58f, 0.45f);
    public static readonly Color CoreTint = Color.white;
    public static readonly Color KnobTint = Color.white;
    public const float DefaultKnobDesign = 12f;

    /// <summary>竖向 Fill 根（自下向上涨）。</summary>
    public static Image BuildVerticalFill(Transform track, string name = "Fill")
    {
        var root = MakeRoot(track, name);
        AddCore(root.transform);
        return root;
    }

    /// <summary>
    /// 横向 Fill 根（Slider.fillRect）。
    /// <paramref name="stretch"/> 为 false 时由调用方设锚点/尺寸。
    /// </summary>
    public static Image BuildHorizontalFill(Transform fillArea, string name = "Fill", bool stretch = true)
    {
        var root = MakeRoot(fillArea, name);
        if (stretch) Stretch(root.rectTransform);
        AddCore(root.transform);
        return root;
    }

    public static Image BuildTrack(Transform parent, string name, Color? color = null)
    {
        return UiOpenStyle.AddFlatPlate(parent, name, color ?? Track);
    }

    /// <summary>在轨道根上挂 Style 并刷新渐变（竖条）。</summary>
    public static UiGlowBarStyle BindVertical(GameObject trackRoot, Image track, Image fill, Image knob)
    {
        Image core = null;
        if (fill != null)
        {
            var c = fill.transform.Find("Core");
            if (c != null) core = c.GetComponent<Image>();
        }
        return UiGlowBarStyle.Ensure(trackRoot, true, track, fill, core, knob);
    }

    /// <summary>在划杆根上挂 Style 并刷新渐变（横条）。</summary>
    public static UiGlowBarStyle BindHorizontal(GameObject sliderOrTrackRoot, Image track, Image fill, Image knob)
    {
        Image core = null;
        if (fill != null)
        {
            var c = fill.transform.Find("Core");
            if (c != null) core = c.GetComponent<Image>();
        }
        return UiGlowBarStyle.Ensure(sliderOrTrackRoot, false, track, fill, core, knob);
    }

    public static Image CreateKnob(Transform parent, string name, float designSize = DefaultKnobDesign)
    {
        Image img;
        if (UiSlices.Has(UiSlices.Knob))
            img = UiSlices.NewImage(parent, name, UiSlices.Knob, false);
        else
            img = UiOpenStyle.AddFlatPlate(parent, name, new Color(0.75f, 0.95f, 1f, 1f));
        StyleKnob(img.rectTransform, designSize);
        return img;
    }

    public static Image StyleKnob(RectTransform knob, float designSize = DefaultKnobDesign)
    {
        if (knob == null) return null;
        var img = knob.GetComponent<Image>();
        if (img == null) img = knob.gameObject.AddComponent<Image>();
        if (UiSlices.Has(UiSlices.Knob))
            img.sprite = UiSlices.Get(UiSlices.Knob);
        img.type = Image.Type.Simple;
        img.color = KnobTint;
        img.preserveAspect = true;
        if (designSize > 0f)
            knob.sizeDelta = UiSlices.Ds(designSize, designSize);
        StripChild(knob.parent, knob.name + "Glow");
        return img;
    }

    public static Image UpgradeVerticalFill(Image oldFill)
    {
        if (oldFill == null) return null;
        var core = oldFill.transform.Find("Core");
        if (core != null)
        {
            StripChild(oldFill.transform, "Glow");
            var parent = oldFill.transform.parent;
            if (parent != null)
            {
                var trackImg = parent.GetComponent<Image>();
                var knobT = parent.Find("Marker");
                var knobImg = knobT != null ? knobT.GetComponent<Image>() : null;
                BindVertical(parent.gameObject, trackImg, oldFill, knobImg);
            }
            return oldFill;
        }

        var host = oldFill.transform.parent;
        var frt = oldFill.rectTransform;
        var amin = frt.anchorMin;
        var amax = frt.anchorMax;
        var pivot = frt.pivot;
        var pos = frt.anchoredPosition;
        var offMin = frt.offsetMin;
        var offMax = frt.offsetMax;
        var sd = frt.sizeDelta;
        var name = oldFill.gameObject.name;

        oldFill.gameObject.SetActive(false);
        if (Application.isPlaying) Object.Destroy(oldFill.gameObject);
        else Object.DestroyImmediate(oldFill.gameObject);

        var fill = BuildVerticalFill(host, name);
        var nrt = fill.rectTransform;
        nrt.anchorMin = amin;
        nrt.anchorMax = amax;
        nrt.pivot = pivot;
        nrt.anchoredPosition = pos;
        nrt.offsetMin = offMin;
        nrt.offsetMax = offMax;
        nrt.sizeDelta = sd;

        if (host != null)
        {
            var trackImg = host.GetComponent<Image>();
            var knobT = host.Find("Marker");
            var knobImg = knobT != null ? knobT.GetComponent<Image>() : null;
            BindVertical(host.gameObject, trackImg, fill, knobImg);
        }
        return fill;
    }

    public static void ApplyToSlider(Slider slider, float trackThicknessNorm = 0.12f)
    {
        if (slider == null) return;

        if (slider.fillRect != null && slider.fillRect.Find("Core") != null)
        {
            StripChild(slider.fillRect, "Glow");
            EnsureSliderHandle(slider);
            var trackT = slider.transform.Find("Background") ?? slider.transform.Find("Track");
            var trackImg = trackT != null ? trackT.GetComponent<Image>() : null;
            var fillImg = slider.fillRect.GetComponent<Image>();
            Image knobImg = slider.handleRect != null ? slider.handleRect.GetComponent<Image>() : null;
            BindHorizontal(slider.gameObject, trackImg, fillImg, knobImg);
            return;
        }

        var root = slider.transform as RectTransform;

        var trackTf = root.Find("Background") ?? root.Find("Track");
        Image trackImg2;
        if (trackTf == null)
        {
            trackImg2 = BuildTrack(root, "Track");
            var trt = trackImg2.rectTransform;
            float half = Mathf.Clamp(trackThicknessNorm, 0.05f, 0.35f) * 0.5f;
            trt.anchorMin = new Vector2(0f, 0.5f - half);
            trt.anchorMax = new Vector2(1f, 0.5f + half);
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            trackTf = trackImg2.transform;
        }
        else
        {
            trackImg2 = trackTf.GetComponent<Image>();
            if (trackImg2 != null) trackImg2.color = Track;
            var trt = trackTf as RectTransform;
            if (trt != null)
            {
                float half = Mathf.Clamp(trackThicknessNorm, 0.05f, 0.35f) * 0.5f;
                trt.anchorMin = new Vector2(trt.anchorMin.x, 0.5f - half);
                trt.anchorMax = new Vector2(trt.anchorMax.x, 0.5f + half);
            }
        }

        RectTransform fillAreaT = root.Find("Fill Area") as RectTransform;
        if (fillAreaT == null)
        {
            var fa = new GameObject("Fill Area");
            fa.transform.SetParent(root, false);
            fillAreaT = fa.AddComponent<RectTransform>();
            var trt = trackTf as RectTransform;
            if (trt != null)
            {
                fillAreaT.anchorMin = trt.anchorMin;
                fillAreaT.anchorMax = trt.anchorMax;
            }
            else
            {
                fillAreaT.anchorMin = new Vector2(0f, 0.44f);
                fillAreaT.anchorMax = new Vector2(1f, 0.56f);
            }
            fillAreaT.offsetMin = new Vector2(4f, 0f);
            fillAreaT.offsetMax = new Vector2(-4f, 0f);
        }
        else
        {
            var trt = trackTf as RectTransform;
            if (trt != null)
            {
                fillAreaT.anchorMin = trt.anchorMin;
                fillAreaT.anchorMax = trt.anchorMax;
            }
        }

        for (int i = fillAreaT.childCount - 1; i >= 0; i--)
        {
            var ch = fillAreaT.GetChild(i).gameObject;
            if (Application.isPlaying) Object.Destroy(ch);
            else Object.DestroyImmediate(ch);
        }

        var fill = BuildHorizontalFill(fillAreaT);
        slider.fillRect = fill.rectTransform;
        EnsureSliderHandle(slider);

        Image knob = slider.handleRect != null ? slider.handleRect.GetComponent<Image>() : null;
        BindHorizontal(slider.gameObject, trackImg2, fill, knob);
    }

    public static void EnsureSliderHandle(Slider slider, float designSize = DefaultKnobDesign)
    {
        if (slider == null) return;
        var root = slider.transform as RectTransform;
        RectTransform handleArea = root.Find("Handle Slide Area") as RectTransform;
        if (handleArea == null)
        {
            var ha = new GameObject("Handle Slide Area");
            ha.transform.SetParent(root, false);
            handleArea = ha.AddComponent<RectTransform>();
            float pad = UiSlices.D(designSize);
            handleArea.anchorMin = new Vector2(0f, 0.5f);
            handleArea.anchorMax = new Vector2(1f, 0.5f);
            handleArea.pivot = new Vector2(0.5f, 0.5f);
            handleArea.sizeDelta = new Vector2(-pad, UiSlices.D(designSize));
            handleArea.anchoredPosition = Vector2.zero;
        }

        Image handleImg = null;
        if (slider.handleRect != null)
            handleImg = slider.handleRect.GetComponent<Image>();
        if (handleImg == null)
        {
            var existing = handleArea.Find("Handle");
            if (existing != null) handleImg = existing.GetComponent<Image>();
        }
        if (handleImg == null)
            handleImg = CreateKnob(handleArea, "Handle", designSize);
        else
            StyleKnob(handleImg.rectTransform, designSize);

        handleImg.raycastTarget = true;
        slider.handleRect = handleImg.rectTransform;
        slider.targetGraphic = handleImg;
    }

    static void StripChild(Transform parent, string childName)
    {
        if (parent == null) return;
        var t = parent.Find(childName);
        if (t == null) return;
        if (Application.isPlaying) Object.Destroy(t.gameObject);
        else Object.DestroyImmediate(t.gameObject);
    }

    static Image MakeRoot(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        var img = go.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.color = new Color(1f, 1f, 1f, 0f);
        img.raycastTarget = false;
        return img;
    }

    static void AddCore(Transform parent)
    {
        var go = new GameObject("Core");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        Stretch(rt);
        var img = go.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.type = Image.Type.Simple;
        img.color = CoreTint;
        img.raycastTarget = false;
        img.preserveAspect = false;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
