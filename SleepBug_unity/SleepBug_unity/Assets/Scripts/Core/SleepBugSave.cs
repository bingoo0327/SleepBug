using System;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// 深度 + 水滴完整存档（JSON + 简易校验和）。
/// 路径：Application.persistentDataPath/save.json
/// 每 10 秒脏写；收集/消费/切后台立即写。
/// </summary>
[DefaultExecutionOrder(-130)]
public class SleepBugSave : MonoBehaviour
{
    public const int Version = 10;
    const string FileName = "save.json";
    const string PrefLegacyDrops = "sb_drops";
    const float AutoSaveSeconds = 10f;
    const int MaxDroplets = 999999;
    /// <summary>生涯累计清理量上限（与余额解耦，防溢出护栏）。</summary>
    public const int MaxCleanupTotal = 99999999;
    const int Salt = unchecked((int)0x5BEEF007);

    /// <summary>离线整小时 → 可收集垃圾件数（收益克制）。</summary>
    public const int OfflineTrashPerHour = 1;
    public const int OfflineTrashMax = 6;
    /// <summary>潮涌体力上限（可玩次数）；2026-12-01 由 5 回落到 3，回到 doc18/35 的稀缺设计。</summary>
    public const int TideStaminaMax = 3;
    public const int TideStaminaSeconds = 2 * 3600;
    /// <summary>旧版体力上限，仅用于「损坏存档是否仍可保留」的宽松判定；迁移/Clamp 会收敛到 TideStaminaMax。</summary>
    const int TideStaminaLegacyMax = 5;
    /// <summary>潮涌井底栏解锁所需水滴（生涯累计获得，约点 3 件垃圾）。</summary>
    public const int TideUnlockDrops = 10;
    /// <summary>排行奖杯解锁：已上浮进度达到此比例。</summary>
    public const float RankUnlockProgress = 0.05f;

    [Serializable]
    public class SaveData
    {
        public int version = Version;
        public float depthM = DriftSystem.StartDepth;
        public float totalRisenM;
        public int droplet;
        public int clearCount;
        public long lastSaveAt;
        public long lastOnlineAt;
        /// <summary>bottle / can / bag / driftBottle 累计收集次数。</summary>
        public int trashBottle;
        public int trashCan;
        public int trashBag;
        public int trashDrift;
        /// <summary>点击荧光小虾累计次数（事件图鉴）。</summary>
        public int xiaMeet;
        /// <summary>生涯累计获得水滴（清理总量榜，消费不扣）。</summary>
        public int cleanupTotal;
        /// <summary>潮涌体力 0–TideStaminaMax（可玩次数）。</summary>
        public int tideStamina = TideStaminaMax;
        public long tideStaminaAt;
        /// <summary>今日已看潮涌体力激励视频次数。</summary>
        public int tideStaminaVideoUsed;
        /// <summary>本地日历日 yyyyMMdd，与 videoUsed 配对，0 点换日清零。</summary>
        public int tideStaminaVideoDay;
        /// <summary>新手引导是否已自动播完（0/1）。设置重播不改此字段。</summary>
        public int guideDone;
        /// <summary>首次收集垃圾的图鉴解锁弹窗是否已播（0/1）。</summary>
        public int firstTrashToast;
        /// <summary>首次点击荧光小虾的图鉴解锁弹窗是否已播（0/1）。</summary>
        public int firstXiaToast;
        /// <summary>潮涌井入口解锁弹窗是否已播（0/1）。</summary>
        public int tideUnlockToast;
        /// <summary>排行奖杯解锁弹窗是否已播（0/1）。</summary>
        public int rankUnlockToast;
        /// <summary>潮涌井「开始游戏」高亮是否已完成（0/1）。</summary>
        public int tideStartGuideDone;
        /// <summary>潮涌技能等级（与 TideSkillPanel.Ids 顺序一致，默认 1）。</summary>
        public int skBoost = 1;
        public int skSplit = 1;
        public int skMagnet = 1;
        public int skBuoy = 1;
        public int skDrop = 1;
        public int skExplosion = 1;
        public int checksum;
    }

    public static SleepBugSave I { get; private set; }

    SaveData _data;
    DriftSystem _drift;
    TrashSpawner _trash;
    float _autoTimer;
    bool _dirty;
    bool _bound;

