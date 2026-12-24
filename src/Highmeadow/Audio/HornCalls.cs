using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// The twelve horns, each with a call of its own. A call is a column of air: where its pitch goes and how hard it's blown,
/// how rough its throat is, how much of it is breath, and the hills answering afterwards.
/// </summary>
public static class HornCalls
{
    /// <summary>Points along a call: seconds, pitch in hertz, how hard it's blown (0 to 1).</summary>
    sealed record Call(params (float T, float F, float A)[] Path)
    {
        /// <summary>How deep the throat growls, how often a second, and how unsteadily.</summary>
        public float Growl { get; init; }
        public float GrowlHz { get; init; } = 25;
        public float Shiver { get; init; } = 0.2f;
        public float Breath { get; init; } = 0.12f;
        /// <summary>0 round and dark, 1 all brass.</summary>
        public float Bright { get; init; } = 0.4f;
        /// <summary>An octave underneath.</summary>
        public float Under { get; init; }
        public float Drive { get; init; } = 1.2f;
        public float Wobble { get; init; }
        public float WobbleHz { get; init; } = 5;
        /// <summary>How long the hills go on about it.</summary>
        public float Hills { get; init; } = 0.4f;
    }

    static readonly Dictionary<string, Call> Calls = new()
    {
        ["horn_bellow"] = new((0, 84, 0), (0.14f, 98, 0.8f), (0.5f, 98, 0.9f), (1.7f, 101, 1), (2.1f, 94, 0.7f), (2.45f, 78, 0)) { Growl = 0.35f, GrowlHz = 27, Bright = 0.5f, Drive = 1.8f },
        ["horn_fog"] = new((0, 72, 0), (0.5f, 73, 0.8f), (3.0f, 73, 0.9f), (3.5f, 72, 0)) { Growl = 0.04f, Bright = 0.16f, Under = 0.45f, Breath = 0.08f, Hills = 0.6f },
        ["horn_boar"] = new((0, 132, 0), (0.03f, 128, 0.8f), (0.17f, 98, 0), (0.30f, 138, 0), (0.33f, 134, 0.9f), (0.48f, 100, 0), (0.66f, 104, 0), (0.74f, 118, 0.9f), (1.1f, 168, 1), (1.6f, 150, 0.9f), (1.95f, 108, 0))
            { Growl = 0.85f, GrowlHz = 39, Shiver = 0.5f, Breath = 0.32f, Bright = 0.62f, Drive = 2.6f, Hills = 0.25f },
        ["horn_wolfmoon"] = new((0, 190, 0), (0.25f, 210, 0.5f), (1.1f, 392, 0.9f), (2.2f, 400, 0.95f), (2.9f, 340, 0.7f), (3.6f, 215, 0)) { Bright = 0.2f, Wobble = 0.014f, WobbleHz = 4.6f, Breath = 0.14f, Hills = 0.7f },
        ["horn_dragon"] = new((0, 52, 0), (0.35f, 60, 0.6f), (1.1f, 80, 1), (1.9f, 70, 1), (2.7f, 46, 0.6f), (3.1f, 38, 0)) { Growl = 0.95f, GrowlHz = 22, Shiver = 0.45f, Breath = 0.5f, Bright = 1, Drive = 4.2f, Under = 0.3f, Hills = 0.45f },
        ["horn_thunder"] = new((0, 38, 0), (0.6f, 44, 0.7f), (1.5f, 55, 1), (2.4f, 47, 0.85f), (3.4f, 36, 0)) { Growl = 0.7f, GrowlHz = 9, Shiver = 0.9f, Breath = 0.4f, Bright = 0.34f, Under = 0.5f, Drive = 3, Hills = 0.75f },
        ["horn_stag"] = new((0, 220, 0), (0.08f, 262, 0.9f), (0.45f, 335, 1), (0.8f, 250, 0), (1.0f, 230, 0), (1.08f, 270, 1), (1.6f, 350, 1), (2.0f, 236, 0)) { Growl = 0.55f, GrowlHz = 58, Shiver = 0.6f, Breath = 0.6f, Bright = 0.6f, Drive = 2.2f },
        ["horn_ferry"] = new((0, 156, 0), (0.12f, 156, 0.85f), (1.1f, 156, 0.85f), (1.28f, 155, 0), (1.42f, 117, 0), (1.55f, 117, 0.9f), (3.0f, 117, 0.8f), (3.45f, 116, 0)) { Bright = 0.3f, Wobble = 0.004f, Under = 0.25f, Hills = 0.6f },
        ["horn_winter"] = new((0, 300, 0), (0.6f, 415, 0.6f), (1.3f, 330, 0.9f), (2.0f, 494, 1), (2.8f, 370, 0.8f), (3.5f, 440, 0.5f), (4.2f, 280, 0)) { Bright = 0.05f, Breath = 1.5f, Wobble = 0.02f, WobbleHz = 2.7f, Hills = 0.8f },
        ["horn_king"] = new((0, 66, 0), (0.3f, 72, 0.8f), (1.0f, 88, 0.95f), (1.25f, 90, 0), (1.6f, 120, 0), (1.75f, 112, 0.75f), (2.4f, 78, 0.6f), (3.1f, 58, 0)) { Growl = 1, GrowlHz = 15, Shiver = 0.35f, Breath = 0.55f, Bright = 0.5f, Drive = 2.4f, Hills = 0.35f },
        ["horn_giant"] = new((0, 82, 0), (0.04f, 84, 0.9f), (0.2f, 165, 1), (0.26f, 170, 0), (0.55f, 82, 0), (0.6f, 86, 0.9f), (0.78f, 220, 1), (0.85f, 226, 0), (1.15f, 82, 0), (1.2f, 88, 1), (1.45f, 294, 1), (1.8f, 280, 0.9f), (2.7f, 86, 0))
            { Growl = 0.25f, GrowlHz = 31, Bright = 0.55f, Breath = 0.2f, Drive = 1.9f },
        ["horn_first"] = new((0, 290, 0), (0.05f, 294, 0.9f), (0.32f, 294, 0.85f), (0.36f, 440, 0.8f), (0.42f, 440, 1), (0.7f, 440, 0.85f), (0.74f, 587, 0.85f), (0.82f, 587, 1), (2.3f, 587, 0.95f), (2.75f, 580, 0)) { Bright = 0.95f, Breath = 0.05f, Wobble = 0.006f, Hills = 0.55f },
    };

