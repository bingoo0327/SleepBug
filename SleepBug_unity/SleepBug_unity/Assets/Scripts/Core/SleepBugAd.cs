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

    /// <summary>正在播广告（防重入）。</summary>
    public static bool Busy => _busy;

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
        try
        {
            SleepBugAdHost.Ensure().Show(reason, ok => Complete(reason, nonce, ok, onDone));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugAd] 播放异常：" + e.Message);
            _busy = false;
            Complete(reason, nonce, false, onDone);
        }
    }

    static void Complete(string reason, string nonce, bool ok, Action<bool, string> onDone)
    {
        if (_activeConsumed || nonce != _activeNonce || reason != _activeReason)
        {
            Debug.LogWarning("[SleepBugAd] 忽略不匹配或已消费的广告回调 reason=" + reason);
            return;
        }
        _activeConsumed = true;
        _activeNonce = null;
        _activeReason = null;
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
    bool _completed;
    bool _hasPending;
    bool _pendingOk;

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
    readonly Dictionary<string, WXRewardedVideoAd> _ads = new Dictionary<string, WXRewardedVideoAd>();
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

    public void Show(string reason, Action<bool> onDone)
    {
        _current = onDone;
        _currentReason = reason;
        _completed = false;
        lock (_gate) { _hasPending = false; }

        // 再兜一层：未知 reason / 无广告位不落 stub，直接失败关闭。
        if (!SleepBugAd.IsKnownReason(reason) || !SleepBugAd.TryGetAdUnitId(reason, out _))
        {
            Debug.LogWarning("[SleepBugAd] Host 拒绝播放：reason=" + reason);
            QueueResult(false);
            return;
        }

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        if (SleepBugAd.TryGetAdUnitId(reason, out var adUnitId))
        {
            ShowWeChat(reason, adUnitId);
            return;
        }
#endif
        StartCoroutine(CoStub(reason));
    }

    IEnumerator CoStub(string reason)
    {
        Debug.Log("[SleepBugAd][Stub] reason=" + reason + "，0.35s 后返回 true");
        yield return new WaitForSecondsRealtime(0.35f);
        QueueResult(true);
    }

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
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
            Debug.Log("[SleepBugAd] OnClose reason=" + reason + " isEnded=" + ended);
            QueueResult(ended);
        });
        ad.OnError(err =>
        {
            Debug.LogWarning("[SleepBugAd] OnError reason=" + reason +
                             " errCode=" + (err != null ? err.errCode.ToString() : "null") +
                             " errMsg=" + (err != null ? err.errMsg : "null"));
            // 微信激励视频拉取失败后实例会持续 reject，必须销毁，下次重新 Create 拉取。
            DisposeAd(reason, ad);
            QueueResult(false);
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

    void ShowWeChat(string reason, string adUnitId)
    {
        var ad = EnsureAd(reason, adUnitId);
        if (ad == null)
        {
            Debug.LogWarning("[SleepBugAd] CreateRewardedVideoAd 失败 reason=" + reason);
            QueueResult(false);
            return;
        }
        ad.Show(
            res => { Debug.Log("[SleepBugAd] Show 成功 reason=" + reason); },
            res =>
            {
                Debug.LogWarning("[SleepBugAd] Show 失败 reason=" + reason +
                                 " errMsg=" + (res != null ? res.errMsg : "null"));
                // Show 失败同样说明该实例已失效，销毁后下次重新拉取。
                DisposeAd(reason, ad);
                QueueResult(false);
            });
    }
#endif

    /// <summary>SDK 回调（可能在 JS 线程）只写标志；由 Update 在主线程统一回 UI。</summary>
    void QueueResult(bool ok)
    {
        lock (_gate)
        {
            if (_completed) return;
            _completed = true;
            _pendingOk = ok;
            _hasPending = true;
        }
    }

    void Update()
    {
        bool has;
        bool ok;
        lock (_gate)
        {
            has = _hasPending;
            ok = _pendingOk;
            _hasPending = false;
        }
        if (!has) return;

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
