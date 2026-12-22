using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

/// <summary>
/// 每日签到核心服务：北京时间跨天结算、7 天周期推进、领取去重、时间异常分级。
/// 日期口径为北京时间 yyyyMMdd；日期只由系统时钟计算，服务端接入前不把它当作权威时间。
/// </summary>
public static class SignInService
{
    const int FullMask = (1 << SignInRewardConfig.CycleDays) - 1;
    const long BeijingOffsetSeconds = 8 * 3600;
    const long BackwardToleranceMs = 5000;
    const long ForwardSkewToleranceMs = 5000;

    static readonly string BootId = Guid.NewGuid().ToString("N");
    static bool _claiming;
    static bool _makeupArmed;
    static string _makeupArmedId = "";
    static readonly Dictionary<string, SignInClaimResult> ProcessClaims = new Dictionary<string, SignInClaimResult>();

    static SleepBugSave _clockSave;
    static bool _bootRecorded;
    static bool _rtValid;
    static float _rtRealtime;
    static long _rtWallUtc;
    static float _lastClockDirtyRealtime;

    public class SignInSnapshot
    {
        public int TodayDayIndex;      // 1..7，异常时 0
        public int CycleIndex;
        public int ClaimedMask;
        public int ConsecutiveDays;
        public int MakeupUsed;
        public int MakeupMax;
        public int MissedDayIndex;     // 最早可补领天次（1..7），0 = 无
        public int BrokenDayIndex;     // 最早已漏签天次，0 = 无
        public bool TodayClaimed;
        public bool Broken;
        public bool CycleComplete;
        public bool TimeBlocked;
        public bool TimeWarning;
        public bool Restricted;
        public bool CanClaimToday;
        public bool CanMakeup;
        public int TodayKey;
    }

    public class SignInClaimResult
    {
        public bool Success;
        public string Error;
        public int DayIndex;
        public int CycleIndex;
        public SignInRewardType RewardType;
        public string RewardTypeKey;
        public string RewardName;
        public int Amount;
        public string FormId;
        public bool NewlyGranted;
        public bool AlreadyClaimed;
        public bool ShowMofangGuide;
        public bool Placeholder;
        public bool CycleComplete;
    }

    // ——————————————————— 日期口径（北京时间） ———————————————————

    public static int BeijingDayKey(DateTimeOffset utcNow)
    {
        var bj = utcNow.ToUniversalTime().AddSeconds(BeijingOffsetSeconds);
        return bj.Year * 10000 + bj.Month * 100 + bj.Day;
    }

    public static int TodayKey()
    {
        return BeijingDayKey(DateTimeOffset.UtcNow);
    }

    public static int BeijingDayKeyOfUnixMs(long utcMs)
    {
        if (utcMs < 0) utcMs = 0;
        return BeijingDayKey(DateTimeOffset.FromUnixTimeMilliseconds(utcMs));
    }

    /// <summary>时间异常或日期倒退会阻止领取。1 级只禁止补签，2 级两者都禁止。</summary>
    public static bool IsTimeBlocked(SignInState st, int today)
    {
        if (st == null) return true;
        if (st.timeAnomaly >= 2) return true;
        if (st.lastSignDay > 0 && today < st.lastSignDay) return true;
        if (st.cycleStartDay > 0 && today < st.cycleStartDay) return true;
        if (st.lastKnownDay > 0 && today < st.lastKnownDay) return true;
        return false;
    }

    static bool CanClaimNow(SignInState st, int today)
    {
        return !IsTimeBlocked(st, today);
    }

    static bool CanMakeupNow(SignInState st, int today)
    {
        return st != null && st.timeAnomaly == 0 && !IsTimeBlocked(st, today);
    }

    static int DiffDays(int fromDayKey, int toDayKey)
    {
        if (!SignInState.IsValidDayKey(fromDayKey) || !SignInState.IsValidDayKey(toDayKey)) return 0;
        var a = new DateTime(fromDayKey / 10000, (fromDayKey / 100) % 100, fromDayKey % 100);
        var b = new DateTime(toDayKey / 10000, (toDayKey / 100) % 100, toDayKey % 100);
        return (int)(b - a).TotalDays;
    }

    static int AddDays(int dayKey, int days)
    {
        if (!SignInState.IsValidDayKey(dayKey)) return dayKey;
        var d = new DateTime(dayKey / 10000, (dayKey / 100) % 100, dayKey % 100).AddDays(days);
        return d.Year * 10000 + d.Month * 100 + d.Day;
    }

    static int Bit(int dayIndex)
    {
        return 1 << (dayIndex - 1);
    }

    static bool HasBit(int mask, int dayIndex)
    {
        return dayIndex >= 1 && dayIndex <= SignInRewardConfig.CycleDays && (mask & Bit(dayIndex)) != 0;
    }

    static int DayIndexFor(SignInState st, int today)
    {
        if (st == null || st.cycleStartDay <= 0) return 0;
        int diff = DiffDays(st.cycleStartDay, today);
        if (diff < 0 || diff >= SignInRewardConfig.CycleDays) return 0;
        return diff + 1;
    }

    static int MissedMaskBefore(int claimedMask, int todayIndex)
    {
        int mask = 0;
        for (int d = 1; d < todayIndex && d <= SignInRewardConfig.CycleDays; d++)
        {
            if (!HasBit(claimedMask, d)) mask |= Bit(d);
        }
        return mask;
    }

    static int LowestBitDay(int mask)
    {
        for (int d = 1; d <= SignInRewardConfig.CycleDays; d++)
            if ((mask & Bit(d)) != 0) return d;
        return 0;
    }

    static int ComputeConsecutive(int claimedMask, int todayIndex)
    {
        int latest = 0;
        for (int d = Mathf.Min(todayIndex, SignInRewardConfig.CycleDays); d >= 1; d--)
        {
            if (HasBit(claimedMask, d)) { latest = d; break; }
        }
        if (latest <= 0) return 0;
        int count = 0;
        for (int d = latest; d >= 1; d--)
        {
            if (!HasBit(claimedMask, d)) break;
            count++;
        }
        return count;
    }

    static SleepBugSave ResolveSave(SleepBugSave save)
    {
        if (save == null) save = SleepBugSave.I;
        if (save == null) save = SleepBugSave.Ensure();
        return save;
    }

    static void Flag(SignInState st, int flag)
    {
        if (st == null) return;
        st.integrityFlags |= flag;
    }

    static void RaiseAnomaly(SignInState st, int level, string why)
    {
        if (st == null || level <= st.timeAnomaly) return;
        int from = st.timeAnomaly;
        st.timeAnomaly = Mathf.Clamp(level, 1, 2);
        Debug.LogWarning("[SignIn] 时间异常 " + from + "→" + st.timeAnomaly + "：" + why);
    }

