#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 编辑器失焦时播放循环会被节流，这里强制推帧，用于自动化验收。
/// </summary>
public static class DshPump
{
    [MenuItem("Tools/DSH/Pump 300 Frames")]
    public static void Pump()
    {
        int left = 300;
        EditorApplication.CallbackFunction cb = null;
        cb = () =>
        {
            EditorApplication.QueuePlayerLoopUpdate();
            left--;
            if (left <= 0)
            {
                EditorApplication.update -= cb;
                Debug.Log("[DSH] pumped 300 frames");
            }
        };
        EditorApplication.update += cb;
    }
}
#endif
