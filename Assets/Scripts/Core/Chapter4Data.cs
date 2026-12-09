using System.Collections.Generic;

/// <summary>
/// 第四章：秋，团圆，终章。
/// 通关不看钱：招待完 8 桌（其中 3 桌合桌），打烊，做一碗招牌面，然后收尾。
/// </summary>
public static class Chapter4
{
    public const string Title = "第四章 · 秋";
    public const string Subtitle = "一年到头，就这一顿饭";

    public const int GoalTables = 8;
    public const int GoalParties = 3;

    // ---------------- 菜单 ----------------
    // 秋天：凉的收起来了，汤面开始好卖。合桌的人也从这里点。

    public static readonly string[] Menu =
    {
        "光面", "葱油面", "蛋面", "青菜面", "葱油蛋面", "青菜蛋面",
        "肉丝面", "豆芽面", "辣面",
        "青菜肉丝面", "豆芽肉丝面", "辣椒肉丝面",
        "牛肉面", "牛肉豆芽面", "红烧牛肉面",
    };

    // ---------------- 合桌 ----------------

    public const int PartyBonus = 12;      // 合桌加成百分比
    public const float PartyPatience = 95f;

    public static readonly Line[] PartyComeIn =
    {
        new Line("", "一家子进来了，四五个人，自己搬凳子。"),
        new Line("", "「老板，一人一碗。你看怎么配。」"),
    };

    public const string PartySit = "来了一家人，坐下一整桌";
    public const string PartyDone = "一桌吃完了　合桌加成";
    public const string PartyBroken = "一家人没坐住，散了一桌";
    public const string CloseEarly = "账台上还压着几桌。灯先别关。";
    public const string CloseReady = "可以打烊了。柜台那边，把牌子翻过来。";

    public static string PartyLabel(int served, int total)
    {
        return "合桌　" + served + " / " + total + " 碗";
    }

    // ---------------- 开场 ----------------

    public static readonly Line[] Intro =
    {
        new Line("", "天凉了。巷口的树一夜之间黄了一半。"),
        new Line("小满", "平台没停。节前的单子，一单接一单。"),
        new Line("小满", "……一年了。"),
        new Line("小满", "这店，从一个人，到今天这么些人。"),
    };

    // ---------------- 打烊 ----------------

    public static readonly Line[] Closing =
    {
        new Line("", "最后一桌走了。我把门上的牌子翻成「打烊」。"),
        new Line("", "抬头看了一眼日历，才反应过来今天是什么日子。"),
        new Line("小满", "……中秋啊。"),
    };

    // 帮手一个一个走
    public static readonly Line[] HelpersLeave =
    {
        new Line("服务员", "围裙解下来，搭在椅背上。\n「明年还来。」"),
        new Line("招待", "最后一壶茶倒完，碗洗干净，走了。"),
        new Line("打包员", "把剩下的盒子码成整齐一摞，关灯走了。"),
        new Line("大厨", "把灶擦了三遍，说明天汤还剩半锅。"),
        new Line("骑手", "接了最后一单，走到门口回头说：\n「中秋快乐。」"),
    };

    public const string AloneLine = "店里只剩我一个。灶上还有一锅汤。";

    // ---------------- 招牌面 ----------------

    public const string SignTitle = "给自己下一碗";
    public const string SignHint = "1-3 选　空格 出锅";

    public static readonly string[] SignSteps =
    {
        "汤底", "浇头", "火候",
    };

    public static readonly string[] Broths =
    {
        "骨汤 · 吊到发白",
        "清汤 · 见底",
        "红汤 · 辣子起锅前撒",
    };

    public static readonly string[] Toppings =
    {
        "青菜 · 蛋",
        "肉丝 · 葱",
        "牛肉 · 豆芽",
    };

    public static readonly string[] Heats =
    {
        "宽汤大煮",
        "两滚两凉",
        "一滚起锅",
    };

    public const string AfterBowl =
        "面好了。我没吃。\n端到外婆常坐的那张桌子上，放了一双筷子。";

    // ---------------- 时代之声 ----------------

    public const string NightLine =
        "我端着碗走到门口。\n" +
        "巷子里全是人。有小孩在跑，谁家的电视开着，在放晚会。";

    public const string PolicyText = "增进民生福祉，提高人民生活品质。";
    public const string PolicyCite = "—— 党的二十大报告，2022 年 10 月";

    // ---------------- 尾声 ----------------

    public const string Epilogue =
        "那碗面我一直没吃。后来它凉了。\n\n" +
        "第二天早上，我把它热了热，自己吃了。";

    public const string EndTitle = "食光小馆 · 完";
    public const string EndHint = "按 R 重来";

    // ---------------- 结尾演出 ----------------

    /// <summary>结尾自动演出的一拍。style：0 讲述　1 大字　2 口号　3 原文　4 完</summary>
    public class FinaleBeat
    {
        public string text;
        public string cite;
        public float hold;
        public int style;

        public FinaleBeat(string t, string c, float h, int s = 0)
        {
            text = t;
            cite = c;
            hold = h;
            style = s;
        }
    }

    public static readonly FinaleBeat[] Finale =
    {
        new FinaleBeat(AfterBowl, "", 5.5f),
        new FinaleBeat("外婆那碗面，八毛钱。", "—— 外婆账本，1993", 3.8f),
        new FinaleBeat("我这一碗，五块。三十年，涨了几倍。", "", 4.6f),
        new FinaleBeat("可它还是这条巷子里，最便宜的一碗。", "", 4.2f),
        new FinaleBeat(NightLine, "", 5.2f),
        new FinaleBeat(Epilogue, "", 6.8f),

        new FinaleBeat("一碗面", "", 1.8f, 1),
        new FinaleBeat("一条巷子", "", 1.8f, 1),
        new FinaleBeat("一座城", "", 1.8f, 1),
        new FinaleBeat("一个时代", "", 2.2f, 1),

        new FinaleBeat("从前，一碗面是「吃饱」。", "", 3.2f, 2),
        new FinaleBeat("后来，一碗面是「吃好」。", "", 3.2f, 2),
        new FinaleBeat("现在，一碗面是「吃得安心」。", "", 3.6f, 2),
        new FinaleBeat("从一碗面，看见中国式现代化里的民生之「食」。", "", 5.4f, 2),

        new FinaleBeat("中国式现代化，民生为大。", "—— 2024 年 4 月，习近平总书记在重庆考察时指出", 5.5f, 2),
        new FinaleBeat(PolicyText, PolicyCite, 5.8f, 3),
        new FinaleBeat("人民对美好生活的向往，就是我们的奋斗目标。", "—— 2012 年 11 月，十八届中央政治局常委同中外记者见面会", 5.8f, 2),

        new FinaleBeat("一碗面很小。装得下葱、蛋，一勺汤。", "", 4.2f),
        new FinaleBeat("一碗面也很大。装得下一座城市的一日三餐，装得下一个国家对民生的牵挂。", "", 6.4f),
        new FinaleBeat("烟火人间，食光不老。", "", 5.2f, 2),
        new FinaleBeat(EndTitle, EndHint, 999f, 4),
    };

    // ---------------- 标签 ----------------

    public static string TableLabel(int done, int parties)
    {
        int d = done < GoalTables ? done : GoalTables;
        int p = parties < GoalParties ? parties : GoalParties;
        return "已招待 " + d + " / " + GoalTables + "　合桌 " + p + " / " + GoalParties;
    }
}
