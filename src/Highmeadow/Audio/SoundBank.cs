using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>Recipes for every sound effect and ambient loop.</summary>
public static class SoundBank
{
    public static Dictionary<string, float[]> Effects()
    {
        var d = new Dictionary<string, float[]>();

        float[] Make(float seconds, Action<float[]> paint)
        {
            var b = Buffer(seconds);
            paint(b);
            return b;
        }

        d["till"] = Make(0.2f, b =>
        {
            Noise(b, 0, 0.16f, 0.9f, 1100, 250, decay: 22, seed: 3);
            Tone(b, 0, 0.12f, 120, 70, 0.5f, decay: 30);
        });
        d["water"] = Make(0.45f, b =>
        {
            Noise(b, 0, 0.4f, 0.35f, 3500, 1800, attack: 0.04f, decay: 6, seed: 5);
            var r = new Random(4);
            for (int i = 0; i < 6; i++)
            {
                float f = 900 + (float)r.NextDouble() * 1400;
                Tone(b, 0.03f + i * 0.05f, 0.05f, f, f * 1.6f, 0.18f, decay: 40);
            }
        });
        d["chop"] = Make(0.25f, b =>
        {
            Tone(b, 0, 0.1f, 170, 90, 0.7f, decay: 35);
            Noise(b, 0, 0.05f, 0.6f, 4000, 1500, decay: 60, seed: 7);
            Tone(b, 0.005f, 0.18f, 420, 380, 0.25f, Wave.Triangle, decay: 20);
        });
        d["treefall"] = Make(1.1f, b =>
        {
            Tone(b, 0, 0.5f, 300, 140, 0.25f, Wave.Saw, attack: 0.05f, decay: 3, vibratoHz: 30, vibratoDepth: 20);
            Noise(b, 0.45f, 0.6f, 0.9f, 900, 200, attack: 0.01f, decay: 5, seed: 9);
            Tone(b, 0.45f, 0.4f, 90, 50, 0.6f, decay: 8);
        });
        d["mine"] = Make(0.3f, b =>
        {
            Tone(b, 0, 0.25f, 1800, 1750, 0.25f, decay: 18);
            Tone(b, 0, 0.2f, 2730, 2700, 0.15f, decay: 25);
            Tone(b, 0, 0.15f, 4100, 4000, 0.08f, decay: 30);
            Noise(b, 0, 0.04f, 0.5f, 6000, 3000, decay: 80, seed: 11);
        });
        d["rockbreak"] = Make(0.4f, b =>
        {
            Noise(b, 0, 0.35f, 0.9f, 2200, 400, decay: 10, seed: 13);
            Tone(b, 0, 0.15f, 1600, 1500, 0.15f, decay: 25);
            Tone(b, 0, 0.2f, 140, 80, 0.4f, decay: 20);
        });
        d["cut"] = Make(0.18f, b => Noise(b, 0, 0.16f, 0.55f, 2500, 6000, attack: 0.02f, decay: 18, highpass: true, seed: 15));
        d["swing"] = Make(0.16f, b => Noise(b, 0, 0.15f, 0.25f, 800, 3000, attack: 0.04f, decay: 14, highpass: true, seed: 17));
        d["plant"] = Make(0.15f, b =>
        {
            Noise(b, 0, 0.06f, 0.4f, 900, 400, decay: 40, seed: 19);
            Tone(b, 0.02f, 0.08f, 520, 700, 0.18f, Wave.Triangle, decay: 30);
        });
        d["pickup"] = Make(0.22f, b =>
        {
            Tone(b, 0, 0.08f, 880, 880, 0.25f, Wave.Triangle, decay: 20);
            Tone(b, 0.07f, 0.14f, 1320, 1320, 0.25f, Wave.Triangle, decay: 14);
        });
        d["harvest"] = Make(0.3f, b =>
        {
            Tone(b, 0, 0.06f, 300, 600, 0.35f, decay: 30);
            Tone(b, 0.05f, 0.1f, 784, 784, 0.22f, Wave.Triangle, decay: 18);
            Tone(b, 0.12f, 0.16f, 1175, 1175, 0.22f, Wave.Triangle, decay: 12);
        });
        d["coin"] = Make(0.35f, b =>
        {
            Tone(b, 0, 0.08f, 988, 988, 0.22f, Wave.Square, decay: 20);
            Tone(b, 0.07f, 0.28f, 1319, 1319, 0.22f, Wave.Square, decay: 9);
        });
        d["ship"] = Make(0.45f, b =>
        {
            Noise(b, 0, 0.12f, 0.6f, 700, 300, decay: 25, seed: 21);
            Tone(b, 0, 0.12f, 180, 120, 0.4f, decay: 25);
            Tone(b, 0.12f, 0.08f, 988, 988, 0.16f, Wave.Square, decay: 20);
            Tone(b, 0.19f, 0.24f, 1319, 1319, 0.16f, Wave.Square, decay: 9);
        });
        d["eat"] = Make(0.4f, b =>
        {
            for (int i = 0; i < 3; i++) Tone(b, i * 0.11f, 0.09f, 420 - i * 60, 260 - i * 40, 0.35f, decay: 25);
        });
        d["refill"] = Make(0.6f, b =>
        {
            var r = new Random(8);
            for (int i = 0; i < 9; i++)
            {
                float f = 300 + i * 70 + (float)r.NextDouble() * 80;
                Tone(b, i * 0.05f, 0.08f, f, f * 1.8f, 0.2f, decay: 30);
            }
            Noise(b, 0, 0.5f, 0.15f, 1500, 2500, attack: 0.05f, decay: 4, seed: 23);
        });
        d["fail"] = Make(0.3f, b =>
        {
            Tone(b, 0, 0.12f, 330, 330, 0.22f, Wave.Triangle, decay: 12);
            Tone(b, 0.11f, 0.18f, 247, 247, 0.22f, Wave.Triangle, decay: 10);
        });
        d["menu"] = Make(0.06f, b => Tone(b, 0, 0.05f, 1200, 1200, 0.15f, Wave.Triangle, decay: 50));
        d["blip"] = Make(0.04f, b => Tone(b, 0, 0.03f, 700, 640, 0.06f, Wave.Triangle, decay: 60));
        d["select"] = Make(0.2f, b =>
        {
            Tone(b, 0, 0.07f, 660, 660, 0.2f, Wave.Triangle, decay: 25);
            Tone(b, 0.06f, 0.12f, 990, 990, 0.2f, Wave.Triangle, decay: 18);
        });
        d["step"] = Make(0.05f, b => Noise(b, 0, 0.04f, 0.25f, 1200, 500, decay: 70, seed: 25));
        d["bleat"] = Make(0.6f, b =>
        {
            Tone(b, 0, 0.18f, 360, 400, 0.22f, Wave.Saw, attack: 0.02f, decay: 4, vibratoHz: 22, vibratoDepth: 25);
            Tone(b, 0.17f, 0.4f, 400, 330, 0.22f, Wave.Saw, attack: 0.02f, decay: 4, vibratoHz: 24, vibratoDepth: 30);
        });
        d["sleep"] = Make(2.2f, b =>
        {
            int[] notes = { 74, 78, 81, 86, 90 };
            for (int i = 0; i < notes.Length; i++) Bell(b, (int)(i * 0.18f * Rate), Midi(notes[i]), 1.8f, 0.18f);
            Reverb(b, 0.4f);
        });
        d["morning"] = Make(2.2f, b =>
        {
            int[] notes = { 74, 81, 79, 83, 86 };
            for (int i = 0; i < notes.Length; i++) Pluck(b, (int)(i * 0.14f * Rate), Midi(notes[i]), 1.4f, 0.2f);
            Reverb(b, 0.35f);
        });
        d["chirp"] = Make(0.5f, b =>
        {
            var r = new Random(12);
            for (int i = 0; i < 3; i++)
            {
                float f = 3000 + (float)r.NextDouble() * 900;
                Tone(b, i * 0.11f, 0.07f, f, f * 1.3f, 0.12f, decay: 25);
            }
        });
        d["door"] = Make(0.5f, b =>
        {
            Tone(b, 0, 0.35f, 220, 340, 0.12f, Wave.Saw, attack: 0.05f, decay: 3, vibratoHz: 40, vibratoDepth: 12);
            Noise(b, 0.3f, 0.12f, 0.5f, 600, 200, decay: 30, seed: 27);
        });
        d["pet"] = Make(0.4f, b =>
        {
            Tone(b, 0, 0.12f, 784, 784, 0.18f, decay: 12);
            Tone(b, 0.1f, 0.25f, 1047, 1047, 0.18f, decay: 8);
        });
        return d;
    }

