using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
using WeChatWASM;
#endif

/// <summary>排行榜指标（Tab 切换）。</summary>
public enum RankMetric
{
    Depth = 0,     // 深度榜：最深上浮深度（米）
    Droplets = 1,  // 水滴榜：总榜为当前余额 droplet（与 HUD 一致，消费会减少；日/周为账本窗口增量）
    Cleanup = 2,   // 清理榜：日/周为点击垃圾次数，总榜为生涯遇见次数合计 TotalTrashMeets()
    Tide = 3,      // 潮涌榜：潮涌井单局最佳水滴（日/周为窗口内各日最佳，总榜为生涯历史最佳）
}

/// <summary>排行榜周期（Tab 切换）。</summary>
public enum RankPeriod
{
    Day = 0,
    Week = 1,
    Total = 2,
}

/// <summary>
/// 好友榜主域桥：本地按北京时间日账本聚合日/周/总榜窗口，写入微信开放数据域 KV（3 指标 key），
/// 并维护编辑器 Stub 用的本地快照。
/// 窗口口径取舍见 Docs/工程工作记录.md：一期无服务端账本，采用本地按日时间戳账本 + 上传时带各周期值/时间戳，
/// 开放数据域按周期窗口起始时间过滤，避免旧周期数据串档。
/// </summary>
[DefaultExecutionOrder(-120)]
public class RankBridge : MonoBehaviour
{
    public const string KeyDepth = "sleep_depth";
    public const string KeyDroplets = "sleep_droplets";
    public const string KeyCleanup = "sleep_cleanup";
    public const string KeyTide = "sleep_tide";

    const string PrefLedger = "sb_rank_daily_ledger_v1";
    const int LedgerKeepDays = 45;
    const long BeijingOffsetSeconds = 8 * 3600;
    const float SampleInterval = 0.5f;
    const float PeriodicPushInterval = 60f;
    const int MaxDailyDropsGain = 100000;
    /// <summary>潮涌井单局最佳上限（护栏：单局取 Max 不叠加）。</summary>
    const int MaxTideBest = 100000;
    const float MaxSampleDropsPerSecond = 200f;
    const int MaxDailyMeetsGain = 100000;
    const float MaxSampleMeetsPerSecond = 50f;
    const int MaxTotalTrashMeets = 999999 * 4;
    const long TimestampToleranceSeconds = 300;
    const int LedgerMaxAgeDays = 90;

    [Serializable]
    public class RankDayEntry
    {
        public int day;          // 北京日 yyyyMMdd
        public float depthMax;   // 当日最深上浮深度（米，Relative Rose）
        public int dropsGain;    // 当日获得水滴（cleanupTotal 增量）
        public long updatedAt;   // 当日最近一次有效变化时间（Unix 秒）
        public int cleanupBaseline; // 当日开始时（首次采样）的 cleanupTotal
        public int meetsGain;    // 当日点击垃圾次数（TotalTrashMeets 增量）
        public int meetsBaseline; // 当日开始时（首次采样）的 TotalTrashMeets()
        public int tideBest;     // 当日潮涌井单局最佳水滴（同日多局取 Max，不叠加）
    }

    [Serializable]
    class RankLedger
    {
        public List<RankDayEntry> entries = new List<RankDayEntry>();
    }

    public struct RankValues
    {
        public int day;
        public int week;
        public int month;
        public long dayTs;
        public long weekTs;
        public long monthTs;

        public int For(RankPeriod p)
        {
            switch (p)
            {
                case RankPeriod.Day: return day;
                case RankPeriod.Week: return week;
                default: return month;
            }
        }

        public long TimestampFor(RankPeriod p)
        {
            switch (p)
            {
                case RankPeriod.Day: return dayTs;
                case RankPeriod.Week: return weekTs;
                default: return monthTs;
            }
        }
    }

    static RankBridge _i;
    RankLedger _ledger;
    bool _loaded;
    bool _ledgerDirty;
    bool _pushing;
    float _sampleTimer;
    float _persistTimer;
    float _lastPushTime = -999f;
    int _lastCleanupTotal = -1;
    int _lastTrashMeets = -1;
    float _lastSampleRealtime;
    int _lastLedgerDay;
    string _lastPushSignature = "";

    public static RankBridge I => _i;

    public static RankBridge Ensure()
    {
        if (_i != null) return _i;
        var host = GameObject.Find("RankBridgeHost");
        if (host == null)
        {
            host = new GameObject("RankBridgeHost");
            DontDestroyOnLoad(host);
        }
        _i = host.GetComponent<RankBridge>();
        if (_i == null) _i = host.AddComponent<RankBridge>();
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
        LoadLedger();
    }

    void Start()
    {
        LoadLedger();
        ReconcileLedgerWithSave("boot");
        SampleNow(true);
        PersistLedger();
        PushAll("boot");
    }

    void OnDestroy()
    {
        if (_i == this)
        {
            PersistLedger();
            _i = null;
        }
    }

    void OnApplicationPause(bool pause)
    {
        if (pause)
        {
            SampleNow(true);
            PersistLedger();
        }
        else
        {
            ResetSampleBaseline();
            SampleNow(true);
            ReconcileLedgerWithSave("resume");
            PushAll("resume");
        }
    }

