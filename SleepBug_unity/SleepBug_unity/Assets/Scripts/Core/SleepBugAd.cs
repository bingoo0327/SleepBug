using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
using WeChatWASM;
#endif

/// <summary>
/// 微信激励视频统一封装：四个广告入口（结算双倍 / 皮肤试用 / 门帘体力 / 飘浮宝箱）都只走这里，View 层不直接碰 WX.*。
/// 微信端按 reason 取正式广告位、按位缓存 <c>WXRewardedVideoAd</c>，并用 <c>OnClose.isEnded</c> 判定是否看完；
/// 编辑器 / 非微信 / reason 未识别时走 0.35s stub，保证 Play 里流程可跑通。
/// </summary>
public static class SleepBugAd
{
    public const string ReasonTideDouble = "tide-double";
    public const string ReasonMorphTrial = "morph-trial";
    public const string ReasonTideStamina = "tide-stamina";
    public const string ReasonRewardBox = "reward-box";
    /// <summary>每日签到补签（独立广告位；仅激励视频，不做分享补签）。</summary>
    public const string ReasonSignInMakeup = "signin-makeup";

    /// <summary>玩法结算双倍奖励。</summary>
    public const string AdUnitTideDouble = "adunit-d70df4a0b00105df";

    /// <summary>看视频获取试用皮肤。</summary>
    public const string AdUnitMorphTrial = "adunit-2963692b017f1836";

    /// <summary>体力恢复。</summary>
    public const string AdUnitTideStamina = "adunit-a5b584e2ee1026fc";

    /// <summary>飘浮宝箱。</summary>
    public const string AdUnitRewardBox = "adunit-b23ac6ba9c2e84e2";

    /// <summary>
    /// 签到补签独立激励视频广告位（已接入：签到补签独立激励视频位）。
    /// 若今后留空，补签仍按失败关闭处理（返回未看完，不落 stub、不发奖）。
    /// </summary>
    public const string AdUnitSignInMakeup = "adunit-7f965eddb509bbbc";

    static bool _busy;
    static string _activeNonce;
    static string _activeReason;
    static bool _activeConsumed;

    /// <summary>是否为已登记的广告 reason（含尚未配置广告位的补签位）。</summary>
    public static bool IsKnownReason(string reason)
    {
        return reason == ReasonTideDouble
            || reason == ReasonMorphTrial
            || reason == ReasonTideStamina
            || reason == ReasonRewardBox
            || reason == ReasonSignInMakeup;
    }

    /// <summary>按 reason 查正式广告位；无法识别或广告位 ID 为空（待填）时返回 false。</summary>
    public static bool TryGetAdUnitId(string reason, out string adUnitId)
    {
        switch (reason)
        {
            case ReasonTideDouble:
                adUnitId = AdUnitTideDouble;
                return !string.IsNullOrEmpty(adUnitId);
            case ReasonMorphTrial:
                adUnitId = AdUnitMorphTrial;
                return !string.IsNullOrEmpty(adUnitId);
            case ReasonTideStamina:
                adUnitId = AdUnitTideStamina;
                return !string.IsNullOrEmpty(adUnitId);
            case ReasonRewardBox:
                adUnitId = AdUnitRewardBox;
                return !string.IsNullOrEmpty(adUnitId);
            case ReasonSignInMakeup:
                adUnitId = AdUnitSignInMakeup;
                return !string.IsNullOrEmpty(adUnitId);
            default:
                adUnitId = null;
                return false;
        }
    }

    /// <summary>四个既有广告位均为正式 ID 时视为已接入（补签位按 reason 单独判空，不并入此处）。</summary>
    public static bool HasAdUnit =>
        !string.IsNullOrEmpty(AdUnitTideDouble) &&
        !string.IsNullOrEmpty(AdUnitMorphTrial) &&
        !string.IsNullOrEmpty(AdUnitTideStamina) &&
        !string.IsNullOrEmpty(AdUnitRewardBox);

    /// <summary>正在播广告（含加载/展示全过程，防重入）。</summary>
    public static bool Busy => _busy;

    /// <summary>广告请求进行中但尚未真正展示（加载阶段；入口可用于置灰或提示“广告加载中”）。</summary>
    public static bool IsLoading => _busy && (SleepBugAdHost.I == null || !SleepBugAdHost.I.AdShown);

    /// <summary>当前进行中的广告 reason；空闲时为 null。</summary>
    public static string CurrentReason => _activeReason;

