#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 把游戏里所有剧情/界面文本导出成 text_overrides.json 模板。
/// 模板里 to 都是空字符串，填上就生效。
/// </summary>
public static class TextTemplateTool
{
    class Item
    {
        public string key;
        public string from;
    }

    static readonly List<Item> items = new List<Item>();
    static readonly HashSet<string> seen = new HashSet<string>();

    [MenuItem("Tools/DSH/生成文本修改模板")]
    public static void GenerateMenu()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string path = Path.Combine(root, "text_overrides.json");
        if (File.Exists(path)) path = Path.Combine(root, "text_overrides.template.json");
        WriteTemplate(path);
    }

    public static void WriteTemplate(string path)
    {
        Collect();

        var sb = new StringBuilder();
        sb.AppendLine("{");
        sb.AppendLine("  \"entries\": [");

        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            sb.Append("    { \"key\": \"");
            sb.Append(Escape(it.key));
            sb.Append("\", \"from\": \"");
            sb.Append(Escape(it.from));
            sb.Append("\", \"to\": \"\" }");
            if (i < items.Count - 1) sb.Append(',');
            sb.AppendLine();
        }

        sb.AppendLine("  ]");
        sb.AppendLine("}");

        string dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[DSH] text template -> " + path + " entries=" + items.Count);
    }

    static void Collect()
    {
        if (items.Count > 0) return;

        CollectType(typeof(Lines));
        CollectType(typeof(Chapter2));
        CollectType(typeof(Chapter3));
        CollectType(typeof(Chapter4));

        string[] ui =
        {
            "存钱罐", "已招待", "合桌", "桌上", "来客人了", "熟客来了",
            "堂食台", "外卖台", "食材柜", "上菜", "生火做饭", "看配方", "打烊",
            "按 R 重来", "按任意键开始", "空格 继续", "空格 ▸", "空格 跳过",
            "拿不下了", "钱不够", "堂食台空着", "往锅里放", "给自己下一碗",
            "尾声 · 一碗面", "时代之声", "烟火人间，食光不老",
            "食光小馆", "一碗面，一条巷子，一年四季",
            "第一章 · 开张", "第二章 · 春", "第三章 · 暑", "第四章 · 秋",
        };

        for (int i = 0; i < ui.Length; i++) Add("UI[" + i + "]", ui[i]);
    }

    static void CollectType(Type type)
    {
        var fields = type.GetFields(BindingFlags.Public | BindingFlags.Static);

        foreach (var f in fields)
        {
            object value;
            try { value = f.GetValue(null); }
            catch { continue; }

            if (value == null) continue;

            string key = type.Name + "." + f.Name;

            if (f.FieldType == typeof(string))
            {
                Add(key, (string)value);
            }
            else if (f.FieldType == typeof(Line[]))
            {
                var arr = (Line[])value;
                for (int i = 0; i < arr.Length; i++)
                {
                    Add(key + "[" + i + "].who", arr[i].who);
                    Add(key + "[" + i + "].text", arr[i].text);
                }
            }
            else if (f.FieldType == typeof(string[]))
            {
                var arr = (string[])value;
                for (int i = 0; i < arr.Length; i++) Add(key + "[" + i + "]", arr[i]);
            }
            else if (f.FieldType == typeof(Chapter4.FinaleBeat[]))
            {
                var arr = (Chapter4.FinaleBeat[])value;
                for (int i = 0; i < arr.Length; i++)
                {
                    Add(key + "[" + i + "].text", arr[i].text);
                    Add(key + "[" + i + "].cite", arr[i].cite);
                }
            }
            else if (f.FieldType == typeof(Goods[]))
            {
                var arr = (Goods[])value;
                for (int i = 0; i < arr.Length; i++)
                {
                    Add(key + "[" + i + "].name", arr[i].name);
                    Add(key + "[" + i + "].vendor", arr[i].vendor);
                    Add(key + "[" + i + "].line", arr[i].line);
                }
            }
            else if (f.FieldType == typeof(Chapter3.ColdDef[]))
            {
                var arr = (Chapter3.ColdDef[])value;
                for (int i = 0; i < arr.Length; i++) Add(key + "[" + i + "].name", arr[i].name);
            }
        }
    }

    static void Add(string key, string from)
    {
        if (string.IsNullOrWhiteSpace(from)) return;
        if (!seen.Add(from)) return;
        items.Add(new Item { key = key, from = from });
    }

    static string Escape(string s)
    {
        if (s == null) return "";
        return s.Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n")
                .Replace("\t", "\\t");
    }
}
#endif
