using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// 统一「到达提示」演出：深度带 / 破水面 / 离线 / 深度奇观 共用 Prefab + 动画，只换文案。
/// 节奏：渐入 1.19s → 停留 1.79s → 渐出 1.19s；播放中冻结主玩法输入，避免叠播。
/// ⚠️ 解锁陷阱：L5 奇观解锁走 entry.UnlockFormId → MorphShop.Unlock(formId)，
///    绝不可设 entry.UnlockGolden（那是黄金水母空桩，见 DeepSeaBootstrap:121）。
/// </summary>
public class SurfaceWonder : MonoBehaviour
{
    public static SurfaceWonder I { get; private set; }
    /// <summary>报幕播放中：冻结主玩法输入，避免一个没播完又触发下一个。</summary>
    public static bool IsBlocking => I != null && I._playing;
    /// <summary>正在播或队列未空（奇观流程等弹窗播完再用）。</summary>
    public static bool IsBusy =>
        I != null && (I._playing || I._queue.Count > 0 || Time.unscaledTime < I._nextStartAt);

    // 原 2/3/2=7s → 1.4/2.1/1.4=4.9s（-30%）；再整体 -15%，三段等比缩减：1.19/1.79/1.19=4.17s
    const float FadeIn = 1.19f;
    const float Hold = 1.79f;
    const float FadeOut = 1.19f;
    const float FallbackDuration = FadeIn + Hold + FadeOut; // 4.17s
    const float QueueGap = 0.45f;

    DriftSystem _drift;
    DeepBackdrop _backdrop;
    SurfaceWonderView _view;
    float _endAt;
    bool _playing;
    bool _bound;
    float _nextStartAt;
    readonly Queue<SurfaceWonderCatalog.Entry> _queue = new Queue<SurfaceWonderCatalog.Entry>();

    public void Bind(DriftSystem drift, DepthHUD hud, DeepBackdrop backdrop)
    {
        if (_bound && _drift != null)
            _drift.SurfaceReached -= OnSurfaceReached;

        _drift = drift;
        _backdrop = backdrop;
        _bound = true;
        if (_drift != null)
            _drift.SurfaceReached += OnSurfaceReached;
        EnsureView();
    }

    void Awake() { I = this; }

    void OnDestroy()
    {
        if (_drift != null)
            _drift.SurfaceReached -= OnSurfaceReached;
        if (I == this) I = null;
    }

    void OnSurfaceReached()
    {
        int n = _drift != null ? Mathf.Max(1, _drift.ClearCount) : 1;
        PlayEntry(SurfaceWonderCatalog.ResolveSurface(n));
    }

    public void Play()
    {
        int n = _drift != null ? Mathf.Max(1, _drift.ClearCount) : 1;
        PlayEntry(SurfaceWonderCatalog.ResolveSurface(n));
    }

    public void Play(string wonderId)
    {
        int n = _drift != null ? Mathf.Max(1, _drift.ClearCount) : 1;
        PlayEntry(SurfaceWonderCatalog.Get(wonderId, n));
    }

    public void PlayZone(DepthZoneSystem.Zone zone)
    {
        PlayEntry(SurfaceWonderCatalog.ForZone(zone));
    }

    public void PlayCustom(string title, string body)
    {
        PlayEntry(SurfaceWonderCatalog.ForCustom(title, body));
    }

    public void PlayEntry(SurfaceWonderCatalog.Entry entry)
    {
        if (string.IsNullOrEmpty(entry.Title) && string.IsNullOrEmpty(entry.Body)) return;
        if (_playing) { _queue.Enqueue(entry); return; }
        StartEntry(entry);
    }