    public SaveData Data => _data;
    public bool HasLoaded { get; private set; }

    public static SleepBugSave Ensure()
    {
        if (I != null) return I;
        var host = GameObject.Find("SleepBugSaveHost");
        if (host == null)
        {
            host = new GameObject("SleepBugSaveHost");
            DontDestroyOnLoad(host);
        }
        var save = host.GetComponent<SleepBugSave>();
        if (save == null) save = host.AddComponent<SleepBugSave>();
        save.LoadOrCreate();
        return save;
    }

    void Awake()
    {
        if (I != null && I != this)
        {
            Destroy(gameObject);
            return;
        }
        I = this;
        DontDestroyOnLoad(gameObject);
        if (_data == null) LoadOrCreate();
    }

    void OnDestroy()
    {
        if (I == this) I = null;
    }

    public void Bind(DriftSystem drift, TrashSpawner trash)
    {
        if (_bound && _drift != null)
            _drift.DepthChanged -= OnDepthChanged;

        _drift = drift;
        _trash = trash;
        _bound = true;

        ApplyToRuntime();
        if (_drift != null)
            _drift.DepthChanged += OnDepthChanged;

        _dirty = true; // 启动后由外部灌完水滴再 Flush，或等自动存档
    }

    public void LoadOrCreate()
    {
        _data = TryReadFile();
        if (_data == null)
        {
            _data = NewDefault();
            MigrateLegacyDrops(_data);
            HasLoaded = true;
            _dirty = true;
            return;
        }

        if (!Validate(_data))
        {
            // v1→v2 加了图鉴字段：旧校验和不匹配时重签，避免误清档
            if (LooksSane(_data))
            {
                Debug.LogWarning("存档校验与当前版本不一致，已保留进度并重签。");
                Migrate(_data);
                Clamp(ref _data);
                _dirty = true;
            }
            else
            {
                Debug.LogWarning("存档校验失败，已重置。");
                _data = NewDefault();
                MigrateLegacyDrops(_data);
                _dirty = true;
            }
        }
        else
        {
            Migrate(_data);
            Clamp(ref _data);
        }
        HasLoaded = true;
    }

    static SaveData NewDefault()
    {
        var now = NowUnix();
        return new SaveData
        {
            version = Version,
            depthM = DriftSystem.StartDepth,
            totalRisenM = 0f,
            droplet = 0,
            clearCount = 0,
            lastSaveAt = now,
            lastOnlineAt = now,
            cleanupTotal = 0,
            tideStamina = TideStaminaMax,
            tideStaminaAt = now,
            checksum = 0
        };
    }

    static void MigrateLegacyDrops(SaveData d)
    {
        if (!PlayerPrefs.HasKey(PrefLegacyDrops)) return;
        int legacy = PlayerPrefs.GetInt(PrefLegacyDrops, 0);
        if (legacy > d.droplet) d.droplet = Mathf.Clamp(legacy, 0, MaxDroplets);
    }