    public static float[] RainLoop()
    {
        var b = Buffer(4.5f);
        Noise(b, 0, 4.5f, 0.55f, 2600, 2600, attack: 0.001f, decay: 0, seed: 31);
        var r = new Random(5);
        for (int i = 0; i < 160; i++)
        {
            float t = (float)r.NextDouble() * 4.3f;
            Noise(b, t, 0.03f, 0.25f, 5000, 3000, decay: 90, highpass: true, seed: 100 + i);
        }
        return MakeLoop(b, 0.5f);
    }

    public static float[] WindLoop()
    {
        var b = Buffer(6.5f);
        Noise(b, 0, 6.5f, 0.9f, 400, 400, attack: 0.001f, decay: 0, seed: 33);
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            b[i] *= 0.5f + 0.5f * MathF.Sin(t * 0.9f) * MathF.Sin(t * 0.37f + 1);
        }
        return MakeLoop(b, 0.8f);
    }

    public static float[] CricketLoop()
    {
        var b = Buffer(4.4f);
        var r = new Random(14);
        float t = 0;
        while (t < 4.2f)
        {
            for (int p = 0; p < 3; p++) Tone(b, t + p * 0.045f, 0.03f, 4400, 4500, 0.06f, decay: 40);
            t += 0.35f + (float)r.NextDouble() * 0.4f;
        }
        return MakeLoop(b, 0.3f);
    }
}
