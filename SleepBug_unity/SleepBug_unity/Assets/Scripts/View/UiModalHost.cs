using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 全局只保留一个 <see cref="UiModalShell"/>；潮井 / 技能 / 设置等只切换 Content（淡入淡出），不叠第二层外框。
/// </summary>
public static class UiModalHost
{
    public const float ContentFadeSec = 0.22f;

    public class Page
    {
        public string Id;
        public string Title;
        /// <summary>页签标题图标（UiSlices 名，如 S_IconPickSplit）；空则不显示。</summary>
        public string TitleIcon;
        public bool ShowTabs;
        public string Tab0;
        public string Tab1;
        public int ActiveTab;
        public System.Action OnTab0;
        public System.Action OnTab1;
        public bool ShowFooter = true;
        /// <summary>已废弃：宿主统一隐藏左上角返回（点空白退出）。保留字段仅兼容旧调用。</summary>
        public bool HideBack;
        /// <summary>点遮罩回调；潮涌井门帘等「点空白退出」时赋值。</summary>
        public System.Action OnDim;
        /// <summary>构建并挂到 contentRoot 下，返回内容根（含 View）。</summary>
        public System.Func<RectTransform, GameObject> Build;
        public System.Action OnShown;
        public System.Action OnHidden;
    }

    static UiModalShellView _shell;
    static UiModalHostRunner _runner;
    static readonly Stack<Page> _history = new Stack<Page>();
    static Page _current;
    static GameObject _contentGo;
    static bool _busy;

    public static bool HasShell => _shell != null;
    public static UiModalShellView Shell => _shell;
    public static string CurrentId => _current != null ? _current.Id : null;
    public static bool IsBusy => _busy || UiModalShellAnim.IsBusy;

    public static bool IsPageActive(string id)
    {
        if (string.IsNullOrEmpty(id) || _current == null) return false;
        if (_current.Id == id) return true;
        foreach (var p in _history)
            if (p != null && p.Id == id) return true;
        return false;
    }

    /// <summary>打开或替换为根页（清栈）。Shell 已存在则只换 Content，不新建外框。</summary>
    public static void Show(Page page)
    {
        if (page == null || page.Build == null) return;
        if (_busy) return;

        if (_shell != null && _current != null && _current.Id == page.Id)
        {
            page.OnShown?.Invoke();
            return;
        }

        if (_shell == null)
        {
            OpenShellWith(page);
            return;
        }

        EnsureRunner();
        _runner.StartCoroutine(CoReplaceRoot(page));
    }

    /// <summary>在同一 Shell 内压入子页（如潮井→技能），Content 交叉淡入淡出。</summary>
    public static void Push(Page page)
    {
        if (page == null || page.Build == null) return;
        if (_busy) return;

        if (_shell != null && _current != null && _current.Id == page.Id)
        {
            page.OnShown?.Invoke();
            return;
        }

        if (_shell == null)
        {
            Show(page);
            return;
        }

        EnsureRunner();
        _runner.StartCoroutine(CoPush(page));
    }

    /// <summary>返回：有历史则回到上一 Content，否则关 Shell。</summary>
    public static void Back()
    {
        if (_busy || _shell == null) return;
        if (_history.Count > 0)
        {
            EnsureRunner();
            _runner.StartCoroutine(CoPop());
        }
        else
            CloseAll(restoreHud: true);
    }

    /// <summary>关掉整个 Shell（点遮罩 / 根页返回）。</summary>
    public static void CloseAll(bool restoreHud = true, System.Action onComplete = null)
    {
        if (_shell == null)
        {
            onComplete?.Invoke();
            return;
        }
        if (_busy)
        {
            // 强制收尾
            _busy = false;
        }

        NotifyHiddenDeep();
        _history.Clear();
        _current = null;
        _contentGo = null;

        var shell = _shell;
        _shell = null;
        _runner = null;
        UiModalShell.Close(shell, onComplete, restoreHud);
    }

    /// <summary>默认遮罩行为：点空白即退出当前页（有历史则返回上一页，无历史则关整个 Shell）。</summary>
    static void DefaultDimClose()
    {
        Back();
    }

