using System;

/// <summary>签到奖励类型。</summary>
public enum SignInRewardType
{
    Drops = 0,
    PermanentForm = 1,
    SkinPlaceholder = 2,
    Music = 3,
}

/// <summary>单档签到奖励（天次 / 奖励类型 / 数量 / 形态 Id）。</summary>
[Serializable]
public class SignInRewardTier
{
    /// <summary>1–7。</summary>
    public int Day;
    public SignInRewardType Type;
    public int Amount;
    /// <summary>PermanentForm 对应 MorphShop 形态 Id；皮肤占位为空串。</summary>
    public string FormId;
    /// <summary>格子短文案，如「水滴 ×100」「深海魔方」「周签皮肤」。</summary>
    public string CellLabel;
    /// <summary>奖励名，如「水滴 ×100」「深海魔方」「周签皮肤」。</summary>
    public string RewardName;
}

/// <summary>
/// 7 天签到静态配置（数值集中在此，便于后续调参）。
/// D3 按周期赠送音乐：周期 1 古筝流水（guzheng）、周期 2 流水鸟鸣（streambird）、周期 3+ 兜底水滴 ×175；
/// D7 按周期赠送：周期 1 小海龟（Turtle）、周期 2 深海魔方（Mofang）、周期 3+ 兜底水滴 ×300。
/// 皮肤配置位 Day7SkinFormIdsByCycle 保留：后续周期填配置位即可。
/// </summary>
public static class SignInRewardConfig
{
    /// <summary>规则版本号，随档位调整递增。</summary>
    public const int RuleVersion = 2;

    public const int CycleDays = 7;
    public const int MaxMakeupPerCycle = 2;
    /// <summary>补签单日尝试上限（发起广告前占用一次）。</summary>
    public const int MaxMakeupAttemptsPerDay = 5;

    public const string MofangFormId = "Mofang";
    public const string Day7PlaceholderLabel = "周签皮肤";
    /// <summary>周期 3+ D7 兜底水珠数量。</summary>
    public const int CycleFallbackDrops = 300;

    /// <summary>
    /// D7 皮肤配置位：下标 0 = 第 1 轮周期，1 = 第 2 轮 …。
    /// 周期 1 D7 送小海龟（Turtle），周期 2 D7 送深海魔方（Mofang）。
    /// 周期 3+ 留空（D7 兜底为水滴 ×300）。
    /// </summary>
    public static readonly string[] Day7SkinFormIdsByCycle =
    {
        "Turtle", // 周期 1（首周）· D7 小海龟
        "Mofang", // 周期 2 · D7 深海魔方
        "", // 周期 3
        "", // 周期 4
        "", // 周期 5
        "", // 周期 6
        "", // 周期 7
        "", // 周期 8
    };

    /// <summary>固定 7 档。D7 基准档为深海魔方，运行时按周期经 ResolveTier 解析（周期 1 海龟、周期 2 魔方、周期 3+ 兜底水滴）。</summary>
    public static readonly SignInRewardTier[] Tiers =
    {
        new SignInRewardTier { Day = 1, Type = SignInRewardType.Drops, Amount = 100, FormId = "", CellLabel = "水滴 ×100", RewardName = "水滴 ×100" },
        new SignInRewardTier { Day = 2, Type = SignInRewardType.Drops, Amount = 150, FormId = "", CellLabel = "水滴 ×150", RewardName = "水滴 ×150" },
        new SignInRewardTier { Day = 3, Type = SignInRewardType.Drops, Amount = 175, FormId = "", CellLabel = "水滴 ×175", RewardName = "水滴 ×175" },
        new SignInRewardTier { Day = 4, Type = SignInRewardType.Drops, Amount = 200, FormId = "", CellLabel = "水滴 ×200", RewardName = "水滴 ×200" },
        new SignInRewardTier { Day = 5, Type = SignInRewardType.Drops, Amount = 250, FormId = "", CellLabel = "水滴 ×250", RewardName = "水滴 ×250" },
        new SignInRewardTier { Day = 6, Type = SignInRewardType.Drops, Amount = 300, FormId = "", CellLabel = "水滴 ×300", RewardName = "水滴 ×300" },
        new SignInRewardTier { Day = 7, Type = SignInRewardType.PermanentForm, Amount = 0, FormId = MofangFormId, CellLabel = "深海魔方", RewardName = "深海魔方" },
    };

