using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// What friendship sounds like: a heart won, a chapter opening like the lid of a music box, a present being unwrapped,
/// and the things friends give (Ysolde's hand bell, a pot of dough).
/// </summary>
public static class FriendSounds
{
    static float[] Make(float seconds, Action<float[]> paint)
    {
        var b = Buffer(seconds);
        paint(b);
        return b;
    }

    static int At(float seconds) => (int)(seconds * Rate);

    public static void Add(Dictionary<string, float[]> d)
    {
        // Two soft beats, and three warm notes going up out of them.
        d["heartup"] = Make(1.5f, b =>
        {
            Tone(b, 0, 0.12f, 92, 54, 0.42f, attack: 0.006f, decay: 22);
            Tone(b, 0.17f, 0.14f, 84, 48, 0.36f, attack: 0.006f, decay: 20);
            foreach (var (t, note, a) in new[] { (0.10f, 67, 0.15f), (0.22f, 72, 0.16f), (0.34f, 76, 0.17f), (0.34f, 60, 0.08f) })
            {
                Bell(b, At(t), Midi(note), 1.0f, a);
                Pluck(b, At(t), Midi(note - 12), 0.7f, a * 1.3f, 0.5f);
            }
            Reverb(b, 0.16f);
        });
        // A music box playing the first line of something, slowing down as it goes.
        d["chapter"] = Make(3.4f, b =>
        {
            int[] tune = { 72, 76, 79, 83, 81, 79, 76, 79 };
            float t = 0.05f;
            for (int i = 0; i < tune.Length; i++)
            {
                Bell(b, At(t), Midi(tune[i]), 1.3f, 0.13f);
                Tone(b, t, 0.02f, 3200, 2600, 0.03f, decay: 120);   // the comb's tick
                if (i % 2 == 0) Pluck(b, At(t), Midi(tune[i] - 24), 1.4f, 0.16f, 0.35f);
                t += 0.2f + i * 0.018f;
            }
            Bell(b, At(t + 0.05f), Midi(84), 1.6f, 0.12f);
            Pluck(b, At(t + 0.05f), Midi(48), 1.6f, 0.17f, 0.35f);
            Reverb(b, 0.24f);
        });
        // An old camera: the shutter goes over and back, and a puff of the flash pan with it.
        d["shutter"] = Make(0.9f, b =>
        {
            foreach (var (t, a) in new[] { (0f, 0.30f), (0.085f, 0.24f) })
            {
                Noise(b, t, 0.03f, a, 3800, 1400, decay: 70, seed: 1750 + (int)(t * 100));
                Tone(b, t, 0.03f, 420, 210, a * 0.9f, decay: 60);
            }
            Band(b, 0.02f, 0.5f, 0.12f, 500, 3600, attack: 0.02f, decay: 7, seed: 1761);
            Tone(b, 0.30f, 0.4f, 2400, 3300, 0.018f, Wave.Triangle, attack: 0.1f, decay: 5);
        });
        // Paper pulled open, and the ribbon off.
        d["unwrap"] = Make(0.7f, b =>
        {
            foreach (var (t, len, a, lo, hi) in new[] { (0f, 0.10f, 0.20f, 1600f, 6500f), (0.13f, 0.07f, 0.16f, 2200f, 7600f), (0.22f, 0.16f, 0.24f, 1300f, 6000f), (0.42f, 0.09f, 0.12f, 2000f, 7000f) })
                Band(b, t, len, a, lo, hi, attack: 0.012f, decay: 14, seed: 1700 + (int)(t * 100));
            Tone(b, 0.24f, 0.2f, 700, 1250, 0.05f, attack: 0.04f, decay: 12);
        });
        // Ysolde's old hand bell: three clear strokes with a long tail.
        d["clearbell"] = Make(2.4f, b =>
        {
            foreach (var (t, f, a) in new[] { (0f, 1174.7f, 0.2f), (0.26f, 1480f, 0.17f), (0.52f, 1174.7f, 0.12f) })
            {
                Bell(b, At(t), f, 1.7f, a);
                Tone(b, t, 0.06f, f * 2.4f, f * 2.4f, a * 0.3f, decay: 55);
            }
            Reverb(b, 0.24f);
        });
        // A pot of dough breathing: a few soft plops, one after another.
        d["bubble"] = Make(0.8f, b =>
        {
            foreach (var (t, f, a) in new[] { (0f, 240f, 0.26f), (0.16f, 330f, 0.2f), (0.27f, 210f, 0.22f), (0.46f, 400f, 0.16f), (0.55f, 280f, 0.16f) })
            {
                Tone(b, t, 0.11f, f, f * 2.1f, a, attack: 0.004f, decay: 26);
                Band(b, t + 0.05f, 0.03f, a * 0.3f, 700, 2200, attack: 0.002f, decay: 90, seed: 1660 + (int)f);
            }
            Reverb(b, 0.05f);
        });
    }
}
