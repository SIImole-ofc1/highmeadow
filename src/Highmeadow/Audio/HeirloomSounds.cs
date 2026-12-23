using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>The sounds of the things there's only one of: the broom, the shield, the little moon, the badger and his whistle.</summary>
public static class HeirloomSounds
{
    public static void Add(Dictionary<string, float[]> d)
    {
        static float[] Make(float seconds, Action<float[]> paint)
        {
            var b = Buffer(seconds);
            paint(b);
            return b;
        }

        // Up on the broom: a sweep of straw through the air, and three notes going up with it.
        d["broomup"] = Make(1.1f, b =>
        {
            Band(b, 0, 0.55f, 0.4f, 500, 3600, attack: 0.12f, decay: 5, seed: 901);
            int[] notes = { 69, 74, 78, 81 };
            for (int i = 0; i < notes.Length; i++) Bell(b, (int)((0.08f + i * 0.08f) * Rate), Midi(notes[i]), 0.8f, 0.11f);
            Reverb(b, 0.3f);
        });
        d["broomdown"] = Make(0.8f, b =>
        {
            Band(b, 0, 0.45f, 0.34f, 2600, 420, attack: 0.03f, decay: 6, seed: 902);
            int[] notes = { 78, 74, 69 };
            for (int i = 0; i < notes.Length; i++) Bell(b, (int)((0.02f + i * 0.08f) * Rate), Midi(notes[i]), 0.6f, 0.09f);
        });
        // The shield takes the blow, and later has its breath back.
        d["shieldtakes"] = Make(1.0f, b =>
        {
            Tone(b, 0, 0.1f, 170, 90, 0.5f, Wave.Triangle, attack: 0.001f, decay: 30);
            Noise(b, 0, 0.05f, 0.35f, 4200, 1500, decay: 60, seed: 905);
            foreach (var (f, a) in new[] { (523f, 0.22f), (1244f, 0.14f), (1975f, 0.09f), (2960f, 0.05f) }) Tone(b, 0.002f, 0.9f, f, f * 0.997f, a, attack: 0.001f, decay: 5.5f);
        });
        d["shieldready"] = Make(0.7f, b =>
        {
            Tone(b, 0, 0.6f, 784, 788, 0.12f, attack: 0.12f, decay: 5);
            Tone(b, 0.08f, 0.6f, 1175, 1175, 0.09f, attack: 0.1f, decay: 5);
        });
        // The sword that breaks the dawn: a bright sheet of light going out over the grass.
        d["dawnwave"] = Make(0.55f, b =>
        {
            Band(b, 0, 0.4f, 0.24f, 1800, 7000, attack: 0.02f, decay: 9, seed: 908);
            Tone(b, 0, 0.4f, 1046, 1568, 0.1f, attack: 0.01f, decay: 8);
            Tone(b, 0.02f, 0.4f, 1318, 1976, 0.07f, attack: 0.01f, decay: 8);
        });
        // Two soft notes up when the moon wakes, and down again with a yawn when it goes to bed.
        d["moonup"] = Make(1.2f, b =>
        {
            Bell(b, 0, Midi(76), 1.0f, 0.13f);
            Bell(b, (int)(0.2f * Rate), Midi(83), 1.0f, 0.12f);
            Reverb(b, 0.4f);
        });
        d["moondown"] = Make(1.3f, b =>
        {
            Tone(b, 0, 0.5f, 520, 330, 0.09f, Wave.Triangle, attack: 0.16f, decay: 3, vibratoHz: 5, vibratoDepth: 6);
            Bell(b, (int)(0.42f * Rate), Midi(71), 0.8f, 0.09f);
            Reverb(b, 0.35f);
        });
        // A wooden whistle, two notes, a bit breathy; and somebody small with a wet nose.
        d["badgerwhistle"] = Make(0.9f, b =>
        {
            Tone(b, 0, 0.2f, 1240, 1290, 0.2f, attack: 0.02f, decay: 2, vibratoHz: 9, vibratoDepth: 14);
            Tone(b, 0.26f, 0.42f, 1650, 1600, 0.2f, attack: 0.02f, decay: 3, vibratoHz: 9, vibratoDepth: 18);
            Band(b, 0, 0.2f, 0.06f, 2000, 5000, attack: 0.02f, decay: 5, seed: 911);
            Band(b, 0.26f, 0.4f, 0.06f, 2000, 5000, attack: 0.02f, decay: 5, seed: 912);
        });
        d["snuffle"] = Make(0.6f, b =>
        {
            for (int i = 0; i < 4; i++) Band(b, i * 0.12f, 0.07f, 0.26f, 500, 1900, attack: 0.012f, decay: 34, seed: 915 + i);
        });
    }
}
