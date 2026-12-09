using System;
using UnityEngine;

/// <summary>
/// 全部像素图在运行时用代码画出来，不依赖任何美术资源文件。
/// 16x16，PPU 16，Point 过滤。
/// 风格：粗黑描边 + 高饱和 + 三色明暗（元气骑士那一路）。
/// </summary>
public static class SpriteFactory
{
    public const int PPU = 16;
    public const int S = 16;

    // ---------------- 色板 ----------------
    static readonly Color Clear = new Color(0, 0, 0, 0);

    static readonly Color INK    = Hex("241812");   // 描边
    static readonly Color WOOD_D = Hex("6B4428");
    static readonly Color WOOD   = Hex("8A5A38");
    static readonly Color WOOD_L = Hex("A87448");
    static readonly Color WOOD_HI= Hex("C99A66");

    static readonly Color BRICK  = Hex("55646A");
    static readonly Color BRICK_L= Hex("6E8086");
    static readonly Color MORTAR = Hex("2B3336");

    static readonly Color STONE  = Hex("5C6058");
    static readonly Color STONE_D= Hex("454A44");

    static readonly Color PAPER  = Hex("F2E5C8");
    static readonly Color RED    = Hex("A83226");
    static readonly Color RED_L  = Hex("C4452F");
    static readonly Color GOLD   = Hex("D9A441");
    static readonly Color GREEN  = Hex("5E8B3A");
    static readonly Color GREEN_D= Hex("3F6128");
    static readonly Color CREAM  = Hex("F7EFD8");

    static readonly Color IRON   = Hex("2E2823");
    static readonly Color IRON_L = Hex("4A3F36");
    static readonly Color FIRE   = Hex("E8873A");
    static readonly Color FIRE_D = Hex("B85A22");

    static readonly Color SKIN   = Hex("E8B98A");
    static readonly Color SKIN_D = Hex("C99468");
    static readonly Color HAIR   = Hex("3A2A22");
    static readonly Color CLOTH  = Hex("4A7FA8");
    static readonly Color APRON  = Hex("EDE3D0");
    static readonly Color VEST   = Hex("4F6B4A");
    static readonly Color GREY   = Hex("B9B0A0");

