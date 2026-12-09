using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 第四章结尾的自动演出。
/// 一碗面 → 一条巷子 → 一座城 → 一个时代，把“民生之食”抬出来。
/// 全自动播放；空格跳过当前一拍；最后一屏按 R 重来。
/// </summary>
public class FinaleUI : MonoBehaviour
{
    RectTransform root;
    CanvasGroup group;
    Image paper;
    Image flash;
    Image glow;
    Image bowl;
    Image rule;
    Text kicker;
    Text body;
    Text cite;
    Text hint;

    readonly List<Image> steam = new List<Image>();
    readonly List<Image> leaves = new List<Image>();

    bool open;
    float tm;
    float steamStrength = 1f;
    float leafStrength = 1f;

    public bool IsOpen => open;

    public void Build(Transform canvas)
    {
        root = UIKit.Full(canvas, new Color(0.035f, 0.028f, 0.024f, 1f));
        root.gameObject.name = "FinaleUI";

        glow = Img(root, SpriteFactory.SoftGlow(), new Vector2(1000, 1000), new Vector2(0, -160), new Color(1f, 0.74f, 0.42f, 0.18f));

        UIKit.Box(root, new Vector2(660, 3), new Vector2(0, -268), new Color(0.72f, 0.52f, 0.28f, 0.55f));
        bowl = Img(root, SpriteFactory.Bowl(), new Vector2(190, 190), new Vector2(0, -186), new Color(1f, 0.94f, 0.82f, 0.95f));

        for (int i = 0; i < 6; i++)
            steam.Add(Img(root, SpriteFactory.SteamPuff(), new Vector2(46, 46), new Vector2(-50f + i * 20f, -110f), new Color(1f, 0.96f, 0.88f, 0f)));

        for (int i = 0; i < 12; i++)
        {
            var leaf = Img(root, SpriteFactory.FallingLeaf(), new Vector2(18, 18),
                new Vector2(Random.Range(-600f, 600f), Random.Range(-320f, 340f)),
                new Color(1f, 0.62f, 0.26f, 0.18f));
            leaf.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            leaves.Add(leaf);
        }

        paper = UIKit.Full(root, new Color(0.95f, 0.94f, 0.91f, 1f)).GetComponent<Image>();
        paper.gameObject.SetActive(false);

        flash = UIKit.Full(root, new Color(1f, 0.95f, 0.82f, 0f)).GetComponent<Image>();

        kicker = UIKit.Label(root, "尾声 · 一碗面", 16, new Color(1f, 0.82f, 0.55f, 0.55f), TextAnchor.MiddleCenter);
        UIKit.Pin(kicker.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(900, 26), new Vector2(0, 300));

        body = UIKit.Label(root, "", 34, new Color(0.97f, 0.93f, 0.85f), TextAnchor.MiddleCenter);
        UIKit.Pin(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1120, 340), new Vector2(0, 60));