    static void Migrate(SaveData d)
    {
        if (d.version < 2)
            d.version = 2;
        if (d.version < 3)
        {
            if (d.cleanupTotal <= 0) d.cleanupTotal = Mathf.Clamp(d.droplet, 0, MaxCleanupTotal);
            if (d.tideStamina < 1) d.tideStamina = TideStaminaMax;
            if (d.tideStaminaAt <= 0) d.tideStaminaAt = NowUnix();
            d.version = 3;
        }
        if (d.version < 4)
        {
            // 历史迁移：当时的体力上限是 3→5，满体力抬到新上限；
            // 2026-12-01 上限已回落到 3，本分支只对 v<4 老档生效且结果仍被 Clamp 收敛到 3。
            if (d.tideStamina >= 3)
                d.tideStamina = TideStaminaMax;
            d.version = 4;
        }
        if (d.version < 5)
        {
            // 老玩家已有进度：视为看过引导，避免突然打断
            if (d.guideDone == 0
                && (d.cleanupTotal > 0 || d.clearCount > 0 || d.droplet > 0 || d.totalRisenM > 10f))
                d.guideDone = 1;
            d.version = 5;
        }
        if (d.version < 6)
        {
            // 老玩家：已有收集则跳过首次垃圾弹窗 / 潮涌开始高亮
            if (d.cleanupTotal > 0 || d.droplet > 0
                || d.trashBottle > 0 || d.trashCan > 0 || d.trashBag > 0 || d.trashDrift > 0)
            {
                d.firstTrashToast = 1;
                d.tideStartGuideDone = 1;
            }
            d.version = 6;
        }
        if (d.version < 7)
        {
            // 老玩家：已达门槛则跳过解锁弹窗，避免突然打断
            if (d.xiaMeet > 0) d.firstXiaToast = 1;
            if (d.cleanupTotal >= TideUnlockDrops || d.droplet >= TideUnlockDrops)
                d.tideUnlockToast = 1;
            float risen = Mathf.Max(0f, d.totalRisenM);
            if (risen / DriftSystem.TotalSpan >= RankUnlockProgress - 0.0001f)
                d.rankUnlockToast = 1;
            d.version = 7;
        }
        if (d.version < 8)
        {
            if (d.tideStaminaVideoUsed < 0) d.tideStaminaVideoUsed = 0;
            if (d.tideStaminaVideoDay < 0) d.tideStaminaVideoDay = 0;
            d.version = 8;
        }
        if (d.version < 9)
        {
            // 技能等级从 PlayerPrefs 迁入正式存档（微信端 Prefs 易丢）
            MigrateSkillLevelsFromPrefs(d);
            d.version = 9;
        }
        if (d.version < 10)
        {
            // 2026-12-01 潮涌体力上限 5→3：老档按新上限收敛（Clamp 亦兜底）
            if (d.tideStamina > TideStaminaMax) d.tideStamina = TideStaminaMax;
            d.version = 10;
        }
        d.version = Version;
    }

    static void MigrateSkillLevelsFromPrefs(SaveData d)
    {
        if (d == null) return;
        d.skBoost = PrefSkillLv("boost", d.skBoost);
        d.skSplit = PrefSkillLv("split", d.skSplit);
        d.skMagnet = PrefSkillLv("magnet", d.skMagnet);
        d.skBuoy = PrefSkillLv("buoy", d.skBuoy);
        d.skDrop = PrefSkillLv("drop", d.skDrop);
        d.skExplosion = PrefSkillLv("explosion", d.skExplosion);
    }

    static int PrefSkillLv(string id, int fallback)
    {
        int fb = Mathf.Clamp(fallback < 1 ? 1 : fallback, 1, TideSkillPanel.MaxLevel);
        if (!PlayerPrefs.HasKey(TideSkillPanel.PrefPrefix + id)) return fb;
        return Mathf.Clamp(PlayerPrefs.GetInt(TideSkillPanel.PrefPrefix + id, fb), 1, TideSkillPanel.MaxLevel);
    }

    /// <summary>读潮涌技能等级（存档为准）。</summary>
    public int GetSkillLevel(string id)
    {
        if (_data == null) return 1;
        switch (id)
        {
            case "boost": return Mathf.Clamp(_data.skBoost, 1, TideSkillPanel.MaxLevel);
            case "split": return Mathf.Clamp(_data.skSplit, 1, TideSkillPanel.MaxLevel);
            case "magnet": return Mathf.Clamp(_data.skMagnet, 1, TideSkillPanel.MaxLevel);
            case "buoy": return Mathf.Clamp(_data.skBuoy, 1, TideSkillPanel.MaxLevel);
            case "drop": return Mathf.Clamp(_data.skDrop, 1, TideSkillPanel.MaxLevel);
            case "explosion": return Mathf.Clamp(_data.skExplosion, 1, TideSkillPanel.MaxLevel);
            default: return 1;
        }
    }

    /// <summary>写潮涌技能等级并立刻落盘。</summary>
    public void SetSkillLevel(string id, int lv)
    {
        if (_data == null) return;
        lv = Mathf.Clamp(lv, 1, TideSkillPanel.MaxLevel);
        switch (id)
        {
            case "boost": _data.skBoost = lv; break;
            case "split": _data.skSplit = lv; break;
            case "magnet": _data.skMagnet = lv; break;
            case "buoy": _data.skBuoy = lv; break;
            case "drop": _data.skDrop = lv; break;
            case "explosion": _data.skExplosion = lv; break;
            default: return;
        }
        // 双写 Prefs：兼容旧读路径 / 编辑器排查
        PlayerPrefs.SetInt(TideSkillPanel.PrefPrefix + id, lv);
        PlayerPrefs.Save();
        _dirty = true;
        Flush("tide-skill");
    }

