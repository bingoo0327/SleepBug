using System;
using System.Collections.Generic;

/// <summary>
/// 每日签到存档状态。日期口径统一为北京时间 yyyyMMdd。
/// v12 起领取记录、时钟样本和修复标记随存档整体校验；旧版签到状态不迁移。
/// </summary>
[Serializable]
public class SignInState
{
    public const int HistoryLimit = 64;
    public const int BootTimelineLimit = 10;

    public const int IntegrityMirror = 1;
    public const int IntegrityRepaired = 2;
    public const int IntegrityHistory = 4;
    public const int IntegrityMofang = 8;

    /// <summary>配置规则版本号。</summary>
    public int ruleVersion;

    /// <summary>当前连续签到天数（0–7）。</summary>
    public int consecutiveDays;

    /// <summary>今日是否已领取（0/1）。</summary>
    public int todayClaimed;

    /// <summary>最近一次领取/补签的北京日 yyyyMMdd。</summary>
    public int lastSignDay;

    /// <summary>本轮周期是否存在漏签（0/1）。</summary>
    public int broken;

    /// <summary>周期序号（从 1 开始），只允许递增。</summary>
    public int cycleIndex;

    /// <summary>历史最高周期序号，用来识别周期号回退。</summary>
    public int maxCycleIndex;

    /// <summary>本轮已使用补签次数（0–MaxMakeupPerCycle）。</summary>
    public int makeupUsed;

    /// <summary>时间异常：0=正常，1=回拨，2=前进跳变。写入后只升不降。</summary>
    public int timeAnomaly;

    /// <summary>本轮周期起始北京日 yyyyMMdd。</summary>
    public int cycleStartDay;

    /// <summary>本轮 7 天领取位掩码：bit0=D1 … bit6=D7。</summary>
    public int claimedMask;

    /// <summary>D3 深海魔方是否已领取（永久账本，跨周期保留）。</summary>
    public int mofangClaimed;

    /// <summary>D3 深海魔方是否已实际写入 MorphShop owned+unlocked（用于回档补授）。</summary>
    public int mofangGranted;

    /// <summary>断签埋点最近上报的北京日，避免同一天重复上报。</summary>
    public int brokenNotifyDay;

    /// <summary>最近一次见到的北京日（用于检测本地时钟回拨）。</summary>
    public int lastKnownDay;

    /// <summary>已经见过的最大 UTC 毫秒，用于识别时钟倒退。</summary>
    public long lastKnownUtcMs;

    /// <summary>本次启动标识。</summary>
    public string bootId = "";

    /// <summary>最近若干次启动样本。</summary>
    public List<SignInBootRecord> bootTimeline = new List<SignInBootRecord>();

    /// <summary>只增补的领取历史；裁剪只影响最早记录。</summary>
    public List<SignInClaimRecord> claimHistory = new List<SignInClaimRecord>();

    /// <summary>补签单日尝试计数（北京的日）。</summary>
    public int makeupAttemptDay;
    public int makeupAttemptCount;

    /// <summary>状态修复/矛盾标记，和时钟异常分开。</summary>
    public int integrityFlags;

    /// <summary>因状态不自洽而被冻结发奖的周期起始日；进入下一轮自然失效。</summary>
    public int blockedCycleStartDay;

    public bool IsEmpty => cycleIndex <= 0 || cycleStartDay <= 0;

    public static string ClaimKey(int cycleStartDay, int dayIndex)
    {
        return cycleStartDay + ":" + dayIndex;
    }

    public static string RecordKey(SignInClaimRecord r)
    {
        if (r == null) return "";
        string reward = r.rewardType == (int)SignInRewardType.Drops
            ? r.amount.ToString()
            : (r.formId ?? "");
        return r.cycleStartDay + ":" + r.dayIndex + ":" + r.rewardType + ":" + reward + ":" +
               (r.source ?? "") + ":" + (r.requestId ?? "");
    }

    public SignInClaimRecord FindClaim(int cycleStartDay, int dayIndex)
    {
        if (claimHistory == null) return null;
        for (int i = 0; i < claimHistory.Count; i++)
        {
            var r = claimHistory[i];
            if (r != null && r.cycleStartDay == cycleStartDay && r.dayIndex == dayIndex)
                return r;
        }
        return null;
    }

    public int CountMakeupClaims(int cycleStartDay)
    {
        if (claimHistory == null) return 0;
        int n = 0;
        for (int i = 0; i < claimHistory.Count; i++)
        {
            var r = claimHistory[i];
            if (r != null && r.cycleStartDay == cycleStartDay && r.source == "makeup") n++;
        }
        return n;
    }

    public void TrimHistory()
    {
        if (claimHistory == null) claimHistory = new List<SignInClaimRecord>();
        if (claimHistory.Count <= HistoryLimit) return;

        // 当前周期与上一周期优先保留，剩余名额再给最近的记录。
        var keep = new List<SignInClaimRecord>();
        for (int i = claimHistory.Count - 1; i >= 0 && keep.Count < HistoryLimit; i--)
        {
            var r = claimHistory[i];
            if (r != null && r.cycleStartDay == cycleStartDay) keep.Add(r);
        }
        for (int i = claimHistory.Count - 1; i >= 0 && keep.Count < HistoryLimit; i--)
        {
            var r = claimHistory[i];
            if (r != null && !keep.Contains(r)) keep.Add(r);
        }
        keep.Sort((a, b) => a.claimedDay != b.claimedDay
            ? a.claimedDay.CompareTo(b.claimedDay)
            : (a.cycleStartDay != b.cycleStartDay ? a.cycleStartDay.CompareTo(b.cycleStartDay) : a.dayIndex.CompareTo(b.dayIndex)));
        if (keep.Count > HistoryLimit) keep.RemoveRange(0, keep.Count - HistoryLimit);
        claimHistory = keep;
    }

    /// <summary>yyyyMMdd 是否为合法日期（1900–2999）。</summary>
    public static bool IsValidDayKey(int key)
    {
        if (key < 19000101 || key > 29991231) return false;
        int y = key / 10000;
        int m = (key / 100) % 100;
        int d = key % 100;
        if (m < 1 || m > 12 || d < 1 || d > 31) return false;
        try
        {
            new DateTime(y, m, d);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

[Serializable]
public class SignInClaimRecord
{
    public int cycleStartDay;
    public int dayIndex;
    public int rewardType;
    public int amount;
    public string formId = "";
    /// <summary>daily 或 makeup。</summary>
    public string source = "";
    public string requestId = "";
    public int claimedDay;
}

[Serializable]
public class SignInBootRecord
{
    public string bootId = "";
    public long utcMs;
    public float realtime;
    public int dayKey;
    public int anomaly;
}

[Serializable]
public class SignInClaimMirror
{
    public List<SignInClaimRecord> items = new List<SignInClaimRecord>();
}