    // ——————————————————— 自洽校验 ———————————————————

    /// <summary>
    /// 把不可能同时成立的状态收回到不增加收益的一侧。只保留更保守的值，并冻结这一轮的发奖。
    /// 不修改 timeAnomaly，也不删除已经写入的领取历史。
    /// </summary>
    public static bool RepairState(SignInState st, int today)
    {
        if (st == null) return false;
        bool changed = false;
        if (st.claimHistory == null) { st.claimHistory = new List<SignInClaimRecord>(); changed = true; }
        if (st.bootTimeline == null) { st.bootTimeline = new List<SignInBootRecord>(); changed = true; }
        if (st.timeAnomaly < 0) { st.timeAnomaly = 0; changed = true; }
        if (st.timeAnomaly > 2) { st.timeAnomaly = 2; changed = true; }

        int beforeHistory = st.claimHistory.Count;
        var seen = new HashSet<string>();
        for (int i = st.claimHistory.Count - 1; i >= 0; i--)
        {
            var r = st.claimHistory[i];
            if (r == null || r.cycleStartDay <= 0 || r.dayIndex < 1 || r.dayIndex > SignInRewardConfig.CycleDays)
            {
                st.claimHistory.RemoveAt(i);
                changed = true;
                continue;
            }
            string key = SignInState.ClaimKey(r.cycleStartDay, r.dayIndex);
            if (!seen.Add(key))
            {
                st.claimHistory.RemoveAt(i);
                changed = true;
            }
        }
        if (beforeHistory != st.claimHistory.Count) st.TrimHistory();

        if (st.maxCycleIndex < st.cycleIndex)
        {
            st.maxCycleIndex = st.cycleIndex;
            changed = true;
        }
        if (st.cycleIndex > 0 && st.cycleIndex < st.maxCycleIndex)
        {
            st.cycleIndex = st.maxCycleIndex;
            Flag(st, SignInState.IntegrityRepaired);
            st.blockedCycleStartDay = st.cycleStartDay;
            changed = true;
        }

        if (!st.IsEmpty)
        {
            int maskLimit = FullMask;
            int todayIndex = DayIndexFor(st, today);
            if (today >= st.cycleStartDay && todayIndex <= 0)
                todayIndex = SignInRewardConfig.CycleDays;
            if (todayIndex > 0 && todayIndex < SignInRewardConfig.CycleDays)
            {
                int futureMask = 0;
                for (int d = todayIndex + 1; d <= SignInRewardConfig.CycleDays; d++) futureMask |= Bit(d);
                if ((st.claimedMask & futureMask) != 0)
                {
                    st.claimedMask &= ~futureMask;
                    Flag(st, SignInState.IntegrityRepaired);
                    st.blockedCycleStartDay = st.cycleStartDay;
                    changed = true;
                }
            }
            if (st.claimedMask < 0 || (st.claimedMask & ~maskLimit) != 0)
            {
                st.claimedMask &= maskLimit;
                Flag(st, SignInState.IntegrityRepaired);
                changed = true;
            }

            int pastDays = 0;
            if (today >= st.cycleStartDay) pastDays = Mathf.Clamp(DiffDays(st.cycleStartDay, today), 0, SignInRewardConfig.CycleDays);
            int makeupFromHistory = st.CountMakeupClaims(st.cycleStartDay);
            int makeupDerived = Mathf.Min(SignInRewardConfig.MaxMakeupPerCycle, Mathf.Min(pastDays, makeupFromHistory));
            if (st.makeupUsed != makeupDerived)
            {
                // 双向不一致都无法证明哪边是真的：收回到可证明值，并冻结本轮，避免腾出次数继续补签。
                st.makeupUsed = makeupDerived;
                Flag(st, SignInState.IntegrityRepaired);
                st.blockedCycleStartDay = st.cycleStartDay;
                changed = true;
            }

            int cycleEnd = AddDays(st.cycleStartDay, SignInRewardConfig.CycleDays - 1);
            if (st.lastSignDay > cycleEnd)
            {
                st.lastSignDay = cycleEnd;
                Flag(st, SignInState.IntegrityRepaired);
                changed = true;
            }
            if (st.lastSignDay > 0 && st.lastSignDay < st.cycleStartDay)
            {
                st.lastSignDay = 0;
                Flag(st, SignInState.IntegrityRepaired);
                changed = true;
            }

            int streakIndex = todayIndex > 0 ? todayIndex : SignInRewardConfig.CycleDays;
            int derivedStreak = ComputeConsecutive(st.claimedMask, streakIndex);
            if (st.consecutiveDays != derivedStreak)
            {
                st.consecutiveDays = derivedStreak;
                Flag(st, SignInState.IntegrityRepaired);
                changed = true;
            }

            for (int d = 1; d <= SignInRewardConfig.CycleDays; d++)
            {
                if (HasBit(st.claimedMask, d) && st.FindClaim(st.cycleStartDay, d) == null)
                {
                    Flag(st, SignInState.IntegrityHistory);
                    st.blockedCycleStartDay = st.cycleStartDay;
                    changed = true;
                }
            }
        }

        if (st.blockedCycleStartDay != 0 && st.blockedCycleStartDay != st.cycleStartDay)
        {
            st.blockedCycleStartDay = 0;
            changed = true;
        }

        if (st.makeupAttemptDay != today)
        {
            if (st.makeupAttemptDay > today) Flag(st, SignInState.IntegrityRepaired);
            if (st.makeupAttemptCount != 0 || st.makeupAttemptDay != 0)
            {
                st.makeupAttemptCount = 0;
                st.makeupAttemptDay = today;
                changed = true;
            }
        }
        if (st.makeupAttemptCount < 0)
        {
            st.makeupAttemptCount = 0;
            changed = true;
        }
        return changed;
    }

    // ——————————————————— 刷新 / 周期推进 ———————————————————

