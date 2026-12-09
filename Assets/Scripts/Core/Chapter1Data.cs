using System.Collections.Generic;

public struct Line
{
    public string who;
    public string text;
    public Line(string w, string t) { who = w; text = t; }
}

/// <summary>摊位上的货</summary>
public class Goods
{
    public char key;      // 地图上的摊位字符
    public char item;     // 进篮子后的字符
    public string name;
    public int price;
    public string vendor;
    public string line;
}

/// <summary>第一章的全部文案和货架。改内容只改这个文件。</summary>
public static class Lines
{
    public const int StartMoney = 12;
    public const int BasketSize = 5;

    /// <summary>存钱罐攒到这个数就能砸</summary>
    public const int GoalCoins = 24;

    /// <summary>
    /// 给钱规则：先把面本身卖出去（不同面不同价），
    /// 再按烹饪时切准的刀数加钱；熟客额外加。做错只给一点点，刀工不救错单。
    /// </summary>
    public const int PayPerCut = 2;        // 每切准一刀 +2
    public const int PayRegularBonus = 4;  // 熟客加成
    public const int PayWrong = 1;         // 做错

    /// <summary>一碗面的底价：料越贵，卖得越贵</summary>
    struct DishDef
    {
        public string name;
        public int price;
    }

    /// <summary>按菜名反查价格（外卖单用）</summary>
    public static int DishPriceOf(string dishName)
    {
        foreach (var kv in DishBook)
            if (kv.Value.name == dishName) return kv.Value.price;

        return 10;
    }

    // key = 除面以外的配料，按字符排序去重拼起来
    static readonly Dictionary<string, DishDef> DishBook = new Dictionary<string, DishDef>
    {
        { "",    new DishDef { name = "光面",       price = 5 } },
        { "o",   new DishDef { name = "葱油面",     price = 7 } },
        { "e",   new DishDef { name = "蛋面",       price = 7 } },
        { "g",   new DishDef { name = "青菜面",     price = 8 } },
        { "eo",  new DishDef { name = "葱油蛋面",   price = 8 } },
        { "eg",  new DishDef { name = "青菜蛋面",   price = 9 } },
        { "go",  new DishDef { name = "葱油青菜面", price = 9 } },
        { "m",   new DishDef { name = "肉丝面",     price = 13 } },

        { "b",   new DishDef { name = "豆芽面",     price = 8 } },
        { "c",   new DishDef { name = "辣面",       price = 8 } },
        { "bc",  new DishDef { name = "豆芽辣面",   price = 9 } },
        { "gb",  new DishDef { name = "豆芽青菜面", price = 9 } },
        { "gc",  new DishDef { name = "辣椒青菜面", price = 9 } },

        { "mb",  new DishDef { name = "豆芽肉丝面", price = 15 } },
        { "mc",  new DishDef { name = "辣椒肉丝面", price = 15 } },
        { "mg",  new DishDef { name = "青菜肉丝面", price = 14 } },

        { "M",   new DishDef { name = "牛肉面",     price = 16 } },
        { "Mb",  new DishDef { name = "牛肉豆芽面", price = 17 } },
        { "Mc",  new DishDef { name = "红烧牛肉面", price = 18 } },
        { "Mg",  new DishDef { name = "青菜牛肉面", price = 18 } },
        { "Mm",  new DishDef { name = "双拼肉面",   price = 19 } },
        { "u",   new DishDef { name = "凉面",       price = 12 } },
        { "Mu",  new DishDef { name = "牛肉凉面",   price = 20 } },
    };

    public static string DishKey(List<char> picked)
    {
        var chars = new List<char>();
        foreach (var c in picked)
            if (c != 'n' && !chars.Contains(c)) chars.Add(c);

        chars.Sort();
        return new string(chars.ToArray());
    }

    static int ExtraValue(char c)
    {
        switch (c)
        {
            case 'g': return 2;
            case 'o': return 1;
            case 'e': return 1;
            case 'm': return 3;
            case 'b': return 2;
            case 'c': return 1;
            case 'M': return 6;
            case 'u': return 2;
            case 'x': return 1;
            default: return 1;
        }
    }

    /// <summary>没有收录的搭配也能做，只是按料算钱</summary>
    public static int DishPrice(List<char> picked)
    {
        string key = DishKey(picked);
        if (DishBook.TryGetValue(key, out var d)) return d.price;

        int v = 5;
        foreach (var c in picked) v += ExtraValue(c);
        return v;
    }

