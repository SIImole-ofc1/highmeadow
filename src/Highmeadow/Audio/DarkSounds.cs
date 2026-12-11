using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// The sounds of the ruins and the farmer's new tricks: the air of castles and crypts (wind in the
/// halls, a deep hum, water dripping), the far-off noises that break it now and then, the shrieks
/// of monsters catching sight of the farmer, the whoosh of a second jump, and the roar of the
/// flaming spin.
/// </summary>
public static class DarkSounds
{
    static float[] Make(float seconds, Action<float[]> paint)
    {
        var b = Buffer(seconds);
        paint(b);
        return b;
    }

    static void Drip(float[] b, float at, float pitch, float amp)
    {
        Tone(b, at, 0.07f, pitch, pitch * 0.45f, amp, Wave.Sine, attack: 0.001f, decay: 55);
        Tone(b, at + 0.11f, 0.05f, pitch * 1.3f, pitch * 0.7f, amp * 0.35f, Wave.Sine, attack: 0.001f, decay: 70);
    }

    public static void Add(Dictionary<string, float[]> d)
    {
        // ── Far-off noises in the ruins ──
        d["drip"] = Make(1.2f, b =>
        {
            Drip(b, 0, 1700, 0.35f);
            Reverb(b, 0.55f, 0.82f);
        });
        d["distantgroan"] = Make(3.2f, b =>
        {
            Tone(b, 0, 2.4f, 96, 68, 0.3f, Wave.Triangle, attack: 0.6f, decay: 1.1f, vibratoHz: 4.5f, vibratoDepth: 3);
            Tone(b, 0.1f, 2.2f, 143, 104, 0.12f, Wave.Saw, attack: 0.7f, decay: 1.3f, vibratoHz: 3.7f, vibratoDepth: 4);
            Noise(b, 0, 2.5f, 0.12f, 320, 160, attack: 0.5f, decay: 1.2f, seed: 801);
            Reverb(b, 0.7f, 0.85f);
        });
        d["chains"] = Make(1.6f, b =>
        {
            var r = new Random(810);
            float t = 0;
            for (int i = 0; i < 6; i++)
            {
                t += 0.05f + (float)r.NextDouble() * 0.12f;
                Bell(b, (int)(t * Rate), 1400 + (float)r.NextDouble() * 1300, 0.35f, 0.12f);
                Band(b, t, 0.03f, 0.1f, 2500, 7000, attack: 0.001f, decay: 90, seed: 811 + i);
            }
            Reverb(b, 0.55f, 0.8f);
        });
        d["farrumble"] = Make(3f, b =>
        {
            Noise(b, 0, 2.6f, 0.6f, 130, 55, attack: 0.4f, decay: 1.4f, seed: 820);
            Tone(b, 0.2f, 2f, 48, 38, 0.25f, Wave.Sine, attack: 0.3f, decay: 1.6f);
            Reverb(b, 0.5f, 0.8f);
        });
        d["whisperwind"] = Make(3.5f, b =>
        {
            Band(b, 0, 3.2f, 0.35f, 500, 1500, attack: 1f, decay: 1f, seed: 830);
            Tone(b, 0.3f, 2.8f, 620, 540, 0.05f, Wave.Sine, attack: 0.9f, decay: 1f, vibratoHz: 0.8f, vibratoDepth: 25);
            Reverb(b, 0.6f, 0.82f);
        });

        // ── Shrieks when a monster first sees the farmer ──
        d["slimeshriek"] = Make(0.55f, b =>
        {
            Tone(b, 0, 0.4f, 520, 1300, 0.16f, Wave.Square, attack: 0.02f, decay: 5, vibratoHz: 28, vibratoDepth: 90);
            Tone(b, 0.02f, 0.35f, 780, 1700, 0.08f, Wave.Triangle, attack: 0.02f, decay: 6, vibratoHz: 31, vibratoDepth: 120);
            var r = new Random(840);
            for (int i = 0; i < 5; i++)    // gurgling bubbles
            {
                float at = (float)r.NextDouble() * 0.4f, f = 300 + (float)r.NextDouble() * 400;
                Tone(b, at, 0.05f, f, f * 1.8f, 0.08f, attack: 0.002f, decay: 50);
            }
            Reverb(b, 0.2f);
        });
        d["gnomecackle"] = Make(0.8f, b =>
        {
            float[] pitch = { 620, 700, 660, 560 };
            for (int i = 0; i < 4; i++)
                Syllable(b, i * 0.12f, 0.09f, pitch[i], 650, 1900, 0.32f);
            Reverb(b, 0.2f);
        });
        d["bonescream"] = Make(1.1f, b =>
        {
            Syllable(b, 0, 0.55f, 390, 800, 2600, 0.3f);
            Tone(b, 0, 0.6f, 430, 290, 0.14f, Wave.Saw, attack: 0.03f, decay: 3.5f, vibratoHz: 7, vibratoDepth: 22);
            Noise(b, 0, 0.6f, 0.2f, 2200, 5200, attack: 0.03f, decay: 4, highpass: true, seed: 850);   // the rasp
            var r = new Random(851);
            for (int i = 0; i < 4; i++)   // jaw rattling
                Band(b, 0.5f + i * 0.06f + (float)r.NextDouble() * 0.02f, 0.03f, 0.18f, 800, 3000, attack: 0.001f, decay: 80, seed: 852 + i);
            Reverb(b, 0.35f, 0.8f);
        });

        // ── The farmer's new tricks ──
        d["doublejump"] = Make(0.6f, b =>
        {
            Noise(b, 0, 0.35f, 0.3f, 1500, 4200, attack: 0.04f, decay: 7, highpass: true, seed: 860);
            Tone(b, 0, 0.18f, 660, 1320, 0.14f, Wave.Triangle, attack: 0.005f, decay: 14);
            Bell(b, (int)(0.05f * Rate), 1760, 0.4f, 0.1f);
            Bell(b, (int)(0.1f * Rate), 2637, 0.35f, 0.07f);
        });
        d["superswing"] = Make(1.6f, b =>
        {
            Noise(b, 0, 0.6f, 0.5f, 350, 3200, attack: 0.15f, decay: 4, seed: 870);                 // the rising whoosh
            Noise(b, 0.12f, 1.2f, 0.55f, 1100, 260, attack: 0.04f, decay: 2.6f, seed: 871);         // the roar of the flames
            Tone(b, 0.14f, 0.7f, 95, 38, 0.7f, Wave.Sine, attack: 0.004f, decay: 6);                // the boom
            Tone(b, 0.14f, 0.4f, 190, 70, 0.25f, Wave.Triangle, attack: 0.004f, decay: 9);
            var r = new Random(872);
            for (int i = 0; i < 14; i++)                                                            // crackling sparks
                Band(b, 0.15f + (float)r.NextDouble() * 1f, 0.025f, 0.16f, 2200, 7500, attack: 0.001f, decay: 110, seed: 873 + i);
            Bell(b, 0, 880, 0.5f, 0.06f);
            Bell(b, (int)(0.06f * Rate), 1318, 0.5f, 0.05f);
            Reverb(b, 0.3f, 0.78f);
        });
        d["spinready"] = Make(0.5f, b =>
        {
            Bell(b, 0, 1046, 0.45f, 0.1f);
            Bell(b, (int)(0.08f * Rate), 1568, 0.45f, 0.08f);
            Noise(b, 0, 0.3f, 0.06f, 900, 400, attack: 0.05f, decay: 8, seed: 880);
        });
        d["bigland"] = Make(0.5f, b =>
        {
            Noise(b, 0, 0.3f, 0.45f, 500, 120, attack: 0.002f, decay: 14, seed: 890);
            Tone(b, 0, 0.25f, 110, 55, 0.4f, Wave.Sine, attack: 0.002f, decay: 16);
        });
    }

