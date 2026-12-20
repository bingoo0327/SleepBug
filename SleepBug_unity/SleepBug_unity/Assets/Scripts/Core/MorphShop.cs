using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Morph shop. Forms: ShuiMu / Zhangyu / Pangxie / CannonJelly / CrownJelly / Mofang / Turtle.
/// Mofang / Turtle 为签到第 7 天赠送形态（IsGift = true），不走水滴购买、不进广告随机试用池。
/// Turtle 已恢复上架（Shelved = false，新素材已回导，商城/装备/解锁全渠道可见）。
/// Spot / FriedEgg / Golden Ids stay reserved for later; old saves that equipped them fall back to ShuiMu.
/// </summary>
public static class MorphShop
{
    public struct Form
    {
        public string Id;
        public string Name;
        public string Desc;
        public int Cost;
        public string Prefab;
        public string Controller;
        public string UpClip;
        public string ChargeClip;
        /// <summary>相对 VisualScale 的额外倍率；0 或未填视为 1。</summary>
        public float ScaleMul;
        /// <summary>相对全局 FaceYaw 的额外偏航角（度，绕 Y 轴）；0 表示沿用全局基准。仅用于修正个别模型自身朝向偏差。</summary>
        public float YawOffset;
        /// <summary>true=半透明凝胶 JellyGel；false=普通不透明 Lit（如小章鱼）。</summary>
        public bool UseGel;
        /// <summary>需先遇见的奇观 Id（深度奇观 L5 解锁前置）；空串=无前置。</summary>
        public string RequiresWonder;
        /// <summary>
        /// 奖励/赠送形态标记：true 表示该形态不可用水滴购买（TryBuy 拒绝，商城卡片不显示购买按钮/价格），
        /// 由外部系统直接授予并写入 owned（目前仅 Mofang：签到第 7 天永久赠送）。Cost 字段对赠送形态无意义。
        /// </summary>
        public bool IsGift;
        /// <summary>true=本版不对外可见（全渠道下架），资源保留挂起；商城/试用/装备均跳过，后续接回去掉即可。</summary>
        public bool Shelved;
    }

    const string PrefEquip = "sb_morph_equip";
    const string PrefOwned = "sb_morph_owned";
    const string PrefTrialId = "sb_morph_trial_id";
    const string PrefTrialExpire = "sb_morph_trial_expire";

    /// <summary>看广告随机试用的时长（秒）：15 分钟。</summary>
    public const int TrialDurationSeconds = 900;