    /// <summary>
    /// 提前创建实例并拉取广告素材（仅微信端生效；编辑器/非微信忽略）。
    /// 只创建/加载，不 Show、不弹广告、不写奖励埋点；失败静默，下次 Show 按现有失败重建逻辑重新拉取。
    /// </summary>
    public static void Preload(string reason)
    {
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        if (!IsKnownReason(reason) || !TryGetAdUnitId(reason, out _)) return;
        try
        {
            SleepBugAdHost.Ensure().Preload(reason);
        }
        catch (Exception e)
        {
            Debug.Log("[SleepBugAd] 预热失败已忽略 reason=" + reason + " " + e.Message);
        }
#else
        // 编辑器 / 非微信：无预热，保持 0.35s stub 行为不变。
#endif
    }

    /// <summary>
    /// 播放一支激励视频。<paramref name="onDone"/> 一定在主线程回调；true=完整看完，false=中途关闭/失败/占位走 stub。
    /// </summary>
    public static void ShowRewarded(string reason, Action<bool> onDone)
    {
        ShowInternal(reason, (ok, nonce) => onDone?.Invoke(ok));
    }

    /// <summary>带一次性票据的回调：只有匹配本次 reason/nonce 的完成回调会带着 nonce 进入一次。</summary>
    public static void ShowRewarded(string reason, Action<bool, string> onDone)
    {
        ShowInternal(reason, onDone);
    }

    static void ShowInternal(string reason, Action<bool, string> onDone)
    {
        if (_busy)
        {
            Debug.LogWarning("[SleepBugAd] busy，忽略重复请求 reason=" + reason);
            onDone?.Invoke(false, null);
            return;
        }
        if (!IsKnownReason(reason) || !TryGetAdUnitId(reason, out _))
        {
            Debug.LogWarning("[SleepBugAd] reason 未识别或广告位未配置，失败关闭：reason=" + reason);
            onDone?.Invoke(false, null);
            return;
        }
        if (!HasAdUnit)
        {
            Debug.LogWarning("[SleepBugAd] 四个既有广告位未全部接入，本次按 reason 走 stub；reason=" + reason);
        }

        string nonce = Guid.NewGuid().ToString("N");
        _activeNonce = nonce;
        _activeReason = reason;
        _activeConsumed = false;
        _busy = true;
        Debug.Log("[SleepBugAd] Show start reason=" + reason + " nonce=" + nonce);
        try
        {
            SleepBugAdHost.Ensure().Show(reason, nonce, ok => Complete(reason, nonce, ok, onDone));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugAd] 播放异常 reason=" + reason + " nonce=" + nonce + " err=" + e.Message);
            _busy = false;
            Complete(reason, nonce, false, onDone);
        }
    }

    static void Complete(string reason, string nonce, bool ok, Action<bool, string> onDone)
    {
        if (_activeConsumed || nonce != _activeNonce || reason != _activeReason)
        {
            Debug.LogWarning("[SleepBugAd] 拒绝 Complete 回调(不匹配或已消费) reason=" + reason +
                             " nonce=" + nonce + " ok=" + ok +
                             " consumed=" + _activeConsumed +
                             " activeReason=" + (_activeReason ?? "null") +
                             " activeNonce=" + (_activeNonce ?? "null"));
            return;
        }
        _activeConsumed = true;
        _activeNonce = null;
        _activeReason = null;
        Debug.Log("[SleepBugAd] Complete 交付回调 reason=" + reason + " nonce=" + nonce + " ok=" + ok);
        onDone?.Invoke(ok, nonce);
    }

    internal static void ClearBusy()
    {
        _busy = false;
    }
}

/// <summary>常驻宿主：跑 stub 协程，并把微信 SDK 回调贴回主线程再执行 UI 回调。</summary>
public class SleepBugAdHost : MonoBehaviour
{
    static SleepBugAdHost _i;

    readonly object _gate = new object();
    Action<bool> _current;
    string _currentReason;
    string _pendingNonce;
    bool _completed;
    bool _hasPending;
    bool _pendingOk;
    bool _shown;

    /// <summary>当前请求的广告是否已回调 Show 成功（加载结束、进入展示/播放阶段）。</summary>
    public bool AdShown
    {
        get { lock (_gate) { return _shown; } }
    }

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
    const float LoadTimeoutSeconds = 10f;
    const float PlayTimeoutSeconds = 120f;