    public static SignInState Refresh(SleepBugSave save = null, int? overrideToday = null, bool emitEvents = true)
    {
        save = ResolveSave(save);
        if (save == null || save.Data == null) return null;
        var st = save.SignInState;
        if (st == null) return null;

        int today = overrideToday.HasValue ? overrideToday.Value : TodayKey();
        EnsureClockBoot(save, st, today);
        bool changed = RepairState(st, today);

        if (st.ruleVersion != SignInRewardConfig.RuleVersion)
        {
            st.ruleVersion = SignInRewardConfig.RuleVersion;
            changed = true;
        }

        bool backwards = (st.lastKnownDay > 0 && today < st.lastKnownDay)
                         || (st.lastSignDay > 0 && today < st.lastSignDay)
                         || (st.cycleStartDay > 0 && today < st.cycleStartDay);
        if (backwards)
        {
            int before = st.timeAnomaly;
            RaiseAnomaly(st, 1, "今天 " + today + " 早于已记录日期");
            if (before != st.timeAnomaly) changed = true;
        }

        if (st.IsEmpty)
        {
            st.cycleIndex = Mathf.Max(1, st.maxCycleIndex);
            st.maxCycleIndex = st.cycleIndex;
            st.cycleStartDay = today;
            st.claimedMask = 0;
            st.makeupUsed = 0;
            st.broken = 0;
            st.todayClaimed = 0;
            st.consecutiveDays = 0;
            st.brokenNotifyDay = 0;
            st.blockedCycleStartDay = 0;
            changed = true;
        }
        else if (!backwards)
        {
            int diff = DiffDays(st.cycleStartDay, today);
            if (diff >= SignInRewardConfig.CycleDays)
            {
                st.cycleIndex = Mathf.Max(st.cycleIndex, st.maxCycleIndex) + 1;
                st.maxCycleIndex = st.cycleIndex;
                st.cycleStartDay = today;
                st.claimedMask = 0;
                st.makeupUsed = 0;
                st.broken = 0;
                st.todayClaimed = 0;
                st.consecutiveDays = 0;
                st.blockedCycleStartDay = 0;
                changed = true;
            }
        }

        int dayIndex = DayIndexFor(st, today);
        if (dayIndex >= 1)
        {
            int todayClaimed = HasBit(st.claimedMask, dayIndex) ? 1 : 0;
            if (st.todayClaimed != todayClaimed) { st.todayClaimed = todayClaimed; changed = true; }

            int missed = MissedMaskBefore(st.claimedMask, dayIndex);
            bool cycleDone = st.claimedMask == FullMask;
            int broken = (!cycleDone && missed != 0) ? 1 : 0;
            if (st.broken != broken) { st.broken = broken; changed = true; }

            int streak = ComputeConsecutive(st.claimedMask, dayIndex);
            if (st.consecutiveDays != streak) { st.consecutiveDays = streak; changed = true; }

            if (emitEvents && broken != 0 && st.brokenNotifyDay != today)
            {
                st.brokenNotifyDay = today;
                changed = true;
                int missedDay = LowestBitDay(missed);
                SleepBugTrack.TrackEvent("signin_broken", "missed-day", missedDay, "none", 0, st.cycleIndex, st.consecutiveDays);
            }
        }

        if (st.lastKnownDay < today)
        {
            st.lastKnownDay = today;
            changed = true;
        }

        if (changed) save.MarkSignInDirty();
        return st;
    }

    public static SignInSnapshot GetSnapshot(SleepBugSave save = null)
    {
        save = ResolveSave(save);
        if (save == null) return new SignInSnapshot();
        int today = TodayKey();
        var st = Refresh(save, today, true);
        var snap = new SignInSnapshot
        {
            TodayKey = today,
            MakeupMax = SignInRewardConfig.MaxMakeupPerCycle,
            Restricted = save.IsRestricted,
        };
        if (st == null) return snap;

        snap.CycleIndex = Mathf.Max(1, st.cycleIndex);
        snap.ClaimedMask = st.claimedMask;
        snap.ConsecutiveDays = st.consecutiveDays;
        snap.MakeupUsed = st.makeupUsed;
        snap.TodayClaimed = st.todayClaimed != 0;
        snap.Broken = st.broken != 0;
        snap.TimeBlocked = IsTimeBlocked(st, today);
        snap.TimeWarning = st.timeAnomaly != 0;
        snap.TodayDayIndex = DayIndexFor(st, today);
        snap.CycleComplete = st.claimedMask == FullMask;

        int missed = snap.TodayDayIndex > 0
            ? MissedMaskBefore(st.claimedMask, snap.TodayDayIndex)
            : 0;
        snap.BrokenDayIndex = LowestBitDay(missed);
        snap.MissedDayIndex = snap.BrokenDayIndex;
        bool frozen = st.blockedCycleStartDay != 0 && st.blockedCycleStartDay == st.cycleStartDay;
        snap.CanClaimToday = !snap.Restricted && !frozen && !snap.TimeBlocked
                             && snap.CycleIndex > 0 && !snap.CycleComplete
                             && snap.TodayDayIndex >= 1 && snap.TodayDayIndex <= 7
                             && !snap.TodayClaimed;
        snap.CanMakeup = !snap.Restricted && !frozen && CanMakeupNow(st, today)
                         && snap.MissedDayIndex > 0
                         && st.makeupUsed < SignInRewardConfig.MaxMakeupPerCycle
                         && st.makeupAttemptCount < SignInRewardConfig.MaxMakeupAttemptsPerDay;
        return snap;
    }

    public static bool HasPendingReward()
    {
        var save = SleepBugSave.I;
        if (save == null || save.Data == null) return false;
        var snap = GetSnapshot(save);
        return snap.CanClaimToday || snap.CanMakeup;
    }

    // ——————————————————— 领取 ———————————————————

    static string ProcessKey(SignInState st, int cycleStartDay, int dayIndex)
    {
        return RuntimeHelpers.GetHashCode(st) + ":" + SignInState.ClaimKey(cycleStartDay, dayIndex);
    }

    static SignInClaimResult ExistingResult(SignInState st, SignInClaimRecord rec)
    {
        var tier = rec != null ? SignInRewardConfig.ResolveTier(rec.dayIndex, Mathf.Max(1, st.cycleIndex)) : null;
        return new SignInClaimResult
        {
            Success = true,
            AlreadyClaimed = true,
            NewlyGranted = false,
            DayIndex = rec != null ? rec.dayIndex : 0,
            CycleIndex = Mathf.Max(1, st.cycleIndex),
            RewardType = tier != null ? tier.Type : SignInRewardType.SkinPlaceholder,
            RewardTypeKey = tier != null ? SignInRewardConfig.RewardTypeKey(tier.Type) : "none",
            RewardName = tier != null ? tier.RewardName : "",
            Amount = tier != null ? tier.Amount : 0,
            FormId = tier != null ? (tier.FormId ?? "") : "",
            Error = "已领取",
        };
    }

