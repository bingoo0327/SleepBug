using UnityEngine;

/// <summary>
/// 深度奇观静态目录 + 进度存档（discovered / count / firstDepth）。
/// <b>本版实装 30 条</b>（对照 <c>项目文档/奇观素材核对表.xlsx</c> 状态=实装）；全量 70 条规划仍在核对表。
/// ZoneIndex 对应 DepthZoneSystem.Zones：0=无光深渊 1=午夜 2=暗流 3=暮光 4=晨光 5=阳光 6=水面。
/// </summary>
public static class WonderCodex
{
    public struct Entry
    {
        public string Id;
        public string Title;
        public string Desc;
        public int ZoneIndex;  // 0..6
        public int Level;      // 1..5（L1 寻常 ~ L5 传说）
        public string UnlocksForm; // 空串=不解锁生物
    }

    // 本版实装 30 个（对照 项目文档/奇观素材核对表.xlsx 状态=实装）
    public static readonly Entry[] Entries =
    {
        // ── 阳光带（ZoneIndex=5）──
        new Entry { Id = "wonder_sl_reefflat", Title = "晨曦礁盘", Level = 1, ZoneIndex = 5, UnlocksForm = "", Desc = "光从水面斜下来，落在礁盘上，沙粒一颗颗亮起来。你上浮的第一段路，从这里开始变暖。" },
        new Entry { Id = "wonder_sl_kelp", Title = "摇曳海草林", Level = 1, ZoneIndex = 5, UnlocksForm = "", Desc = "成片的巨藻顺着水流摆，像一层会呼吸的帘子。光穿过叶片，碎成一地跳动的斑。" },
        new Entry { Id = "wonder_sl_coral", Title = "璀璨珊瑚礁", Level = 5, ZoneIndex = 5, UnlocksForm = "Zhangyu", Desc = "鹿角一样的枝、脑纹一样的石、一层层铺开的花。整座礁都在发光，几万个小东西住在里面。光最亮的地方，一顶冠慢慢转过来。" },
        // ── 晨光带（ZoneIndex=4）──
        new Entry { Id = "wonder_dn_buoy", Title = "沉降的浮标", Level = 1, ZoneIndex = 4, UnlocksForm = "", Desc = "一只红白浮标在水里慢慢转，绳子早断了。它还在标一条早就废弃的航线。" },
        new Entry { Id = "wonder_dn_whalefall", Title = "鲸落遗骸", Level = 3, ZoneIndex = 4, UnlocksForm = "", Desc = "一头鲸落在这里，肉早没了，骨头还架着。肋骨之间住满了小东西。它用最后剩下的部分，养活了这一小片海。" },
        new Entry { Id = "wonder_dn_irongang", Title = "沉船·铁钢一号", Level = 5, ZoneIndex = 4, UnlocksForm = "Pangxie", Desc = "船体扭成一段一段，像被谁从中间折过。舱口的铁门半开着，里面黑得没有底。螃蟹在门口立着钳子，把这儿当成了自己的城。" },
        // ── 暮光带（ZoneIndex=3）──
        new Entry { Id = "wonder_tw_freighter", Title = "半沉的货轮", Level = 1, ZoneIndex = 3, UnlocksForm = "", Desc = "巨轮斜插在海里，甲板已经看不见了，船首还固执地翘着。缆绳断成几截，垂进黑里。它像还在往某个港口赶。" },
        new Entry { Id = "wonder_tw_flydutch", Title = "飞翔的荷兰人号", Level = 3, ZoneIndex = 3, UnlocksForm = "", Desc = "帆影从暮光深处过来，惨白，没有风也在走。你看不清船上有没有人。它已经走了几百年，大概连自己要去哪都忘了。" },
        new Entry { Id = "wonder_tw_pirate", Title = "幽灵海盗船(防撞栏)", Level = 5, ZoneIndex = 3, UnlocksForm = "CannonJelly", Desc = "一艘覆满藤壶的海盗船横在前头，船舷包着铜，凹进去一块。炮口朝天，早就不响了。藤壶和盐霜替它守着这条船。" },
        // ── 暗流带（ZoneIndex=2）──
        new Entry { Id = "wonder_ut_ridge", Title = "暗色岩脊", Level = 1, ZoneIndex = 2, UnlocksForm = "", Desc = "一道山脊从黑暗里隆起来，棱角早被水磨圆。它不高，却把这一带分成两边。你贴着它往上，像贴着一条睡着的脊梁。" },
        new Entry { Id = "wonder_ut_coralfossil", Title = "化石珊瑚林", Level = 1, ZoneIndex = 2, UnlocksForm = "", Desc = "一片珊瑚停在生长的姿势里，枝上落满细沙。它早不是活的了，枝头却还朝着当年有光的方向。" },
        new Entry { Id = "wonder_ut_brinepool", Title = "海底盐湖", Level = 2, ZoneIndex = 2, UnlocksForm = "", Desc = "沙地上摊开一洼水，边上结着白埂，像谁用盐画了个圈。它不流，也不干，就那么沉着。低下去看，湖面还有一道很淡的岸线。" },
        new Entry { Id = "wonder_ut_blacksmoker", Title = "黑烟囱热泉", Level = 3, ZoneIndex = 2, UnlocksForm = "", Desc = "石烟囱一口一口吐黑烟，烟在水里散成羽毛的样子。挨着它的水是烫的，再远一点就是冰的。这里离地心，只隔一层壳。" },
        new Entry { Id = "wonder_ut_bronzetree", Title = "青铜神树", Level = 4, ZoneIndex = 2, UnlocksForm = "", Desc = "一棵青铜的树从沙里长出来，三层枝，九只鸟，一条龙顺着树干往下盘。绿锈爬满枝干，鸟还昂着头。它不朝向任何光——这里本来就没有光。" },
        new Entry { Id = "wonder_ut_volcano", Title = "海底火山轮廓", Level = 5, ZoneIndex = 2, UnlocksForm = "CrownJelly", Desc = "火山锥在暗流里显出完整的边，缝里透出一点红，一亮，一暗。它没有喷，也没有睡。你路过的时候，它正好搏动了一下。" },
        // ── 午夜带（ZoneIndex=1）──
        new Entry { Id = "wonder_mn_saltsnow", Title = "盐雪沉积带", Level = 1, ZoneIndex = 1, UnlocksForm = "", Desc = "盐粒从上头落下来，很慢，落在肩上也不化。这里没有四季，只有一场下了几千年的雪。" },
        new Entry { Id = "wonder_mn_moai", Title = "背向的石像", Level = 1, ZoneIndex = 1, UnlocksForm = "", Desc = "一排头从沙里露出来，只露到肩。宽额、长耳，下巴压着沙。它们全都朝同一个方向看——那边什么都没有。" },
        new Entry { Id = "wonder_mn_disc", Title = "碟形残骸", Level = 2, ZoneIndex = 1, UnlocksForm = "", Desc = "一个圆盘半陷在泥里，边缘还看得出几道台阶。它身后拖着一条三百米长的直沟，沟底平得像被抹过。它是滑过来的，然后就停在这。" },
        new Entry { Id = "wonder_mn_monolith", Title = "无名方碑", Level = 4, ZoneIndex = 1, UnlocksForm = "", Desc = "一块黑碑立着，四面磨得极平，一个字也没有。太规整了，规整得不像海能长出来的东西。谁放的，放给谁看。" },
        new Entry { Id = "wonder_mn_plesiosaur", Title = "蛇颈龙骨", Level = 4, ZoneIndex = 1, UnlocksForm = "", Desc = "一整副骨架躺在沙上，颈子细长，弯成一个问号。肋骨还合着，四只鳍摊开，像刚躺下不久。可它不该活在这个年代。" },
        new Entry { Id = "wonder_mn_beacon", Title = "午夜灯塔残骸", Level = 5, ZoneIndex = 1, UnlocksForm = "", Desc = "灯塔塌了半截，灯室还亮着。没有船会经过这里，它却一直亮。你游过去时，光刚好扫过你的背。" },
        // ── 无光深渊（ZoneIndex=0）──
        new Entry { Id = "wonder_ab_pillar", Title = "暗涌岩柱", Level = 1, ZoneIndex = 0, UnlocksForm = "", Desc = "石柱从沙里顶出来，顶端消失在你看不见的地方。水流贴着柱身往上爬，把亿万年的划痕磨成哑光。它站了多久，没有谁替它记过。" },
        new Entry { Id = "wonder_ab_glasssponge", Title = "偕老同穴", Level = 1, ZoneIndex = 0, UnlocksForm = "", Desc = "一只玻璃做的花瓶立在沙上，瓶口朝天，腔里两点微光贴着壁。它们小的时候进得去，长大后出不来。就这样，一直住到了现在。" },
        new Entry { Id = "wonder_ab_nodule", Title = "深渊结核带", Level = 2, ZoneIndex = 0, UnlocksForm = "", Desc = "沙面铺满黑色的卵石，一颗挨一颗，谁也不碰谁。它们一百万年才长几毫米。你脚下这一片，比人类的历史叠得更厚。" },
        new Entry { Id = "wonder_ab_hydrate", Title = "甲烷冰丘", Level = 2, ZoneIndex = 0, UnlocksForm = "", Desc = "沙下鼓起几座矮丘，顶上一层白，像结了霜的糖。偶尔有气泡冒出来，升到半路又被水压按回去。底下的东西，一直想上来。" },
        new Entry { Id = "wonder_ab_gears", Title = "齿轮残件", Level = 4, ZoneIndex = 0, UnlocksForm = "", Desc = "半副铜齿轮陷在淤泥里，齿还咬在另一枚小轮上。它转过，然后停在这个角度，再没动过。是谁在这里上了一根停不下来的发条。" },
        new Entry { Id = "wonder_ab_heart", Title = "深渊之心", Level = 5, ZoneIndex = 0, UnlocksForm = "", Desc = "黑暗正中央，一团光在收缩、舒展，像有什么在呼吸。它不照向任何方向，只是自己亮着。你听得见它，比看得见它更清楚。" },
        // ── 水面（ZoneIndex=6）──
        new Entry { Id = "wonder_sf_reefedge", Title = "晨曦礁盘边缘", Level = 1, ZoneIndex = 6, UnlocksForm = "", Desc = "礁盘的边先亮起来，脚下的黑一点点退成轮廓，头顶的蓝越来越淡。" },
        new Entry { Id = "wonder_sf_spray", Title = "浪尖碎光带", Level = 3, ZoneIndex = 6, UnlocksForm = "", Desc = "浪在你头顶碎开，每一滴水都带着一点太阳。整片海面像一条流动的星河，你正从河底浮上来。" },
        new Entry { Id = "wonder_sf_daybreak", Title = "破晓天光", Level = 5, ZoneIndex = 6, UnlocksForm = "", Desc = "最后一道黑退开了，光铺满水面，没留下一点暗。你从最深处上来，穿过整片海，现在，天亮了。" },
    };