    readonly Dictionary<string, WXRewardedVideoAd> _ads = new Dictionary<string, WXRewardedVideoAd>();
    // reason -> 本次 Show 的 nonce；用于把缓存的广告实例回调绑定到当前请求并隔离迟到旧回调。
    readonly Dictionary<string, string> _adShowNonce = new Dictionary<string, string>();
    string _shownNonce;
    Coroutine _loadTimeoutCo;
    Coroutine _playTimeoutCo;
#endif

    public static SleepBugAdHost I => _i;

    public static SleepBugAdHost Ensure()
    {
        if (_i != null) return _i;
        var host = GameObject.Find("SleepBugAdHost");
        if (host == null)
        {
            host = new GameObject("SleepBugAdHost");
            DontDestroyOnLoad(host);
        }
        _i = host.GetComponent<SleepBugAdHost>();
        if (_i == null) _i = host.AddComponent<SleepBugAdHost>();
        return _i;
    }

    void Awake()
    {
        if (_i != null && _i != this)
        {
            Destroy(gameObject);
            return;
        }
        _i = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnDestroy()
    {
        if (_i == this) _i = null;
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        foreach (var kv in _ads)
        {
            if (kv.Value != null) kv.Value.Destroy();
        }
        _ads.Clear();
#endif
    }

    public void Show(string reason, string nonce, Action<bool> onDone)
    {
        _current = onDone;
        _currentReason = reason;
        _completed = false;
        lock (_gate)
        {
            _hasPending = false;
            _pendingNonce = nonce;
            _shown = false;
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
            _shownNonce = null;
#endif
        }
        CancelTimeouts();

        // 再兜一层：未知 reason / 无广告位不落 stub，直接失败关闭。
        if (!SleepBugAd.IsKnownReason(reason) || !SleepBugAd.TryGetAdUnitId(reason, out _))
        {
            Debug.LogWarning("[SleepBugAd] Host 拒绝播放 reason=" + reason + " nonce=" + nonce + " err=unknown-reason-or-no-adunit");
            QueueResult(nonce, false);
            return;
        }

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        if (SleepBugAd.TryGetAdUnitId(reason, out var adUnitId))
        {
            ShowWeChat(reason, adUnitId, nonce);
            return;
        }
#endif
        StartCoroutine(CoStub(reason, nonce));
    }

    IEnumerator CoStub(string reason, string nonce)
    {
        Debug.Log("[SleepBugAd][Stub] reason=" + reason + "，0.35s 后返回 true");
        yield return new WaitForSecondsRealtime(0.35f);
        QueueResult(nonce, true);
    }

    /// <summary>取消当前请求的加载/播放超时协程（仅微信端有计时；需在主线程调用）。</summary>
    void CancelTimeouts()
    {
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        if (_loadTimeoutCo != null)
        {
            StopCoroutine(_loadTimeoutCo);
            _loadTimeoutCo = null;
        }
        if (_playTimeoutCo != null)
        {
            StopCoroutine(_playTimeoutCo);
            _playTimeoutCo = null;
        }
#endif
    }

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
    /// <summary>预热：仅创建实例并拉取素材，不 Show、不写埋点；失败静默，下次 Show 自动重建。</summary>
    public void Preload(string reason)
    {
        if (!SleepBugAd.IsKnownReason(reason) || !SleepBugAd.TryGetAdUnitId(reason, out var adUnitId)) return;
        if (_ads.TryGetValue(reason, out var cached) && cached != null) return;
        try
        {
            var ad = EnsureAd(reason, adUnitId);
            if (ad != null)
                Debug.Log("[SleepBugAd] 预热已发起 reason=" + reason);
        }
        catch (Exception e)
        {
            Debug.Log("[SleepBugAd] 预热失败已忽略 reason=" + reason + " " + e.Message);
        }
    }

    void StartLoadTimeout(string reason, string nonce)
    {
        if (_loadTimeoutCo != null) StopCoroutine(_loadTimeoutCo);
        _loadTimeoutCo = StartCoroutine(CoLoadTimeout(reason, nonce));
    }

    IEnumerator CoLoadTimeout(string reason, string nonce)
    {
        yield return new WaitForSecondsRealtime(LoadTimeoutSeconds);
        _loadTimeoutCo = null;
        if (!IsPendingRequest(reason, nonce)) yield break;
        OnTimeout(reason, nonce, "加载超时(" + LoadTimeoutSeconds + "s)");
    }

    void StartPlayTimeout(string reason, string nonce)
    {
        if (_playTimeoutCo != null) StopCoroutine(_playTimeoutCo);
        _playTimeoutCo = StartCoroutine(CoPlayTimeout(reason, nonce));
    }

    IEnumerator CoPlayTimeout(string reason, string nonce)
    {
        yield return new WaitForSecondsRealtime(PlayTimeoutSeconds);
        _playTimeoutCo = null;
        if (!IsPendingRequest(reason, nonce)) yield break;
        OnTimeout(reason, nonce, "前台播放兜底(" + PlayTimeoutSeconds + "s)");
    }

    bool IsPendingRequest(string reason, string nonce)
    {
        lock (_gate)
        {
            if (_completed || string.IsNullOrEmpty(nonce) || nonce != _pendingNonce) return false;
            return _adShowNonce.TryGetValue(reason, out var n) && n == nonce;
        }
    }

    void OnTimeout(string reason, string nonce, string timeoutKind)
    {
        Debug.LogWarning("[SleepBugAd] " + timeoutKind + " 兜底复位 reason=" + reason + " nonce=" + nonce);
        lock (_gate)
        {
            if (_completed || string.IsNullOrEmpty(nonce) || nonce != _pendingNonce) return;
            if (_adShowNonce.TryGetValue(reason, out var n) && n == nonce)
                _adShowNonce.Remove(reason);
        }
        // 走既有 QueueResult -> Update -> Complete 路径，统一复位 busy / 请求态并回调 ok=false。
        QueueResult(nonce, false);
    }

    string GetAdShowNonce(string reason)
    {
        lock (_gate)
        {
            return _adShowNonce.TryGetValue(reason, out var n) ? n : null;
        }
    }

    WXRewardedVideoAd EnsureAd(string reason, string adUnitId)
    {
        if (_ads.TryGetValue(reason, out var cached) && cached != null) return cached;

        var ad = WX.CreateRewardedVideoAd(new WXCreateRewardedVideoAdParam
        {
            adUnitId = adUnitId,
            // 本机 SDK 文档：激励视频在默认单例模式（multiton=false）下 Destroy 可能导致
            // 该广告位之后无法再创建。失败重建依赖 DisposeAd 的销毁，故显式开启多实例模式。
            multiton = true
        });
        if (ad == null) return null;

        ad.OnLoad(res =>
        {
            Debug.Log("[SleepBugAd] OnLoad reason=" + reason + " 广告已就绪" +
                      (res != null && !string.IsNullOrEmpty(res.errMsg) ? " errMsg=" + res.errMsg : ""));
        });
        ad.OnClose(res =>
        {
            bool ended = res != null && res.isEnded;
            string closeNonce = GetAdShowNonce(reason);
            Debug.Log("[SleepBugAd] OnClose 收到回调 reason=" + reason +
                      " isEnded=" + ended + " nonce=" + (closeNonce ?? "null"));
            QueueResult(closeNonce, ended);
        });
        ad.OnError(err =>
        {
            string nonce = GetAdShowNonce(reason);
            if (nonce == null)
            {
                // 预热/空闲态失败：静默回收实例，不报错、不弹窗，下次 Show 重新拉取。
                Debug.Log("[SleepBugAd] OnError(预热/空闲) 静默回收 reason=" + reason +
                          " errMsg=" + (err != null ? err.errMsg : "null"));
                DisposeAd(reason, ad);
                return;
            }
            Debug.LogWarning("[SleepBugAd] OnError reason=" + reason + " nonce=" + nonce +
                             " errCode=" + (err != null ? err.errCode.ToString() : "null") +
                             " errMsg=" + (err != null ? err.errMsg : "null"));
            // 微信激励视频拉取失败后实例会持续 reject，必须销毁，下次重新 Create 拉取。
            DisposeAd(reason, ad);
            QueueResult(nonce, false);
        });

        _ads[reason] = ad;
        return ad;
    }

    /// <summary>
    /// 失败后清掉该位缓存并销毁实例；下次进入由 <see cref="EnsureAd"/> 重新
    /// <c>CreateRewardedVideoAd</c> 拉取。仅当缓存里仍是<b>同一实例</b>时才销毁，
    /// 避免 OnError 与 Show 失败回调先后触发时重复销毁、或误删后续新建的实例。
    /// </summary>
    void DisposeAd(string reason, WXRewardedVideoAd ad)
    {
        if (ad == null) return;
        if (!_ads.TryGetValue(reason, out var cached) || !ReferenceEquals(cached, ad))
        {
            return;
        }

        _ads.Remove(reason);
        try
        {
            ad.Destroy();
            Debug.Log("[SleepBugAd] 已销毁失败实例，下次重新创建 reason=" + reason);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugAd] Destroy 失败 reason=" + reason + " " + e.Message);
        }
    }

