using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
using WeChatWASM;
#endif

/// <summary>
/// 服务端全服总榜（一期只总榜）客户端封装：云函数 sleepbugRank。
/// 经核实 WeChatWASM 自带 <c>WX.cloud.Init / WX.cloud.CallFunction</c> 可直接在 C# 拿到
/// success/fail 回调，因此最终采用自带云函数封装通道；dn-sdk.js 中的 uploadRank / fetchRank
/// 作为同契约的 JS 桥接保留。编辑器/非微信平台只打日志，不碰 WeChatWASM。
/// 上传失败 / 拉榜失败 / 超时一律不抛异常、不阻断主流程。
/// </summary>
public static class RankServer
{
    public const string CloudFunctionName = "sleepbugRank";
    public const int DefaultTopN = 100;
    public const int MaxTopN = 100;
    const float FetchTimeoutSeconds = 10f;

    /// <summary>榜单行（与云函数 rows 字段一一对应）。</summary>
    public struct RankRow
    {
        public string openid;
        public string nickname;
        public string avatar;
        public int score;
    }

    [Serializable]
    class RankRowData
    {
        public string openid = "";
        public string nickname = "";
        public string avatar = "";
        public int score = 0;
    }

    [Serializable]
    class FetchResponse
    {
        public RankRowData[] rows = null;
        public string myOpenid = "";
        public int myRank = 0;
        public int myScore = 0;
    }

    /// <summary>最近一次成功 fetch 的本人信息（供面板读取 myScore 等）。</summary>
    public static int LastMyRank { get; private set; }
    public static int LastMyScore { get; private set; }
    public static string LastMyOpenid { get; private set; } = "";

    /// <summary>
    /// 昵称头像本地缓存键（PlayerPrefs 持久化）。当前微信基础库已收回
    /// wx.getUserInfo / createUserInfoButton 的真实头像昵称能力（见工程工作记录），
    /// 通道不可用期间这两项保持为空，上报空字符串不覆盖服务端已有值。
    /// </summary>
    const string PrefNickname = "sb_rank_nickname";
    const string PrefAvatarUrl = "sb_rank_avatar_url";

    public static string CachedNickname => PlayerPrefs.GetString(PrefNickname, "") ?? "";
    public static string CachedAvatarUrl => PlayerPrefs.GetString(PrefAvatarUrl, "") ?? "";

    /// <summary>缓存授权得到的昵称头像到本地；空字符串不覆盖已有缓存。</summary>
    public static void CacheProfile(string nickname, string avatarUrl)
    {
        bool changed = false;
        string nick = nickname != null ? nickname.Trim() : "";
        if (nick.Length > 0 && CachedNickname != nick)
        {
            PlayerPrefs.SetString(PrefNickname, nick);
            changed = true;
        }
        string avatar = avatarUrl != null ? avatarUrl.Trim() : "";
        if (avatar.Length > 0 && CachedAvatarUrl != avatar)
        {
            PlayerPrefs.SetString(PrefAvatarUrl, avatar);
            changed = true;
        }
        if (changed) PlayerPrefs.Save();
    }

    static int _requestSeq;
    static int _pendingId;
    static Action<List<RankRow>, int> _pendingDone;

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
    static bool _cloudInited;
    static RankServerHost _host;

    static void EnsureCloudInit()
    {
        if (_cloudInited) return;
        _cloudInited = true;
        try
        {
            WX.cloud.Init(new ICloudConfig
            {
                env = SleepBugTrack.CloudEnvId,
                traceUser = true,
            });
        }
        catch (Exception e)
        {
            Debug.LogWarning("[RankServer] cloud init exception: " + e.Message);
        }
    }
#endif

    /// <summary>供 ProfileServer 共用现有云开发初始化（sleepbugIdentity / sleepbugRank 同环境）。</summary>
    public static void EnsureCloudReady()
    {
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        EnsureCloudInit();
#endif
    }

    public static string MetricKey(RankMetric m)
    {
        switch (m)
        {
            case RankMetric.Depth: return "depth";
            case RankMetric.Droplets: return "droplets";
            case RankMetric.Tide: return "tide";
            default: return "cleanup";
        }
    }

    /// <summary>上报四个指标的总榜生涯值（.month）；不发 day/week 值。</summary>
    public static void UploadMyRank()
    {
        var bridge = RankBridge.I != null ? RankBridge.I : RankBridge.Ensure();
        if (bridge == null)
        {
            Debug.LogWarning("[RankServer] UploadMyRank skipped: RankBridge unavailable");
            return;
        }

        int depth = Mathf.Max(0, bridge.GetMyValues(RankMetric.Depth).month);
        int droplets = Mathf.Max(0, bridge.GetMyValues(RankMetric.Droplets).month);
        int cleanup = Mathf.Max(0, bridge.GetMyValues(RankMetric.Cleanup).month);
        int tide = Mathf.Max(0, bridge.GetMyValues(RankMetric.Tide).month);

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        UploadMetric(RankMetric.Depth, depth);
        UploadMetric(RankMetric.Droplets, droplets);
        UploadMetric(RankMetric.Cleanup, cleanup);
        UploadMetric(RankMetric.Tide, tide);
#else
        Debug.Log("[RankServer][Editor] upload skipped depth=" + depth +
                  " droplets=" + droplets + " cleanup=" + cleanup + " tide=" + tide);
#endif
    }

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
    static void UploadMetric(RankMetric metric, int score)
    {
        try
        {
            EnsureCloudInit();
            var data = new Dictionary<string, object>
            {
                { "action", "upload" },
                { "metric", MetricKey(metric) },
                { "score", Mathf.Max(0, score) },
                // 读本地缓存（通道不可用时为空字符串）；服务端空字符串不覆盖已有值。
                { "nickname", CachedNickname },
                { "avatarUrl", CachedAvatarUrl },
            };
            WX.cloud.CallFunction(new CallFunctionParam
            {
                name = CloudFunctionName,
                data = data,
                success = res =>
                {
                    Debug.Log("[RankServer] upload ok metric=" + MetricKey(metric) + " score=" + score);
                },
                fail = res =>
                {
                    Debug.LogWarning("[RankServer] upload fail metric=" + MetricKey(metric) +
                                     " result=" + (res != null ? res.errMsg : "?"));
                },
            });
        }
        catch (Exception e)
        {
            Debug.LogWarning("[RankServer] upload exception metric=" + MetricKey(metric) + ": " + e.Message);
        }
    }
#endif

