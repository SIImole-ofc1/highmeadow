using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// The sounds of the harder skeletons: a bowstring and an arrow's hiss, a wooden shield
/// cracking apart, a bomb's fuse and its glass-bottle cousin smashing, and the whoosh of flames.
/// </summary>
public static class BattleSounds
{
    public static void Add(Dictionary<string, float[]> d)
    {
        static float[] Make(float seconds, Action<float[]> paint)
        {
            var b = Buffer(seconds);
            paint(b);
            return b;
        }

        d["arrow"] = Make(0.35f, b =>
        {
            Tone(b, 0, 0.12f, 220, 160, 0.3f, Wave.Triangle, attack: 0.001f, decay: 30); // the string's twang
            Noise(b, 0.01f, 0.3f, 0.22f, 2500, 6000, attack: 0.03f, decay: 9, highpass: true, seed: 500); // the hiss through the air
        });
        d["arrowhit"] = Make(0.18f, b =>
        {
            Tone(b, 0, 0.1f, 300, 180, 0.35f, Wave.Triangle, attack: 0.001f, decay: 40);
            Noise(b, 0, 0.05f, 0.3f, 1500, 600, decay: 70, seed: 501);
        });
        d["shieldbreak"] = Make(0.5f, b =>
        {
            Tone(b, 0, 0.14f, 210, 120, 0.55f, Wave.Triangle, attack: 0.001f, decay: 28);  // the thud on the planks
            var r = new Random(510);
            for (int i = 0; i < 7; i++)                                                         // splinters cracking off
                Band(b, 0.02f + (float)r.NextDouble() * 0.25f, 0.03f, 0.3f, 900, 3800, attack: 0.001f, decay: 90, seed: 511 + i);
            Noise(b, 0.01f, 0.3f, 0.35f, 900, 300, decay: 12, seed: 520);
        });
        d["fuse"] = Make(0.9f, b =>
        {
            Noise(b, 0, 0.85f, 0.18f, 5000, 7000, attack: 0.05f, decay: 1.5f, highpass: true, seed: 530);
            var r = new Random(531);
            for (int i = 0; i < 9; i++) Band(b, (float)r.NextDouble() * 0.8f, 0.01f, 0.18f, 3000, 8000, attack: 0.001f, decay: 300, seed: 532 + i);
        });
        d["glass"] = Make(0.45f, b =>
        {
            for (int i = 0; i < 7; i++)
            {
                float t = i * 0.02f;
                Tone(b, t, 0.14f, 3100 + i * 420, 2900 + i * 380, 0.08f, Wave.Triangle, decay: 26);
            }
            Noise(b, 0, 0.12f, 0.35f, 9000, 4000, decay: 40, highpass: true, seed: 540);
            Tone(b, 0, 0.08f, 400, 200, 0.25f, decay: 40);
        });
        d["flames"] = Make(0.8f, b =>
        {
            Noise(b, 0, 0.75f, 0.5f, 300, 1600, attack: 0.03f, decay: 3.5f, seed: 550); // the whoosh as it catches
            var r = new Random(551);
            for (int i = 0; i < 10; i++) Band(b, 0.1f + (float)r.NextDouble() * 0.6f, 0.012f, 0.16f, 1500, 5000, attack: 0.001f, decay: 220, seed: 552 + i);
        });
        d["throw"] = Make(0.3f, b =>
        {
            Noise(b, 0, 0.25f, 0.35f, 500, 2200, attack: 0.05f, decay: 9, seed: 560);
            Tone(b, 0, 0.08f, 140, 90, 0.3f, decay: 30);
        });
    }
}