    static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString("#" + h, out var c);
        return c;
    }

    static bool InRect(int x, int y, int x0, int y0, int x1, int y1)
        => x >= x0 && x <= x1 && y >= y0 && y <= y1;

    static bool InEllipse(int x, int y, float cx, float cy, float rx, float ry)
    {
        float dx = (x - cx) / rx;
        float dy = (y - cy) / ry;
        return dx * dx + dy * dy <= 1f;
    }

    // ---------------- 底层 ----------------

    static Sprite Build(Color[] col)
    {
        var px = new Color32[S * S];
        for (int i = 0; i < px.Length; i++) px[i] = col[i];

        var t = new Texture2D(S, S, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            anisoLevel = 0
        };
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), PPU, 0, SpriteMeshType.FullRect);
    }

    static Sprite Make(Func<int, int, Color> f)
    {
        var col = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
                col[y * S + x] = f(x, y);
        return Build(col);
    }

    /// <summary>
    /// 补一圈描边。颜色取相邻实心像素的平均色再压暗，
    /// 这样描边是"物体自己的深色"，不是纯黑——公共素材包基本都是这个画法。
    /// </summary>
    static Sprite Outlined(Func<int, int, Color> f)
    {
        var col = new Color[S * S];
        var solid = new bool[S * S];

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                var c = f(x, y);
                col[y * S + x] = c;
                solid[y * S + x] = c.a > 0.01f;
            }
        }

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                if (solid[y * S + x]) continue;

                Color sum = Color.clear;
                int n = 0;

                if (x > 0 && solid[y * S + x - 1]) { sum += col[y * S + x - 1]; n++; }
                if (x < S - 1 && solid[y * S + x + 1]) { sum += col[y * S + x + 1]; n++; }
                if (y > 0 && solid[(y - 1) * S + x]) { sum += col[(y - 1) * S + x]; n++; }
                if (y < S - 1 && solid[(y + 1) * S + x]) { sum += col[(y + 1) * S + x]; n++; }

                if (n == 0) continue;

                var avg = sum / n;
                col[y * S + x] = new Color(avg.r * 0.42f, avg.g * 0.42f, avg.b * 0.42f, 1f);
            }
        }

        return Build(col);
    }

    static Sprite FromRows(string[] rows, System.Collections.Generic.Dictionary<char, Color> pal, bool outline)
    {
        Func<int, int, Color> f = (x, y) =>
        {
            int row = S - 1 - y;
            if (row < 0 || row >= rows.Length) return Clear;
            string line = rows[row];
            if (x >= line.Length) return Clear;
            return pal.TryGetValue(line[x], out var c) ? c : Clear;
        };

        return outline ? Outlined(f) : Make(f);
    }

    // =====================================================================
    //  地面 / 墙
    // =====================================================================

    public static Sprite WoodFloor() => Make((x, y) =>
    {
        int row = y / 8;                                             // 两排宽板
        Color baseC = (row % 2 == 0) ? WOOD : WOOD_D;

        if (y % 8 == 0) return Hex("5E3C24");                        // 板缝（软一点）
        if (y % 8 == 7) return Hex("96613B");                        // 上沿
        if ((x * 5 + y * 3) % 31 == 0) return Hex("7A4C2E");         // 木纹
        if ((x * 7 + y * 11) % 53 == 0) return Hex("6E4429");        // 结子
        return baseC;
    });

    public static Sprite StoneFloor() => Make((x, y) =>
    {
        if (x % 8 == 0 || y % 8 == 0) return MORTAR;
        bool alt = ((x / 8) + (y / 8)) % 2 == 0;
        Color c = alt ? STONE : STONE_D;
        if ((x * 5 + y * 11) % 23 == 0) return MORTAR;
        return c;
    });

    public static Sprite Brick() => Make((x, y) =>
    {
        int row = y / 4;
        int off = (row % 2) * 4;

        if (y % 4 == 0) return MORTAR;
        if ((x + off) % 8 == 0) return MORTAR;
        if (y % 4 == 3) return BRICK_L;                              // 砖面高光
        return BRICK;
    });

    // =====================================================================
    //  家具
    // =====================================================================

    public static Sprite Stove() => Outlined((x, y) =>
    {
        if (x < 1 || x > 14 || y < 1 || y > 14) return Clear;

        if (y >= 13) return IRON_L;                                  // 灶沿
        if (y >= 10 && x >= 4 && x <= 11) return IRON_L;             // 锅沿

        if (y <= 7 && x >= 4 && x <= 11)                             // 灶口
        {
            if (y <= 2) return FIRE;
            if (y <= 4) return FIRE_D;
            return INK;
        }

        return IRON;
    });

    public static Sprite Table() => Make((x, y) =>
    {
        if (y >= 15) return Hex("D9A16B");                           // 台面高光
        if (y == 14) return Hex("B87A48");
        if (y <= 1) return Hex("3A2418");                            // 下沿
        if (y <= 3) return Hex("5E3322");
        if ((x * 7 + y * 5) % 23 == 0) return Hex("7A3A28");         // 漆面纹理
        return Hex("94452F");                                        // 暗红漆木
    });

    public static Sprite Chair() => Outlined((x, y) =>
    {
        // 靠背
        if (InRect(x, y, 3, 11, 12, 15))
        {
            if (y >= 14) return Hex("E0AB72");
            if (y >= 12) return Hex("C08850");
            return Hex("9A6038");
        }

        // 坐面
        if (InRect(x, y, 3, 5, 12, 10))
        {
            if (y >= 9) return Hex("E0AB72");
            if (y >= 7) return Hex("B87A48");
            return Hex("8A4A32");
        }

        // 腿
        if (y <= 4 && (InRect(x, y, 4, 1, 5, 4) || InRect(x, y, 10, 1, 11, 4)))
            return Hex("6B3A26");

        return Clear;
    });

    /// <summary>墙上挂的日历</summary>
    public static Sprite Calendar() => Outlined((x, y) =>
    {
        if (x < 3 || x > 12 || y < 2 || y > 14) return Clear;

        if (y >= 12) return RED;                                     // 红头
        if (y <= 3) return Hex("E2D8C0");                            // 下沿
        if (y % 3 == 0) return Hex("C9BFA6");                        // 格子线
        return PAPER;
    });

    /// <summary>竖着的对联</summary>
    public static Sprite Couplet() => Outlined((x, y) =>
    {
        if (x < 5 || x > 10 || y < 0 || y > 15) return Clear;

        if (x == 5 || x == 10) return Hex("7A1F16");                 // 边
        if (y % 3 == 1) return GOLD;                                 // 字
        return RED;
    });

    /// <summary>地上一小摊水</summary>
    public static Sprite Puddle() => MakeN(16, (x, y) =>
    {
        float dx = (x - 7.5f) / 6.8f;
        float dy = (y - 8f) / 3.4f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        if (d > 1f) return new Color(0, 0, 0, 0);

        float hx = (x - 6.2f) / 2.6f;
        float hy = (y - 8.6f) / 1.1f;
        if (hx * hx + hy * hy < 1f) return new Color(0.82f, 0.90f, 1f, 0.22f);

        return new Color(0.14f, 0.17f, 0.24f, 0.30f * (1f - d));
    }, 16f);

    public static Sprite Counter() => Outlined((x, y) =>
    {
        if (y < 1 || y > 14) return Clear;

        if (y >= 13) return WOOD_HI;
        if (y >= 10) return WOOD_L;

        // 柜门
        if (y >= 3)
        {
            if (x == 1 || x == 14) return WOOD_D;
            if (x == 7 || x == 8) return WOOD_D;
            return WOOD;
        }

        return Clear;
    });

    /// <summary>食材柜：上层放面袋和坛子，下层放菜筐</summary>
    public static Sprite PantryShelf() => Outlined((x, y) =>
    {
        if (x < 1 || x > 14 || y < 1 || y > 14) return Clear;

        // 外框、中间隔板
        if (x <= 2 || x >= 13 || y <= 2 || y >= 13) return WOOD_D;
        if (y == 8) return WOOD_D;

        // 上半格：面袋 + 坛子
        if (y > 8)
        {
            if (x >= 4 && x <= 6 && y >= 9 && y <= 12) return CREAM;
            if (x >= 8 && x <= 11 && y >= 9 && y <= 12) return Hex("8A5A38");
            if (x >= 8 && x <= 11 && y == 12) return Hex("6B4428");
            return Hex("5E3C24");
        }

        // 下半格：菜筐
        if (x >= 4 && x <= 11 && y >= 3 && y <= 7)
        {
            if (y >= 6) return Hex("A87448");
            if ((x + y) % 3 == 0) return GREEN;
            return Hex("C9711F");
        }

        return Hex("5E3C24");
    });

    public static Sprite Door() => Make((x, y) =>
    {
        if (x < 3 || x > 12 || y < 0 || y > 14) return Clear;

        bool frame = x <= 4 || x >= 11 || y >= 12;
        if (frame) return WOOD_D;

        if (x == 7 || x == 8 || y == 6 || y == 2) return WOOD_D;     // 窗棂
        return PAPER;
    });

    /// <summary>墙上的菜单板</summary>
    public static Sprite Board() => Outlined((x, y) =>
    {
        if (x < 1 || x > 14 || y < 1 || y > 14) return Clear;

        if (x <= 2 || x >= 13 || y <= 2 || y >= 13) return WOOD_D;   // 框
        if (y >= 10) return PAPER;                                    // 纸
        if (y >= 3) return (y % 2 == 0) ? WOOD_L : Clear;             // 字迹
        return PAPER;
    });

    // =====================================================================
    //  中式装饰
    // =====================================================================

    /// <summary>红灯笼（挂在墙上，占一格）</summary>
    public static Sprite Lantern() => Outlined((x, y) =>
    {
        if (y >= 15) return INK;                                      // 吊绳
        if (y >= 12) return GOLD;                                     // 顶盖

        if (InEllipse(x, y, 7.5f, 7.5f, 5.2f, 4.6f))
        {
            if (x <= 3 || x >= 12) return RED;
            if (y >= 10) return RED_L;
            return RED;
        }

        if (y <= 3 && (x == 7 || x == 8)) return GOLD;                // 流苏
        return Clear;
    });

    /// <summary>墙上贴的一轮满月，中秋那天</summary>
    public static Sprite MoonPaper() => Outlined((x, y) =>
    {
        if (!InEllipse(x, y, 7.5f, 7.5f, 6.3f, 6.3f)) return Clear;

        // 月亮上的两个浅坑
        if (InEllipse(x, y, 5.3f, 9.4f, 1.3f, 1.0f)) return Hex("E7D3A0");
        if (InEllipse(x, y, 9.9f, 6.1f, 1.0f, 0.8f)) return Hex("E7D3A0");

        return Hex("F3DA8E");
    });

    /// <summary>一碟月饼</summary>
    public static Sprite MooncakePlate() => Outlined((x, y) =>
    {
        // 盘子
        if (InEllipse(x, y, 7.5f, 3.6f, 6.2f, 2.4f))
            return InEllipse(x, y, 7.5f, 3.6f, 5.3f, 1.8f) ? Hex("EFE7D2") : Hex("B5AA92");

        // 三块月饼
        float d1 = Dist(x, y, 4.4f, 7.6f, 2.3f, 2.3f);
        float d2 = Dist(x, y, 11.4f, 7.6f, 2.3f, 2.3f);
        float d3 = Dist(x, y, 7.8f, 11.0f, 2.1f, 2.1f);
        float d = Mathf.Min(d1, Mathf.Min(d2, d3));
        if (d > 1f) return Clear;

        if (d > 0.84f) return Hex("8A5520");                          // 一圈深边
        if (d < 0.18f) return Hex("8E5A22");                          // 中间的花印

        if (d3 <= 1f && InEllipse(x, y, 7.8f, 11.0f, 0.6f, 0.55f)) return RED;
        if (d < 0.45f) return GOLD;
        return Hex("C98937");
    });

    /// <summary>月饼礼盒</summary>
    public static Sprite MooncakeBox() => Outlined((x, y) =>
    {
        if (x < 2 || x > 13 || y < 2 || y > 13) return Clear;

        if (y >= 12) return GOLD;                                     // 盖
        if (y == 11) return Hex("8E2A1E");                            // 盖沿的暗红

        if (InEllipse(x, y, 7.5f, 8.4f, 2.4f, 2.0f)) return GOLD;     // 盒面上的月饼印
        if (x == 7 || x == 8) return Hex("8E2A1E");                   // 提绳

        return RED;
    });

    /// <summary>格子窗</summary>
    public static Sprite Window() => Outlined((x, y) =>
    {
        if (x < 1 || x > 14 || y < 1 || y > 14) return Clear;

        if (x <= 2 || x >= 13 || y <= 2 || y >= 13) return WOOD_D;   // 框
        if (x == 5 || x == 10 || y == 5 || y == 10) return WOOD_D;   // 棂
        return PAPER;
    });

    /// <summary>能看见窗外的窗：天、远树、草</summary>
    public static Sprite WindowView() => Outlined((x, y) =>
    {
        if (x < 1 || x > 14 || y < 1 || y > 14) return Clear;

        if (x <= 2 || x >= 13 || y <= 2 || y >= 13) return WOOD_D;   // 框
        if (x == 7 || x == 8) return WOOD_D;                          // 中棂

        if (y >= 12) return Hex("A9D2E8");                            // 天
        if (y >= 10) return Hex("C9E2EF");
        if (y >= 8) return Hex("7FA85A");                             // 远处的树
        if (y >= 5) return Hex("8FBF63");                             // 草地
        return Hex("7CAB55");
    });

    /// <summary>秋天的窗：傍晚的天，远处的树黄了，月亮刚上来</summary>
    public static Sprite WindowAutumn() => Outlined((x, y) =>
    {
        if (x < 1 || x > 14 || y < 1 || y > 14) return Clear;

        if (x <= 2 || x >= 13 || y <= 2 || y >= 13) return WOOD_D;   // 框
        if (x == 7 || x == 8) return WOOD_D;                          // 中棂

        if (y >= 13) return Hex("F3C68B");                            // 天
        if (y >= 12) return Hex("EFB074");
        if (y >= 11) return Hex("DF9560");

        // 月亮
        if (InEllipse(x, y, 5.2f, 9.4f, 1.7f, 1.6f)) return Hex("F6E6B4");

        // 远处的树，一半黄一半红
        if (y >= 5 && y <= 9 && x >= 9 && x <= 12) return (x + y) % 3 == 0 ? Hex("E8B24A") : Hex("C97A33");
        if (y >= 5 && y <= 8 && x >= 3 && x <= 5) return Hex("B96A26");

        if (y >= 3) return Hex("9A7B4A");                             // 收割完的地
        return Hex("A87448");
    });

    /// <summary>树</summary>
    public static Sprite Tree() => Outlined((x, y) =>
    {
        if (x >= 7 && x <= 8 && y >= 1 && y <= 6) return Hex("6B4A30");   // 树干

        float dx = (x - 7.5f) / 5.6f;
        float dy = (y - 10f) / 4.6f;
        if (dx * dx + dy * dy > 1f) return Clear;

        if (dy > 0.35f) return Hex("74AE4C");
        if (dy > -0.2f) return Hex("5E8B3A");
        return Hex("476B2C");
    });

    /// <summary>矮树丛</summary>
    public static Sprite Bush() => Outlined((x, y) =>
    {
        if (y < 1 || y > 9) return Clear;

        float dx = (x - 7.5f) / 5.2f;
        float dy = (y - 5f) / 3.6f;
        if (dx * dx + dy * dy > 1f) return Clear;

        if ((x + y) % 5 == 0) return Hex("476B2C");
        return (y > 5) ? Hex("74AE4C") : Hex("5E8B3A");
    });

    /// <summary>花盆</summary>
    public static Sprite FlowerPot() => Outlined((x, y) =>
    {
        // 花
        if (y >= 10 && y <= 13 && ((x >= 4 && x <= 6) || (x >= 9 && x <= 11))) return Hex("E8845F");
        if (y == 13 && x >= 6 && x <= 9) return Hex("F2A0B4");

        // 茎
        if (y >= 7 && y <= 10 && (x == 5 || x == 7 || x == 10)) return GREEN;

        // 盆
        if (y >= 2 && y <= 7 && x >= 3 && x <= 12)
        {
            if (y >= 6) return Hex("B0553A");                       // 盆沿
            return Hex("8E4030");
        }
        return Clear;
    });

    /// <summary>飘落的花瓣</summary>
    public static Sprite Petal() => Make((x, y) =>
    {
        if (Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 7.5f) > 2.6f) return new Color(0, 0, 0, 0);
        return new Color(0.98f, 0.62f, 0.72f, 0.95f);
    });

    /// <summary>飘下来的一片叶子（颜色由调用方上，所以自己画成浅色）</summary>
    public static Sprite FallingLeaf() => Make((x, y) =>
    {
        float fx = x - 7.5f;
        float fy = y - 7.5f;
        float u = fx * 0.72f + fy * 0.72f;
        float v = -fx * 0.72f + fy * 0.72f;

        if ((u * u) / 10.5f + (v * v) / 2.4f > 1f) return Clear;
        if (Mathf.Abs(v) < 0.55f && u > -1.2f) return new Color(0.62f, 0.40f, 0.18f, 0.95f);   // 叶脉
        return new Color(0.99f, 0.95f, 0.86f, 0.96f);
    });

    /// <summary>秋天的墙：砖缝里爬着枯藤</summary>
    public static Sprite BrickAutumn() => Make((x, y) =>
    {
        int row = y / 5;
        int off = (row % 2 == 0) ? 0 : 4;
        bool mortar = (y % 5 == 0) || ((x + off) % 8 == 0);

        if (mortar) return Hex("463A30");

        int h = (x * 5 + y * 7) % 19;
        if (h == 0) return Hex("7A5A32");                 // 枯藤
        if (h == 3) return Hex("96703C");
        if (h == 7) return Hex("8A5A38");

        return Hex("7C6450");                             // 晒了一夏的暖砖
    });

    /// <summary>巷子春天的墙：砖里长出青苔</summary>
    public static Sprite BrickSpring() => Make((x, y) =>
    {
        int row = y / 5;
        int off = (row % 2 == 0) ? 0 : 4;
        bool mortar = (y % 5 == 0) || ((x + off) % 8 == 0);

        if (mortar) return Hex("4A5548");

        int h = (x * 5 + y * 7) % 19;
        if (h == 0) return Hex("5E7A46");                 // 青苔
        if (h == 3) return Hex("6B7A50");

        return Hex("6E6455");                             // 暖砖
    });

    /// <summary>老式收音机</summary>
    public static Sprite Radio() => Outlined((x, y) =>
    {
        if (y < 2 || y > 12 || x < 2 || x > 13) return Clear;

        if (y >= 11) return Hex("6B4A30");                            // 顶
        if (x <= 3) return Hex("5A3D28");                             // 边
        if (y <= 4) return Hex("3A2A1E");                             // 底

        // 喇叭网
        if (x >= 4 && x <= 8 && y >= 5 && y <= 10 && (x + y) % 2 == 0) return Hex("8A6A4A");

        // 旋钮和刻度
        if (x >= 10 && x <= 12 && y >= 9 && y <= 10) return GOLD;
        if (x >= 10 && x <= 12 && y >= 5 && y <= 7) return Hex("C9B89A");

        return Hex("A87A4A");
    });

    /// <summary>老式电视机</summary>
    public static Sprite OldTV() => Outlined((x, y) =>
    {
        if (y < 1 || y > 13 || x < 1 || x > 14) return Clear;

        if (y >= 12) return Hex("4A4440");                            // 顶
        if (y <= 2) return Hex("2A2622");                             // 底

        // 屏幕
        if (x >= 3 && x <= 10 && y >= 4 && y <= 11)
        {
            if ((x + y) % 5 == 0) return Hex("9FB8B0");               // 雪花点
            return Hex("7E958E");
        }

        // 侧边旋钮
        if (x >= 12 && x <= 13 && (y == 6 || y == 9)) return GOLD;

        return Hex("6E645C");
    });

    /// <summary>打包好的外卖袋</summary>
    public static Sprite Bag() => Outlined((x, y) =>
    {
        if (x < 3 || x > 12 || y < 2 || y > 13) return Clear;

        if (y >= 12) return Hex("8A6A4A");                 // 提手
        if (y >= 10) return Hex("C9A06A");
        return Hex("E4D8BE");                              // 纸袋
    });

    // =====================================================================
    //  第三章：装修后的现代风
    // =====================================================================

    /// <summary>水磨石地面</summary>
    public static Sprite TileModern() => Make((x, y) =>
    {
        if (x % 16 == 0 || y % 16 == 0) return Hex("C6BFB2");
        int h = (x * 7 + y * 11) % 37;
        if (h == 0) return Hex("BFB9AD");
        if (h == 5) return Hex("E6E0D4");
        return Hex("D9D3C7");
    });

    /// <summary>水泥白墙</summary>
    public static Sprite WallPlaster() => Make((x, y) =>
    {
        if (y <= 2) return Hex("4A4A48");                 // 踢脚线
        if ((x * 3 + y * 5) % 43 == 0) return Hex("E7E1D5");
        return Hex("F0EBE1");
    });

    /// <summary>厨房白瓷砖墙</summary>
    public static Sprite WallTile() => Make((x, y) =>
    {
        if (x % 8 == 0 || y % 8 == 0) return Hex("C3C9C6");
        return Hex("EDEFEC");
    });

    /// <summary>现代餐桌：浅木台面 + 黑铁边</summary>
    public static Sprite TableModern() => Outlined((x, y) =>
    {
        if (y >= 13) return Hex("EFD9B4");
        if (y >= 3)
        {
            if ((x * 5 + y * 3) % 31 == 0) return Hex("DFC69B");
            return Hex("E8CDA3");
        }
        if (y >= 1) return Hex("9C7B52");
        return Clear;
    });

    /// <summary>现代椅子：浅木坐面 + 黑铁架</summary>
    public static Sprite ChairModern() => Outlined((x, y) =>
    {
        if (y >= 12 && y <= 14 && x >= 3 && x <= 12) return Hex("3A3A38");   // 靠背横杆
        if (y >= 7 && y <= 11 && x >= 3 && x <= 12)
        {
            if (y >= 10) return Hex("EFD9B4");
            return Hex("E0C296");
        }
        if (y <= 6 && (InRect(x, y, 4, 1, 5, 6) || InRect(x, y, 10, 1, 11, 6)))
            return Hex("3A3A38");
        return Clear;
    });

    /// <summary>现代柜台：浅色柜体 + 深色台面</summary>
    public static Sprite CounterModern() => Make((x, y) =>
    {
        if (y >= 13) return Hex("383836");
        if (y >= 11) return Hex("2E2E2C");
        if (y >= 4)
        {
            if (x % 8 == 0) return Hex("DCD6C8");
            return Hex("EAE5DA");
        }
        return Hex("C9C3B6");
    });

    /// <summary>玻璃门</summary>
    public static Sprite DoorGlass() => Outlined((x, y) =>
    {
        if (x < 1 || x > 14 || y < 0 || y > 15) return Clear;

        if (x <= 2 || x >= 13 || y == 15 || y <= 1) return Hex("2E2E2C");
        if (x == 7 || x == 8) return Hex("2E2E2C");

        return Hex("B9D7C9");                              // 玻璃
    });

    /// <summary>吊灯</summary>
    public static Sprite PendantLamp() => Outlined((x, y) =>
    {
        if (y >= 14 && x >= 7 && x <= 8) return Hex("2E2E2C");        // 吊线
        if (y >= 9 && y <= 13)
        {
            int w = (14 - y);
            if (Mathf.Abs(x - 7.5f) <= w * 0.34f) return Hex("3A3A38");
        }
        if (y >= 6 && y <= 8 && x >= 6 && x <= 9) return Hex("F7CD76");   // 灯泡
        return Clear;
    });

    /// <summary>门口那块老木牌（第三章留着没换）</summary>
    public static Sprite WoodSign() => Outlined((x, y) =>
    {
        if (x < 1 || x > 14 || y < 4 || y > 13) return Clear;
        if (x <= 2 || x >= 13) return Hex("6B4A30");
        if (y >= 12 || y <= 5) return Hex("7A5636");
        if (y == 9) return GOLD;                                       // 掉漆的字
        return Hex("8A6440");
    });

    /// <summary>排烟罩（厨房）</summary>
    public static Sprite RangeHood() => Outlined((x, y) =>
    {
        if (y < 6 || y > 14) return Clear;
        if (y >= 12) return Hex("9AA0A6");
        if (y >= 7) return Hex("B6BCC2");
        return Hex("8A9096");
    });

    /// <summary>摊位遮阳篷</summary>
    public static Sprite Awning() => Outlined((x, y) =>
    {
        if (y < 6 || y > 14 || x < 0 || x > 15) return Clear;

        if (y >= 13) return Hex("7A1F16");                 // 篷顶边
        if ((x / 4) % 2 == 0) return Hex("D9503F");       // 红白条
        return Hex("F2E5C8");
    });

    /// <summary>骑手帽子</summary>
    public static Sprite Cap() => Make((x, y) =>
    {
        if (y < 5 || y > 12) return new Color(0, 0, 0, 0);
        if (x < 3 || x > 12) return new Color(0, 0, 0, 0);
        if (y <= 6) return new Color(0.86f, 0.86f, 0.86f, 1f);
        return Color.white;
    });

    /// <summary>黄瓜</summary>
    public static Sprite Cucumber() => Outlined((x, y) =>
    {
        if (x < 5 || x > 10 || y < 2 || y > 13) return Clear;
        if (x == 5 || x == 10) return Hex("3F6128");
        if (y % 3 == 0) return Hex("6FA84A");
        return Hex("8CC161");
    });

    /// <summary>西瓜</summary>
    public static Sprite Watermelon() => Outlined((x, y) =>
    {
        float dx = (x - 7.5f) / 6.4f;
        float dy = (y - 4f) / 5.6f;
        if (dx * dx + dy * dy > 1f || y > 9) return Clear;

        if (y <= 5) return Hex("4E7A34");                 // 皮
        if (y <= 6) return Hex("D8E6C0");                 // 白瓤
        if ((x + y) % 5 == 0) return Hex("3A2A1E");       // 籽
        return Hex("E2595A");                             // 红瓤
    });

    /// <summary>冰块</summary>
    public static Sprite IceCube() => Outlined((x, y) =>
    {
        if (x < 4 || x > 11 || y < 4 || y > 11) return Clear;
        if (y >= 9 || x <= 6) return Hex("DCEFF7");
        return Hex("9CC7E0");
    });

    /// <summary>冰箱</summary>
    public static Sprite IceBox() => Outlined((x, y) =>
    {
        if (x < 2 || x > 13 || y < 1 || y > 14) return Clear;
        if (x <= 3 || x >= 12) return Hex("C9C4BC");       // 边
        if (y == 9) return Hex("6E645C");                  // 门缝
        if (y >= 10 && x >= 10 && x <= 11) return Hex("8A8378");   // 上把手
        if (y >= 6 && y <= 7 && x >= 10 && x <= 11) return Hex("8A8378");
        return Hex("EDE8E0");
    });

    /// <summary>冷盘台：案板 + 刀</summary>
    public static Sprite ColdBench() => Outlined((x, y) =>
    {
        if (y >= 3 && y <= 12 && x >= 1 && x <= 14)        // 台面
        {
            if (y >= 11) return WOOD_HI;
            if (y >= 8) return WOOD_L;
            return WOOD;
        }

        // 台面上的案板和刀
        if (y >= 13 && y <= 15)
        {
            if (x >= 3 && x <= 8) return Hex("C9A06A");    // 案板
            if (x == 10) return Hex("9AA0A6");             // 刀刃
            if (x == 11) return Hex("5A3D28");             // 刀柄
        }

        return Clear;
    });

    /// <summary>落地风扇的底座和杆</summary>
    public static Sprite StandingFanBase() => Outlined((x, y) =>
    {
        // 底座
        if (InEllipse(x, y, 7.5f, 2.4f, 5.6f, 2.2f))
            return y >= 3 ? Hex("8A8580") : Hex("5E5A55");

        // 杆
        if (x >= 7 && x <= 8 && y >= 3 && y <= 11) return Hex("B8B3AA");
        if (x == 7 && y >= 3 && y <= 11) return Hex("D6D1C7");

        // 杆上的小开关
        if (y >= 5 && y <= 6 && x >= 9 && x <= 10) return Hex("4A4642");

        return Clear;
    });

    /// <summary>落地风扇的头：三片叶 + 圆护网，整张图会转</summary>
    public static Sprite StandingFanHead() => MakeN(16, (x, y) =>
    {
        float dx = x - 7.5f;
        float dy = y - 7.5f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        if (d > 7.7f) return Clear;

        var cage = new Color(0.78f, 0.76f, 0.70f, 0.96f);
        var blade = new Color(0.60f, 0.70f, 0.70f, 0.96f);
        var hub = new Color(0.32f, 0.32f, 0.30f, 1f);

        if (d < 1.35f) return hub;

        // 外圈和两圈细护栏
        if (d > 7.0f) return cage;
        if (Mathf.Abs(d - 5.9f) < 0.42f) return cage;
        if (Mathf.Abs(d - 3.2f) < 0.36f) return cage;

        // 三片扇叶
        float ang = Mathf.Atan2(dy, dx);
        if (Mathf.Cos(ang * 3f + 0.6f) > 0.20f && d > 1.4f && d < 6.9f) return blade;

        // 辐射状护栏
        if (Mathf.Cos(ang * 8f) > 0.82f && d > 1.4f) return cage;

        return Clear;
    }, 16f);

    /// <summary>竹帘</summary>
    public static Sprite BambooCurtain() => Outlined((x, y) =>
    {
        if (y < 5) return Clear;
        if (y == 15) return Hex("5A3D28");
        if (x <= 1 || x >= 14) return Hex("6B4A30");
        if (x % 2 == 0) return Hex("B8A06A");
        return Hex("CDB87E");
    });

    /// <summary>门口的红色地垫</summary>
    public static Sprite Doormat() => Make((x, y) =>
    {
        if (x < 1 || x > 14 || y < 3 || y > 11) return new Color(0, 0, 0, 0);

        bool edge = x <= 2 || x >= 13 || y <= 4 || y >= 10;
        if (edge) return Hex("7A1F16");
        if (y == 7) return GOLD;                                      // 中间一道金线
        return RED;
    });

    /// <summary>雪花</summary>
    public static Sprite Snow() => MakeN(8, (x, y) =>
    {
        float dx = (x - 3.5f) / 3.2f;
        float dy = (y - 3.5f) / 3.2f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        if (d > 1f) return new Color(0, 0, 0, 0);
        return new Color(1f, 1f, 1f, 0.85f * (1f - d * 0.5f));
    }, 16f);

    /// <summary>冬天的树：只剩枝</summary>
    public static Sprite BareTree() => Outlined((x, y) =>
    {
        if (x >= 7 && x <= 8 && y >= 1 && y <= 9) return Hex("5A4030");

        // 分叉
        if ((y == 8 || y == 9) && (x == 6 || x == 9)) return Hex("5A4030");
        if ((y == 10 || y == 11) && (x == 5 || x == 6 || x == 9 || x == 10)) return Hex("5A4030");
        if (y >= 12 && (x == 4 || x == 5 || x == 10 || x == 11)) return Hex("4A3426");

        return Clear;
    });

    /// <summary>雪堆</summary>
    public static Sprite SnowPile() => MakeN(16, (x, y) =>
    {
        float dx = (x - 7.5f) / 6.4f;
        float dy = (y - 3.2f) / 3.6f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        if (d > 1f) return new Color(0, 0, 0, 0);
        return Color.Lerp(new Color(0.93f, 0.96f, 1f, 0.95f), new Color(0.78f, 0.85f, 0.95f, 0.85f), d * 0.6f);
    }, 16f);

    /// <summary>落叶堆：一堆黄红褐的叶子，扫到墙角</summary>
    public static Sprite LeafPile() => MakeN(16, (x, y) =>
    {
        float dx = (x - 7.5f) / 7.2f;
        float dy = (y - 3.0f) / 3.5f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);

        if (d <= 1f)
        {
            int h = (x * 5 + y * 3) % 9;
            if (h < 2) return Hex("C9711F");
            if (h < 4) return Hex("A8551B");
            if (h < 6) return Hex("D98E33");
            if (h < 7) return Hex("8A3F16");
            return Hex("B96A26");
        }

        // 散在堆外的几片
        if ((x == 1 && y == 2) || (x == 3 && y == 5) || (x == 12 && y == 5) ||
            (x == 14 && y == 2) || (x == 10 && y == 6) || (x == 5 && y == 6))
            return Hex("D98E33");

        return Clear;
    }, 16f);

    /// <summary>结了霜的窗</summary>
    public static Sprite WindowFrost() => Outlined((x, y) =>
    {
        if (x < 1 || x > 14 || y < 1 || y > 14) return Clear;

        if (x <= 2 || x >= 13 || y <= 2 || y >= 13) return WOOD_D;   // 框
        if (x == 7 || x == 8) return WOOD_D;                          // 中棂

        // 玻璃上结了霜
        if ((x + y) % 6 == 0) return Hex("DCE8F2");
        if (y >= 11) return Hex("EAF2FA");
        return Hex("C6D6E6");
    });

    /// <summary>炭盆（冬天的餐厅）</summary>
    public static Sprite Brazier() => Outlined((x, y) =>
    {
        if (y >= 3 && y <= 8 && x >= 3 && x <= 12)                    // 盆
        {
            if (y >= 7) return IRON_L;
            return IRON;
        }
        if (y >= 9 && y <= 11 && x >= 5 && x <= 10) return FIRE;       // 火
        if (y >= 12 && x >= 6 && x <= 9) return FIRE_D;
        return Clear;
    });

    /// <summary>倒贴的福字</summary>
    public static Sprite FuSign() => Outlined((x, y) =>
    {
        // 菱形红纸
        if (Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 7.5f) > 6.2f) return Clear;
        if (Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 7.5f) < 3.4f) return GOLD;
        return RED;
    });

    /// <summary>蒸笼</summary>
    public static Sprite Steamer() => Outlined((x, y) =>
    {
        if (x < 2 || x > 13) return Clear;
        if (y < 1 || y > 11) return Clear;

        if (y >= 9) return WOOD_HI;                                  // 盖
        if (y % 3 == 0) return WOOD_D;                               // 竹条
        return WOOD_L;
    });

    /// <summary>桌上的一碗一筷</summary>
    public static Sprite TableSet() => Outlined((x, y) =>
    {
        // 筷子
        if (y >= 3 && y <= 11 && (x == 12 || x == 14)) return Hex("8A5A38");

        // 碗
        if (!InEllipse(x, y, 6.2f, 7.5f, 4.4f, 3.6f)) return Clear;
        if (y >= 10) return CREAM;                                   // 碗口
        if (y >= 7) return Hex("E8C36A");                            // 面
        return CREAM;
    });

    /// <summary>门帘（只垂下上半截）</summary>
    public static Sprite DoorCurtain() => Outlined((x, y) =>
    {
        if (y < 6) return Clear;
        if (y == 15) return Hex("5A3D28");                           // 帘杆
        if (x <= 1 || x >= 14) return RED;                           // 红边
        if (x % 4 == 0) return Hex("D8CDB4");                        // 褶
        return CREAM;
    });

    /// <summary>墙上的老照片</summary>
    public static Sprite OldPhoto() => Outlined((x, y) =>
    {
        if (x < 2 || x > 13 || y < 2 || y > 13) return Clear;

        if (x <= 3 || x >= 12 || y <= 3 || y >= 12) return Hex("4A3324");   // 框
        if (x >= 6 && x <= 9 && y >= 6 && y <= 10) return Hex("B9A582");    // 人影
        return Hex("E0D2B0");                                              // 泛黄的相纸
    });

    /// <summary>灶边的柴火堆</summary>
    public static Sprite Firewood() => Outlined((x, y) =>
    {
        for (int i = 0; i < 3; i++)
        {
            int y0 = 1 + i * 4;
            int x0 = 1 + (i % 2);
            int x1 = 14 - (i % 2);

            if (y >= y0 && y <= y0 + 3 && x >= x0 && x <= x1)
            {
                if (x <= x0 + 1) return Hex("C9A06A");               // 截面
                return (i % 2 == 0) ? Hex("8A5A38") : Hex("7A4C2E");
            }
        }
        return Clear;
    });

    /// <summary>木货箱</summary>
    public static Sprite Crate() => Outlined((x, y) =>
    {
        if (x < 1 || x > 14 || y < 1 || y > 13) return Clear;

        if (x <= 2 || x >= 13 || y <= 2 || y >= 12) return Hex("6B4A30");   // 框
        if (y == 7 || y == 8) return Hex("8A5A38");                        // 横条
        return Hex("A87448");
    });

    // =====================================================================
    //  食材
    // =====================================================================

    public static Sprite Veggie() => Outlined((x, y) =>
    {
        if (y < 3) return Clear;
        if (!InEllipse(x, y, 7.5f, 7.5f, 5.6f, 4.8f)) return Clear;
        if (y <= 5) return GREEN_D;
        if (x % 3 == 0) return GREEN_D;                              // 叶脉
        return GREEN;
    });

    public static Sprite Noodle() => Outlined((x, y) =>
    {
        if (x < 3 || x > 12 || y < 3 || y > 12) return Clear;
        if (y % 3 == 0) return Hex("E0D0A8");
        return CREAM;
    });

    public static Sprite Onion() => Outlined((x, y) =>
    {
        if (x < 5 || x > 10 || y < 2 || y > 13) return Clear;
        if (y > 9) return GREEN_D;
        if (x % 2 == 0) return GREEN_D;
        return GREEN;
    });

    public static Sprite Egg() => Outlined((x, y) =>
    {
        if (!InEllipse(x, y, 7.5f, 7.5f, 4.4f, 5.4f)) return Clear;
        if (y >= 8 && y <= 10 && x >= 6 && x <= 9) return GOLD;
        return CREAM;
    });

    public static Sprite Meat() => Outlined((x, y) =>
    {
        if (x < 3 || x > 12 || y < 3 || y > 12) return Clear;
        if (y >= 10) return RED_L;
        if ((x + y) % 5 == 0) return CREAM;
        return RED;
    });

    /// <summary>豆芽：一撮细白杆、顶两颗小豆瓣</summary>
    public static Sprite Sprout() => Outlined((x, y) =>
    {
        if (y < 2 || y > 13) return Clear;

        // 豆瓣
        if (y >= 11 && ((x >= 4 && x <= 6) || (x >= 9 && x <= 11))) return GREEN;

        // 杆
        if (y < 11)
        {
            if (x == 5 || x == 7 || x == 10) return CREAM;
            if (x == 6 && y > 6) return Hex("EFE6CE");
        }

        if (y <= 3 && x >= 4 && x <= 11) return Hex("D9CBA8");     // 根须
        return Clear;
    });

    /// <summary>红辣椒：弯的一根，带蒂</summary>
    public static Sprite Chili() => Outlined((x, y) =>
    {
        if (y < 2 || y > 14) return Clear;

        // 蒂
        if (y >= 12 && x >= 6 && x <= 9) return GREEN_D;

        // 椒身，往右下弯
        int cx = 7 + (y < 7 ? (7 - y) / 2 : 0);
        if (Mathf.Abs(x - cx) <= 2 && y >= 2 && y <= 12)
        {
            if (x <= cx - 1) return RED_L;
            return RED;
        }
        return Clear;
    });

    /// <summary>牛肉：深红，带白色油花</summary>
    public static Sprite Beef() => Outlined((x, y) =>
    {
        if (x < 2 || x > 13 || y < 3 || y > 13) return Clear;
        if (y >= 11) return Hex("C2443A");
        if ((x * 3 + y * 5) % 7 == 0) return CREAM;                // 雪花纹
        if (x <= 4) return Hex("8E2B24");
        return Hex("A63329");
    });

    public static Sprite Bowl() => BowlShape(true);
    public static Sprite BowlEmpty() => BowlShape(false);

    static Sprite BowlShape(bool full)
    {
        return Outlined((x, y) =>
        {
            if (full && y >= 12 && (x == 5 || x == 6 || x == 9 || x == 10))
                return new Color(1f, 1f, 1f, 0.5f);                   // 热气

            if (y > 11) return Clear;

            if (y >= 9 && x >= 3 && x <= 12) return CREAM;            // 碗口

            if (y >= 5 && y <= 8)
            {
                if (x < 3 || x > 12) return Clear;
                return full ? Hex("E8C36A") : Hex("D8D0BC");          // 面 / 空
            }

            if (y >= 2 && y <= 4) return (x >= 5 && x <= 10) ? CREAM : Clear;

            return Clear;
        });
    }

    public static Sprite Marker() => Outlined((x, y) =>
    {
        if (y < 4 || y > 13) return Clear;
        float t = (13 - y) / 9f;
        float half = 5f * (1f - t);
        if (Mathf.Abs(x - 7.5f) > half) return Clear;
        return GOLD;
    });

    // =====================================================================
    //  人物
    // =====================================================================

    static readonly System.Collections.Generic.Dictionary<char, Color> Pal = new System.Collections.Generic.Dictionary<char, Color>
    {
        { '.', Clear }, { 'h', HAIR }, { 's', SKIN }, { 'k', INK },
        { 'c', CLOTH }, { 'a', APRON }, { 'g', GREY }, { 'v', VEST }
    };

    static readonly string[] PlayerDown =
    {
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "....hssssssh....",
        "....hskssksh....",
        "....hssssssh....",
        ".....ssssss.....",
        "....cccccccc....",
        "...cccccccccc...",
        "...ccaaaaaacc...",
        "...ccaaaaaacc...",
        "...ccaaaaaacc...",
        "....aaaaaaaa....",
        "....kk....kk....",
        "....kk....kk...."
    };

    static readonly string[] PlayerUp =
    {
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "....hhhhhhhh....",
        "....hhhhhhhh....",
        "....hhhhhhhh....",
        ".....ssssss.....",
        "....cccccccc....",
        "...cccccccccc...",
        "...cccccccccc...",
        "...cccccccccc...",
        "...cccccccccc...",
        "....cccccccc....",
        "....kk....kk....",
        "....kk....kk...."
    };

    static readonly string[] PlayerSide =
    {
        "................",
        "................",
        ".....hhhhhh.....",
        "....hhhhhhhh....",
        "....hhhsssss....",
        "....hhhsksss....",
        "....hhhsssss....",
        ".....ssssss.....",
        "....cccccccc....",
        "...cccccccccc...",
        "...cccaaaaacc...",
        "...cccaaaaacc...",
        "...cccaaaaacc...",
        "....ccaaaaaa....",
        "....kk....kk....",
        "....kk....kk...."
    };

    static readonly string[] NpcDown =
    {
        "................",
        "................",
        ".....gggggg.....",
        "....gggggggg....",
        "....gssssssg....",
        "....gskssksg....",
        "....gssssssg....",
        ".....ssssss.....",
        "....vvvvvvvv....",
        "...vvvvvvvvvv...",
        "...vvssssssvv...",
        "...vvssssssvv...",
        "...vvssssssvv...",
        "....vvvvvvvv....",
        "....kk....kk....",
        "....kk....kk...."
    };

    public static Sprite ActorDown() => FromRows(PlayerDown, Pal, true);
    public static Sprite ActorUp() => FromRows(PlayerUp, Pal, true);
    public static Sprite ActorSide() => FromRows(PlayerSide, Pal, true);
    public static Sprite Npc() => FromRows(NpcDown, Pal, true);

    static readonly System.Collections.Generic.Dictionary<char, Color> PalNpcSide = new System.Collections.Generic.Dictionary<char, Color>
    {
        { '.', Clear }, { 'h', GREY }, { 's', SKIN }, { 'k', INK },
        { 'c', VEST }, { 'a', Hex("C9C3B8") }
    };

    public static Sprite NpcSide() => FromRows(PlayerSide, PalNpcSide, true);

    static readonly System.Collections.Generic.Dictionary<char, Color> PalVendor = new System.Collections.Generic.Dictionary<char, Color>
    {
        { '.', Clear }, { 'h', GOLD }, { 's', SKIN }, { 'k', INK },
        { 'c', CLOTH }, { 'a', APRON }, { 'g', GOLD }, { 'v', Hex("8C5A3C") }
    };

    public static Sprite Vendor() => FromRows(NpcDown, PalVendor, true);

    static readonly System.Collections.Generic.Dictionary<char, Color> PalVendor2 = new System.Collections.Generic.Dictionary<char, Color>
    {
        { '.', Clear }, { 'h', HAIR }, { 's', SKIN }, { 'k', INK },
        { 'c', Hex("8C5A3C") }, { 'a', Hex("C9D6A8") }, { 'g', HAIR }, { 'v', RED }
    };

    public static Sprite Vendor2() => FromRows(NpcDown, PalVendor2, true);

    // =====================================================================
    //  存钱罐 / 虚化
    // =====================================================================

    public static Sprite Piggy() => Outlined((x, y) =>
    {
        bool body = InEllipse(x, y, 7.5f, 6.8f, 6.2f, 4.4f);

        if (y >= 10 && y <= 12 && (x == 4 || x == 5)) return Hex("D9737F");   // 耳
        if (body && y >= 9 && x >= 6 && x <= 9) return Hex("7A3540");          // 投币口
        if (x >= 11 && x <= 13 && y >= 5 && y <= 7) return Hex("D9737F");      // 鼻
        if (body && x == 12 && y >= 6 && y <= 6) return Hex("7A3540");         // 鼻孔
        if ((x == 5 || x == 10) && y >= 1 && y <= 2) return Hex("C06070");     // 腿
        if (body) return Hex("F09CA8");
        return Clear;
    });

    public static Sprite PiggyBroken() => Outlined((x, y) =>
    {
        if (!InEllipse(x, y, 7.5f, 6.8f, 6.2f, 4.4f)) return Clear;

        if (y >= 8) return (x % 2 == 0) ? Hex("F09CA8") : Clear;              // 碎口
        if (x >= 6 && x <= 7 && y >= 4 && y <= 8) return Hex("7A3540");        // 裂纹
        if (x >= 11 && x <= 13 && y >= 5 && y <= 7) return Hex("D9737F");
        if ((x == 5 || x == 10) && y >= 1 && y <= 2) return Hex("C06070");
        return Hex("F09CA8");
    });

    public static Sprite Stall() => Outlined((x, y) =>
    {
        if (y < 1 || y > 14) return Clear;

        if (y >= 13) return RED_L;                                    // 篷边
        if (y >= 11) return RED;                                      // 篷

        if (y >= 9)
        {
            if (x >= 4 && x <= 7) return GREEN;                       // 一把菜
            if (x >= 9 && x <= 12) return CREAM;                      // 一袋面
            return WOOD_L;
        }

        if (y >= 2) return WOOD_D;                                    // 围布
        return Clear;
    });

    // =====================================================================
    //  氛围（光、影、蒸汽、雨）
    // =====================================================================

    static Sprite MakeN(int n, Func<int, int, Color> f, float ppu)
    {
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                px[y * n + x] = f(x, y);

        var t = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), ppu);
    }

    /// <summary>硬边的大尺寸像素图（树这种要跨越两格的东西）</summary>
    static Sprite MakeBig(int n, Func<int, int, Color> f)
    {
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                px[y * n + x] = f(x, y);

        var t = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 16f);
    }

    /// <summary>草地</summary>
    public static Sprite Grass() => Make((x, y) =>
    {
        int h = (x * 7 + y * 13) % 29;
        if (h == 0) return Hex("C9DE8A");                 // 亮草尖
        if (h == 3) return Hex("4E7A34");                 // 暗草
        if (h == 9) return Hex("6E9C4A");
        return Hex("5E8B3A");
    });

    /// <summary>冬天压了霜的草地</summary>
    public static Sprite GrassFrost() => Make((x, y) =>
    {
        int h = (x * 7 + y * 13) % 23;
        if (h == 0) return Hex("E8F0F8");                 // 霜
        if (h == 4) return Hex("B9C9C6");
        if (h == 8) return Hex("9FB39A");
        return Hex("8EA48C");
    });

    /// <summary>秋天的草地：晒干了，一脚踩上去响</summary>
    public static Sprite GrassAutumn() => Make((x, y) =>
    {
        int h = (x * 7 + y * 13) % 31;
        if (h == 0) return Hex("DCBB63");                 // 干草尖
        if (h == 3) return Hex("7A6A32");
        if (h == 7) return Hex("A88B3E");
        if (h == 11) return Hex("C9711F");                // 一片落叶
        return Hex("8C7B38");
    });

    /// <summary>大树：两格高，冠分三层</summary>
    public static Sprite BigTree() => MakeBig(32, (x, y) =>
    {
        if (x >= 14 && x <= 17 && y <= 13) return Hex("5A4030");       // 树干

        float d1 = Dist(x, y, 16f, 22f, 13f, 10f);
        float d2 = Dist(x, y, 9f, 17f, 8f, 8f);
        float d3 = Dist(x, y, 23f, 17f, 8f, 8f);

        float d = Mathf.Min(d1, Mathf.Min(d2, d3));
        if (d > 1f) return Clear;

        if (d < 0.32f) return Hex("8CC161");
        if (d < 0.62f) return Hex("6BA244");
        if (d < 0.85f) return Hex("4E7A34");
        return Hex("3A5A26");
    });

    /// <summary>秋天的大树：叶子黄透，风一过掉一片</summary>
    public static Sprite AutumnTree() => MakeBig(32, (x, y) =>
    {
        if (x >= 14 && x <= 17 && y <= 13) return Hex("5A4030");       // 树干

        float d1 = Dist(x, y, 16f, 22f, 13f, 10f);
        float d2 = Dist(x, y, 9f, 17f, 8f, 8f);
        float d3 = Dist(x, y, 23f, 17f, 8f, 8f);

        float d = Mathf.Min(d1, Mathf.Min(d2, d3));
        if (d > 1f) return Clear;

        if (d < 0.32f) return Hex("F2C45E");
        if (d < 0.62f) return Hex("DE9B3C");
        if (d < 0.85f) return Hex("B96A26");
        return Hex("8A4A1E");
    });

    static float Dist(float x, float y, float cx, float cy, float rx, float ry)
    {
        float dx = (x - cx) / rx;
        float dy = (y - cy) / ry;
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>暖光团（灯笼、灶火）</summary>
    public static Sprite SoftGlow() => MakeN(32, (x, y) =>
    {
        float dx = (x - 16f) / 16f;
        float dy = (y - 16f) / 16f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        float a = Mathf.Clamp01(1f - d);
        a *= a;
        return new Color(1f, 0.82f, 0.55f, a * 0.38f);
    }, 8f);

    /// <summary>家具底下的软影</summary>
    public static Sprite Shadow() => MakeN(16, (x, y) =>
    {
        float dx = (x - 8f) / 8f;
        float dy = (y - 8f) / 8f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        return new Color(0f, 0f, 0f, Mathf.Clamp01(1f - d) * 0.32f);
    }, 16f);

    /// <summary>纯白方块，用来拼耐心条</summary>
    public static Sprite Bar() => Make((x, y) => Color.white);

    /// <summary>蒸汽团</summary>
    public static Sprite SteamPuff() => MakeN(8, (x, y) =>
    {
        float dx = (x - 4f) / 4f;
        float dy = (y - 4f) / 4f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        return new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d) * 0.8f);
    }, 16f);

    /// <summary>雨丝</summary>
    public static Sprite RainDrop() => MakeN(2, (x, y) => new Color(0.78f, 0.88f, 1f, 0.5f), 16f);

    /// <summary>挂在墙上的辣椒串</summary>
    public static Sprite ChiliString() => Outlined((x, y) =>
    {
        if (x == 7 && y >= 2) return Hex("6B4A30");                   // 绳
        if (y % 4 == 0 && x >= 5 && x <= 6) return Hex("C0392B");     // 左串
        if (y % 4 == 2 && x >= 9 && x <= 10) return Hex("A83226");    // 右串
        return Clear;
    });

    /// <summary>腌菜坛子</summary>
    public static Sprite Jar() => Outlined((x, y) =>
    {
        if (y < 1 || y > 12) return Clear;
        if (y >= 11 && x >= 4 && x <= 11) return Hex("6B4A30");       // 盖
        if (!InEllipse(x, y, 7.5f, 6f, 5.4f, 4.8f)) return Clear;
        if (y >= 8) return Hex("C9BBA0");
        return Hex("D8C9A8");
    });

    public static Sprite BlurVignette()    {
        const int n = 128;
        var px = new Color32[n * n];

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float fx = (x - n * 0.5f) / (n * 0.5f);
                float fy = (y - n * 0.5f) / (n * 0.5f);
                float d = Mathf.Sqrt(fx * fx + fy * fy);
                float a = Mathf.SmoothStep(0.10f, 1.0f, Mathf.Clamp01(d));
                px[y * n + x] = new Color(0.95f, 0.92f, 0.85f, a * 0.92f);
            }
        }

        var t = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        t.SetPixels32(px);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }
}