    void OnApplicationQuit()
    {
        SampleNow(true);
        PersistLedger();
    }

    void Update()
    {
        _sampleTimer += Time.unscaledDeltaTime;
        if (_sampleTimer >= SampleInterval)
        {
            _sampleTimer = 0f;
            SampleNow(false);
        }

        _persistTimer += Time.unscaledDeltaTime;
        if (_persistTimer >= 30f)
        {
            _persistTimer = 0f;
            if (_ledgerDirty) PersistLedger();
        }

        if (Time.unscaledTime - _lastPushTime >= PeriodicPushInterval)
        {
            string sig = BuildSignature();
            if (sig != _lastPushSignature)
            {
                _lastPushTime = Time.unscaledTime;
                PushAll("periodic");
            }
        }
    }

    public static string KeyFor(RankMetric metric)
    {
        switch (metric)
        {
            case RankMetric.Depth: return KeyDepth;
            case RankMetric.Droplets: return KeyDroplets;
            case RankMetric.Tide: return KeyTide;
            default: return KeyCleanup;
        }
    }

    public static string PeriodKey(RankPeriod p)
    {
        switch (p)
        {
            case RankPeriod.Day: return "day";
            case RankPeriod.Week: return "week";
            default: return "total";
        }
    }

    public static string MetricLabel(RankMetric m)
    {
        switch (m)
        {
            case RankMetric.Depth: return "深度";
            case RankMetric.Droplets: return "水滴";
            case RankMetric.Tide: return "潮涌";
            default: return "清理";
        }
    }

    public static string UnitFor(RankMetric m)
    {
        switch (m)
        {
            case RankMetric.Depth: return "米";
            case RankMetric.Droplets: return "滴";
            case RankMetric.Tide: return "滴";
            default: return "件";
        }
    }

    // ——————————————————— 日账本 ———————————————————

