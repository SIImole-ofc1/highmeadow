using Highmeadow.Audio.Music;
using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>The millstones, the wind chimes, a few bars on the piano, and somebody letting themselves down into hot water.</summary>
public static class HomesteadSounds
{
    public static void Add(Dictionary<string, float[]> d)
    {
        // Grain running into the hopper, then stone on stone, twice round.
        var mill = Buffer(1.7f);
        for (int i = 0; i < 26; i++) Synth.Noise(mill, i * 0.018f, 0.03f, 0.07f, 3800, 1800);
        for (int turn = 0; turn < 3; turn++)
        {
            Synth.Noise(mill, 0.4f + turn * 0.4f, 0.42f, 0.34f, 420, 160);
            Synth.Noise(mill, 0.55f + turn * 0.4f, 0.12f, 0.12f, 900, 500);
        }
        Normalize(mill, 0.5f);
        d["mill"] = mill;

        // Five tubes in a row, whichever the wind happens to find.
        var chimes = Buffer(2.6f);
        foreach (var (t, note, a) in new[] { (0f, 86, 0.14f), (0.16f, 91, 0.1f), (0.24f, 88, 0.12f), (0.52f, 95, 0.09f), (0.6f, 86, 0.07f), (0.95f, 93, 0.08f), (1.3f, 88, 0.05f) })
            Bell(chimes, (int)(t * Synth.Rate), Midi(note), 1.2f, a);
        Reverb(chimes, 0.3f);
        Normalize(chimes, 0.42f);
        d["windchimes"] = chimes;

        // The first bars of something slow, with the left hand under it.
        (float At, int Note, float Long, float Loud)[] bars =
        {
            (0, 72, 0.9f, 0.7f), (0.5f, 76, 0.5f, 0.6f), (1, 79, 1.4f, 0.75f), (2, 77, 0.5f, 0.6f), (2.5f, 76, 0.5f, 0.55f), (3, 74, 1.6f, 0.66f), (4, 72, 2.2f, 0.7f),
            (0, 48, 1.8f, 0.5f), (0.5f, 55, 0.5f, 0.36f), (1, 60, 0.9f, 0.36f), (2, 53, 1.8f, 0.5f), (2.5f, 57, 0.5f, 0.36f), (3, 55, 1, 0.45f), (3.5f, 59, 0.5f, 0.34f), (4, 48, 2.2f, 0.5f), (4, 64, 2.2f, 0.4f),
        };
        const float beat = 0.42f, seconds = 3.4f;
        var mix = new Mix(seconds);
        var piano = new Piano();
        var rng = new Rng(7);
        foreach (var (at, note, @long, loud) in bars) piano.Play(mix, new Hit(0.03 + at * beat, @long * beat, note, loud, 0, 0), ref rng);
        var b = Buffer(seconds);
        for (int i = 0; i < b.Length; i++)
        {
            int k = (int)(i * (double)Dsp.Rate / Synth.Rate);
            if (k >= mix.Length) break;
            b[i] = (mix.L[k] + mix.R[k]) * 0.5f;
        }
        Reverb(b, 0.2f);
        Normalize(b, 0.5f);
        d["pianobars"] = b;
    }
}