    public static readonly Goods[] Market =
    {
        new Goods { key = '1', item = 'n', name = "面",   price = 4, vendor = "面摊老板", line = "四块。今年的新麦，磨得细。" },
        new Goods { key = '2', item = 'g', name = "青菜", price = 3, vendor = "菜贩",     line = "三块。早起从棚里摘的，露水还没干。" },
        new Goods { key = '3', item = 'o', name = "葱",   price = 1, vendor = "葱摊阿婆", line = "一块。拿两根，回去切细点。" },
        new Goods { key = '4', item = 'e', name = "鸡蛋", price = 2, vendor = "蛋摊",     line = "两块。土鸡蛋，蛋黄能立住。" },
        new Goods { key = '5', item = 'm', name = "肉",   price = 7, vendor = "肉铺",     line = "七块。后腿。要肥的搭你一点。" },
        new Goods { key = '6', item = 'b', name = "豆芽", price = 2, vendor = "豆芽摊",   line = "两块。早上刚发的，根还白。" },
        new Goods { key = '7', item = 'c', name = "辣椒", price = 2, vendor = "辣摊",     line = "两块。朝天椒，放半根就够。" },
        new Goods { key = '8', item = 'M', name = "牛肉", price = 9, vendor = "牛肉铺",   line = "九块。腱子。炖得烂，面汤也香。" },
        new Goods { key = '9', item = 'u', name = "黄瓜", price = 2, vendor = "瓜摊",     line = "两块。顶花带刺，拍着吃脆。" },
        new Goods { key = '0', item = 'x', name = "西瓜", price = 3, vendor = "水果摊",   line = "三块。沙瓤的，切开就淌水。" },
    };

    public static Goods FindGoods(char key)
    {
        for (int i = 0; i < Market.Length; i++)
            if (Market[i].key == key) return Market[i];
        return null;
    }

    public static string NameOf(char item)
    {
        for (int i = 0; i < Market.Length; i++)
            if (Market[i].item == item) return Market[i].name;
        return "东西";
    }

    /// <summary>没放面就做不了面。返回 null 表示做不了。</summary>
    public static string DishName(List<char> picked)
    {
        if (picked == null || !picked.Contains('n')) return null;

        string key = DishKey(picked);
        if (DishBook.TryGetValue(key, out var d)) return d.name;

        // 没收录的搭配：按料起个名
        string s = "";
        foreach (var c in picked)
        {
            if (c == 'n') continue;
            s += NameOf(c) + "·";
        }
        return s.TrimEnd('·') + "面";
    }

    // ---------------- 配方 ----------------

    public const string RecipeTitle = "灶上的规矩";
    /// <summary>第一章的配方板：只有开张时那八样</summary>
    public const string RecipeText1 =
        "光面　　　　面　　　　　　　　5 元\n" +
        "葱油面　　　面 · 葱　　　　　　7 元\n" +
        "蛋面　　　　面 · 蛋　　　　　　7 元\n" +
        "青菜面　　　面 · 青菜　　　　　8 元\n" +
        "葱油蛋面　　面 · 葱 · 蛋　　　　8 元\n" +
        "青菜蛋面　　面 · 青菜 · 蛋　　　9 元\n" +
        "葱油青菜面　面 · 青菜 · 葱　　　9 元\n" +
        "肉丝面　　　面 · 肉　　　　　　13 元";

    /// <summary>第二章的配方板：菜单扩了</summary>
    public const string RecipeText =
        "光面　　　　面　　　　　　　　5 元\n" +
        "葱油面　　　面 · 葱　　　　　　7 元\n" +
        "蛋面　　　　面 · 蛋　　　　　　7 元\n" +
        "青菜面　　　面 · 青菜　　　　　8 元\n" +
        "葱油蛋面　　面 · 葱 · 蛋　　　　8 元\n" +
        "青菜蛋面　　面 · 青菜 · 蛋　　　9 元\n" +
        "葱油青菜面　面 · 青菜 · 葱　　　9 元\n" +
        "肉丝面　　　面 · 肉　　　　　　13 元\n" +
        "豆芽面　　　面 · 豆芽　　　　　8 元\n" +
        "辣面　　　　面 · 辣椒　　　　　8 元\n" +
        "青菜肉丝面　面 · 肉 · 青菜　　　14 元\n" +
        "豆芽肉丝面　面 · 肉 · 豆芽　　　15 元\n" +
        "辣椒肉丝面　面 · 肉 · 辣椒　　　15 元\n" +
        "牛肉面　　　面 · 牛肉　　　　　16 元\n" +
        "牛肉豆芽面　面 · 牛肉 · 豆芽　　17 元\n" +
        "红烧牛肉面　面 · 牛肉 · 辣椒　　18 元";
    public const string RecipeCite = "—— 外婆拿浆糊贴在灶边的，边角卷了";