    public static Entry Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return default;
        for (int i = 0; i < Entries.Length; i++)
            if (Entries[i].Id == id) return Entries[i];
        return default;
    }

    public static Entry[] PoolForZone(int zoneIndex)
    {
        var list = new System.Collections.Generic.List<Entry>();
        for (int i = 0; i < Entries.Length; i++)
            if (Entries[i].ZoneIndex == zoneIndex) list.Add(Entries[i]);
        return list.ToArray();
    }

    /// <summary>等级刷新权重（doc27 §3.2）。</summary>
    public static int WeightOf(int level)
    {
        switch (level)
        {
            case 1: return 50;
            case 2: return 30;
            case 3: return 14;
            case 4: return 5;
            case 5: return 1;
            default: return 1;
        }
    }

    /// <summary>遇见奖励水滴：L1..L5 = 10 / 20 / 50 / 100 / 300（可重复遇见）。</summary>
    public static int DropRewardOf(int level)
    {
        switch (level)
        {
            case 1: return 10;
            case 2: return 20;
            case 3: return 50;
            case 4: return 100;
            case 5: return 300;
            default: return 10;
        }
    }
}

/// <summary>
/// 奇观发现进度（存档）：discovered / 遇见次数 / 首次深度。
/// 键：sb_wonder_seen（csv）、sb_wonder_stat（Id:count:firstDepth，';' 分隔）。
/// </summary>
public static class WonderCodexProgress
{
    const string PrefSeen = "sb_wonder_seen";
    const string PrefStat = "sb_wonder_stat";

