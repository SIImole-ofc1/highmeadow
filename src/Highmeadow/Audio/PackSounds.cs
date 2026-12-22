using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>The rucksack and the chests: canvas, leather, two brass buckles, and an old lid on its hinges.</summary>
public static class PackSounds
{
    static float[] Make(float seconds, Action<float[]> paint)
    {
        var b = Buffer(seconds);
        paint(b);
        return b;
    }

    /// <summary>A brass buckle snapping open or shut.</summary>
    static void Click(float[] b, float at, float loud, int seed, float pitch = 1)
    {
        Band(b, at, 0.012f, 0.34f * loud, 2600 * pitch, 7200, attack: 0.0004f, decay: 260, seed: seed);
        Tone(b, at, 0.07f, 2350 * pitch, 2280 * pitch, 0.10f * loud, attack: 0.0005f, decay: 60);
        Tone(b, at, 0.05f, 3710 * pitch, 3650 * pitch, 0.05f * loud, attack: 0.0005f, decay: 80);
        Tone(b, at + 0.004f, 0.04f, 320, 180, 0.12f * loud, attack: 0.001f, decay: 70);
    }

    /// <summary>Canvas moving through the air, from one brightness to another.</summary>
    static void Cloth(float[] b, float at, float len, float loud, float from, float to, int seed)
    {
        Noise(b, at, len, loud, from, to, attack: len * 0.45f, decay: 2.4f / len, seed: seed);
        // Its weave rasping a little.
        for (int i = 0; i < 6; i++) Band(b, at + len * (0.12f + i * 0.13f), 0.03f, loud * 0.30f, 900 + i * 160, 3000 + i * 240, attack: 0.008f, decay: 46, seed: seed + 11 + i);
    }

    static void Creak(float[] b, float at, float len, float loud, float low, int seed)
    {
        var r = new Random(seed);
        for (float t = 0; t < len; t += 0.011f + (float)r.NextDouble() * 0.012f)
        {
            float k = t / len;
            Band(b, at + t, 0.018f, loud * (0.5f + 0.5f * MathF.Sin(k * MathF.PI)), low + 170 * k + r.Next(60), low * 2.4f + 420 * k, attack: 0.001f, decay: 130, seed: seed + (int)(t * 4000));
        }
    }

    public static void Add(Dictionary<string, float[]> d)
    {
        // Swung up and down on its foot (0.21), the buckles (0.225, 0.255), the flap up and over (0.26 to 0.52), and its
        // weight falling against the back (0.72). What hangs from it tinkles after the knock.
        d["packopen"] = Make(1.15f, b =>
        {
            Cloth(b, 0, 0.18f, 0.17f, 300, 1300, 6101);
            Tone(b, 0.205f, 0.16f, 128, 62, 0.36f, attack: 0.002f, decay: 22);
            Noise(b, 0.205f, 0.10f, 0.21f, 700, 210, attack: 0.002f, decay: 32, seed: 6120);
            Click(b, 0.225f, 0.8f, 6121);
            Click(b, 0.258f, 0.7f, 6122, 1.08f);
            for (int i = 0; i < 4; i++) Tone(b, 0.24f + i * 0.13f, 0.08f, 1980 + i * 90, 1960 + i * 90, 0.030f - i * 0.006f, attack: 0.001f, decay: 44);
            Creak(b, 0.27f, 0.12f, 0.05f, 420, 6123);
            Cloth(b, 0.27f, 0.30f, 0.23f, 380, 2000, 6124);
            Cloth(b, 0.52f, 0.20f, 0.12f, 1500, 380, 6135);
            Tone(b, 0.72f, 0.10f, 110, 70, 0.13f, attack: 0.003f, decay: 30);
            Noise(b, 0.72f, 0.09f, 0.10f, 700, 230, attack: 0.003f, decay: 32, seed: 6140);
        });
        // The flap falls shut, the buckles snap to, and it's swung away.
        d["packshut"] = Make(0.7f, b =>
        {
            Cloth(b, 0, 0.20f, 0.18f, 1700, 420, 6150);
            Tone(b, 0.185f, 0.12f, 124, 66, 0.28f, attack: 0.002f, decay: 26);
            Noise(b, 0.185f, 0.08f, 0.17f, 800, 230, attack: 0.002f, decay: 36, seed: 6160);
            Click(b, 0.205f, 0.7f, 6161, 0.96f);
            Click(b, 0.235f, 0.6f, 6162, 1.03f);
            Cloth(b, 0.24f, 0.22f, 0.13f, 1100, 300, 6163);
        });
        // A chest set down, its lock, and the lid creaking up and back against its bands.
        d["chestopen"] = Make(1.1f, b =>
        {
            Tone(b, 0.205f, 0.22f, 104, 54, 0.40f, attack: 0.002f, decay: 17);
            Noise(b, 0.205f, 0.10f, 0.20f, 900, 190, attack: 0.001f, decay: 32, seed: 6201);
            Tone(b, 0.258f, 0.12f, 112, 60, 0.18f, attack: 0.002f, decay: 26);
            Click(b, 0.245f, 1f, 6202, 0.72f);
            Creak(b, 0.26f, 0.22f, 0.13f, 330, 6203);
            foreach (var (at, loud) in new[] { (0.475f, 1f), (0.63f, 0.35f) })
            {
                Tone(b, at, 0.16f, 150, 82, 0.24f * loud, attack: 0.001f, decay: 24);
                Tone(b, at, 0.24f, 1240, 1220, 0.030f * loud, attack: 0.001f, decay: 18);
            }
            Reverb(b, 0.08f);
        });
        d["chestshut"] = Make(0.8f, b =>
        {
            Creak(b, 0, 0.17f, 0.10f, 470, 6251);
            Tone(b, 0.215f, 0.24f, 112, 50, 0.46f, attack: 0.001f, decay: 16);
            Noise(b, 0.215f, 0.12f, 0.26f, 1300, 200, attack: 0.001f, decay: 28, seed: 6252);
            Click(b, 0.235f, 0.9f, 6253, 0.7f);
            Reverb(b, 0.08f);
        });
    }
}
