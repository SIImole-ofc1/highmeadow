using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// The sounds of magic: a crackle for the spark, a rushing roar for the fireball and its boom,
/// a glassy ring for frost, a fizzle when a bolt dies on nothing, and soft chimes for mending and bloom.
/// </summary>
public static class MagicSounds
{
    public static void Add(Dictionary<string, float[]> d)
    {
        static float[] Make(float seconds, Action<float[]> paint)
        {
            var b = Buffer(seconds);
            paint(b);
            return b;
        }

        d["spark"] = Make(0.28f, b =>
        {
            Tone(b, 0, 0.22f, 1400, 2600, 0.16f, Wave.Square, decay: 14, vibratoHz: 60, vibratoDepth: 180);
            for (int i = 0; i < 5; i++) Noise(b, i * 0.03f, 0.02f, 0.22f, 7000, 5000, decay: 160, highpass: true, seed: 400 + i);
        });
        d["fireball"] = Make(0.5f, b =>
        {
            Noise(b, 0, 0.45f, 0.45f, 400, 1800, attack: 0.04f, decay: 6, seed: 410);
            Tone(b, 0, 0.35f, 140, 220, 0.18f, Wave.Saw, attack: 0.03f, decay: 7);
        });
        d["boom"] = Make(0.9f, b =>
        {
            Noise(b, 0, 0.8f, 0.8f, 1600, 120, attack: 0.002f, decay: 5, seed: 420);
            Tone(b, 0, 0.6f, 110, 40, 0.5f, decay: 6);
            Noise(b, 0.05f, 0.4f, 0.2f, 5000, 2000, decay: 10, highpass: true, seed: 421);
        });
        d["frost"] = Make(0.6f, b =>
        {
            Tone(b, 0, 0.5f, 2100, 1800, 0.14f, Wave.Sine, decay: 7);
            Tone(b, 0.02f, 0.45f, 3150, 2900, 0.08f, Wave.Sine, decay: 8);
            Noise(b, 0, 0.18f, 0.2f, 6000, 3500, decay: 20, highpass: true, seed: 430);
            Reverb(b, 0.25f);
        });
        d["shatter"] = Make(0.45f, b =>
        {
            for (int i = 0; i < 6; i++)
            {
                float t = i * 0.035f;
                Tone(b, t, 0.12f, 2400 + i * 310, 2200 + i * 250, 0.09f, Wave.Triangle, decay: 30);
                Noise(b, t, 0.03f, 0.2f, 8000, 5000, decay: 120, highpass: true, seed: 440 + i);
            }
        });
        d["fizzle"] = Make(0.35f, b =>
        {
            Noise(b, 0, 0.3f, 0.3f, 3000, 600, decay: 10, highpass: true, seed: 450);
            Tone(b, 0, 0.2f, 900, 300, 0.08f, Wave.Triangle, decay: 14);
        });
        d["mend"] = Make(1.2f, b =>
        {
            int[] notes = { 72, 76, 79, 84 };
            for (int i = 0; i < notes.Length; i++) Bell(b, (int)(i * 0.09f * Rate), Midi(notes[i]), 0.7f, 0.22f);
            Tone(b, 0, 0.9f, Midi(60), Midi(60), 0.06f, Wave.Sine, attack: 0.2f, decay: 3);
            Reverb(b, 0.35f);
        });
        d["bloom"] = Make(1.1f, b =>
        {
            int[] notes = { 67, 71, 74, 79, 83 };
            for (int i = 0; i < notes.Length; i++) Pluck(b, (int)(i * 0.06f * Rate), Midi(notes[i]), 0.6f, 0.18f, 0.6f);
            Noise(b, 0, 0.5f, 0.1f, 1200, 3000, attack: 0.15f, decay: 4, seed: 460);
            Reverb(b, 0.3f);
        });
        d["nomana"] = Make(0.3f, b =>
        {
            Tone(b, 0, 0.12f, 300, 260, 0.14f, Wave.Triangle, decay: 18);
            Tone(b, 0.12f, 0.14f, 240, 200, 0.14f, Wave.Triangle, decay: 18);
        });
    }
}
