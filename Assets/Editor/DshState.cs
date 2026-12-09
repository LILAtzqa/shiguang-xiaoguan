#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class DshState
{
    [MenuItem("Tools/DSH/Log State")]
    public static void Log()
    {
        var gm = Object.FindFirstObjectByType<GameManager>();
        if (gm == null)
        {
            Debug.Log("[DSH] no GameManager (not playing?)");
            return;
        }

        Debug.Log("[DSH] " + gm.DebugState());

        int decor = 0;
        string first = "none";
        foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (sr.gameObject.name != "decor") continue;
            if (decor == 0)
            {
                int solid = 0;
                var sp = sr.sprite;
                if (sp != null)
                {
                    var px = sp.texture.GetPixels32();
                    foreach (var p in px) if (p.a > 10) solid++;
                }
                first = sr.transform.position + " order=" + sr.sortingOrder + " solidPx=" + solid;
            }
            decor++;
        }

        Debug.Log("[DSH] decor=" + decor + " first=" + first);

        var sheet = Resources.Load<Texture2D>("art/chinese_icons");
        var scroll = Art.Sheet("chinese_icons", 3, 3, 2, 2);
        Debug.Log("[DSH] chinese_icons tex=" + (sheet == null ? "NULL" : sheet.width + "x" + sheet.height)
            + " scroll=" + (scroll == null ? "NULL" : "OK " + scroll.rect.width));

        var t = typeof(GameManager);
        var root = t.GetField("titleRoot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(gm) as RectTransform;
        var shown = t.GetField("titleShown", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(gm);
        Debug.Log("[DSH] titleRoot=" + (root == null ? "null" : (root.gameObject.activeSelf ? "ACTIVE" : "hidden")) + " shown=" + shown);

        var clip = Resources.Load<AudioClip>("audio/bgm_day");
        var rain = Resources.Load<AudioClip>("audio/amb_rain");
        var crowd = Resources.Load<AudioClip>("audio/amb_crowd");
        var font = Resources.Load<Font>("fonts/fusion10");
        Debug.Log("[DSH] bgm=" + (clip == null ? "NULL" : clip.name + " " + clip.length.ToString("0.0") + "s")
            + " rain=" + (rain == null ? "NULL" : rain.name + " " + rain.length.ToString("0.0") + "s")
            + " crowd=" + (crowd == null ? "NULL" : crowd.name + " " + crowd.length.ToString("0.0") + "s")
            + " font=" + (font == null ? "NULL" : font.name));
    }
}
#endif
