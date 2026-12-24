using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>What the superpowers sound like (the fire whirl has its own from before).</summary>
public static class PowerSounds
{
    public static void Add(Dictionary<string, float[]> d)
    {
        void Make(string name, float seconds, float peak, float wet, Action<float[]> play)
        {
            var b = Buffer(seconds);
            play(b);
            if (wet > 0) Reverb(b, wet);
            Normalize(b, peak);
            d[name] = b;
        }
        int S(float t) => (int)(t * Rate);

        // A long cold breath, and the ice running out over the ground in it.
        Make("pfrost", 1.7f, 0.6f, 0.2f, b =>
        {
            Band(b, 0, 1.1f, 0.5f, 900, 5200, 0.12f);
            for (int i = 0; i < 26; i++)
            {
                float t = 0.10f + i * 0.026f;
                Bell(b, S(t), Midi(88 + i * 5 % 19), 0.35f, 0.05f);
                Synth.Noise(b, t, 0.02f, 0.18f, 7000, 3000);
            }
        });
        // The crack first, then the roll of it.
        Make("pbolt", 1.8f, 0.8f, 0.16f, b =>
        {
            foreach (var t in new[] { 0f, 0.07f, 0.13f, 0.24f }) Synth.Noise(b, t, 0.06f, 0.9f - t * 2, 9000, 1400);
            Synth.Noise(b, 0.05f, 1.5f, 0.6f, 700, 60, 0.01f);
            Tone(b, 0, 0.35f, 130, 34, 0.5f);
        });
        Make("pquake", 1.7f, 0.85f, 0.1f, b =>
        {
            Tone(b, 0, 0.7f, 92, 26, 0.9f);
            Synth.Noise(b, 0, 0.12f, 0.8f, 2200, 300);
            Synth.Noise(b, 0.05f, 1.4f, 0.5f, 420, 70, 0.02f);
            for (int i = 0; i < 12; i++) Synth.Noise(b, 0.28f + i * 0.085f, 0.05f, 0.22f * (1 - i / 14f), 1500, 400);
        });
        Make("pdash", 0.7f, 0.55f, 0.2f, b =>
        {
            Band(b, 0, 0.32f, 0.7f, 300, 3600, 0.06f);
            Tone(b, 0, 0.3f, 220, 660, 0.12f);
            Synth.Noise(b, 0.20f, 0.10f, 0.4f, 5200, 1800);
        });
        Make("pstone", 1.1f, 0.65f, 0.14f, b =>
        {
            for (int i = 0; i < 7; i++) Synth.Noise(b, i * 0.055f, 0.09f, 0.35f + 0.05f * i, 900, 180);
            Tone(b, 0.38f, 0.5f, 98, 64, 0.8f);
            Bell(b, S(0.38f), 196, 0.6f, 0.12f);
        });
        Make("pclink", 0.4f, 0.5f, 0.1f, b =>
        {
            Synth.Noise(b, 0, 0.03f, 0.5f, 5200, 1800);
            Bell(b, 0, 740, 0.3f, 0.2f);
            Bell(b, 0, 1130, 0.2f, 0.12f);
        });
        Make("pheal", 2.0f, 0.5f, 0.3f, b =>
        {
            int[] up = { 65, 69, 72, 77, 81, 84, 89 };
            for (int i = 0; i < up.Length; i++) Bell(b, S(i * 0.09f), Midi(up[i]), 1.1f, 0.14f);
            foreach (var n in new[] { 53, 60, 65, 69 }) Tone(b, 0.05f, 1.5f, Midi(n), Midi(n), 0.07f, attack: 0.25f);
        });
        Make("pblades", 1.1f, 0.55f, 0.18f, b =>
        {
            for (int i = 0; i < 4; i++)
            {
                Band(b, i * 0.13f, 0.18f, 0.35f, 2400, 7000, 0.03f);
                Bell(b, S(i * 0.13f + 0.03f), Midi(86 + i * 3), 0.7f, 0.10f);
            }
        });
        Make("pstars", 1.5f, 0.5f, 0.3f, b =>
        {
            for (int i = 0; i < 16; i++) Bell(b, S(i * 0.055f), Midi(100 - i * 2 + i % 3), 0.5f, 0.09f);
            Band(b, 0, 1.0f, 0.12f, 1800, 6000, 0.3f);
        });
        Make("pstarhit", 0.6f, 0.6f, 0.16f, b =>
        {
            Synth.Noise(b, 0, 0.16f, 0.6f, 3200, 300);
            Tone(b, 0, 0.22f, 180, 60, 0.5f);
            Bell(b, 0, Midi(91), 0.4f, 0.12f);
        });
        // A clock that slows down and stops.
        Make("phush", 2.3f, 0.55f, 0.3f, b =>
        {
            float t = 0;
            for (int i = 0; i < 8; i++)
            {
                Synth.Noise(b, t, 0.02f, 0.5f, i % 2 == 0 ? 4200 : 2800, 1500);
                Bell(b, S(t), i % 2 == 0 ? 1240 : 930, 0.12f, 0.12f);
                t += 0.07f * MathF.Pow(1.28f, i);
            }
            Tone(b, 0.1f, 2.0f, 330, 82, 0.22f, attack: 0.3f);
        });
        Make("prain", 3.0f, 0.42f, 0.12f, b =>
        {
            Band(b, 0.1f, 2.7f, 0.28f, 1400, 6200, 0.5f);
            for (int i = 0; i < 60; i++) Tone(b, 0.25f + i * 0.041f, 0.03f, 1500 + i * 397 % 1400, 900, 0.07f);
            foreach (var (t, n) in new[] { (0f, 74), (0.22f, 79), (0.44f, 83), (0.8f, 81), (1.1f, 86) }) Bell(b, S(t), Midi(n), 1.0f, 0.13f);
        });
        Make("pwind", 1.9f, 0.5f, 0.12f, b =>
        {
            Band(b, 0, 0.9f, 0.5f, 260, 1900, 0.35f);
            Band(b, 0.5f, 1.2f, 0.45f, 500, 2800, 0.4f);
            for (int i = 0; i < 14; i++) Synth.Noise(b, 0.3f + i * 0.08f, 0.03f, 0.12f, 5200, 2600);
        });
        Make("plearn", 1.6f, 0.5f, 0.3f, b =>
        {
            foreach (var (t, n) in new[] { (0f, 69), (0.09f, 76), (0.18f, 81), (0.30f, 85), (0.30f, 88), (0.30f, 93) }) Bell(b, S(t), Midi(n), 1.2f, 0.14f);
            Band(b, 0, 0.5f, 0.10f, 2000, 8000, 0.2f);
        });
    }
}