    public static SignInRewardTier Get(int day)
    {
        int i = day - 1;
        if (i < 0 || i >= Tiers.Length) return null;
        return Tiers[i];
    }

    /// <summary>取指定周期的 D7 皮肤形态 Id；未配置返回空串（占位）。</summary>
    public static string SkinFormIdForCycle(int cycleIndex)
    {
        if (cycleIndex < 1) cycleIndex = 1;
        int i = cycleIndex - 1;
        if (i < 0 || i >= Day7SkinFormIdsByCycle.Length) return "";
        return Day7SkinFormIdsByCycle[i] ?? "";
    }

    /// <summary>解析某周期某天的实际档位（D7 按周期取皮肤配置位）。返回副本，避免改静态表。</summary>
    public static SignInRewardTier ResolveTier(int day, int cycleIndex)
    {
        var src = Get(day);
        if (src == null) return null;
        var t = new SignInRewardTier
        {
            Day = src.Day,
            Type = src.Type,
            Amount = src.Amount,
            FormId = src.FormId,
            CellLabel = src.CellLabel,
            RewardName = src.RewardName,
        };
        if (day == 3)
        {
            int cycle = cycleIndex < 1 ? 1 : cycleIndex;
            if (cycle == 1)
            {
                t.Type = SignInRewardType.Music;
                t.Amount = 0;
                t.FormId = MusicService.IdGuzheng;
                t.CellLabel = MusicService.NameOf(MusicService.IdGuzheng);
                t.RewardName = t.CellLabel;
            }
            else if (cycle == 2)
            {
                t.Type = SignInRewardType.Music;
                t.Amount = 0;
                t.FormId = MusicService.IdStreambird;
                t.CellLabel = MusicService.NameOf(MusicService.IdStreambird);
                t.RewardName = t.CellLabel;
            }
            // 周期 3+：保留 D3 默认水滴 ×175 档
        }
        else if (day == 7)
        {
            string skinId = SkinFormIdForCycle(cycleIndex);
            if (!string.IsNullOrEmpty(skinId))
            {
                t.Type = SignInRewardType.PermanentForm;
                t.FormId = skinId;
                var f = MorphShop.Find(skinId);
                if (f.Id == skinId && !string.IsNullOrEmpty(f.Name))
                {
                    t.CellLabel = f.Name;
                    t.RewardName = f.Name;
                }
            }
            else
            {
                // 周期 3+ 空配置位：兜底水珠，不回落 Tiers[6] 的默认魔方档
                t.Type = SignInRewardType.Drops;
                t.Amount = CycleFallbackDrops;
                t.FormId = "";
                t.CellLabel = "水滴 ×" + CycleFallbackDrops;
                t.RewardName = "水滴 ×" + CycleFallbackDrops;
            }
        }
        return t;
    }

    public static string RewardTypeKey(SignInRewardType type)
    {
        switch (type)
        {
            case SignInRewardType.Drops: return "drops";
            case SignInRewardType.PermanentForm: return "form";
            case SignInRewardType.Music: return "music";
            default: return "skin";
        }
    }

    public static string CellLabelFor(int day)
    {
        var t = Get(day);
        return t != null ? t.CellLabel : "";
    }

    public static string CellLabelFor(int day, int cycleIndex)
    {
        var t = ResolveTier(day, cycleIndex);
        if (t == null) return "";
        if (!string.IsNullOrEmpty(t.FormId) && t.Type == SignInRewardType.PermanentForm)
        {
            var f = MorphShop.Find(t.FormId);
            if (f.Id == t.FormId && !string.IsNullOrEmpty(f.Name)) return f.Name;
        }
        return t.CellLabel;
    }
}
