using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// Writes a gentle looping tune: soft chord pads, a walking bass and a melody that
/// wanders a pentatonic scale in four-bar phrases (A A' B A).
/// </summary>
public static class MusicGen
{
    readonly record struct Chord(int Root, bool Minor)
    {
        public int[] Tones => new[] { Root, Root + (Minor ? 3 : 4), Root + 7 };
    }

    public static float[] Generate(bool night, int seed)
    {
        var rng = new Random(seed);
        float bpm = night ? 64 : 84;
        float beat = 60f / bpm;
        const int bars = 16;

        // Chords, roots in octave 3.
        Chord[] prog = night
            ? new Chord[]
            {
                new(57, true), new(53, false), new(48, false), new(55, false),
                new(57, true), new(53, false), new(55, false), new(52, true),
                new(53, false), new(48, false), new(55, false), new(57, true),
                new(53, false), new(55, false), new(57, true), new(57, true),
            }
            : new Chord[]
            {
                new(50, false), new(57, false), new(59, true), new(55, false),
                new(50, false), new(55, false), new(57, false), new(50, false),
                new(59, true), new(55, false), new(50, false), new(57, false),
                new(50, false), new(57, false), new(55, false), new(50, false),
            };

        int[] scaleClasses = night ? new[] { 9, 0, 2, 4, 7 } : new[] { 2, 4, 6, 9, 11 };
        int low = night ? 64 : 69, high = night ? 81 : 86;
        var scale = Enumerable.Range(low, high - low + 1).Where(n => scaleClasses.Contains(n % 12)).ToList();

        int total = (int)(bars * 4 * beat * Rate);
        int tail = (int)(3.5f * Rate);
        var buf = new float[total + tail];

        // Pads and bass
        for (int bar = 0; bar < bars; bar++)
        {
            var ch = prog[bar];
            int start = (int)(bar * 4 * beat * Rate);
            int len = (int)(4 * beat * Rate);
            foreach (int tone in ch.Tones) Pad(buf, start, len, Midi(tone + 12), night ? 0.045f : 0.05f);
            Bass(buf, start, Midi(ch.Root - 12), 1.8f * beat, 0.2f);
            if (!night) Bass(buf, start + (int)(2 * beat * Rate), Midi(ch.Root - 12 + 7), 1.2f * beat, 0.12f);
        }

        // Melody
        float[][] dayRhythms =
        {
            new[] { 1f, 1, 1, 1 }, new[] { 1f, 0.5f, 0.5f, 2 }, new[] { 2f, 1, 1 }, new[] { 0.5f, 0.5f, 1, 1, 1 },
            new[] { 1.5f, 0.5f, 2 }, new[] { 1f, 1, 2 }, new[] { 3f, 1 }, new[] { 0.5f, 0.5f, 0.5f, 0.5f, 2 },
        };
        float[][] nightRhythms = { new[] { 2f, 2 }, new[] { 3f, 1 }, new[] { 1f, 1, 2 }, new[] { 4f }, new[] { 2f, 1, 1 } };
        var rhythms = night ? nightRhythms : dayRhythms;

        var phraseA = MakePhrase(rng, rhythms, prog, 0, scale, 0);
        var phraseB = MakePhrase(rng, rhythms, prog, 8, scale, 2);
        var phraseA2 = MakePhrase(rng, rhythms, prog, 4, scale, 0);
        var notes = new List<(float Beat, float Len, int Note)>();
        void AddPhrase(List<(float, float, int)> phrase, int barOffset, bool keepLastBar)
        {
            foreach (var (b, l, n) in phrase)
            {
                if (!keepLastBar && b >= 12) continue;
                notes.Add((b + barOffset * 4, l, n));
            }
        }
        AddPhrase(phraseA, 0, true);
        AddPhrase(phraseA, 4, false);
        // Bar 7 gets a fresh ending so the repeat doesn't sound copied.
        foreach (var (b, l, n) in phraseA2.Where(p => p.Beat >= 12)) notes.Add((b + 16, l, n));
        AddPhrase(phraseB, 8, true);
        AddPhrase(phraseA, 12, false);
        // Resolve home on the last bar.
        int tonic = scale.First(n => n % 12 == (night ? 9 : 2) && n >= low + 5);
        notes.Add((60, 4, tonic));
        notes.Add((61.5f, 2.5f, scale[Math.Max(0, scale.IndexOf(tonic) - 2)]));

        foreach (var (b, l, n) in notes)
        {
            int start = (int)(b * beat * Rate);
            float dur = Math.Max(1.2f, l * beat + 0.8f);
            if (night) Bell(buf, start, Midi(n), dur, 0.15f);
            else Pluck(buf, start, Midi(n), dur, 0.2f, 0.9f);
        }

        // A soft shaker on the off-beats in the daytime.
        if (!night)
        {
            for (int b = 0; b < bars * 4; b++)
                Noise(buf, (b + 0.5f) * beat, 0.06f, 0.035f, 7000, 9000, attack: 0.01f, decay: 50, highpass: true, seed: 200 + b);
        }

        Reverb(buf, night ? 0.38f : 0.28f);

        // Wrap the reverb tail around to the start so the loop is seamless.
        var loop = new float[total];
        Array.Copy(buf, loop, total);
        for (int i = 0; i < tail && i < total; i++) loop[i] += buf[total + i];
        Normalize(loop, 0.7f);
        return loop;
    }

