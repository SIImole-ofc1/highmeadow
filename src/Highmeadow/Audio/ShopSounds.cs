using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// The insides of the village shops: the little bell over the door, the smith's hammer on the anvil,
/// the butcher's cleaver on the block, and the shop's cat purring and saying hello.
/// </summary>
public static class ShopSounds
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
        // A small brass bell on a spring: it swings back and rings again, fainter each time.
        d["shopbell"] = Make(1.2f, b =>
        {
            (float T, float F, float A)[] rings = { (0, 2093, 0.2f), (0.11f, 2349, 0.16f), (0.21f, 2093, 0.12f), (0.33f, 2349, 0.07f), (0.46f, 2093, 0.04f) };
            foreach (var (t, f, a) in rings)
            {
                Bell(b, At(t), f, 0.7f, a);
                Tone(b, t, 0.05f, f * 2.76f, f * 2.76f, a * 0.35f, decay: 60);
            }
            Reverb(b, 0.12f);
        });
        // Bright and hard, with the ring of the anvil under it.
        d["anvil"] = Make(0.9f, b =>
        {
            Band(b, 0, 0.02f, 0.4f, 2500, 8000, attack: 0.001f, decay: 160, seed: 1601);
            foreach (var (f, a, dec) in new[] { (1244f, 0.2f, 7f), (1871f, 0.16f, 8f), (2793f, 0.12f, 11f), (4186f, 0.06f, 18f) })
                Tone(b, 0, 0.85f, f, f * 0.998f, a, attack: 0.001f, decay: dec);
            Tone(b, 0, 0.08f, 210, 120, 0.25f, decay: 45);
            Reverb(b, 0.14f);
        });
        // A thock into the wooden block.
        d["cleaver"] = Make(0.25f, b =>
        {
            Band(b, 0, 0.05f, 0.45f, 500, 2600, attack: 0.001f, decay: 70, seed: 1610);
            Tone(b, 0, 0.14f, 190, 95, 0.5f, decay: 30);
            Tone(b, 0.004f, 0.06f, 1900, 1700, 0.06f, Wave.Triangle, decay: 60);
        });
        // In and out: a low rumble chopped up some twenty-five times a second.
        d["purr"] = Make(2.2f, b =>
        {
            var hum = Buffer(2.2f);
            Band(hum, 0, 2.2f, 1f, 60, 420, attack: 0.01f, decay: 0.01f, seed: 1620);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                bool breatheIn = t < 1.0f;
                float k = breatheIn ? t / 1.0f : (t - 1.1f) / 1.0f;
                if (k is < 0 or > 1) continue;
                float beat = MathF.Pow(0.5f + 0.5f * MathF.Sin(t * MathF.Tau * (breatheIn ? 26 : 23)), 3);
                float swell = MathF.Sin(k * MathF.PI);
                b[i] = (hum[i] * 0.9f + 0.25f * MathF.Sin(t * MathF.Tau * (breatheIn ? 88 : 76))) * beat * swell * 0.5f;
            }
        });
        d["meow"] = Make(0.62f, b => Meow(b, 0.55f, 560, 0.4f));
    }

    /// <summary>"Mi-a-ow": one voice whose vowel opens and closes again as the pitch rises and falls.</summary>
    static void Meow(float[] b, float dur, float pitch, float amp)
    {
        int n = At(dur);
        double phase = 0, x1 = 0, x2 = 0, a1 = 0, a2 = 0, c1 = 0, c2 = 0;
        for (int i = 0; i < n && i < b.Length; i++)
        {
            float k = i / (float)n;
            float open = MathF.Sin(MathF.PI * MathF.Pow(k, 0.8f));             // the mouth: shut, wide, shut
            float f = pitch * (0.85f + 0.4f * MathF.Sin(MathF.PI * MathF.Pow(k, 0.6f)) - 0.25f * k);
            phase += f * (1 + 0.012f * MathF.Sin(i / (float)Rate * MathF.Tau * 7)) / Rate;
            double x = 2 * (phase - Math.Floor(phase)) - 1;
            double ya = Resonate(x, ref a1, ref a2, x2, 420 + 620 * open, 5), yb = Resonate(x, ref c1, ref c2, x2, 2300 - 1000 * k, 7);
            x2 = x1;
            x1 = x;
            float env = MathF.Min(1, k * 9) * MathF.Min(1, (1 - k) * 3.5f);
            b[i] += (float)(ya * 1.5 + yb * 0.7) * amp * env;
        }
    }

    internal static double Resonate(double x, ref double y1, ref double y2, double x2, double f, double q)
    {
        double w = Math.Tau * f / Rate, alpha = Math.Sin(w) / (2 * q), a0 = 1 + alpha;
        double y = alpha / a0 * (x - x2) + 2 * Math.Cos(w) / a0 * y1 - (1 - alpha) / a0 * y2;
        y2 = y1;
        y1 = y;
        return y;
    }
}