    public static SignInClaimResult TryClaimToday(SleepBugSave save = null, string requestId = null)
    {
        if (_claiming) return new SignInClaimResult { Error = "领取处理中" };
        _claiming = true;
        try
        {
            save = ResolveSave(save);
            var fail = new SignInClaimResult();
            if (save == null || save.Data == null) { fail.Error = "存档未就绪"; return fail; }
            if (save.IsRestricted) { fail.Error = "存档受限，请联系客服"; return fail; }
            int today = TodayKey();
            var st = Refresh(save, today, true);
            if (st == null) { fail.Error = "存档未就绪"; return fail; }
            if (st.blockedCycleStartDay != 0 && st.blockedCycleStartDay == st.cycleStartDay)
            {
                fail.Error = "本轮签到状态异常，明天再试"; return fail;
            }
            if (!CanClaimNow(st, today)) { fail.Error = "时间异常，请校准系统时间后再签到"; return fail; }

            int dayIndex = DayIndexFor(st, today);
            if (dayIndex < 1 || dayIndex > SignInRewardConfig.CycleDays)
            {
                fail.Error = "本轮已结束"; return fail;
            }

            string pkey = ProcessKey(st, st.cycleStartDay, dayIndex);
            SignInClaimResult prior;
            if (ProcessClaims.TryGetValue(pkey, out prior))
            {
                var copy = existingCopy(prior);
                copy.AlreadyClaimed = true;
                copy.NewlyGranted = false;
                return copy;
            }

            var existing = st.FindClaim(st.cycleStartDay, dayIndex);
            if (existing != null || HasBit(st.claimedMask, dayIndex) || st.claimedMask == FullMask)
            {
                if (existing == null)
                {
                    Flag(st, SignInState.IntegrityHistory);
                    st.blockedCycleStartDay = st.cycleStartDay;
                    save.MarkSignInDirty();
                    fail.Error = "签到记录异常，请联系客服"; return fail;
                }
                return ExistingResult(st, existing);
            }

            var tier = SignInRewardConfig.ResolveTier(dayIndex, st.cycleIndex);
            if (tier == null) { fail.Error = "奖励配置缺失"; return fail; }

            string rid = string.IsNullOrEmpty(requestId) ? Guid.NewGuid().ToString("N") : requestId;
            var rec = new SignInClaimRecord
            {
                cycleStartDay = st.cycleStartDay,
                dayIndex = dayIndex,
                rewardType = (int)tier.Type,
                amount = tier.Amount,
                formId = tier.FormId ?? "",
                source = "daily",
                requestId = rid,
                claimedDay = today,
            };
            st.claimHistory.Add(rec);
            st.TrimHistory();
            st.claimedMask |= Bit(dayIndex);
            st.lastSignDay = today;
            st.todayClaimed = 1;
            int missed = MissedMaskBefore(st.claimedMask, dayIndex);
            st.broken = (st.claimedMask != FullMask && missed != 0) ? 1 : 0;
            st.consecutiveDays = ComputeConsecutive(st.claimedMask, dayIndex);
            save.MarkSignInDirty();

            var result = GrantTier(save, st, tier, dayIndex, makeup: false, today: today, requestId: rid);
            Remember(pkey, result);
            return result;
        }
        finally
        {
            _claiming = false;
        }
    }

    static SignInClaimResult existingCopy(SignInClaimResult src)
    {
        return new SignInClaimResult
        {
            Success = src.Success,
            Error = src.Error,
            DayIndex = src.DayIndex,
            CycleIndex = src.CycleIndex,
            RewardType = src.RewardType,
            RewardTypeKey = src.RewardTypeKey,
            RewardName = src.RewardName,
            Amount = src.Amount,
            FormId = src.FormId,
            NewlyGranted = src.NewlyGranted,
            AlreadyClaimed = src.AlreadyClaimed,
            ShowMofangGuide = src.ShowMofangGuide,
            Placeholder = src.Placeholder,
            CycleComplete = src.CycleComplete,
        };
    }

    static void Remember(string key, SignInClaimResult result)
    {
        if (ProcessClaims.Count > 128) ProcessClaims.Clear();
        ProcessClaims[key] = existingCopy(result);
    }

    /// <summary>发起补签广告前占用一次当日尝试；失败/取消也计入。返回本次请求 ID。</summary>
    public static string BeginMakeupAttempt(SleepBugSave save, out string error)
    {
        error = null;
        save = ResolveSave(save);
        if (save == null || save.Data == null)
        {
            error = "存档未就绪";
            Debug.Log("[SignIn] BeginMakeupAttempt fail: " + error);
            return null;
        }
        if (save.IsRestricted)
        {
            error = "存档受限，请联系客服";
            Debug.Log("[SignIn] BeginMakeupAttempt fail: " + error);
            return null;
        }
        if (_makeupArmed && SleepBugAd.Busy)
        {
            error = "补签处理中";
            Debug.Log("[SignIn] BeginMakeupAttempt fail: " + error);
            return null;
        }
        _makeupArmed = false;
        _makeupArmedId = "";
        int today = TodayKey();
        var st = Refresh(save, today, true);
        if (st == null)
        {
            error = "存档未就绪";
            Debug.Log("[SignIn] BeginMakeupAttempt fail: " + error);
            return null;
        }
        if (st.blockedCycleStartDay != 0 && st.blockedCycleStartDay == st.cycleStartDay)
        {
            error = "本轮签到状态异常，明天再试";
            Debug.Log("[SignIn] BeginMakeupAttempt fail: " + error +
                      " today=" + today + " cycleStart=" + st.cycleStartDay);
            return null;
        }
        int todayIndex = DayIndexFor(st, today);
        int missed = todayIndex >= 1 ? MissedMaskBefore(st.claimedMask, todayIndex) : 0;
        if (!CanMakeupNow(st, today) || missed == 0)
        {
            error = "没有可补签的日期";
            Debug.Log("[SignIn] BeginMakeupAttempt fail: " + error +
                      " today=" + today + " todayIndex=" + todayIndex +
                      " missedMask=" + missed + " timeAnomaly=" + st.timeAnomaly +
                      " timeBlocked=" + IsTimeBlocked(st, today));
            return null;
        }
        if (st.makeupUsed >= SignInRewardConfig.MaxMakeupPerCycle)
        {
            error = "本轮补签次数已用完";
            Debug.Log("[SignIn] BeginMakeupAttempt fail: " + error +
                      " makeupUsed=" + st.makeupUsed + "/" + SignInRewardConfig.MaxMakeupPerCycle);
            return null;
        }
        if (st.makeupAttemptDay != today)
        {
            st.makeupAttemptDay = today;
            st.makeupAttemptCount = 0;
        }
        if (st.makeupAttemptCount >= SignInRewardConfig.MaxMakeupAttemptsPerDay)
        {
            error = "今日补签尝试次数已用完";
            Debug.Log("[SignIn] BeginMakeupAttempt fail: " + error +
                      " attemptCount=" + st.makeupAttemptCount +
                      "/" + SignInRewardConfig.MaxMakeupAttemptsPerDay);
            return null;
        }
        st.makeupAttemptCount++;
        _makeupArmed = true;
        _makeupArmedId = Guid.NewGuid().ToString("N");
        save.MarkSignInDirty();
        save.Flush("signin-makeup-attempt");
        Debug.Log("[SignIn] BeginMakeupAttempt ok requestId=" + _makeupArmedId +
                  " today=" + today + " todayIndex=" + todayIndex +
                  " missedMask=" + missed + " missedDay=" + LowestBitDay(missed) +
                  " makeupUsed=" + st.makeupUsed + "/" + SignInRewardConfig.MaxMakeupPerCycle +
                  " attemptCount=" + st.makeupAttemptCount +
                  "/" + SignInRewardConfig.MaxMakeupAttemptsPerDay +
                  " cycle=" + Mathf.Max(1, st.cycleIndex));
        return _makeupArmedId;
    }

