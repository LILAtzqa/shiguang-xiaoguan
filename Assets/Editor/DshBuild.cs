#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>打一个 Windows 64 位的可玩包。只用于编辑器/打包，不进 Player。</summary>
public static class DshBuild
{
    const string Scene = "Assets/Scenes/SampleScene.unity";

    // 构建目录跟着工程走：换一台电脑、换 clone 位置也能直接打包。
    static string BuildRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds"));
    static string BuildDir => Path.Combine(BuildRoot, "食光小馆");
    static string Exe => Path.Combine(BuildDir, "食光小馆.exe");
    static string WebGLDir => Path.Combine(BuildRoot, "WebGL");

    [MenuItem("Tools/DSH/Build Windows Player")]
    public static void BuildWindows()
    {
        PlayerSettings.productName = "食光小馆";
        PlayerSettings.companyName = "食光小馆";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;

        if (Directory.Exists(BuildDir)) Directory.Delete(BuildDir, true);
        Directory.CreateDirectory(BuildDir);

        var options = new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = Exe,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };

        var report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;

        Debug.Log("[DSH] build " + summary.result
            + " size=" + summary.totalSize
            + " time=" + summary.totalTime
            + " output=" + summary.outputPath);

        if (summary.result != BuildResult.Succeeded)
            throw new Exception("[DSH] build failed: " + summary.result);

        WriteDocs();

        try
        {
            TextTemplateTool.WriteTemplate(Path.Combine(BuildDir, "text_overrides.json"));
        }
        catch (Exception ex)
        {
            Debug.LogError("[DSH] write text template failed: " + ex);
        }
    }

    /// <summary>
    /// 打 WebGL 包，输出到工程下的 Builds/WebGL，可直接部署到 GitHub Pages。
    /// </summary>
    [MenuItem("Tools/DSH/Build WebGL")]
    public static void BuildWebGL()
    {
        PlayerSettings.productName = "食光小馆";
        PlayerSettings.companyName = "食光小馆";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;

        // GitHub Pages 不能自定义 Content-Encoding 响应头，必须开启解压回退，
        // 否则压缩过的 .gz/.br 文件在浏览器里加载失败。
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;

        if (Directory.Exists(WebGLDir)) Directory.Delete(WebGLDir, true);
        Directory.CreateDirectory(WebGLDir);

        var options = new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = WebGLDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        };

        var report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;

        Debug.Log("[DSH] webgl build " + summary.result
            + " size=" + summary.totalSize
            + " time=" + summary.totalTime
            + " output=" + summary.outputPath);

        if (summary.result != BuildResult.Succeeded)
            throw new Exception("[DSH] webgl build failed: " + summary.result);

        // 避免 GitHub Pages 用 Jekyll 处理 Build/ 等目录。
        File.WriteAllText(Path.Combine(WebGLDir, ".nojekyll"), string.Empty, new UTF8Encoding(false));
    }

    static void WriteDocs()
    {
        File.WriteAllText(Path.Combine(BuildDir, "操作说明.txt"), Controls, new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(BuildDir, "文本修改说明.txt"), TextGuide, new UTF8Encoding(false));
    }

    const string Controls =
@"食光小馆 · Windows 64 位

运行
  双击「食光小馆.exe」即可开始。

操作
  方向键 / WASD    走路
  E                互动：买菜、上菜、存放食材、打烊
  空格             继续对白 / 下锅 / 跳过结尾演出
  1-5              选择（灶台选料为 1-9 / 0）
  R                重来
  F8               重新读取 text_overrides.json

隐藏调试键（开发用）
  F9   跳章：第一章 → 第二章 → 第三章 → 第四章
  F10  加钱：前三章进存钱罐，第四章加现金
  F11  第四章桌数直接拉满
  F12  第四章直接跳到打烊结局

说明
  已包含 Resources 里的美术、字体和音频；解压后请保持
  「食光小馆.exe」与「食光小馆_Data」在同一文件夹。
  如果杀毒软件误报，添加信任即可（Unity 独立包常见）。
  想改台词/界面文字，请看「文本修改说明.txt」。
";

    const string TextGuide =
@"文本修改说明

1. 同目录的 text_overrides.json 就是全部可改文本的模板。
2. 每个条目有三个字段：
     key  —— 这段文字在游戏里的位置，只帮你找，不影响运行
     from —— 游戏原文，不要改
     to   —— 你想改成的新文字；留空就用原文
3. 填好 to，保存，重新打开游戏即可。
   游戏里按 F8 可以立即重新读取这个文件。
4. 想改模板里没列出的界面短词，在 entries 里自己加一条：
     { ""key"": ""自定义"", ""from"": ""存钱罐"", ""to"": ""钱罐"" }
   注意：如果加在列表中间，这一行末尾要有逗号；加在最后一条则不用。
5. 换行写成 \n，引号写成 \""。
6. text_overrides.json 必须和 食光小馆.exe 放在同一个文件夹。
7. 建议用完整句子或较长的词作为 from，避免把单个字替换到游戏所有地方。
8. 改坏了也没关系：把 text_overrides.json 删掉，游戏就恢复原文。
";
}
#endif
