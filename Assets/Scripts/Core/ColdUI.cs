using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>冷盘清单：只列出料够的，按 1-4 选，Esc 退出。</summary>
public class ColdUI : MonoBehaviour
{
    RectTransform root;
    readonly Text[] lines = new Text[4];
    bool open;
    int picked;

    public bool IsOpen => open;

    public void Build(Transform canvas)
    {
        root = UIKit.Full(canvas, new Color(0.03f, 0.06f, 0.04f, 0.88f));
        root.gameObject.name = "ColdRoot";

        var title = UIKit.Label(root, "冷盘", 30, new Color(0.86f, 0.95f, 0.80f), TextAnchor.MiddleCenter);
        UIKit.Pin(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(600, 44), new Vector2(0, 190));

        for (int i = 0; i < 4; i++)
        {
            var t = UIKit.Label(root, "", 22, Color.white, TextAnchor.MiddleLeft);
            UIKit.Pin(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(560, 34), new Vector2(0, 120 - i * 52));
            lines[i] = t;
        }

        var hint = UIKit.Label(root, "1-4 选择　·　Esc 退出", 18, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter);
        UIKit.Pin(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(500, 30), new Vector2(0, -160));

        root.gameObject.SetActive(false);
    }

    public void Stop()
    {
        StopAllCoroutines();
        open = false;
        if (root != null) root.gameObject.SetActive(false);
    }

    public IEnumerator Play(Func<int, bool> canMake, Action<int> done)
    {
        open = true;
        picked = -1;
        root.gameObject.SetActive(true);

        for (int i = 0; i < 4 && i < Chapter3.ColdDishes.Length; i++)
        {
            var d = Chapter3.ColdDishes[i];
            bool ok = canMake(i);

            lines[i].text = (i + 1) + "　" + d.name + "　" + d.price + " 元　" +
                            (ok ? "可以做" : "缺料");
            lines[i].color = ok ? new Color(0.95f, 0.92f, 0.84f) : new Color(1f, 1f, 1f, 0.35f);
        }

        yield return null;

        while (picked < 0)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) break;

            for (int i = 0; i < 4; i++)
            {
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)) && canMake(i))
                    picked = i;
            }
            yield return null;
        }

        root.gameObject.SetActive(false);
        open = false;
        if (done != null) done(picked);
    }
}