    void ShowWeChat(string reason, string adUnitId, string nonce)
    {
        var ad = EnsureAd(reason, adUnitId);
        if (ad == null)
        {
            Debug.LogWarning("[SleepBugAd] CreateRewardedVideoAd 失败 reason=" + reason + " nonce=" + nonce);
            QueueResult(nonce, false);
            return;
        }
        lock (_gate) { _adShowNonce[reason] = nonce; }
        // 加载超时 10s：Show 后 10s 内未收到 Show 成功 / OnClose / OnError 则按失败复位。
        StartLoadTimeout(reason, nonce);
        ad.Show(
            res =>
            {
                Debug.Log("[SleepBugAd] Show 成功 reason=" + reason);
                lock (_gate)
                {
                    if (_completed || nonce != _pendingNonce) return;
                    if (!_adShowNonce.TryGetValue(reason, out var n) || n != nonce) return;
                    _shown = true;
                    _shownNonce = nonce;
                }
            },
            res =>
            {
                Debug.LogWarning("[SleepBugAd] Show 失败 reason=" + reason + " nonce=" + nonce +
                                 " errMsg=" + (res != null ? res.errMsg : "null"));
                if (!IsPendingRequest(reason, nonce))
                {
                    Debug.Log("[SleepBugAd] 忽略过期 Show 失败回调 reason=" + reason + " nonce=" + nonce);
                    return;
                }
                // Show 失败同样说明该实例已失效，销毁后下次重新拉取。
                DisposeAd(reason, ad);
                QueueResult(nonce, false);
            });
    }
#endif

