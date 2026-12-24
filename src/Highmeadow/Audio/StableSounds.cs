using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>What's to be heard at the horse stand: a whistle on two fingers, a horse that answers, a dog, and a saddle being girthed.</summary>
public static class StableSounds
{
    public static void Add(Dictionary<string, float[]> d)
    {
        static float[] Make(float seconds, Action<float[]> paint)
        {
            var b = Buffer(seconds);
            paint(b);
            return b;
        }

        // Two fingers: up, and up again and down.
        d["fingers"] = Make(0.95f, b =>
        {
            Tone(b, 0, 0.17f, 1500, 2350, 0.16f, Wave.Sine, attack: 0.015f, decay: 3);
            Tone(b, 0.2f, 0.2f, 1700, 2900, 0.18f, Wave.Sine, attack: 0.015f, decay: 2);
            Tone(b, 0.38f, 0.26f, 2900, 1650, 0.16f, Wave.Sine, attack: 0.01f, decay: 6);
            Band(b, 0, 0.6f, 0.05f, 1800, 5200, attack: 0.02f, decay: 3, seed: 2601);
            Reverb(b, 0.34f);
        });
        // A horse: high and shaking, and running down into a chuckle.
        d["neigh"] = Make(1.5f, b =>
        {
            Voice(b, 0, 1.25f, 0.42f, k => 560 + 520 * MathF.Sin(MathF.PI * MathF.Pow(k, 0.55f)) * (1 - 0.55f * k) - 260 * k, 13, 0.11f, 900, 2300);
            Band(b, 0.05f, 1.0f, 0.1f, 900, 3400, attack: 0.05f, decay: 2.6f, seed: 2602);
            for (int i = 0; i < 4; i++) Band(b, 1.0f + i * 0.09f, 0.08f, 0.16f - i * 0.025f, 200, 900, attack: 0.008f, decay: 26, seed: 2603 + i);
            Reverb(b, 0.2f);
        });
        // Twice, the second one meaning it.
        d["woof"] = Make(0.62f, b =>
        {
            Voice(b, 0, 0.15f, 0.7f, k => 330 - 170 * k, 0, 0, 620, 1250);
            Band(b, 0, 0.05f, 0.22f, 300, 1500, attack: 0.002f, decay: 50, seed: 2610);
            Voice(b, 0.25f, 0.18f, 0.8f, k => 380 - 210 * k, 0, 0, 680, 1350);
            Band(b, 0.25f, 0.06f, 0.24f, 300, 1500, attack: 0.002f, decay: 46, seed: 2611);
        });
        // A dog that's being stroked: breath in and out, quickly.
        d["pant"] = Make(1.3f, b =>
        {
            for (int i = 0; i < 6; i++) Band(b, i * 0.2f, 0.13f, i % 2 == 0 ? 0.2f : 0.12f, i % 2 == 0 ? 700 : 1200, i % 2 == 0 ? 2600 : 3800, attack: 0.03f, decay: 14, seed: 2620 + i);
        });
        // Leather and a buckle.
        d["saddle"] = Make(0.55f, b =>
        {
            Band(b, 0, 0.16f, 0.3f, 300, 1500, attack: 0.03f, decay: 14, seed: 2630);
            Band(b, 0.17f, 0.12f, 0.2f, 700, 2400, attack: 0.02f, decay: 24, seed: 2631);
            Tone(b, 0.3f, 0.12f, 2600, 2500, 0.08f, Wave.Triangle, decay: 34);
            Tone(b, 0.34f, 0.16f, 3300, 3250, 0.06f, Wave.Triangle, decay: 26);
        });
    }

    /// <summary>One voice from a throat with two hollows in it: its pitch along the way, and how it shakes.</summary>
    static void Voice(float[] b, float start, float dur, float amp, Func<float, float> pitch, float shakes, float shake, float f1, float f2)
    {
        int s0 = (int)(start * Rate), n = (int)(dur * Rate);
        double phase = 0, x1 = 0, x2 = 0, a1 = 0, a2 = 0, c1 = 0, c2 = 0;
        for (int i = 0; i < n && s0 + i < b.Length; i++)
        {
            float k = i / (float)n, tremble = MathF.Sin(i / (float)Rate * MathF.Tau * shakes);
            phase += pitch(k) * (1 + shake * tremble) / Rate;
            double x = 2 * (phase - Math.Floor(phase)) - 1;
            double ya = ShopSounds.Resonate(x, ref a1, ref a2, x2, f1, 4), yb = ShopSounds.Resonate(x, ref c1, ref c2, x2, f2, 6);
            (x2, x1) = (x1, x);
            float env = MathF.Min(1, k * 14) * MathF.Min(1, (1 - k) * 4) * (1 - 0.35f * shake * 4 * (0.5f - 0.5f * tremble));
            b[s0 + i] += (float)(ya * 1.4 + yb * 0.8) * amp * env;
        }
    }
}
