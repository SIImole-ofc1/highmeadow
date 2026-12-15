using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// Far-off cries in the ruins, and the sounds of the faint screen: tape static, a heart cracking,
/// a heart mending, and the low sting as the picture goes.
/// </summary>
public static class RuinSounds
{
    static float[] Make(float seconds, Action<float[]> paint)
    {
        var b = Buffer(seconds);
        paint(b);
        return b;
    }

    /// <summary>Takes the top off: far away, through stone.</summary>
    static void Muffle(float[] b, float k)
    {
        float lp = 0;
        for (int i = 0; i < b.Length; i++)
        {
            lp += (b[i] - lp) * k;
            b[i] = lp;
        }
    }

    public static void Add(Dictionary<string, float[]> d)
    {
        // A scream somewhere deep in the halls: a voice rising, breaking and falling away.
        d["farscream"] = Make(1.6f, b =>
        {
            Tone(b, 0, 0.55f, 560, 900, 0.2f, Wave.Saw, attack: 0.09f, decay: 1.2f, vibratoHz: 7, vibratoDepth: 0.03f);
            Tone(b, 0.5f, 0.9f, 880, 380, 0.17f, Wave.Saw, attack: 0.02f, decay: 2.6f, vibratoHz: 9, vibratoDepth: 0.05f);
            Tone(b, 0, 1.3f, 840, 600, 0.06f, Wave.Sine, attack: 0.1f, decay: 2f, vibratoHz: 6, vibratoDepth: 0.04f);
            Band(b, 0, 1.2f, 0.05f, 1400, 3200, attack: 0.08f, decay: 2.4f, seed: 901);
            Muffle(b, 0.22f);
        });
        // A long low moan, as if from under the floor.
        d["farmoan"] = Make(2.4f, b =>
        {
            Tone(b, 0, 2.2f, 150, 104, 0.26f, Wave.Saw, attack: 0.4f, decay: 1.1f, vibratoHz: 4, vibratoDepth: 0.04f);
            Tone(b, 0.2f, 1.9f, 226, 160, 0.09f, Wave.Triangle, attack: 0.5f, decay: 1.3f, vibratoHz: 3, vibratoDepth: 0.05f);
            Noise(b, 0, 2f, 0.05f, 400, 250, attack: 0.5f, decay: 1.2f, seed: 903);
            Muffle(b, 0.12f);
        });

        // A heartbeat, heard from inside: lub-dub.
        d["heartbeat"] = Make(0.5f, b =>
        {
            Tone(b, 0, 0.16f, 66, 46, 0.55f, Wave.Sine, attack: 0.004f, decay: 22);
            Tone(b, 0.17f, 0.14f, 60, 44, 0.38f, Wave.Sine, attack: 0.004f, decay: 26);
            Muffle(b, 0.3f);
        });

        // The faint screen.
        d["vhs"] = Make(0.5f, b =>
        {
            Noise(b, 0, 0.45f, 0.22f, 5000, 3000, attack: 0.002f, decay: 7, highpass: true, seed: 911);
            Band(b, 0, 0.4f, 0.12f, 800, 6000, attack: 0.002f, decay: 9, seed: 912);
            Tone(b, 0, 0.45f, 60, 58, 0.08f, Wave.Square, attack: 0.002f, decay: 6);     // mains hum through the tape
            for (int i = 0; i < b.Length; i++)
                if ((i / 700) % 3 == 1) b[i] *= 0.35f;                                      // the picture rolling
        });
        d["deathsting"] = Make(2.2f, b =>
        {
            Tone(b, 0, 2f, 58, 44, 0.42f, Wave.Sine, attack: 0.005f, decay: 1.6f);
            Tone(b, 0, 1.6f, 116, 88, 0.12f, Wave.Saw, attack: 0.01f, decay: 2.2f);
            Tone(b, 0.02f, 1.8f, 233, 231, 0.07f, Wave.Triangle, attack: 0.2f, decay: 1.5f);   // a sour cluster on top
            Tone(b, 0.02f, 1.8f, 247, 245, 0.07f, Wave.Triangle, attack: 0.2f, decay: 1.5f);
            Muffle(b, 0.35f);
        });
        d["heartbreak"] = Make(0.9f, b =>
        {
            Band(b, 0, 0.05f, 0.45f, 2200, 7000, attack: 0.001f, decay: 70, seed: 921);       // the crack
            Tone(b, 0, 0.35f, 260, 70, 0.4f, Wave.Triangle, attack: 0.002f, decay: 12);      // the thud
            Tone(b, 0.005f, 0.12f, 1900, 1250, 0.12f, Wave.Sine, attack: 0.001f, decay: 30);  // glassy
            Band(b, 0.14f, 0.05f, 0.3f, 1800, 6000, attack: 0.001f, decay: 80, seed: 922);    // and it splits
            Tone(b, 0.14f, 0.5f, 140, 50, 0.25f, Wave.Sine, attack: 0.003f, decay: 7);
        });
        d["heartmend"] = Make(1.3f, b =>
        {
            float[] notes = { 523.3f, 659.3f, 784f, 1046.5f, 1318.5f };
            for (int i = 0; i < notes.Length; i++)
            {
                Tone(b, i * 0.08f, 0.9f, notes[i], notes[i], 0.13f, Wave.Triangle, attack: 0.004f, decay: 4.5f);
                Tone(b, i * 0.08f, 0.6f, notes[i] * 2, notes[i] * 2, 0.04f, Wave.Sine, attack: 0.004f, decay: 6);
            }
            Band(b, 0.2f, 0.9f, 0.05f, 4000, 9000, attack: 0.15f, decay: 4, seed: 923);       // the shimmer
            Tone(b, 0, 0.5f, 130, 196, 0.2f, Wave.Sine, attack: 0.02f, decay: 5);            // a warm swell underneath
        });
    }
}
