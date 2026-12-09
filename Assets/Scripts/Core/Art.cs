using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 贴图入口。
///
/// 规则：先找 Assets/Resources/art/&lt;key&gt;，找不到就用程序生成的占位图。
/// 也就是说——你往那个文件夹里丢一张同名 PNG，游戏立刻换皮；
/// 没丢的部分继续用 SpriteFactory 画的图，不会崩。
///
/// 用法：Art.Get("obj_table", SpriteFactory.Table)
/// </summary>
public static class Art
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite Get(string key, Func<Sprite> fallback)
    {
        if (cache.TryGetValue(key, out var cached) && cached != null) return cached;

        var loaded = Resources.Load<Sprite>("art/" + key);
        if (loaded == null) loaded = fallback();

        cache[key] = loaded;
        return loaded;
    }

    /// <summary>
    /// 从图集里切一格。图集放在 Resources/art/ 下，按 cols×rows 均分，
    /// col/row 从左上角算起。找不到图集就返回 null，调用方自行回落。
    /// </summary>
    public static Sprite Sheet(string key, int cols, int rows, int col, int row)
    {
        string ck = "sheet:" + key + ":" + col + ":" + row;
        if (cache.TryGetValue(ck, out var cached) && cached != null) return cached;

        var tex = Resources.Load<Texture2D>("art/" + key);
        if (tex == null) return null;

        int w = tex.width / cols;
        int h = tex.height / rows;
        var rect = new Rect(col * w, (rows - 1 - row) * h, w, h);

        var sp = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
        cache[ck] = sp;
        return sp;
    }

    /// <summary>换皮后清一次缓存（编辑器里热重载用）</summary>
    public static void Clear()
    {
        cache.Clear();
    }
}
