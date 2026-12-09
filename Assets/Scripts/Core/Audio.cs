using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 音频入口。三条通道：
///   BGM       —— 循环音乐
///   Ambience  —— 环境声（雨、收音机底噪）
///   SFX       —— 一次性音效
///
/// 每条通道都是「先找 Resources/audio/&lt;name&gt;，找不到就用程序合成的顶上」，
/// 所以删掉任何文件都不会哑。
/// </summary>
public static class Audio
{
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    static AudioSource bgm;
    static AudioSource ambience;
    static AudioSource sfx;
    static string currentBgm;
    static string currentAmb;

    public static void Init(MonoBehaviour host)
    {
        if (bgm != null) return;

        bgm = host.gameObject.AddComponent<AudioSource>();
        bgm.loop = true;
        bgm.playOnAwake = false;
        bgm.volume = 0.26f;

        ambience = host.gameObject.AddComponent<AudioSource>();
        ambience.loop = true;
        ambience.playOnAwake = false;
        ambience.volume = 0.30f;

        sfx = host.gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.volume = 0.75f;
    }

    // ---------------- BGM ----------------

    public static void PlayBgm(string name)
    {
        if (bgm == null || currentBgm == name) return;

        var clip = Resources.Load<AudioClip>("audio/" + name);
        if (clip == null) return;

        currentBgm = name;
        bgm.clip = clip;
        bgm.Play();
    }

    public static void StopBgm()
    {
        if (bgm == null) return;
        bgm.Stop();
        currentBgm = null;
    }

    // ---------------- 环境声 ----------------

    public static void PlayAmbience(string name, float volume = 0.30f, float pitch = 1f)
    {
        if (ambience == null) return;

        // 同一段环境声也要能改速度/音高，比如第一章的雪声用半速
        ambience.pitch = pitch;

        if (currentAmb == name)
        {
            ambience.volume = volume;      // 同一段环境声，只调音量（比如从餐厅走进厨房）
            return;
        }

        var clip = Resources.Load<AudioClip>("audio/" + name);
        if (clip == null) clip = SynthLoop(name);

        currentAmb = name;
        ambience.clip = clip;
        ambience.volume = volume;
        ambience.pitch = pitch;
        ambience.Play();
    }

    public static void StopAmbience()
    {
        if (ambience == null) return;
        ambience.Stop();
        currentAmb = null;
    }

    public static void SetAmbienceVolume(float v)
    {
        if (ambience != null && currentAmb != null) ambience.volume = Mathf.Clamp01(v);
    }

    /// <summary>开发期探针：当前环境声 + 播放速度</summary>
    public static string AmbienceDebug =>
        (currentAmb ?? "none") + " @" + (ambience != null ? ambience.pitch.ToString("0.00") : "-");

    // ---------------- 音效 ----------------

