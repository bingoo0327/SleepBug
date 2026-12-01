using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI 水滴图标：静态 <c>S_DropDot</c>；收集时仅放大一下（无白光）。
/// 主 HUD / 模态底栏 / 潮涌得分等共用；收集时 <see cref="NotifyCollect"/> 广播。
/// </summary>
[RequireComponent(typeof(Image))]
public class DropIconAnim : MonoBehaviour
{
    static readonly List<DropIconAnim> Live = new List<DropIconAnim>(8);
    static Sprite SharedDot;
    static bool SharedLoaded;

    const float PunchDur = 0.32f;
    const float PunchScale = 1.65f;

    Image _img;
    Color _baseColor = Color.white;
    float _punchUntil;
    bool _inited;

    void Awake()
    {
        EnsureInit();
    }

    void OnEnable()
    {
        if (!Live.Contains(this)) Live.Add(this);
        EnsureInit();
    }

    void OnDisable()
    {
        Live.Remove(this);
    }

    /// <summary>挂上组件后调用；也可依赖 Awake 自动 Init。</summary>
    public void Init()
    {
        EnsureInit();
    }

    void EnsureInit()
    {
        if (_img == null) _img = GetComponent<Image>();
        EnsureSharedDot();
        if (_img == null) return;
        if (SharedDot != null) _img.sprite = SharedDot;
        _img.preserveAspect = true;
        if (_img.color.a < 0.01f) _img.color = Color.white;
        // 缩放必须以矩形中心为轴；布局若用顶边 pivot，收集放大时会往下偏
        EnsureCenterPivotForScale();
        StripLegacyFlashOverlay();
        if (!_inited)
        {
            _inited = true;
            _baseColor = _img.color;
        }
    }

    /// <summary>
    /// 把 pivot 收到 (0.5,0.5) 并补偿 anchoredPosition，视觉位置不变、缩放居中。
    /// </summary>
    void EnsureCenterPivotForScale()
    {
        var rt = transform as RectTransform;
        if (rt == null) return;
        var target = new Vector2(0.5f, 0.5f);
        if (Mathf.Abs(rt.pivot.x - target.x) < 0.001f
            && Mathf.Abs(rt.pivot.y - target.y) < 0.001f)
            return;
        var size = rt.rect.size;
        if (size.x < 0.01f && size.y < 0.01f)
            size = rt.sizeDelta;
        var delta = target - rt.pivot;
        rt.pivot = target;
        rt.anchoredPosition += new Vector2(delta.x * size.x, delta.y * size.y);
    }

    /// <summary>旧版收集白光节点一律清掉。</summary>
    void StripLegacyFlashOverlay()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var ch = transform.GetChild(i);
            if (ch != null && ch.name == "FlashWhite")
            {
                if (Application.isPlaying) Destroy(ch.gameObject);
                else DestroyImmediate(ch.gameObject);
            }
        }
    }

    static void EnsureSharedDot()
    {
        if (SharedLoaded) return;
        SharedLoaded = true;
        SharedDot = UiSlices.Get(UiSlices.DropDot);
    }

    /// <summary>任意界面收集入账时调用：所有可见水滴图标放大一下。</summary>
    public static void NotifyCollect(bool flash = true)
    {
        for (int i = Live.Count - 1; i >= 0; i--)
        {
            var a = Live[i];
            if (a == null)
            {
                Live.RemoveAt(i);
                continue;
            }
            if (!a.isActiveAndEnabled) continue;
            if (flash) a.PlayCollectPunch();
        }
    }

    /// <summary>兼容旧调用：收集放大反馈。</summary>
    public void PlayCollect()
    {
        PlayCollectPunch();
    }

    /// <summary>收集反馈：仅放大，无白光 overlay。</summary>
    public void FlashWhite()
    {
        PlayCollectPunch();
    }

    void PlayCollectPunch()
    {
        EnsureInit();
        _punchUntil = Time.unscaledTime + PunchDur;
        transform.localScale = Vector3.one * PunchScale;
        if (_img != null)
            _img.color = _baseColor;
    }

    void Update()
    {
        if (_punchUntil <= 0f) return;
        float left = _punchUntil - Time.unscaledTime;
        if (left <= 0f)
        {
            _punchUntil = 0f;
            if (_img != null) _img.color = _baseColor;
            transform.localScale = Vector3.one;
            return;
        }
        float k = left / PunchDur;
        // 前半段保持放大，后半段收回
        float punch = k > 0.55f ? 1f : (k / 0.55f);
        if (_img != null)
            _img.color = _baseColor;
        transform.localScale = Vector3.one * Mathf.Lerp(1f, PunchScale, punch);
    }

    /// <summary>工厂：在父节点下建一个水滴图标。</summary>
    public static DropIconAnim Create(Transform parent, string name, Vector2 designSize,
        Vector2 anchor, Vector2 pivot, Vector2 anchoredPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = designSize;
        var img = go.AddComponent<Image>();
        img.raycastTarget = false;
        img.preserveAspect = true;
        img.color = Color.white;
        var anim = go.AddComponent<DropIconAnim>();
        anim.Init();
        return anim;
    }
}
