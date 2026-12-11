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
    const string TempFileName = "save.json.tmp";
    const string BackupFileName = "save.json.bak";
    const string PrefLegacyDrops = "sb_drops";
    /// <summary>深度镜像兜底（仅 PlayerPrefs，不进 JSON / checksum），与 sb_drops 对称。</summary>
    const string PrefDepth = "sb_depth";
    const string PrefRisen = "sb_risen";
    const string PrefClear = "sb_clear";
    // 引导/解锁标记镜像（0/1，仅 PlayerPrefs 兜底，不进 JSON / checksum）
    const string PrefGuideDone = "sb_guide_done";
    const string PrefFirstTrashToast = "sb_first_trash_toast";
    const string PrefFirstXiaToast = "sb_first_xia_toast";
    const string PrefTideUnlockToast = "sb_tide_unlock_toast";
    const string PrefRankUnlockToast = "sb_rank_unlock_toast";
    const string PrefTideStartGuide = "sb_tide_start_guide";
    // 图鉴/生涯计数镜像
    const string PrefTrashBottle = "sb_trash_bottle";
    const string PrefTrashCan = "sb_trash_can";
    const string PrefTrashBag = "sb_trash_bag";
    const string PrefTrashDrift = "sb_trash_drift";
    const string PrefXiaMeet = "sb_xia_meet";
    const string PrefXiaRareMeet = "sb_xia_rare_meet";
    const string PrefCleanupTotal = "sb_cleanup_total";
    // 潮涌技能等级镜像
    const string PrefSkBoost = "sb_sk_boost";
    const string PrefSkSplit = "sb_sk_split";
    const string PrefSkMagnet = "sb_sk_magnet";
    const string PrefSkBuoy = "sb_sk_buoy";
    const string PrefSkDrop = "sb_sk_drop";
    const string PrefSkExplosion = "sb_sk_explosion";
    // 潮涌体力与广告计数镜像（时间戳用 string 存 long，避免 int 溢出）
    const string PrefTideStamina = "sb_tide_stamina";
    const string PrefTideStaminaAt = "sb_tide_stamina_at";
    const string PrefTideStaminaVideoUsed = "sb_tide_stamina_video_used";
    const string PrefTideStaminaVideoDay = "sb_tide_stamina_video_day";
    /// <summary>老档标记推断一次性 latch：已推断过则不再覆盖玩家当前标记。</summary>
    const string PrefMarkMigrated = "sb_mark_migrated";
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
    /// <summary>自然恢复 1 点潮涌体力所需秒数：5 分钟（300 秒）。2026-12-08 由 2 小时（7200 秒）下调。</summary>
    public const int TideStaminaSeconds = 5 * 60;
    /// <summary>旧版体力上限，仅用于「损坏存档是否仍可保留」的宽松判定；迁移/Clamp 会收敛到 TideStaminaMax。</summary>
    const int TideStaminaLegacyMax = 5;
    /// <summary>潮涌井底栏解锁所需水滴（生涯累计获得，约点 50–65 件垃圾，按每件 3–4 滴估算）。2026-12-03 10→50→200。</summary>
    public const int TideUnlockDrops = 200;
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
        /// <summary>点击七彩小虾累计次数（事件图鉴）。旧存档无此字段时默认 0。</summary>
        public int xiaRareMeet;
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

    /// <summary>读档三态：文件不存在 / 文件存在但读取或解析失败 / 成功。</summary>
    enum LoadState { Missing, Failed, Ok }

    SaveData _data;
    DriftSystem _drift;
    TrashSpawner _trash;
    float _autoTimer;
    bool _dirty;
    bool _bound;
    /// <summary>坏档保护：本局禁止覆盖主档（防止起点数据把唯一副本永久固化）。</summary>
    bool _writeBlocked;
    /// <summary>本次读档得到的深度是否可信（主档/备份/镜像恢复）；false 时运行深度不回写。</summary>
    bool _depthTrusted;

    public SaveData Data => _data;
    public bool HasLoaded { get; private set; }
    /// <summary>深度已从存档（或镜像兜底）灌入运行时后才允许回写，与 DropsHydrated 对称。</summary>
    public bool DepthHydrated { get; private set; }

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
        // Awake/AddComponent 已读过档时不再重读，避免二次读盘覆盖已加载状态
        if (!save.HasLoaded) save.LoadOrCreate();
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
        if (HasLoaded) return;

        LoadState state;
        var loaded = TryReadFile(out state);
        Debug.Log("[Save] 读档结果 state=" + state);

        if (state == LoadState.Ok && loaded != null && AcceptLoadedData(loaded, "主档"))
        {
            _data = loaded;
            _depthTrusted = true;
            bool inferred = TryInferLegacyMarkersOnce(_data);
            HasLoaded = true;
            // JSON 主档成功：以主档为准，镜像只刷新不覆盖
            WritePrefsMirror();
            if (inferred) _dirty = true;
            Debug.Log("[Save] 读档 Ok depthM=" + _data.depthM.ToString("0.##") +
                      " drops=" + _data.droplet + " clear=" + _data.clearCount +
                      " guideDone=" + _data.guideDone);
            return;
        }

        if (state == LoadState.Missing)
        {
            // 新玩家（或主档被删）：允许本局正常写档，深度可再从镜像兜底
            _data = NewDefault();
            MigrateLegacyDrops(_data);
            bool mirror = TryRestoreMirror(_data);
            TryInferLegacyMarkersOnce(_data);
            RestorePrefsMirror(_data);
            Clamp(ref _data);
            _depthTrusted = true;
            HasLoaded = true;
            _dirty = true;
            WritePrefsMirror();
            Debug.Log("[Save] 读档 Missing → NewDefault mirror=" + mirror +
                      " depthM=" + _data.depthM.ToString("0.##") + " drops=" + _data.droplet +
                      " guideDone=" + _data.guideDone + " cleanupTotal=" + _data.cleanupTotal);
            return;
        }

        // 文件存在但读取/解析失败（或解析成功但数据不可信）：先尝试 .bak，再进保护模式
        Debug.LogWarning("[Save] 主档不可用，尝试 save.json.bak 恢复…");
        var backup = TryReadBackup();
        if (backup != null && AcceptLoadedData(backup, ".bak"))
        {
            if (PreserveBadMain())
            {
                _data = backup;
                _depthTrusted = true;
                // .bak 恢复成功视同 JSON 可用：以备份为准，不用镜像覆盖
                TryInferLegacyMarkersOnce(_data);
                _writeBlocked = false;
                HasLoaded = true;
                _dirty = true;
                WriteRaw("recover-bak");
                Debug.Log("[Save] 已从 .bak 恢复 depthM=" + _data.depthM.ToString("0.##") +
                          " drops=" + _data.droplet + " clear=" + _data.clearCount +
                          " guideDone=" + _data.guideDone);
                return;
            }
            Debug.LogWarning("[Save] 坏档重命名失败，无法安全重写主档，本局进入保护模式。");
        }

        // .bak 也不可用：保留坏档副本，本局禁止再覆盖主档
        _writeBlocked = true;
        _data = NewDefault();
        MigrateLegacyDrops(_data);
        bool mirrorRestored = TryRestoreMirror(_data);
        _depthTrusted = mirrorRestored; // 镜像也没恢复时，运行深度不可信、禁止回写
        TryInferLegacyMarkersOnce(_data);
        RestorePrefsMirror(_data);
        Clamp(ref _data);
        PreserveBadMain();
        HasLoaded = true;
        _dirty = true;
        // 保护模式不写主档，但镜像仍要更新为当前可信值作为最后兜底
        WritePrefsMirror();
        Debug.LogWarning("[Save] 保护模式开启：本局不写主档，mirror=" + mirrorRestored +
                         " depthM=" + _data.depthM.ToString("0.##") + " drops=" + _data.droplet +
                         " guideDone=" + _data.guideDone);
    }

    /// <summary>校验并迁移已解析存档；解析成功但数据明显损坏时返回 false（走保护流程）。</summary>
    bool AcceptLoadedData(SaveData d, string source)
    {
        if (d == null)
        {
            Debug.LogWarning("[Save] " + source + " 解析结果为空");
            return false;
        }

        bool checksumOk = Validate(d);
        bool sane = LooksSane(d);
        if (checksumOk)
        {
            Debug.Log("[Save] " + source + " Validate=Ok LooksSane=" + sane);
            Migrate(d);
            Clamp(ref d);
            return true;
        }

        Debug.LogWarning("[Save] " + source + " Validate=失败 LooksSane=" + sane);
        if (!sane) return false;

        // v1→v2 加了图鉴字段：旧校验和不匹配时重签，避免误清档
        Debug.LogWarning("[Save] " + source + " 校验与当前版本不一致，已保留进度并重签。");
        Migrate(d);
        Clamp(ref d);
        _dirty = true;
        return true;
    }

    static SaveData TryReadBackup()
    {
        var path = Path.Combine(Application.persistentDataPath, BackupFileName);
        try
        {
            if (!File.Exists(path))
            {
                Debug.LogWarning("[Save] .bak 不存在");
                return null;
            }
            long len = new FileInfo(path).Length;
            var json = File.ReadAllText(path, Encoding.UTF8);
            Debug.Log("[Save] 读取 .bak path=" + path + " len=" + len);
            if (!LooksLikeCompleteJson(json))
            {
                Debug.LogWarning("[Save] .bak 为空或 JSON 结构不完整");
                return null;
            }
            return JsonUtility.FromJson<SaveData>(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] .bak 读取/解析失败：" + e.Message);
            return null;
        }
    }

    /// <summary>把坏主档改名为 save.json.bad-yyyyMMddHHmmss 保留；失败返回 false。</summary>
    static bool PreserveBadMain()
    {
        var path = Path.Combine(Application.persistentDataPath, FileName);
        if (!File.Exists(path)) return true;
        string bad = path + ".bad-" + DateTime.Now.ToString("yyyyMMddHHmmss");
        try
        {
            File.Move(path, bad);
            Debug.LogWarning("[Save] 坏档已保留：" + bad);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] 坏档保留失败：" + e.Message);
            return false;
        }
    }

    /// <summary>JSON 主档缺失/不可用时，从 PlayerPrefs 镜像兜底恢复深度/累计上浮/通关数。</summary>
    static bool TryRestoreMirror(SaveData d)
    {
        if (d == null) return false;
        bool any = false;

        if (PlayerPrefs.HasKey(PrefDepth))
        {
            float v = PlayerPrefs.GetFloat(PrefDepth, DriftSystem.StartDepth);
            if (float.IsNaN(v) || float.IsInfinity(v)) v = DriftSystem.StartDepth;
            d.depthM = Mathf.Clamp(v, DriftSystem.StartDepth, DriftSystem.EndDepth);
            any = true;
        }
        if (PlayerPrefs.HasKey(PrefRisen))
        {
            float v = PlayerPrefs.GetFloat(PrefRisen, 0f);
            if (float.IsNaN(v) || float.IsInfinity(v)) v = 0f;
            d.totalRisenM = Mathf.Max(0f, v);
            any = true;
        }
        if (PlayerPrefs.HasKey(PrefClear))
        {
            d.clearCount = Mathf.Max(0, PlayerPrefs.GetInt(PrefClear, 0));
            any = true;
        }

        Debug.Log("[Save] 镜像兜底 restored=" + any + " depthM=" + d.depthM.ToString("0.##"));
        return any;
    }

    /// <summary>
    /// 老档一次性标记推断：仅在从未迁移过时执行一次（sb_mark_migrated latch）。
    /// 只从当前档已有的进度反推标记，不修改任何计数。返回是否改动了字段。
    /// </summary>
    static bool TryInferLegacyMarkersOnce(SaveData d)
    {
        if (d == null) return false;
        if (PlayerPrefs.GetInt(PrefMarkMigrated, 0) != 0) return false;

        bool changed = false;
        bool hasProgress = d.cleanupTotal > 0 || d.droplet > 0 || d.clearCount > 0
                           || d.totalRisenM > 10f
                           || d.trashBottle > 0 || d.trashCan > 0 || d.trashBag > 0 || d.trashDrift > 0
                           || d.xiaMeet > 0;
        if (hasProgress)
        {
            changed |= SetMarker(ref d.guideDone);
            changed |= SetMarker(ref d.firstTrashToast);
            changed |= SetMarker(ref d.tideStartGuideDone);
        }
        if (d.cleanupTotal >= TideUnlockDrops || d.droplet >= TideUnlockDrops)
            changed |= SetMarker(ref d.tideUnlockToast);
        // 保守：微信端 xiaMeet 随 JSON 丢失时允许多播一次，接受一次性代价
        if (d.xiaMeet > 0)
            changed |= SetMarker(ref d.firstXiaToast);

        PlayerPrefs.SetInt(PrefMarkMigrated, 1);
        if (changed) Debug.Log("[Save] 老档标记一次性推断已应用");
        return changed;
    }

    static bool SetMarker(ref int field)
    {
        if (field != 0) return false;
        field = 1;
        return true;
    }

    /// <summary>
    /// JSON 主档 Missing / Failed / 保护模式 时，用 PlayerPrefs 镜像回填引导标记、图鉴计数、
    /// 技能等级、潮涌体力与广告计数。深度/累计上浮/通关数仍由 TryRestoreMirror 负责，二者互不混用。
    /// JSON 为 Ok（含 .bak 恢复成功）时不调用，保证主档优先。
    /// </summary>
    static void RestorePrefsMirror(SaveData d)
    {
        if (d == null) return;
        int restored = 0;

        if (PlayerPrefs.HasKey(PrefGuideDone))
        {
            d.guideDone = PlayerPrefs.GetInt(PrefGuideDone, 0) != 0 ? 1 : 0;
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefFirstTrashToast))
        {
            d.firstTrashToast = PlayerPrefs.GetInt(PrefFirstTrashToast, 0) != 0 ? 1 : 0;
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefFirstXiaToast))
        {
            d.firstXiaToast = PlayerPrefs.GetInt(PrefFirstXiaToast, 0) != 0 ? 1 : 0;
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefTideUnlockToast))
        {
            d.tideUnlockToast = PlayerPrefs.GetInt(PrefTideUnlockToast, 0) != 0 ? 1 : 0;
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefRankUnlockToast))
        {
            d.rankUnlockToast = PlayerPrefs.GetInt(PrefRankUnlockToast, 0) != 0 ? 1 : 0;
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefTideStartGuide))
        {
            d.tideStartGuideDone = PlayerPrefs.GetInt(PrefTideStartGuide, 0) != 0 ? 1 : 0;
            restored++;
        }

        if (PlayerPrefs.HasKey(PrefTrashBottle))
        {
            d.trashBottle = Mathf.Max(0, PlayerPrefs.GetInt(PrefTrashBottle, 0));
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefTrashCan))
        {
            d.trashCan = Mathf.Max(0, PlayerPrefs.GetInt(PrefTrashCan, 0));
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefTrashBag))
        {
            d.trashBag = Mathf.Max(0, PlayerPrefs.GetInt(PrefTrashBag, 0));
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefTrashDrift))
        {
            d.trashDrift = Mathf.Max(0, PlayerPrefs.GetInt(PrefTrashDrift, 0));
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefXiaMeet))
        {
            d.xiaMeet = Mathf.Max(0, PlayerPrefs.GetInt(PrefXiaMeet, 0));
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefXiaRareMeet))
        {
            d.xiaRareMeet = Mathf.Max(0, PlayerPrefs.GetInt(PrefXiaRareMeet, 0));
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefCleanupTotal))
        {
            d.cleanupTotal = Mathf.Clamp(PlayerPrefs.GetInt(PrefCleanupTotal, 0), 0, MaxCleanupTotal);
            restored++;
        }

        if (PlayerPrefs.HasKey(PrefSkBoost))
        {
            d.skBoost = Mathf.Clamp(PlayerPrefs.GetInt(PrefSkBoost, 1), 1, TideSkillPanel.MaxLevel);
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefSkSplit))
        {
            d.skSplit = Mathf.Clamp(PlayerPrefs.GetInt(PrefSkSplit, 1), 1, TideSkillPanel.MaxLevel);
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefSkMagnet))
        {
            d.skMagnet = Mathf.Clamp(PlayerPrefs.GetInt(PrefSkMagnet, 1), 1, TideSkillPanel.MaxLevel);
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefSkBuoy))
        {
            d.skBuoy = Mathf.Clamp(PlayerPrefs.GetInt(PrefSkBuoy, 1), 1, TideSkillPanel.MaxLevel);
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefSkDrop))
        {
            d.skDrop = Mathf.Clamp(PlayerPrefs.GetInt(PrefSkDrop, 1), 1, TideSkillPanel.MaxLevel);
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefSkExplosion))
        {
            d.skExplosion = Mathf.Clamp(PlayerPrefs.GetInt(PrefSkExplosion, 1), 1, TideSkillPanel.MaxLevel);
            restored++;
        }

        if (PlayerPrefs.HasKey(PrefTideStamina))
        {
            d.tideStamina = Mathf.Clamp(PlayerPrefs.GetInt(PrefTideStamina, TideStaminaMax), 0, TideStaminaMax);
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefTideStaminaAt))
        {
            long at;
            if (long.TryParse(PlayerPrefs.GetString(PrefTideStaminaAt, "0"), out at))
            {
                d.tideStaminaAt = at < 0 ? 0 : at;
                restored++;
            }
        }
        if (PlayerPrefs.HasKey(PrefTideStaminaVideoUsed))
        {
            d.tideStaminaVideoUsed = Mathf.Max(0, PlayerPrefs.GetInt(PrefTideStaminaVideoUsed, 0));
            restored++;
        }
        if (PlayerPrefs.HasKey(PrefTideStaminaVideoDay))
        {
            d.tideStaminaVideoDay = Mathf.Max(0, PlayerPrefs.GetInt(PrefTideStaminaVideoDay, 0));
            restored++;
        }

        Debug.Log("[Save] 关键状态镜像兜底 restoredFields=" + restored);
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

        // 深度仅告警，不触发整档重置（NaN/Inf/越界由 Clamp 兜底）
        if (float.IsNaN(d.depthM) || float.IsInfinity(d.depthM))
            Debug.LogWarning("[Save] LooksSane: depth 非有限值 " + d.depthM);
        else if (d.depthM < DriftSystem.StartDepth - 1f || d.depthM > DriftSystem.EndDepth + 1f)
            Debug.LogWarning("[Save] LooksSane: depth 超出区间 " + d.depthM);
        if (float.IsNaN(d.totalRisenM) || float.IsInfinity(d.totalRisenM))
            Debug.LogWarning("[Save] LooksSane: totalRisen 非有限值 " + d.totalRisenM);
        else if (d.totalRisenM < 0f)
            Debug.LogWarning("[Save] LooksSane: totalRisen 为负 " + d.totalRisenM);
        return true;
    }

    void ApplyToRuntime()
    {
        if (_data == null) return;
        // 水滴在 Trash.Bind 之后再灌；这里先恢复深度
        if (_drift != null)
        {
            _drift.ApplySavedProgress(_data.depthM, _data.totalRisenM, _data.clearCount);
            DepthHydrated = _depthTrusted;
            Debug.Log("[Save] Bind 后 DriftSystem.Depth=" + _drift.Depth.ToString("0.##") +
                      " risen=" + _drift.TotalRisen.ToString("0.##") +
                      " clear=" + _drift.ClearCount + " hydrated=" + DepthHydrated);
        }
    }

    void OnDepthChanged(float depth)
    {
        // 深度未从存档灌入前不回写，避免起点深度覆盖真实进度
        if (_data == null || _drift == null || !DepthHydrated) return;
        _data.depthM = _drift.Depth;
        _data.totalRisenM = _drift.TotalRisen;
        _data.clearCount = _drift.ClearCount;
        _dirty = true;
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

    public int GetXiaRareMeetCount()
    {
        if (_data == null) return 0;
        return Mathf.Max(0, _data.xiaRareMeet);
    }

    public void NotifyXiaRareCollected(int amount = 1)
    {
        if (_data == null || amount <= 0) return;
        _data.xiaRareMeet = SafeAdd(_data.xiaRareMeet, amount);
        _dirty = true;
        Flush("codex-xia-rare");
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

    void OnApplicationFocus(bool focus)
    {
        // 与 pause 对称：失焦时也落一次盘
        if (!focus) Flush("focus-lost");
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

        // 镜像无条件先写：即使主档受保护/写失败，关键状态仍有 PlayerPrefs 兜底
        WritePrefsMirror();

        if (_writeBlocked)
        {
            // 保护模式：主档已保留为 .bad，本局不再覆盖
            _dirty = false;
            if (reason != "auto")
                Debug.LogWarning("[Save] 保护模式：跳过写主档 (" + reason + ") depth=" +
                                 _data.depthM.ToString("0.##") + " drops=" + _data.droplet);
            return;
        }

        if (!WriteFileAtomic(_data)) return; // 写失败保留 _dirty，下次自动存档重试

        _dirty = false;

        Debug.Log("[Save] Flush(" + reason + ") depth=" + _data.depthM.ToString("0.##") +
                  " rose=" + (DriftSystem.TotalSpan + _data.depthM).ToString("0.##") +
                  " drops=" + _data.droplet + " clear=" + _data.clearCount);
    }

    /// <summary>原子写盘：先写 .tmp，再备份主档为 .bak，最后替换主档；任一步失败保留旧档。</summary>
    static bool WriteFileAtomic(SaveData data)
    {
        var dir = Application.persistentDataPath;
        var path = Path.Combine(dir, FileName);
        var tmp = Path.Combine(dir, TempFileName);
        var bak = Path.Combine(dir, BackupFileName);
        try
        {
            var json = JsonUtility.ToJson(data, true);
            File.WriteAllText(tmp, json, Encoding.UTF8);
            if (File.Exists(path))
                File.Copy(path, bak, true);   // 备份现有主档
            File.Copy(tmp, path, true);       // 用临时文件替换主档
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            Debug.Log("[Save] 原子写盘 Ok → " + path + " len=" + json.Length);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] 原子写盘失败，已保留旧档：" + e.Message);
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            return false;
        }
    }

    /// <summary>
    /// 同步写 PlayerPrefs 镜像（深度 + 关键状态，仅兜底，优先级低于 JSON 主档）。
    /// 不参与 JSON / checksum；每次写完立即 PlayerPrefs.Save()。
    /// </summary>
    void WritePrefsMirror()
    {
        if (_data == null) return;
        var d = _data;

        float depth = d.depthM;
        if (float.IsNaN(depth) || float.IsInfinity(depth)) depth = DriftSystem.StartDepth;
        float risen = d.totalRisenM;
        if (float.IsNaN(risen) || float.IsInfinity(risen)) risen = 0f;
        PlayerPrefs.SetFloat(PrefDepth, depth);
        PlayerPrefs.SetFloat(PrefRisen, risen);
        PlayerPrefs.SetInt(PrefClear, Mathf.Max(0, d.clearCount));
        PlayerPrefs.SetInt(PrefLegacyDrops, Mathf.Clamp(d.droplet, 0, MaxDroplets));

        PlayerPrefs.SetInt(PrefGuideDone, d.guideDone != 0 ? 1 : 0);
        PlayerPrefs.SetInt(PrefFirstTrashToast, d.firstTrashToast != 0 ? 1 : 0);
        PlayerPrefs.SetInt(PrefFirstXiaToast, d.firstXiaToast != 0 ? 1 : 0);
        PlayerPrefs.SetInt(PrefTideUnlockToast, d.tideUnlockToast != 0 ? 1 : 0);
        PlayerPrefs.SetInt(PrefRankUnlockToast, d.rankUnlockToast != 0 ? 1 : 0);
        PlayerPrefs.SetInt(PrefTideStartGuide, d.tideStartGuideDone != 0 ? 1 : 0);

        PlayerPrefs.SetInt(PrefTrashBottle, Mathf.Max(0, d.trashBottle));
        PlayerPrefs.SetInt(PrefTrashCan, Mathf.Max(0, d.trashCan));
        PlayerPrefs.SetInt(PrefTrashBag, Mathf.Max(0, d.trashBag));
        PlayerPrefs.SetInt(PrefTrashDrift, Mathf.Max(0, d.trashDrift));
        PlayerPrefs.SetInt(PrefXiaMeet, Mathf.Max(0, d.xiaMeet));
        PlayerPrefs.SetInt(PrefXiaRareMeet, Mathf.Max(0, d.xiaRareMeet));
        PlayerPrefs.SetInt(PrefCleanupTotal, Mathf.Clamp(d.cleanupTotal, 0, MaxCleanupTotal));

        PlayerPrefs.SetInt(PrefSkBoost, Mathf.Clamp(d.skBoost < 1 ? 1 : d.skBoost, 1, TideSkillPanel.MaxLevel));
        PlayerPrefs.SetInt(PrefSkSplit, Mathf.Clamp(d.skSplit < 1 ? 1 : d.skSplit, 1, TideSkillPanel.MaxLevel));
        PlayerPrefs.SetInt(PrefSkMagnet, Mathf.Clamp(d.skMagnet < 1 ? 1 : d.skMagnet, 1, TideSkillPanel.MaxLevel));
        PlayerPrefs.SetInt(PrefSkBuoy, Mathf.Clamp(d.skBuoy < 1 ? 1 : d.skBuoy, 1, TideSkillPanel.MaxLevel));
        PlayerPrefs.SetInt(PrefSkDrop, Mathf.Clamp(d.skDrop < 1 ? 1 : d.skDrop, 1, TideSkillPanel.MaxLevel));
        PlayerPrefs.SetInt(PrefSkExplosion, Mathf.Clamp(d.skExplosion < 1 ? 1 : d.skExplosion, 1, TideSkillPanel.MaxLevel));

        PlayerPrefs.SetInt(PrefTideStamina, Mathf.Clamp(d.tideStamina, 0, TideStaminaMax));
        long at = d.tideStaminaAt < 0 ? 0 : d.tideStaminaAt;
        PlayerPrefs.SetString(PrefTideStaminaAt, at.ToString());
        PlayerPrefs.SetInt(PrefTideStaminaVideoUsed, Mathf.Max(0, d.tideStaminaVideoUsed));
        PlayerPrefs.SetInt(PrefTideStaminaVideoDay, Mathf.Max(0, d.tideStaminaVideoDay));

        PlayerPrefs.Save();
    }

    /// <summary>清空全部存档镜像键（含迁移 latch）；重置进度时调用。</summary>
    static void ClearPrefsMirror()
    {
        PlayerPrefs.DeleteKey(PrefLegacyDrops);
        PlayerPrefs.DeleteKey(PrefDepth);
        PlayerPrefs.DeleteKey(PrefRisen);
        PlayerPrefs.DeleteKey(PrefClear);
        PlayerPrefs.DeleteKey(PrefGuideDone);
        PlayerPrefs.DeleteKey(PrefFirstTrashToast);
        PlayerPrefs.DeleteKey(PrefFirstXiaToast);
        PlayerPrefs.DeleteKey(PrefTideUnlockToast);
        PlayerPrefs.DeleteKey(PrefRankUnlockToast);
        PlayerPrefs.DeleteKey(PrefTideStartGuide);
        PlayerPrefs.DeleteKey(PrefTrashBottle);
        PlayerPrefs.DeleteKey(PrefTrashCan);
        PlayerPrefs.DeleteKey(PrefTrashBag);
        PlayerPrefs.DeleteKey(PrefTrashDrift);
        PlayerPrefs.DeleteKey(PrefXiaMeet);
        PlayerPrefs.DeleteKey(PrefXiaRareMeet);
        PlayerPrefs.DeleteKey(PrefCleanupTotal);
        PlayerPrefs.DeleteKey(PrefSkBoost);
        PlayerPrefs.DeleteKey(PrefSkSplit);
        PlayerPrefs.DeleteKey(PrefSkMagnet);
        PlayerPrefs.DeleteKey(PrefSkBuoy);
        PlayerPrefs.DeleteKey(PrefSkDrop);
        PlayerPrefs.DeleteKey(PrefSkExplosion);
        PlayerPrefs.DeleteKey(PrefTideStamina);
        PlayerPrefs.DeleteKey(PrefTideStaminaAt);
        PlayerPrefs.DeleteKey(PrefTideStaminaVideoUsed);
        PlayerPrefs.DeleteKey(PrefTideStaminaVideoDay);
        PlayerPrefs.DeleteKey(PrefMarkMigrated);
        PlayerPrefs.Save();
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
        _data.xiaRareMeet = 0;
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
        // 显式重置：先清空全部镜像（含迁移 latch，重置后重新允许推断），再由 WriteRaw 写回默认值
        ClearPrefsMirror();
        _writeBlocked = false;
        _depthTrusted = true;
        DepthHydrated = true;
        WriteRaw("reset");
        Debug.Log("进度已重置（图鉴/形态/深度/水滴/引导/奇观） guideDone=0");
    }

    /// <summary>直接写盘，不再 SyncFromRuntime（供重置 / 备份恢复后强制落档）。</summary>
    void WriteRaw(string reason)
    {
        if (_data == null) return;
        _data.lastSaveAt = NowUnix();
        _data.lastOnlineAt = _data.lastSaveAt;
        _data.checksum = ComputeChecksum(_data);

        // 镜像无条件先写：即使主档受保护/写失败，关键状态仍有 PlayerPrefs 兜底
        WritePrefsMirror();

        if (_writeBlocked)
        {
            Debug.LogWarning("[Save] 保护模式：跳过写主档 (" + reason + ")");
            return;
        }
        if (!WriteFileAtomic(_data)) return;

        _dirty = false;
        Debug.Log("[Save] 写档(" + reason + ") depth=" + _data.depthM.ToString("0.##") +
                  " drops=" + _data.droplet + " guideDone=" + _data.guideDone);
    }

    void SyncFromRuntime()
    {
        // 仅当深度已从存档/镜像灌入运行时，才允许回写（避免起点深度覆盖真实进度）
        if (_drift != null && DepthHydrated)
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
        if (d == null) return;
        // NaN/Infinity 兜底，避免非法浮点写进 JSON
        if (float.IsNaN(d.depthM) || float.IsInfinity(d.depthM)) d.depthM = DriftSystem.StartDepth;
        if (float.IsNaN(d.totalRisenM) || float.IsInfinity(d.totalRisenM)) d.totalRisenM = 0f;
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
        if (d.xiaRareMeet < 0) d.xiaRareMeet = 0;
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
        _dirty = true;
        Flush("guide-done");
    }

    public void MarkFirstTrashToastDone()
    {
        if (_data == null || _data.firstTrashToast != 0) return;
        _data.firstTrashToast = 1;
        _dirty = true;
        Flush("guide-trash");
    }

    public void MarkFirstXiaToastDone()
    {
        if (_data == null || _data.firstXiaToast != 0) return;
        _data.firstXiaToast = 1;
        _dirty = true;
        Flush("guide-xia");
    }

    public void MarkTideUnlockToastDone()
    {
        if (_data == null || _data.tideUnlockToast != 0) return;
        _data.tideUnlockToast = 1;
        _dirty = true;
        Flush("guide-tide-unlock");
    }

    public void MarkRankUnlockToastDone()
    {
        if (_data == null || _data.rankUnlockToast != 0) return;
        _data.rankUnlockToast = 1;
        _dirty = true;
        Flush("guide-rank-unlock");
    }

    public void MarkTideStartGuideDone()
    {
        if (_data == null || _data.tideStartGuideDone != 0) return;
        _data.tideStartGuideDone = 1;
        _dirty = true;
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

    /// <summary>
    /// SaveData 是扁平 JSON 对象：完整内容必以 { 开头、} 结尾，且至少含 "version" 字段；
    /// 截断档 / 空对象可据此提前拦截，避免 JsonUtility 宽松解析成默认档。
    /// </summary>
    static bool LooksLikeCompleteJson(string json)
    {
        if (string.IsNullOrEmpty(json)) return false;
        var trimmed = json.Trim();
        return trimmed.Length >= 2
            && trimmed[0] == '{'
            && trimmed[trimmed.Length - 1] == '}'
            && trimmed.IndexOf("\"version\"", StringComparison.Ordinal) >= 0;
    }

    static SaveData TryReadFile(out LoadState state)
    {
        state = LoadState.Missing;
        var path = Path.Combine(Application.persistentDataPath, FileName);

        bool exists = false;
        try { exists = File.Exists(path); }
        catch (Exception e) { Debug.LogWarning("[Save] File.Exists 失败：" + e.Message); }

        long len = -1;
        try { if (exists) len = new FileInfo(path).Length; } catch { }
        Debug.Log("[Save] 读档 path=" + path + " exists=" + exists + " len=" + len);

        if (!exists) return null;

        state = LoadState.Failed;
        try
        {
            var json = File.ReadAllText(path, Encoding.UTF8);
            if (!LooksLikeCompleteJson(json))
            {
                // 截断档 JsonUtility 可能宽松地解析成默认值，必须提前拦截
                Debug.LogWarning("[Save] 主档为空或 JSON 结构不完整（疑似截断），len=" + (json != null ? json.Length : 0));
                return null;
            }
            var d = JsonUtility.FromJson<SaveData>(json);
            if (d == null)
            {
                Debug.LogWarning("[Save] 主档 JSON 解析为空");
                return null;
            }
            state = LoadState.Ok;
            return d;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] 主档读取/解析失败：" + e.Message);
            return null;
        }
    }

    static long NowUnix()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}