    /// <summary>本版商城上架形态（顺序即列表顺序）。</summary>
    public static readonly Form[] Forms =
    {
        new Form
        {
            Id = "ShuiMu",
            Name = "\u666e\u901a\u6c34\u6bcd",
            Desc = "\u9ed8\u8ba4\u4e3a\u4f34\u7684\u4f1e\u76d6",
            Cost = 0,
            Prefab = "Characters/ShuiMu/ShuiMu",
            Controller = "Characters/ShuiMu/ShuiMu",
            UpClip = "ShuiMu_Up",
            ChargeClip = "ShuiMu_Charge",
            ScaleMul = 1.53f, // 1.8×0.85；最终 VisualScale×1.53≈0.765
            UseGel = true,
        },
        new Form
        {
            Id = "Zhangyu",
            Name = "\u5c0f\u7ae0\u9c7c",
            Desc = "\u516b\u722a\u8f7b\u6446\uff0c\u6df1\u6d77\u91cc\u7684\u5c0f\u673a\u7075",
            Cost = 30000,
            Prefab = "Characters/Zhangyu/Zhangyu",
            Controller = "Characters/Zhangyu/Zhangyu",
            UpClip = "Zhangyu_Up",
            ChargeClip = "Zhangyu_Charge",
            ScaleMul = 1f,
            UseGel = false,
            RequiresWonder = "wonder_mn_titanchest",
        },
        new Form
        {
            Id = "Pangxie",
            Name = "\u8783\u87f9",
            Desc = "\u6a2a\u884c\u6df1\u6d77\uff0c\u4e00\u5939\u4e00\u62db\u7684\u5c0f\u58ee\u58eb",
            Cost = 100000,
            Prefab = "Characters/Pangxie/Pangxie",
            Controller = "Characters/Pangxie/Pangxie",
            UpClip = "Pangxie_Up",
            ChargeClip = "Pangxie_Charge",
            ScaleMul = 1f,
            UseGel = false,
            RequiresWonder = "wonder_ab_leviabone",
        },
        new Form
        {
            Id = "CannonJelly",
            Name = "\u70ae\u53e3\u6c34\u6bcd",
            Desc = "\u6d51\u5706\u77ed\u89e6\u624b\uff0c\u50cf\u4e00\u5ea7\u5c0f\u70ae\u53e3",
            Cost = 180000,
            Prefab = "Characters/Cannonball/Cannonball",
            Controller = "Characters/Cannonball/Cannonball",
            UpClip = "Cannonball_Up",
            ChargeClip = "Cannonball_Charge",
            ScaleMul = 1f,
            UseGel = true,
            RequiresWonder = "wonder_ab_seashell",
        },
        new Form
        {
            Id = "CrownJelly",
            Name = "\u7687\u51a0\u6c34\u6bcd",
            Desc = "\u4f1e\u7f18\u7ffb\u5377\u5982\u51a0",
            Cost = 500000,
            Prefab = "Characters/Crown/Crown",
            Controller = "Characters/Crown/Crown",
            UpClip = "Crown_Up",
            ChargeClip = "Crown_Charge",
            ScaleMul = 0.7f, // 相对基准再缩小 30%
            UseGel = true,
            RequiresWonder = "wonder_mn_atlantis",
        },
        new Form
        {
            Id = "Mofang",
            Name = "深海魔方",
            Desc = "一九八〇年，男孩在轮船甲板上失手滑落了魔方。它沉进幽暗深海，六面色块被洋流泡得半透明，转起来还带着甲板上的一点光。",
            Cost = 0,
            Prefab = "Characters/Mofang/Mofang",
            Controller = "Characters/Mofang/Mofang",
            UpClip = "Mofang_Up",
            ChargeClip = "Mofang_Charge",
            ScaleMul = 1f,
            UseGel = true,
            RequiresWonder = "",
            IsGift = true,
        },
        new Form
        {
            Id = "Turtle",
            Name = "小海龟",
            Desc = "桨状前鳍划水，深海里慢吞吞的小航海家。",
            Cost = 0,
            Prefab = "Characters/Turtle/Turtle",
            Controller = "Characters/Turtle/Turtle",
            UpClip = "Turtle_Up",
            ChargeClip = "Turtle_Charge",
            ScaleMul = 0.78f,
            YawOffset = -90f,
            UseGel = false,
            RequiresWonder = "",
            IsGift = true,
            Shelved = false,
        },
    };

    static string _equipped;
    static HashSet<string> _owned;
    static HashSet<string> _unlocked;
    static bool _loaded;

    // 广告随机试用（15 分钟）：仅临时生效，不写 owned / unlocked / equip。
    static string _trialId;
    static long _trialExpireAt;

    const string PrefUnlocked = "sb_morph_unlocked";

    /// <summary>永久装备形态 Id；不被临时试用污染。已下架/未知形态回退默认 ShuiMu。</summary>
    public static string EquippedId
    {
        get
        {
            EnsureLoaded();
            return SanitizeFormId(_equipped);
        }
    }

    /// <summary>当前生效形态 Id：试用中返回试用形态，否则返回永久装备。已下架/未知形态回退默认 ShuiMu。</summary>
    public static string EffectiveId
    {
        get
        {
            EnsureLoaded();
            if (IsTrialActive) return _trialId;
            return SanitizeFormId(_equipped);
        }
    }

    const string DefaultFormId = "ShuiMu";

    /// <summary>形态 Id 若已下架或不在本版 Forms 中（FindIndex &lt; 0），回退默认 ShuiMu。</summary>
    public static string SanitizeFormId(string id)
    {
        return FindIndex(id) >= 0 ? id : DefaultFormId;
    }

    /// <summary>展示 / 装配用生效形态；试用中即为试用形态。</summary>
    public static Form Active
    {
        get
        {
            EnsureLoaded();
            return Find(EffectiveId);
        }
    }

    /// <summary>试用是否仍在有效期内。</summary>
    public static bool IsTrialActive
    {
        get
        {
            EnsureLoaded();
            return !string.IsNullOrEmpty(_trialId) && FindIndex(_trialId) >= 0 && _trialExpireAt > NowUnix();
        }
    }

    /// <summary>是否存在试用记录（可能已过期、尚未清理）；供到期监测使用。</summary>
    public static bool HasTrial
    {
        get
        {
            EnsureLoaded();
            return !string.IsNullOrEmpty(_trialId);
        }
    }