    static bool LooksSane(SaveData d)
    {
        if (d == null) return false;
        if (d.droplet < 0 || d.droplet > MaxDroplets) return false;
        if (d.clearCount < 0) return false;
        if (d.trashBottle < 0 || d.trashCan < 0 || d.trashBag < 0 || d.trashDrift < 0) return false;
        if (d.cleanupTotal < 0 || d.cleanupTotal > MaxCleanupTotal) return false;
        if (d.tideStamina < 0 || d.tideStamina > TideStaminaLegacyMax) return false;
        return true;
    }

    void ApplyToRuntime()
    {
        if (_data == null) return;
        // 水滴在 Trash.Bind 之后再灌；这里先恢复深度
        if (_drift != null)
            _drift.ApplySavedProgress(_data.depthM, _data.totalRisenM, _data.clearCount);
    }

    void OnDepthChanged(float depth)
    {
        if (_data == null || _drift == null) return;
        _data.depthM = _drift.Depth;
        _data.totalRisenM = _drift.TotalRisen;
        _data.clearCount = _drift.ClearCount;
        _dirty = true;
        NewbieGuide.I?.OnRiseProgress(_drift.Rose / DriftSystem.TotalSpan);
    }

    /// <summary>水滴变化后调用（收集 / 消费 / 调试）。</summary>
    public void NotifyDroplets(int droplet, bool flushNow, int gained = 0)
    {
        if (_data == null) return;
        _data.droplet = Mathf.Clamp(droplet, 0, MaxDroplets);
        if (gained > 0)
            _data.cleanupTotal = Mathf.Clamp(_data.cleanupTotal + gained, 0, MaxCleanupTotal);
        _dirty = true;
        if (flushNow) Flush("droplet");
    }

    public int CleanupTotal => _data != null ? _data.cleanupTotal : 0;

    public int TideStamina
    {
        get
        {
            RefreshTideStamina();
            return _data != null ? _data.tideStamina : TideStaminaMax;
        }
    }

    public void RefreshTideStamina()
    {
        if (_data == null) return;
        if (_data.tideStaminaAt <= 0)
        {
            _data.tideStaminaAt = NowUnix();
            if (_data.tideStamina < 1) _data.tideStamina = TideStaminaMax;
            return;
        }
        if (_data.tideStamina >= TideStaminaMax) return;
        long elapsed = NowUnix() - _data.tideStaminaAt;
        int grant = (int)(elapsed / TideStaminaSeconds);
        if (grant <= 0) return;
        int before = _data.tideStamina;
        _data.tideStamina = Mathf.Min(TideStaminaMax, _data.tideStamina + grant);
        int applied = _data.tideStamina - before;
        _data.tideStaminaAt += (long)applied * TideStaminaSeconds;
        _dirty = true;
    }

    /// <summary>距下一点自然恢复的剩余秒；已满为 0。</summary>
    public long TideStaminaRegenRemainSeconds()
    {
        RefreshTideStamina();
        if (_data == null || _data.tideStamina >= TideStaminaMax) return 0;
        long nextAt = _data.tideStaminaAt + TideStaminaSeconds;
        return Math.Max(0L, nextAt - NowUnix());
    }

    /// <summary>格式化剩余时间：满 1 小时用 h:mm:ss，否则 mm:ss。</summary>
    public static string FormatTideStaminaRegen(long remainSec)
    {
        if (remainSec < 0) remainSec = 0;
        int h = (int)(remainSec / 3600);
        int m = (int)((remainSec % 3600) / 60);
        int s = (int)(remainSec % 60);
        if (h > 0) return string.Format("{0}:{1:00}:{2:00}", h, m, s);
        return string.Format("{0:00}:{1:00}", m, s);
    }

    void RefreshTideStaminaVideoDay()
    {
        if (_data == null) return;
        int today = LocalDayKey();
        if (_data.tideStaminaVideoDay == today) return;
        _data.tideStaminaVideoDay = today;
        _data.tideStaminaVideoUsed = 0;
        _dirty = true;
    }

    static int LocalDayKey()
    {
        var dt = DateTime.Now;
        return dt.Year * 10000 + dt.Month * 100 + dt.Day;
    }

