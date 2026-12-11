using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
using WeChatWASM;
#endif

/// <summary>
/// 微信激励视频统一封装：三个广告入口（结算双倍 / 皮肤试用 / 门帘体力）都只走这里，View 层不直接碰 WX.*。
/// 微信端按 reason 取正式广告位、按位缓存 <c>WXRewardedVideoAd</c>，并用 <c>OnClose.isEnded</c> 判定是否看完；
/// 编辑器 / 非微信 / reason 未识别时走 0.35s stub，保证 Play 里流程可跑通。
/// </summary>
public static class SleepBugAd
{
    public const string ReasonTideDouble = "tide-double";
    public const string ReasonMorphTrial = "morph-trial";
    public const string ReasonTideStamina = "tide-stamina";

    /// <summary>玩法结算双倍奖励。</summary>
    public const string AdUnitTideDouble = "adunit-d70df4a0b00105df";

    /// <summary>看视频获取试用皮肤。</summary>
    public const string AdUnitMorphTrial = "adunit-2963692b017f1836";

    /// <summary>体力恢复。</summary>
    public const string AdUnitTideStamina = "adunit-a5b584e2ee1026fc";

    static bool _busy;

    /// <summary>按 reason 查正式广告位；无法识别时返回 false。</summary>
    public static bool TryGetAdUnitId(string reason, out string adUnitId)
    {
        switch (reason)
        {
            case ReasonTideDouble:
                adUnitId = AdUnitTideDouble;
                return true;
            case ReasonMorphTrial:
                adUnitId = AdUnitMorphTrial;
                return true;
            case ReasonTideStamina:
                adUnitId = AdUnitTideStamina;
                return true;
            default:
                adUnitId = null;
                return false;
        }
    }

    /// <summary>三个广告位均为正式 ID 时视为已接入。</summary>
    public static bool HasAdUnit =>
        !string.IsNullOrEmpty(AdUnitTideDouble) &&
        !string.IsNullOrEmpty(AdUnitMorphTrial) &&
        !string.IsNullOrEmpty(AdUnitTideStamina);

    /// <summary>正在播广告（防重入）。</summary>
    public static bool Busy => _busy;

    /// <summary>
    /// 播放一支激励视频。<paramref name="onDone"/> 一定在主线程回调；true=完整看完，false=中途关闭/失败/占位走 stub。
    /// </summary>
    public static void ShowRewarded(string reason, Action<bool> onDone)
    {
        if (_busy)
        {
            Debug.LogWarning("[SleepBugAd] busy，忽略重复请求 reason=" + reason);
            onDone?.Invoke(false);
            return;
        }
        if (!HasAdUnit)
        {
            Debug.LogWarning("[SleepBugAd] 广告位未全部接入，本次走 stub；reason=" + reason);
        }
        if (!TryGetAdUnitId(reason, out _))
        {
            Debug.LogWarning("[SleepBugAd] 未识别的 reason（" + reason + "），本次走 stub。");
        }

        _busy = true;
        try
        {
            SleepBugAdHost.Ensure().Show(reason, onDone);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugAd] 播放异常：" + e.Message);
            _busy = false;
            onDone?.Invoke(false);
        }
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
        _completed = false;
        lock (_gate) { _hasPending = false; }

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
            adUnitId = adUnitId
        });
        if (ad == null) return null;

        ad.OnClose(res =>
        {
            bool ended = res != null && res.isEnded;
            Debug.Log("[SleepBugAd] OnClose reason=" + reason + " isEnded=" + ended);
            QueueResult(ended);
        });
        ad.OnError(err =>
        {
            Debug.LogWarning("[SleepBugAd] OnError reason=" + reason +
                             " " + (err != null ? err.errMsg : "null"));
            QueueResult(false);
        });

        _ads[reason] = ad;
        return ad;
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
                                 " err=" + (res != null ? res.errMsg : "null"));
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
        _current = null;
        SleepBugAd.ClearBusy();
        cb?.Invoke(ok);
    }
}
