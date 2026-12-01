using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 情境式新手（不连播说教）：
/// ① 首次进主玩法 → 成就解锁风「点屏幕上浮」；
/// ② 首次收集垃圾 → 事件图鉴解锁弹窗；
/// ③ 首次点荧光小虾 → 事件图鉴解锁弹窗；
/// ④ 生涯水滴达到 10 → 底栏出现潮涌井 + 解锁弹窗；
/// ⑤ 上浮进度约 5% → 右侧奖杯出现 + 解锁弹窗；
/// ⑥ 首次打开潮涌井 → 「开始游戏」高亮 + 指尖光标。
/// </summary>
public class NewbieGuide : MonoBehaviour
{
    public static NewbieGuide I { get; private set; }

    /// <summary>潮涌井返回主场景时跳过进场提示一次。</summary>
    public static bool SkipAutoOnce;

    Coroutine _enter;
    Coroutine _revealTide;
    Coroutine _revealRank;
    Coroutine _pulseTide;
    Coroutine _pulseRank;
    Coroutine _pulsePlay;
    GameObject _playCursor;
    bool _tidePulseThisSession;
    bool _rankPulseThisSession;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        SkipAutoOnce = false;
    }

    public static NewbieGuide Ensure()
    {
        if (I != null) return I;
        var host = GameObject.Find("NewbieGuideHost");
        if (host == null)
        {
            host = new GameObject("NewbieGuideHost");
            DontDestroyOnLoad(host);
        }
        var g = host.GetComponent<NewbieGuide>();
        if (g == null) g = host.AddComponent<NewbieGuide>();
        return g;
    }

    void Awake()
    {
        if (I != null && I != this)
        {
            Destroy(gameObject);
            return;
        }
        I = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnDestroy()
    {
        ClearPlayCursor();
        if (I == this) I = null;
    }

    /// <summary>主玩法就绪：刷 HUD 门控 + 可选进场成就提示。</summary>
    public void TryAutoStart()
    {
        if (SkipAutoOnce)
        {
            SkipAutoOnce = false;
            ApplyHudGates();
            return;
        }
        ApplyHudGates();
        if (SleepBugSave.I != null && SleepBugSave.I.IsGuideDone)
            return;
        if (_enter != null) StopCoroutine(_enter);
        _enter = StartCoroutine(EnterFloatTipRoutine(markDone: true));
    }

    /// <summary>设置「再看引导」：只重播进场上浮成就提示。</summary>
    public void Replay()
    {
        if (_enter != null) StopCoroutine(_enter);
        _enter = StartCoroutine(EnterFloatTipRoutine(markDone: false));
    }

    /// <summary>首次收集垃圾：图鉴解锁弹窗。</summary>
    public void NotifyFirstTrashUnlock(int kind)
    {
        if (SleepBugSave.I == null) return;
        if (SleepBugSave.I.IsFirstTrashToastDone) return;
        SleepBugSave.I.MarkFirstTrashToastDone();

        string title = TrashCodex.TitleOfKind(kind);
        string desc = TrashCodex.DescOfKind(kind);
        if (SurfaceWonder.I != null)
            SurfaceWonder.I.PlayEntry(SurfaceWonderCatalog.ForCodexUnlock(title, desc));
    }

    /// <summary>首次点击荧光小虾：事件图鉴解锁弹窗。</summary>
    public void NotifyFirstXiaUnlock()
    {
        if (SleepBugSave.I == null) return;
        if (SleepBugSave.I.IsFirstXiaToastDone) return;
        SleepBugSave.I.MarkFirstXiaToastDone();

        string title = "荧光小虾";
        string desc = "它自己会发光。你只是轻轻碰了一下，它就把一点光留给了你。";
        for (int i = 0; i < TrashCodex.Entries.Length; i++)
        {
            if (TrashCodex.Entries[i].Id != "xia") continue;
            title = TrashCodex.Entries[i].Title;
            desc = TrashCodex.Entries[i].Desc ?? desc;
            break;
        }
        if (SurfaceWonder.I != null)
            SurfaceWonder.I.PlayEntry(SurfaceWonderCatalog.ForCodexUnlock(title, desc));
    }

    /// <summary>水滴变化：达 10 滴才揭开潮涌井并弹解锁窗。</summary>
    public void OnDropletsChanged(int dropsNow)
    {
        int gained = SleepBugSave.I != null ? SleepBugSave.I.CleanupTotal : 0;
        if (Mathf.Max(gained, dropsNow) < SleepBugSave.TideUnlockDrops) return;

        var hud = Object.FindObjectOfType<DepthHUD>();
        if (hud == null) return;
        if (hud.IsTideWellVisible && SleepBugSave.I != null && SleepBugSave.I.IsTideUnlockToastDone)
            return;

        if (_revealTide != null) StopCoroutine(_revealTide);
        _revealTide = StartCoroutine(RevealTideWellRoutine());
    }

    /// <summary>上浮进度变化：约 5% 揭开排行奖杯并弹解锁窗。</summary>
    public void OnRiseProgress(float progress01)
    {
        if (progress01 < SleepBugSave.RankUnlockProgress - 0.0001f) return;

        var hud = Object.FindObjectOfType<DepthHUD>();
        if (hud == null) return;
        if (hud.IsRankVisible && SleepBugSave.I != null && SleepBugSave.I.IsRankUnlockToastDone)
            return;

        if (_revealRank != null) StopCoroutine(_revealRank);
        _revealRank = StartCoroutine(RevealRankRoutine());
    }

    public void OnTidePanelShown(TideWellContentView content)
    {
        if (content == null || content.playButton == null) return;
        if (SleepBugSave.I != null && SleepBugSave.I.IsTideStartGuideDone)
            return;
        if (_pulsePlay != null) StopCoroutine(_pulsePlay);
        _pulsePlay = StartCoroutine(PulsePlayButton(content.playButton));
    }

    public void OnTidePlayClicked()
    {
        SleepBugSave.I?.MarkTideStartGuideDone();
        if (_pulsePlay != null)
        {
            StopCoroutine(_pulsePlay);
            _pulsePlay = null;
        }
        ClearPlayCursor();
    }

    public void ApplyHudGates()
    {
        var hud = Object.FindObjectOfType<DepthHUD>();
        if (hud == null) return;

        // 潮涌井：生涯获得水滴 ≥ 10 才显示（与 HUD 水滴余额可不一致；消费不收回）
        int gained = SleepBugSave.I != null ? SleepBugSave.I.CleanupTotal : 0;
        var trash = Object.FindObjectOfType<TrashSpawner>();
        int bal = trash != null ? trash.WaterDrops
            : (SleepBugSave.I != null && SleepBugSave.I.Data != null ? SleepBugSave.I.Data.droplet : 0);
        bool tideUnlocked = SleepBugSave.I != null && SleepBugSave.I.IsTideUnlockToastDone;
        bool showTide = tideUnlocked
                        || gained >= SleepBugSave.TideUnlockDrops
                        || bal >= SleepBugSave.TideUnlockDrops;
        hud.SetTideWellVisible(showTide);

        float p = 0f;
        var drift = DriftSystem.Instance;
        if (drift != null) p = drift.Rose / DriftSystem.TotalSpan;
        else if (SleepBugSave.I != null && SleepBugSave.I.Data != null)
            p = SleepBugSave.I.Data.totalRisenM / DriftSystem.TotalSpan;
        bool rankUnlocked = SleepBugSave.I != null && SleepBugSave.I.IsRankUnlockToastDone;
        bool showRank = rankUnlocked || p >= SleepBugSave.RankUnlockProgress - 0.0001f;
        hud.SetRankVisible(showRank);
    }

    IEnumerator EnterFloatTipRoutine(bool markDone)
    {
        float wait = 0f;
        while (SurfaceWonder.I == null && wait < 3f)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }
        if (SurfaceWonder.I == null)
        {
            _enter = null;
            yield break;
        }

        SurfaceWonder.I.PlayEntry(SurfaceWonderCatalog.ForCodexUnlock(
            "成就解锁",
            "点屏幕空白处，水母会上浮一点。\n不点也可以，它自己会慢慢浮。"));

        while (SurfaceWonder.IsBusy)
            yield return null;

        if (markDone)
            SleepBugSave.I?.MarkGuideDone();
        _enter = null;
    }

    IEnumerator RevealTideWellRoutine()
    {
        while (SurfaceWonder.IsBusy)
            yield return null;

        var hud = Object.FindObjectOfType<DepthHUD>();
        if (hud == null)
        {
            _revealTide = null;
            yield break;
        }

        bool first = SleepBugSave.I == null || !SleepBugSave.I.IsTideUnlockToastDone;
        if (!hud.IsTideWellVisible)
            hud.SetTideWellVisible(true);

        if (first)
        {
            SleepBugSave.I?.MarkTideUnlockToastDone();
            if (SurfaceWonder.I != null)
            {
                SurfaceWonder.I.PlayEntry(SurfaceWonderCatalog.ForCodexUnlock(
                    "潮涌井开启",
                    "底栏左侧出现了潮涌井。\n点进去，可以用体力玩一局轻松小游戏。"));
                while (SurfaceWonder.IsBusy)
                    yield return null;
            }
            if (!_tidePulseThisSession)
            {
                _tidePulseThisSession = true;
                if (_pulseTide != null) StopCoroutine(_pulseTide);
                _pulseTide = StartCoroutine(PulseHudButton(hud.TideWellButton));
            }
        }

        _revealTide = null;
        Debug.Log("[NewbieGuide] 揭开潮涌井");
    }

    IEnumerator RevealRankRoutine()
    {
        while (SurfaceWonder.IsBusy)
            yield return null;

        var hud = Object.FindObjectOfType<DepthHUD>();
        if (hud == null)
        {
            _revealRank = null;
            yield break;
        }

        bool first = SleepBugSave.I == null || !SleepBugSave.I.IsRankUnlockToastDone;
        if (!hud.IsRankVisible)
            hud.SetRankVisible(true);

        if (first)
        {
            SleepBugSave.I?.MarkRankUnlockToastDone();
            if (SurfaceWonder.I != null)
            {
                SurfaceWonder.I.PlayEntry(SurfaceWonderCatalog.ForCodexUnlock(
                    "清理榜开启",
                    "右侧奖杯亮起来了。\n点开看看好友们为海洋清理了多少。"));
                while (SurfaceWonder.IsBusy)
                    yield return null;
            }
            if (!_rankPulseThisSession)
            {
                _rankPulseThisSession = true;
                if (_pulseRank != null) StopCoroutine(_pulseRank);
                _pulseRank = StartCoroutine(PulseHudButton(hud.RankButton));
            }
        }

        _revealRank = null;
        Debug.Log("[NewbieGuide] 揭开排行奖杯");
    }

    IEnumerator PulseHudButton(Button btn)
    {
        if (btn == null) yield break;
        var rt = btn.transform as RectTransform;
        if (rt == null) yield break;

        var outline = btn.GetComponent<Outline>();
        if (outline == null) outline = btn.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.55f, 0.95f, 1f, 0.95f);
        outline.effectDistance = new Vector2(3f, -3f);
        outline.enabled = true;

        Vector3 baseScale = rt.localScale;
        float t = 0f;
        while (t < 6f && btn != null && btn.gameObject.activeInHierarchy)
        {
            t += Time.unscaledDeltaTime;
            float w = 1f + 0.08f * Mathf.Sin(t * 5f);
            rt.localScale = baseScale * w;
            yield return null;
        }
        if (rt != null) rt.localScale = baseScale;
        if (outline != null) outline.enabled = false;
    }

    IEnumerator PulsePlayButton(Button play)
    {
        if (play == null) yield break;
        var rt = play.transform as RectTransform;
        if (rt == null) yield break;

        var outline = play.GetComponent<Outline>();
        if (outline == null) outline = play.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.55f, 0.95f, 1f, 0.95f);
        outline.effectDistance = new Vector2(3f, -3f);
        outline.enabled = true;

        EnsurePlayCursor(rt);

        Vector3 baseScale = rt.localScale;
        float t = 0f;
        while (t < 12f && play != null
               && (SleepBugSave.I == null || !SleepBugSave.I.IsTideStartGuideDone))
        {
            t += Time.unscaledDeltaTime;
            float w = 1f + 0.06f * Mathf.Sin(t * 5f);
            rt.localScale = baseScale * w;
            if (_playCursor != null)
            {
                float bob = Mathf.Sin(t * 6f) * UiSlices.D(6f);
                var crt = _playCursor.transform as RectTransform;
                if (crt != null)
                    crt.anchoredPosition = new Vector2(UiSlices.D(18f), -UiSlices.D(8f) + bob);
            }
            yield return null;
        }
        if (rt != null) rt.localScale = baseScale;
        if (outline != null) outline.enabled = false;
        ClearPlayCursor();
        _pulsePlay = null;
    }

    void EnsurePlayCursor(RectTransform playRt)
    {
        ClearPlayCursor();
        if (playRt == null) return;

        var go = new GameObject("GuideCursor");
        go.transform.SetParent(playRt, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = UiSlices.Ds(36f, 36f);
        rt.anchoredPosition = new Vector2(UiSlices.D(18f), -UiSlices.D(8f));

        var img = go.AddComponent<Image>();
        img.sprite = UiSlices.White();
        img.color = new Color(0.75f, 0.95f, 1f, 0.95f);
        img.raycastTarget = false;
        rt.localEulerAngles = new Vector3(0f, 0f, 45f);
        rt.localScale = new Vector3(0.55f, 0.55f, 1f);

        _playCursor = go;
    }

    void ClearPlayCursor()
    {
        if (_playCursor != null)
        {
            Destroy(_playCursor);
            _playCursor = null;
        }
    }
}