    /// <summary>
    /// 激励视频补 1 点体力（stub：直接发放）。满体力返回 false；不限每日次数。
    /// </summary>
    public bool TryGrantTideStaminaFromVideo()
    {
        RefreshTideStamina();
        RefreshTideStaminaVideoDay();
        if (_data == null) return false;
        if (_data.tideStamina >= TideStaminaMax) return false;
        // TODO: 接激励视频；当前直接发放
        _data.tideStaminaVideoUsed++;
        _data.tideStamina = Mathf.Min(TideStaminaMax, _data.tideStamina + 1);
        _dirty = true;
        Flush("tide-stam-video");
        return true;
    }

    public bool TrySpendTideStamina()
    {
        RefreshTideStamina();
        if (_data == null || _data.tideStamina < 1) return false;
        _data.tideStamina--;
        _data.tideStaminaAt = NowUnix();
        _dirty = true;
        Flush("tide-stamina");
        return true;
    }

    /// <summary>调试：立刻补满潮涌体力。</summary>
    public void DebugFillTideStamina()
    {
        if (_data == null) return;
        _data.tideStamina = TideStaminaMax;
        _data.tideStaminaAt = NowUnix();
        _dirty = true;
        Flush("debug-tide");
    }

    /// <summary>
    /// 冷启动、且尚未 Flush("boot") 前调用：按上次存档至今的整小时计算离线垃圾。
    /// 规则：满 1 小时 +1 件，最多 OfflineTrashMax；不足 1 小时为 0。不发直接水滴。
    /// </summary>
    public int PeekOfflineTrashCount()
    {
        if (_data == null) return 0;
        long last = _data.lastSaveAt > 0 ? _data.lastSaveAt : _data.lastOnlineAt;
        if (last <= 0) return 0;
        long hours = (NowUnix() - last) / 3600L;
        if (hours <= 0) return 0;
        long grant = hours * OfflineTrashPerHour;
        if (grant > OfflineTrashMax) grant = OfflineTrashMax;
        return (int)grant;
    }

    /// <summary>离线时长（秒），调试/文案用。</summary>
    public long PeekOfflineSeconds()
    {
        if (_data == null) return 0;
        long last = _data.lastSaveAt > 0 ? _data.lastSaveAt : _data.lastOnlineAt;
        if (last <= 0) return 0;
        return Math.Max(0L, NowUnix() - last);
    }

    public int GetTrashCount(int kind)
    {
        if (_data == null) return 0;
        switch (kind)
        {
            case 0: return _data.trashBottle;
            case 1: return _data.trashCan;
            case 2: return _data.trashBag;
            case 3: return _data.trashDrift;
            default: return 0;
        }
    }

    public bool IsTrashDiscovered(int kind) => GetTrashCount(kind) > 0;

    public int GetXiaMeetCount()
    {
        if (_data == null) return 0;
        return Mathf.Max(0, _data.xiaMeet);
    }

    public void NotifyXiaCollected(int amount = 1)
    {
        if (_data == null || amount <= 0) return;
        _data.xiaMeet = SafeAdd(_data.xiaMeet, amount);
        _dirty = true;
        Flush("codex-xia");
    }

    /// <summary>黄金悬念格：通关次数 &gt; 0 后揭晓。</summary>
    public bool IsGoldenRevealed()
    {
        if (_data == null) return false;
        return _data.clearCount > 0;
    }

    public void NotifyTrashCollected(int kind, int amount = 1)
    {
        if (_data == null || amount <= 0) return;
        kind = Mathf.Clamp(kind, 0, 3);
        switch (kind)
        {
            case 0: _data.trashBottle = SafeAdd(_data.trashBottle, amount); break;
            case 1: _data.trashCan = SafeAdd(_data.trashCan, amount); break;
            case 2: _data.trashBag = SafeAdd(_data.trashBag, amount); break;
            case 3: _data.trashDrift = SafeAdd(_data.trashDrift, amount); break;
        }
        _dirty = true;
        Flush("codex");
    }

    static int SafeAdd(int cur, int add)
    {
        long v = (long)cur + add;
        if (v > MaxDroplets) return MaxDroplets;
        return (int)v;
    }

    public void MarkDirty()
    {
        _dirty = true;
    }

    void Update()
    {
        if (!_bound || _data == null) return;
        _autoTimer += Time.unscaledDeltaTime;
        if (_autoTimer >= AutoSaveSeconds)
        {
            _autoTimer = 0f;
            if (_dirty) Flush("auto");
        }
    }