    /// <summary>The air in a castle: wind moaning through the halls over a low hum, and water dripping somewhere.</summary>
    public static float[] CastleLoop()
    {
        const float len = 18f;
        var b = Buffer(len);
        Tone(b, 0, len, 55, 55, 0.09f, Wave.Sine, attack: 2, decay: 0);
        Tone(b, 0, len, 82.6f, 82.6f, 0.05f, Wave.Sine, attack: 2, decay: 0, vibratoHz: 0.11f, vibratoDepth: 0.6f);
        Band(b, 0, len, 0.32f, 250, 900, attack: 2, decay: 0, seed: 900);
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float gust = 0.45f + 0.35f * MathF.Sin(t * MathF.Tau / 6f) + 0.2f * MathF.Sin(t * MathF.Tau / 2.57f + 1);
            b[i] *= 0.4f + 0.6f * gust * gust;
        }
        // A thin whistle where the wind finds a gap in the stones.
        Tone(b, 3, 5, 540, 610, 0.025f, Wave.Sine, attack: 2, decay: 0.5f, vibratoHz: 0.6f, vibratoDepth: 18);
        Tone(b, 11, 5, 470, 430, 0.02f, Wave.Sine, attack: 2, decay: 0.5f, vibratoHz: 0.5f, vibratoDepth: 15);
        var r = new Random(901);
        for (int i = 0; i < 7; i++) Drip(b, 0.5f + (float)r.NextDouble() * (len - 2), 1400 + (float)r.NextDouble() * 700, 0.12f);
        Reverb(b, 0.45f, 0.83f);
        Normalize(b, 0.6f);
        return MakeLoop(b, 2f);
    }

    /// <summary>The air in a crypt: a deeper, slower hum that beats against itself, stale air, and drips.</summary>
    public static float[] CryptLoop()
    {
        const float len = 20f;
        var b = Buffer(len);
        Tone(b, 0, len, 41.2f, 41.2f, 0.12f, Wave.Sine, attack: 2, decay: 0);
        Tone(b, 0, len, 61.7f, 61.7f, 0.07f, Wave.Sine, attack: 2, decay: 0, vibratoHz: 0.07f, vibratoDepth: 0.9f);
        Tone(b, 0, len, 123.5f, 123.5f, 0.02f, Wave.Triangle, attack: 3, decay: 0, vibratoHz: 0.13f, vibratoDepth: 1.2f);
        Noise(b, 0, len, 0.25f, 380, 380, attack: 2, decay: 0, seed: 910);
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float breath = 0.55f + 0.45f * MathF.Sin(t * MathF.Tau / 10f);
            b[i] *= 0.5f + 0.5f * breath;
        }
        var r = new Random(911);
        for (int i = 0; i < 9; i++) Drip(b, 0.5f + (float)r.NextDouble() * (len - 2), 1100 + (float)r.NextDouble() * 900, 0.13f);
        Reverb(b, 0.55f, 0.86f);
        Normalize(b, 0.6f);
        return MakeLoop(b, 2f);
    }
}
