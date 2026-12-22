using static Highmeadow.Audio.SignSounds;
using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>The title: letters that ring like the bars of a xylophone, boards tumbling down on their ropes, and the wind when we set off over the valley.</summary>
public static class TitleSounds
{
    /// <summary>The notes of the ten letters, from left to right: a scale without a wrong note in it.</summary>
    static readonly float[] Notes = { 261.63f, 293.66f, 329.63f, 392.00f, 440.00f, 523.25f, 587.33f, 659.26f, 783.99f, 880.00f };

    public static void Add(Dictionary<string, float[]> d)
    {
        for (int i = 0; i < Notes.Length; i++)
        {
            float f = Notes[i];
            int seed = 7300 + i;
            // A bar of hard wood, struck with something soft: its own note, the one two octaves up for a moment, and the wood.
            d[$"chime{i}"] = Make(1.1f, b =>
            {
                Tone(b, 0.001f, 1.0f, f, f, 0.30f, attack: 0.0018f, decay: 5.2f + i * 0.25f);
                Tone(b, 0.001f, 0.5f, f * 2, f * 2, 0.045f, attack: 0.002f, decay: 11);
                Tone(b, 0.001f, 0.22f, f * 3.98f, f * 3.98f, 0.085f, attack: 0.001f, decay: 26);
                Tone(b, 0.001f, 0.05f, f * 9.2f, f * 9.2f, 0.022f, attack: 0.0006f, decay: 90);
                Band(b, 0, 0.018f, 0.09f, 700, 2600, attack: 0.0006f, decay: 190, seed: seed);
                Reverb(b, 0.10f);
            });
        }
        // A board comes to the end of its ropes, against the one above it.
        d["boardclack"] = Make(0.3f, b =>
        {
            Knock(b, 0.001f, 0.85f, 0.86f, 7320);
            Knock(b, 0.030f, 0.34f, 1.10f, 7321);
            Tone(b, 0.001f, 0.12f, 172, 128, 0.16f, attack: 0.001f, decay: 30);
            Creak(b, 0.05f, 0.09f, 0.035f, 250, 300, 7322);
        });
        // The cord round the roll is undone, and the ropes run.
        d["boardsfall"] = Make(0.7f, b =>
        {
            Band(b, 0, 0.05f, 0.12f, 900, 3200, attack: 0.004f, decay: 50, seed: 7330);
            for (int i = 0; i < 22; i++) Band(b, 0.03f + i * 0.019f, 0.012f, 0.050f * (1 - i / 30f), 1300 + 40 * i, 4000, attack: 0.001f, decay: 210, seed: 7331 + i);
            Noise(b, 0.02f, 0.45f, 0.07f, 300, 1300, attack: 0.16f, decay: 7, seed: 7360);
        });
        // And they're rolled up again.
        d["boardsroll"] = Make(0.6f, b =>
        {
            for (int i = 0; i < 20; i++) Band(b, 0.004f + i * 0.017f, 0.012f, 0.024f + 0.0018f * i, 1600 + 70 * i, 4400, attack: 0.001f, decay: 210, seed: 7370 + i);
            Noise(b, 0, 0.34f, 0.07f, 420, 1700, attack: 0.12f, decay: 8, seed: 7395);
            Knock(b, 0.345f, 0.5f, 0.7f, 7396);
        });
        // The washing line pulled along: a pulley, and paper in the wind.
        d["lineslip"] = Make(0.5f, b =>
        {
            for (int i = 0; i < 9; i++) Tone(b, 0.004f + i * 0.026f, 0.020f, 1500 + 60 * MathF.Sin(i), 1380, 0.030f, attack: 0.001f, decay: 120);
            for (int i = 0; i < 12; i++) Band(b, i * 0.021f, 0.012f, 0.030f, 1500 + 50 * i, 4000, attack: 0.001f, decay: 200, seed: 7440 + i);
            Noise(b, 0.05f, 0.26f, 0.075f, 1400, 3800, attack: 0.07f, decay: 13, seed: 7460);
            Noise(b, 0.17f, 0.16f, 0.05f, 2000, 5200, attack: 0.03f, decay: 22, seed: 7461);
        });
        // Off over the valley: the wind takes hold, and roars past.
        d["setoff"] = Make(2.6f, b =>
        {
            Noise(b, 0, 2.3f, 0.30f, 220, 2100, attack: 1.35f, decay: 2.6f, seed: 7400);
            Noise(b, 0.25f, 1.9f, 0.16f, 900, 5200, attack: 1.10f, decay: 3.4f, seed: 7401);
            Tone(b, 0, 2.0f, 58, 96, 0.10f, attack: 0.9f, decay: 1.6f);
            // Grass, then leaves, go by.
            for (int i = 0; i < 26; i++) Band(b, 0.10f + i * 0.040f, 0.030f, 0.016f + 0.0026f * i, 1700 + 90 * i, 5200, attack: 0.004f, decay: 80, seed: 7410 + i);
            Reverb(b, 0.08f);
        });
    }
}