    void OnApplicationPause(bool pause)
    {
        if (pause) Flush("pause");
        else if (_data != null) _data.lastOnlineAt = NowUnix();
    }

    void OnApplicationQuit()
    {
        Flush("quit");
    }

    public void Flush(string reason)
    {
        if (_data == null) return;
        SyncFromRuntime();
        _data.lastSaveAt = NowUnix();
        _data.lastOnlineAt = _data.lastSaveAt;
        _data.checksum = ComputeChecksum(_data);
        try
        {
            var path = Path.Combine(Application.persistentDataPath, FileName);
            File.WriteAllText(path, JsonUtility.ToJson(_data, true), Encoding.UTF8);
            // 兼容旧键：同步水滴，便于旧逻辑/排查
            PlayerPrefs.SetInt(PrefLegacyDrops, _data.droplet);
            PlayerPrefs.Save();
            _dirty = false;
#if UNITY_EDITOR
            if (reason != "auto")
                Debug.Log("存档已写 (" + reason + ") depth=" + _data.depthM.ToString("0.##") +
                          " rose=" + (DriftSystem.TotalSpan + _data.depthM).ToString("0.##") +
                          " drops=" + _data.droplet + " → " + path);
#endif
        }
        catch (Exception e)
        {
            Debug.LogWarning("存档写入失败：" + e.Message);
        }
    }

    /// <summary>调试：清空存档进度（深度、水滴、图鉴、通关、引导、奇观遇见），并重置形态解锁。</summary>
    public void ResetProgress()
    {
        MorphShop.ResetProgress();
        WonderCodexProgress.ClearAll();

        _data = NewDefault();
        // 先刷运行时，再落盘；禁止先 Flush（SyncFromRuntime 可能把旧深度/水滴写回）
        if (_drift != null)
            _drift.ApplySavedProgress(DriftSystem.StartDepth, 0f, 0);
        if (_trash != null)
        {
            _trash.ApplySavedDrops(0);
            _trash.DebugClearAll();
        }

        _data.depthM = DriftSystem.StartDepth;
        _data.totalRisenM = 0f;
        _data.clearCount = 0;
        _data.droplet = 0;
        _data.cleanupTotal = 0;
        _data.guideDone = 0;
        _data.xiaMeet = 0;
        _data.firstTrashToast = 0;
        _data.firstXiaToast = 0;
        _data.tideUnlockToast = 0;
        _data.rankUnlockToast = 0;
        _data.tideStartGuideDone = 0;
        _data.trashBottle = 0;
        _data.trashCan = 0;
        _data.trashBag = 0;
        _data.trashDrift = 0;
        _data.tideStamina = TideStaminaMax;
        _data.tideStaminaAt = NowUnix();
        _data.tideStaminaVideoUsed = 0;
        _data.tideStaminaVideoDay = LocalDayKey();
        WriteRaw("reset");
        Debug.Log("进度已重置（图鉴/形态/深度/水滴/引导/奇观） guideDone=0");
    }

    /// <summary>直接写盘，不再 SyncFromRuntime（供重置后强制落档）。</summary>
    void WriteRaw(string reason)
    {
        if (_data == null) return;
        _data.lastSaveAt = NowUnix();
        _data.lastOnlineAt = _data.lastSaveAt;
        _data.checksum = ComputeChecksum(_data);
        try
        {
            var path = Path.Combine(Application.persistentDataPath, FileName);
            File.WriteAllText(path, JsonUtility.ToJson(_data, true), Encoding.UTF8);
            PlayerPrefs.SetInt(PrefLegacyDrops, _data.droplet);
            PlayerPrefs.Save();
            _dirty = false;
#if UNITY_EDITOR
            Debug.Log("存档已写 (" + reason + ") depth=" + _data.depthM.ToString("0.##") +
                      " drops=" + _data.droplet + " guideDone=" + _data.guideDone + " → " + path);
#endif
        }
        catch (Exception e)
        {
            Debug.LogWarning("存档写入失败：" + e.Message);
        }
    }

