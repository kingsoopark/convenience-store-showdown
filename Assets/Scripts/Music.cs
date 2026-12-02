using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Background music, synthesized in code like the sound effects: a calm tune for the store and a driving one for the
/// fight. M turns it on and off. (Placeholder music: real tracks can replace these later.)
/// </summary>
public class Music : MonoBehaviour
{
    public enum Track { Store, Fight }

    const int SampleRate = 22050;
    const float MaxVolume = 0.22f;

    static Music instance;
    static AudioClip storeClip, fightClip;
    AudioSource a, b;          // two sources so the tracks can cross-fade
    AudioSource current;
    Track wanted = Track.Store;
    static bool muted;

    /// <summary>Creates the music player once; it survives scene reloads.</summary>
    public static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("Music");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Music>();
        try { muted = PlayerPrefs.GetInt("p_music_off", 0) == 1; } catch (System.Exception) { }
    }

    public static bool Muted { get { return muted; } }

    public static void ToggleMute()
    {
        muted = !muted;
        try { PlayerPrefs.SetInt("p_music_off", muted ? 1 : 0); PlayerPrefs.Save(); } catch (System.Exception) { }
    }

    public static void Set(Track track)
    {
        Ensure();
        instance.wanted = track;
    }

    void Awake()
    {
        a = Source();
        b = Source();
    }

    AudioSource Source()
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.volume = 0f;
        return s;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.mKey.wasPressedThisFrame) ToggleMute();

        AudioClip want = wanted == Track.Fight ? FightClip() : StoreClip();
        if (current == null || current.clip != want)
        {
            // swap to the other source and fade the old one out
            var next = current == a ? b : a;
            next.clip = want;
            next.volume = 0f;
            next.Play();
            current = next;
        }

        float target = muted ? 0f : MaxVolume;
        var other = current == a ? b : a;
        float dt = Time.unscaledDeltaTime;
        current.volume = Mathf.MoveTowards(current.volume, target, 0.4f * dt);
        other.volume = Mathf.MoveTowards(other.volume, 0f, 0.8f * dt);
        if (other.isPlaying && other.volume <= 0.001f) other.Stop();
    }

    // ------------------------------------------------------------------ the tunes
    static AudioClip StoreClip()
    {
        if (storeClip == null)
        {
            // C major, a gentle 96 BPM shuffle: slow bass, a plucky pentatonic tune
            storeClip = Compose("StoreMusic", 96f, 8,
                bass: new[] { 0, 0, 7, 7, 9, 9, 5, 5 }, bassOct: -2,
                lead: new[] { 12, -1, 16, -1, 19, -1, 16, -1,  17, -1, 14, -1, 12, -1, -1, -1,
                              12, -1, 16, -1, 21, -1, 19, -1,  17, -1, 16, -1, 14, -1, -1, -1 },
                leadStepsPerBar: 16, kick: false, hat: true, leadWave: 0.25f, leadVol: 0.5f);
        }
        return storeClip;
    }

    static AudioClip FightClip()
    {
        if (fightClip == null)
        {
            // A minor, 150 BPM: pumping eighth-note bass, kick and snare, a punchy riff
            fightClip = Compose("FightMusic", 150f, 8,
                bass: new[] { 0, 0, 3, 3, 5, 5, 7, 3 }, bassOct: -2,
                lead: new[] { 12, -1, 12, 15, -1, 12, -1, 10,  12, -1, 12, 17, -1, 15, -1, 12,
                              12, -1, 12, 15, -1, 19, -1, 17,  15, -1, 12, 10, -1, 12, -1, -1 },
                leadStepsPerBar: 16, kick: true, hat: true, leadWave: 0.5f, leadVol: 0.45f, minor: true, fastBass: true);
        }
        return fightClip;
    }

    // A tiny step sequencer: a bass line (one note per bar slot), a lead pattern (16th-note steps, -1 = rest),
    // optional kick/snare/hat. The lead pattern repeats every two bars.
    static AudioClip Compose(string name, float bpm, int bars, int[] bass, int bassOct, int[] lead, int leadStepsPerBar,
                             bool kick, bool hat, float leadWave, float leadVol, bool minor = false, bool fastBass = false)
    {
        float stepLen = 60f / bpm / 4f;                 // one 16th note
        int stepsPerBar = 16;
        int totalSteps = bars * stepsPerBar;
        int total = Mathf.RoundToInt(totalSteps * stepLen * SampleRate);
        var data = new float[total];
        float root = 220f;                              // A3 (the minor tune) / the store tune uses C by an offset below
        float rootShift = minor ? 0f : 3f;              // C is 3 semitones above A
        var rng = new System.Random(5);

        // the lead pattern repeats every two bars (32 steps); the bass note changes every bar
        for (int s = 0; s < totalSteps; s++)
        {
            int bar = s / stepsPerBar;
            int stepInBar = s % stepsPerBar;
            int t0 = Mathf.RoundToInt(s * stepLen * SampleRate);
            int len = Mathf.RoundToInt(stepLen * SampleRate);

            // bass: sustained on the beat (store) or pumping eighths (fight)
            int bassNote = bass[bar % bass.Length];
            bool bassOn = fastBass ? stepInBar % 2 == 0 : stepInBar % 8 == 0;
            if (bassOn)
            {
                float f = Freq(root, rootShift + bassNote + 6f * bassOct);   // bassOct -2 = one octave below the root
                int noteLen = fastBass ? len * 2 : len * 8;
                AddNote(data, t0, noteLen, f, 2, 0.34f, 0.5f);   // triangle bass
            }

            // lead
            int leadIdx = s % (leadStepsPerBar * 2);
            if (leadIdx < lead.Length && lead[leadIdx] >= 0)
            {
                int note = lead[leadIdx];
                // follow the bass chord root by a few semitones so the tune isn't static
                float f = Freq(root, rootShift + note + bassNote);
                AddNote(data, t0, len * 2, f, 1, leadVol * 0.6f, leadWave);
            }

            // drums
            if (kick && (stepInBar % 4 == 0))
            {
                AddKick(data, t0, 0.5f);
            }
            if (kick && (stepInBar == 4 || stepInBar == 12))
            {
                AddNoise(data, t0, Mathf.RoundToInt(0.09f * SampleRate), 0.22f, rng);
            }
            if (hat && (stepInBar % 2 == 1))
            {
                AddNoise(data, t0, Mathf.RoundToInt(0.03f * SampleRate), 0.07f, rng);
            }
        }

        // soft limiter + fade the loop point
        for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(data[i], -0.95f, 0.95f);
        var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float Freq(float baseHz, float semitones) { return baseHz * Mathf.Pow(2f, semitones / 12f); }

    // wave: 0 sine, 1 pulse (duty param), 2 triangle
    static void AddNote(float[] d, int start, int length, float hz, int wave, float vol, float duty)
    {
        float phase = 0f;
        float inc = hz / SampleRate;
        for (int i = 0; i < length && start + i < d.Length; i++)
        {
            phase += inc;
            if (phase >= 1f) phase -= 1f;
            float s;
            if (wave == 2) s = Mathf.Abs(phase * 4f - 2f) - 1f;           // triangle
            else if (wave == 1) s = phase < duty ? 1f : -1f;               // pulse
            else s = Mathf.Sin(phase * 6.2832f);
            float k = (float)i / length;
            float env = Mathf.Min(1f, i / 120f) * Mathf.Pow(1f - k, 1.4f);   // quick attack, decaying tail
            d[start + i] += s * env * vol;
        }
    }

    static void AddKick(float[] d, int start, float vol)
    {
        int len = Mathf.RoundToInt(0.16f * SampleRate);
        float phase = 0f;
        for (int i = 0; i < len && start + i < d.Length; i++)
        {
            float k = (float)i / len;
            float hz = Mathf.Lerp(140f, 42f, Mathf.Min(1f, k * 3f));
            phase += hz / SampleRate;
            d[start + i] += Mathf.Sin(phase * 6.2832f) * Mathf.Pow(1f - k, 2f) * vol;
        }
    }

    static void AddNoise(float[] d, int start, int len, float vol, System.Random rng)
    {
        for (int i = 0; i < len && start + i < d.Length; i++)
        {
            float k = (float)i / len;
            d[start + i] += ((float)rng.NextDouble() * 2f - 1f) * Mathf.Pow(1f - k, 2f) * vol;
        }
    }
}