    public static void RefreshFooterDrops(int n)
    {
        if (_shell != null && _shell.footerDropText != null)
            _shell.footerDropText.text = n.ToString();
    }

    static void OpenShellWith(Page page)
    {
        _history.Clear();
        _current = page;
        _shell = UiModalShell.Open(new UiModalShell.Options
        {
            Title = page.Title,
            TitleIcon = page.TitleIcon,
            ShowTabs = page.ShowTabs,
            Tab0 = page.Tab0,
            Tab1 = page.Tab1,
            ActiveTab = page.ActiveTab,
            OnTab0 = page.OnTab0,
            OnTab1 = page.OnTab1,
            ShowFooter = page.ShowFooter,
            HideBack = true,   // 统一隐藏左上角返回：所有弹窗页都靠点空白退出
            OnBack = Back,
            OnDim = page.OnDim ?? DefaultDimClose,   // 未显式指定的页面统一走「点空白关闭」
        });
        _shell.ApplyDimTone();
        // 点空白退出页：标题/花边/底栏不拦射线，让点击落到遮罩
        SetChromeBlocksRaycasts(_shell, page.OnDim == null);
        _runner = _shell.GetComponent<UiModalHostRunner>()
            ?? _shell.gameObject.AddComponent<UiModalHostRunner>();

        ClearContentRoot(_shell.contentRoot);
        _contentGo = page.Build(_shell.contentRoot);
        if (_contentGo != null)
        {
            _contentGo.name = string.IsNullOrEmpty(page.Id) ? "Content" : page.Id + "Content";
            UiModalShell.StretchToContentRoot(_contentGo.transform as RectTransform);
            EnsureGroup(_contentGo).alpha = 1f;
        }
        page.OnShown?.Invoke();
    }