    static System.Collections.Generic.Dictionary<string, int> _count;
    static System.Collections.Generic.Dictionary<string, float> _firstDepth;
    static bool _loaded;

    static void Ensure()
    {
        if (_loaded) return;
        _loaded = true;
        _count = new System.Collections.Generic.Dictionary<string, int>();
        _firstDepth = new System.Collections.Generic.Dictionary<string, float>();

        var seen = PlayerPrefs.GetString(PrefSeen, "");
        if (!string.IsNullOrEmpty(seen))
        {
            var parts = seen.Split(',');
            foreach (var p in parts)
                if (!string.IsNullOrEmpty(p) && !_count.ContainsKey(p)) _count[p] = 0;
        }

        var stat = PlayerPrefs.GetString(PrefStat, "");
        if (!string.IsNullOrEmpty(stat))
        {
            var rows = stat.Split(';');
            foreach (var row in rows)
            {
                var f = row.Split(':');
                if (f.Length >= 3 && !string.IsNullOrEmpty(f[0]))
                {
                    int c = 0; float d = 0f;
                    int.TryParse(f[1], out c);
                    float.TryParse(f[2], out d);
                    _count[f[0]] = c;
                    _firstDepth[f[0]] = d;
                }
            }
        }
    }

    public static void MarkSeen(string id, float depth)
    {
        if (string.IsNullOrEmpty(id)) return;
        Ensure();
        if (!_count.ContainsKey(id)) { _count[id] = 0; _firstDepth[id] = depth; }
        _count[id]++;
        Save();
    }

