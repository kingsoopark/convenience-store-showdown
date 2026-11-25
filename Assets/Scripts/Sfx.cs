using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Procedurally synthesized sound effects (no audio assets needed). Short, punchy, cartoon-y.
/// Play(id, volume, pitch). A small pool of AudioSources lets sounds overlap with their own pitch.
/// </summary>
public static class Sfx
{
    public enum Id
    {
        Scan, Pay, Provoke, Spill, Bill, Select, HitPos, HitMop, HitUmbrella,
        Finisher, Boom, Star, Place, Turn, Wipe, Hum, HitRice, HitNoodle, Crash, HitMilk, Punch, Kick, Dash
    }

    const int SampleRate = 44100;
    const int PoolSize = 12;
    public const float MasterVolume = 0.7f;

    static readonly Dictionary<Id, AudioClip> clips = new Dictionary<Id, AudioClip>();
    static AudioSource[] pool;
    static AudioSource humSource;
    static int next;
    static System.Random rng = new System.Random(12345);

    static void Init()
    {
        if (pool != null && pool[0] != null) return;
        var root = new GameObject("Sfx");
        UnityEngine.Object.DontDestroyOnLoad(root);
        pool = new AudioSource[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            var src = root.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            pool[i] = src;
        }
        humSource = root.AddComponent<AudioSource>();
        humSource.playOnAwake = false;
        humSource.loop = true;
        humSource.spatialBlend = 0f;
        humSource.volume = 0.05f * MasterVolume;
        humSource.clip = Get(Id.Hum);
    }

    public static void StartAmbient()
    {
        Init();
        if (!humSource.isPlaying) humSource.Play();
    }

    public static void Play(Id id, float volume = 1f, float pitch = 1f)
    {
        Init();
        var src = pool[next];
        next = (next + 1) % PoolSize;
        src.pitch = pitch;
        src.volume = Mathf.Clamp01(volume * MasterVolume);
        src.clip = Get(id);
        src.Play();
    }

    static AudioClip Get(Id id)
    {
        if (clips.TryGetValue(id, out var clip) && clip != null) return clip;
        clip = Build(id);
        clips[id] = clip;
        return clip;
    }

    // ---- synthesis helpers ----
    static float Noise() { return (float)(rng.NextDouble() * 2.0 - 1.0); }
    static float Sine(float f, float t) { return Mathf.Sin(2f * Mathf.PI * f * t); }
    static float Square(float f, float t) { return Sine(f, t) >= 0f ? 1f : -1f; }
    static float Env(float t, float attack, float decay)
    {
        float a = attack <= 0f ? 1f : Mathf.Min(1f, t / attack);
        return a * Mathf.Exp(-t / decay);
    }