        cite = UIKit.Label(root, "", 15, new Color(1f, 1f, 1f, 0.5f), TextAnchor.MiddleCenter);
        UIKit.Pin(cite.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1060, 44), new Vector2(0, -122));

        // 演出正文由 ShowBeat 自己套文本覆盖
        TextOverrides.Ignore(body);
        TextOverrides.Ignore(cite);

        rule = UIKit.Box(root, new Vector2(0, 2), new Vector2(0, -82), new Color(0.72f, 0.30f, 0.24f, 0.9f)).GetComponent<Image>();

        hint = UIKit.Label(root, "空格 跳过 · 自动演出", 15, new Color(1f, 1f, 1f, 0.32f), TextAnchor.MiddleCenter);
        UIKit.Pin(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(700, 26), new Vector2(0, -306));

        group = root.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        root.gameObject.SetActive(false);
    }

    static Image Img(Transform parent, Sprite sp, Vector2 size, Vector2 pos, Color color)
    {
        var rt = UIKit.Box(parent, size, pos, color);
        var img = rt.GetComponent<Image>();
        img.sprite = sp;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    public void Stop()
    {
        StopAllCoroutines();
        open = false;
        if (root != null) root.gameObject.SetActive(false);
        if (group != null) group.alpha = 0f;
    }

    public IEnumerator Play()
    {
        open = true;
        tm = 0f;
        root.gameObject.SetActive(true);
        group.alpha = 0f;
        paper.gameObject.SetActive(false);
        SetAlpha(flash, 0f);
        rule.rectTransform.sizeDelta = new Vector2(0f, 2f);

        yield return StartCoroutine(FadeGroup(0f, 1f, 0.8f));

        for (int i = 0; i < Chapter4.Finale.Length; i++)
        {
            var beat = Chapter4.Finale[i];
            bool last = beat.style == 4;

            yield return StartCoroutine(ShowBeat(beat, last));

            if (last) yield break;

            float t = 0f;
            while (t < beat.hold)
            {
                if (Input.GetKeyDown(KeyCode.Space)) break;
                t += Time.deltaTime;
                yield return null;
            }

            yield return StartCoroutine(HideBeat(beat));
        }
    }

    IEnumerator ShowBeat(Chapter4.FinaleBeat beat, bool last)
    {
        bool policy = beat.style == 3;
        bool montage = beat.style == 1;
        bool slogan = beat.style == 2;

        int fontSize = 34;
        var bodyPos = new Vector2(0, 60);
        var bodyColor = new Color(0.97f, 0.93f, 0.85f);
        var citeColor = new Color(1f, 1f, 1f, 0.5f);

        if (montage)
        {
            fontSize = 76;
            bodyPos = new Vector2(0, 40);
            bodyColor = new Color(1f, 0.87f, 0.60f);
            citeColor = new Color(1f, 0.90f, 0.70f, 0.0f);
        }
        else if (slogan)
        {
            fontSize = 44;
            bodyPos = new Vector2(0, 60);
            bodyColor = new Color(1f, 0.82f, 0.52f);
            citeColor = new Color(1f, 0.90f, 0.70f, 0.58f);
        }
        else if (policy)
        {
            fontSize = 36;
            bodyPos = new Vector2(0, 20);
            bodyColor = new Color(0.10f, 0.09f, 0.08f);
            citeColor = new Color(0.36f, 0.34f, 0.31f, 0.9f);
        }
        else if (last)
        {
            fontSize = 56;
            bodyPos = new Vector2(0, 40);
            bodyColor = new Color(0.98f, 0.91f, 0.74f);
        }

        kicker.text = policy ? "时代之声" : last ? "尾声" : "尾声 · 一碗面";
        kicker.color = policy
            ? new Color(0.45f, 0.20f, 0.16f, 0.6f)
            : new Color(1f, 0.82f, 0.55f, 0.55f);

        body.text = TextOverrides.Apply(beat.text);
        body.fontSize = fontSize;
        body.color = new Color(bodyColor.r, bodyColor.g, bodyColor.b, 0f);
        body.rectTransform.anchoredPosition = bodyPos + new Vector2(0f, -16f);
        body.rectTransform.localScale = Vector3.one;

        cite.text = last ? "" : TextOverrides.Apply(beat.cite);
        cite.color = new Color(citeColor.r, citeColor.g, citeColor.b, 0f);

        rule.color = policy
            ? new Color(0.55f, 0.12f, 0.10f, 0.9f)
            : new Color(0.72f, 0.30f, 0.24f, 0.9f);
        rule.rectTransform.sizeDelta = new Vector2(0f, 2f);
        rule.gameObject.SetActive(!montage);

        hint.text = last ? Chapter4.EndHint : "空格 跳过 · 自动演出";
        hint.color = policy
            ? new Color(0.36f, 0.34f, 0.31f, 0.6f)
            : new Color(1f, 1f, 1f, last ? 0.6f : 0.3f);

        if (policy)
        {
            paper.gameObject.SetActive(true);
            SetAlpha(paper, 0f);
            Audio.PlayAmbience("amb_radio", 0.10f);
            yield return StartCoroutine(FadeImage(paper, 0f, 1f, 0.45f));
        }
        else
        {
            paper.gameObject.SetActive(false);
        }

        steamStrength = policy ? 0f : montage ? 0.15f : 1f;
        leafStrength = policy ? 0f : montage ? 0.35f : 1f;
        SetAlpha(bowl, montage ? 0.25f : last ? 0.55f : 1f);

        if (slogan || policy)
            yield return StartCoroutine(Flash(0.20f, 0.55f));

        Audio.Sfx("sfx_page", policy ? 0.6f : 0.35f);

        if (montage)
        {
            float t = 0f;
            while (t < 0.55f)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.55f);
                var c = body.color; c.a = k; body.color = c;
                float s = Mathf.Lerp(0.92f, 1.04f, k);
                body.rectTransform.localScale = Vector3.one * s;
                body.rectTransform.anchoredPosition = bodyPos + new Vector2(0f, Mathf.Lerp(-18f, 0f, k));
                yield return null;
            }
        }
        else
        {
            yield return StartCoroutine(FadeTextIn(body, bodyPos, 0.55f, 1f));
        }

        yield return StartCoroutine(FadeTextIn(cite, cite.rectTransform.anchoredPosition, 0.4f, citeColor.a));

        if (!montage)
            yield return StartCoroutine(GrowRule(slogan ? 300f : 220f, 0.45f));

        if (last) yield return new WaitForSeconds(0.8f);
    }

    IEnumerator HideBeat(Chapter4.FinaleBeat beat)
    {
        bool policy = beat.style == 3;

        yield return StartCoroutine(FadeTextOut(body, 0.38f));
        yield return StartCoroutine(FadeTextOut(cite, 0.28f));
        yield return StartCoroutine(ShrinkRule(0.26f));

        if (policy)
        {
            yield return StartCoroutine(FadeImage(paper, 1f, 0f, 0.4f));
            paper.gameObject.SetActive(false);
            Audio.StopAmbience();
        }
    }

    void Update()
    {
        if (!open) return;

        float dt = Time.deltaTime;
        tm += dt;

        if (glow != null)
        {
            var c = glow.color;
            c.a = 0.16f + Mathf.Sin(tm * 1.3f) * 0.045f;
            glow.color = c;
        }

        if (bowl != null)
        {
            var rt = bowl.rectTransform;
            rt.anchoredPosition = new Vector2(0f, -186f + Mathf.Sin(tm * 1.15f) * 5f);
        }

        for (int i = 0; i < steam.Count; i++)
        {
            var s = steam[i];
            float p = Mathf.Repeat(tm * 0.26f + i * 0.16f, 1f);
            s.rectTransform.anchoredPosition = new Vector2(
                -50f + i * 20f + Mathf.Sin(tm * 1.2f + i) * 8f,
                -110f + p * 150f);
            s.color = new Color(1f, 0.96f, 0.88f, Mathf.Sin(p * Mathf.PI) * 0.38f * steamStrength);
            float sc = 0.8f + p * 0.7f;
            s.rectTransform.localScale = new Vector3(sc, sc, 1f);
        }

        for (int i = 0; i < leaves.Count; i++)
        {
            var l = leaves[i];
            var rt = l.rectTransform;
            var p = rt.anchoredPosition;
            p.y -= dt * (18f + i * 2.5f);
            p.x += Mathf.Sin(tm * 0.8f + i) * dt * 10f;

            if (p.y < -340f)
            {
                p.y = 340f;
                p.x = Random.Range(-600f, 600f);
            }

            rt.anchoredPosition = p;
            rt.Rotate(0f, 0f, dt * (18f + i * 3f));

            var c = l.color;
            c.a = 0.16f * leafStrength;
            l.color = c;
        }
    }

    static void SetAlpha(Graphic g, float a)
    {
        if (g == null) return;
        var c = g.color;
        c.a = a;
        g.color = c;
    }

    IEnumerator FadeGroup(float from, float to, float dur)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / dur));
            yield return null;
        }
        group.alpha = to;
    }

    IEnumerator FadeImage(Image img, float from, float to, float dur)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            SetAlpha(img, Mathf.Lerp(from, to, Mathf.Clamp01(t / dur)));
            yield return null;
        }
        SetAlpha(img, to);
    }

    IEnumerator FadeTextIn(Text text, Vector2 basePos, float dur, float targetAlpha)
    {
        float t = 0f;
        var c = text.color;
        c.a = 0f;
        text.color = c;
        text.rectTransform.anchoredPosition = basePos + new Vector2(0f, -14f);

        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            c.a = targetAlpha * k;
            text.color = c;
            text.rectTransform.anchoredPosition = Vector2.Lerp(basePos + new Vector2(0f, -14f), basePos, k);
            yield return null;
        }

        c.a = targetAlpha;
        text.color = c;
        text.rectTransform.anchoredPosition = basePos;
    }

    IEnumerator FadeTextOut(Text text, float dur)
    {
        float t = 0f;
        float from = text.color.a;
        var c = text.color;

        while (t < dur)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(from, 0f, Mathf.Clamp01(t / dur));
            text.color = c;
            yield return null;
        }

        c.a = 0f;
        text.color = c;
    }

    IEnumerator GrowRule(float width, float dur)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            rule.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(0f, width, Mathf.Clamp01(t / dur)), 2f);
            yield return null;
        }
        rule.rectTransform.sizeDelta = new Vector2(width, 2f);
    }

    IEnumerator ShrinkRule(float dur)
    {
        float from = rule.rectTransform.sizeDelta.x;
        float t = 0f;

        while (t < dur)
        {
            t += Time.deltaTime;
            rule.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(from, 0f, Mathf.Clamp01(t / dur)), 2f);
            yield return null;
        }

        rule.rectTransform.sizeDelta = new Vector2(0f, 2f);
    }

    IEnumerator Flash(float peak, float dur)
    {
        SetAlpha(flash, 0f);
        float t = 0f;

        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            float a = k < 0.35f ? peak * (k / 0.35f) : peak * (1f - (k - 0.35f) / 0.65f);
            SetAlpha(flash, Mathf.Max(0f, a));
            yield return null;
        }

        SetAlpha(flash, 0f);
    }
}
