#if UNITY_EDITOR
using System.IO;
using UnityEngine;

/// <summary>
/// 让 AI 能"看见"画面：编辑器在 shots/ 下写一个 request.txt，
/// 运行时读到就截一张图落盘。只用于开发期。
/// </summary>
public class DshGrab : MonoBehaviour
{
    public const string RequestFile = "C:/Users/27342/Documents/deepseek-harness/default-workspace/shots/request.txt";

    void Start()
    {
        Debug.Log("[DSH] grabber ready");
    }

    void LateUpdate()
    {
        try
        {
            if (!File.Exists(RequestFile)) return;

            string path = File.ReadAllText(RequestFile).Trim();
            File.Delete(RequestFile);

            if (string.IsNullOrEmpty(path)) return;

            Debug.Log("[DSH] capture -> " + path);
            ScreenCapture.CaptureScreenshot(path);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[DSH] capture failed: " + e.Message);
        }
    }
}
#endif
