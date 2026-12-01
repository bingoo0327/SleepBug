using System;
using System.Globalization;
using UnityEngine;
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
using WeChatWASM;
#endif

/// <summary>
/// 主域：把本地 CleanupTotal 以微信标准 wxgame 格式写入开放数据域 KV。
/// 节奏：每日 12:00 / 00:00 计划点 + 打开榜 / 回前台补推；只推全量绝对值。
/// </summary>
[DefaultExecutionOrder(-120)]
public class CleanupRankBridge : MonoBehaviour
{
    public const string RankKey = "cleanup_total";
    const string PrefLastPushUnix = "sb_rank_last_push_unix";
    const string PrefLastPushScore = "sb_rank_last_push_score";

    static CleanupRankBridge _i;
    bool _pushing;

    public static CleanupRankBridge I => _i;

    public static CleanupRankBridge Ensure()
    {
        if (_i != null) return _i;
        var host = GameObject.Find("CleanupRankBridgeHost");
        if (host == null)
        {
            host = new GameObject("CleanupRankBridgeHost");
            DontDestroyOnLoad(host);
        }
        _i = host.GetComponent<CleanupRankBridge>();
        if (_i == null) _i = host.AddComponent<CleanupRankBridge>();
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
    }

    void Start()
    {
        TryCatchUpPush("boot");
    }

    void OnApplicationPause(bool pause)
    {
        if (!pause) TryCatchUpPush("resume");
    }

    /// <summary>打开排行榜面板时调用：过点则补推，并把最新本地分交给开放域刷新。</summary>
    public void OnRankPanelOpened()
    {
        TryCatchUpPush("open-panel");
    }

    public void TryCatchUpPush(string reason)
    {
        int score = SleepBugSave.I != null ? SleepBugSave.I.CleanupTotal : 0;
        if (!NeedsPush(score))
        {
            Debug.Log("[CleanupRank] skip push reason=" + reason + " score=" + score);
            return;
        }
        PushFull(score, reason);
    }

    bool NeedsPush(int score)
    {
        long now = NowUnix();
        long last = ReadLastPushUnix();
        int lastScore = PlayerPrefs.GetInt(PrefLastPushScore, int.MinValue);

        // 从未推过：注册一次全量（含 0，便于关系链出现自己）
        if (last <= 0)
            return true;
        // 分数未变：不推
        if (score == lastScore)
            return false;
        // 分数变了，且已越过上次推送之后的下一个 00:00/12:00 → 补推
        return PassedScheduleSince(last, now);
    }

    /// <summary>是否已越过「上次推送之后的下一个 00:00 或 12:00」。</summary>
    static bool PassedScheduleSince(long lastPushUnix, long nowUnix)
    {
        if (lastPushUnix <= 0) return true;
        long next = NextScheduleAfter(lastPushUnix);
        return nowUnix >= next;
    }

    /// <summary>给定时间之后的下一个计划点（本地时区 00:00 / 12:00）。</summary>
    public static long NextScheduleAfter(long unix)
    {
        var dt = DateTimeOffset.FromUnixTimeSeconds(unix).ToLocalTime().DateTime;
        var day = dt.Date;
        var noon = day.AddHours(12);
        var midnightNext = day.AddDays(1);
        DateTime next;
        if (dt < noon) next = noon;
        else next = midnightNext;
        return new DateTimeOffset(next).ToUnixTimeSeconds();
    }

    public void PushFull(int score, string reason)
    {
        if (_pushing) return;
        score = Mathf.Max(0, score);
        long updateSec = NowUnix();
        string value = BuildWxgameValue(score, updateSec);

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        _pushing = true;
        try
        {
            WX.SetUserCloudStorage(new SetUserCloudStorageOption
            {
                KVDataList = new KVData[]
                {
                    new KVData { key = RankKey, value = value }
                },
                success = _ =>
                {
                    _pushing = false;
                    RememberPush(score, updateSec);
                    Debug.Log("[CleanupRank] push ok reason=" + reason + " score=" + score);
                },
                fail = err =>
                {
                    _pushing = false;
                    Debug.LogWarning("[CleanupRank] push fail reason=" + reason + " err=" + (err != null ? err.errMsg : "?"));
                }
            });
        }
        catch (Exception e)
        {
            _pushing = false;
            Debug.LogWarning("[CleanupRank] push exception: " + e.Message);
        }
#else
        RememberPush(score, updateSec);
        Debug.Log("[CleanupRank][Stub] SetUserCloudStorage key=" + RankKey +
                  " score=" + score + " reason=" + reason + " value=" + value);
#endif
    }

    public static string BuildWxgameValue(int score, long updateTimeSec)
    {
        // 微信要求 update_time 为 Unix 秒；wxgame 下不可自定义其它字段
        return "{\"wxgame\":{\"score\":" + score.ToString(CultureInfo.InvariantCulture) +
               ",\"update_time\":" + updateTimeSec.ToString(CultureInfo.InvariantCulture) + "}}";
    }

    static void RememberPush(int score, long unix)
    {
        PlayerPrefs.SetInt(PrefLastPushScore, score);
        PlayerPrefs.SetString(PrefLastPushUnix, unix.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
    }

    static long ReadLastPushUnix()
    {
        var s = PlayerPrefs.GetString(PrefLastPushUnix, "0");
        if (long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v))
            return v;
        return 0;
    }

    static long NowUnix()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}