    // ---------------- 开场 ----------------

    public static readonly Line[] Intro =
    {
        new Line("", "腊月。雪下了一夜，巷口的车辙还没压实。"),
        new Line("", "卷帘门卡住了。使了两下劲才拉上去，灰扑了一脸。"),
        new Line("小满", "三个月没开门了。"),
        new Line("小满", "灶在里屋。先买菜。"),
        new Line("小满", "口袋里有十二块。够买一碗面的。"),
    };

    // ---------------- 提示 ----------------

    public static readonly Line[] StoveLocked =
    {
        new Line("小满", "篮子是空的。"),
        new Line("小满", "……先得有面。"),
    };

    public static readonly Line[] TableLocked =
    {
        new Line("小满", "面还没做呢。"),
    };

    public static readonly Line[] NoCustomer =
    {
        new Line("小满", "这桌没人。"),
    };

    public static readonly Line[] BasketFull =
    {
        new Line("小满", "拿不下了。先去做一碗。"),
    };

    public static readonly Line[] NoMoney =
    {
        new Line("商贩", "就这点钱？下回吧。"),
    };

    /// <summary>钱不够又没面时的兜底：赊一把，不卡关</summary>
    public static readonly Line[] Credit =
    {
        new Line("面摊老板", "钱不够？先拿去。"),
        new Line("面摊老板", "街里街坊的，下回一起给。"),
    };

    public static readonly Line[] CounterLine =
    {
        new Line("小满", "账本还是空的。"),
        new Line("小满", "赚的都在手上。存进罐里，才算攒下。"),
    };

    public static readonly Line[] PiggyIdle =
    {
        new Line("小满", "罐子还轻。"),
        new Line("小满", "端两碗面，钱就进来了。"),
    };

    public static readonly Line[] SmashLine =
    {
        new Line("小满", "……砸开了。"),
        new Line("小满", "底下压着一张纸。"),
    };

    // ---------------- 客人说话 ----------------

    /// <summary>进门随口一句，带点年头</summary>
    public static readonly string[] Quotes =
    {
        "现在买菜都扫码。我这一把零钱，掏出来人家还嫌麻烦。",
        "六几年那会儿，买块豆腐要攥着票，还得赶早。",
        "村口通快递了。闺女从广州寄东西，隔天就到。",
        "这巷子去年改的下水。往年一下雪，化开能淹到脚脖子。",
        "我家那口子送外卖，一天六十单，回来鞋都是湿的。",
        "现在超市的菜，冬天也有黄瓜。我孙子都不信。",
        "以前冬天就白菜萝卜，一缸腌菜吃半年。",
        "我妈那个社区食堂，六十岁以上打八折，一顿五块。",
    };

    /// <summary>熟客进门的话</summary>
    public static readonly string[] QuotesRegular =
    {
        "又来了。你家这口锅，我认得味儿。",
        "上回那碗，我念叨了三天。",
        "少放盐。我这血压，医生盯着呢。",
    };

    public static Line[] Praise()
    {
        return new[]
        {
            new Line("客人", "对。就是这个。"),
            new Line("客人", "……你外婆那时候，也是这么个咸淡。"),
        };
    }

    public static Line[] PraiseRegular()
    {
        return new[]
        {
            new Line("客人", "还是你。这碗比上回还稳。"),
            new Line("客人", "多给四块。别嫌少，我也就这点。"),
        };
    }

    public static Line[] Sorry()
    {
        return new[]
        {
            new Line("客人", "这什么呀。"),
            new Line("客人", "我说的是别的。下回听清楚。"),
        };
    }

    public static readonly Line[] WrongTable =
    {
        new Line("小满", "这桌没人。"),
    };

    // ---------------- 卡片 ----------------

    public const string NoteText = "葱要冷油下锅。";
    public const string NoteCite = "—— 外婆的纸条 · 第一张";

    public const string RadioText = "……从今年起，全国停止使用粮票。\n城镇居民口粮，全部放开供应……";
    public const string RadioCite = "收音机 · 1993";

    public const string PolicyText = "确保谷物基本自给、口粮绝对安全。";
    public const string PolicyCite = "——《中国的粮食安全》白皮书，2019 年 10 月";

    public const string EndTitle = "第一章 · 开张";
    public const string EndHint = "按 R 重来";
}
