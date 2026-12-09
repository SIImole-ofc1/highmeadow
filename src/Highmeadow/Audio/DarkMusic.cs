using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// Composes dark fantasy tracks: a low drone, a hall of choir voices, lute or harp figures,
/// a cello or flute melody, distant drums and bells. Every track has a beginning and an end:
/// it opens softly and fades away at the end, so the music player can leave a quiet gap
/// before the next one. Day tracks are warm and wistful; night tracks are slower and deeper.
/// </summary>
public static class DarkMusic
{
    const int TableSize = 2048;

    static readonly int[][] Modes =
    {
        new[] { 0, 2, 3, 5, 7, 8, 10 }, // aeolian
        new[] { 0, 2, 3, 5, 7, 9, 10 }, // dorian
        new[] { 0, 1, 3, 5, 7, 8, 10 }, // phrygian
        new[] { 0, 2, 3, 5, 7, 8, 11 }, // harmonic minor
    };

    // Chord roots as scale degrees, four chords to a phrase.
    static readonly int[][] Progressions =
    {
        new[] { 0, 5, 2, 6 }, // i VI III VII
        new[] { 0, 3, 5, 4 }, // i iv VI v
        new[] { 0, 6, 5, 6 }, // i VII VI VII
        new[] { 0, 5, 3, 4 }, // i VI iv v
        new[] { 0, 2, 5, 4 }, // i III VI v
        new[] { 0, 3, 0, 4 }, // i iv i v
    };

