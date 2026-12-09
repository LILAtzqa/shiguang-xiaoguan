using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>切菜小游戏。命中 3 / 2 / 1 刀，只影响结果，不判失败。</summary>
public class CookUI : MonoBehaviour
{
    const float TrackW = 620f;
    const float ZoneW = 0.24f;

    RectTransform root;
    RectTransform zone;
    RectTransform cursor;
    Text resultText;
    Text hintText;
    readonly Image[] dots = new Image[3];
    bool open;

    public bool IsOpen => open;

    public void Build(Transform canvas)
    {
        root = UIKit.Full(canvas, new Color(0f, 0f, 0f, 0.72f));
        root.gameObject.name = "CookRoot";

        var panel = UIKit.Box(root, new Vector2(760, 360), Vector2.zero, new Color(0.10f, 0.08f, 0.07f, 0.99f));

        var title = UIKit.Label(panel, "烹饪", 30, new Color(0.95f, 0.84f, 0.66f), TextAnchor.MiddleCenter);
        UIKit.Pin(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(400, 40), new Vector2(0, 136));

        UIKit.Box(panel, new Vector2(TrackW, 26), new Vector2(0, 40), new Color(0.22f, 0.17f, 0.14f, 1f));

        zone = UIKit.Box(panel, new Vector2(TrackW * ZoneW, 26), new Vector2(0, 40), new Color(0.30f, 0.55f, 0.30f, 1f));
        cursor = UIKit.Box(panel, new Vector2(6, 48), new Vector2(0, 40), new Color(0.98f, 0.96f, 0.90f, 1f));

        for (int i = 0; i < 3; i++)
        {
            dots[i] = UIKit.Box(panel, new Vector2(16, 16), new Vector2(-30 + i * 30, -26), new Color(1, 1, 1, 0.18f)).GetComponent<Image>();
        }

        hintText = UIKit.Label(panel, "空格 下刀　·　刀刀都准，卖得更好", 18, new Color(1, 1, 1, 0.65f), TextAnchor.MiddleCenter);
        UIKit.Pin(hintText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(400, 30), new Vector2(0, -92));

        resultText = UIKit.Label(panel, "", 22, new Color(0.95f, 0.84f, 0.66f), TextAnchor.MiddleCenter);
        UIKit.Pin(resultText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(600, 36), new Vector2(0, 96));

        root.gameObject.SetActive(false);
    }

    public void Stop()
    {
        StopAllCoroutines();
        open = false;
        if (root != null) root.gameObject.SetActive(false);
    }

    public IEnumerator Play(Action<int> done)
    {
        open = true;
        root.gameObject.SetActive(true);
        resultText.text = "";
        hintText.text = "空格 下刀";

        for (int i = 0; i < 3; i++) dots[i].color = new Color(1, 1, 1, 0.18f);

        yield return new WaitForSeconds(0.15f);

        int hits = 0;

        for (int i = 0; i < 3; i++)
        {
            float zoneCenter = UnityEngine.Random.Range(0.30f, 0.70f);
            zone.anchoredPosition = new Vector2((zoneCenter - 0.5f) * TrackW, 40f);

            float pos = 0f;
            float dir = 1f;
            bool cut = false;

            while (!cut)
            {
                pos += dir * 1.2f * Time.deltaTime;
                if (pos > 1f) { pos = 1f; dir = -1f; }
                if (pos < 0f) { pos = 0f; dir = 1f; }

                cursor.anchoredPosition = new Vector2((pos - 0.5f) * TrackW, 40f);

                if (Input.GetKeyDown(KeyCode.Space)) cut = true;
                yield return null;
            }

            bool hit = Mathf.Abs(pos - zoneCenter) <= ZoneW * 0.5f;
            Audio.Sfx("sfx_chop", 0.8f);
            if (hit) { hits++; dots[i].color = new Color(0.48f, 0.82f, 0.42f, 1f); }
            else dots[i].color = new Color(0.85f, 0.42f, 0.32f, 1f);

            yield return new WaitForSeconds(0.2f);
        }

        resultText.text = hits == 3 ? "三刀都准。" : hits == 2 ? "有一刀偏了。" : "有点厚。";
        yield return new WaitForSeconds(1.2f);

        root.gameObject.SetActive(false);
        open = false;
        if (done != null) done(hits);
    }
}