    void SyncFromRuntime()
    {
        if (_drift != null)
        {
            _data.depthM = _drift.Depth;
            _data.totalRisenM = _drift.TotalRisen;
            _data.clearCount = _drift.ClearCount;
        }
        // 仅当水滴已从存档灌入运行时，才允许回写（避免 boot 中途 Flush 把水滴刷成 0）
        if (_trash != null && _trash.DropsHydrated)
            _data.droplet = Mathf.Clamp(_trash.WaterDrops, 0, MaxDroplets);
        Clamp(ref _data);
    }

    static void Clamp(ref SaveData d)
    {
        d.depthM = Mathf.Clamp(d.depthM, DriftSystem.StartDepth, DriftSystem.EndDepth);
        d.totalRisenM = Mathf.Max(0f, d.totalRisenM);
        d.droplet = Mathf.Clamp(d.droplet, 0, MaxDroplets);
        d.cleanupTotal = Mathf.Clamp(d.cleanupTotal, 0, MaxCleanupTotal);
        d.tideStamina = Mathf.Clamp(d.tideStamina, 0, TideStaminaMax);
        d.skBoost = Mathf.Clamp(d.skBoost < 1 ? 1 : d.skBoost, 1, TideSkillPanel.MaxLevel);
        d.skSplit = Mathf.Clamp(d.skSplit < 1 ? 1 : d.skSplit, 1, TideSkillPanel.MaxLevel);
        d.skMagnet = Mathf.Clamp(d.skMagnet < 1 ? 1 : d.skMagnet, 1, TideSkillPanel.MaxLevel);
        d.skBuoy = Mathf.Clamp(d.skBuoy < 1 ? 1 : d.skBuoy, 1, TideSkillPanel.MaxLevel);
        d.skDrop = Mathf.Clamp(d.skDrop < 1 ? 1 : d.skDrop, 1, TideSkillPanel.MaxLevel);
        d.skExplosion = Mathf.Clamp(d.skExplosion < 1 ? 1 : d.skExplosion, 1, TideSkillPanel.MaxLevel);
        if (d.tideStaminaVideoUsed < 0) d.tideStaminaVideoUsed = 0;
        if (d.tideStaminaVideoDay < 0) d.tideStaminaVideoDay = 0;
        if (d.clearCount < 0) d.clearCount = 0;
        if (d.trashBottle < 0) d.trashBottle = 0;
        if (d.trashCan < 0) d.trashCan = 0;
        if (d.trashBag < 0) d.trashBag = 0;
        if (d.trashDrift < 0) d.trashDrift = 0;
        if (d.xiaMeet < 0) d.xiaMeet = 0;
        if (d.guideDone != 0) d.guideDone = 1;
        if (d.firstTrashToast != 0) d.firstTrashToast = 1;
        if (d.firstXiaToast != 0) d.firstXiaToast = 1;
        if (d.tideUnlockToast != 0) d.tideUnlockToast = 1;
        if (d.rankUnlockToast != 0) d.rankUnlockToast = 1;
        if (d.tideStartGuideDone != 0) d.tideStartGuideDone = 1;
    }

    public bool IsGuideDone => _data != null && _data.guideDone != 0;
    public bool IsFirstTrashToastDone => _data != null && _data.firstTrashToast != 0;
    public bool IsFirstXiaToastDone => _data != null && _data.firstXiaToast != 0;
    public bool IsTideUnlockToastDone => _data != null && _data.tideUnlockToast != 0;
    public bool IsRankUnlockToastDone => _data != null && _data.rankUnlockToast != 0;
    public bool IsTideStartGuideDone => _data != null && _data.tideStartGuideDone != 0;

    public int TotalTrashMeets()
    {
        if (_data == null) return 0;
        return Mathf.Max(0, _data.trashBottle)
             + Mathf.Max(0, _data.trashCan)
             + Mathf.Max(0, _data.trashBag)
             + Mathf.Max(0, _data.trashDrift);
    }

    public void MarkGuideDone()
    {
        if (_data == null || _data.guideDone != 0) return;
        _data.guideDone = 1;
        Flush("guide-done");
    }

    public void MarkFirstTrashToastDone()
    {
        if (_data == null || _data.firstTrashToast != 0) return;
        _data.firstTrashToast = 1;
        Flush("guide-trash");
    }

    public void MarkFirstXiaToastDone()
    {
        if (_data == null || _data.firstXiaToast != 0) return;
        _data.firstXiaToast = 1;
        Flush("guide-xia");
    }

