using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>The sounds of the quests: a new one, one more thing ticked off, everything there, the seal, and the pay.</summary>
public static class QuestSounds
{
    public static void Add(Dictionary<string, float[]> d)
    {
        static float[] Make(float seconds, Action<float[]> paint)
        {
            var b = Buffer(seconds);
            paint(b);
            return b;
        }

        // Taking one on: a pen across paper, and two friendly notes.
        d["questnew"] = Make(1.2f, b =>
        {
            for (int i = 0; i < 3; i++) Band(b, 0.02f + i * 0.1f, 0.08f, 0.16f, 2600, 5200, attack: 0.02f, decay: 18, seed: 931 + i);
            Bell(b, (int)(0.3f * Rate), Midi(72), 0.9f, 0.13f);
            Bell(b, (int)(0.44f * Rate), Midi(79), 1.0f, 0.13f);
            Reverb(b, 0.3f);
        });
        // One more: a tick with a pencil, and a small high note.
        d["queststep"] = Make(0.45f, b =>
        {
            Band(b, 0, 0.04f, 0.2f, 3000, 5600, attack: 0.004f, decay: 40, seed: 935);
            Band(b, 0.05f, 0.07f, 0.24f, 2400, 6000, attack: 0.01f, decay: 26, seed: 936);
            Bell(b, (int)(0.06f * Rate), Midi(88), 0.35f, 0.07f);
        });
        // Everything's there: three notes that want to go home.
        d["questready"] = Make(1.5f, b =>
        {
            int[] notes = { 74, 78, 81 };
            for (int i = 0; i < notes.Length; i++)
            {
                Bell(b, (int)(i * 0.13f * Rate), Midi(notes[i]), 1.1f, 0.13f);
                Bell(b, (int)(i * 0.13f * Rate), Midi(notes[i] + 12), 0.6f, 0.04f);
            }
            Reverb(b, 0.35f);
        });
        // The pay: a small band, up the steps and home, with a roll of coins under it.
        d["questdone"] = Make(2.6f, b =>
        {
            (float At, int Note, float For)[] tune = { (0, 67, 0.16f), (0.15f, 72, 0.16f), (0.3f, 76, 0.16f), (0.45f, 79, 0.34f), (0.78f, 77, 0.16f), (0.93f, 79, 1.2f) };
            foreach (var (at, note, len) in tune)
            {
                Tone(b, at, len + 0.12f, Midi(note), Midi(note), 0.12f, Wave.Triangle, attack: 0.012f, decay: 1.6f, vibratoHz: 5, vibratoDepth: 3);
                Tone(b, at, len + 0.1f, Midi(note - 12), Midi(note - 12), 0.07f, Wave.Triangle, attack: 0.012f, decay: 2);
                Bell(b, (int)(at * Rate), Midi(note + 12), len + 0.4f, 0.05f);
            }
            foreach (int n in new[] { 60, 64, 67 }) Tone(b, 0.93f, 1.4f, Midi(n), Midi(n), 0.055f, Wave.Triangle, attack: 0.03f, decay: 1.6f);
            for (int i = 0; i < 9; i++) Bell(b, (int)((0.95f + i * 0.07f) * Rate), 3100 + i * 7 % 5 * 260, 0.16f, 0.035f);
            Reverb(b, 0.28f);
        });
        // Something hidden, found: up a little staircase nobody has walked for years, and a door opens at the top.
        d["questfind"] = Make(2.4f, b =>
        {
            int[] steps = { 62, 65, 69, 74, 77, 81 };
            for (int i = 0; i < steps.Length; i++) Bell(b, (int)((0.05f + i * 0.085f) * Rate), Midi(steps[i]), 0.9f, 0.075f + i * 0.007f);
            foreach (int n in new[] { 62, 69, 78, 81 }) Tone(b, 0.6f, 1.4f, Midi(n), Midi(n), 0.055f, Wave.Triangle, attack: 0.05f, decay: 1.7f, vibratoHz: 5, vibratoDepth: 2);
            for (int i = 0; i < 6; i++) Bell(b, (int)((0.66f + i * 0.09f) * Rate), Midi(93 + i * 5 % 9), 0.4f, 0.028f);
            Reverb(b, 0.36f);
        });
        // Somebody else is here: a low string, and the hair on one's neck.
        d["queststir"] = Make(1.7f, b =>
        {
            Tone(b, 0, 1.5f, Midi(38), Midi(37), 0.2f, Wave.Triangle, attack: 0.02f, decay: 1.8f, vibratoHz: 7, vibratoDepth: 5);
            Tone(b, 0, 1.4f, Midi(44), Midi(43), 0.11f, Wave.Triangle, attack: 0.03f, decay: 2, vibratoHz: 6, vibratoDepth: 6);
            Band(b, 0, 0.5f, 0.16f, 180, 700, attack: 0.05f, decay: 6, seed: 951);
            Tone(b, 0.12f, 0.2f, 96, 48, 0.36f, Wave.Triangle, attack: 0.004f, decay: 15);
            Reverb(b, 0.3f);
        });
        // The seal goes down into the soft wax.
        d["seal"] = Make(0.5f, b =>
        {
            Tone(b, 0, 0.16f, 130, 62, 0.55f, Wave.Triangle, attack: 0.002f, decay: 22);
            Noise(b, 0, 0.05f, 0.24f, 1500, 500, decay: 60, seed: 941);
            Band(b, 0.04f, 0.16f, 0.12f, 300, 900, attack: 0.02f, decay: 20, seed: 942);
        });
    }
}
