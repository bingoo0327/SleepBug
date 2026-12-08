using System;
using System.Collections;
using UnityEngine;
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
using WeChatWASM;
#endif

/// <summary>
/// 微信激励视频统一封装：两个广告入口（门帘体力 / 结算双倍）都只走这里，View 层不直接碰 WX.*。
/// 微信端按 <c>WX.CreateRewardedVideoAd</c> + <c>OnClose.isEnded</c> 判定是否看完；
/// 编辑器 / 非微信 / adUnitId 仍是占位值时走 0.35s stub，保证 Play 里流程可跑通。
/// </summary>
public static class SleepBugAd
{
    public const string RewardedAdUnitId = "adunit-0000000000000000"; // TODO 换成正式广告位

    static bool _busy;

    /// <summary>广告位是否已替换为正式值；占位值未替换时返回 false。</summary>
    public static bool HasAdUnit =>
        !string.IsNullOrEmpty(RewardedAdUnitId) && RewardedAdUnitId != "adunit-0000000000000000";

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
            Debug.LogWarning("[SleepBugAd] adUnitId 仍是占位值（" + RewardedAdUnitId +
                             "），本次走 stub；替换正式广告位后才可能真播。");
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
    WXRewardedVideoAd _ad;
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
        if (_ad != null)
        {
            _ad.Destroy();
            _ad = null;
        }
#endif
    }

    public void Show(string reason, Action<bool> onDone)
    {
        _current = onDone;
        _completed = false;
        lock (_gate) { _hasPending = false; }

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        if (SleepBugAd.HasAdUnit)
        {
            ShowWeChat(reason);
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
    void EnsureAd()
    {
        if (_ad != null) return;
        _ad = WX.CreateRewardedVideoAd(new WXCreateRewardedVideoAdParam
        {
            adUnitId = SleepBugAd.RewardedAdUnitId
        });
        if (_ad == null) return;

        _ad.OnClose(res =>
        {
            bool ended = res != null && res.isEnded;
            Debug.Log("[SleepBugAd] OnClose isEnded=" + ended);
            QueueResult(ended);
        });
        _ad.OnError(err =>
        {
            Debug.LogWarning("[SleepBugAd] OnError " + (err != null ? err.errMsg : "null"));
            QueueResult(false);
        });
    }

    void ShowWeChat(string reason)
    {
        EnsureAd();
        if (_ad == null)
        {
            Debug.LogWarning("[SleepBugAd] CreateRewardedVideoAd 失败");
            QueueResult(false);
            return;
        }
        _ad.Show(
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