    void StartEntry(SurfaceWonderCatalog.Entry entry)
    {
        // ⚠️ 解锁陷阱：UnlockGolden 是黄金水母空桩，奇观解锁必须走 UnlockFormId
        if (entry.UnlockGolden)
        {
            MorphShop.UnlockGolden();
            SleepBugSave.I?.Flush("surface");
        }
        if (!string.IsNullOrEmpty(entry.UnlockFormId))
        {
            MorphShop.Unlock(entry.UnlockFormId);
            SleepBugSave.I?.Flush("wonder-unlock");
        }

        if (entry.PulseBackdrop)
            _backdrop?.PulseWonder(FallbackDuration * 0.85f);

        EnsureView();
        if (_view == null) return;

        _view.ApplyCopy(entry.Title, entry.Body);
        if (_view.dimImage != null)
        {
            var c = _view.dimImage.color;
            c.a = entry.DimAlpha > 0.001f ? entry.DimAlpha : 0.35f;
            _view.dimImage.color = c;
            _view.dimImage.raycastTarget = true; // 挡住底层点击
        }
        _view.gameObject.SetActive(true);
        if (_view.group != null)
        {
            _view.group.alpha = 0f;
            _view.group.blocksRaycasts = true;
            _view.group.interactable = false;
        }
        // 统一代码渐变（1.19/1.79/1.19），不用 Animator 短曲线，避免报幕生硬/叠播
        if (_view.animator != null)
            _view.animator.enabled = false;

        _endAt = Time.unscaledTime + FallbackDuration;
        _playing = true;

        SleepBugAudio.I?.Ui();
        Debug.Log("[Wonder] play id=" + entry.Id + " dur=" + FallbackDuration);
    }

    void Update()
    {
        if (_playing && _view != null)
        {
            float left = _endAt - Time.unscaledTime;
            if (left <= 0f)
            {
                Finish();
            }
            else
            {
                float elapsed = FallbackDuration - left;
                float a;
                if (elapsed < FadeIn) a = elapsed / FadeIn;
                else if (left < FadeOut) a = left / FadeOut;
                else a = 1f;
                if (_view.group != null)
                    _view.group.alpha = Mathf.Clamp01(a);
            }
        }

        if (!_playing && _queue.Count > 0 && Time.unscaledTime >= _nextStartAt)
            StartEntry(_queue.Dequeue());
    }

    void Finish()
    {
        _playing = false;
        if (_view != null)
        {
            if (_view.group != null)
            {
                _view.group.alpha = 0f;
                _view.group.blocksRaycasts = false;
            }
            if (_view.dimImage != null)
                _view.dimImage.raycastTarget = false;
            _view.gameObject.SetActive(false);
        }
        if (_queue.Count > 0)
            _nextStartAt = Time.unscaledTime + QueueGap;
    }

    void EnsureView()
    {
        if (_view != null) return;
        if (FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        var prefab = Resources.Load<GameObject>(SurfaceWonderView.PrefabResource);
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab);
            go.name = "SurfaceWonder";
            _view = go.GetComponent<SurfaceWonderView>();
            UiSafeArea.Ensure(go);
            if (_view != null && _view.dimImage == null)
                _view.dimImage = _view.transform.Find("Dim")?.GetComponent<Image>();
            StretchDimFull(_view);
            // Dim 铺到物理屏幕（安全区根缩进后，只铺满根会在上下留未遮罩条）。
            UiSafeArea.StretchToScreen(_view != null && _view.dimImage != null
                ? _view.dimImage.rectTransform
                : null);
        }
        if (_view == null)
            _view = SurfaceWonderView.BuildCode(null);

        if (_view.group == null)
            _view.group = _view.GetComponent<CanvasGroup>();
        if (_view.animator == null)
            _view.animator = _view.GetComponent<Animator>();

        // 描述正文拉开字距（标题不动）。legacy Text 无字距属性：网格层逐字平移，换行/居中不变。
        SurfaceWonderLetterSpacing.Ensure(_view.bodyText);
        // 正文行距加大（标题不动）；与字距同一处收口，Prefab / BuildCode 两条路径都生效。
        if (_view.bodyText != null) _view.bodyText.lineSpacing = SurfaceWonderView.BodyLineSpacing;

        _view.gameObject.SetActive(false);
    }

    /// <summary>Dim 必须铺满 Canvas；Prefab 若被误挪（如 y=162）会在底部留黑缝。</summary>
    static void StretchDimFull(SurfaceWonderView view)
    {
        if (view == null) return;
        var dim = view.dimImage;
        if (dim == null)
        {
            var t = view.transform.Find("Dim");
            if (t != null) dim = t.GetComponent<Image>();
            view.dimImage = dim;
        }
        if (dim == null) return;

        var rt = dim.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        if (dim.sprite == null)
            dim.sprite = UiSlices.White();
        dim.type = Image.Type.Simple;
        dim.preserveAspect = false;
        dim.raycastTarget = false;
    }
}
