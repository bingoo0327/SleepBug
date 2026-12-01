using System.Collections;
using UnityEngine;

/// <summary>
/// 主 HUD ↔ 模态 Shell 交叉淡入淡出（透明渐变切换）。
/// 挂在 UiModalShell 根上；不改 Time.timeScale。
/// </summary>
public class UiModalShellAnim : MonoBehaviour
{
    public const float OpenSec = 0.28f;
    public const float CloseSec = 0.22f;
    const float ContentScaleFrom = 0.96f;

    UiModalShellView _view;
    CanvasGroup _hudGroup;
    float _hudStartAlpha = 1f;
    bool _busy;
    Coroutine _co;

    public static bool IsBusy { get; private set; }

    /// <summary>切场景等场景销毁时设 true，避免把主 HUD 又淡回来。</summary>
    public bool SkipHudRestoreOnDestroy;

    public void PlayOpen(UiModalShellView view)
    {
        _view = view;
        SkipHudRestoreOnDestroy = false;
        if (_co != null) StopCoroutine(_co);
        _co = StartCoroutine(CoOpen());
    }

    public void PlayClose(UiModalShellView view, System.Action onDone, bool restoreHud = true)
    {
        _view = view;
        SkipHudRestoreOnDestroy = !restoreHud;
        if (_co != null) StopCoroutine(_co);
        _co = StartCoroutine(CoClose(onDone, restoreHud));
    }

    IEnumerator CoOpen()
    {
        IsBusy = true;
        _busy = true;

        var shell = EnsureShellGroup();
        var content = _view != null ? _view.contentRoot : null;
        _hudGroup = DepthHUD.TryGetRootCanvasGroup();
        _hudStartAlpha = _hudGroup != null ? _hudGroup.alpha : 1f;

        if (shell != null)
        {
            shell.alpha = 0f;
            shell.blocksRaycasts = true;
            shell.interactable = false;
        }
        if (content != null)
            content.localScale = Vector3.one * ContentScaleFrom;

        float t = 0f;
        while (t < OpenSec)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / OpenSec);
            float ease = EaseOutCubic(u);

            if (shell != null) shell.alpha = ease;
            if (content != null)
                content.localScale = Vector3.one * Mathf.Lerp(ContentScaleFrom, 1f, ease);
            if (_hudGroup != null)
            {
                _hudGroup.alpha = Mathf.Lerp(_hudStartAlpha, 0f, ease);
                _hudGroup.blocksRaycasts = false;
                _hudGroup.interactable = false;
            }
            yield return null;
        }

        if (shell != null)
        {
            shell.alpha = 1f;
            shell.interactable = true;
        }
        if (content != null) content.localScale = Vector3.one;
        if (_hudGroup != null)
        {
            _hudGroup.alpha = 0f;
            _hudGroup.blocksRaycasts = false;
            _hudGroup.interactable = false;
        }

        _busy = false;
        IsBusy = false;
        _co = null;
    }

    IEnumerator CoClose(System.Action onDone, bool restoreHud)
    {
        IsBusy = true;
        _busy = true;

        var shell = EnsureShellGroup();
        var content = _view != null ? _view.contentRoot : null;
        _hudGroup = restoreHud ? DepthHUD.TryGetRootCanvasGroup() : null;
        float shellStart = shell != null ? shell.alpha : 1f;
        float hudStart = _hudGroup != null ? _hudGroup.alpha : 0f;

        if (shell != null)
        {
            shell.blocksRaycasts = true;
            shell.interactable = false;
        }

        float t = 0f;
        while (t < CloseSec)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / CloseSec);
            float ease = EaseInCubic(u);

            if (shell != null) shell.alpha = Mathf.Lerp(shellStart, 0f, ease);
            if (content != null)
                content.localScale = Vector3.one * Mathf.Lerp(1f, ContentScaleFrom, ease);
            if (_hudGroup != null)
            {
                _hudGroup.alpha = Mathf.Lerp(hudStart, 1f, EaseOutCubic(u));
                _hudGroup.blocksRaycasts = false;
                _hudGroup.interactable = false;
            }
            yield return null;
        }

        if (shell != null) shell.alpha = 0f;
        if (_hudGroup != null)
        {
            _hudGroup.alpha = 1f;
            _hudGroup.blocksRaycasts = true;
            _hudGroup.interactable = true;
        }

        _busy = false;
        IsBusy = false;
        _co = null;
        onDone?.Invoke();
    }

    CanvasGroup EnsureShellGroup()
    {
        if (_view == null) return null;
        if (_view.canvasGroup == null)
            _view.canvasGroup = _view.GetComponent<CanvasGroup>()
                ?? _view.gameObject.AddComponent<CanvasGroup>();
        return _view.canvasGroup;
    }

    static float EaseOutCubic(float t)
    {
        float u = 1f - t;
        return 1f - u * u * u;
    }

    static float EaseInCubic(float t) => t * t * t;

    void OnDestroy()
    {
        if (!SkipHudRestoreOnDestroy && (_busy || (_hudGroup != null && _hudGroup.alpha < 0.99f)))
        {
            var g = _hudGroup != null ? _hudGroup : DepthHUD.TryGetRootCanvasGroup();
            if (g != null)
            {
                g.alpha = 1f;
                g.blocksRaycasts = true;
                g.interactable = true;
            }
        }
        if (_busy) IsBusy = false;
    }
}