    void LoadLedger()
    {
        if (_loaded) return;
        _loaded = true;
        _ledger = new RankLedger();
        try
        {
            string raw = PlayerPrefs.GetString(PrefLedger, "");
            if (!string.IsNullOrEmpty(raw))
            {
                var parsed = JsonUtility.FromJson<RankLedger>(raw);
                if (parsed != null && parsed.entries != null)
                    _ledger = parsed;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[RankBridge] 账本读取失败：" + e.Message);
            _ledger = new RankLedger();
        }
        if (_ledger.entries == null) _ledger.entries = new List<RankDayEntry>();
        ValidateLedger();
    }

    static float MaxDepthValue => DriftSystem.TotalSpan + DriftSystem.EndDepth;

    static bool BeijingDayRangeUnix(int dayKey, out long start, out long end)
    {
        start = end = 0;
        if (!SignInState.IsValidDayKey(dayKey)) return false;
        var dt = new DateTime(dayKey / 10000, (dayKey / 100) % 100, dayKey % 100);
        var off = TimeSpan.FromHours(8);
        start = new DateTimeOffset(dt, off).ToUnixTimeSeconds();
        end = new DateTimeOffset(dt.AddDays(1), off).ToUnixTimeSeconds();
        return true;
    }

    static int AddDayKey(int dayKey, int delta)
    {
        if (!SignInState.IsValidDayKey(dayKey)) return dayKey;
        var dt = new DateTime(dayKey / 10000, (dayKey / 100) % 100, dayKey % 100).AddDays(delta);
        return dt.Year * 10000 + dt.Month * 100 + dt.Day;
    }

    /// <summary>按日合并重复项后逐条校验；任何超限只裁到边界或丢弃，并写日志。</summary>
    void ValidateLedger()
    {
        int today = BeijingDayKeyNow();
        long now = NowUnix();
        int oldest = AddDayKey(today, -LedgerMaxAgeDays);
        float depthCeiling = MaxDepthValue;
        var byDay = new Dictionary<int, RankDayEntry>();
        var dedup = new HashSet<int>();
        int dropped = 0;
        int changedCount = 0;

        for (int i = 0; i < _ledger.entries.Count; i++)
        {
            var raw = _ledger.entries[i];
            if (raw == null) { dropped++; continue; }
            if (!SignInState.IsValidDayKey(raw.day) || raw.day > today || raw.day < oldest)
            {
                Debug.LogWarning("[RankBridge] 丢弃非法日期账本条目 day=" + raw.day);
                dropped++;
                continue;
            }
            int drops = raw.dropsGain;
            if (drops < 0 || drops > MaxDailyDropsGain)
            {
                Debug.LogWarning("[RankBridge] 裁剪 dropsGain day=" + raw.day + " value=" + drops);
                drops = Mathf.Clamp(drops, 0, MaxDailyDropsGain);
                changedCount++;
            }
            float depth = raw.depthMax;
            if (float.IsNaN(depth) || float.IsInfinity(depth) || depth < 0f || depth > depthCeiling + 0.01f)
            {
                Debug.LogWarning("[RankBridge] 裁剪 depthMax day=" + raw.day + " value=" + depth);
                if (float.IsNaN(depth) || float.IsInfinity(depth) || depth < 0f) depth = 0f;
                else depth = depthCeiling;
                changedCount++;
            }
            bool active = depth > 0.01f || drops > 0 || raw.meetsGain > 0 || raw.tideBest > 0;
            long start, end;
            BeijingDayRangeUnix(raw.day, out start, out end);
            long updatedAt = raw.updatedAt;
            if (active && (updatedAt <= 0 || updatedAt < start || updatedAt >= end || updatedAt > now + TimestampToleranceSeconds))
            {
                Debug.LogWarning("[RankBridge] 丢弃时间戳不属于当日的账本条目 day=" + raw.day + " ts=" + updatedAt);
                dropped++;
                continue;
            }
            if (updatedAt != 0 && (updatedAt < start || updatedAt >= end || updatedAt > now + TimestampToleranceSeconds))
            {
                updatedAt = 0;
                changedCount++;
            }
            int baseline = Mathf.Clamp(raw.cleanupBaseline, 0, SleepBugSave.MaxCleanupTotal);
            if (baseline != raw.cleanupBaseline) changedCount++;
            int meets = raw.meetsGain;
            if (meets < 0 || meets > MaxDailyMeetsGain)
            {
                Debug.LogWarning("[RankBridge] 裁剪 meetsGain day=" + raw.day + " value=" + meets);
                meets = Mathf.Clamp(meets, 0, MaxDailyMeetsGain);
                changedCount++;
            }
            int meetsBaseline = Mathf.Clamp(raw.meetsBaseline, 0, MaxTotalTrashMeets);
            if (meetsBaseline != raw.meetsBaseline) changedCount++;
            int tide = raw.tideBest;
            if (tide < 0 || tide > MaxTideBest)
            {
                Debug.LogWarning("[RankBridge] 裁剪 tideBest day=" + raw.day + " value=" + tide);
                tide = Mathf.Clamp(tide, 0, MaxTideBest);
                changedCount++;
            }

            RankDayEntry merged;
            if (!byDay.TryGetValue(raw.day, out merged))
            {
                merged = new RankDayEntry
                {
                    day = raw.day,
                    depthMax = depth,
                    dropsGain = drops,
                    updatedAt = updatedAt,
                    cleanupBaseline = baseline,
                    meetsGain = meets,
                    meetsBaseline = meetsBaseline,
                    tideBest = tide,
                };
                byDay[raw.day] = merged;
                dedup.Add(raw.day);
            }
            else
            {
                // 同日重复项取较大值但绝不相加，避免重复条目虚增。
                merged.depthMax = Mathf.Max(merged.depthMax, depth);
                merged.dropsGain = Mathf.Max(merged.dropsGain, drops);
                merged.updatedAt = Math.Max(merged.updatedAt, updatedAt);
                merged.cleanupBaseline = Mathf.Max(merged.cleanupBaseline, baseline);
                merged.meetsGain = Mathf.Max(merged.meetsGain, meets);
                merged.meetsBaseline = Mathf.Max(merged.meetsBaseline, meetsBaseline);
                merged.tideBest = Mathf.Max(merged.tideBest, tide);
                if (!dedup.Add(raw.day)) dropped++;
            }
        }

        _ledger.entries.Clear();
        foreach (var kv in byDay) _ledger.entries.Add(kv.Value);
        _ledger.entries.Sort((a, b) => a.day.CompareTo(b.day));
        if (dropped > 0 || changedCount > 0)
        {
            _ledgerDirty = true;
            Debug.LogWarning("[RankBridge] 账本校验完成 dropped=" + dropped + " clamped=" + changedCount);
        }
    }

    void PersistLedger()
    {
        LoadLedger();
        try
        {
            PlayerPrefs.SetString(PrefLedger, JsonUtility.ToJson(_ledger));
            PlayerPrefs.Save();
            _ledgerDirty = false;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[RankBridge] 账本写入失败：" + e.Message);
        }
    }

    static int BeijingDayKeyNow(DateTimeOffset now)
    {
        var bj = now.ToUniversalTime().AddSeconds(BeijingOffsetSeconds);
        return bj.Year * 10000 + bj.Month * 100 + bj.Day;
    }

    static int BeijingDayKeyNow()
    {
        return BeijingDayKeyNow(DateTimeOffset.UtcNow);
    }

    static long NowUnix()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    RankDayEntry EnsureTodayEntry(int today, int cleanupTotal, int trashMeets)
    {
        RankDayEntry entry = null;
        for (int i = 0; i < _ledger.entries.Count; i++)
        {
            if (_ledger.entries[i] != null && _ledger.entries[i].day == today)
            {
                entry = _ledger.entries[i];
                break;
            }
        }
        if (entry == null)
        {
            entry = new RankDayEntry
            {
                day = today,
                depthMax = 0f,
                dropsGain = 0,
                updatedAt = 0,
                cleanupBaseline = cleanupTotal,
                meetsGain = 0,
                meetsBaseline = trashMeets,
                tideBest = 0,
            };
            _ledger.entries.Add(entry);
            _ledgerDirty = true;
            PruneLedger(today);
        }
        return entry;
    }

    void PruneLedger(int today)
    {
        // 保留最近 LedgerKeepDays 天（按日期键排序后截断）
        _ledger.entries.RemoveAll(e => e == null || e.day <= 0);
        _ledger.entries.Sort((a, b) => a.day.CompareTo(b.day));
        int minDayKey = today;
        if (SignInState.IsValidDayKey(today))
        {
            var d = new DateTime(today / 10000, (today / 100) % 100, today % 100);
            d = d.AddDays(-LedgerKeepDays);
            minDayKey = d.Year * 10000 + d.Month * 100 + d.Day;
        }
        while (_ledger.entries.Count > 0 && _ledger.entries[0].day < minDayKey)
            _ledger.entries.RemoveAt(0);

        // 简单上限保护
        while (_ledger.entries.Count > LedgerKeepDays * 2)
            _ledger.entries.RemoveAt(0);
    }

    static float CurrentRoseMeters()
    {
        var drift = DriftSystem.Instance;
        if (drift != null)
            return Mathf.Max(0f, DriftSystem.TotalSpan + drift.Depth);
        var save = SleepBugSave.I;
        if (save != null && save.Data != null)
            return Mathf.Max(0f, DriftSystem.TotalSpan + save.Data.depthM);
        return 0f;
    }

    void ResetSampleBaseline()
    {
        _lastCleanupTotal = -1;
        _lastTrashMeets = -1;
        _lastLedgerDay = 0;
    }

    /// <summary>账本只作存档的派生视图：修正方向永远是账本向存档靠拢，不回写存档。</summary>
    void ReconcileLedgerWithSave(string reason)
    {
        LoadLedger();
        var save = SleepBugSave.I;
        if (save == null || save.Data == null) return;
        int today = BeijingDayKeyNow();
        long now = NowUnix();
        int current = Mathf.Clamp(save.CleanupTotal, 0, SleepBugSave.MaxCleanupTotal);
        int trashMeets = Mathf.Clamp(save.TotalTrashMeets(), 0, MaxTotalTrashMeets);
        var entry = EnsureTodayEntry(today, current, trashMeets);
        if (entry == null) return;
        bool changed = false;

        int baseline = entry.cleanupBaseline;
        if (baseline <= 0)
        {
            baseline = entry.dropsGain > 0 ? Mathf.Max(0, current - entry.dropsGain) : current;
            entry.cleanupBaseline = baseline;
            changed = true;
        }

        int expected;
        if (current < baseline)
        {
            Debug.LogWarning("[RankBridge] cleanupTotal 回退，按存档重置今日水滴账本 current=" + current + " baseline=" + baseline);
            expected = 0;
            entry.cleanupBaseline = current;
            changed = true;
        }
        else
        {
            expected = Mathf.Clamp(current - baseline, 0, MaxDailyDropsGain);
        }
        if (entry.dropsGain != expected)
        {
            Debug.LogWarning("[RankBridge] 今日 dropsGain 与存档不一致，按存档修正 " + entry.dropsGain + "→" + expected + " reason=" + reason);
            entry.dropsGain = expected;
            changed = true;
        }

        int meetsBaseline = entry.meetsBaseline;
        if (meetsBaseline <= 0)
        {
            meetsBaseline = entry.meetsGain > 0 ? Mathf.Max(0, trashMeets - entry.meetsGain) : trashMeets;
            entry.meetsBaseline = meetsBaseline;
            changed = true;
        }
        int expectedMeets;
        if (trashMeets < meetsBaseline)
        {
            Debug.LogWarning("[RankBridge] TotalTrashMeets 回退，按存档重置今日清理账本 current=" + trashMeets + " baseline=" + meetsBaseline);
            expectedMeets = 0;
            entry.meetsBaseline = trashMeets;
            changed = true;
        }
        else
        {
            expectedMeets = Mathf.Clamp(trashMeets - meetsBaseline, 0, MaxDailyMeetsGain);
        }
        if (entry.meetsGain != expectedMeets)
        {
            Debug.LogWarning("[RankBridge] 今日 meetsGain 与存档不一致，按存档修正 " + entry.meetsGain + "→" + expectedMeets + " reason=" + reason);
            entry.meetsGain = expectedMeets;
            changed = true;
        }

        float lifetimeMax = Mathf.Max(0f, save.Data.totalRisenM);
        float depthCeiling = Mathf.Min(MaxDepthValue, lifetimeMax);
        if (entry.depthMax > depthCeiling + 0.01f || float.IsNaN(entry.depthMax) || float.IsInfinity(entry.depthMax))
        {
            Debug.LogWarning("[RankBridge] depthMax 超过存档深度记录，裁剪 " + entry.depthMax + "→" + depthCeiling);
            entry.depthMax = depthCeiling;
            changed = true;
        }
        float currentRose = CurrentRoseMeters();
        if (currentRose > entry.depthMax + 0.001f)
        {
            entry.depthMax = Mathf.Min(currentRose, MaxDepthValue);
            changed = true;
        }
        if (changed)
        {
            if (entry.depthMax > 0.01f || entry.dropsGain > 0 || entry.meetsGain > 0 || entry.tideBest > 0)
                entry.updatedAt = now;
            _ledgerDirty = true;
        }
        // 账本现在已经对齐到这只存档，采样从当前值继续，避免下一帧把同一段增量再加一次。
        _lastLedgerDay = today;
        _lastCleanupTotal = current;
        _lastTrashMeets = trashMeets;
        _lastSampleRealtime = Time.realtimeSinceStartup;
    }

    /// <summary>采样当前运行数据到日账本（每 0.5s / 打开面板 / 切后台）。</summary>
    public void SampleNow(bool forcePersist)
    {
        LoadLedger();
        var save = SleepBugSave.I;
        if (save == null && forcePersist)
        {
            save = SleepBugSave.Ensure();
        }
        if (save == null || save.Data == null)
        {
            // 拿不到有效存档时跳过本次采样：绝不能用 0 建立基线，也不写日账本条目。
            if (forcePersist) PersistLedger();
            return;
        }
        int cleanupTotal = Mathf.Clamp(save.CleanupTotal, 0, SleepBugSave.MaxCleanupTotal);
        int trashMeets = Mathf.Clamp(save.TotalTrashMeets(), 0, MaxTotalTrashMeets);

        int today = BeijingDayKeyNow();
        long now = NowUnix();
        float realtime = Time.realtimeSinceStartup;
        var entry = EnsureTodayEntry(today, cleanupTotal, trashMeets);
        bool changed = false;
        bool dayOrBaselineReset = _lastLedgerDay != today || _lastCleanupTotal < 0;
        float elapsed = Mathf.Max(0f, realtime - _lastSampleRealtime);

        if (dayOrBaselineReset)
        {
            // 跨进程/跨日/恢复后的第一帧只建立基线，不能把历史差值当作今天所得。
            _lastLedgerDay = today;
            _lastCleanupTotal = cleanupTotal;
            _lastSampleRealtime = realtime;
            if (entry.cleanupBaseline <= 0)
            {
                entry.cleanupBaseline = cleanupTotal;
                _ledgerDirty = true;
            }
        }
        else if (cleanupTotal < _lastCleanupTotal)
        {
            // 调试重置/回档：重置基线，不记负增量。
            _lastCleanupTotal = cleanupTotal;
            _lastSampleRealtime = realtime;
            if (entry.cleanupBaseline != cleanupTotal)
            {
                entry.cleanupBaseline = cleanupTotal;
                _ledgerDirty = true;
            }
        }
        else
        {
            int delta = cleanupTotal - _lastCleanupTotal;
            _lastSampleRealtime = realtime;
            _lastCleanupTotal = cleanupTotal;
            if (delta > 0)
            {
                int maxDelta = Mathf.CeilToInt(elapsed * MaxSampleDropsPerSecond) + 50;
                if (delta > maxDelta)
                {
                    Debug.LogWarning("[RankBridge] 单次采样水滴增量异常，已裁剪 delta=" + delta + " max=" + maxDelta);
                    // 超限视为基线不连续：本次不计入 dropsGain，保留已合法记录，只把基线下移对齐到当前总账。
                    entry.cleanupBaseline = Mathf.Clamp(cleanupTotal - entry.dropsGain, 0, SleepBugSave.MaxCleanupTotal);
                    _lastCleanupTotal = cleanupTotal;
                    _lastSampleRealtime = realtime;
                    entry.updatedAt = now;
                    changed = true;
                }
                else
                {
                    int room = Mathf.Max(0, MaxDailyDropsGain - entry.dropsGain);
                    if (delta > room)
                    {
                        Debug.LogWarning("[RankBridge] 单日水滴账本达到上限，丢弃超出部分");
                        delta = room;
                    }
                    if (delta > 0)
                    {
                        entry.dropsGain += delta;
                        entry.updatedAt = now;
                        changed = true;
                    }
                }
            }
        }

        // 清理榜：TotalTrashMeets() 增量（点击垃圾次数），口径同图鉴遇见次数合计。
        if (dayOrBaselineReset || _lastTrashMeets < 0)
        {
            // 跨进程/跨日/恢复后的第一帧只建立基线，历史 meets 不回填日账本。
            _lastTrashMeets = trashMeets;
            if (entry.meetsBaseline <= 0 && trashMeets > 0)
            {
                entry.meetsBaseline = trashMeets;
                _ledgerDirty = true;
            }
        }
        else if (trashMeets < _lastTrashMeets)
        {
            // 调试重置/回档：重置基线，不记负增量。
            _lastTrashMeets = trashMeets;
            if (entry.meetsBaseline != trashMeets)
            {
                entry.meetsBaseline = trashMeets;
                _ledgerDirty = true;
            }
        }
        else
        {
            int meetsDelta = trashMeets - _lastTrashMeets;
            _lastTrashMeets = trashMeets;
            if (meetsDelta > 0)
            {
                int maxMeetsDelta = Mathf.CeilToInt(elapsed * MaxSampleMeetsPerSecond) + 5;
                if (meetsDelta > maxMeetsDelta)
                {
                    Debug.LogWarning("[RankBridge] 单次采样清理增量异常，已裁剪 delta=" + meetsDelta + " max=" + maxMeetsDelta);
                    // 超限视为基线不连续：本次不计入 meetsGain，保留已合法记录，只把基线下移对齐到当前总账。
                    entry.meetsBaseline = Mathf.Clamp(trashMeets - entry.meetsGain, 0, MaxTotalTrashMeets);
                    _lastTrashMeets = trashMeets;
                    _lastSampleRealtime = realtime;
                    entry.updatedAt = now;
                    changed = true;
                }
                else
                {
                    int room = Mathf.Max(0, MaxDailyMeetsGain - entry.meetsGain);
                    if (meetsDelta > room)
                    {
                        Debug.LogWarning("[RankBridge] 单日清理账本达到上限，丢弃超出部分");
                        meetsDelta = room;
                    }
                    if (meetsDelta > 0)
                    {
                        entry.meetsGain += meetsDelta;
                        entry.updatedAt = now;
                        changed = true;
                    }
                }
            }
        }

        float rose = Mathf.Clamp(CurrentRoseMeters(), 0f, MaxDepthValue);
        if (rose > entry.depthMax + 0.001f)
        {
            entry.depthMax = rose;
            entry.updatedAt = now;
            changed = true;
        }

        if (changed) _ledgerDirty = true;
        if (forcePersist) PersistLedger();
    }

    // ——————————————————— 一次性奖励显式入账 ———————————————————

    /// <summary>
    /// 一次性奖励显式入账：绕过采样速率护栏，直接累加今日账本 dropsGain（受单日上限裁剪），
    /// 并把采样基线对齐到当前总账，保证下次采样不会把本笔奖励再重复计入。
    /// 仅用于单次、成笔发放的奖励（宝箱/奇观/结算/签到等）；局内游玩收集仍走采样护栏。
    /// </summary>
    public void RecordDropGain(int amount, string reason)
    {
        if (amount <= 0) return;
        LoadLedger();
        var save = SleepBugSave.I != null ? SleepBugSave.I : SleepBugSave.Ensure();
        if (save == null || save.Data == null) return;
        int cleanupTotal = Mathf.Clamp(save.CleanupTotal, 0, SleepBugSave.MaxCleanupTotal);
        int trashMeets = Mathf.Clamp(save.TotalTrashMeets(), 0, MaxTotalTrashMeets);
        int today = BeijingDayKeyNow();
        long now = NowUnix();
        var entry = EnsureTodayEntry(today, cleanupTotal, trashMeets);
        if (entry == null) return;

        int room = Mathf.Max(0, MaxDailyDropsGain - entry.dropsGain);
        int granted = amount;
        if (granted > room)
        {
            Debug.LogWarning("[RankBridge] 显式水滴账本达到单日上限，裁剪 amount=" + amount + " room=" + room + " reason=" + reason);
            granted = room;
        }
        if (granted > 0)
        {
            entry.dropsGain += granted;
            entry.updatedAt = now;
        }
        // 基线对齐（与 ReconcileLedgerWithSave / SampleNow 同口径）：
        // cleanupBaseline = 当前总账 - 今日已记水滴，使总账与账本保持同一处基线，
        // 下次采样增量从当前总账起算，不会把本笔显式入账再算一遍。
        entry.cleanupBaseline = Mathf.Clamp(cleanupTotal - entry.dropsGain, 0, SleepBugSave.MaxCleanupTotal);
        _lastLedgerDay = today;
        _lastCleanupTotal = cleanupTotal;
        _lastSampleRealtime = Time.realtimeSinceStartup;
        _ledgerDirty = true;
        Debug.Log("[RankBridge] 显式水滴入账 amount=" + granted + " reason=" + reason + " dropsGain=" + entry.dropsGain);
    }

    // ——————————————————— 潮涌单局最佳 ———————————————————

    /// <summary>
    /// 潮涌井完整打完一局后写入单局最佳水滴：今日账本与生涯存档均取 Max，绝不累加。
    /// 只记录最终实际入账的总分（含广告翻倍），中途退出不调用。
    /// </summary>
    public void RecordTideBest(int score)
    {
        if (score <= 0) return;
        if (score > MaxTideBest)
        {
            Debug.LogWarning("[RankBridge] 潮涌单局最佳越界，已裁剪 score=" + score + " max=" + MaxTideBest);
            score = MaxTideBest;
        }
        LoadLedger();
        var save = SleepBugSave.I != null ? SleepBugSave.I : SleepBugSave.Ensure();
        int cleanupTotal = save != null ? Mathf.Clamp(save.CleanupTotal, 0, SleepBugSave.MaxCleanupTotal) : 0;
        int trashMeets = save != null ? Mathf.Clamp(save.TotalTrashMeets(), 0, MaxTotalTrashMeets) : 0;
        int today = BeijingDayKeyNow();
        long now = NowUnix();
        var entry = EnsureTodayEntry(today, cleanupTotal, trashMeets);
        if (entry != null && score > entry.tideBest)
        {
            entry.tideBest = score;
            entry.updatedAt = now;
        }
        if (save != null)
        {
            int best = Mathf.Max(save.TideBest, score);
            if (best > save.TideBest) save.SetTideBest(best);
        }
        _ledgerDirty = true;
    }

    // ——————————————————— 窗口聚合 ———————————————————

    static bool TryDayDate(int dayKey, out DateTime dt)
    {
        dt = default(DateTime);
        if (!SignInState.IsValidDayKey(dayKey)) return false;
        dt = new DateTime(dayKey / 10000, (dayKey / 100) % 100, dayKey % 100);
        return true;
    }

    static int DayKeyOf(DateTime dt)
    {
        return dt.Year * 10000 + dt.Month * 100 + dt.Day;
    }

    /// <summary>北京时间周起始（周一）。</summary>
    public static int WeekStartDayKey(int todayKey)
    {
        if (!TryDayDate(todayKey, out DateTime dt)) return todayKey;
        int dow = (int)dt.DayOfWeek; // Sunday=0, Monday=1 …
        int offset = (dow + 6) % 7;
        return DayKeyOf(dt.AddDays(-offset));
    }

    /// <summary>北京时间月起始（1 日）。</summary>
    public static int MonthStartDayKey(int todayKey)
    {
        if (!TryDayDate(todayKey, out DateTime dt)) return todayKey;
        return dt.Year * 10000 + dt.Month * 100 + 1;
    }

    RankDayEntry FindEntry(int day)
    {
        for (int i = 0; i < _ledger.entries.Count; i++)
            if (_ledger.entries[i] != null && _ledger.entries[i].day == day)
                return _ledger.entries[i];
        return null;
    }

    /// <summary>取指定指标在日/周/总三个周期的值（窗口按北京日汇总）。</summary>
    public RankValues GetMyValues(RankMetric metric)
    {
        LoadLedger();
        int today = BeijingDayKeyNow();
        int weekStart = WeekStartDayKey(today);
        int monthStart = MonthStartDayKey(today);

        int dayDepth = 0, weekDepth = 0, monthDepth = 0;
        int dayDrops = 0, weekDrops = 0;
        int dayMeets = 0, weekMeets = 0;
        int dayTide = 0, weekTide = 0;
        long dayTs = 0, weekTs = 0, monthTs = 0;

        for (int i = 0; i < _ledger.entries.Count; i++)
        {
            var e = _ledger.entries[i];
            if (e == null || e.day <= 0 || e.day > today) continue;
            bool active = e.depthMax > 0.01f || e.dropsGain > 0 || e.meetsGain > 0 || e.tideBest > 0;
            if (!active) continue;

            int depthInt = Mathf.RoundToInt(Mathf.Max(0f, e.depthMax));
            int meets = Mathf.Max(0, e.meetsGain);
            int tide = Mathf.Max(0, e.tideBest);
            if (e.day == today)
            {
                dayDepth = Mathf.Max(dayDepth, depthInt);
                dayDrops += Mathf.Max(0, e.dropsGain);
                dayMeets += meets;
                dayTide = Mathf.Max(dayTide, tide);
                if (e.updatedAt > dayTs) dayTs = e.updatedAt;
            }
            if (e.day >= weekStart)
            {
                weekDepth = Mathf.Max(weekDepth, depthInt);
                weekDrops += Mathf.Max(0, e.dropsGain);
                weekMeets += meets;
                weekTide = Mathf.Max(weekTide, tide);
                if (e.updatedAt > weekTs) weekTs = e.updatedAt;
            }
            if (e.day >= monthStart)
            {
                monthDepth = Mathf.Max(monthDepth, depthInt);
                if (e.updatedAt > monthTs) monthTs = e.updatedAt;
            }
        }

        var v = new RankValues();
        if (metric == RankMetric.Depth)
        {
            v.day = dayDepth; v.week = weekDepth; v.month = monthDepth;
            v.dayTs = dayTs; v.weekTs = weekTs; v.monthTs = monthTs;
        }
        else if (metric == RankMetric.Droplets)
        {
            var save = SleepBugSave.I != null ? SleepBugSave.I : SleepBugSave.Ensure();
            // SleepBugSave.MaxDroplets 为私有常量，这里用同一上限 999999 夹取当前余额。
            int balance = save != null && save.Data != null ? Mathf.Clamp(save.Data.droplet, 0, 999999) : 0;
            // 水滴榜：总榜口径为当前余额 droplet（与 HUD 一致，消费会减少）；
            // 日/周仍保留账本窗口增量，供开放数据域 KV 使用。
            v.day = dayDrops; v.week = weekDrops; v.month = balance;
            v.dayTs = dayTs; v.weekTs = weekTs;
            v.monthTs = balance > 0 ? NowUnix() : 0;
        }
        else if (metric == RankMetric.Tide)
        {
            var save = SleepBugSave.I != null ? SleepBugSave.I : SleepBugSave.Ensure();
            int best = save != null ? Mathf.Clamp(save.TideBest, 0, MaxTideBest) : 0;
            best = Mathf.Max(best, Mathf.Max(dayTide, weekTide));
            // 潮涌榜：日/周为窗口内各日最佳一局中的最高；总榜为生涯历史最佳单局。
            v.day = dayTide; v.week = weekTide; v.month = best;
            v.dayTs = dayTs; v.weekTs = weekTs;
            v.monthTs = best > 0 ? NowUnix() : 0;
        }
        else
        {
            var save = SleepBugSave.I != null ? SleepBugSave.I : SleepBugSave.Ensure();
            int total = save != null ? save.TotalTrashMeets() : 0;
            total = Mathf.Clamp(total, 0, MaxTotalTrashMeets);
            // 清理榜：日/周为窗口内点击垃圾次数（meetsGain），总榜为生涯遇见次数合计 TotalTrashMeets()
            v.day = dayMeets; v.week = weekMeets; v.month = total;
            v.dayTs = dayTs; v.weekTs = weekTs;
            v.monthTs = total > 0 ? NowUnix() : 0;
        }
        return v;
    }

    public int GetMyValue(RankMetric metric, RankPeriod period)
    {
        return GetMyValues(metric).For(period);
    }

    // ——————————————————— 上传开放数据域 KV ———————————————————

    string BuildSignature()
    {
        var sb = new StringBuilder();
        for (int m = 0; m < 4; m++)
        {
            var v = GetMyValues((RankMetric)m);
            sb.Append(v.day).Append(',').Append(v.week).Append(',').Append(v.month).Append(';');
        }
        return sb.ToString();
    }

    /// <summary>打开榜面板时调用：强制采样、落盘并上传最新三指标 KV。</summary>
    public void OnRankPanelOpened()
    {
        LoadLedger();
        ReconcileLedgerWithSave("open-panel");
        SampleNow(true);
        PersistLedger();
        PushAll("open-panel", force: true);
    }

    /// <summary>上传三个指标 key 到开放数据域 KV（wxgame 标准结构 + stats 周期明细）。</summary>
    public void PushAll(string reason, bool force = false)
    {
        if (_pushing) return;
        var guardSave = SleepBugSave.I;
        if (guardSave != null && guardSave.IsRestricted)
        {
            Debug.LogWarning("[RankBridge] 存档受限，跳过上传 reason=" + reason);
            return;
        }
        SampleNow(false);
        long now = NowUnix();
        if (!force && _lastPushTime >= 0f && Time.unscaledTime - _lastPushTime < 2f)
            return;

        string depthVal = BuildMetricValue(RankMetric.Depth, now);
        string dropVal = BuildMetricValue(RankMetric.Droplets, now);
        string cleanupVal = BuildMetricValue(RankMetric.Cleanup, now);
        string tideVal = BuildMetricValue(RankMetric.Tide, now);
        string sig = BuildSignature();

        // 同步上报服务端全服总榜（一期只收总榜 .month 生涯值）；失败不阻断主流程。
        RankServer.UploadMyRank();

#if (UNITY_WEBGL || WEIXINMINIGAME) && !UNITY_EDITOR
        _pushing = true;
        try
        {
            WX.SetUserCloudStorage(new SetUserCloudStorageOption
            {
                KVDataList = new KVData[]
                {
                    new KVData { key = KeyDepth, value = depthVal },
                    new KVData { key = KeyDroplets, value = dropVal },
                    new KVData { key = KeyCleanup, value = cleanupVal },
                    new KVData { key = KeyTide, value = tideVal },
                },
                success = _ =>
                {
                    _pushing = false;
                    _lastPushTime = Time.unscaledTime;
                    _lastPushSignature = sig;
                    Debug.Log("[RankBridge] push ok reason=" + reason + " sig=" + sig);
                },
                fail = err =>
                {
                    _pushing = false;
                    Debug.LogWarning("[RankBridge] push fail reason=" + reason + " err=" + (err != null ? err.errMsg : "?"));
                }
            });
        }
        catch (Exception e)
        {
            _pushing = false;
            Debug.LogWarning("[RankBridge] push exception: " + e.Message);
        }
#else
        _lastPushTime = Time.unscaledTime;
        _lastPushSignature = sig;
        Debug.Log("[RankBridge][Stub] push reason=" + reason + " sig=" + sig +
                  "\n  " + KeyDepth + "=" + depthVal +
                  "\n  " + KeyDroplets + "=" + dropVal +
                  "\n  " + KeyCleanup + "=" + cleanupVal +
                  "\n  " + KeyTide + "=" + tideVal);
#endif
    }

    public string BuildMetricValue(RankMetric metric, long updateUnix)
    {
        var v = GetMyValues(metric);
        int primary = v.month;
        return BuildWxgameValue(primary, updateUnix, v);
    }

    /// <summary>
    /// 单 key 的 value：wxgame（score/update_time 供微信游戏中心标准结构，秒）+ stats 周期明细。
    /// wxgame 同级允许开发者自定义字段（见微信开放数据域模板注释）。
    /// </summary>
    public static string BuildWxgameValue(int score, long updateUnix, RankValues values)
    {
        score = Mathf.Max(0, score);
        return "{\"wxgame\":{\"score\":" + score.ToString(CultureInfo.InvariantCulture) +
               ",\"update_time\":" + updateUnix.ToString(CultureInfo.InvariantCulture) + "}" +
               ",\"stats\":{" +
               "\"day\":{\"v\":" + Mathf.Max(0, values.day).ToString(CultureInfo.InvariantCulture) +
               ",\"ts\":" + values.dayTs.ToString(CultureInfo.InvariantCulture) + "}," +
               "\"week\":{\"v\":" + Mathf.Max(0, values.week).ToString(CultureInfo.InvariantCulture) +
               ",\"ts\":" + values.weekTs.ToString(CultureInfo.InvariantCulture) + "}," +
               "\"month\":{\"v\":" + Mathf.Max(0, values.month).ToString(CultureInfo.InvariantCulture) +
               ",\"ts\":" + values.monthTs.ToString(CultureInfo.InvariantCulture) + "}," +
               "\"total\":{\"v\":" + Mathf.Max(0, values.month).ToString(CultureInfo.InvariantCulture) +
               ",\"ts\":" + values.monthTs.ToString(CultureInfo.InvariantCulture) + "}" +
               "}}";
    }
}