    /// <summary>清掉 contentRoot 里误嵌的旧 Content（保留 keep，供交叉淡出）。</summary>
    static void ClearContentRoot(RectTransform root, GameObject keep = null)
    {
        if (root == null) return;
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            var ch = root.GetChild(i);
            if (ch == null) continue;
            if (keep != null && ch.gameObject == keep) continue;
            Object.Destroy(ch.gameObject);
        }
    }

    static void EnsureRunner()
    {
        if (_shell == null) return;
        if (_runner == null)
            _runner = _shell.GetComponent<UiModalHostRunner>()
                ?? _shell.gameObject.AddComponent<UiModalHostRunner>();
    }

    static IEnumerator CoReplaceRoot(Page page)
    {
        _busy = true;
        NotifyHiddenDeep();
        _history.Clear();

        var old = _contentGo;
        _current = page;
        ApplyChrome(page);

        ClearContentRoot(_shell.contentRoot, keep: old);
        var neu = page.Build(_shell.contentRoot);
        PrepareIncoming(neu, page);

        yield return Crossfade(old, neu);

        _contentGo = neu;
        page.OnShown?.Invoke();
        _busy = false;
    }

    static IEnumerator CoPush(Page page)
    {
        _busy = true;
        if (_current != null)
            _history.Push(_current);

        var old = _contentGo;
        if (_current != null)
            _current.OnHidden?.Invoke();

        _current = page;
        ApplyChrome(page);

        ClearContentRoot(_shell.contentRoot, keep: old);
        var neu = page.Build(_shell.contentRoot);
        PrepareIncoming(neu, page);

        yield return Crossfade(old, neu);

        _contentGo = neu;
        page.OnShown?.Invoke();
        _busy = false;
    }

    static IEnumerator CoPop()
    {
        _busy = true;
        var page = _history.Pop();

        var old = _contentGo;
        if (_current != null)
            _current.OnHidden?.Invoke();

        _current = page;
        ApplyChrome(page);

        var neu = page.Build(_shell.contentRoot);
        PrepareIncoming(neu, page);

        yield return Crossfade(old, neu);

        _contentGo = neu;
        page.OnShown?.Invoke();
        _busy = false;
    }

    static void PrepareIncoming(GameObject neu, Page page)
    {
        if (neu == null) return;
        neu.name = string.IsNullOrEmpty(page.Id) ? "Content" : page.Id + "Content";
        UiModalShell.StretchToContentRoot(neu.transform as RectTransform);
        var g = EnsureGroup(neu);
        g.alpha = 0f;
        g.blocksRaycasts = false;
    }

    static IEnumerator Crossfade(GameObject oldGo, GameObject newGo)
    {
        var oldG = oldGo != null ? EnsureGroup(oldGo) : null;
        var newG = newGo != null ? EnsureGroup(newGo) : null;
        if (newG != null)
        {
            newG.alpha = 0f;
            newG.blocksRaycasts = false;
        }

        float t = 0f;
        float oldStart = oldG != null ? oldG.alpha : 0f;
        while (t < ContentFadeSec)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / ContentFadeSec);
            float ease = 1f - (1f - u) * (1f - u);
            if (oldG != null) oldG.alpha = Mathf.Lerp(oldStart, 0f, ease);
            if (newG != null) newG.alpha = ease;
            yield return null;
        }

        if (oldGo != null) Object.Destroy(oldGo);
        if (newG != null)
        {
            newG.alpha = 1f;
            newG.blocksRaycasts = true;
        }
    }

    static void ApplyChrome(Page page)
    {
        if (_shell == null || page == null) return;
        UiModalShell.ApplyOptions(_shell, new UiModalShell.Options
        {
            Title = page.Title,
            TitleIcon = page.TitleIcon,
            ShowTabs = page.ShowTabs,
            Tab0 = page.Tab0,
            Tab1 = page.Tab1,
            ActiveTab = page.ActiveTab,
            OnTab0 = page.OnTab0,
            OnTab1 = page.OnTab1,
            ShowFooter = page.ShowFooter,
            HideBack = true,   // 统一隐藏左上角返回：所有弹窗页都靠点空白退出
            OnBack = Back,
            OnDim = page.OnDim ?? DefaultDimClose,
        });
        _shell.ApplyDimTone();
        // 点空白退出页：标题/花边/底栏不拦射线，让点击落到遮罩
        SetChromeBlocksRaycasts(_shell, page.OnDim == null);
    }

    /// <summary>装饰性外壳是否接收点击（false = 点到就穿到 Dim）。</summary>
    static void SetChromeBlocksRaycasts(UiModalShellView view, bool block)
    {
        if (view == null) return;
        SetGraphicRaycast(view.titleText, block);
        SetGraphicRaycast(view.titleIcon, block);
        if (view.titleOrnLeft != null)
            SetGraphicRaycast(view.titleOrnLeft.GetComponent<Graphic>(), block);
        if (view.titleOrnRight != null)
            SetGraphicRaycast(view.titleOrnRight.GetComponent<Graphic>(), block);
        if (view.titleBar != null)
        {
            var graphics = view.titleBar.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
                SetGraphicRaycast(graphics[i], block);
        }
        if (view.footer != null)
        {
            var graphics = view.footer.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
                SetGraphicRaycast(graphics[i], block);
        }
    }

    static void SetGraphicRaycast(Graphic g, bool on)
    {
        if (g != null) g.raycastTarget = on;
    }

    /// <summary>刷新当前页 Tab 高亮（不换 Content）。</summary>
    public static void RefreshChrome(Page page)
    {
        if (_shell == null || page == null) return;
        ApplyChrome(page);
    }

    static void NotifyHiddenDeep()
    {
        if (_current != null)
            _current.OnHidden?.Invoke();
        while (_history.Count > 0)
        {
            var p = _history.Pop();
            p?.OnHidden?.Invoke();
        }
    }

    static CanvasGroup EnsureGroup(GameObject go)
    {
        var g = go.GetComponent<CanvasGroup>();
        if (g == null) g = go.AddComponent<CanvasGroup>();
        return g;
    }
}

/// <summary>挂在 Shell 上跑 Content 切换协程。</summary>
public class UiModalHostRunner : MonoBehaviour { }