    /// <summary>当前试用形态 Id；无有效试用返回空串。</summary>
    public static string TrialFormId
    {
        get
        {
            EnsureLoaded();
            return IsTrialActive ? _trialId : "";
        }
    }

    /// <summary>试用剩余秒数；无试用或已过期返回 0。</summary>
    public static long TrialRemainSeconds()
    {
        EnsureLoaded();
        if (string.IsNullOrEmpty(_trialId)) return 0;
        long remain = _trialExpireAt - NowUnix();
        return remain > 0 ? remain : 0;
    }

    public static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;
        _owned = new HashSet<string>();
        var raw = PlayerPrefs.GetString(PrefOwned, "ShuiMu");
        var parts = raw.Split(',');
        for (int i = 0; i < parts.Length; i++)
        {
            var p = parts[i].Trim();
            if (p.Length > 0) _owned.Add(p);
        }
        if (!_owned.Contains("ShuiMu"))
            _owned.Add("ShuiMu");
        // 旧档兼容：占位 Id 映射（本版不上架，仅保留 owned 标记）
        if (_owned.Contains("Chrysaora")) _owned.Add("FriedEggJelly");
        if (_owned.Contains("PacificSeaNettle")) _owned.Add("SpotJelly");
        // 原海月位 → 小章鱼 Zhangyu
        if (_owned.Contains("MoonJelly"))
        {
            _owned.Add("Zhangyu");
            _owned.Remove("MoonJelly");
        }

        _equipped = PlayerPrefs.GetString(PrefEquip, "ShuiMu");
        if (_equipped == "Chrysaora") _equipped = "FriedEggJelly";
        if (_equipped == "PacificSeaNettle") _equipped = "SpotJelly";
        if (_equipped == "MoonJelly") _equipped = "Zhangyu";
        // 本版未上架形态：强制回到默认
        if (!IsReleased(_equipped) || !IsOwned(_equipped))
            _equipped = "ShuiMu";
        PlayerPrefs.SetString(PrefEquip, _equipped);
        SaveOwned();

        // 解锁态：已拥有的形态视为已解锁；再合并已存档的解锁记录（深度奇观 L5 写入）
        _unlocked = new HashSet<string>(_owned);
        var rawU = PlayerPrefs.GetString(PrefUnlocked, "");
        if (!string.IsNullOrEmpty(rawU))
        {
            var partsU = rawU.Split(',');
            for (int i = 0; i < partsU.Length; i++)
            {
                var pu = partsU[i].Trim();
                if (pu.Length > 0) _unlocked.Add(pu);
            }
        }

