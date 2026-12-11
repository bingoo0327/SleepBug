/// <summary>
/// 垃圾图鉴条目（文案温柔、不说教）。第 5 格为黄金水母悬念位。
/// Category 用于事件图鉴通栏排序：先垃圾、再瓶子（含 Mystery）、再环境遇见（小虾）、后接 WonderCodex。
/// </summary>
public static class TrashCodex
{
    public enum Category
    {
        Trash,
        Bottle,
        Mystery,
        /// <summary>环境遇见（如点击荧光小虾）。</summary>
        Life,
    }

    public struct Entry
    {
        public string Id;
        public string Title;
        public string Desc;
        public int KindIndex; // 0..3 对应 TrashSpawner；黄金为 -1；小虾为 -2；七彩小虾为 -3
        public bool IsMystery;
        public Category Cat;
    }

    public static readonly Entry[] Entries =
    {
        new Entry
        {
            Id = "bottle",
            Title = "塑料瓶",
            Desc = "它在这里躺了很久。比你来到这里的时间，久得多。",
            KindIndex = 0,
            Cat = Category.Bottle,
        },
        new Entry
        {
            Id = "can",
            Title = "易拉罐",
            Desc = "曾经装过某个人的一天。现在它只是漂着。",
            KindIndex = 1,
            Cat = Category.Trash,
        },
        new Entry
        {
            Id = "bag",
            Title = "塑料袋",
            Desc = "像水母。所以会有水母误食它。你把它带走了。",
            KindIndex = 2,
            Cat = Category.Trash,
        },
        new Entry
        {
            Id = "driftBottle",
            Title = "漂流瓶",
            Desc = "有人把心事装进瓶子，海又把它送到你面前。",
            KindIndex = 3,
            Cat = Category.Bottle,
        },
        new Entry
        {
            Id = "golden",
            Title = "???",
            Desc = "还在更深的地方。",
            KindIndex = -1,
            IsMystery = true,
            Cat = Category.Mystery,
        },
        new Entry
        {
            Id = "xia",
            Title = "荧光小虾",
            Desc = "它自己会发光。你只是轻轻碰了一下，它就把一点光留给了你。",
            KindIndex = -2,
            Cat = Category.Life,
        },
        new Entry
        {
            Id = "xiaRare",
            Title = "七彩小虾",
            Desc = "深海里难得一见的颜色。它游过时像藏起一小片彩虹；能遇见它，是很稀少的运气。",
            KindIndex = -3,
            Cat = Category.Life,
        },
    };

    public static string TitleOfKind(int kind)
    {
        if (kind < 0 || kind >= 4) return "???";
        return Entries[kind].Title;
    }

    public static string DescOfKind(int kind)
    {
        if (kind < 0 || kind >= 4) return "";
        return Entries[kind].Desc ?? "";
    }
}
