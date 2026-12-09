using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 打烊以后，给自己下一碗面。
/// 汤底 → 浇头 → 火候，各按 1-3 选一样，最后空格出锅。
/// </summary>
public class SignUI : MonoBehaviour
{
    RectTransform root;
    Text stepText;
    Text progressText;
    readonly Text[] options = new Text[3];
    Text pickedText;
    Text hintText;
    bool open;

    public bool IsOpen => open;

    public void Build(Transform canvas)
    {
        root = UIKit.Full(canvas, new Color(0.03f, 0.025f, 0.02f, 0.975f));
        root.gameObject.name = "SignRoot";

        var titleText = UIKit.Label(root, Chapter4.SignTitle, 40, new Color(0.98f, 0.91f, 0.74f), TextAnchor.MiddleCenter);
        UIKit.Pin(titleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(900, 56), new Vector2(0, 212));

        UIKit.Box(root, new Vector2(300, 2), new Vector2(0, 170), new Color(0.72f, 0.30f, 0.24f, 0.9f));

        progressText = UIKit.Label(root, "", 16, new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleCenter);
        UIKit.Pin(progressText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(300, 26), new Vector2(0, 140));

        stepText = UIKit.Label(root, "", 28, new Color(0.95f, 0.84f, 0.66f), TextAnchor.MiddleCenter);
        UIKit.Pin(stepText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(600, 40), new Vector2(0, 102));

        for (int i = 0; i < 3; i++)
        {
            options[i] = UIKit.Label(root, "", 24, new Color(1f, 0.95f, 0.85f, 0.9f), TextAnchor.MiddleCenter);
            UIKit.Pin(options[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(760, 36), new Vector2(0, 48 - i * 50));
        }

        pickedText = UIKit.Label(root, "", 20, new Color(0.94f, 0.76f, 0.48f), TextAnchor.MiddleCenter);
        UIKit.Pin(pickedText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(900, 34), new Vector2(0, -128));

        hintText = UIKit.Label(root, Chapter4.SignHint, 18, new Color(1f, 1f, 1f, 0.58f), TextAnchor.MiddleCenter);
        UIKit.Pin(hintText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(700, 30), new Vector2(0, -186));

        root.gameObject.SetActive(false);
    }

    public void Stop()
    {
        StopAllCoroutines();
        open = false;
        if (root != null) root.gameObject.SetActive(false);
    }

    static string Picked(int[] picks, int upto)
    {
        string s = "";
        if (upto > 0) s += Chapter4.Broths[picks[0]];
        if (upto > 1) s += "　·　" + Chapter4.Toppings[picks[1]];
        if (upto > 2) s += "　·　" + Chapter4.Heats[picks[2]];
        return s;
    }

    public IEnumerator Play(Action<int, int, int> done)
    {
        open = true;
        root.gameObject.SetActive(true);

        var groups = new string[][] { Chapter4.Broths, Chapter4.Toppings, Chapter4.Heats };
        var picks = new[] { -1, -1, -1 };

        for (int step = 0; step < 3; step++)
        {
            stepText.text = Chapter4.SignSteps[step];
            progressText.text = (step + 1) + " / 3";
            hintText.text = "按 1 - 3";
            pickedText.text = Picked(picks, step);

            for (int i = 0; i < 3; i++)
            {
                options[i].text = (i + 1) + "　" + groups[step][i];
                options[i].color = new Color(1f, 0.95f, 0.85f, 0.9f);
            }

            yield return null;

            int pick = -1;
            while (pick < 0)
            {
                for (int i = 0; i < 3; i++)
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) pick = i;

                if (Input.GetKeyDown(KeyCode.Escape)) pick = 0;   // 不卡住，默认第一样
                yield return null;
            }

            picks[step] = pick;
            Audio.Sfx("sfx_page", 0.5f);

            for (int i = 0; i < 3; i++)
                options[i].color = i == pick
                    ? new Color(0.99f, 0.76f, 0.34f)
                    : new Color(1f, 1f, 1f, 0.26f);

            pickedText.text = Picked(picks, step + 1);
            yield return new WaitForSeconds(0.35f);
        }

        hintText.text = "空格 出锅";
        while (!Input.GetKeyDown(KeyCode.Space)) yield return null;

        stepText.text = "出锅";
        for (int i = 0; i < 3; i++) options[i].text = "";
        pickedText.text = "一碗　" + Picked(picks, 3);
        Audio.Sfx("sfx_chop", 0.5f);
        yield return new WaitForSeconds(0.9f);

        root.gameObject.SetActive(false);
        open = false;
        if (done != null) done(picks[0], picks[1], picks[2]);
    }
}
