using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// The hollow king's sounds (a groan from inside the helm, plate grinding, the great sword), the stings of
/// the boss fight's opening (the VS and the FIGHT), and the music that drives the fight itself.
/// </summary>
public static class BossSounds
{
    static float[] Make(float seconds, Action<float[]> paint)
    {
        var b = Buffer(seconds);
        paint(b);
        return b;
    }

    static void Clank(float[] b, float at, float amp, int seed)
    {
        Band(b, at, 0.05f, amp, 2400, 7000, attack: 0.001f, decay: 60, seed: seed);
        Tone(b, at, 0.35f, 1180, 1150, amp * 0.3f, Wave.Triangle, attack: 0.001f, decay: 14);
        Tone(b, at, 0.3f, 1730, 1700, amp * 0.18f, Wave.Sine, attack: 0.001f, decay: 16);
    }

    public static void Add(Dictionary<string, float[]> d)
    {
        // A deep groan rising out of the helm, and the plate grinding as he moves.
        d["kingwake"] = Make(1.8f, b =>
        {
            Tone(b, 0, 1.6f, 70, 92, 0.34f, Wave.Saw, attack: 0.25f, decay: 1.4f, vibratoHz: 5, vibratoDepth: 2.5f);
            Tone(b, 0, 1.5f, 105, 138, 0.14f, Wave.Saw, attack: 0.3f, decay: 1.6f, vibratoHz: 6, vibratoDepth: 3);
            Noise(b, 0.1f, 1.4f, 0.12f, 600, 300, attack: 0.3f, decay: 1.6f, seed: 1101);
            Clank(b, 0.05f, 0.18f, 1102);
            Clank(b, 0.6f, 0.12f, 1103);
            Reverb(b, 0.25f);
        });
        // Gathering himself to charge: a low growl and the scrape of the sword coming level.
        d["kingbrace"] = Make(1.4f, b =>
        {
            Tone(b, 0, 1.3f, 58, 66, 0.3f, Wave.Saw, attack: 0.15f, decay: 1.3f, vibratoHz: 11, vibratoDepth: 3);
            Band(b, 0.1f, 0.9f, 0.1f, 2500, 6000, attack: 0.3f, decay: 3, seed: 1111);
            Tone(b, 0.1f, 0.9f, 900, 1500, 0.04f, Wave.Saw, attack: 0.3f, decay: 3);
        });
        d["kingdash"] = Make(0.8f, b =>
        {
            Noise(b, 0, 0.6f, 0.4f, 1800, 400, attack: 0.02f, decay: 4, seed: 1121);
            Tone(b, 0, 0.25f, 90, 50, 0.4f, attack: 0.002f, decay: 14);
            Tone(b, 0.2f, 0.2f, 85, 50, 0.3f, attack: 0.002f, decay: 16);
            Tone(b, 0.4f, 0.2f, 80, 50, 0.25f, attack: 0.002f, decay: 16);
        });
        d["kingcrash"] = Make(1.2f, b =>
        {
            Noise(b, 0, 0.5f, 0.5f, 900, 120, attack: 0.001f, decay: 7, seed: 1131);
            Tone(b, 0, 0.6f, 70, 34, 0.55f, attack: 0.001f, decay: 6);
            Clank(b, 0.01f, 0.35f, 1132);
            Clank(b, 0.12f, 0.2f, 1133);
            Band(b, 0.05f, 0.7f, 0.12f, 200, 900, attack: 0.01f, decay: 5, seed: 1134);   // stone falling
        });
        d["swordraise"] = Make(0.5f, b =>
        {
            Band(b, 0, 0.4f, 0.16f, 3000, 8000, attack: 0.05f, decay: 6, seed: 1141);
            Tone(b, 0, 0.4f, 1400, 2200, 0.05f, Wave.Saw, attack: 0.05f, decay: 6);
        });
        d["bigswing"] = Make(0.55f, b =>
        {
            Noise(b, 0, 0.4f, 0.45f, 400, 2600, attack: 0.04f, decay: 8, seed: 1151);
            Noise(b, 0.05f, 0.35f, 0.25f, 2600, 700, attack: 0.02f, decay: 10, seed: 1152);
            Tone(b, 0, 0.3f, 160, 90, 0.15f, Wave.Triangle, attack: 0.02f, decay: 9);
        });
        d["kinghit"] = Make(0.45f, b =>
        {
            Clank(b, 0, 0.3f, 1161);
            Tone(b, 0, 0.2f, 140, 90, 0.25f, attack: 0.001f, decay: 20);
        });
        // He falls: a long groan sinking away, and the plate clattering down.
        d["kingdie"] = Make(2.6f, b =>
        {
            Tone(b, 0, 1.8f, 96, 42, 0.36f, Wave.Saw, attack: 0.05f, decay: 1.3f, vibratoHz: 4, vibratoDepth: 2);
            Tone(b, 0, 1.6f, 144, 60, 0.12f, Wave.Saw, attack: 0.05f, decay: 1.6f, vibratoHz: 5, vibratoDepth: 2);
            Clank(b, 0.55f, 0.3f, 1171);
            Clank(b, 0.85f, 0.25f, 1172);
            Noise(b, 0.85f, 0.6f, 0.4f, 700, 100, attack: 0.001f, decay: 6, seed: 1173);
            Tone(b, 0.85f, 0.5f, 60, 30, 0.45f, attack: 0.001f, decay: 7);
            Clank(b, 1.3f, 0.12f, 1174);
            Clank(b, 1.55f, 0.07f, 1175);
            Reverb(b, 0.3f);
        });

        // The VS: a great drum and a dark brass chord.
        d["vs"] = Make(2f, b =>
        {
            Tone(b, 0, 0.8f, 72, 40, 0.6f, attack: 0.001f, decay: 5);
            Noise(b, 0, 0.3f, 0.35f, 2400, 300, attack: 0.001f, decay: 14, seed: 1181);
            foreach (int n in new[] { 38, 45, 50, 53 })
            {
                Tone(b, 0.02f, 1.8f, Midi(n), Midi(n), 0.08f, Wave.Saw, attack: 0.03f, decay: 1.6f, vibratoHz: 5, vibratoDepth: 0.8f);
                Tone(b, 0.02f, 1.8f, Midi(n) * 1.005f, Midi(n) * 1.005f, 0.05f, Wave.Saw, attack: 0.03f, decay: 1.6f);
            }
            Reverb(b, 0.3f);
        });
        // FIGHT!: two hits and a bright stab going up.
        d["fight"] = Make(1.4f, b =>
        {
            Tone(b, 0, 0.4f, 80, 45, 0.55f, attack: 0.001f, decay: 9);
            Tone(b, 0.14f, 0.5f, 80, 45, 0.55f, attack: 0.001f, decay: 8);
            Noise(b, 0.14f, 0.3f, 0.3f, 3000, 600, attack: 0.001f, decay: 12, seed: 1191);
            foreach (int n in new[] { 62, 65, 69, 74 })
                Tone(b, 0.14f, 1.1f, Midi(n), Midi(n + 2), 0.07f, Wave.Saw, attack: 0.01f, decay: 2.6f);
            Reverb(b, 0.25f);
        });
    }

