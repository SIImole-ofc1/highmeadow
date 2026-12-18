using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// The sounds of a good time: clapping, a high five's slap, a cheer, a gulp of beer and a happy
/// "ahh", a lighter's flick and a slow breath of smoke, a cough, meat sizzling on a stick, and
/// strummed guitar chords (each a chord down and up, six strings a few milliseconds apart).
/// </summary>
public static class LifeSounds
{
    static float[] Make(float seconds, Action<float[]> paint)
    {
        var b = Buffer(seconds);
        paint(b);
        return b;
    }

    /// <summary>The guitar's chords, as MIDI notes from the low string up: C, G, Am, F, Em, D, E, A.</summary>
    public static readonly int[][] Chords =
    {
        new[] { 48, 52, 55, 60, 64 }, new[] { 43, 47, 50, 55, 59, 67 }, new[] { 45, 52, 57, 60, 64 },
        new[] { 41, 48, 53, 57, 60, 65 }, new[] { 40, 47, 52, 55, 59, 64 }, new[] { 50, 57, 62, 66 },
        new[] { 40, 47, 52, 56, 59, 64 }, new[] { 45, 52, 57, 61, 64 },
    };

    public static void Add(Dictionary<string, float[]> d)
    {
        d["clap"] = Make(0.16f, b =>
        {
            Band(b, 0, 0.012f, 0.5f, 900, 2600, attack: 0.001f, decay: 120, seed: 1201);
            Band(b, 0.009f, 0.12f, 0.55f, 1000, 3200, attack: 0.001f, decay: 38, seed: 1202);
        });
        d["highfive"] = Make(0.4f, b =>
        {
            Band(b, 0, 0.18f, 0.8f, 700, 3800, attack: 0.001f, decay: 28, seed: 1210);
            Tone(b, 0, 0.08f, 180, 90, 0.35f, decay: 40);
            Tone(b, 0.03f, 0.25f, 1568, 1568, 0.08f, Wave.Triangle, decay: 14);
            Tone(b, 0.06f, 0.25f, 2093, 2093, 0.06f, Wave.Triangle, decay: 14);
            Reverb(b, 0.12f);
        });
        d["cheer"] = Make(0.6f, b =>
        {
            Syllable(b, 0, 0.5f, 260, 400, 2100, 0.3f);
            Tone(b, 0, 0.5f, 260, 420, 0.06f, Wave.Triangle, attack: 0.02f, decay: 3);
            Reverb(b, 0.15f);
        });
        d["gulp"] = Make(0.5f, b =>
        {
            for (int i = 0; i < 2; i++)
            {
                Tone(b, i * 0.2f, 0.12f, 160, 340, 0.3f, attack: 0.01f, decay: 20);
                Noise(b, i * 0.2f + 0.02f, 0.06f, 0.12f, 700, 300, decay: 40, seed: 1220 + i);
            }
        });
        d["ahh"] = Make(0.6f, b => Syllable(b, 0, 0.55f, 190, 760, 1150, 0.28f));
        d["hic"] = Make(0.2f, b => Tone(b, 0, 0.12f, 420, 760, 0.25f, Wave.Triangle, attack: 0.002f, decay: 30));
        d["lighter"] = Make(0.5f, b =>
        {
            Band(b, 0, 0.03f, 0.5f, 2500, 7000, attack: 0.001f, decay: 90, seed: 1230);
            Noise(b, 0.04f, 0.4f, 0.18f, 1800, 600, attack: 0.02f, decay: 6, seed: 1231);
        });
        d["exhale"] = Make(1.1f, b => Noise(b, 0, 1.0f, 0.16f, 1400, 600, attack: 0.15f, decay: 3, seed: 1240));
        d["cough"] = Make(0.6f, b =>
        {
            for (int i = 0; i < 2; i++)
            {
                Band(b, i * 0.22f, 0.15f, 0.35f, 300, 1800, attack: 0.004f, decay: 18, seed: 1250 + i);
                Tone(b, i * 0.22f, 0.12f, 160, 120, 0.15f, Wave.Saw, attack: 0.004f, decay: 20);
            }
        });
        d["sizzle"] = Make(1.2f, b => Noise(b, 0, 1.2f, 0.16f, 5200, 3800, attack: 0.05f, decay: 1.5f, highpass: true, seed: 1260));
        d["sniff"] = Make(0.4f, b => Noise(b, 0, 0.3f, 0.12f, 3000, 1800, attack: 0.08f, decay: 8, highpass: true, seed: 1270));
        d["laugh"] = Make(0.7f, b =>
        {
            for (int i = 0; i < 4; i++) Syllable(b, i * 0.14f, 0.1f, 250 - i * 8, 760, 1300, 0.22f);
        });
        d["snore"] = Make(1.4f, b =>
        {
            Tone(b, 0, 0.9f, 80, 70, 0.22f, Wave.Saw, attack: 0.3f, decay: 2, vibratoHz: 30, vibratoDepth: 10);
            Noise(b, 0.9f, 0.4f, 0.06f, 1200, 800, attack: 0.1f, decay: 6, seed: 1280);
        });
        d["grumble"] = Make(0.6f, b => Tone(b, 0, 0.55f, 120, 95, 0.25f, Wave.Saw, attack: 0.02f, decay: 4, vibratoHz: 18, vibratoDepth: 12));
        d["sparkle"] = Make(0.5f, b =>
        {
            Bell(b, 0, 2093, 0.4f, 0.12f);
            Bell(b, (int)(0.07f * Rate), 2637, 0.4f, 0.1f);
            Bell(b, (int)(0.14f * Rate), 3136, 0.35f, 0.08f);
        });
        for (int c = 0; c < Chords.Length; c++)
        {
            int ci = c;
            d[$"strum{c}"] = Make(1.6f, b => Strum(b, Chords[ci], down: true));
            d[$"strumup{c}"] = Make(1.2f, b => Strum(b, Chords[ci], down: false));
        }
    }

    static void Strum(float[] b, int[] notes, bool down)
    {
        int n = notes.Length;
        for (int i = 0; i < n; i++)
        {
            int k = down ? i : n - 1 - i;
            float amp = down ? 0.15f : 0.1f;
            Pluck(b, (int)(i * (down ? 0.014f : 0.009f) * Rate), Midi(notes[k]), down ? 1.5f : 1.1f, amp, down ? 0.8f : 1.1f);
        }
        Band(b, 0, 0.03f, 0.05f, 2000, 5000, attack: 0.001f, decay: 60, seed: 1290 + notes[0]);
    }
}