    public static bool IsDiscovered(string id) { Ensure(); return _count.ContainsKey(id); }
    public static int CountOf(string id) { Ensure(); return _count.ContainsKey(id) ? _count[id] : 0; }
    public static float FirstDepthOf(string id) { Ensure(); return _firstDepth.ContainsKey(id) ? _firstDepth[id] : 0f; }

    /// <summary>调试：清空奇观图鉴遇见记录。</summary>
    public static void ClearAll()
    {
        Ensure();
        _count.Clear();
        _firstDepth.Clear();
        PlayerPrefs.DeleteKey(PrefSeen);
        PlayerPrefs.DeleteKey(PrefStat);
        PlayerPrefs.Save();
    }

    static void Save()
    {
        var keys = new System.Collections.Generic.List<string>(_count.Keys);
        var sb = new System.Text.StringBuilder();
        bool first = true;
        foreach (var k in keys)
        {
            if (!first) sb.Append(';');
            first = false;
            float d = _firstDepth.ContainsKey(k) ? _firstDepth[k] : 0f;
            sb.Append(k).Append(':').Append(_count[k]).Append(':').Append(d.ToString("0.#"));
        }
        PlayerPrefs.SetString(PrefSeen, string.Join(",", keys.ToArray()));
        PlayerPrefs.SetString(PrefStat, sb.ToString());
        PlayerPrefs.Save();
    }
}
