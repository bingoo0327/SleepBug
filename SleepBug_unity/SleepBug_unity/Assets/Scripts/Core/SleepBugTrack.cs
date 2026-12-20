using System;
using UnityEngine;
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
using WeChatWASM;
#endif

/// <summary>
/// DataNexus 投流埋点统一封装（微信小游戏）。
/// SDK 实例与 wx.cloud 身份流程都在模板内的 dn-sdk.js 中，C# 只通过
/// <c>WX.CallJSFunction("SleepBugDn", ...)</c> 调用，避免在 View 层散落平台代码。
/// dn-sdk.js 会先用 wx.requirePrivacyAuthorize 拉起官方隐私弹窗：
/// 同意后才初始化 SDK / 取 openid / 上报；拒绝则以上全部 no-op，游戏主流程不受影响。
/// 编辑器 / 非微信平台只打日志，不碰 WeChatWASM。
/// </summary>
public static class SleepBugTrack
{
    /// <summary>DataNexus 数据源 ID（初始化必填，勿改）。</summary>
    public const int UserActionSetId = 1227518365;

    /// <summary>DataNexus SDK 段密钥（官方要求放客户端初始化参数，不是微信 AppSecret）。</summary>
    public const string SecretKey = "40981e055c79557b75f2a8af96ee1863";

    /// <summary>微信小游戏 AppID（初始化必填，勿改）。</summary>
    public const string AppId = "wx4e527625e15719d1";

    /// <summary>
    /// 云开发环境 ID。已显式填入完整环境 ID，与云开发控制台的 sleepbug-cloud 环境一致，
    /// 不依赖 AppID 的默认云环境。
    /// </summary>
    public const string CloudEnvId = "sleepbug-cloud-d1gw3ubdc655bc705";

    /// <summary>获取 openid / 注册 / 回流标志的云函数名（部署后可改）。</summary>
    public const string CloudFunctionName = "sleepbugIdentity";

    /// <summary>
    /// 上线必须为 false。SDK 的 debug 日志会打印上报参数（含 secret_key），
    /// 不要在分发给测试或玩家的包里开启；本地联调时手动改 true 即可。
    /// </summary>
    public const bool DebugEnabled = false;

    static bool _initStarted;
    static bool _identityStarted;

    /// <summary>
    /// 启动时调用一次：传入三参数初始化 SDK，并触发 onAppStart。
    /// 实际初始化由 dn-sdk.js 在隐私授权成功后才执行；拒绝授权时不会构造 SDK。
    /// </summary>
    public static void Init()
    {
        if (_initStarted) return;
        _initStarted = true;

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        try
        {
            WX.CallJSFunction("SleepBugDn", "init",
                UserActionSetId, SecretKey, AppId, DebugEnabled);
            Debug.Log("[SleepBugTrack] init requested");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugTrack] init exception: " + e.Message);
        }
#else
        Debug.Log("[SleepBugTrack][Editor] init skipped (debug=" + DebugEnabled + ")");
#endif
    }

    /// <summary>
    /// 启动时调用一次：云函数拿 openid / 新注册 / 回流标志，
    /// 成功后由 dn-sdk.js 执行 setOpenId → onRegister / RE_ACTIVE。
    /// 隐私未同意前该请求暂存在 dn-sdk.js，授权成功后补发；拒绝则不发起云调用。
    /// </summary>
    public static void RequestIdentity()
    {
        if (_identityStarted) return;
        _identityStarted = true;

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        try
        {
            WX.CallJSFunction("SleepBugDn", "requestIdentity",
                CloudFunctionName, CloudEnvId);
            Debug.Log("[SleepBugTrack] identity requested");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugTrack] identity exception: " + e.Message);
        }
#else
        Debug.Log("[SleepBugTrack][Editor] identity skipped");
#endif
    }

    /// <summary>
    /// 激励视频完整看完（OnClose.isEnded == true）后调用。
    /// 只负责广告观看完成事件；金额默认不上报，待投放侧给单次估值后再补。
    /// </summary>
    public static void OnRewardedAdCompleted(string reason)
    {
        if (string.IsNullOrEmpty(reason)) return;

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        try
        {
            WX.CallJSFunction("SleepBugDn", "trackAdComplete",
                reason, RevenueCents(reason));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugTrack] trackAd exception: " + e.Message);
        }
#else
        Debug.Log("[SleepBugTrack][Editor] ad completed reason=" + reason);
#endif
    }

    /// <summary>
    /// 通用事件桥：把业务事件（签到/排行榜等）经 dn-sdk.js 的 trackEvent 上报到 DataNexus。
    /// 编辑器/非微信只打日志；失败不影响游戏主流程。参数统一为 reason / 档位天次 / 奖励类型。
    /// </summary>
    public static void TrackEvent(string eventName, string reason = null, int day = 0,
        string rewardType = null, int amount = 0, int cycle = 0, int streak = 0,
        string trackId = null)
    {
        if (string.IsNullOrEmpty(eventName)) return;
        string payload = BuildEventPayload(reason, day, rewardType, amount, cycle, streak, trackId);

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        try
        {
            WX.CallJSFunction("SleepBugDn", "trackEvent", eventName, payload);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SleepBugTrack] trackEvent exception: " + e.Message);
        }
#else
        Debug.Log("[SleepBugTrack][Editor] event=" + eventName + " " + payload);
#endif
    }

    [Serializable]
    class EventPayload
    {
        public string reason;
        public int day;
        public string reward_type;
        public int amount;
        public int cycle;
        public int streak;
        public string track_id;
    }

    static string BuildEventPayload(string reason, int day, string rewardType, int amount, int cycle, int streak,
        string trackId = null)
    {
        var p = new EventPayload
        {
            reason = reason ?? "",
            day = day,
            reward_type = rewardType ?? "",
            amount = amount,
            cycle = cycle,
            streak = streak,
            track_id = trackId ?? "",
        };
        return JsonUtility.ToJson(p);
    }

    /// <summary>
    /// 单个广告位的变现金额（分）。当前全部返回 0 = 未知，dn-sdk.js 会省略该字段；
    /// 投放侧给估值后在此补，不要伪造金额。
    /// </summary>
    static int RevenueCents(string reason)
    {
        // TODO(data-nexus): tide-double / morph-trial / tide-stamina / reward-box / signin-makeup 单次估值。
        return 0;
    }
}