    /// <summary>
    /// The music of a boss fight, a loop of four bars at 150 beats a minute in D minor: a pounding drum, a
    /// bass running in eighths, brass on the downbeats, and a grim tune over the top.
    /// </summary>
    public static float[] FightLoop()
    {
        const float beat = 0.4f, bar = beat * 4;
        var b = Buffer(bar * 4);
        int[][] chords = { new[] { 50, 53, 57 }, new[] { 46, 50, 53 }, new[] { 48, 52, 55 }, new[] { 45, 49, 52 } };   // Dm Bb C A
        int[] roots = { 38, 34, 36, 33 };
        // The tune, in beats: a fall in the first bar, answered lower, then again higher, ending on the A chord.
        (float at, int note, float len)[] tune =
        {
            (0, 74, 1.5f), (1.5f, 72, 0.5f), (2, 69, 2), (4, 70, 1), (5, 69, 1), (6, 67, 2),
            (8, 74, 1.5f), (9.5f, 72, 0.5f), (10, 77, 2), (12, 76, 1), (13, 73, 1), (14, 69, 2),
        };
        for (int m = 0; m < 4; m++)
        {
            float t0 = m * bar;
            for (int i = 0; i < 4; i++)
            {
                float t = t0 + i * beat;
                Tone(b, t, 0.3f, 95, 42, 0.42f, attack: 0.001f, decay: 16);                                  // kick
                if (i % 2 == 1) Noise(b, t, 0.2f, 0.22f, 2600, 1200, attack: 0.001f, decay: 20, seed: 1200 + m * 4 + i);   // snare
                Noise(b, t + beat / 2, 0.05f, 0.06f, 7000, 6000, attack: 0.001f, decay: 60, highpass: true, seed: 1220 + m * 4 + i);
            }
            Tone(b, t0 + beat * 3.5f, 0.25f, 95, 42, 0.32f, attack: 0.001f, decay: 18);                       // the push into the next bar
            for (int e = 0; e < 8; e++)
            {
                int n = roots[m] + (e % 4 == 3 ? 12 : 0);
                Tone(b, t0 + e * beat / 2, beat / 2, Midi(n), Midi(n), 0.13f, Wave.Saw, attack: 0.004f, decay: 9);
            }
            foreach (int n in chords[m])
            {
                Tone(b, t0, bar * 0.9f, Midi(n), Midi(n), 0.045f, Wave.Saw, attack: 0.02f, decay: 1.6f, vibratoHz: 5, vibratoDepth: 0.6f);
                Tone(b, t0 + beat * 2.5f, beat * 0.4f, Midi(n), Midi(n), 0.035f, Wave.Saw, attack: 0.005f, decay: 10);
            }
            if (m == 3)
                for (int k = 0; k < 4; k++)                                                                       // a tom roll back to the top
                    Tone(b, t0 + beat * 2 + k * beat / 2, 0.2f, 180 - k * 25, 90 - k * 10, 0.22f, attack: 0.001f, decay: 14);
        }
        foreach (var (at, note, len) in tune)
        {
            Tone(b, at * beat, len * beat, Midi(note), Midi(note), 0.06f, Wave.Square, attack: 0.01f, decay: 1.4f, vibratoHz: 6, vibratoDepth: 2);
            Tone(b, at * beat, len * beat, Midi(note - 12), Midi(note - 12), 0.05f, Wave.Triangle, attack: 0.01f, decay: 1.2f);
        }
        return b;
    }
}
