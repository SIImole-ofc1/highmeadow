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
        // The stone golem: deep rumbles, grinding rock, a ground-shaking slam.
        d["golemwake"] = Make(1.6f, b =>
        {
            Noise(b, 0, 1.5f, 0.6f, 120, 300, attack: 0.4f, decay: 1.2f, seed: 600);           // the floor groaning
            Tone(b, 0, 1.4f, 45, 70, 0.4f, Wave.Saw, attack: 0.5f, decay: 1.5f, vibratoHz: 7, vibratoDepth: 6);
            var r = new Random(601);
            for (int i = 0; i < 14; i++)                                                         // pebbles tumbling off it
                Band(b, 0.2f + (float)r.NextDouble() * 1.2f, 0.03f, 0.16f, 900, 3000, attack: 0.001f, decay: 90, seed: 602 + i);
        });
        d["golemroar"] = Make(1.4f, b =>
        {
            Tone(b, 0, 1.3f, 70, 52, 0.45f, Wave.Saw, attack: 0.08f, decay: 1.8f, vibratoHz: 11, vibratoDepth: 9);
            Tone(b, 0, 1.2f, 105, 80, 0.25f, Wave.Square, attack: 0.1f, decay: 2, vibratoHz: 13, vibratoDepth: 8);
            Noise(b, 0, 1.3f, 0.45f, 200, 700, attack: 0.1f, decay: 1.6f, seed: 620);
            Reverb(b, 0.3f);
        });
        d["rumble"] = Make(0.7f, b =>
        {
            Noise(b, 0, 0.65f, 0.45f, 90, 220, attack: 0.15f, decay: 3, seed: 630);
            Tone(b, 0, 0.6f, 50, 62, 0.3f, Wave.Triangle, attack: 0.2f, decay: 3);
        });
        d["slam"] = Make(1.1f, b =>
        {
            Tone(b, 0, 0.6f, 85, 32, 0.8f, decay: 5);                                           // the thud
            Noise(b, 0, 0.9f, 0.8f, 900, 90, attack: 0.002f, decay: 4.5f, seed: 640);           // the floor cracking
            var r = new Random(641);
            for (int i = 0; i < 10; i++) Band(b, 0.05f + (float)r.NextDouble() * 0.6f, 0.03f, 0.2f, 700, 2600, attack: 0.001f, decay: 80, seed: 642 + i);
            Reverb(b, 0.25f);
        });
        d["stonehit"] = Make(0.25f, b =>
        {
            Tone(b, 0, 0.12f, 900, 780, 0.25f, Wave.Triangle, attack: 0.001f, decay: 40);
            Noise(b, 0, 0.08f, 0.45f, 3500, 1200, decay: 60, seed: 650);
            Tone(b, 0, 0.15f, 130, 90, 0.35f, decay: 30);
        });
        d["golemdie"] = Make(2.2f, b =>
        {
            Tone(b, 0, 1.0f, 60, 30, 0.6f, Wave.Saw, attack: 0.02f, decay: 2.5f, vibratoHz: 9, vibratoDepth: 8);
            var r = new Random(660);
            for (int i = 0; i < 9; i++)                                                          // great lumps falling off
            {
                float t = (float)r.NextDouble() * 1.4f;
                Tone(b, t, 0.3f, 110 - i * 5, 50, 0.4f, decay: 12);
                Noise(b, t, 0.25f, 0.35f, 1600, 300, decay: 14, seed: 661 + i);
            }
            int[] notes = { 67, 71, 74, 79 };                                                     // and the flowers, a soft chime
            for (int i = 0; i < notes.Length; i++) Bell(b, (int)((1.3f + i * 0.1f) * Rate), Midi(notes[i]), 0.7f, 0.12f);
            Reverb(b, 0.35f);
        });
        d["throw"] = Make(0.3f, b =>
        {
            Noise(b, 0, 0.25f, 0.35f, 500, 2200, attack: 0.05f, decay: 9, seed: 560);
            Tone(b, 0, 0.08f, 140, 90, 0.3f, decay: 30);
        });
    }
}
