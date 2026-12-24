using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// The sounds of the valley: footsteps on each kind of ground, birds and small animals,
/// thunder far away, and the loops for rain outside and on the roof, lapping water and rustling leaves.
/// </summary>
public static class NatureSounds
{
    /// <summary>The surfaces a footstep can land on. Each has two takes, for the left and right foot.</summary>
    public static readonly string[] Surfaces = { "grass", "dirt", "wood", "stone", "snow", "sand", "soil", "wet" };

    public static void Add(Dictionary<string, float[]> d)
    {
        static float[] Make(float seconds, Action<float[]> paint)
        {
            var b = Buffer(seconds);
            paint(b);
            return b;
        }

        for (int v = 0; v < 2; v++)
        {
            int s = 300 + v * 37;
            string n = v == 0 ? "" : "2";
            d["step_grass" + n] = Make(0.12f, b =>
            {
                Band(b, 0, 0.1f, 0.2f, 900, 3400, attack: 0.012f, decay: 32, seed: s);   // blades brushing
                Noise(b, 0, 0.05f, 0.2f, 260, 150, decay: 60, seed: s + 1);              // the soft heel
            });
            d["step_dirt" + n] = Make(0.12f, b =>
            {
                Noise(b, 0, 0.06f, 0.32f, 420, 220, decay: 55, seed: s + 2);
                var r = new Random(s);
                for (int i = 0; i < 5; i++)
                    Band(b, 0.004f + (float)r.NextDouble() * 0.05f, 0.014f, 0.14f, 1800, 4200, attack: 0.001f, decay: 200, seed: s + 3 + i);
            });
            d["step_wood" + n] = Make(0.14f, b =>
            {
                Tone(b, 0, 0.12f, 190 - v * 14, 150 - v * 10, 0.26f, Wave.Triangle, attack: 0.002f, decay: 38);
                Noise(b, 0, 0.03f, 0.16f, 1600, 700, decay: 90, seed: s + 9);
            });
            d["step_stone" + n] = Make(0.1f, b =>
            {
                Band(b, 0, 0.03f, 0.22f, 1500, 5000, attack: 0.001f, decay: 120, seed: s + 10);
                Tone(b, 0, 0.05f, 520 + v * 40, 470, 0.07f, Wave.Triangle, attack: 0.001f, decay: 70);
                Noise(b, 0, 0.05f, 0.16f, 300, 200, decay: 60, seed: s + 11);
            });
            d["step_snow" + n] = Make(0.16f, b =>
            {
                var r = new Random(s + 50);
                for (int i = 0; i < 9; i++)
                    Band(b, (float)r.NextDouble() * 0.11f, 0.02f, 0.12f, 2200, 6500, attack: 0.002f, decay: 120, seed: s + 20 + i); // squeaky crystals
                Noise(b, 0, 0.12f, 0.22f, 500, 250, attack: 0.01f, decay: 22, seed: s + 30); // packing down
            });
            d["step_sand" + n] = Make(0.14f, b => Band(b, 0, 0.13f, 0.2f, 1200, 4500, attack: 0.02f, decay: 22, seed: s + 40));
            d["step_soil" + n] = Make(0.12f, b =>
            {
                Noise(b, 0, 0.09f, 0.32f, 380, 180, attack: 0.004f, decay: 35, seed: s + 41);
                Band(b, 0.01f, 0.03f, 0.06f, 1200, 3000, decay: 90, seed: s + 42);
            });
            d["step_water" + n] = Make(0.3f, b =>
            {
                Band(b, 0, 0.22f, 0.24f, 500 + v * 120, 2600, attack: 0.02f, decay: 16, seed: s + 60);    // the slosh
                Noise(b, 0, 0.1f, 0.22f, 300, 160, attack: 0.01f, decay: 30, seed: s + 61);              // the leg pushing through
                Tone(b, 0.05f, 0.05f, 620 + v * 90, 1100, 0.05f, attack: 0.004f, decay: 50);             // a bubble
                Band(b, 0.1f, 0.15f, 0.09f, 2500, 6500, attack: 0.01f, decay: 26, seed: s + 62);         // the drips
            });
            d["step_wet" + n] = Make(0.16f, b =>
            {
                Noise(b, 0, 0.07f, 0.26f, 500, 260, decay: 45, seed: s + 43);
                Tone(b, 0.015f, 0.06f, 700 + v * 80, 1300, 0.06f, attack: 0.003f, decay: 45); // a little squelch
                Band(b, 0.02f, 0.1f, 0.11f, 1500, 5000, attack: 0.01f, decay: 30, seed: s + 44);
            });
        }

        // Birds.
        d["bird_trill"] = Make(1.1f, b =>
        {
            var r = new Random(201);
            float f = 4300;
            for (int i = 0; i < 11; i++)
            {
                Tone(b, i * 0.075f, 0.05f, f, f * 0.82f, 0.12f, attack: 0.004f, decay: 30);
                f *= 0.975f + (float)r.NextDouble() * 0.02f;
            }
            Tone(b, 0.86f, 0.18f, 3000, 4200, 0.11f, attack: 0.01f, decay: 12); // a flourish at the end
        });
        d["bird_whistle"] = Make(0.9f, b => // a clear, falling "fee-bee"
        {
            Tone(b, 0, 0.3f, 3950, 3900, 0.15f, attack: 0.03f, decay: 4, vibratoHz: 6, vibratoDepth: 15);
            Tone(b, 0.36f, 0.42f, 3400, 3300, 0.14f, attack: 0.03f, decay: 4, vibratoHz: 6, vibratoDepth: 15);
        });
        d["bird_song"] = Make(1.5f, b => // a bright little carol
        {
            (float T, float D, float F0, float F1)[] notes =
            {
                (0, 0.14f, 2600, 3100), (0.2f, 0.12f, 3300, 2800), (0.42f, 0.16f, 2500, 3000),
                (0.66f, 0.12f, 3200, 3500), (0.86f, 0.15f, 2800, 2400), (1.1f, 0.18f, 3000, 3300),
            };
            foreach (var n in notes) Tone(b, n.T, n.D, n.F0, n.F1, 0.12f, attack: 0.012f, decay: 9, vibratoHz: 30, vibratoDepth: 60);
        });
        d["bird_coo"] = Make(1.6f, b => // a pigeon cooing in the trees
        {
            (float T, float D, float F)[] coo = { (0, 0.32f, 520), (0.42f, 0.5f, 560), (1.0f, 0.3f, 500) };
            foreach (var c in coo) Tone(b, c.T, c.D, c.F, c.F * 0.92f, 0.2f, attack: 0.08f, decay: 3, vibratoHz: 5, vibratoDepth: 6);
        });
        d["cuckoo"] = Make(1.25f, b => // cuck-oo, a third apart, soft as a wooden flute, with the wood giving it back
        {
            void Call(float at, float loud)
            {
                (float T, float D, float F0, float F1, float A, float Decay)[] notes = { (0, 0.17f, 655, 690, 0.24f, 5), (0.30f, 0.34f, 552, 536, 0.26f, 4) };
                foreach (var n in notes)
                {
                    Tone(b, at + n.T, n.D, n.F0, n.F1, n.A * loud, attack: 0.03f, decay: n.Decay);
                    Tone(b, at + n.T, n.D, n.F0 * 2, n.F1 * 2, n.A * 0.10f * loud, attack: 0.03f, decay: n.Decay + 3);
                    Tone(b, at + n.T, n.D, n.F0 * 3, n.F1 * 3, n.A * 0.035f * loud, attack: 0.02f, decay: n.Decay + 6);
                }
            }
            Call(0, 1);
            Call(0.21f, 0.17f);
            Call(0.43f, 0.07f);
        });
        d["crow"] = Make(1.2f, b =>
        {
            for (int i = 0; i < 3; i++) Syllable(b, i * 0.36f, 0.26f, 340 - i * 10, 950, 1700, 0.2f);
        });
        d["owl"] = Make(1.8f, b =>
        {
            (float T, float D)[] hoo = { (0, 0.38f), (0.62f, 0.16f), (0.84f, 0.5f) };
            foreach (var h in hoo) Tone(b, h.T, h.D, 390, 355, 0.22f, attack: 0.06f, decay: 2.5f, vibratoHz: 7, vibratoDepth: 5);
        });
        d["woodpecker"] = Make(0.8f, b =>
        {
            for (int i = 0; i < 14; i++)
            {
                float t = i * 0.045f, fade = 1 - i / 18f;
                Band(b, t, 0.02f, 0.28f * fade, 700, 2600, attack: 0.001f, decay: 160, seed: 220 + i);
                Tone(b, t, 0.02f, 900, 800, 0.05f * fade, Wave.Triangle, attack: 0.001f, decay: 120);
            }
        });
        d["flutter"] = Make(0.45f, b =>
        {
            for (int i = 0; i < 8; i++) Band(b, i * 0.05f, 0.04f, 0.2f * (1 - i / 10f), 600, 2400, attack: 0.008f, decay: 50, seed: 240 + i);
        });

        // Small animals.
        d["frog"] = Make(0.6f, b => // ribbit
        {
            for (int p = 0; p < 2; p++)
                for (int i = 0; i < 6; i++)
                    Tone(b, p * 0.24f + i * 0.022f, 0.02f, 170 + p * 30, 160, 0.28f, Wave.Saw, attack: 0.002f, decay: 90);
        });
        d["duck"] = Make(0.6f, b =>
        {
            Syllable(b, 0, 0.17f, 300, 800, 1300, 0.26f);
            Syllable(b, 0.24f, 0.2f, 290, 750, 1250, 0.23f);
        });
        d["squirrel"] = Make(0.55f, b =>
        {
            for (int i = 0; i < 7; i++)
            {
                float t = i * 0.065f;
                Tone(b, t, 0.04f, 4800, 3800, 0.09f, attack: 0.002f, decay: 60);
                Band(b, t, 0.03f, 0.07f, 3000, 7000, decay: 120, seed: 260 + i);
            }
        });
        d["hop"] = Make(0.1f, b => Noise(b, 0, 0.07f, 0.3f, 240, 120, attack: 0.003f, decay: 50, seed: 270));
        d["hoof"] = Make(0.12f, b =>
        {
            Noise(b, 0, 0.05f, 0.34f, 350, 180, decay: 60, seed: 271);
            Band(b, 0, 0.02f, 0.1f, 1500, 4000, decay: 150, seed: 272);
        });
        d["snort"] = Make(0.35f, b => Band(b, 0, 0.3f, 0.28f, 300, 1400, attack: 0.01f, decay: 9, seed: 273));
        d["peck"] = Make(0.06f, b => Band(b, 0, 0.02f, 0.14f, 1500, 5000, attack: 0.001f, decay: 160, seed: 274));

        // Weather and water.
        d["thunder"] = Make(4.5f, b =>
        {
            Noise(b, 0, 4.4f, 0.9f, 160, 60, attack: 0.25f, decay: 0.9f, seed: 280);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                b[i] *= 0.55f + 0.45f * MathF.Sin(t * 5.3f) * MathF.Sin(t * 2.1f + 0.4f); // it rolls around the hills
            }
            Noise(b, 0.05f, 0.6f, 0.35f, 600, 120, attack: 0.02f, decay: 5, seed: 281);
        });
        d["thunderclap"] = Make(2.4f, b =>
        {
            // A tearing crack right overhead, then the boom underneath it.
            for (int i = 0; i < 5; i++) Noise(b, i * 0.025f, 0.08f, 0.7f, 4500, 1200, attack: 0.002f, decay: 30, seed: 285 + i);
            Noise(b, 0.04f, 2.2f, 1f, 300, 50, attack: 0.01f, decay: 1.6f, seed: 290);
            for (int i = 0; i < b.Length; i++) b[i] = MathF.Tanh(b[i] * 1.5f) * 0.8f;
        });
        d["drip"] = Make(0.2f, b => Tone(b, 0, 0.12f, 900, 1700, 0.16f, attack: 0.002f, decay: 40));
        d["splash"] = Make(0.4f, b =>
        {
            Band(b, 0, 0.3f, 0.24f, 800, 4000, attack: 0.01f, decay: 14, seed: 285);
            Tone(b, 0.02f, 0.1f, 500, 1200, 0.07f, decay: 30);
        });
    }

    /// <summary>Rain outdoors: a soft hiss, a patter of drops close by, and the odd fat drop off the leaves.</summary>
    public static float[] RainLoop()
    {
        var b = Buffer(8.6f);
        Band(b, 0, 8.6f, 0.3f, 400, 5000, attack: 0.001f, decay: 0, seed: 31);
        Noise(b, 0, 8.6f, 0.25f, 1100, 1100, attack: 0.001f, decay: 0, seed: 32);
        Swell(b, 0.85f, 0.15f, 0.31f);
        var r = new Random(5);
        for (int i = 0; i < 700; i++)
        {
            float t = (float)r.NextDouble() * 8.4f, lo = 1500 + (float)r.NextDouble() * 2500;
            Band(b, t, 0.018f, 0.04f + (float)r.NextDouble() * 0.12f, lo, lo * 2.2f, attack: 0.001f, decay: 160, seed: 100 + i);
        }
        for (int i = 0; i < 26; i++)
        {
            float f = 900 + (float)r.NextDouble() * 600;
            Tone(b, (float)r.NextDouble() * 8.3f, 0.07f, f, f * 1.6f, 0.035f, attack: 0.002f, decay: 50);
        }
        Normalize(b, 0.8f);
        return MakeLoop(b, 0.6f);
    }

    /// <summary>Rain heard from indoors: muffled, tapping on the roof, with a gutter dripping steadily.</summary>
    public static float[] RoofRainLoop()
    {
        var b = Buffer(7.6f);
        Noise(b, 0, 7.6f, 0.4f, 650, 650, attack: 0.001f, decay: 0, seed: 41);
        Swell(b, 0.8f, 0.2f, 0.23f);
        var r = new Random(6);
        for (int i = 0; i < 520; i++)
            Noise(b, (float)r.NextDouble() * 7.4f, 0.016f, 0.05f + (float)r.NextDouble() * 0.12f, 1900, 800, attack: 0.001f, decay: 170, seed: 400 + i);
        for (float t = 0.2f; t < 7.2f; t += 0.62f + (float)r.NextDouble() * 0.2f)
        {
            float f = 750 + (float)r.NextDouble() * 120;
            Tone(b, t, 0.1f, f, f * 1.55f, 0.05f, attack: 0.002f, decay: 38);
        }
        Normalize(b, 0.8f);
        return MakeLoop(b, 0.5f);
    }

    /// <summary>Water lapping at the shore, with a gurgle now and then.</summary>
    public static float[] WaterLoop()
    {
        var b = Buffer(7.2f);
        Noise(b, 0, 7.2f, 0.5f, 480, 480, attack: 0.001f, decay: 0, seed: 51);
        Band(b, 0, 7.2f, 0.12f, 900, 2600, attack: 0.001f, decay: 0, seed: 52);
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate, wave = MathF.Sin(t * MathF.Tau / 2.3f) * 0.5f + 0.5f;
            b[i] *= 0.25f + 0.75f * wave * wave;
        }
        var r = new Random(7);
        for (int i = 0; i < 16; i++)
        {
            float t = (float)r.NextDouble() * 7, f = 260 + (float)r.NextDouble() * 200;
            Tone(b, t, 0.08f, f, f * 2.1f, 0.05f, attack: 0.004f, decay: 30);
        }
        Normalize(b, 0.7f);
        return MakeLoop(b, 0.6f);
    }

    /// <summary>A breeze moving through the leaves, coming and going in gusts.</summary>
    /// <summary>
    /// Candles on a desk in a quiet room: the faint breathing hiss of the flames, a soft wavering
    /// flutter as the air moves, and now and then the tiny tick and pop of a wick.
    /// </summary>
    public static float[] CandleLoop()
    {
        const float len = 7.3f;
        var b = Buffer(len);
        Band(b, 0, len, 0.12f, 300, 1400, attack: 0.001f, decay: 0, seed: 141);
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float flutter = 0.55f + 0.25f * MathF.Sin(t * 2.3f) + 0.2f * MathF.Sin(t * 5.1f + 0.7f);
            b[i] *= flutter;
        }
        var rng = new Random(7);
        for (int n = 0; n < 9; n++)
        {
            float at = 0.3f + (float)rng.NextDouble() * (len - 0.6f);
            Band(b, at, 0.025f, 0.55f + (float)rng.NextDouble() * 0.35f, 1800, 7000, attack: 0.0005f, decay: 160, seed: 150 + n);
        }
        Normalize(b, 0.5f);
        return MakeLoop(b, 0.2f);
    }

    public static float[] LeavesLoop()
    {
        var b = Buffer(9.4f);
        Band(b, 0, 9.4f, 0.4f, 1400, 6000, attack: 0.001f, decay: 0, seed: 61);
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            float gust = 0.5f + 0.3f * MathF.Sin(t * 0.67f) + 0.2f * MathF.Sin(t * 1.9f + 1.3f);
            b[i] *= 0.15f + 0.85f * gust * gust;
        }
        Normalize(b, 0.6f);
        return MakeLoop(b, 1f);
    }

    /// <summary>
    /// A sprinkler at work: the hiss of the spray, the steady tick of the nozzle stepping round,
    /// and the quick rattle as it swings back to the start.
    /// </summary>
    public static float[] SprinklerLoop()
    {
        const float len = 4.8f;
        var b = Buffer(len);
        Band(b, 0, len, 0.22f, 2200, 8000, attack: 0.001f, decay: 0, seed: 83);
        int n = 0;
        for (float t = 0.05f; t < 3.6f; t += 0.18f, n++)
            Band(b, t, 0.05f, 0.5f, 1500, 5000, attack: 0.001f, decay: 70, seed: 90 + n);
        for (float t = 3.75f; t < 4.6f; t += 0.045f, n++)
            Band(b, t, 0.03f, 0.32f, 1800, 6000, attack: 0.001f, decay: 110, seed: 90 + n);
        Normalize(b, 0.6f);
        return MakeLoop(b, 0.15f);
    }

    /// <summary>Slowly raises and lowers a whole loop, so it breathes instead of droning.</summary>
    static void Swell(float[] b, float floor, float depth, float hz)
    {
        for (int i = 0; i < b.Length; i++)
            b[i] *= floor + depth * MathF.Sin(i / (float)Rate * MathF.Tau * hz);
    }
}
