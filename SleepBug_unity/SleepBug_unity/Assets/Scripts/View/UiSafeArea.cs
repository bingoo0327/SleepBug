using UnityEngine;

/// <summary>
/// 全屏 Canvas 根安全区适配。
///
/// 读取 <see cref="Screen.safeArea"/>，把挂载节点的 RectTransform 裁到安全区内：
///   · 根 Canvas 没有父 RectTransform，stretch 锚点会解析成 0 尺寸（实测 rect 0 宽 / 负高），
///     所以根 Canvas 用 Unity 的驱动写法：单点锚 + pivot 居中 + 尺寸（参考单位）/ 中心（屏幕像素）；
///   · 普通子容器仍走全屏 stretch + 安全区内缩 offset；
///   · 只调整挂载节点自身矩形，不缩放子内容、不改子级锚点与布局；
///   · safeArea 为全屏（无刘海 / 无圆角）时归到整屏尺寸，不改变现状；
///   · OnEnable、Rect 尺寸变化、屏幕像素 / 安全区 / 缩放系数变化时刷新。
///
/// 挂载：各 ScreenSpaceOverlay 运行时 Canvas 根节点（构建后 AddComponent，
/// Prefab 路径用 <see cref="Ensure"/> 保证挂上）。
/// </summary>
[DisallowMultipleComponent]
public class UiSafeArea : MonoBehaviour
{
    RectTransform _rt;
    Canvas _canvas;
    Rect _lastSafeArea;
    int _lastW, _lastH;
    float _lastScale;
    bool _applying;

    /// <summary>确保节点上挂有安全区组件（Prefab 根与代码构建根共用）。</summary>
    public static UiSafeArea Ensure(GameObject root)
    {
        if (root == null) return null;
        var area = root.GetComponent<UiSafeArea>();
        if (area == null) area = root.AddComponent<UiSafeArea>();
        return area;
    }

