using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// A boss's fall, to listen to: the last blow after which everything's still, the cracks the light comes out of, the
/// burst, three fanfares (the fight's music is in D minor, these come out into D major), and the storybook that comes
/// back out of its ashes, its paper cut through, its ribbon let down, and shut.
/// </summary>
public static class VictorySounds
{
    static float[] Make(float seconds, Action<float[]> paint, float peak = 0.86f)
    {
        var b = Buffer(seconds);
        paint(b);
        Normalize(b, peak);
        return b;
    }

    static int _seed = 7000;

    /// <summary>A horn: two slightly different saws with a soft body under them.</summary>
    static void Horn(float[] b, float at, float dur, int note, float amp)
    {
        float f = Midi(note);
        Tone(b, at, dur, f * 0.992f, f, amp * 0.62f, Wave.Saw, attack: 0.022f, decay: 1.5f / dur, vibratoHz: 5.2f, vibratoDepth: f * 0.0035f);
        Tone(b, at, dur, f * 1.003f, f * 1.003f, amp * 0.40f, Wave.Saw, attack: 0.03f, decay: 1.7f / dur);
        Tone(b, at, dur, f, f, amp * 0.9f, Wave.Triangle, attack: 0.016f, decay: 1.3f / dur);
        Tone(b, at, dur, f / 2, f / 2, amp * 0.45f, attack: 0.016f, decay: 1.3f / dur);
    }

    internal static void Chord(float[] b, float at, float dur, float amp, params int[] notes)
    {
        foreach (int n in notes) Horn(b, at, dur, n, amp);
    }

    internal static void Drum(float[] b, float at, float amp, float to = 44)
    {
        Tone(b, at, 0.55f, to * 2.2f, to, amp, attack: 0.001f, decay: 8);
        Noise(b, at, 0.12f, amp * 0.45f, 1100, 200, attack: 0.001f, decay: 28, seed: ++_seed);
    }

    internal static void Cymbal(float[] b, float at, float amp, float dur) =>
        Noise(b, at, dur, amp, 9500, 5200, attack: 0.002f, decay: 3.4f / dur, highpass: true, seed: ++_seed);

    /// <summary>Voices far off, on "ah".</summary>
    internal static void Choir(float[] b, float at, float dur, float amp, params int[] notes)
    {
        foreach (int n in notes)
            foreach (float off in new[] { 0.996f, 1.005f })
                Tone(b, at, dur, Midi(n) * off, Midi(n) * off, amp, Wave.Triangle, attack: 0.30f, decay: 0.9f / dur, vibratoHz: 4.8f + off, vibratoDepth: Midi(n) * 0.006f);
    }

    internal static void Run(float[] b, float at, float step, float amp, params int[] notes)
    {
        for (int i = 0; i < notes.Length; i++) Bell(b, (int)((at + i * step) * Rate), Midi(notes[i]), 1.2f, amp);
    }