    public static void CancelMakeupAttempt(string requestId)
    {
        if (!_makeupArmed) return;
        if (!string.IsNullOrEmpty(requestId) && requestId != _makeupArmedId) return;
        _makeupArmed = false;
        _makeupArmedId = "";
    }

    public static SignInClaimResult TryMakeup(SleepBugSave save = null, string requestId = null)
    {
        if (_claiming)
        {
            Debug.Log("[SignIn] TryMakeup fail: 补签处理中 requestId=" + (requestId ?? "null"));
            return new SignInClaimResult { Error = "补签处理中" };
        }
        _claiming = true;
        try
        {
            save = ResolveSave(save);
            var fail = new SignInClaimResult();
            if (save == null || save.Data == null)
            {
                fail.Error = "存档未就绪";
                Debug.Log("[SignIn] TryMakeup fail: " + fail.Error + " requestId=" + (requestId ?? "null"));
                return fail;
            }
            if (save.IsRestricted)
            {
                fail.Error = "存档受限，请联系客服";
                Debug.Log("[SignIn] TryMakeup fail: " + fail.Error + " requestId=" + (requestId ?? "null"));
                return fail;
            }
            if (!_makeupArmed || string.IsNullOrEmpty(requestId) || requestId != _makeupArmedId)
            {
                fail.Error = "补签请求已失效，请重新观看广告";
                Debug.Log("[SignIn] TryMakeup fail: " + fail.Error +
                          " armed=" + _makeupArmed +
                          " requestId=" + (requestId ?? "null") +
                          " armedId=" + (_makeupArmedId ?? ""));
                return fail;
            }
            _makeupArmed = false;
            _makeupArmedId = "";

            int today = TodayKey();
            var st = Refresh(save, today, true);
            if (st == null)
            {
                fail.Error = "存档未就绪";
                Debug.Log("[SignIn] TryMakeup fail: " + fail.Error + " requestId=" + requestId);
                return fail;
            }
            if (st.blockedCycleStartDay != 0 && st.blockedCycleStartDay == st.cycleStartDay)
            {
                fail.Error = "本轮签到状态异常，明天再试";
                Debug.Log("[SignIn] TryMakeup fail: " + fail.Error +
                          " requestId=" + requestId + " today=" + today +
                          " cycleStart=" + st.cycleStartDay);
                return fail;
            }
            if (!CanMakeupNow(st, today))
            {
                fail.Error = "时间异常，暂不能补签";
                Debug.Log("[SignIn] TryMakeup fail: " + fail.Error +
                          " requestId=" + requestId + " today=" + today +
                          " timeAnomaly=" + st.timeAnomaly +
                          " timeBlocked=" + IsTimeBlocked(st, today));
                return fail;
            }

            int todayIndex = DayIndexFor(st, today);
            if (todayIndex < 1)
            {
                fail.Error = "本轮已结束";
                Debug.Log("[SignIn] TryMakeup fail: " + fail.Error +
                          " requestId=" + requestId + " today=" + today +
                          " cycleStart=" + st.cycleStartDay + " cycle=" + Mathf.Max(1, st.cycleIndex));
                return fail;
            }
            int missed = MissedMaskBefore(st.claimedMask, todayIndex);
            int missedDay = LowestBitDay(missed);
            if (missedDay <= 0)
            {
                fail.Error = "没有可补签的日期";
                Debug.Log("[SignIn] TryMakeup fail: " + fail.Error +
                          " requestId=" + requestId + " todayIndex=" + todayIndex +
                          " claimedMask=" + st.claimedMask);
                return fail;
            }
            if (st.makeupUsed >= SignInRewardConfig.MaxMakeupPerCycle)
            {
                fail.Error = "本轮补签次数已用完";
                Debug.Log("[SignIn] TryMakeup fail: " + fail.Error +
                          " requestId=" + requestId + " makeupUsed=" + st.makeupUsed +
                          "/" + SignInRewardConfig.MaxMakeupPerCycle);
                return fail;
            }

            string pkey = ProcessKey(st, st.cycleStartDay, missedDay);
            SignInClaimResult prior;
            if (ProcessClaims.TryGetValue(pkey, out prior))
            {
                var copy = existingCopy(prior);
                copy.AlreadyClaimed = true;
                copy.NewlyGranted = false;
                Debug.Log("[SignIn] TryMakeup already-claimed(process-cache) requestId=" + requestId +
                          " day=" + missedDay + " cycle=" + Mathf.Max(1, st.cycleIndex));
                return copy;
            }
            var existing = st.FindClaim(st.cycleStartDay, missedDay);
            if (existing != null || HasBit(st.claimedMask, missedDay))
            {
                if (existing == null)
                {
                    Flag(st, SignInState.IntegrityHistory);
                    st.blockedCycleStartDay = st.cycleStartDay;
                    save.MarkSignInDirty();
                    fail.Error = "签到记录异常，请联系客服";
                    Debug.Log("[SignIn] TryMakeup fail: " + fail.Error +
                              " requestId=" + requestId + " day=" + missedDay +
                              " claimedMask=" + st.claimedMask +
                              " hasRecord=false");
                    return fail;
                }
                Debug.Log("[SignIn] TryMakeup already-claimed(existing) requestId=" + requestId +
                          " day=" + missedDay + " cycle=" + Mathf.Max(1, st.cycleIndex));
                return ExistingResult(st, existing);
            }

            var tier = SignInRewardConfig.ResolveTier(missedDay, st.cycleIndex);
            if (tier == null)
            {
                fail.Error = "奖励配置缺失";
                Debug.Log("[SignIn] TryMakeup fail: " + fail.Error +
                          " requestId=" + requestId + " day=" + missedDay +
                          " cycle=" + st.cycleIndex);
                return fail;
            }

            var rec = new SignInClaimRecord
            {
                cycleStartDay = st.cycleStartDay,
                dayIndex = missedDay,
                rewardType = (int)tier.Type,
                amount = tier.Amount,
                formId = tier.FormId ?? "",
                source = "makeup",
                requestId = requestId,
                claimedDay = today,
            };
            st.claimHistory.Add(rec);
            st.TrimHistory();
            st.claimedMask |= Bit(missedDay);
            st.makeupUsed = Mathf.Min(SignInRewardConfig.MaxMakeupPerCycle, st.makeupUsed + 1);
            if (today > st.lastSignDay) st.lastSignDay = today;
            int missedAfter = MissedMaskBefore(st.claimedMask, todayIndex);
            st.broken = (st.claimedMask != FullMask && missedAfter != 0) ? 1 : 0;
            st.consecutiveDays = ComputeConsecutive(st.claimedMask, todayIndex);
            save.MarkSignInDirty();

            var result = GrantTier(save, st, tier, missedDay, makeup: true, today: today, requestId: requestId);
            Remember(pkey, result);
            Debug.Log("[SignIn] TryMakeup success requestId=" + requestId +
                      " day=" + missedDay + " cycle=" + Mathf.Max(1, st.cycleIndex) +
                      " makeupUsed=" + st.makeupUsed + "/" + SignInRewardConfig.MaxMakeupPerCycle +
                      " claimedMask=" + st.claimedMask +
                      " rewardType=" + (result.RewardTypeKey ?? "") +
                      " newlyGranted=" + result.NewlyGranted +
                      " cycleComplete=" + result.CycleComplete);
            return result;
        }
        finally
        {
            _claiming = false;
        }
    }

