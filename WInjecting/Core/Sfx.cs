using System.Reflection;
using UnityEngine;
using WInjecting.Stuff;

namespace WInjecting.Core;

internal enum Snd { Click, On, Off, Tab, Hover, Open, Close, Tick, Done }

internal static class Sfx
{
    private const int Rate = 44100;
    private static readonly AudioClip?[] clips = new AudioClip?[9];
    private static AudioSource? main, ticks;
    private static readonly MethodInfo? setData = typeof(AudioClip).GetMethod("SetData", new[] { typeof(float[]), typeof(int) });
    private static int built;
    private static float lastHover, lastTick;

    public static void Attach(GameObject host)
    {
        if (main != null) return;
        main = Make(host);
        ticks = Make(host);
    }

    private static AudioSource Make(GameObject host)
    {
        AudioSource s = host.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.bypassEffects = true;
        s.bypassListenerEffects = true;
        s.bypassReverbZones = true;
        return s;
    }

    public static float BuildNext()
    {
        if (built < clips.Length)
        {
            clips[built] = Build((Snd)built);
            built++;
        }
        return built / (float)clips.Length;
    }

    public static void Play(Snd s)
    {
        if (!Cfg.SoundsEnabled.Value || main == null) return;

        float now = Time.unscaledTime;
        if (s == Snd.Hover)
        {
            if (now - lastHover < 0.06f) return;
            lastHover = now;
        }

        AudioClip? c = clips[(int)s];
        if (c == null) return;
        main.PlayOneShot(c, Cfg.SoundVolume.Value);
    }

    public static void Tick(float frac)
    {
        if (!Cfg.SoundsEnabled.Value || ticks == null) return;

        float now = Time.unscaledTime;
        if (now - lastTick < 0.05f) return;
        lastTick = now;

        AudioClip? c = clips[(int)Snd.Tick];
        if (c == null) return;
        ticks.pitch = Mathf.Lerp(0.75f, 1.5f, Mathf.Clamp01(frac));
        ticks.PlayOneShot(c, Cfg.SoundVolume.Value);
    }

    private static AudioClip Build(Snd s)
    {
        switch (s)
        {
            case Snd.On: return Clip("on", Tone(0.13f, 520f, 820f, 0.006f, 22f, 0.34f, 0.35f));
            case Snd.Off: return Clip("off", Tone(0.12f, 760f, 480f, 0.006f, 24f, 0.3f, 0.25f));
            case Snd.Tab: return Clip("tab", Tone(0.07f, 1250f, 1250f, 0.002f, 45f, 0.26f, 0.2f));
            case Snd.Hover: return Clip("hover", Tone(0.025f, 2400f, 2400f, 0.002f, 90f, 0.1f, 0f));
            case Snd.Open: return Clip("open", Tone(0.2f, 330f, 660f, 0.03f, 12f, 0.3f, 0.3f));
            case Snd.Close: return Clip("close", Tone(0.16f, 640f, 320f, 0.01f, 16f, 0.28f, 0.25f));
            case Snd.Tick: return Clip("tick", Tone(0.018f, 1800f, 1800f, 0.001f, 140f, 0.16f, 0f));
            case Snd.Done:
            {
                float[] a = Tone(0.2f, 660f, 660f, 0.006f, 14f, 0.28f, 0.3f);
                float[] b = Tone(0.26f, 990f, 990f, 0.006f, 12f, 0.26f, 0.3f);
                int offset = (int)(0.09f * Rate);
                float[] mix = new float[offset + b.Length];
                for (int i = 0; i < a.Length; i++) mix[i] += a[i];
                for (int i = 0; i < b.Length; i++) mix[offset + i] += b[i];
                return Clip("done", mix);
            }
            default: return Clip("click", Tone(0.06f, 1500f, 1100f, 0.002f, 55f, 0.32f, 0.3f));
        }
    }

    private static AudioClip Clip(string name, float[] data)
    {
        AudioClip c = AudioClip.Create("winj_" + name, data.Length, 1, Rate, false);

        setData?.Invoke(c, new object[] { data, 0 });
        return c;
    }

    private static float[] Tone(float duration, float f0, float f1, float attack, float decay, float gain, float octave)
    {
        int n = (int)(duration * Rate);
        float[] d = new float[n];
        double phase = 0.0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float k = t / duration;
            float f = Mathf.Lerp(f0, f1, k * k * (3f - 2f * k));
            phase += 2.0 * Math.PI * f / Rate;

            float p = (float)(phase % (2.0 * Math.PI));
            float env = Mathf.Min(1f, t / attack) * Mathf.Exp(-t * decay);
            float tail = Mathf.Clamp01((duration - t) / 0.008f);
            d[i] = (Mathf.Sin(p) + octave * Mathf.Sin(p * 2f)) * env * tail * gain;
        }
        return d;
    }
}