        // 临时试用：到期或形态已下架则视为无试用并清键（退出重进仍按时间戳继续算）
        _trialId = PlayerPrefs.GetString(PrefTrialId, "");
        long expire;
        _trialExpireAt = long.TryParse(PlayerPrefs.GetString(PrefTrialExpire, "0"), out expire)
            ? expire : 0L;
        if (!string.IsNullOrEmpty(_trialId) && (!IsReleased(_trialId) || _trialExpireAt <= NowUnix()))
            ClearTrial();
    }

    static long NowUnix()
    {
        return System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    /// <summary>本版是否在商城上架（Shelved 形态视为未上架）。</summary>
    public static bool IsReleased(string id)
    {
        return FindIndex(id) >= 0;
    }

    /// <summary>按 Id 查形态；已下架或未知 Id 回退默认 Forms[0]（ShuiMu）。</summary>
    public static Form Find(string id)
    {
        int i = FindIndex(id);
        return i >= 0 ? Forms[i] : Forms[0];
    }

    /// <summary>按 Id 查 Forms 下标；Shelved 形态按未上架口径返回 -1。</summary>
    public static int FindIndex(string id)
    {
        for (int i = 0; i < Forms.Length; i++)
            if (Forms[i].Id == id && !Forms[i].Shelved) return i;
        return -1;
    }

    public static bool IsOwned(string id)
    {
        EnsureLoaded();
        return _owned.Contains(id);
    }

    /// <summary>是否已解锁（形态 Id，由遇见对应 L5 奇观写入）。加载时已拥有也会并入。</summary>
    public static bool IsUnlocked(string id)
    {
        EnsureLoaded();
        return _unlocked != null && _unlocked.Contains(id);
    }

    /// <summary>由深度奇观系统调用：标记某形态 Id 已解锁（UnlocksForm）。重复调用安全。</summary>
    public static void Unlock(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        EnsureLoaded();
        if (_unlocked.Contains(id)) return;
        _unlocked.Add(id);
        SaveUnlocked();
        Debug.Log("[MorphShop] 解锁形态前置：" + id);
    }

    static void SaveUnlocked()
    {
        if (_unlocked == null) return;
        PlayerPrefs.SetString(PrefUnlocked, string.Join(",", new List<string>(_unlocked).ToArray()));
        PlayerPrefs.Save();
    }

    public static bool IsEquipped(string id)
    {
        EnsureLoaded();
        return _equipped == id;
    }

    /// <summary>确保 PrefUnlocked 持久化包含形态 Id（兜底：内存合并自 owned 但磁盘未写时）。</summary>
    static bool EnsureUnlockedPersisted(string id)
    {
        var raw = PlayerPrefs.GetString(PrefUnlocked, "");
        if (string.IsNullOrEmpty(raw)) return true;
        var parts = raw.Split(',');
        for (int i = 0; i < parts.Length; i++)
            if (parts[i].Trim() == id) return false;
        return true;
    }

    /// <summary>
    /// 外部系统（签到 D3 深海魔方等）幂等永久授予：同步写入 owned + unlocked 并立即落盘。
    /// 不扣水滴、不查奇观前置、不自动装备；返回 true 表示本次新增了拥有/解锁记录。
    /// </summary>
    public static bool GrantPermanent(string id, out bool newlyOwned)
    {
        newlyOwned = false;
        if (string.IsNullOrEmpty(id)) return false;
        EnsureLoaded();
        if (FindIndex(id) < 0) return false;
        bool changed = false;
        if (_owned == null) _owned = new HashSet<string>();
        if (!_owned.Contains(id))
        {
            _owned.Add(id);
            newlyOwned = true;
            changed = true;
        }
        if (_unlocked == null) _unlocked = new HashSet<string>();
        if (!_unlocked.Contains(id))
        {
            _unlocked.Add(id);
            changed = true;
        }
        if (changed)
        {
            SaveOwned();
            SaveUnlocked();
            Debug.Log("[MorphShop] 永久授予形态：" + id + "（不自动装备，当前装备=" + _equipped + "）");
        }
        else if (_unlocked.Contains(id) && EnsureUnlockedPersisted(id))
        {
            SaveUnlocked();
        }
        return changed;
    }

    public static bool TryBuy(string id, TrashSpawner trash, out string err)
    {
        err = null;
        EnsureLoaded();
        int idx = FindIndex(id);
        if (idx < 0) { err = "\u672a\u77e5\u5f62\u6001"; return false; }
        var form = Forms[idx];
        // 赠送形态不卖水滴：由签到等外部系统授予，商城购买入口一律拒绝
        if (form.IsGift) { err = "签到获取"; return false; }
        // 深度奇观解锁前置：Unlock() 写入的是形态 Id（见 SurfaceWonder → UnlockFormId）
        if (!string.IsNullOrEmpty(form.RequiresWonder) && !IsUnlocked(form.Id))
        { err = "\u9700\u5148\u9047\u89c1\u5bf9\u5e94\u5947\u89c2"; return false; }
        if (IsOwned(id)) { err = "\u5df2\u62e5\u6709"; return false; }
        if (form.Cost < 0) { err = "\u9700\u7a81\u7834\u6c34\u9762\u89e3\u9501"; return false; }
        if (trash == null) { err = "\u8d27\u5e01\u672a\u5c31\u7eea"; return false; }
        if (!trash.TrySpend(form.Cost))
        {
            err = "\u6c34\u6ef4\u4e0d\u8db3\uff08\u9700\u8981 " + form.Cost + "\uff09";
            return false;
        }
        _owned.Add(id);
        SaveOwned();
        return true;
    }

    public static bool Equip(string id, out string err)
    {
        err = null;
        EnsureLoaded();
        if (!IsReleased(id)) { err = "\u672c\u7248\u672a\u4e0a\u67b6"; return false; }
        if (!IsOwned(id)) { err = "\u5c1a\u672a\u89e3\u9501"; return false; }
        _equipped = id;
        PlayerPrefs.SetString(PrefEquip, _equipped);
        PlayerPrefs.Save();
        return true;
    }

    /// <summary>
    /// 随机试用池：本版已上架、且玩家尚未永久拥有的形态。
    /// 不检查 RequiresWonder / IsUnlocked —— 广告试用跳过奇观前置。
    /// </summary>
    public static List<Form> TrialPool()
    {
        EnsureLoaded();
        var pool = new List<Form>();
        for (int i = 0; i < Forms.Length; i++)
        {
            var form = Forms[i];
            if (form.Shelved) continue; // 本版下架形态不进试用池
            if (!IsReleased(form.Id)) continue;
            if (form.IsGift) continue; // 赠送形态不进广告随机试用池
            if (IsOwned(form.Id)) continue;
            pool.Add(form);
        }
        return pool;
    }

    /// <summary>从试用池随机取一只；池空返回 default（Id 为空）。</summary>
    public static Form PickRandomTrial()
    {
        var pool = TrialPool();
        if (pool.Count == 0) return default(Form);
        return pool[Random.Range(0, pool.Count)];
    }

    /// <summary>
    /// 开始临时试用：只写试用 Id / 到期时间戳，不写 owned / unlocked / equip。
    /// 重复调用即覆盖当前试用并重新计时。
    /// </summary>
    public static void BeginTrial(string id, int durationSeconds)
    {
        if (string.IsNullOrEmpty(id) || FindIndex(id) < 0) return;
        EnsureLoaded();
        _trialId = id;
        _trialExpireAt = NowUnix() + Mathf.Max(1, durationSeconds);
        PlayerPrefs.SetString(PrefTrialId, _trialId);
        PlayerPrefs.SetString(PrefTrialExpire, _trialExpireAt.ToString());
        PlayerPrefs.Save();
        Debug.Log("[MorphShop] 临时试用开始：" + id + "（" + durationSeconds + " 秒）");
    }

    /// <summary>清除临时试用并删除持久化键。</summary>
    public static void ClearTrial()
    {
        bool had = !string.IsNullOrEmpty(_trialId) || _trialExpireAt > 0
                   || PlayerPrefs.HasKey(PrefTrialId) || PlayerPrefs.HasKey(PrefTrialExpire);
        _trialId = "";
        _trialExpireAt = 0L;
        PlayerPrefs.DeleteKey(PrefTrialId);
        PlayerPrefs.DeleteKey(PrefTrialExpire);
        if (had) PlayerPrefs.Save();
    }

    /// <summary>黄金形态本版不上架；通关仍走图鉴揭晓，不解锁可装备形态。</summary>
    public static void UnlockGolden()
    {
        // deferred: GoldenJelly not in this ship
    }

    static void SaveOwned()
    {
        var list = new List<string>(_owned);
        PlayerPrefs.SetString(PrefOwned, string.Join(",", list.ToArray()));
        PlayerPrefs.Save();
    }

    /// <summary>重置形态拥有/装备/解锁：仅保留默认水母。</summary>
    public static void ResetProgress()
    {
        EnsureLoaded();
        ClearTrial();
        _owned.Clear();
        _owned.Add("ShuiMu");
        _equipped = "ShuiMu";
        if (_unlocked == null) _unlocked = new HashSet<string>();
        else _unlocked.Clear();
        _unlocked.Add("ShuiMu");
        PlayerPrefs.SetString(PrefEquip, "ShuiMu");
        PlayerPrefs.SetString(PrefOwned, "ShuiMu");
        PlayerPrefs.SetString(PrefUnlocked, "ShuiMu");
        PlayerPrefs.Save();
    }

    /// <summary>调试：解锁并拥有本版全部上架形态（跳过 Shelved 形态与水滴/奇观前置）。</summary>
    public static int DebugUnlockAll()
    {
        EnsureLoaded();
        if (_unlocked == null) _unlocked = new HashSet<string>();
        int n = 0;
        int releasedCount = 0;
        for (int i = 0; i < Forms.Length; i++)
        {
            if (Forms[i].Shelved) continue;
            var id = Forms[i].Id;
            if (string.IsNullOrEmpty(id)) continue;
            releasedCount++;
            if (!_unlocked.Contains(id))
            {
                _unlocked.Add(id);
                n++;
            }
            if (!_owned.Contains(id))
            {
                _owned.Add(id);
                n++;
            }
        }
        SaveOwned();
        SaveUnlocked();
        Debug.Log("[MorphShop] 调试解锁全部形态 ×" + releasedCount);
        return releasedCount;
    }
}