    public static float SecondsOf(string id) => Calls[id].Path[^1].T;

    public static float[] Make(string id)
    {
        var c = Calls[id];
        float blown = c.Path[^1].T, seconds = blown + 0.8f + 2.2f * c.Hills;
        var dry = Buffer(seconds);
        var rng = new Random(id.Length * 997 + id[5] * 31 + id[^1]);
        double phase = 0, growl = 0;
        float air = 0, air2 = 0, unsteady = 0, body = 0;
        int leg = 0, n = (int)(blown * Rate);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            while (leg < c.Path.Length - 2 && t >= c.Path[leg + 1].T) leg++;
            var (t0, f0, a0) = c.Path[leg];
            var (t1, f1, a1) = c.Path[leg + 1];
            float k = Math.Clamp((t - t0) / Math.Max(0.001f, t1 - t0), 0, 1);
            k = k * k * (3 - 2 * k);
            float f = f0 * MathF.Pow(f1 / f0, k), a = a0 + (a1 - a0) * k;
            float white = (float)rng.NextDouble() * 2 - 1;
            // The lips never hold quite still, and the throat even less.
            unsteady += (white - unsteady) * 0.004f;
            f *= 1 + unsteady * 0.12f + c.Wobble * MathF.Sin(t * c.WobbleHz * MathF.Tau) * Math.Clamp(t * 1.5f, 0, 1);
            growl += c.GrowlHz * (1 + unsteady * 9 * c.Shiver) / Rate;
            float throat = 1 - c.Growl * (0.5f + 0.5f * MathF.Sin((float)(growl % 1) * MathF.Tau)) * 0.85f;
            phase += f / Rate;
            // The harder it's blown, the more overtones there are.
            float tilt = 2.3f - 1.5f * c.Bright * (0.35f + 0.65f * a), v = 0;
            int most = Math.Min(26, (int)(7200 / f));
            float w = (float)(phase % 1) * MathF.Tau;
            for (int h = 1; h <= most; h++) v += MathF.Sin(w * h + h * h * 0.35f) * MathF.Pow(h, -tilt);
            if (c.Under > 0) v += c.Under * MathF.Sin((float)(phase * 0.5 % 1) * MathF.Tau);
            // Breath: a band of noise that follows the note up and down.
            float open = Math.Clamp(f * 5 / Rate * MathF.Tau * 0.25f, 0.02f, 0.6f);
            air += (white - air) * open;
            air2 += (air - air2) * open * 0.35f;
            v = v * throat + (air - air2) * c.Breath * 3.2f * (0.6f + 0.4f * throat);
            v = MathF.Tanh(v * c.Drive * a) * MathF.Min(1, a * 4);
            // The horn itself takes the very top off.
            body += (v - body) * (0.28f + 0.42f * c.Bright);
            dry[i] = body * MathF.Min(1, a * 6);
        }
        // The hills give it back, later, softer and darker each time.
        var all = (float[])dry.Clone();
        foreach (var (late, loud, dark) in new[] { (0.31f, 0.34f, 0.22f), (0.67f, 0.24f, 0.14f), (1.13f, 0.17f, 0.09f), (1.7f, 0.11f, 0.06f) })
        {
            int off = (int)(late * Rate);
            float low = 0;
            for (int i = 0; i + off < all.Length; i++)
            {
                low += (dry[i] - low) * dark;
                all[i + off] += low * loud * c.Hills * 2.2f;
            }
        }
        Reverb(all, 0.22f + 0.2f * c.Hills, 0.82f);
        int fade = (int)(0.25f * Rate);
        for (int i = 0; i < fade; i++) all[^(i + 1)] *= i / (float)fade;
        Normalize(all, 0.9f);
        return all;
    }
}
