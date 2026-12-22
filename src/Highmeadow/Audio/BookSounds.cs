using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>The storybook of the VS screen: its cover falling open, the quills, and the pages burning.</summary>
public static class BookSounds
{
    static float[] Make(float seconds, Action<float[]> paint)
    {
        var b = Buffer(seconds);
        paint(b);
        return b;
    }

    public static void Add(Dictionary<string, float[]> d)
    {
        // It comes flying (0), lands shut (0.2), the cover falls open with two pages after it (0.2 to 0.6), and paper
        // springs up on both pages (0.5 to 0.8). A little chime, for a tale that begins.
        d["bookopen"] = Make(1.9f, b =>
        {
            Noise(b, 0, 0.22f, 0.30f, 300, 1500, attack: 0.12f, decay: 9, seed: 5101);
            Tone(b, 0.19f, 0.3f, 120, 58, 0.42f, attack: 0.001f, decay: 14);
            Noise(b, 0.19f, 0.14f, 0.26f, 1100, 240, attack: 0.001f, decay: 24, seed: 5102);
            // Old leather creaking at its hinge.
            for (int i = 0; i < 7; i++) Band(b, 0.23f + i * 0.028f, 0.03f, 0.10f - i * 0.008f, 380 + i * 60, 900 + i * 90, attack: 0.002f, decay: 70, seed: 5110 + i);
            // Pages.
            foreach (var (at, loud) in new[] { (0.27f, 0.16f), (0.34f, 0.13f), (0.40f, 0.11f) })
                Noise(b, at, 0.16f, loud, 1800, 5200, attack: 0.05f, decay: 17, seed: (int)(5120 + at * 100));
            Tone(b, 0.55f, 0.2f, 150, 76, 0.24f, attack: 0.001f, decay: 20);
            for (int i = 0; i < 6; i++)
            {
                Band(b, 0.52f + i * 0.045f, 0.05f, 0.13f, 1500 + i * 240, 4200 + i * 300, attack: 0.001f, decay: 60, seed: 5130 + i);
                Tone(b, 0.52f + i * 0.045f, 0.05f, 420 + i * 60, 560 + i * 80, 0.05f, Wave.Triangle, attack: 0.001f, decay: 55);
            }
            int[] chime = { 74, 81, 86 };
            for (int i = 0; i < chime.Length; i++) Bell(b, (int)((0.62f + i * 0.08f) * Rate), Midi(chime[i]), 1.1f, 0.05f);
            Reverb(b, 0.16f);
        });
        // Two quills scratching away, quick and uneven.
        d["quill"] = Make(0.8f, b =>
        {
            var r = new Random(5140);
            for (float t = 0.05f; t < 0.70f;)
            {
                float len = 0.022f + (float)r.NextDouble() * 0.04f;
                Band(b, t, len, 0.07f + (float)r.NextDouble() * 0.06f, 2600 + r.Next(1400), 7000, attack: 0.006f, decay: 30, seed: 5141 + (int)(t * 1000));
                t += len + 0.006f + (float)r.NextDouble() * 0.018f;
            }
        });
        // Paper catching fire: a rush of air, then crackling as it's eaten away.
        d["bookburn"] = Make(1.6f, b =>
        {
            Noise(b, 0, 0.9f, 0.34f, 260, 1300, attack: 0.10f, decay: 3.6f, seed: 5150);
            Noise(b, 0.05f, 1.1f, 0.12f, 2200, 700, attack: 0.16f, decay: 3.2f, seed: 5151);
            Tone(b, 0, 0.7f, 58, 84, 0.18f, attack: 0.08f, decay: 4.5f);
            var r = new Random(5152);
            for (int i = 0; i < 46; i++)
            {
                float t = 0.06f + (float)r.NextDouble() * (float)r.NextDouble() * 1.4f;
                Band(b, t, 0.014f, (0.10f + 0.16f * (float)r.NextDouble()) * (1 - t / 1.7f), 1400 + r.Next(2600), 7800, attack: 0.0006f, decay: 190, seed: 5160 + i);
            }
        });
    }
}