    static SignInClaimResult GrantTier(SleepBugSave save, SignInState st, SignInRewardTier tier,
        int dayIndex, bool makeup, int today, string requestId, bool emitEvents = true)
    {
        var res = new SignInClaimResult
        {
            Success = true,
            DayIndex = dayIndex,
            CycleIndex = Mathf.Max(1, st.cycleIndex),
            RewardType = tier.Type,
            RewardTypeKey = SignInRewardConfig.RewardTypeKey(tier.Type),
            RewardName = tier.RewardName,
            Amount = tier.Amount,
            FormId = tier.FormId ?? "",
        };

        if (tier.Type == SignInRewardType.Drops && tier.Amount > 0)
        {
            var trash = UnityEngine.Object.FindObjectOfType<TrashSpawner>();
            save.GrantSignInDrops(tier.Amount, trash, makeup ? "signin-makeup" : "signin-claim");
            res.NewlyGranted = true;
        }
        else if (tier.Type == SignInRewardType.PermanentForm && !string.IsNullOrEmpty(tier.FormId))
        {
            bool isMofang = tier.FormId == SignInRewardConfig.MofangFormId;
            if (isMofang)
            {
                st.mofangClaimed = 1;
                save.MarkSignInDirty();
            }
            save.Flush("signin-claim");
            bool wasOwned = MorphShop.IsOwned(tier.FormId);
            bool granted = MorphShop.GrantPermanent(tier.FormId, out bool newlyOwned);
            if (isMofang)
            {
                if (granted || wasOwned) st.mofangGranted = 1;
                save.MarkSignInDirty();
                save.Flush("signin-grant");
            }
            else if (granted)
            {
                save.Flush("signin-grant");
            }
            res.NewlyGranted = newlyOwned;
        }
        else if (tier.Type == SignInRewardType.Music && !string.IsNullOrEmpty(tier.FormId))
        {
            bool newly = MusicService.Grant(tier.FormId);
            if (newly) save.Flush("signin-grant");
            res.NewlyGranted = newly;
            if (string.IsNullOrEmpty(res.RewardName))
                res.RewardName = MusicService.NameOf(tier.FormId);
        }
        else
        {
            res.Placeholder = true;
            save.Flush("signin-claim");
        }

        res.CycleComplete = st.claimedMask == FullMask;

        if (emitEvents)
        {
            int amountForEvent = tier.Amount > 0 ? tier.Amount : 0;
            int streak = st.consecutiveDays;
            SleepBugTrack.TrackEvent("signin_tier_claim", makeup ? "makeup" : "daily",
                dayIndex, res.RewardTypeKey, amountForEvent, res.CycleIndex, streak);
            if (makeup)
                SleepBugTrack.TrackEvent("signin_makeup", "video", dayIndex, res.RewardTypeKey, amountForEvent, res.CycleIndex, streak);
            else
                SleepBugTrack.TrackEvent("signin_success", "daily", dayIndex, res.RewardTypeKey, amountForEvent, res.CycleIndex, streak);
            if (res.CycleComplete)
                SleepBugTrack.TrackEvent("signin_cycle_complete", "cycle", 7, res.RewardTypeKey, amountForEvent, res.CycleIndex, streak);
        }

        Debug.Log("[SignIn] 发奖成功 makeup=" + makeup + " day=" + dayIndex +
                  " type=" + res.RewardTypeKey + " name=" + res.RewardName +
                  " cycle=" + res.CycleIndex + " complete=" + res.CycleComplete +
                  " req=" + requestId);
        return res;
    }

    // ——————————————————— 调试 ———————————————————

    /// <summary>
    /// 调试专用：清空本轮领取态，使签到面板回到「今日未领取」的初始演示态。
    /// 保留永久账本（魔方领取/发放）、周期号、时钟样本与完整性标记，不触发解锁引导/广告。
    /// </summary>
    public static void DebugResetCycle()
    {
        var save = ResolveSave(null);
        if (save == null || save.Data == null) return;
        var st = save.SignInState;
        if (st == null) return;

        int cycleStart = st.cycleStartDay;
        st.claimedMask = 0;
        st.todayClaimed = 0;
        st.consecutiveDays = 0;
        st.broken = 0;
        st.makeupUsed = 0;
        st.makeupAttemptDay = 0;
        st.makeupAttemptCount = 0;
        st.lastSignDay = 0;
        if (st.claimHistory != null)
            st.claimHistory.RemoveAll(r => r != null && r.cycleStartDay == cycleStart);

        Refresh(save, null, true);
        save.MarkSignInDirty();
        save.Flush("debug-signin-reset");
    }

    /// <summary>
    /// 调试专用：把签到状态切到指定周期并从今日重新开始本轮，用于预览该周期的 7 天档位与奖励文案。
    /// 保留永久账本（魔方领取/发放）、领取历史、时钟样本与完整性标记、时间异常标记；
    /// 不触发任何 signin_* / music_* 埋点，不发奖、不调 MorphShop/MusicService 解锁。
    /// </summary>
    public static void DebugSetCycle(int cycleIndex)
    {
        var save = ResolveSave(null);
        if (save == null || save.Data == null) return;
        var st = save.SignInState;
        if (st == null) return;

        st.cycleIndex = Mathf.Max(1, cycleIndex);
        st.maxCycleIndex = Mathf.Max(st.maxCycleIndex, st.cycleIndex);
        st.cycleStartDay = TodayKey();
        st.claimedMask = 0;
        st.todayClaimed = 0;
        st.consecutiveDays = 0;
        st.broken = 0;
        st.makeupUsed = 0;
        st.makeupAttemptDay = 0;
        st.makeupAttemptCount = 0;
        st.lastSignDay = 0;
        st.blockedCycleStartDay = 0;

        Refresh(save, null, emitEvents: false);
        save.MarkSignInDirty();
        save.Flush("debug-signin-cycle");
    }

