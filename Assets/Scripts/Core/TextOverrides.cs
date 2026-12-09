using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 外部文本覆盖。把 text_overrides.json 放在 exe 旁边（编辑器里放在项目根目录），
/// 填每个条目的 to 就能改字，不用改代码。游戏里按 F8 可热重载。
/// </summary>
public static class TextOverrides
{
    [Serializable]
    public class Entry
    {
        public string key;
        public string from;
        public string to;
    }

    [Serializable]
    public class Book
    {
        public List<Entry> entries = new List<Entry>();
    }

    static readonly List<Entry> entries = new List<Entry>();
    static readonly List<Text> labels = new List<Text>();
    static readonly HashSet<Text> ignored = new HashSet<Text>();
    static readonly Dictionary<Text, string> lastSource = new Dictionary<Text, string>();
    static readonly Dictionary<Text, string> lastOutput = new Dictionary<Text, string>();

    static string sourcePath;
    static bool loaded;
    static int tickCount;

    public static int Count => entries.Count;
    public static string SourcePath => sourcePath;

    public static void Init()
    {
        if (loaded) return;
        loaded = true;
        Reload();
    }

    public static void Reload()
    {
        // 先把上一轮改过的界面文字还原成原文，再按新表重新套
        foreach (var kv in lastSource)
        {
            if (kv.Key != null) kv.Key.text = kv.Value;
        }

        lastSource.Clear();
        lastOutput.Clear();
        entries.Clear();

        try
        {
            string path = FindFile();
            if (string.IsNullOrEmpty(path))
            {
                sourcePath = null;
                Debug.Log("[TextOverrides] text_overrides.json not found; keep original text");
                return;
            }

            sourcePath = path;
            string json = File.ReadAllText(path, Encoding.UTF8);
            var book = JsonUtility.FromJson<Book>(json);
            if (book == null || book.entries == null) return;

            foreach (var e in book.entries)
            {
                if (e == null) continue;
                if (string.IsNullOrEmpty(e.from) || string.IsNullOrEmpty(e.to)) continue;
                if (e.from == e.to) continue;
                entries.Add(e);
            }

            Debug.Log("[TextOverrides] loaded " + entries.Count + " override(s) from " + path);
        }
        catch (Exception ex)
        {
            Debug.LogError("[TextOverrides] " + ex.Message);
        }
    }

    static string FindFile()
    {
        var candidates = new List<string>();

        try
        {
            var parent = Directory.GetParent(Application.dataPath);
            if (parent != null)
                candidates.Add(Path.Combine(parent.FullName, "text_overrides.json"));
        }
        catch { }

        candidates.Add(Path.Combine(Application.persistentDataPath, "text_overrides.json"));

        for (int i = 0; i < candidates.Count; i++)
        {
            if (File.Exists(candidates[i])) return candidates[i];
        }

        return null;
    }

    public static void Register(Text text)
    {
        if (text != null && !labels.Contains(text)) labels.Add(text);
    }

    /// <summary>这个 Text 的文字由 Dialog/Card/Finale 自己套表，不要再被 Tick 二次处理。</summary>
    public static void Ignore(Text text)
    {
        if (text != null) ignored.Add(text);
    }

    public static string Apply(string s)
    {
        if (string.IsNullOrEmpty(s) || entries.Count == 0) return s;

        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (!string.IsNullOrEmpty(e.from) && s.Contains(e.from))
                s = s.Replace(e.from, e.to);
        }

        return s;
    }

    /// <summary>每帧扫描一次由 UIKit 创建的文本，处理 HUD/提示/标签等。</summary>
    public static void Tick()
    {
        if (entries.Count == 0) return;

        tickCount++;
        if (tickCount % 120 == 0 && labels.Count > 400)
            labels.RemoveAll(t => t == null);

        for (int i = 0; i < labels.Count; i++)
        {
            var t = labels[i];
            if (t == null || ignored.Contains(t)) continue;

            string current = t.text;
            if (string.IsNullOrEmpty(current)) continue;

            if (lastOutput.TryGetValue(t, out var prev) && prev == current) continue;

            string next = Apply(current);
            lastSource[t] = current;

            if (next == current) continue;

            t.text = next;
            lastOutput[t] = next;
        }
    }
}
