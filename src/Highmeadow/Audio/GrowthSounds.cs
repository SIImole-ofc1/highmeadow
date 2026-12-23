using static Highmeadow.Audio.Synth;
using static Highmeadow.Audio.VictorySounds;

namespace Highmeadow.Audio;

/// <summary>
/// A new level, to listen to: a slice of wood let down on a rope and spinning on it, the hot iron, leaves sprouting all
/// round it, and a fanfare for a farmer rather than for a hero: plucked strings, a wooden flute, soft horns, small bells,
/// in G. And the level-up tree: a bough that grows and flowers, and its leaves when another branch is looked at.
/// </summary>
public static class GrowthSounds
{
    static float[] Make(float seconds, Action<float[]> paint, float peak = 0.80f)
    {
        var b = Buffer(seconds);
        paint(b);
        Normalize(b, peak);
        return b;
    }

    /// <summary>A flute of wood: hardly any overtones, and the breath it takes.</summary>
    static void Flute(float[] b, float at, float dur, int note, float amp)
    {
        float f = Midi(note);
        Tone(b, at, dur, f * 0.985f, f, amp, Wave.Sine, attack: 0.03f, decay: 1.1f / dur, vibratoHz: 5.4f, vibratoDepth: f * 0.006f);
        Tone(b, at, dur, f * 2, f * 2, amp * 0.16f, Wave.Sine, attack: 0.03f, decay: 1.8f / dur);
        Band(b, at, Math.Min(dur, 0.16f), amp * 0.30f, f * 1.4f, f * 3.2f, attack: 0.012f, decay: 16, seed: 7400 + note);
    }

    static void Strings(float[] b, float at, float dur, float amp, params int[] notes)
    {
        for (int i = 0; i < notes.Length; i++) Pluck(b, (int)((at + i * 0.012f) * Rate), Midi(notes[i]), dur, amp, 0.75f);
    }

    static void Creak(float[] b, float at, float dur, float amp, int seed)
    {
        // Wood under load: little clicks that come faster and slower.
        var r = new Random(seed);
        for (float t = 0; t < dur; t += 0.012f + 0.02f * (float)r.NextDouble() + 0.03f * t / dur)
            Band(b, at + t, 0.02f, amp * (0.5f + 0.5f * (float)r.NextDouble()) * (1 - 0.6f * t / dur), 380 + 240 * (float)r.NextDouble(), 1500, attack: 0.0008f, decay: 150, seed: seed + (int)(t * 1000));
    }

    static void Rustle(float[] b, float at, float dur, float amp, int seed)
    {
        var r = new Random(seed);
        int n = (int)(dur * 46);
        for (int i = 0; i < n; i++)
            Band(b, at + dur * i / n + 0.012f * (float)r.NextDouble(), 0.05f, amp * (0.35f + 0.65f * (float)r.NextDouble()) * MathF.Sin(MathF.PI * (i + 0.5f) / n), 2600 + 1400 * (float)r.NextDouble(), 8200, attack: 0.004f, decay: 55, seed: seed + i);
    }

    /// <summary>The slice whirling round on its rope: a breath of air for every time its flat side comes by.</summary>
    static void Whirr(float[] b, float from)
    {
        foreach (var (at, amp, high) in new[] { (0.07f, 0.55f, 1500f), (0.23f, 0.45f, 1200f), (0.43f, 0.34f, 950f), (0.76f, 0.20f, 700f) })
            Band(b, from + at - 0.05f, 0.16f, amp, high * 0.35f, high, attack: 0.05f, decay: 22, seed: 7420 + (int)(at * 100));
    }

