using Highmeadow.Audio.Music;
using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>What there is to hear of the four: Vesna's fiddle by the fountain (a quick one and a slow one), and the small glass chime of a lamp that Ilse lights.</summary>
public static class HeartSounds
{
    /// <summary>How long each of Vesna's tunes takes, in seconds.</summary>
    public const float QuickTime = 9.2f, SlowTime = 12.8f;

    /// <summary>Notes and how many beats each: the quick one goes round in three, and it's for dancing.</summary>
    static readonly (int Note, int Beats)[] Quick =
    {
        (74, 2), (78, 1), (81, 2), (78, 1), (79, 1), (78, 1), (76, 1), (78, 2), (74, 1),
        (74, 2), (78, 1), (81, 2), (83, 1), (81, 1), (79, 1), (78, 1), (76, 3),
        (83, 2), (81, 1), (79, 2), (78, 1), (79, 1), (81, 1), (79, 1), (78, 2), (76, 1),
        (74, 1), (76, 1), (78, 1), (79, 1), (76, 1), (73, 1), (74, 5),
    };
    static readonly (int Note, int Beats)[] Slow =
    {
        (76, 3), (79, 1), (78, 2), (76, 1), (74, 1), (71, 4), (72, 2), (76, 2), (74, 3), (71, 1), (69, 1), (71, 1), (72, 1), (69, 1), (71, 4),
    };

    /// <summary>The second fiddle's part: a third or a sixth under Vesna's quick one all the way, so that it goes with hers, or by itself.</summary>
    static readonly (int Note, int Beats)[] Second =
    {
        (69, 2), (74, 1), (78, 2), (74, 1), (76, 1), (74, 1), (73, 1), (74, 2), (69, 1),
        (69, 2), (74, 1), (78, 2), (79, 1), (78, 1), (76, 1), (74, 1), (73, 3),
        (79, 2), (78, 1), (76, 2), (74, 1), (76, 1), (78, 1), (76, 1), (74, 2), (73, 1),
        (71, 1), (73, 1), (74, 1), (76, 1), (73, 1), (69, 1), (74, 6),
    };

    /// <summary>The second fiddle's tune, over and over.</summary>
    public static float[] SecondFiddle() => MakeLoop(Played(Second, 0.172f, 3, 48 * 0.172f + 0.5f, 0.82f), 0.5f);

    public static void Add(Dictionary<string, float[]> d)
    {
        // Eleven small bells on one hoop: a slap, and all of them at once, and again, and then a long shake.
        var bells = Buffer(1.9f);
        int[] villages = { 79, 81, 83, 86, 88, 91, 93, 95, 98, 100, 103 };
        foreach (var (at, loud) in new[] { (0f, 1f), (0.24f, 0.8f), (0.36f, 0.9f), (0.6f, 1.1f) })
        {
            Synth.Noise(bells, at, 0.05f, 0.24f * loud, 900, 300);
            for (int i = 0; i < 11; i++) Bell(bells, (int)((at + i * 0.007f) * Synth.Rate), Midi(villages[(i * 4) % 11]), 0.55f, 0.055f * loud);
        }
        for (int i = 0; i < 22; i++) Bell(bells, (int)((0.72f + i * 0.026f) * Synth.Rate), Midi(villages[(i * 7) % 11]), 0.5f, 0.05f * (1 - i / 26f));
        Reverb(bells, 0.18f);
        Normalize(bells, 0.5f);
        d["elevenbells"] = bells;
        var small = Buffer(0.7f);
        for (int i = 0; i < 6; i++) Bell(small, (int)(i * 0.035f * Synth.Rate), Midi(villages[(i * 5) % 11]), 0.4f, 0.07f);
        d["bellsjingle"] = small;
        d["fiddle"] = Played(Quick, 0.172f, 3, QuickTime, 0.8f);
        d["fiddleslow"] = Played(Slow, 0.44f, 4, SlowTime, 0.94f);
        var chime = Buffer(1.3f);
        foreach (var (t, note, a) in new[] { (0f, 88, 0.16f), (0.07f, 95, 0.12f), (0.15f, 100, 0.07f) }) Bell(chime, (int)(t * Synth.Rate), Midi(note), 0.9f, a);
        Reverb(chime, 0.22f);
        d["chime"] = chime;
    }

    /// <summary>A tune on one fiddle, with an open string under the first beat of every bar.</summary>
    static float[] Played((int Note, int Beats)[] tune, float beat, int bar, float seconds, float legato)
    {
        var mix = new Mix(seconds);
        var bow = Bowed.Fiddle();
        var rng = new Rng(41);
        int at = 0;
        foreach (var (note, beats) in tune)
        {
            double t = 0.05 + at * beat;
            bow.Play(mix, new Hit(t, beats * beat * legato, note, at % bar == 0 ? 0.86f : 0.66f, 0, 0), ref rng);
            if (at % bar == 0) bow.Play(mix, new Hit(t, beat * 0.9, at / bar % 2 == 0 ? 62 : 69, 0.34f, 0, 0), ref rng);
            at += beats;
        }
        // (From the band's rate down to that of the sounds.)
        var b = Buffer(seconds);
        for (int i = 0; i < b.Length; i++)
        {
            double from = i * (double)Dsp.Rate / Synth.Rate;
            int k = (int)from;
            if (k + 1 >= mix.Length) break;
            float f = (float)(from - k);
            b[i] = (mix.L[k] + mix.R[k]) * 0.5f * (1 - f) + (mix.L[k + 1] + mix.R[k + 1]) * 0.5f * f;
        }
        Reverb(b, 0.16f);
        Normalize(b, 0.5f);
        return b;
    }
}