    /// <summary>
    /// 调试专用：把本轮构造为「前 dayIndex-1 天已签、第 dayIndex 天待签」（dayIndex 2..7），
    /// 用于预览跨天后的 Day N 界面。只写领取历史与状态，不发奖、不触发任何 signin_* 埋点。
    /// </summary>
    public static void DebugPreviewDay(int dayIndex)
    {
        var save = ResolveSave(null);
        if (save == null || save.Data == null) return;
        var st = save.SignInState;
        if (st == null) return;

        dayIndex = Mathf.Clamp(dayIndex, 2, SignInRewardConfig.CycleDays);
        int today = TodayKey();
        int cycleStart = AddDays(today, -(dayIndex - 1));
        int cycle = Mathf.Max(1, st.cycleIndex);
        st.cycleIndex = cycle;
        st.maxCycleIndex = Mathf.Max(st.maxCycleIndex, cycle);
        st.cycleStartDay = cycleStart;

        int mask = 0;
        if (st.claimHistory == null) st.claimHistory = new List<SignInClaimRecord>();
        st.claimHistory.RemoveAll(r => r != null && r.cycleStartDay == cycleStart);
        for (int d = 1; d < dayIndex; d++)
        {
            mask |= Bit(d);
            var tier = SignInRewardConfig.ResolveTier(d, cycle);
            st.claimHistory.Add(new SignInClaimRecord
            {
                cycleStartDay = cycleStart,
                dayIndex = d,
                rewardType = tier != null ? (int)tier.Type : (int)SignInRewardType.Drops,
                amount = tier != null ? tier.Amount : 0,
                formId = tier != null ? (tier.FormId ?? "") : "",
                source = "daily",
                requestId = "debug-preview-" + d,
                claimedDay = AddDays(cycleStart, d - 1),
            });
        }
        st.TrimHistory();
        st.claimedMask = mask;
        st.lastSignDay = today;
        st.consecutiveDays = dayIndex - 1;
        st.broken = 0;
        st.makeupUsed = 0;
        st.makeupAttemptDay = 0;
        st.makeupAttemptCount = 0;
        st.blockedCycleStartDay = 0;

        Refresh(save, null, emitEvents: false);
        save.MarkSignInDirty();
        save.Flush("debug-signin-preview-day");
    }

    /// <summary>
    /// 调试专用：模拟本轮 D1..D7 全部签满后进入下一轮（新周期从今日 Day1 开始）。
    /// 只写领取历史与状态，不发奖、不解锁、不触发任何 signin_* 埋点。
    /// </summary>
    public static void DebugPreviewNextCycle()
    {
        var save = ResolveSave(null);
        if (save == null || save.Data == null) return;
        var st = save.SignInState;
        if (st == null) return;

        int today = TodayKey();
        int completedCycle = Mathf.Max(1, st.cycleIndex);

        // 先补全本轮 7 天 daily 历史；若原周期起点不足 7 天（含今天重置过的情况），
        // 回拨为「今天往前 7 天」，避免与即将开启的新周期共用同一个 cycleStartDay。
        int oldStart = st.cycleStartDay;
        if (oldStart <= 0 || DiffDays(oldStart, today) < SignInRewardConfig.CycleDays)
            oldStart = AddDays(today, -SignInRewardConfig.CycleDays);
        if (st.claimHistory == null) st.claimHistory = new List<SignInClaimRecord>();
        st.claimHistory.RemoveAll(r => r != null && r.cycleStartDay == oldStart);
        for (int d = 1; d <= SignInRewardConfig.CycleDays; d++)
        {
            var tier = SignInRewardConfig.ResolveTier(d, completedCycle);
            st.claimHistory.Add(new SignInClaimRecord
            {
                cycleStartDay = oldStart,
                dayIndex = d,
                rewardType = tier != null ? (int)tier.Type : (int)SignInRewardType.Drops,
                amount = tier != null ? tier.Amount : 0,
                formId = tier != null ? (tier.FormId ?? "") : "",
                source = "daily",
                requestId = "debug-preview-" + d,
                claimedDay = AddDays(oldStart, d - 1),
            });
        }
        st.claimedMask = FullMask;

        int nextCycle = completedCycle + 1;
        st.cycleIndex = nextCycle;
        st.maxCycleIndex = Mathf.Max(st.maxCycleIndex, nextCycle);
        st.cycleStartDay = today;
        st.claimedMask = 0;
        st.todayClaimed = 0;
        st.consecutiveDays = 0;
        st.broken = 0;
        st.brokenNotifyDay = 0;
        st.timeAnomaly = 0;
        st.makeupUsed = 0;
        st.makeupAttemptDay = 0;
        st.makeupAttemptCount = 0;
        st.lastSignDay = 0;
        st.blockedCycleStartDay = 0;
        st.TrimHistory();

        Refresh(save, null, emitEvents: false);
        save.MarkSignInDirty();
        save.Flush("debug-signin-preview-next");
    }

    /// <summary>
    /// 调试专用：按当前周期真实发放 D3 档位奖励（音乐档经 GrantTier → MusicService.Grant 写入 owned）。
    /// 不写正式 signin_* 埋点（MusicService.Grant 自带的 music_unlock 保留）；当前周期 D3 已领则直接返回。
    /// </summary>
    public static void DebugClaimD3()
    {
        var save = ResolveSave(null);
        if (save == null || save.Data == null) return;
        var st = save.SignInState;
        if (st == null) return;

        Refresh(save, null, emitEvents: false);
        if (HasBit(st.claimedMask, 3)) return;

        int today = TodayKey();
        // 本轮今天还没到 D3 时把周期起点对齐到「今天 = D3」，否则 Refresh 会把未来的 D3 位当非法状态清掉。
        if (DayIndexFor(st, today) < 3)
            st.cycleStartDay = AddDays(today, -2);

        int cycle = Mathf.Max(1, st.cycleIndex);
        var tier = SignInRewardConfig.ResolveTier(3, cycle);
        if (tier == null) return;

        string requestId = "debug-claim-d3";
        if (st.claimHistory == null) st.claimHistory = new List<SignInClaimRecord>();
        st.claimHistory.Add(new SignInClaimRecord
        {
            cycleStartDay = st.cycleStartDay,
            dayIndex = 3,
            rewardType = (int)tier.Type,
            amount = tier.Amount,
            formId = tier.FormId ?? "",
            source = "daily",
            requestId = requestId,
            claimedDay = today,
        });
        st.TrimHistory();
        st.claimedMask |= Bit(3);
        st.lastSignDay = today;
        st.todayClaimed = 1;
        int missed = MissedMaskBefore(st.claimedMask, 3);
        st.broken = (st.claimedMask != FullMask && missed != 0) ? 1 : 0;
        st.consecutiveDays = ComputeConsecutive(st.claimedMask, 3);
        st.blockedCycleStartDay = 0;
        save.MarkSignInDirty();

        GrantTier(save, st, tier, 3, makeup: false, today: today, requestId: requestId, emitEvents: false);

        Refresh(save, null, emitEvents: false);
        save.MarkSignInDirty();
        save.Flush("debug-signin-claim-d3");
    }