    public static float[] Compose(bool night, int seed)
    {
        var rng = new Random(seed);
        int[] mode = night
            ? Modes[new[] { 0, 2, 3 }[rng.Next(3)]]
            : Modes[new[] { 0, 1, 1, 3 }[rng.Next(4)]];
        int key = (night ? 38 : 40) + rng.Next(6); // D2..G2 at night, E2..A2 by day
        float bpm = night ? 54 + rng.Next(10) : 68 + rng.Next(14);
        float beat = 60f / bpm, bar = beat * 4;
        var prog = Progressions[rng.Next(Progressions.Length)];
        var progB = Progressions[rng.Next(Progressions.Length)];

        // Intro 4 bars, A 8, B 8, A' 8, outro 4.
        const int intro = 4, partA = 8, partB = 8, partA2 = 8, outro = 4;
        int bars = intro + partA + partB + partA2 + outro;
        int length = (int)((bars * bar + 6) * Rate);
        var buf = new float[length];

        int Note(int degree, int octave)
        {
            int d = ((degree % 7) + 7) % 7;
            int o = (int)Math.Floor(degree / 7.0);
            return key + 12 * (octave + o) + mode[d];
        }
        int[] Triad(int degree, int octave) => new[] { Note(degree, octave), Note(degree + 2, octave), Note(degree + 4, octave) };
        int ChordAt(int b) => b < intro + partA || b >= intro + partA + partB ? prog[b % 4] : progB[b % 4];
        int At(float bars0) => (int)(bars0 * bar * Rate);

        // Instruments, as one-cycle wave tables.
        var choir = VowelTable(night ? new[] { 500f, 850f, 2400f } : new[] { 700f, 1100f, 2500f }, Midi(key + 24));
        var cello = HarmonicTable(16, h => 1f / MathF.Pow(h, 1.25f) * (h % 2 == 0 ? 0.8f : 1f));
        var flute = HarmonicTable(4, h => h == 1 ? 1f : h == 2 ? 0.2f : h == 3 ? 0.08f : 0.03f);
        var drone = HarmonicTable(10, h => 1f / MathF.Pow(h, 1.6f));

        // The drone holds the root and fifth through the whole track, breathing slowly.
        PlayTable(buf, 0, length - (int)(2 * Rate), Midi(key), 0.11f, drone, 3f, 6f, 0.13f, 0.002f, 0);
        PlayTable(buf, 0, length - (int)(2 * Rate), Midi(key + 7), 0.06f, drone, 4f, 6f, 0.09f, 0.002f, 0.31f);

        // Choir on every chord, one bar each (two bars in the intro and outro).
        for (int b = 0; b < bars; b++)
        {
            bool slow = b < intro || b >= bars - outro;
            if (slow && b % 2 == 1) continue;
            int len = At(slow ? 2 : 1);
            float amp = (night ? 0.035f : 0.03f) * (b < intro ? 0.7f : 1f);
            foreach (int n in Triad(ChordAt(b), 2))
            {
                PlayTable(buf, At(b), len, Midi(n), amp, choir, 0.9f, 1.4f, 4.8f, 0.004f, rng.NextSingle());
                PlayTable(buf, At(b), len, Midi(n) * 1.004f, amp * 0.6f, choir, 1.1f, 1.4f, 5.3f, 0.004f, rng.NextSingle());
            }
            // A low cello holds the bass note in the B part.
            if (!slow && b >= intro + partA && b < intro + partA + partB)
                PlayTable(buf, At(b), At(1), Midi(Note(ChordAt(b), 1)), 0.06f, cello, 0.25f, 0.6f, 5f, 0.003f, 0);
        }

        // Plucked figures: a lute by day, a harp at night.
        int[] pattern = night ? new[] { 0, 2, 1, 2 } : new[] { 0, 1, 2, 1, 3, 1, 2, 1 };
        int stepsPerBar = pattern.Length;
        for (int b = intro; b < bars - 2; b++)
        {
            if (night && b >= intro + partA && b < intro + partA + partB && b % 2 == 1) continue;
            var tri = Triad(ChordAt(b), 3);
            var tones = new[] { tri[0] - 12, tri[0], tri[1], tri[2], tri[0] + 12 };
            for (int i = 0; i < stepsPerBar; i++)
            {
                if (rng.NextDouble() < 0.08) continue;
                float t = b + i / (float)stepsPerBar;
                int n = tones[Math.Min(tones.Length - 1, pattern[i] + (i == 0 ? 0 : 1))];
                float amp = (i == 0 ? 0.13f : 0.09f) * (b >= bars - outro ? 0.6f : 1f);
                Pluck(buf, At(t), Midi(n), night ? 2.4f : 1.4f, amp, night ? 0.55f : 0.85f);
            }
        }

        // The melody: a flute (day) or cello (night) in A, and the other voice answering in B.
        var phraseA = Melody(rng, prog, mode, key, night ? 3 : 4, night);
        var phraseB = Melody(rng, progB, mode, key, night ? 4 : 4, night);
        void PlayPhrase(List<(float Beat, float Len, int Note)> phrase, int startBar, int barsLong, bool useCello, float gain)
        {
            foreach (var (bt, ln, n) in phrase)
            {
                float barPos = startBar + bt / 4f;
                if (barPos >= startBar + barsLong) continue;
                int len = (int)(ln * beat * Rate);
                if (useCello) PlayTable(buf, At(barPos), len, Midi(n - 12), 0.12f * gain, cello, 0.12f, 0.5f, 5.5f, 0.006f, 0);
                else
                {
                    PlayTable(buf, At(barPos), len, Midi(n), 0.11f * gain, flute, 0.08f, 0.4f, 5f, 0.005f, 0);
                    Noise(buf, barPos * bar, 0.12f, 0.02f * gain, 4000, 3000, attack: 0.03f, decay: 18, highpass: true, seed: n);
                }
            }
        }
        PlayPhrase(phraseA, intro, 4, night, 1f);
        PlayPhrase(phraseA, intro + 4, 4, night, 1f);
        PlayPhrase(phraseB, intro + partA, 4, !night, 1f);
        PlayPhrase(phraseB, intro + partA + 4, 4, !night, 1.05f);
        PlayPhrase(phraseA, intro + partA + partB, 4, night, 1f);
        PlayPhrase(phraseA, intro + partA + partB + 4, 4, !night, 0.9f);

        // Distant drums: a heartbeat at night, a marching pulse by day, only in the middle parts.
        for (int b = intro + partA; b < bars - outro; b++)
        {
            bool middle = b < intro + partA + partB;
            float gain = middle ? 1f : 0.6f;
            Drum(buf, b * bar, 0.32f * gain);
            if (night) Drum(buf, b * bar + beat * 0.45f, 0.18f * gain);
            else
            {
                Drum(buf, b * bar + beat * 2, 0.22f * gain);
                if (b % 2 == 1) Drum(buf, b * bar + beat * 3.5f, 0.14f * gain);
            }
        }

        // A deep bell tolls at the start of the parts.
        foreach (int b in new[] { 0, intro, intro + partA, intro + partA + partB, bars - outro })
            Bell(buf, At(b), Midi(Note(0, night ? 3 : 4)), 4f, night ? 0.16f : 0.1f);

        Reverb(buf, night ? 0.5f : 0.42f, 0.82f);

        // Soft start, and a long fade at the end so the track settles into silence.
        int fadeIn = (int)(2.5f * Rate), fadeOut = (int)(10f * Rate);
        for (int i = 0; i < fadeIn && i < buf.Length; i++) buf[i] *= i / (float)fadeIn;
        for (int i = 0; i < fadeOut && i < buf.Length; i++)
        {
            float k = i / (float)fadeOut;
            buf[buf.Length - 1 - i] *= k * k;
        }
        Normalize(buf, 0.72f);
        return buf;
    }