    // Returns 4 bars of (beat within the phrase, length in beats, midi note).
    static List<(float Beat, float Len, int Note)> MakePhrase(Random rng, float[][] rhythms, Chord[] prog, int firstBar, List<int> scale, int lift)
    {
        var list = new List<(float, float, int)>();
        int idx = scale.Count / 2 + lift;
        for (int bar = 0; bar < 4; bar++)
        {
            var chord = prog[firstBar + bar];
            var rhythm = rhythms[rng.Next(rhythms.Length)];
            float t = 0;
            for (int i = 0; i < rhythm.Length; i++)
            {
                if (i == 0)
                {
                    // Land on a chord tone at the start of each bar.
                    var classes = chord.Tones.Select(n => n % 12).ToArray();
                    int best = idx, bestDist = 99;
                    for (int j = 0; j < scale.Count; j++)
                    {
                        if (!classes.Contains(scale[j] % 12)) continue;
                        int d = Math.Abs(j - idx);
                        if (d < bestDist)
                        {
                            bestDist = d;
                            best = j;
                        }
                    }
                    idx = best;
                }
                else
                {
                    double r = rng.NextDouble();
                    int step = r < 0.3 ? 1 : r < 0.6 ? -1 : r < 0.75 ? 2 : r < 0.9 ? -2 : 0;
                    idx = Math.Clamp(idx + step, 1, scale.Count - 2);
                }
                bool rest = i > 0 && rng.NextDouble() < 0.1;
                if (!rest) list.Add((bar * 4 + t, rhythm[i], scale[idx]));
                t += rhythm[i];
            }
        }
        return list;
    }

    static void Pad(float[] buf, int start, int len, float freq, float amp)
    {
        int rel = (int)(0.9f * Rate);
        int atk = (int)(0.6f * Rate);
        double p1 = 0, p2 = 0.25;
        for (int i = 0; i < len + rel; i++)
        {
            int idx = start + i;
            if (idx >= buf.Length) break;
            float env = i < atk ? i / (float)atk : i < len ? 1f : 1f - (i - len) / (float)rel;
            p1 += freq / Rate;
            p2 += freq * 1.003 / Rate;
            float v = (float)(Math.Sin(p1 * Math.Tau) + Math.Sin(p2 * Math.Tau) * 0.7 + Math.Sin(p1 * 2 * Math.Tau) * 0.15);
            buf[idx] += v * amp * env;
        }
    }

    static void Bass(float[] buf, int start, float freq, float dur, float amp)
    {
        int n = (int)(dur * Rate);
        double p = 0;
        for (int i = 0; i < n; i++)
        {
            int idx = start + i;
            if (idx >= buf.Length) break;
            float t = i / (float)Rate;
            float env = (t < 0.01f ? t / 0.01f : 1f) * MathF.Exp(-t * 2.2f) * Math.Min(1f, (n - i) / (0.03f * Rate));
            p += freq / Rate;
            buf[idx] += (float)(Math.Sin(p * Math.Tau) + 0.25 * Math.Sin(p * 2 * Math.Tau)) * amp * env;
        }
    }
}