    // ——————————————————— 启动补偿 ———————————————————

    static bool HasMofangClaimRecord(SignInState st)
    {
        if (st == null || st.claimHistory == null) return false;
        for (int i = 0; i < st.claimHistory.Count; i++)
        {
            var r = st.claimHistory[i];
            if (r != null && r.dayIndex == 7
                && r.rewardType == (int)SignInRewardType.PermanentForm
                && r.formId == SignInRewardConfig.MofangFormId)
                return true;
        }
        return false;
    }

    /// <summary>只有领取记录和领取标记同时成立才补授；掩码位本身不是发放依据。</summary>
    public static void ReconcileOnBoot(SleepBugSave save = null)
    {
        save = ResolveSave(save);
        if (save == null || save.Data == null) return;
        var st = Refresh(save, TodayKey(), false);
        if (st == null) return;

        bool hasRecord = HasMofangClaimRecord(st);
        bool marked = st.mofangClaimed != 0;
        if (!hasRecord || !marked)
        {
            if (hasRecord != marked || (HasBit(st.claimedMask, 7) && !hasRecord))
            {
                Flag(st, SignInState.IntegrityMofang);
                save.MarkSignInDirty();
                Debug.LogWarning("[SignIn] 魔方领取记录与标记不一致，拒绝自动补授 record=" +
                                 hasRecord + " claimed=" + marked);
            }
            return;
        }

        bool needGrant = st.mofangGranted == 0
                         || !MorphShop.IsOwned(SignInRewardConfig.MofangFormId)
                         || !MorphShop.IsUnlocked(SignInRewardConfig.MofangFormId);
        if (!needGrant) return;

        MorphShop.GrantPermanent(SignInRewardConfig.MofangFormId, out _);
        st.mofangGranted = 1;
        save.MarkSignInDirty();
        save.Flush("signin-reconcile");
        Debug.Log("[SignIn] 启动补偿：按有效领取记录补授深海魔方（不自动装备）");
    }

    // ——————————————————— 时间检测 ———————————————————

    static void EnsureClockBoot(SleepBugSave save, SignInState st, int today)
    {
        if (save == null || st == null) return;
        if (!ReferenceEquals(_clockSave, save))
        {
            _clockSave = save;
            _bootRecorded = false;
            _rtValid = false;
            _lastClockDirtyRealtime = -999f;
        }
        if (_bootRecorded) return;
        _bootRecorded = true;

        long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (st.lastKnownUtcMs > nowMs + BackwardToleranceMs)
            RaiseAnomaly(st, 1, "启动时间早于已记录 UTC " + st.lastKnownUtcMs);
        if (st.lastKnownDay > 0 && today < st.lastKnownDay)
            RaiseAnomaly(st, 1, "启动日期早于已记录日期 " + st.lastKnownDay);
        if (st.bootTimeline.Count > 0)
        {
            var lastBoot = st.bootTimeline[st.bootTimeline.Count - 1];
            if (lastBoot != null && lastBoot.utcMs > nowMs + BackwardToleranceMs)
                RaiseAnomaly(st, 1, "启动时间早于上次启动");
        }

        st.bootId = BootId;
        st.bootTimeline.Add(new SignInBootRecord
        {
            bootId = BootId,
            utcMs = nowMs,
            realtime = Time.realtimeSinceStartup,
            dayKey = today,
            anomaly = st.timeAnomaly,
        });
        while (st.bootTimeline.Count > SignInState.BootTimelineLimit)
            st.bootTimeline.RemoveAt(0);

        if (nowMs > st.lastKnownUtcMs) st.lastKnownUtcMs = nowMs;
        if (today > st.lastKnownDay) st.lastKnownDay = today;
        _rtValid = false;
        save.MarkSignInDirty();
    }

    /// <summary>由存档组件的 Update/前后台回调调用；不推进签到周期，只记录时间证据。</summary>
    public static void ObserveClock(SleepBugSave save, bool resumed)
    {
        if (save == null || save.Data == null) return;
        var st = save.SignInState;
        if (st == null) return;
        int today = TodayKey();
        EnsureClockBoot(save, st, today);

        long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        float realtime = Time.realtimeSinceStartup;
        bool changed = false;

        if (st.lastKnownUtcMs > nowMs + BackwardToleranceMs)
        {
            int before = st.timeAnomaly;
            RaiseAnomaly(st, 1, "运行中时间倒退超过 5 秒");
            if (before != st.timeAnomaly) changed = true;
        }

        if (!resumed && _rtValid)
        {
            float realDelta = realtime - _rtRealtime;
            long wallDelta = nowMs - _rtWallUtc;
            if (realDelta >= 0f)
            {
                if (wallDelta < -BackwardToleranceMs)
                {
                    int before = st.timeAnomaly;
                    RaiseAnomaly(st, 1, "运行中墙钟倒退");
                    if (before != st.timeAnomaly) changed = true;
                }
                else if (wallDelta > (long)(realDelta * 1000f) + ForwardSkewToleranceMs)
                {
                    long expectedMs = _rtWallUtc + (long)(realDelta * 1000f);
                    int expectedDay = BeijingDayKeyOfUnixMs(expectedMs);
                    int nowDay = BeijingDayKeyOfUnixMs(nowMs);
                    if (nowDay > expectedDay)
                    {
                        int before = st.timeAnomaly;
                        RaiseAnomaly(st, 2, "前台墙钟比单调时钟多走了日期 " + expectedDay + "→" + nowDay);
                        if (before != st.timeAnomaly) changed = true;
                    }
                }
            }
        }

        // 恢复前台只重新取基线：后台停留多久不可由本地证明，不能拿来判定前进跳变。
        _rtValid = true;
        _rtRealtime = realtime;
        _rtWallUtc = nowMs;

        if (nowMs > st.lastKnownUtcMs) st.lastKnownUtcMs = nowMs;
        if (today > st.lastKnownDay) { st.lastKnownDay = today; changed = true; }
        if (realtime - _lastClockDirtyRealtime >= 60f)
        {
            _lastClockDirtyRealtime = realtime;
            changed = true;
        }
        if (changed) save.MarkSignInDirty();
    }
}