    /// <summary>Four bars of melody: slow notes on chord tones, stepping between them.</summary>
    static List<(float Beat, float Len, int Note)> Melody(Random rng, int[] prog, int[] mode, int key, int octave, bool night)
    {
        float[][] rhythms = night
            ? new[] { new[] { 4f }, new[] { 3f, 1 }, new[] { 2f, 2 }, new[] { 2f, 1, 1 } }
            : new[] { new[] { 2f, 2 }, new[] { 1.5f, 0.5f, 2 }, new[] { 1f, 1, 2 }, new[] { 3f, 1 }, new[] { 2f, 1, 1 } };
        var list = new List<(float, float, int)>();
        int degree = 4 + rng.Next(3);
        for (int bar = 0; bar < 4; bar++)
        {
            int root = prog[bar];
            var r = rhythms[rng.Next(rhythms.Length)];
            if (bar == 3) r = new[] { 4f };
            float t = 0;
            for (int i = 0; i < r.Length; i++)
            {
                if (i == 0)
                {
                    // Land on the nearest chord tone.
                    int best = degree, bestDist = 99;
                    foreach (int ct in new[] { root, root + 2, root + 4, root + 7, root + 9, root + 11 })
                    {
                        int dist = Math.Abs(ct - degree);
                        if (dist < bestDist) { bestDist = dist; best = ct; }
                    }
                    degree = best;
                }
                else
                {
                    double x = rng.NextDouble();
                    degree += x < 0.35 ? -1 : x < 0.65 ? 1 : x < 0.78 ? -2 : x < 0.9 ? 2 : 0;
                }
                degree = Math.Clamp(degree, 0, 11);
                int d = ((degree % 7) + 7) % 7, o = degree / 7;
                list.Add((bar * 4 + t, r[i] * 0.95f, key + 12 * (octave + o - 2) + 24 + mode[d] - 24));
                t += r[i];
            }
        }
        return list;
    }

    static float[] HarmonicTable(int harmonics, Func<int, float> amp)
    {
        var t = new float[TableSize];
        for (int h = 1; h <= harmonics; h++)
        {
            float a = amp(h);
            for (int i = 0; i < TableSize; i++) t[i] += a * MathF.Sin(i / (float)TableSize * MathF.Tau * h);
        }
        Normalize(t, 1f);
        return t;
    }

    /// <summary>A sung vowel: harmonics are louder near the formant frequencies.</summary>
    static float[] VowelTable(float[] formants, float baseFreq)
    {
        return HarmonicTable(14, h =>
        {
            float f = baseFreq * h, a = 0.05f / h;
            foreach (float fm in formants)
            {
                float d = (f - fm) / (fm * 0.25f);
                a += MathF.Exp(-d * d) / MathF.Sqrt(h);
            }
            return a;
        });
    }

    /// <summary>Plays a wave table with a slow attack and release and a little vibrato.</summary>
    static void PlayTable(float[] buf, int start, int len, float freq, float amp, float[] table, float attack, float release,
        float vibratoHz, float vibratoDepth, float phase0)
    {
        int atk = Math.Max(1, (int)(attack * Rate)), rel = Math.Max(1, (int)(release * Rate));
        double phase = phase0;
        float swellHz = 0.15f + (start % 97) / 970f;
        for (int i = 0; i < len + rel; i++)
        {
            int idx = start + i;
            if (idx >= buf.Length) break;
            if (idx < 0) continue;
            float t = i / (float)Rate;
            float env = i < atk ? i / (float)atk : i < len ? 1f : 1f - (i - len) / (float)rel;
            env *= 0.9f + 0.1f * MathF.Sin(t * swellHz * MathF.Tau);
            float f = freq * (1 + vibratoDepth * MathF.Sin(t * vibratoHz * MathF.Tau) * Math.Min(1, t * 1.5f));
            phase += f / Rate;
            double p = (phase - Math.Floor(phase)) * TableSize;
            int i0 = (int)p;
            float frac = (float)(p - i0);
            float v = table[i0] + (table[(i0 + 1) % TableSize] - table[i0]) * frac;
            buf[idx] += v * amp * env;
        }
    }

    static void Drum(float[] buf, float at, float amp)
    {
        Tone(buf, at, 0.6f, 95, 42, amp, attack: 0.002f, decay: 6);
        Noise(buf, at, 0.12f, amp * 0.6f, 400, 150, decay: 30, seed: (int)(at * 100));
    }
}
