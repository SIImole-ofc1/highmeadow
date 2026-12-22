using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>The signpost of the pause menu: an oak post, loose boards on their nails, and the small bird that sits on them.</summary>
public static class SignSounds
{
    internal static float[] Make(float seconds, Action<float[]> paint)
    {
        var b = Buffer(seconds);
        paint(b);
        return b;
    }

    /// <summary>Wood on wood, dry and short.</summary>
    internal static void Knock(float[] b, float at, float loud, float pitch, int seed)
    {
        Tone(b, at, 0.09f, 310 * pitch, 250 * pitch, 0.24f * loud, attack: 0.0008f, decay: 46);
        Tone(b, at, 0.05f, 742 * pitch, 700 * pitch, 0.10f * loud, attack: 0.0006f, decay: 80);
        Band(b, at, 0.02f, 0.16f * loud, 900 * pitch, 3000 * pitch, attack: 0.0005f, decay: 170, seed: seed);
    }

    /// <summary>Rope that takes weight: a row of tiny slips, closer together or further apart as it turns.</summary>
    internal static void Creak(float[] b, float at, float seconds, float loud, float from, float to, int seed)
    {
        var r = new Random(seed);
        float t = 0;
        while (t < seconds)
        {
            float k = t / seconds, swell = MathF.Sin(k * MathF.PI), pitch = from + (to - from) * k;
            Tone(b, at + t, 0.018f, pitch * 3.1f, pitch * 2.9f, loud * swell * (0.7f + 0.5f * (float)r.NextDouble()), attack: 0.0006f, decay: 190);
            Tone(b, at + t, 0.014f, pitch * 5.3f, pitch * 5.0f, loud * 0.5f * swell, attack: 0.0005f, decay: 260);
            t += 1 / (58 + 46 * swell) * (0.85f + 0.3f * (float)r.NextDouble());
        }
    }

    /// <summary>Two or three beats of small wings.</summary>
    static void Flutter(float[] b, float at, int beats, float loud, int seed)
    {
        for (int i = 0; i < beats; i++) Noise(b, at + i * 0.034f, 0.030f, loud * (1 - i * 0.12f), 900 + i * 120, 2300, attack: 0.010f, decay: 60, seed: seed + i);
    }

    public static void Add(Dictionary<string, float[]> d)
    {
        // Down through the air, into the earth (0.17), and all the boards rattling till they're still.
        d["signdown"] = Make(1.3f, b =>
        {
            Noise(b, 0, 0.18f, 0.12f, 320, 1500, attack: 0.10f, decay: 12, seed: 7101);
            Tone(b, 0.168f, 0.24f, 112, 46, 0.52f, attack: 0.001f, decay: 15);
            Noise(b, 0.168f, 0.16f, 0.30f, 620, 150, attack: 0.001f, decay: 22, seed: 7102);
            Band(b, 0.172f, 0.14f, 0.10f, 1200, 4200, attack: 0.002f, decay: 26, seed: 7103);   // earth and grass flying
            var r = new Random(7104);
            for (int i = 0; i < 15; i++)
            {
                float k = i / 15f, at = 0.185f + 0.62f * k * k + 0.02f * (float)r.NextDouble();
                Knock(b, at, 0.62f * (1 - k) * (0.6f + 0.6f * (float)r.NextDouble()), 0.72f + 0.7f * (float)r.NextDouble(), 7110 + i);
            }
            for (int i = 0; i < 5; i++) Tone(b, 0.20f + i * 0.15f, 0.09f, 2050 + i * 70, 2030 + i * 70, 0.032f - i * 0.005f, attack: 0.001f, decay: 40);
            Reverb(b, 0.05f);
        });
        // Out of the earth again, and away.
        d["signup"] = Make(0.6f, b =>
        {
            Tone(b, 0, 0.10f, 88, 150, 0.24f, attack: 0.004f, decay: 26);
            Noise(b, 0, 0.12f, 0.18f, 300, 1100, attack: 0.006f, decay: 24, seed: 7150);
            Noise(b, 0.04f, 0.24f, 0.13f, 500, 2100, attack: 0.10f, decay: 10, seed: 7151);
            var r = new Random(7152);
            for (int i = 0; i < 6; i++) Knock(b, 0.02f + i * 0.036f, 0.34f * (1 - i / 7f), 0.8f + 0.6f * (float)r.NextDouble(), 7153 + i);
            Flutter(b, 0.03f, 6, 0.09f, 7160);
        });
        // Off to another board.
        d["signturn"] = Make(0.22f, b =>
        {
            Knock(b, 0.002f, 0.34f, 1.35f, 7170);
            Flutter(b, 0.012f, 4, 0.10f, 7171);
        });
        // And down on it.
        d["signtick"] = Make(0.16f, b =>
        {
            Knock(b, 0.002f, 0.36f, 0.92f, 7180);
            for (int i = 0; i < 3; i++) Band(b, 0.004f + i * 0.021f, 0.006f, 0.07f, 2600, 6200, attack: 0.0004f, decay: 420, seed: 7181 + i);
        });
        // A notice board let down: through the air, the ropes go taut (0.15) and creak as it swings.
        d["boarddown"] = Make(1.1f, b =>
        {
            Noise(b, 0, 0.17f, 0.12f, 260, 1300, attack: 0.11f, decay: 14, seed: 7201);
            for (int i = 0; i < 9; i++) Band(b, 0.012f + i * 0.015f, 0.010f, 0.05f, 1400 + 60 * i, 3800, attack: 0.001f, decay: 240, seed: 7202 + i);   // rope running over wood
            Tone(b, 0.150f, 0.20f, 128, 70, 0.34f, attack: 0.001f, decay: 18);
            Knock(b, 0.150f, 0.70f, 0.62f, 7215);
            Knock(b, 0.196f, 0.42f, 0.78f, 7216);
            Knock(b, 0.262f, 0.20f, 0.70f, 7217);
            Creak(b, 0.24f, 0.20f, 0.075f, 236, 300, 7220);
            Creak(b, 0.56f, 0.24f, 0.045f, 284, 226, 7221);
            Reverb(b, 0.05f);
        });
        // And pulled up again.
        d["boardup"] = Make(0.5f, b =>
        {
            Creak(b, 0, 0.09f, 0.06f, 230, 330, 7230);
            Knock(b, 0.004f, 0.34f, 0.74f, 7231);
            Noise(b, 0.02f, 0.26f, 0.13f, 380, 1900, attack: 0.09f, decay: 9, seed: 7232);
            for (int i = 0; i < 12; i++) Band(b, 0.02f + i * 0.015f, 0.010f, 0.045f, 1500 + 90 * i, 4200, attack: 0.001f, decay: 240, seed: 7233 + i);
            Knock(b, 0.21f, 0.16f, 0.9f, 7250);
        });
        // Chosen: a knuckle on the board.
        d["signpick"] = Make(0.3f, b =>
        {
            Knock(b, 0.001f, 1f, 0.80f, 7190);
            Tone(b, 0.001f, 0.12f, 158, 120, 0.22f, attack: 0.001f, decay: 30);
            Knock(b, 0.082f, 0.45f, 1.06f, 7191);
            Reverb(b, 0.06f);
        });
    }
}
