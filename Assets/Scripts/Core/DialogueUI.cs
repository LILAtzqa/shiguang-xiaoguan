using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>底部对话框 + 打字机效果。空格继续 / 跳过打字。</summary>
public class DialogueUI : MonoBehaviour
{
    const float CharInterval = 0.03f;

    RectTransform root;
    Text whoText;
    Text bodyText;
    bool playing;
    bool advance;

    public bool IsPlaying => playing;

    public void Build(Transform canvas)
    {
        root = UIKit.Box(canvas, new Vector2(1180, 180), new Vector2(0, -236), new Color(0.07f, 0.055f, 0.045f, 0.94f));
        root.gameObject.name = "Dialogue";

        whoText = UIKit.Label(root, "", 20, new Color(0.95f, 0.64f, 0.30f), TextAnchor.UpperLeft);
        UIKit.Pin(whoText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(600, 26), new Vector2(34, -16));

        bodyText = UIKit.Label(root, "", 20, new Color(0.96f, 0.93f, 0.86f), TextAnchor.UpperLeft);
        UIKit.Stretch(bodyText.rectTransform, 34, 34, 34, 52);

        // 这两处的文字在 Play 里统一套文本覆盖，避免打字机过程中被逐帧二次替换
        TextOverrides.Ignore(whoText);
        TextOverrides.Ignore(bodyText);

        var hint = UIKit.Label(root, "空格 ▸", 14, new Color(1, 1, 1, 0.45f), TextAnchor.LowerRight);
        UIKit.Pin(hint.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(160, 24), new Vector2(-30, 12));

        root.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!playing) return;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            advance = true;
    }

    public void Stop()
    {
        StopAllCoroutines();
        playing = false;
        advance = false;
        if (root != null) root.gameObject.SetActive(false);
    }

    public IEnumerator Play(Line[] lines)
    {
        if (lines == null || lines.Length == 0) yield break;

        playing = true;
        root.gameObject.SetActive(true);

        foreach (var line in lines)
        {
            string shownWho = TextOverrides.Apply(line.who);
            whoText.text = string.IsNullOrEmpty(shownWho) ? "　" : shownWho;
            bodyText.text = "";
            advance = false;

            string full = TextOverrides.Apply(line.text ?? "");
            float acc = 0f;
            int shown = 0;

            while (shown < full.Length)
            {
                acc += Time.deltaTime;
                while (acc >= CharInterval && shown < full.Length)
                {
                    acc -= CharInterval;
                    shown++;
                    if (shown % 3 == 0) Audio.Sfx("sfx_type", 0.14f);
                }
                bodyText.text = full.Substring(0, shown);

                if (advance)
                {
                    bodyText.text = full;
                    shown = full.Length;
                    break;
                }
                yield return null;
            }

            advance = false;
            while (!advance) yield return null;
        }

        root.gameObject.SetActive(false);
        playing = false;
    }
}