    public static void Add(Dictionary<string, float[]> d)
    {
        d["slicefall"] = Make(0.5f, b =>
        {
            Band(b, 0, 0.26f, 0.7f, 260, 1500, attack: 0.10f, decay: 7, seed: 7401);
            for (int i = 0; i < 9; i++) Band(b, i * 0.026f, 0.02f, 0.18f, 700, 2600, attack: 0.001f, decay: 120, seed: 7402 + i);   // the rope running over a bough
        }, 0.55f);
        d["slicecatch"] = Make(1.3f, b =>
        {
            Tone(b, 0, 0.22f, 210, 96, 0.55f, Wave.Triangle, attack: 0.001f, decay: 20);
            Band(b, 0, 0.05f, 0.45f, 500, 2400, attack: 0.001f, decay: 70, seed: 7411);
            Creak(b, 0.02f, 0.36f, 0.24f, 7412);
            Whirr(b, 0);
            Creak(b, 0.72f, 0.40f, 0.10f, 7413);
            Reverb(b, 0.14f);
        }, 0.62f);
        // The name of a place: something grows, two strings and a flute; over a village its bells; at the water, drops.
        d["placegrow"] = Make(1.9f, b =>
        {
            Rustle(b, 0, 0.75f, 0.16f, 7510);
            Strings(b, 0.18f, 1.4f, 0.20f, 62);
            Strings(b, 0.34f, 1.4f, 0.20f, 69);
            Strings(b, 0.50f, 1.4f, 0.22f, 74);
            Flute(b, 0.66f, 0.9f, 78, 0.10f);
            Reverb(b, 0.24f);
        }, 0.5f);
        d["placebell"] = Make(2.6f, b =>
        {
            Rustle(b, 0, 0.5f, 0.07f, 7520);
            foreach (var (at, note, amp) in new[] { (0.10f, 67, 0.20f), (0.42f, 74, 0.17f), (0.74f, 71, 0.15f), (1.06f, 79, 0.10f) }) Bell(b, (int)(at * Rate), Midi(note), 1.7f, amp);
            Reverb(b, 0.3f);
        }, 0.5f);
        // A castle or a crypt: a cracked bell a long way down, and something that hums along with it.
        d["placedark"] = Make(3.4f, b =>
        {
            Noise(b, 0, 2.6f, 0.10f, 260, 120, attack: 0.5f, decay: 1.2f, seed: 7560);
            foreach (var (at, note, amp) in new[] { (0.06f, 38, 0.34f), (0.07f, 45, 0.12f), (1.12f, 37, 0.26f), (1.14f, 44, 0.09f) }) Bell(b, (int)(at * Rate), Midi(note), 2.2f, amp);
            Strings(b, 0.20f, 2.6f, 0.16f, 38);
            Strings(b, 0.55f, 2.3f, 0.13f, 44);
            Strings(b, 1.15f, 1.9f, 0.10f, 63);
            Reverb(b, 0.42f);
        }, 0.6f);
        d["placewater"] = Make(2.0f, b =>
        {
            foreach (var (at, note) in new[] { (0.06f, 86), (0.30f, 81), (0.46f, 90), (0.80f, 85) })
                Tone(b, at, 0.16f, Midi(note) * 0.72f, Midi(note), 0.16f, Wave.Sine, attack: 0.003f, decay: 19);
            Strings(b, 0.24f, 1.5f, 0.18f, 62);
            Strings(b, 0.52f, 1.5f, 0.18f, 71);
            Flute(b, 0.72f, 0.9f, 74, 0.09f);
            Reverb(b, 0.32f);
        }, 0.5f);
        d["placeblow"] = Make(1.0f, b =>
        {
            Band(b, 0, 0.85f, 0.5f, 340, 1900, attack: 0.28f, decay: 4.5f, seed: 7530);
            Rustle(b, 0.10f, 0.55f, 0.20f, 7531);
        }, 0.42f);
        d["shopgrew"] = Make(2.2f, b =>
        {
            // The board clicks home, the bell over the shop door swings twice, and a small tune goes up.
            Tone(b, 0, 0.10f, 320, 140, 0.45f, Wave.Triangle, attack: 0.001f, decay: 34);
            foreach (var (at, amp) in new[] { (0.05f, 0.30f), (0.22f, 0.24f), (0.36f, 0.14f) })
            {
                Tone(b, at, 0.7f, 2093, 2089, amp, Wave.Sine, attack: 0.001f, decay: 7);
                Tone(b, at, 0.4f, 5190, 5180, amp * 0.35f, Wave.Sine, attack: 0.001f, decay: 14);
            }
            int i = 0;
            foreach (float note in new[] { 523.25f, 659.25f, 783.99f, 1046.5f })
                Tone(b, 0.28f + 0.11f * i++, 0.9f, note, note, 0.20f, Wave.Triangle, attack: 0.006f, decay: 4.5f);
            Reverb(b, 0.2f);
        }, 0.6f);
        d["musicbox"] = Make(9.6f, b =>
        {
            // The key first, five clicks of it; then a small waltz on a steel comb that runs down at the end.
            for (int k = 0; k < 5; k++)
            {
                Band(b, k * 0.09f, 0.02f, 0.10f, 1800, 5200, attack: 0.0008f, decay: 170, seed: 7480 + k);
                Tone(b, k * 0.09f, 0.03f, 460, 380, 0.05f, Wave.Triangle, attack: 0.001f, decay: 90);
            }
            // (0: a rest.)
            int[] tune = { 79, 83, 86,  88, 0, 86,  84, 83, 81,  83, 0, 79,  76, 79, 84,  83, 0, 81,  78, 81, 86,  79, 0, 0 };
            int[] low = { 55, 60, 57, 55, 60, 55, 62, 55 };
            float t = 0.62f;
            for (int i = 0; i < tune.Length; i++)
            {
                if (i % 3 == 0) Bell(b, (int)(t * Rate), Midi(low[i / 3]), 1.6f, 0.10f);
                else Bell(b, (int)(t * Rate), Midi(low[i / 3] + (i % 3 == 1 ? 16 : 12)), 0.7f, 0.030f);
                if (tune[i] > 0)
                {
                    Bell(b, (int)(t * Rate), Midi(tune[i]), 1.4f, 0.15f);
                    Band(b, t, 0.012f, 0.03f, 3000, 8000, attack: 0.0005f, decay: 260, seed: 7490 + i);
                }
                t += 0.31f + 0.011f * Math.Max(0, i - 15);
            }
            Bell(b, (int)((t - 0.25f) * Rate), Midi(91), 1.6f, 0.07f);
            Reverb(b, 0.22f);
        }, 0.5f);
        d["lens"] = Make(0.6f, b =>
        {
            // Brass tubes sliding out of each other, and a click where they stop.
            Band(b, 0, 0.24f, 0.30f, 900, 3600, attack: 0.05f, decay: 9, seed: 7520);
            Tone(b, 0.24f, 0.05f, 1500, 1100, 0.18f, Wave.Triangle, attack: 0.001f, decay: 60);
            Bell(b, (int)(0.25f * Rate), 2637, 0.3f, 0.05f);
            Reverb(b, 0.12f);
        }, 0.4f);
        d["slicespin"] = Make(1.1f, b =>
        {
            Whirr(b, 0);
            Creak(b, 0.70f, 0.30f, 0.10f, 7414);
            Reverb(b, 0.12f);
        }, 0.5f);
        d["brand"] = Make(1.6f, b =>
        {
            // The iron goes on: a thump, a hiss that dies away, and small crackles in it.
            Tone(b, 0, 0.16f, 150, 60, 0.5f, attack: 0.001f, decay: 22);
            Noise(b, 0, 1.3f, 0.36f, 7800, 4200, attack: 0.004f, decay: 3.6f, highpass: true, seed: 7431);
            Band(b, 0, 0.8f, 0.22f, 1400, 5200, attack: 0.004f, decay: 5, seed: 7432);
            var r = new Random(7433);
            for (int i = 0; i < 22; i++) Band(b, 0.05f + 1.1f * MathF.Pow((float)r.NextDouble(), 1.6f), 0.012f, 0.10f + 0.16f * (float)r.NextDouble(), 1800, 7500, attack: 0.0005f, decay: 260, seed: 7434 + i);
            Reverb(b, 0.12f);
        }, 0.6f);
        d["sprout"] = Make(1.7f, b =>
        {
            Rustle(b, 0, 0.62f, 0.34f, 7450);
            int[] up = { 67, 69, 71, 74, 76, 79, 81, 83, 86, 88, 91, 93, 95, 98 };
            for (int i = 0; i < up.Length; i++)
            {
                Pluck(b, (int)((0.01f + i * 0.036f) * Rate), Midi(up[i]), 0.5f, 0.11f + 0.004f * i, 0.9f);
                if (i % 3 == 1) Bell(b, (int)((0.03f + i * 0.036f) * Rate), Midi(up[i] + 12), 0.8f, 0.030f);
            }
            Reverb(b, 0.30f);
        }, 0.6f);
        d["sliceup"] = Make(0.6f, b =>
        {
            Creak(b, 0, 0.10f, 0.26f, 7461);
            Band(b, 0.08f, 0.34f, 0.5f, 380, 2400, attack: 0.16f, decay: 6, seed: 7462);
            for (int i = 0; i < 12; i++) Band(b, 0.10f + i * 0.021f, 0.018f, 0.15f, 900, 3200, attack: 0.001f, decay: 130, seed: 7463 + i);
        }, 0.5f);

        // One level: three steps up the chord on plucked strings, and the flute comes out on top of the horns.
        d["levelup"] = Make(3.4f, b =>
        {
            Strings(b, 0, 0.5f, 0.20f, 55, 62, 67);
            Strings(b, 0.14f, 0.4f, 0.17f, 59, 67, 71);
            Strings(b, 0.28f, 0.4f, 0.17f, 62, 71, 74);
            Flute(b, 0, 0.14f, 74, 0.13f);
            Flute(b, 0.14f, 0.14f, 79, 0.14f);
            Flute(b, 0.28f, 0.14f, 81, 0.14f);
            Strings(b, 0.44f, 1.8f, 0.20f, 43, 55, 62, 67, 71, 79);
            Chord(b, 0.44f, 1.5f, 0.062f, 55, 62, 67, 71);
            Flute(b, 0.44f, 0.46f, 83, 0.17f);
            Flute(b, 0.92f, 0.13f, 81, 0.13f);
            Flute(b, 1.06f, 1.2f, 86, 0.15f);
            Tone(b, 0.44f, 0.4f, 98, 60, 0.30f, attack: 0.002f, decay: 11);
            Run(b, 0.50f, 0.075f, 0.050f, 79, 83, 86, 91, 95, 98);
            Bell(b, (int)(1.06f * Rate), Midi(98), 1.6f, 0.05f);
            Reverb(b, 0.32f);
        }, 0.84f);
        // Every fifth: the whole village plays.
        d["levelup5"] = Make(5.4f, b =>
        {
            foreach (float at in new[] { 0f, 0.13f, 0.26f }) { Chord(b, at, 0.13f, 0.12f, 55, 62, 67); Strings(b, at, 0.3f, 0.14f, 67, 74); }
            Drum(b, 0, 0.6f);
            Drum(b, 0.42f, 0.9f);
            Chord(b, 0.42f, 0.62f, 0.13f, 55, 59, 62, 67, 71);
            Strings(b, 0.42f, 1.2f, 0.17f, 43, 55, 67, 71, 74);
            Flute(b, 0.42f, 0.30f, 83, 0.14f);
            Flute(b, 0.74f, 0.14f, 81, 0.12f);
            Flute(b, 0.89f, 0.14f, 83, 0.12f);
            Chord(b, 1.04f, 0.42f, 0.13f, 57, 60, 64, 72);
            Strings(b, 1.04f, 0.8f, 0.15f, 48, 60, 67, 72, 76);
            Flute(b, 1.04f, 0.42f, 84, 0.15f);
            Drum(b, 1.04f, 0.6f);
            Chord(b, 1.48f, 0.28f, 0.13f, 57, 62, 66, 74);
            Strings(b, 1.48f, 0.5f, 0.15f, 50, 62, 69, 74, 78);
            Flute(b, 1.48f, 0.28f, 86, 0.15f);
            for (int i = 0; i < 5; i++) Drum(b, 1.54f + i * 0.055f, 0.20f + i * 0.10f);
            Drum(b, 1.84f, 1.0f);
            Chord(b, 1.84f, 2.3f, 0.13f, 43, 55, 62, 67, 71, 79);
            Strings(b, 1.84f, 2.4f, 0.19f, 43, 55, 62, 67, 71, 74, 79);
            Choir(b, 1.80f, 2.4f, 0.040f, 67, 74, 79);
            Cymbal(b, 1.84f, 0.16f, 1.6f);
            Flute(b, 1.84f, 0.9f, 91, 0.13f);
            Run(b, 1.92f, 0.075f, 0.055f, 79, 83, 86, 91, 95, 98, 103);
            foreach (float at in new[] { 2.62f, 2.98f, 3.34f }) Bell(b, (int)(at * Rate), Midi(98 - (int)((at - 2.6f) * 8)), 1.4f, 0.045f);
            Reverb(b, 0.32f);
        }, 0.88f);

        // A perk is learned: the bough stretches, its leaves come out, and it flowers.
        d["perkgrow"] = Make(2.4f, b =>
        {
            Creak(b, 0, 0.34f, 0.16f, 7480);
            Rustle(b, 0.10f, 0.55f, 0.24f, 7490);
            int[] up = { 62, 67, 71, 74, 79, 83 };
            for (int i = 0; i < up.Length; i++) Pluck(b, (int)((0.06f + i * 0.075f) * Rate), Midi(up[i]), 1.0f, 0.17f, 0.8f);
            Strings(b, 0.56f, 1.5f, 0.15f, 55, 67, 74, 79, 86);
            Flute(b, 0.56f, 0.9f, 86, 0.10f);
            foreach (var (at, n) in new[] { (0.58f, 91), (0.68f, 95), (0.80f, 98) }) Bell(b, (int)(at * Rate), Midi(n), 1.4f, 0.05f);
            Reverb(b, 0.30f);
        }, 0.72f);
        d["leafturn"] = Make(0.6f, b => Rustle(b, 0, 0.42f, 0.5f, 7500), 0.42f);

        // Fireworks: the rocket goes up with a thin whistle; it bursts with a soft thud, and crackles as it comes down.
        d["rocket"] = Make(1.0f, b =>
        {
            Noise(b, 0, 0.9f, 0.22f, 900, 4200, attack: 0.05f, decay: 3.2f, highpass: true, seed: 7510);
            Tone(b, 0.05f, 0.8f, 700, 1900, 0.05f, Wave.Sine, decay: 2.4f);
        });
        d["firework"] = Make(1.9f, b =>
        {
            Noise(b, 0, 0.5f, 0.6f, 900, 90, attack: 0.003f, decay: 8, seed: 7520);
            Tone(b, 0, 0.45f, 92, 38, 0.5f, decay: 8);
            var rng = new Random(7521);
            for (int i = 0; i < 26; i++)
            {
                float at = 0.22f + 1.1f * (float)Math.Pow(rng.NextDouble(), 1.3);
                Noise(b, at, 0.03f, 0.16f * (1.3f - at), 5200, 2600, attack: 0.001f, decay: 60, highpass: true, seed: 7530 + i);
            }
            Reverb(b, 0.35f);
        });
    }
}