    static AudioClip Make(string name, float seconds, Func<float, float> f, bool loop = false)
    {
        int n = Mathf.CeilToInt(SampleRate * seconds);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            data[i] = Mathf.Clamp(f(t), -1f, 1f);
        }
        // tiny fade to avoid clicks at the ends
        int fade = Mathf.Min(200, n / 4);
        for (int i = 0; i < fade; i++)
        {
            float k = i / (float)fade;
            data[i] *= k;
            data[n - 1 - i] *= k;
        }
        var clip = AudioClip.Create(name, n, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Build(Id id)
    {
        switch (id)
        {
            case Id.Scan:
                return Make("Scan", 0.08f, t => 0.5f * Square(1800f, t) * Env(t, 0.002f, 0.03f));
            case Id.Pay:
                return Make("Pay", 0.4f, t =>
                {
                    float a = 0.5f * Sine(880f, t) * Env(t, 0.003f, 0.12f);
                    float b = t > 0.09f ? 0.5f * Sine(1320f, t - 0.09f) * Env(t - 0.09f, 0.003f, 0.15f) : 0f;
                    return a + b;
                });
            case Id.Provoke:
                return Make("Provoke", 0.32f, t =>
                {
                    float f = Mathf.Lerp(320f, 170f, t / 0.32f);
                    return (0.35f * Square(f, t) + 0.12f * Noise()) * Env(t, 0.004f, 0.16f);
                });
            case Id.Spill:
                return Make("Spill", 0.28f, t =>
                {
                    float f = Mathf.Lerp(420f, 120f, t / 0.28f);
                    return (0.3f * Sine(f, t) + 0.25f * Noise() * (0.5f + 0.5f * Sine(38f, t))) * Env(t, 0.005f, 0.12f);
                });
            case Id.Bill:
                return Make("Bill", 0.36f, t =>
                {
                    float sweep = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.36f));
                    return 0.35f * Noise() * sweep * sweep;
                });
            case Id.Select:
                return Make("Select", 0.06f, t => 0.45f * Sine(1200f, t) * Env(t, 0.002f, 0.025f));
            case Id.HitPos:
                return Make("HitPos", 0.2f, t =>
                {
                    float click = 0.6f * Noise() * Env(t, 0.001f, 0.012f);
                    float ring = 0.35f * Sine(620f, t) * Env(t, 0.001f, 0.07f) + 0.25f * Sine(1710f, t) * Env(t, 0.001f, 0.05f);
                    return click + ring;
                });
            case Id.HitMop:
                return Make("HitMop", 0.2f, t =>
                {
                    float thump = 0.6f * Sine(Mathf.Lerp(220f, 90f, Mathf.Clamp01(t / 0.12f)), t) * Env(t, 0.002f, 0.06f);
                    float wet = 0.35f * Noise() * Env(t, 0.001f, 0.03f);
                    return thump + wet;
                });
            case Id.HitRice:
                return Make("HitRice", 0.22f, t =>
                {
                    // soft, squishy thud
                    float thud = 0.7f * Sine(Mathf.Lerp(140f, 70f, Mathf.Clamp01(t / 0.15f)), t) * Env(t, 0.002f, 0.07f);
                    float squish = 0.18f * Noise() * Env(t, 0.004f, 0.05f);
                    return thud + squish;
                });
            case Id.Punch:
                return Make("Punch", 0.16f, t =>
                {
                    // a tight fleshy thump with a crack on top
                    float thump = 0.7f * Sine(Mathf.Lerp(190f, 80f, Mathf.Clamp01(t / 0.1f)), t) * Env(t, 0.001f, 0.05f);
                    float crack = 0.35f * Noise() * Env(t, 0.001f, 0.012f);
                    return thump + crack;
                });
            case Id.Kick:
                return Make("Kick", 0.22f, t =>
                {
                    // a whoosh into a heavier thud
                    float whoosh = 0.18f * Noise() * Mathf.Clamp01(t / 0.06f) * Env(t, 0.01f, 0.05f);
                    float tt = t - 0.05f;
                    float thud = tt > 0f ? 0.75f * Sine(Mathf.Lerp(150f, 55f, Mathf.Clamp01(tt / 0.12f)), tt) * Env(tt, 0.001f, 0.07f) : 0f;
                    return whoosh + thud;
                });
            case Id.Dash:
                return Make("Dash", 0.14f, t =>
                {
                    float sweep = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.14f));
                    return 0.2f * Noise() * sweep;
                });
            case Id.HitMilk:
                return Make("HitMilk", 0.2f, t =>
                {
                    // a hollow glass "tonk" with a little slosh
                    float tonk = 0.55f * Sine(Mathf.Lerp(620f, 380f, Mathf.Clamp01(t / 0.12f)), t) * Env(t, 0.001f, 0.05f);
                    float slosh = 0.15f * Noise() * Env(t, 0.01f, 0.06f);
                    return tonk + slosh;
                });
            case Id.HitNoodle:
                return Make("HitNoodle", 0.26f, t =>
                {
                    // hot splash: a wet slap then a fizzing hiss
                    float slap = 0.5f * Sine(Mathf.Lerp(320f, 110f, Mathf.Clamp01(t / 0.1f)), t) * Env(t, 0.002f, 0.04f);
                    float hiss = 0.3f * Noise() * Env(t, 0.004f, 0.09f);
                    return slap + hiss;
                });
            case Id.Crash:
                return Make("Crash", 0.5f, t =>
                {
                    // several things clattering off a shelf in quick succession
                    float v = 0f;
                    float[] at = { 0f, 0.05f, 0.11f, 0.19f, 0.27f };
                    float[] ring = { 1900f, 2400f, 1500f, 2900f, 2100f };
                    for (int i = 0; i < at.Length; i++)
                    {
                        float lt = t - at[i];
                        if (lt < 0f) continue;
                        v += 0.35f * Noise() * Env(lt, 0.001f, 0.025f) + 0.12f * Sine(ring[i], lt) * Env(lt, 0.001f, 0.07f);
                    }
                    return v;
                });
            case Id.HitUmbrella:
                return Make("HitUmbrella", 0.16f, t =>
                {
                    float f = Mathf.Lerp(1100f, 380f, Mathf.Clamp01(t / 0.1f));
                    return 0.45f * Sine(f, t) * Env(t, 0.002f, 0.05f) + 0.3f * Noise() * Env(t, 0.001f, 0.01f);
                });
            case Id.Finisher:
                return Make("Finisher", 0.55f, t =>
                {
                    float[] notes = { 523f, 659f, 784f, 1046f };
                    float v = 0f;
                    for (int i = 0; i < notes.Length; i++)
                    {
                        float lt = t - i * 0.07f;
                        if (lt > 0f) v += 0.3f * Sine(notes[i], lt) * Env(lt, 0.004f, 0.18f);
                    }
                    return v;
                });
            case Id.Boom:
                return Make("Boom", 0.8f, t =>
                {
                    float f = Mathf.Lerp(150f, 38f, Mathf.Clamp01(t / 0.5f));
                    float body = 0.8f * Sine(f, t) * Env(t, 0.003f, 0.28f);
                    float crack = 0.7f * Noise() * Env(t, 0.001f, 0.09f);
                    return Mathf.Clamp(body + crack, -1f, 1f);
                });
            case Id.Star:
                return Make("Star", 0.45f, t =>
                    (0.4f * Sine(1000f, t) + 0.2f * Sine(2000f, t) + 0.1f * Sine(3010f, t)) * Env(t, 0.002f, 0.14f));
            case Id.Place:
                return Make("Place", 0.12f, t => 0.5f * Sine(300f, t) * Env(t, 0.001f, 0.04f) + 0.25f * Noise() * Env(t, 0.001f, 0.012f));
            case Id.Turn:
                return Make("Turn", 0.28f, t =>
                {
                    float sweep = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.28f));
                    return 0.18f * Noise() * sweep;
                });
            case Id.Wipe:
                return Make("Wipe", 0.1f, t => 0.22f * Noise() * Env(t, 0.01f, 0.04f));
            default: // Hum: a quiet 100 Hz fluorescent-light buzz, loops cleanly (integer cycles)
                return Make("Hum", 1f, t => 0.5f * Sine(100f, t) + 0.25f * Sine(200f, t) + 0.1f * Sine(300f, t));
        }
    }
}