    /// <summary>
    /// 拉取指定指标全服总榜。失败 / 超时 / 空返回均回调空列表 + myRank=0，不抛异常。
    /// </summary>
    public static void FetchRank(RankMetric metric, int topN, Action<List<RankRow>, int> onDone)
    {
        int limit = topN <= 0 ? DefaultTopN : Mathf.Min(topN, MaxTopN);
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        int reqId = ++_requestSeq;
        _pendingId = reqId;
        _pendingDone = onDone;
        LastMyRank = 0;
        LastMyScore = 0;
        LastMyOpenid = "";

        try
        {
            EnsureCloudInit();
            var data = new Dictionary<string, object>
            {
                { "action", "fetch" },
                { "metric", MetricKey(metric) },
                { "topN", limit },
            };
            WX.cloud.CallFunction(new CallFunctionParam
            {
                name = CloudFunctionName,
                data = data,
                success = res =>
                {
                    if (reqId != _pendingId) return;
                    _pendingId = 0;
                    var rows = ParseRows(res != null ? res.result : null);
                    var done = _pendingDone;
                    _pendingDone = null;
                    if (done != null) done(rows, LastMyRank);
                },
                fail = res =>
                {
                    if (reqId != _pendingId) return;
                    Debug.LogWarning("[RankServer] fetch fail result=" + (res != null ? res.errMsg : "?"));
                    CompleteEmpty(reqId);
                },
            });

            var host = EnsureHost();
            if (host != null) host.ArmTimeout(reqId, FetchTimeoutSeconds);
            else CompleteEmpty(reqId);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[RankServer] fetch exception: " + e.Message);
            CompleteEmpty(reqId);
        }
#else
        _ = topN;
        _ = limit;
        _ = onDone;
        LastMyRank = 0;
        LastMyScore = 0;
        LastMyOpenid = "";
        Debug.Log("[RankServer][Editor] fetch skipped metric=" + MetricKey(metric));
#endif
    }

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
    static List<RankRow> ParseRows(string resultJson)
    {
        var rows = new List<RankRow>();
        if (string.IsNullOrEmpty(resultJson))
        {
            LastMyRank = 0;
            LastMyScore = 0;
            LastMyOpenid = "";
            return rows;
        }
        try
        {
            var parsed = JsonUtility.FromJson<FetchResponse>(resultJson);
            if (parsed == null)
            {
                LastMyRank = 0;
                LastMyScore = 0;
                LastMyOpenid = "";
                return rows;
            }
            LastMyRank = Mathf.Max(0, parsed.myRank);
            LastMyScore = Mathf.Max(0, parsed.myScore);
            LastMyOpenid = parsed.myOpenid ?? "";
            if (parsed.rows != null)
            {
                for (int i = 0; i < parsed.rows.Length; i++)
                {
                    var r = parsed.rows[i];
                    if (r == null) continue;
                    rows.Add(new RankRow
                    {
                        openid = r.openid ?? "",
                        nickname = r.nickname ?? "",
                        avatar = r.avatar ?? "",
                        score = Mathf.Max(0, r.score),
                    });
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[RankServer] fetch parse exception: " + e.Message);
            rows.Clear();
            LastMyRank = 0;
            LastMyScore = 0;
            LastMyOpenid = "";
        }
        return rows;
    }

    static void CompleteEmpty(int reqId)
    {
        if (reqId != _pendingId) return;
        _pendingId = 0;
        LastMyRank = 0;
        LastMyScore = 0;
        LastMyOpenid = "";
        var done = _pendingDone;
        _pendingDone = null;
        if (done != null) done(new List<RankRow>(), 0);
    }

    static void OnTimeout(int reqId)
    {
        if (reqId != _pendingId) return;
        Debug.LogWarning("[RankServer] fetch timeout");
        CompleteEmpty(reqId);
    }

    static RankServerHost EnsureHost()
    {
        if (_host != null) return _host;
        var go = new GameObject("RankServerHost");
        _host = go.AddComponent<RankServerHost>();
        return _host;
    }

    class RankServerHost : MonoBehaviour
    {
        Coroutine _timeout;
        int _timeoutReqId;

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (_host == this) _host = null;
        }

        public void ArmTimeout(int reqId, float seconds)
        {
            if (_timeout != null) StopCoroutine(_timeout);
            _timeoutReqId = reqId;
            _timeout = StartCoroutine(TimeoutRoutine(reqId, seconds));
        }

        IEnumerator TimeoutRoutine(int reqId, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            _timeout = null;
            if (reqId == _timeoutReqId) OnTimeout(reqId);
        }
    }
#endif
}