    public void MarkTideUnlockToastDone()
    {
        if (_data == null || _data.tideUnlockToast != 0) return;
        _data.tideUnlockToast = 1;
        Flush("guide-tide-unlock");
    }

    public void MarkRankUnlockToastDone()
    {
        if (_data == null || _data.rankUnlockToast != 0) return;
        _data.rankUnlockToast = 1;
        Flush("guide-rank-unlock");
    }

    public void MarkTideStartGuideDone()
    {
        if (_data == null || _data.tideStartGuideDone != 0) return;
        _data.tideStartGuideDone = 1;
        Flush("guide-tide-start");
    }

    static bool Validate(SaveData d)
    {
        if (d == null) return false;
        return d.checksum == ComputeChecksum(d)
            || d.checksum == ComputeChecksumV8(d)
            || d.checksum == ComputeChecksumV2(d)
            || d.checksum == ComputeChecksumLegacy(d);
    }

    public static int ComputeChecksum(SaveData d)
    {
        unchecked
        {
            int h = 17;
            h = h * 31 + d.version;
            h = h * 31 + FloatBits(d.depthM);
            h = h * 31 + FloatBits(d.totalRisenM);
            h = h * 31 + d.droplet;
            h = h * 31 + d.clearCount;
            h = h * 31 + d.trashBottle;
            h = h * 31 + d.trashCan;
            h = h * 31 + d.trashBag;
            h = h * 31 + d.trashDrift;
            h = h * 31 + d.cleanupTotal;
            h = h * 31 + d.tideStamina;
            h = h * 31 + d.skBoost;
            h = h * 31 + d.skSplit;
            h = h * 31 + d.skMagnet;
            h = h * 31 + d.skBuoy;
            h = h * 31 + d.skDrop;
            h = h * 31 + d.skExplosion;
            h ^= Salt;
            return h;
        }
    }

    /// <summary>v8 校验（含体力，无技能等级）。</summary>
    public static int ComputeChecksumV8(SaveData d)
    {
        unchecked
        {
            int h = 17;
            h = h * 31 + d.version;
            h = h * 31 + FloatBits(d.depthM);
            h = h * 31 + FloatBits(d.totalRisenM);
            h = h * 31 + d.droplet;
            h = h * 31 + d.clearCount;
            h = h * 31 + d.trashBottle;
            h = h * 31 + d.trashCan;
            h = h * 31 + d.trashBag;
            h = h * 31 + d.trashDrift;
            h = h * 31 + d.cleanupTotal;
            h = h * 31 + d.tideStamina;
            h ^= Salt;
            return h;
        }
    }

    /// <summary>v2 校验（图鉴字段，无生涯总量/体力）。</summary>
    public static int ComputeChecksumV2(SaveData d)
    {
        unchecked
        {
            int h = 17;
            h = h * 31 + d.version;
            h = h * 31 + FloatBits(d.depthM);
            h = h * 31 + FloatBits(d.totalRisenM);
            h = h * 31 + d.droplet;
            h = h * 31 + d.clearCount;
            h = h * 31 + d.trashBottle;
            h = h * 31 + d.trashCan;
            h = h * 31 + d.trashBag;
            h = h * 31 + d.trashDrift;
            h ^= Salt;
            return h;
        }
    }

    /// <summary>v1 校验（无图鉴字段），用于迁移旧档。</summary>
    public static int ComputeChecksumLegacy(SaveData d)
    {
        unchecked
        {
            int h = 17;
            h = h * 31 + d.version;
            h = h * 31 + FloatBits(d.depthM);
            h = h * 31 + FloatBits(d.totalRisenM);
            h = h * 31 + d.droplet;
            h = h * 31 + d.clearCount;
            h ^= Salt;
            return h;
        }
    }

    static int FloatBits(float v)
    {
        return BitConverter.ToInt32(BitConverter.GetBytes(v), 0);
    }

    static SaveData TryReadFile()
    {
        try
        {
            var path = Path.Combine(Application.persistentDataPath, FileName);
            if (!File.Exists(path)) return null;
            var json = File.ReadAllText(path, Encoding.UTF8);
            if (string.IsNullOrEmpty(json)) return null;
            return JsonUtility.FromJson<SaveData>(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("存档读取失败：" + e.Message);
            return null;
        }
    }

    static long NowUnix()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}
