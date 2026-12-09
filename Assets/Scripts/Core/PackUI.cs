using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>打包小游戏：扣盖 → 压边 → 装袋。三下都准才封得严。</summary>
public class PackUI : MonoBehaviour
{
    const float TrackW = 620f;
    const float ZoneW = 0.24f;

    RectTransform root;
    RectTransform zone;
    RectTransform cursor;
    Text resultText;
    Text stageText;
    readonly Image[] dots = new Image[3];
    bool open;

    public bool IsOpen => open;

    public void Build(Transform canvas)
    {
        root = UIKit.Full(canvas, new Color(0f, 0f, 0f, 0.72f));
        root.gameObject.name = "PackRoot";

        var panel = UIKit.Box(root, new Vector2(760, 360), Vector2.zero, new Color(0.10f, 0.08f, 0.07f, 0.99f));

        var title = UIKit.Label(panel, "打包", 30, new Color(0.95f, 0.84f, 0.66f), TextAnchor.MiddleCenter);
        UIKit.Pin(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(400, 40), new Vector2(0, 136));

        stageText = UIKit.Label(panel, "", 22, new Color(0.86f, 0.82f, 0.72f), TextAnchor.MiddleCenter);
        UIKit.Pin(stageText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(600, 32), new Vector2(0, 96));

        UIKit.Box(panel, new Vector2(TrackW, 26), new Vector2(0, 40), new Color(0.22f, 0.17f, 0.14f, 1f));
        zone = UIKit.Box(panel, new Vector2(TrackW * ZoneW, 26), new Vector2(0, 40), new Color(0.30f, 0.55f, 0.30f, 1f));
        cursor = UIKit.Box(panel, new Vector2(6, 48), new Vector2(0, 40), new Color(0.98f, 0.96f, 0.90f, 1f));

        for (int i = 0; i < 3; i++)
            dots[i] = UIKit.Box(panel, new Vector2(16, 16), new Vector2(-30 + i * 30, -26), new Color(1, 1, 1, 0.18f)).GetComponent<Image>();

        var hint = UIKit.Label(panel, "空格 卡准　·　洒了要少收钱", 18, new Color(1, 1, 1, 0.65f), TextAnchor.MiddleCenter);
        UIKit.Pin(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(500, 30), new Vector2(0, -92));

        resultText = UIKit.Label(panel, "", 22, new Color(0.95f, 0.84f, 0.66f), TextAnchor.MiddleCenter);
        UIKit.Pin(resultText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(600, 36), new Vector2(0, -140));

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

        for (int i = 0; i < 3; i++) dots[i].color = new Color(1, 1, 1, 0.18f);

        string[] stages = { "扣盖", "压边", "装袋" };

        yield return new WaitForSeconds(0.15f);

        int hits = 0;

        for (int i = 0; i < 3; i++)
        {
            stageText.text = stages[i];

            float zoneCenter = UnityEngine.Random.Range(0.28f, 0.72f);
            zone.anchoredPosition = new Vector2((zoneCenter - 0.5f) * TrackW, 40f);

            float pos = 0f;
            float dir = 1f;
            bool tapped = false;

            while (!tapped)
            {
                pos += dir * 1.2f * Time.deltaTime;
                if (pos > 1f) { pos = 1f; dir = -1f; }
                if (pos < 0f) { pos = 0f; dir = 1f; }

                cursor.anchoredPosition = new Vector2((pos - 0.5f) * TrackW, 40f);

                if (Input.GetKeyDown(KeyCode.Space)) tapped = true;
                yield return null;
            }

            bool hit = Mathf.Abs(pos - zoneCenter) <= ZoneW * 0.5f;
            Audio.Sfx("sfx_page", 0.5f);

            if (hit) { hits++; dots[i].color = new Color(0.48f, 0.82f, 0.42f, 1f); }
            else dots[i].color = new Color(0.85f, 0.42f, 0.32f, 1f);

            yield return new WaitForSeconds(0.18f);
        }

        stageText.text = "";
        resultText.text = hits == 3 ? "封得严实。" : hits == 2 ? "压歪了一点。" : "洒了。";
        yield return new WaitForSeconds(1.1f);

        root.gameObject.SetActive(false);
        open = false;
        if (done != null) done(hits);
    }
}
