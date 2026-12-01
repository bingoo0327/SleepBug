using UnityEngine;

/// <summary>
/// 到达提示文案目录：深度带 / 破水面 / 离线等，共用同一 Prefab + 动画。
/// </summary>
public static class SurfaceWonderCatalog
{
    public const string SurfaceFirst = "surface_first";
    public const string SurfaceAgain = "surface_again";
    public const string OfflineReturn = "offline_return";

    public struct Entry
    {
        public string Id;
        public string Title;
        /// <summary>支持 {n} = 通关次数。</summary>
        public string Body;
        public bool UnlockGolden;
        public bool PulseBackdrop;
        /// <summary>是否冻结主玩法输入（报幕播放中一律冻结，见 SurfaceWonder.IsBlocking）。</summary>
        public bool BlocksInput;
        /// <summary>暗化遮罩透明度（0 表示用默认 0.35）。奇观用更轻的值如 0.15。</summary>
        public float DimAlpha;
        /// <summary>L5 奇观解锁生物形态 Id（非空则在播放时调 MorphShop.Unlock）。绝不设 UnlockGolden。</summary>
        public string UnlockFormId;
    }

    static readonly Entry[] Fixed =
    {
        new Entry
        {
            Id = SurfaceFirst,
            Title = "奇迹",
            Body = "你碰到了水面。\n图鉴里，有什么在慢慢亮起来。",
            UnlockGolden = true,
            PulseBackdrop = true,
            BlocksInput = true,
            DimAlpha = 0.35f,
        },
        new Entry
        {
            Id = SurfaceAgain,
            Title = "奇迹",
            Body = "你又一次碰到了水面。\n这是第 {n} 次奇迹。",
            UnlockGolden = true,
            PulseBackdrop = true,
            BlocksInput = true,
            DimAlpha = 0.35f,
        },
        new Entry
        {
            Id = OfflineReturn,
            Title = "离线归来",
            Body = "海里多了漂浮物，点一点收集水滴。",
            UnlockGolden = false,
            PulseBackdrop = false,
            BlocksInput = true,
            DimAlpha = 0.35f,
        },
    };

    public static Entry ResolveSurface(int clearCount)
    {
        string id = clearCount <= 1 ? SurfaceFirst : SurfaceAgain;
        return Get(id, clearCount);
    }

    /// <summary>深度带到达：标题=带名，正文=已抵达 + 描述。</summary>
    public static Entry ForZone(DepthZoneSystem.Zone zone)
    {
        return new Entry
        {
            Id = "zone:" + (zone.Name ?? ""),
            Title = zone.Name ?? "",
            Body = string.IsNullOrEmpty(zone.Desc)
                ? "已抵达"
                : "已抵达\n" + zone.Desc,
            UnlockGolden = false,
            PulseBackdrop = false,
            BlocksInput = true,
            DimAlpha = 0.35f,
        };
    }

    public static Entry ForCustom(string title, string body)
    {
        return new Entry
        {
            Id = "custom",
            Title = title ?? "",
            Body = body ?? "",
            UnlockGolden = false,
            PulseBackdrop = false,
            BlocksInput = true,
            DimAlpha = 0.35f,
        };
    }

    /// <summary>深度奇观出场提示：播放中冻结输入，避免叠播；轻暗化。</summary>
    public static Entry ForWonder(string title, string body)
    {
        return new Entry
        {
            Id = "wonder",
            Title = title ?? "",
            Body = body ?? "",
            UnlockGolden = false,
            PulseBackdrop = false,
            BlocksInput = true,
            DimAlpha = 0.15f,
            UnlockFormId = null,
        };
    }

    /// <summary>新手引导：与奇观同节奏，播放中冻结输入。</summary>
    public static Entry ForGuide(string title, string body)
    {
        return ForWonder(title, body);
    }

    /// <summary>成就 / 图鉴解锁风：轻暗化、轻脉冲背景；播放中冻结输入。</summary>
    public static Entry ForCodexUnlock(string title, string body)
    {
        return new Entry
        {
            Id = "codex_unlock",
            Title = title ?? "",
            Body = body ?? "",
            UnlockGolden = false,
            PulseBackdrop = true,
            BlocksInput = true,
            DimAlpha = 0.15f,
            UnlockFormId = null,
        };
    }

    /// <summary>L5 传说解锁提示（接在叙事之后队列播放）。</summary>
    public static Entry ForWonderUnlock(string wonderTitle, string formName)
    {
        return new Entry
        {
            Id = "wonder_unlock",
            Title = "相遇 " + (formName ?? ""),
            Body = "你在深处遇见了「" + (wonderTitle ?? "") + "」\n解锁了「" + (formName ?? "") + "」的相遇",
            UnlockGolden = false,
            PulseBackdrop = true,
            BlocksInput = true,
            DimAlpha = 0.15f,
            UnlockFormId = null,
        };
    }

    public static Entry Get(string id, int clearCount = 1)
    {
        for (int i = 0; i < Fixed.Length; i++)
        {
            if (Fixed[i].Id != id) continue;
            return Format(Fixed[i], clearCount);
        }
        return Format(Fixed[0], clearCount);
    }

    public static bool Has(string id)
    {
        for (int i = 0; i < Fixed.Length; i++)
            if (Fixed[i].Id == id) return true;
        return false;
    }

    static Entry Format(Entry e, int n)
    {
        if (n < 1) n = 1;
        e.Body = (e.Body ?? "").Replace("{n}", n.ToString());
        return e;
    }
}