    /// <summary>
    /// 把 RectTransform 归一化为整屏。
    ///
    /// 根 Canvas 是 Unity 驱动的矩形，没有父 RectTransform，不能直接写 stretch 锚点
    /// （会按空父矩形解析成 0×0 / 负高）；此时用根画布驱动写法：单点锚、pivot 居中、
    /// sizeDelta = 屏幕像素 / scaleFactor、anchoredPosition = 屏幕中心像素。
    /// 普通子节点（有父 RectTransform）才用 stretch + offset 归零。
    /// </summary>
    public static void StretchFull(RectTransform rt)
    {
        if (rt == null) return;

        var canvas = rt.GetComponent<Canvas>();
        if (canvas != null && canvas.isRootCanvas)
        {
            float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            SetRect(rt,
                Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f),
                new Vector2(Screen.width / scale, Screen.height / scale),
                new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            return;
        }

        SetRect(rt,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
    }

    /// <summary>
    /// 把安全区根下的全屏铺底节点（Dim / Bg / HitFull 等）外扩到物理屏幕。
    ///
    /// 根 Canvas 缩到安全区后，只铺满父矩形的背景/遮罩会在刘海与 Home Indicator
    /// 一侧露出未遮罩条。这里按根矩形相对屏幕的留白比例，把子节点锚点扩到屏幕外
    /// （锚点可超出 0..1，比例与 CanvasScaler 缩放无关），只用于全屏铺底节点。
    /// </summary>
    public static void StretchToScreen(RectTransform rt)
    {
        if (rt == null) return;

        var canvas = rt.GetComponentInParent<Canvas>();
        var rootRt = canvas != null && canvas.rootCanvas != null
            ? canvas.rootCanvas.transform as RectTransform
            : null;
        if (rootRt == null) return;

        var corners = new Vector3[4];
        rootRt.GetWorldCorners(corners); // 0=左下 1=左上 2=右上 3=右下（Overlay 下为屏幕像素）
        float worldW = corners[2].x - corners[0].x;
        float worldH = corners[2].y - corners[0].y;
        if (worldW <= 0.01f || worldH <= 0.01f) return;

        float left   = corners[0].x / worldW;
        float bottom = corners[0].y / worldH;
        float right  = (Screen.width  - corners[2].x) / worldW;
        float top    = (Screen.height - corners[2].y) / worldH;

        rt.anchorMin = new Vector2(-left, -bottom);
        rt.anchorMax = new Vector2(1f + right, 1f + top);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    void OnEnable()
    {
        Cache();
        Apply();
    }

    void OnRectTransformDimensionsChange()
    {
        // Apply 自身会改矩形，避免二次进入递归刷新
        if (!_applying && isActiveAndEnabled) Apply();
    }

    void Update()
    {
        Cache();
        // 部分机型旋转 / 分屏不一定触发尺寸回调；缩放系数晚于 OnEnable 就绪时也要补刷。
        float scale = _canvas != null ? _canvas.scaleFactor : 0f;
        if (Screen.width != _lastW || Screen.height != _lastH ||
            Screen.safeArea != _lastSafeArea || !Mathf.Approximately(scale, _lastScale))
            Apply();
    }

    void Cache()
    {
        if (_rt == null) _rt = transform as RectTransform;
        if (_canvas == null) _canvas = GetComponent<Canvas>();
    }

    void Apply()
    {
        Cache();
        if (_rt == null || Screen.width <= 0 || Screen.height <= 0) return;
        if (_applying) return;

        _applying = true;
        try
        {
            _lastW = Screen.width;
            _lastH = Screen.height;
            Rect safe = Screen.safeArea;
            _lastSafeArea = safe;

            float scale = _canvas != null && _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
            _lastScale = _canvas != null ? _canvas.scaleFactor : 0f;

            // 根 Canvas：无父 RectTransform，用单点锚 + 显式尺寸/中心裁到安全区。
            // 尺寸走参考单位（像素 / scaleFactor），中心走屏幕像素（Unity 根画布驱动口径）。
            if (_canvas != null && _canvas.isRootCanvas)
            {
                SetRect(_rt,
                    Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f),
                    new Vector2(safe.width / scale, safe.height / scale),
                    new Vector2(safe.xMin + safe.width * 0.5f,
                                safe.yMin + safe.height * 0.5f));
                return;
            }

            // 普通子容器：归一化全屏 stretch，再写安全区内缩 offset。
            StretchFull(_rt);

            Vector2 full = new Vector2(Screen.width / scale, Screen.height / scale);

            // safeArea 相对全屏的归一化边距（左 / 下 / 右 / 上）。
            float left   = safe.xMin / Screen.width;
            float bottom = safe.yMin / Screen.height;
            float right  = 1f - safe.xMax / Screen.width;
            float top    = 1f - safe.yMax / Screen.height;

            if (left <= 0f && bottom <= 0f && right <= 0f && top <= 0f)
            {
                // 全屏安全区：StretchFull 已把 offset 归零，避免浮点误差留下 1px 缝隙。
                return;
            }

            SetOffsets(_rt,
                new Vector2(left * full.x, bottom * full.y),
                new Vector2(-right * full.x, -top * full.y));
        }
        finally
        {
            _applying = false;
        }
    }

    /// <summary>写入矩形；值未变化时跳过，避免无谓的 Rect 变化回调。</summary>
    static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 sizeDelta, Vector2 anchoredPosition)
    {
        if (rt.anchorMin != anchorMin) rt.anchorMin = anchorMin;
        if (rt.anchorMax != anchorMax) rt.anchorMax = anchorMax;
        if (rt.pivot != pivot) rt.pivot = pivot;
        if (rt.sizeDelta != sizeDelta) rt.sizeDelta = sizeDelta;
        if (rt.anchoredPosition != anchoredPosition) rt.anchoredPosition = anchoredPosition;
    }

    static void SetOffsets(RectTransform rt, Vector2 min, Vector2 max)
    {
        if (rt.offsetMin != min) rt.offsetMin = min;
        if (rt.offsetMax != max) rt.offsetMax = max;
    }
}