    public static void Sfx(string name, float volume = 1f)
    {
        if (sfx == null) return;

        var clip = Load(name);
        if (clip == null) return;

        sfx.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    static AudioClip Load(string name)
    {
        if (cache.TryGetValue(name, out var c)) return c;

        c = Resources.Load<AudioClip>("audio/" + name);
        if (c == null) c = Synth(name);

        cache[name] = c;
        return c;
    }

    // ---------------- 合成兜底 ----------------

    /// <summary>没有素材时的兜底：现场合成一个短音</summary>
    static AudioClip Synth(string kind)
    {
        const int rate = 22050;
        float dur = kind == "sfx_step" ? 0.09f : 0.16f;
        int n = Mathf.CeilToInt(rate * dur);
        var data = new float[n];

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float v;

            switch (kind)
            {
                case "sfx_step":
                    // 脚掌落地：低频闷响 + 一点鞋底摩擦
                    v = Mathf.Sin(t * 92f * Mathf.PI * 2f) * 0.85f
                      + (Random.value * 2f - 1f) * 0.45f;
                    break;
                case "sfx_chop":
                    v = (Random.value * 2f - 1f) * 0.9f;
                    break;
                case "sfx_coin":
                    v = Mathf.Sin(t * 880f * Mathf.PI * 2f) * 0.6f
                      + Mathf.Sin(t * 1320f * Mathf.PI * 2f) * 0.3f;
                    break;
                case "sfx_page":
                    v = (Random.value * 2f - 1f) * 0.5f;
                    break;
                case "sfx_type":
                    v = (Random.value * 2f - 1f) * 0.8f;
                    break;
                default:
                    v = Mathf.Sin(t * 440f * Mathf.PI * 2f);
                    break;
            }

            float decay = kind == "sfx_type" ? 90f
                        : kind == "sfx_step" ? 55f
                        : kind == "sfx_page" ? 14f
                        : kind == "sfx_coin" ? 9f
                        : 30f;

            data[i] = v * Mathf.Exp(-t * decay) * 0.55f;
        }

        var clip = AudioClip.Create(kind, n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>循环环境声的兜底：滤过的噪声</summary>
    static AudioClip SynthLoop(string kind)
    {
        const int rate = 22050;
        const float dur = 2f;
        int n = Mathf.CeilToInt(rate * dur);
        var data = new float[n];

        float lp = 0f;
        float low = 0f;
        float clinkEnv = 0f;
        float clinkPhase = 0f;

        for (int i = 0; i < n; i++)
        {
            float white = Random.value * 2f - 1f;

            if (kind == "amb_radio")
            {
                lp += (white - lp) * 0.55f;
                float crackle = Random.value < 0.0009f ? (Random.value * 2f - 1f) * 0.8f : 0f;
                data[i] = (lp * 0.25f + crackle) * 0.5f;
            }
            else if (kind == "amb_cicada")
            {
                // 蝉：高频脉冲串 + 缓慢起伏
                lp += (white - lp) * 0.45f;
                float pulse = 0.5f + 0.5f * Mathf.Sin(i / (float)rate * Mathf.PI * 2f * 42f);
                float swell = 0.55f + 0.45f * Mathf.Sin(i / (float)n * Mathf.PI * 2f);
                data[i] = lp * pulse * swell * 0.55f;
            }
            else if (kind == "amb_wind")
            {
                // 冬天的风：极低的低通 + 一阵一阵的起伏
                lp += (white - lp) * 0.035f;
                float gust = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(i / (float)n * Mathf.PI * 3f));
                data[i] = lp * gust * 2.2f;
            }
            else if (kind == "amb_crowd")
            {
                // 中频带噪声 ≈ 人声嗡嗡；再叠缓慢起伏和偶尔的碰杯
                lp += (white - lp) * 0.30f;
                low += (white - low) * 0.015f;
                float band = (lp - low) * 2.2f;

                float swell = 0.70f + 0.30f * Mathf.Sin(i / (float)n * Mathf.PI * 4f);

                if (Random.value < 0.00012f) clinkEnv = 0.5f;
                float clink = 0f;
                if (clinkEnv > 0.001f)
                {
                    clinkPhase += 1050f / rate * Mathf.PI * 2f;
                    clink = Mathf.Sin(clinkPhase) * clinkEnv;
                    clinkEnv *= 0.9993f;
                }

                data[i] = (band * swell + clink) * 0.55f;
            }
            else
            {
                lp += (white - lp) * 0.18f;
                float swell = 0.75f + 0.25f * Mathf.Sin(i / (float)n * Mathf.PI * 2f);
                data[i] = lp * swell * 0.9f;
            }
        }

        // 首尾交叉淡化，循环处不炸耳
        int fade = Mathf.Min(2000, n / 8);
        for (int i = 0; i < fade; i++)
        {
            float k = i / (float)fade;
            data[i] = data[i] * k + data[n - fade + i] * (1f - k);
        }

        var clip = AudioClip.Create(kind, n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
