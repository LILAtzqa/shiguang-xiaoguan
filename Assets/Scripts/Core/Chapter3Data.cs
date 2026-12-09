using System.Collections.Generic;

/// <summary>
/// 第三章：夏天，外卖。
/// 通关要两条：手机余额够，评分也够。
/// </summary>
public static class Chapter3
{
    public const string Title = "第三章 · 暑";
    public const string Subtitle = "单子多了，人还是那两个人";

    public const int GoalCoins = 120;
    public const float GoalRating = 4.3f;

    public const int ChefPrice = 40;
    public const int PackerPrice = 28;

    // ---------------- 冷盘 ----------------

    public class ColdDef
    {
        public string name;
        public int price;
        public char[] items;
        public float seconds;

        public bool CanMake(List<char> basket, int ice)
        {
            foreach (var need in items)
            {
                if (need == 'i')
                {
                    if (ice < 1) return false;
                    continue;
                }

                bool found = false;
                foreach (var b in basket) if (b == need) { found = true; break; }
                if (!found) return false;
            }
            return true;
        }
    }

    public static readonly ColdDef[] ColdDishes =
    {
        new ColdDef { name = "拍黄瓜",   price = 6, items = new[] { 'u', 'i' },      seconds = 1.5f },
        new ColdDef { name = "辣拍黄瓜", price = 8, items = new[] { 'u', 'c', 'i' },  seconds = 1.8f },
        new ColdDef { name = "西瓜切盘", price = 6, items = new[] { 'x' },            seconds = 1.5f },
        new ColdDef { name = "西瓜冰沙", price = 9, items = new[] { 'x', 'i' },       seconds = 2.2f },
    };

    public static ColdDef FindCold(string name)
    {
        foreach (var d in ColdDishes) if (d.name == name) return d;
        return null;
    }

    // ---------------- 提示 ----------------

    public static readonly Line[] HireChef =
    {
        new Line("小满", "后厨得再站一个人。"),
        new Line("", "五十块。他自己带面，只打你这儿的菜。"),
        new Line("", "做完往外卖台一放，剩下的你自己看着办。"),
    };

    public static readonly Line[] HirePacker =
    {
        new Line("小满", "再请个打包的。"),
        new Line("", "三十五。她手快，三下就扣好一个盖。"),
    };

    public static readonly Line[] NoMoney =
    {
        new Line("小满", "钱不够。"),
    };

    // ---------------- 开场 ----------------

    public static readonly Line[] Intro =
    {
        new Line("", "夏天来得比往年早。"),
        new Line("小满", "灶换了，屋里凉快了。可人坐不住——太热。"),
        new Line("小满", "隔壁巷口有人做外卖。手机上点，半小时送到。"),
        new Line("小满", "平台的人也来找过我两回。"),
        new Line("小满", "……试试吧。"),
        new Line("", "从这天起，后厨多了一台会响的机器。"),
    };

    // ---------------- 平台 ----------------

    public const string OrderArrive = "外卖单来了";

    public static readonly Line[] FirstOrder =
    {
        new Line("", "手机响了一声。单子自己跳出来，上面写着菜名和价钱。"),
    };

    // ---------------- 结尾 ----------------

    public static readonly string[] EndCards =
    {
        "推荐位挂上去了。店名出现在第一屏，往下翻两下就能看见。",
        "单量翻了四倍。后厨的锅从早上六点烧到晚上十点，中间没凉过。",
        "冷盘卖得最好。拍黄瓜一份一份地出，不用开火。",
        "忙起来的时候，人是没有名字的。只有单号。",
    };

    public const string LedgerLine = "找执照的时候翻出来的，是外婆的账本。";

    public const string LedgerNote =
        "一页一页都是价。光面八毛，肉丝面一块二。\n" +
        "最后一页上有一行字，不是价：\n\n" +
        "面二两。少一钱，客就不来了。";

    public const string LedgerCite = "—— 蓝黑墨水，字压着格子写";

    public const string LastLine =
        "打烊前最后一单。骑手站在门口，浑身是汗。\n" +
        "我给他下了一碗面，没收钱。\n\n" +
        "他没说谢谢，蹲在台阶上吃完了。";

    public const string RadioText =
        "……本市推进「一刻钟便民生活圈」建设，\n" +
        "让居民在家门口，吃上一口热饭……";

    public const string RadioCite = "手机 · 2021";

    public const string PolicyText = "打造一刻钟便民生活圈，把公共服务送到居民身边。";
    public const string PolicyCite = "——《关于推进城市一刻钟便民生活圈建设的意见》";

    public const string EndTitle = "第三章 · 暑";
    public const string EndHint = "按 R 重来";

    public const string NextChapterHint = "空格 继续";
}
