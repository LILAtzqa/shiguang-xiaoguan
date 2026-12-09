#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

/// <summary>给 AI 看的眼睛：写一个截图请求文件，然后强制推进一帧让运行时抓图。</summary>
public static class DshCapture
{
    const string Dir = "C:/Users/27342/Documents/deepseek-harness/default-workspace/shots";

    [MenuItem("Tools/DSH/Capture Game View")]
    public static void Capture()
    {
        Directory.CreateDirectory(Dir);
        string path = Dir + "/game_" + System.DateTime.Now.ToString("HHmmss") + ".png";
        File.WriteAllText(DshGrab.RequestFile, path);
        Debug.Log("[DSH] request written -> " + path);

        EditorApplication.QueuePlayerLoopUpdate();
        InternalEditorUtility.RepaintAllViews();
    }
}
#endif
