#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 不依赖播放循环的截图：把相机直接渲染到 RenderTexture，
/// 期间把 Overlay 画布临时切到 ScreenSpaceCamera，这样 UI 也能拍进去。
/// </summary>
public static class DshRender
{
    const string Dir = "C:/Users/27342/Documents/deepseek-harness/default-workspace/shots";

    [MenuItem("Tools/DSH/Render Snapshot")]
    public static void Snapshot()
    {
        var cam = Camera.main;
        if (cam == null) { Debug.LogError("[DSH] no Camera.main"); return; }

        var canvas = Object.FindFirstObjectByType<Canvas>();
        RenderMode oldMode = RenderMode.ScreenSpaceOverlay;
        Camera oldCam = null;

        // 开场黑幕可能还停在 alpha=1（播放循环被节流时淡入不会推进），快照前先提掉
        var gm = Object.FindFirstObjectByType<GameManager>();
        Color oldFade = Color.clear;
        bool hasFade = gm != null && gm.fadeImage != null;
        if (hasFade)
        {
            oldFade = gm.fadeImage.color;
            var c = oldFade;
            c.a = 0f;
            gm.fadeImage.color = c;
        }

        if (canvas != null)
        {
            oldMode = canvas.renderMode;
            oldCam = canvas.worldCamera;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
        }

        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        rt.Create();

        var oldTarget = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = oldTarget;

        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        RenderTexture.active = null;

        Directory.CreateDirectory(Dir);
        string path = Dir + "/view_" + System.DateTime.Now.ToString("HHmmss") + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());

        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);

        if (canvas != null)
        {
            canvas.renderMode = oldMode;
            canvas.worldCamera = oldCam;
        }

        if (hasFade) gm.fadeImage.color = oldFade;

        Debug.Log("[DSH] snapshot -> " + path);
    }
}
#endif
