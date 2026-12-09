using System.Collections.Generic;

/// <summary>
/// 第二章：装修。
/// 玩法不变，只是多了两个能花钱请的人，和最后一件要花钱办的事。
/// </summary>
public static class Chapter2
{
    public const string Title = "第二章 · 装修";
    public const string Subtitle = "把这家店，重新做一遍";

    /// <summary>这一章存钱罐的目标</summary>
    public const int GoalCoins = 70;

    // ---------------- 请人 ----------------

    public const int WaiterPrice = 25;
    public const int HostessPrice = 20;

    public const string WaiterName = "服务员";
    public const string HostessName = "招待";

    public static readonly Line[] HireWaiter =
    {
        new Line("小满", "请个人帮我端面。"),
        new Line("", "二十五块，一个月。她第二天就来了，围裙是自己带的。"),
        new Line("", "做好放台上，她看见有人点，自己会端走。"),
    };

    public static readonly Line[] HireHostess =
    {
        new Line("小满", "请个人在堂里招呼。"),
        new Line("", "二十块。她会给等急了的客人续杯茶，说两句话。"),
        new Line("", "有人看着，客人就坐得住。"),
    };

    public static readonly Line[] NoCoinToHire =
    {
        new Line("小满", "罐子里的钱还不够。"),
        new Line("小满", "先把面卖出去。"),
    };

    // ---------------- 开场 ----------------

    public static readonly Line[] Intro =
    {
        new Line("", "罐子砸开以后，钱存进了折子。"),
        new Line("小满", "二十四是吧。够进一批料了。"),
        new Line("小满", "可灶老了，火不匀。烧一锅水，半边滚半边温。"),
        new Line("小满", "墙皮也掉。客人坐这儿，抬头看见一片水渍。"),
        new Line("小满", "得攒钱。请个装修队来，把灶和墙一块儿弄。"),
        new Line("小满", "在那之前，先请两个人帮忙——一个端面，一个跑菜。"),
        new Line("", "他们不是白干的。"),
    };

    // ---------------- 装修 ----------------

    public static readonly string[] RenovationCards =
    {
        "装修队来了三个人，带着卷尺和一小桶灰。",
        "拆墙的时候灰呛得人睁不开眼。他们把旧柜台抬出去，露出底下一层更旧的砖。",
        "中午管了他们一顿面。三个人蹲在门口吃，说这汤吊得厚。",
        "工头让我把手续都拿出来——营业执照、租房合同、还有一张早就过期的验收单。",
    };

    public const string TearLine = "一张对折的纸条从纸堆里滑出来，掉在地上。";

    // 外婆自己的备忘，不是写给谁看的
    public const string NoteText =
        "骨头先焯一遍，沫子撇净。\n" +
        "汤要吊到发白，别怕费火。\n" +
        "面下锅点两回凉水，捞出来才筋道。\n" +
        "辣子起锅前撒，早了就苦。";

    public const string NoteCite = "—— 夹在验收单里，铅笔写的，字很小";

    public const string EndText =
        "灶台换了新的，火比原来旺，汤吊得也快。\n" +
        "烟道通了，屋里不再呛眼睛。\n\n" +
        "柜子是浅色的，灯换成了暖的。门口那块牌子没换——外婆写的字，漆掉了一半，还能认出来。\n\n" +
        "下午来了头一个客人，要了碗光面。";

    // ---------------- 时代之声 ----------------

    public const string RadioText =
        "……本市小餐饮「明厨亮灶」改造，今年起全面推开。\n" +
        "后厨装摄像头，洗什么、炒什么，大堂里都看得见……";

    public const string RadioCite = "电视 · 2016";

    public const string PolicyText = "实施食品安全战略，让人民吃得放心。";
    public const string PolicyCite = "—— 党的十九大报告，2017 年 10 月";

    public const string EndTitle = "第二章 · 新灶";
    public const string EndHint = "按 R 重来";

    // ---------------- 提示 ----------------

    public static readonly Line[] WaiterJoined =
    {
        new Line("小满", "她来了。以后面好了，她自己会端。"),
    };

    public static readonly Line[] HostessJoined =
    {
        new Line("小满", "她来了。客人等急了，她上去说两句。"),
    };
}