    /// <summary>SDK 回调（可能在 JS 线程）只写标志；由 Update 在主线程统一回 UI。</summary>
    void QueueResult(string nonce, bool ok)
    {
        bool ignored = false;
        bool alreadyCompleted = false;
        lock (_gate)
        {
            if (_completed)
            {
                alreadyCompleted = true;
            }
            else if (string.IsNullOrEmpty(nonce) || nonce != _pendingNonce)
            {
                ignored = true;
            }
            else
            {
                _completed = true;
                _pendingOk = ok;
                _hasPending = true;
            }
        }
        if (alreadyCompleted)
            Debug.Log("[SleepBugAd] QueueResult 丢弃(本请求已完成) nonce=" + (nonce ?? "null") +
                      " ok=" + ok + " reason=" + (_currentReason ?? "null"));
        else if (ignored)
            Debug.Log("[SleepBugAd] QueueResult 丢弃(迟到/重复/不匹配) nonce=" + (nonce ?? "null") +
                      " ok=" + ok + " reason=" + (_currentReason ?? "null"));
    }

    void Update()
    {
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        // Show 成功回调可能来自 SDK 线程：主线程收到标记后取消加载超时，改挂 120s 前台播放兜底。
        string shownNonce = null;
        lock (_gate)
        {
            if (_shown && !string.IsNullOrEmpty(_shownNonce))
            {
                shownNonce = _shownNonce;
                _shownNonce = null;
            }
        }
        if (shownNonce != null)
        {
            string shownReason = _currentReason;
            if (shownReason != null && IsPendingRequest(shownReason, shownNonce))
            {
                if (_loadTimeoutCo != null)
                {
                    StopCoroutine(_loadTimeoutCo);
                    _loadTimeoutCo = null;
                }
                StartPlayTimeout(shownReason, shownNonce);
            }
        }
#endif

        bool has;
        bool ok;
        lock (_gate)
        {
            has = _hasPending;
            ok = _pendingOk;
            _hasPending = false;
            if (has)
            {
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
                string nonce = _pendingNonce;
                _shownNonce = null;
                if (!string.IsNullOrEmpty(nonce) && _currentReason != null &&
                    _adShowNonce.TryGetValue(_currentReason, out var n) && n == nonce)
                    _adShowNonce.Remove(_currentReason);
#endif
                _pendingNonce = null;
                _completed = false;
                _shown = false;
            }
        }
        if (!has) return;

        CancelTimeouts();
        var cb = _current;
        var reason = _currentReason;
        _current = null;
        _currentReason = null;
        SleepBugAd.ClearBusy();
        try
        {
            cb?.Invoke(ok);
        }
        finally
        {
            if (ok) SleepBugTrack.OnRewardedAdCompleted(reason);
        }
    }
}
