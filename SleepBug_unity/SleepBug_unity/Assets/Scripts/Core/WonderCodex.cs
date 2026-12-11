using UnityEngine;

/// <summary>
/// 深度奇观静态目录 + 进度存档（discovered / count / firstDepth）。
/// <b>全量 79 条</b>（对照 <c>项目文档/奇观素材核对表.xlsx</c> 状态=实装）；全量 79 条规划仍在核对表。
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

    // 全量 79 个
    public static readonly Entry[] Entries =
    {
        // ── 阳光带（ZoneIndex=5）──
        new Entry { Id = "wonder_sl_reefflat", Title = "晨曦礁盘", Level = 1, ZoneIndex = 5, UnlocksForm = "", Desc = "光从水面斜下来，落在礁盘上，沙粒一颗颗亮起来。你上浮的第一段路，从这里开始变暖。" },
        new Entry { Id = "wonder_sl_kelp", Title = "摇曳海草林", Level = 1, ZoneIndex = 5, UnlocksForm = "", Desc = "成片的巨藻顺着水流摆，像一层会呼吸的帘子。光穿过叶片，碎成一地跳动的斑。" },
        new Entry { Id = "wonder_sl_coral", Title = "璀璨珊瑚礁", Level = 5, ZoneIndex = 5, UnlocksForm = "", Desc = "鹿角一样的枝、脑纹一样的石、一层层铺开的花。整座礁都在发光，几万个小东西住在里面。光最亮的地方，一顶冠慢慢转过来。" },
        new Entry { Id = "wonder_sl_rock", Title = "礁石小洞", Level = 1, ZoneIndex = 5, UnlocksForm = "", Desc = "礁壁上一处不起眼的凹陷，偶尔有银亮的小鱼一闪而入，像是某个秘密的入口。" },
        new Entry { Id = "wonder_sl_net", Title = "漂流的渔网", Level = 2, ZoneIndex = 5, UnlocksForm = "", Desc = "半透明的旧渔网随波缓缓旋舞，网眼里缠着海藻和贝壳碎片，像一封寄了很久没人拆的信。" },
        new Entry { Id = "wonder_sl_wreck_s", Title = "小沉船残骸", Level = 2, ZoneIndex = 5, UnlocksForm = "", Desc = "一艘小巧的木船静静侧卧在礁边，木板被海水浸得发白，藤壶爬满了舷窗。它好像只是累了，歇一会儿就走。" },
        new Entry { Id = "wonder_sl_zhenghe", Title = "郑和宝船残影", Level = 3, ZoneIndex = 5, UnlocksForm = "", Desc = "巨大的宝船剪影自历史深处缓缓浮起，九桅十二帆虽已残破，仍能想见当年两万料巨舶下西洋的雄浑气象。" },
        new Entry { Id = "wonder_sl_silverfleet", Title = "金银舰队沉箱", Level = 3, ZoneIndex = 5, UnlocksForm = "", Desc = "一只雕花货箱半陷在沙中，铜锁早已锈死。传说它来自某支沉没的宝藏舰队，箱中金银的微光仿佛还透得出来。" },
        new Entry { Id = "wonder_sl_maryrose", Title = "玛丽玫瑰号", Level = 4, ZoneIndex = 5, UnlocksForm = "", Desc = "亨利八世的旗舰在浅滩长眠了近五百年。残破的舷墙后方，仿佛还能听见都铎时代的号角与水手最后的呼喊。" },
        new Entry { Id = "wonder_sl_coralglow", Title = "珊瑚环礁光晕", Level = 4, ZoneIndex = 5, UnlocksForm = "", Desc = "整片环礁忽然泛起一层薄薄的磷光，不是日光，是珊瑚虫亿万次呼吸汇成的微光，像海底升起了一轮极小的月亮。" },
        // ── 晨光带（ZoneIndex=4）──
        new Entry { Id = "wonder_dn_buoy", Title = "沉没的楼阁", Level = 1, ZoneIndex = 4, UnlocksForm = "", Desc = "一整栋楼塌进海里，几层还立着，窗一格一格开着，里面积满了水。栏杆断在半空，楼梯从这头错到那头。它不是在岸边倒的，是被整块搬下来的。" },
        new Entry { Id = "wonder_dn_whalefall", Title = "鲸落遗骸", Level = 3, ZoneIndex = 4, UnlocksForm = "", Desc = "一头鲸落在这里，肉早没了，骨头还架着。肋骨之间住满了小东西。它用最后剩下的部分，养活了这一小片海。" },
        new Entry { Id = "wonder_dn_irongang", Title = "沉船·铁钢一号", Level = 5, ZoneIndex = 4, UnlocksForm = "", Desc = "船体扭成一段一段，像被谁从中间折过。舱口的铁门半开着，里面黑得没有底。螃蟹在门口立着钳子，把这儿当成了自己的城。" },
        new Entry { Id = "wonder_dn_rope", Title = "缠绕的旧缆绳", Level = 1, ZoneIndex = 4, UnlocksForm = "", Desc = "粗重的缆绳从上方垂落，在海流里绞成一团解不开的结。没人知道它从哪艘船上来，又拴着什么。" },
        new Entry { Id = "wonder_dn_container", Title = "锈蚀的集装箱", Level = 2, ZoneIndex = 4, UnlocksForm = "", Desc = "几个海运集装箱叠成歪斜的塔，锈痕像泪痕一样顺着铁皮往下淌。它们曾漂洋过海，如今只是海底的积木。" },
        new Entry { Id = "wonder_dn_raft", Title = "搁浅的木筏", Level = 2, ZoneIndex = 4, UnlocksForm = "", Desc = "半沉的木筏横在暗处，篾绳散开如触手。筏上没有桨，没有人，只有海留下的一座空房子。" },
        new Entry { Id = "wonder_dn_kursk", Title = "库尔斯克号潜艇", Level = 3, ZoneIndex = 4, UnlocksForm = "", Desc = "俄罗斯核潜艇库尔斯克号沉默地伏在巴伦支海的沙上，118名船员与它一同长眠。舱门紧闭，像一个永远解不开的谜。" },
        new Entry { Id = "wonder_dn_lusitania", Title = "路西塔尼亚号", Level = 3, ZoneIndex = 4, UnlocksForm = "", Desc = "曾是大西洋上最奢华的邮轮，贝尔法斯特建造、利物浦首航。1915年被德国U艇一枚鱼雷击中，18分钟沉入海底。" },
        new Entry { Id = "wonder_dn_anchor", Title = "远古船锚", Level = 4, ZoneIndex = 4, UnlocksForm = "", Desc = "一面比你还大的铁锚深深插进岩床，链环层层锈蚀却未断裂。它在这水下已经站了几百年，守着一艘再也不会离开的船。" },
        new Entry { Id = "wonder_dn_icecrystal", Title = "幽蓝冰晶林", Level = 4, ZoneIndex = 4, UnlocksForm = "", Desc = "不知从哪片极地漂来的寒流，在海底凝成一片幽蓝的晶林。棱面折射出冷冽的光，像把整个北极的冬都搬来了这里。" },
        // ── 暮光带（ZoneIndex=3）──
        new Entry { Id = "wonder_tw_freighter", Title = "半沉的货轮", Level = 1, ZoneIndex = 3, UnlocksForm = "", Desc = "巨轮斜插在海里，甲板已经看不见了，船首还固执地翘着。缆绳断成几截，垂进黑里。它像还在往某个港口赶。" },
        new Entry { Id = "wonder_tw_flydutch", Title = "飞翔的荷兰人号", Level = 3, ZoneIndex = 3, UnlocksForm = "", Desc = "帆影从暮光深处过来，惨白，没有风也在走。你看不清船上有没有人。它已经走了几百年，大概连自己要去哪都忘了。" },
        new Entry { Id = "wonder_tw_pirate", Title = "沉船上的大蟹", Level = 5, ZoneIndex = 3, UnlocksForm = "", Desc = "一条船断成两截横在暮光里，桅杆只剩半根，甲板上的栏杆还立着，全裹着藤壶。一只大蟹守在断口正中，钳子举着，把这里当成了城门。船骸上头悬着一群透明的伞，谁靠近，它们就往下沉一寸。" },
        new Entry { Id = "wonder_tw_cablenet", Title = "锈蚀缆网幕", Level = 1, ZoneIndex = 3, UnlocksForm = "", Desc = "成片的旧缆绳从上方垂落，织成一张巨大的帘幕。暗流穿过绳缝时发出低沉的嗡鸣，像大海在自言自语。" },
        new Entry { Id = "wonder_tw_divebell", Title = "废弃潜水钟", Level = 2, ZoneIndex = 3, UnlocksForm = "", Desc = "一只黄铜潜水钟静静悬在水中，厚重的玻璃蒙着百年的尘。它曾载着人类第一次下潜到这微光带，如今再没有人敲它的钟了。" },
        new Entry { Id = "wonder_tw_plane", Title = "失事客机残骸", Level = 2, ZoneIndex = 3, UnlocksForm = "", Desc = "机翼断片从上方缓缓飘落般定格在这里，引擎嵌入沙中。天空与海洋在此相接，一架本该属于云层的机器躺在了海底。" },
        new Entry { Id = "wonder_tw_blackbeard", Title = "黑胡子·安妮女王复仇号", Level = 3, ZoneIndex = 3, UnlocksForm = "", Desc = "黑胡子蒂奇的海盗旗舰安妮女王复仇号，四十门炮口朝天，断裂的桅杆如戟。1718年它在北卡海岸外被击沉，海盗时代随之落幕。" },
        new Entry { Id = "wonder_tw_bigbone", Title = "深海巨骨", Level = 3, ZoneIndex = 3, UnlocksForm = "", Desc = "一具不合常理的巨大骸骨横陈沙上——它太大了，大得不像任何已知生物。也许这就是水手们口中海怪的由来。" },
        new Entry { Id = "wonder_tw_lighthouse", Title = "沉没的灯塔基座", Level = 4, ZoneIndex = 3, UnlocksForm = "", Desc = "灯塔倒了，但基座仍固执地朝着海面的方向。它曾经彻夜亮着，指引迷途的船回家；如今它自己迷了路。" },
        new Entry { Id = "wonder_tw_bermuda", Title = "百慕大迷雾舰队", Level = 4, ZoneIndex = 3, UnlocksForm = "", Desc = "浓雾里浮出一支沉默的舰队——帆船、蒸汽船、潜艇，一艘接一艘。它们来自不同的年代，却在百慕大的海底找到了同一个归宿。" },
        // ── 暗流带（ZoneIndex=2）──
        new Entry { Id = "wonder_ut_ridge", Title = "暗色岩脊", Level = 1, ZoneIndex = 2, UnlocksForm = "", Desc = "一道山脊从黑暗里隆起来，棱角早被水磨圆。它不高，却把这一带分成两边。你贴着它往上，像贴着一条睡着的脊梁。" },
        new Entry { Id = "wonder_ut_coralfossil", Title = "化石珊瑚林", Level = 1, ZoneIndex = 2, UnlocksForm = "", Desc = "一片珊瑚停在生长的姿势里，枝上落满细沙。它早不是活的了，枝头却还朝着当年有光的方向。" },
        new Entry { Id = "wonder_ut_brinepool", Title = "盐晶峰", Level = 2, ZoneIndex = 2, UnlocksForm = "", Desc = "卤水里立起一片盐晶，最高的那根朝天，棱面干净得像刚切开。它们一年长不到一毫米，卤水一涨一落，就把结晶重新磨一遍。你碰到的地方，是几千年攒下来的白。" },
        new Entry { Id = "wonder_ut_blacksmoker", Title = "黑烟囱热泉", Level = 3, ZoneIndex = 2, UnlocksForm = "", Desc = "石烟囱一口一口吐黑烟，烟在水里散成羽毛的样子。挨着它的水是烫的，再远一点就是冰的。这里离地心，只隔一层壳。" },
        new Entry { Id = "wonder_ut_bronzetree", Title = "青铜神树", Level = 4, ZoneIndex = 2, UnlocksForm = "", Desc = "一棵青铜的树从沙里长出来，三层枝，九只鸟，一条龙顺着树干往下盘。绿锈爬满枝干，鸟还昂着头。它不朝向任何光——这里本来就没有光。" },
        new Entry { Id = "wonder_ut_volcano", Title = "海底火山轮廓", Level = 5, ZoneIndex = 2, UnlocksForm = "", Desc = "火山锥在暗流里显出完整的边，缝里透出一点红，一亮，一暗。它没有喷，也没有睡。你路过的时候，它正好搏动了一下。" },
        new Entry { Id = "wonder_ut_coldseep", Title = "冷泉渗流", Level = 1, ZoneIndex = 2, UnlocksForm = "", Desc = "岩缝间汩汩冒出冰凉的气泡，甲烷与硫化氢的味道弥漫在水中。这里没有阳光，却有另一种生命在暗处缓缓生长。" },
        new Entry { Id = "wonder_ut_sulfur", Title = "硫华结壳", Level = 2, ZoneIndex = 2, UnlocksForm = "", Desc = "岩面覆着一层鹅黄的硫华，像海底偷偷刷上的釉。热泉喷出的硫化氢在岩壁上析出晶体，微微发光。" },
        new Entry { Id = "wonder_ut_rig", Title = "断折的钻探架", Level = 2, ZoneIndex = 2, UnlocksForm = "", Desc = "钢铁井架从中部折断，斜斜半埋在沙里。它曾钻头朝下、深入地壳数千米，如今自己也成了被埋的东西。" },
        new Entry { Id = "wonder_ut_bismarck", Title = "俾斯麦号战列舰", Level = 3, ZoneIndex = 2, UnlocksForm = "", Desc = "德国战列舰俾斯麦号曾是大西洋上最可怕的存在。1941年它被英国皇家海军围击沉于罗弗敦群岛外，如今安静地躺在4700米深的海底。" },
        new Entry { Id = "wonder_ut_lavadome", Title = "熔岩穹丘", Level = 3, ZoneIndex = 2, UnlocksForm = "", Desc = "地心的余温在海底鼓起一座圆丘，表面还在极缓慢地蠕动。这是火焰在水下的形状——安静、沉默，却从未真正熄灭。" },
        new Entry { Id = "wonder_ut_glowcrack", Title = "发光裂缝", Level = 4, ZoneIndex = 2, UnlocksForm = "", Desc = "岩床上裂开一道蜿蜒的缝，幽蓝的光从深处渗出来。不是生物光，不是人造光——像地心底色的一道伤口，在黑暗里发着冷。" },
        new Entry { Id = "wonder_ut_titanic", Title = "泰坦尼克号残骸", Level = 4, ZoneIndex = 2, UnlocksForm = "", Desc = "永不沉没的巨轮在1912年4月15日午夜撞上冰山，两小时四十分钟后沉入北大西洋。船头朝地，船尾翘起，像一个巨大的十字架。" },
        // ── 午夜带（ZoneIndex=1）──
        new Entry { Id = "wonder_mn_saltsnow", Title = "盐壳贝冢", Level = 1, ZoneIndex = 1, UnlocksForm = "", Desc = "一层盐壳把几万只贝壳封在同一块板结的盐里，螺、扇贝、珊瑚碎枝，全朝上摊着。盐一年长一层，它们一年沉一点。这块地不像海底，像一本合上的书。" },
        new Entry { Id = "wonder_mn_moai", Title = "背向的石像", Level = 1, ZoneIndex = 1, UnlocksForm = "", Desc = "一排头从沙里露出来，只露到肩。宽额、长耳，下巴压着沙。它们全都朝同一个方向看——那边什么都没有。" },
        new Entry { Id = "wonder_mn_disc", Title = "碟形残骸", Level = 2, ZoneIndex = 1, UnlocksForm = "", Desc = "一个圆盘半陷在泥里，边缘还看得出几道台阶。它身后拖着一条三百米长的直沟，沟底平得像被抹过。它是滑过来的，然后就停在这。" },
        new Entry { Id = "wonder_mn_monolith", Title = "无名方碑", Level = 4, ZoneIndex = 1, UnlocksForm = "", Desc = "一块黑碑立着，四面磨得极平，一个字也没有。太规整了，规整得不像海能长出来的东西。谁放的，放给谁看。" },
        new Entry { Id = "wonder_mn_plesiosaur", Title = "蛇颈龙骨", Level = 4, ZoneIndex = 1, UnlocksForm = "", Desc = "一整副骨架躺在沙上，颈子细长，弯成一个问号。肋骨还合着，四只鳍摊开，像刚躺下不久。可它不该活在这个年代。" },
        new Entry { Id = "wonder_mn_beacon", Title = "午夜灯塔残骸", Level = 5, ZoneIndex = 1, UnlocksForm = "", Desc = "灯塔塌了半截，灯室还亮着。没有船会经过这里，它却一直亮。你游过去时，光刚好扫过你的背。" },
        new Entry { Id = "wonder_mn_brokenchain", Title = "断裂锚链", Level = 2, ZoneIndex = 1, UnlocksForm = "", Desc = "一截粗壮的锚链断成两半，断口崭新得像昨天才裂开。是铁链自己断了，还是上面那艘船终于松开了手？" },
        new Entry { Id = "wonder_mn_probe", Title = "失落的探测舱", Level = 2, ZoneIndex = 1, UnlocksForm = "", Desc = "一只球形探测舱孤零零地亮着微光，它的脐带早已断裂。它还在工作，还在记录，只是再也没有人听它的数据了。" },
        new Entry { Id = "wonder_mn_fossilwall", Title = "远古化石壁", Level = 3, ZoneIndex = 1, UnlocksForm = "", Desc = "整面岩壁嵌满了远古生物的印痕——三叶虫、菊石、某种尚未命名的甲壳。它们在这面墙里沉睡了数亿年，比人类的历史还要长。" },
        new Entry { Id = "wonder_mn_titanchest", Title = "泰坦沉箱", Level = 3, ZoneIndex = 1, UnlocksForm = "Zhangyu", Desc = "一只纹饰古怪的铜箱半埋在沙中，锁孔早已锈死。有人叫它泰坦之箱，传说里面装着沉没城市最后的信物。" },
        new Entry { Id = "wonder_mn_cablearray", Title = "海底电缆阵列", Level = 3, ZoneIndex = 1, UnlocksForm = "", Desc = "成束的跨洋通信电缆在海底织成一张网。数亿人的通话、邮件、影像正沿着这些细细的铜线在黑暗中奔流——你却什么也听不见。" },
        new Entry { Id = "wonder_mn_coldwar", Title = "冷战监听阵列", Level = 4, ZoneIndex = 1, UnlocksForm = "", Desc = "一排海底声纳站静伏在沙上，它们曾日夜倾听大洋的每一次心跳——苏联潜艇、导弹、鱼雷。冷战结束三十年了，它们还在听。" },
        new Entry { Id = "wonder_mn_atlantis", Title = "阿特兰蒂斯门阙", Level = 4, ZoneIndex = 1, UnlocksForm = "CrownJelly", Desc = "传说中沉没的古城，在此露出一道门阙的轮廓。石柱与台阶的线条规整得不像自然造物——也许柏拉图的故事并不只是故事。" },
        // ── 无光深渊（ZoneIndex=0）──
        new Entry { Id = "wonder_ab_pillar", Title = "暗涌岩柱", Level = 1, ZoneIndex = 0, UnlocksForm = "", Desc = "石柱从沙里顶出来，顶端消失在你看不见的地方。水流贴着柱身往上爬，把亿万年的划痕磨成哑光。它站了多久，没有谁替它记过。" },
        new Entry { Id = "wonder_ab_glasssponge", Title = "偕老同穴", Level = 1, ZoneIndex = 0, UnlocksForm = "", Desc = "一只玻璃做的花瓶立在沙上，瓶口朝天，腔里两点微光贴着壁。它们小的时候进得去，长大后出不来。就这样，一直住到了现在。" },
        new Entry { Id = "wonder_ab_nodule", Title = "深渊之握", Level = 5, ZoneIndex = 0, UnlocksForm = "", Desc = "黑暗里伸出几段腕足，交叠成一张网，比人高得多。你看不到它连着哪里，只看到吸盘一环一环亮起来，又慢慢合下去。它没有动，也没有睡。这里离所有光都太远了。" },
        new Entry { Id = "wonder_ab_hydrate", Title = "甲烷冰丘", Level = 2, ZoneIndex = 0, UnlocksForm = "", Desc = "沙下鼓起几座矮丘，顶上一层白，像结了霜的糖。偶尔有气泡冒出来，升到半路又被水压按回去。底下的东西，一直想上来。" },
        new Entry { Id = "wonder_ab_gears", Title = "齿轮残件", Level = 4, ZoneIndex = 0, UnlocksForm = "", Desc = "半副铜齿轮陷在淤泥里，齿还咬在另一枚小轮上。它转过，然后停在这个角度，再没动过。是谁在这里上了一根停不下来的发条。" },
        new Entry { Id = "wonder_ab_heart", Title = "深渊之心", Level = 5, ZoneIndex = 0, UnlocksForm = "", Desc = "一块多孔的石头卧在黑暗正中央，孔洞边缘光滑，不像被水凿的，更像是从里面顶开的。它一起一伏地涨缩，很深，很慢。你贴上去，能听见石头里有什么在呼吸。" },
        new Entry { Id = "wonder_ab_sulfide", Title = "硫化物丘", Level = 1, ZoneIndex = 0, UnlocksForm = "", Desc = "一团圆丘静卧在沙上，表面泛着金属的暗泽。热泉带来的金属硫化物逐年堆积，在这深渊里长出了一座金属的小山。" },
        new Entry { Id = "wonder_ab_templesock", Title = "失落神庙基座", Level = 2, ZoneIndex = 0, UnlocksForm = "", Desc = "一段神庙的台基露出沙面，雕饰早已被水流磨平。它曾经支撑过什么？是祭坛、神像，还是某个文明献给深海的祭品？" },
        new Entry { Id = "wonder_ab_seashell", Title = "远古巨贝壳遗迹", Level = 3, ZoneIndex = 0, UnlocksForm = "CannonJelly", Desc = "一只比人还高的贝壳化石半埋在沙中。它属于某个已经灭绝的巨蛤，在这深渊里躺了不知多少个地质年代。" },
        new Entry { Id = "wonder_ab_pyramid", Title = "海底金字塔遗迹", Level = 3, ZoneIndex = 0, UnlocksForm = "", Desc = "一座规整得不像自然产物的金字塔矗立在黑暗中。侧面对着四个方向，石块间没有砂浆。它比埃及金字塔更老，还是只是大海的又一个谜？" },
        new Entry { Id = "wonder_ab_columns", Title = "沉没神殿立柱", Level = 3, ZoneIndex = 0, UnlocksForm = "", Desc = "一排古典式石柱齐整地没入沙中，柱头的卷草纹依稀可辨。这不是希腊，不是罗马——是某个人类尚未记录的文明，把神殿建在了海底。" },
        new Entry { Id = "wonder_ab_leviabone", Title = "远古巨兽骸骨", Level = 4, ZoneIndex = 0, UnlocksForm = "Pangxie", Desc = "一具大得超乎想象的骸骨横陈在深渊里——脊椎从沙中一路延伸出去，看不到尾端。它不属于鲸，不属于任何已知物种。也许这就是深海的龙。" },
        new Entry { Id = "wonder_ab_meteor", Title = "星陨铁陨石坑", Level = 4, ZoneIndex = 0, UnlocksForm = "", Desc = "一道天外来客砸出的坑，边缘的熔融玻璃状物质还凝着宇宙的余温。这块铁从太阳系深处来，穿过大气层，在地球上找了最深的地方安家。" },
        // ── 水面（ZoneIndex=6）──
        new Entry { Id = "wonder_sf_reefedge", Title = "晨曦礁盘边缘", Level = 1, ZoneIndex = 6, UnlocksForm = "", Desc = "礁盘的边先亮起来，脚下的黑一点点退成轮廓，头顶的蓝越来越淡。" },
        new Entry { Id = "wonder_sf_spray", Title = "浪尖碎光带", Level = 3, ZoneIndex = 6, UnlocksForm = "", Desc = "浪在你头顶碎开，每一滴水都带着一点太阳。整片海面像一条流动的星河，你正从河底浮上来。" },
        new Entry { Id = "wonder_sf_daybreak", Title = "破晓天光", Level = 5, ZoneIndex = 6, UnlocksForm = "", Desc = "最后一道黑退开了，光铺满水面，没留下一点暗。你从最深处上来，穿过整片海，现在，天亮了。" },
        new Entry { Id = "wonder_sf_buoy", Title = "归航浮标", Level = 1, ZoneIndex = 6, UnlocksForm = "", Desc = "一只浮标在浪间轻轻摇晃，红白相间的漆面已被盐雾剥蚀。它标记着航道，也标记着——水面到了。" },
        new Entry { Id = "wonder_sf_foam", Title = "翻涌的浪沫", Level = 2, ZoneIndex = 6, UnlocksForm = "", Desc = "接近水面，浪沫开始在你四周翻涌，白色的气泡噼啪碎裂。这是大海的呼吸声，比你在水下听到的任何声音都要响亮。" },
        new Entry { Id = "wonder_sf_sail", Title = "远帆剪影", Level = 2, ZoneIndex = 6, UnlocksForm = "", Desc = "远处一艘船的白帆从地平线掠过，安静得像一只鸟。它不知道你刚从三千米深的地方浮上来。" },
        new Entry { Id = "wonder_sf_fishfire", Title = "漂浮的渔火", Level = 2, ZoneIndex = 6, UnlocksForm = "", Desc = "几点渔火在水面明灭，是远处渔船的探照灯。它们在夜里格外亮，像撒在海面上的一把星星。" },
        new Entry { Id = "wonder_sf_mast", Title = "破晓桅杆剪影", Level = 3, ZoneIndex = 6, UnlocksForm = "", Desc = "一根断桅刺破了晨雾，它属于某艘你在下方见过的沉船。原来它的桅杆伸出了水面——你绕了一圈，又回到了它身边。" },
        new Entry { Id = "wonder_sf_islet", Title = "晨光中的礁岛", Level = 4, ZoneIndex = 6, UnlocksForm = "", Desc = "一座小岛在晨光里缓缓浮现，棕榈树的剪影衬着粉金色的天。海鸟绕着岛盘旋，水声、风声、鸟声——这是你离开深海后听见的第一个世界。" },
        new Entry { Id = "wonder_sf_homelight", Title = "归港的灯影", Level = 4, ZoneIndex = 6, UnlocksForm = "", Desc = "港湾的灯火一盏盏亮起来，暖黄色的光在水面拉出长长的倒影。有人在岸上等着你，灯就是他们点的。" },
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