    public static void Add(Dictionary<string, float[]> d)
    {
        // The last blow: a deep hit, the blade ringing on by itself, and a wet brush across paper.
        d["lastblow"] = Make(1.9f, b =>
        {
            Tone(b, 0, 0.9f, 118, 30, 0.95f, attack: 0.001f, decay: 5);
            Noise(b, 0, 0.22f, 0.55f, 3600, 240, attack: 0.001f, decay: 18, seed: 7101);
            foreach (var (f, a) in new[] { (1174.7f, 0.12f), (1760f, 0.10f), (2637f, 0.07f), (3951f, 0.035f) })
                Tone(b, 0.004f, 1.7f, f, f * 0.998f, a, attack: 0.001f, decay: 2.6f, vibratoHz: 3, vibratoDepth: f * 0.0015f);
            Band(b, 0.03f, 0.30f, 0.40f, 420, 2300, attack: 0.02f, decay: 12, seed: 7102);
            Reverb(b, 0.32f);
        });
        // Light breaking out through a crack: glass and stone, and a high note that hangs there.
        d["bosscrack"] = Make(0.9f, b =>
        {
            foreach (var (at, amp) in new[] { (0f, 0.55f), (0.035f, 0.38f), (0.085f, 0.26f), (0.12f, 0.16f) })
                Band(b, at, 0.03f, amp, 1900, 7600, attack: 0.0006f, decay: 110, seed: 7110 + (int)(at * 1000));
            Tone(b, 0, 0.2f, 150, 70, 0.45f, attack: 0.001f, decay: 18);
            Tone(b, 0.01f, 0.8f, 880, 932, 0.10f, attack: 0.02f, decay: 5);
            Tone(b, 0.01f, 0.8f, 1320, 1397, 0.08f, attack: 0.02f, decay: 5.5f);
            Reverb(b, 0.2f);
        });
        // Everything drawn in, for a moment, before it goes.
        d["bossgather"] = Make(0.5f, b =>
        {
            Noise(b, 0, 0.46f, 0.6f, 300, 5200, attack: 0.40f, decay: 1.2f, seed: 7120);
            Tone(b, 0, 0.46f, 160, 620, 0.22f, attack: 0.38f, decay: 1.2f);
        }, 0.6f);
        // And it bursts: a boom, a wave going out over the land, a shower of light coming down.
        d["bossburst"] = Make(3.2f, b =>
        {
            Tone(b, 0, 1.5f, 86, 24, 1.0f, attack: 0.001f, decay: 3.4f);
            Noise(b, 0, 1.1f, 0.75f, 2600, 90, attack: 0.001f, decay: 4.6f, seed: 7131);
            Noise(b, 0.05f, 1.3f, 0.30f, 700, 3600, attack: 0.22f, decay: 3.4f, seed: 7132);
            for (int i = 0; i < 9; i++) Band(b, 0.06f + i * 0.045f, 0.05f, 0.24f - i * 0.018f, 900 + i * 220, 5200, attack: 0.001f, decay: 60, seed: 7140 + i);
            int[] shower = { 98, 93, 90, 86, 95, 90, 86, 81, 93, 86, 81, 78 };
            for (int i = 0; i < shower.Length; i++) Bell(b, (int)((0.22f + i * 0.085f) * Rate), Midi(shower[i]), 1.0f, 0.075f);
            Reverb(b, 0.34f);
        });

        // A good fight won: up to the fifth, and home.
        d["victory1"] = Make(2.4f, b =>
        {
            Drum(b, 0, 0.6f);
            Chord(b, 0, 0.18f, 0.16f, 62, 66);
            Chord(b, 0.16f, 0.18f, 0.16f, 62, 66);
            Chord(b, 0.32f, 0.26f, 0.18f, 66, 69);
            Drum(b, 0.56f, 0.8f);
            Chord(b, 0.56f, 1.5f, 0.17f, 62, 66, 69, 74);
            Cymbal(b, 0.56f, 0.16f, 1.2f);
            Run(b, 0.62f, 0.07f, 0.07f, 74, 78, 81, 86, 90);
            Reverb(b, 0.26f);
        });
        // A great one: the horns answer each other before they come together.
        d["victory2"] = Make(4.4f, b =>
        {
            Drum(b, 0, 0.7f);
            foreach (float at in new[] { 0f, 0.13f, 0.26f }) Chord(b, at, 0.15f, 0.17f, 62, 69);
            Drum(b, 0.42f, 0.9f);
            Chord(b, 0.42f, 0.72f, 0.17f, 62, 66, 69, 74);
            Cymbal(b, 0.42f, 0.18f, 0.9f);
            Chord(b, 1.08f, 0.20f, 0.15f, 67, 71);
            Chord(b, 1.26f, 0.20f, 0.15f, 69, 73);
            Drum(b, 1.44f, 0.7f);
            Chord(b, 1.44f, 0.60f, 0.16f, 59, 67, 71, 74);
            Chord(b, 2.0f, 0.28f, 0.16f, 61, 64, 69, 76);
            for (int i = 0; i < 6; i++) Drum(b, 2.0f + i * 0.05f, 0.22f + i * 0.09f);
            Drum(b, 2.34f, 1.0f);
            Chord(b, 2.34f, 1.9f, 0.17f, 50, 62, 66, 69, 74, 78);
            Cymbal(b, 2.34f, 0.24f, 1.7f);
            Choir(b, 2.30f, 1.9f, 0.05f, 62, 69, 74);
            Run(b, 2.40f, 0.07f, 0.06f, 74, 78, 81, 86, 90, 93);
            Reverb(b, 0.30f);
        });
        // One for the songs. Its first three notes lead up to the letters; then the horns, the choir and the bells, home in D.
        d["victory3"] = Make(8.0f, b =>
        {
            for (int i = 0; i < 9; i++) Drum(b, i * 0.05f, 0.14f + i * 0.07f);
            foreach (float at in new[] { 0f, 0.15f, 0.30f }) Chord(b, at, 0.17f, 0.17f, 62, 69, 74);
            Drum(b, 0.46f, 1.1f);
            Chord(b, 0.46f, 1.05f, 0.17f, 50, 62, 66, 69, 74);
            Cymbal(b, 0.46f, 0.26f, 1.5f);
            Drum(b, 0.92f, 0.55f);
            Chord(b, 1.38f, 0.24f, 0.15f, 66, 69, 74);
            Chord(b, 1.61f, 0.24f, 0.15f, 69, 74, 78);
            Drum(b, 1.84f, 0.95f);
            Chord(b, 1.84f, 0.95f, 0.17f, 46, 62, 65, 70, 77);   // B flat, from the fight's own key
            Choir(b, 1.80f, 1.2f, 0.05f, 58, 65, 70);
            Drum(b, 2.30f, 0.5f);
            Drum(b, 2.76f, 0.95f);
            Chord(b, 2.76f, 0.95f, 0.17f, 48, 60, 64, 67, 76);   // C
            Choir(b, 2.72f, 1.2f, 0.05f, 60, 64, 72);
            for (int i = 0; i < 9; i++) Drum(b, 3.24f + i * 0.05f, 0.16f + i * 0.08f);
            Drum(b, 3.70f, 1.2f, 38);
            Chord(b, 3.70f, 3.4f, 0.17f, 38, 50, 62, 66, 69, 74, 78);   // D, and the sun comes up
            Cymbal(b, 3.70f, 0.30f, 2.6f);
            Choir(b, 3.66f, 3.6f, 0.06f, 62, 66, 69, 74, 81);
            Run(b, 3.80f, 0.08f, 0.06f, 74, 78, 81, 86, 90, 93, 98);
            Drum(b, 4.62f, 0.6f);
            Drum(b, 5.54f, 0.7f);
            Run(b, 5.50f, 0.10f, 0.05f, 86, 81, 90, 86, 93);
            Reverb(b, 0.36f);
        });
        // A letter of gold set down.
        d["letterfall"] = Make(0.6f, b =>
        {
            Tone(b, 0, 0.35f, 130, 52, 0.8f, attack: 0.001f, decay: 13);
            Noise(b, 0, 0.09f, 0.4f, 2600, 400, attack: 0.001f, decay: 34, seed: 7150);
            Tone(b, 0, 0.5f, 1175, 1175, 0.10f, attack: 0.001f, decay: 9);
        }, 0.7f);

        // The book out of its ashes: the fire run backwards, crackling closer and closer, and two notes when it's whole.
        d["bookmend"] = Make(1.8f, b =>
        {
            Noise(b, 0, 0.92f, 0.34f, 240, 2100, attack: 0.80f, decay: 1.3f, seed: 7160);
            var r = new Random(7161);
            for (int i = 0; i < 44; i++)
            {
                float t = 0.88f * MathF.Sqrt((float)r.NextDouble());
                Band(b, t, 0.014f, 0.06f + 0.22f * t * (float)r.NextDouble(), 1400 + r.Next(2600), 7800, attack: 0.0006f, decay: 190, seed: 7162 + i);
            }
            Tone(b, 0.88f, 0.3f, 124, 60, 0.42f, attack: 0.001f, decay: 14);
            Noise(b, 0.88f, 0.12f, 0.24f, 1100, 240, attack: 0.001f, decay: 24, seed: 7210);
            Run(b, 0.90f, 0.10f, 0.08f, 74, 81);
            Reverb(b, 0.18f);
        });
        // Paper cut through with a sword.
        d["papercut"] = Make(0.95f, b =>
        {
            Noise(b, 0, 0.13f, 0.40f, 700, 6400, attack: 0.05f, decay: 14, seed: 7220);
            Band(b, 0.055f, 0.10f, 0.75f, 2600, 9000, attack: 0.002f, decay: 26, seed: 7221);
            for (int i = 0; i < 11; i++) Band(b, 0.10f + i * 0.021f, 0.018f, 0.30f - i * 0.018f, 1500 + i * 130, 6800, attack: 0.001f, decay: 100, seed: 7222 + i);
            Tone(b, 0.055f, 0.8f, 2093, 2089, 0.07f, attack: 0.001f, decay: 5);
            Tone(b, 0.055f, 0.7f, 3136, 3130, 0.04f, attack: 0.001f, decay: 6);
        }, 0.7f);
        // Silk let down: it runs, flaps once and hangs.
        d["ribbon"] = Make(0.7f, b =>
        {
            Band(b, 0, 0.34f, 0.40f, 900, 4200, attack: 0.09f, decay: 7, seed: 7240);
            Band(b, 0.26f, 0.12f, 0.45f, 500, 2400, attack: 0.004f, decay: 26, seed: 7241);
            Tone(b, 0.27f, 0.14f, 190, 110, 0.16f, attack: 0.002f, decay: 24);
        }, 0.5f);
        // The pages fall over one after another, and the cover on top of them.
        d["bookshut"] = Make(1.0f, b =>
        {
            foreach (var (at, loud) in new[] { (0.02f, 0.13f), (0.10f, 0.16f), (0.18f, 0.18f) })
                Noise(b, at, 0.16f, loud, 5200, 1500, attack: 0.05f, decay: 17, seed: 7250 + (int)(at * 100));
            Tone(b, 0.36f, 0.4f, 128, 50, 0.60f, attack: 0.001f, decay: 12);
            Noise(b, 0.36f, 0.16f, 0.36f, 1200, 200, attack: 0.001f, decay: 22, seed: 7260);
            Noise(b, 0.44f, 0.3f, 0.14f, 1500, 300, attack: 0.05f, decay: 9, seed: 7261);
        }, 0.7f);
    }
}
