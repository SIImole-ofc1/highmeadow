using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// The summoned bosses: a hive empress's angry buzz, a clockwork knight's ticking, a mole tyrant digging, a
/// shadow stag's bellow, a moon moth's chime, and the summoning itself: a swelling hum and a crack as the
/// boss answers.
/// </summary>
public static class SummonSounds
{
    static float[] Make(float seconds, Action<float[]> paint)
    {
        var b = Buffer(seconds);
        paint(b);
        return b;
    }

    public static void Add(Dictionary<string, float[]> d)
    {
        // A giant bee: a thick wavering buzz that swells and fades.
        d["buzz"] = Make(0.9f, b =>
        {
            Tone(b, 0, 0.85f, 150, 165, 0.2f, Wave.Saw, attack: 0.08f, decay: 2.2f, vibratoHz: 22, vibratoDepth: 0.06f);
            Tone(b, 0, 0.85f, 301, 330, 0.09f, Wave.Square, attack: 0.08f, decay: 2.4f, vibratoHz: 22, vibratoDepth: 0.06f);
            Noise(b, 0, 0.8f, 0.06f, 900, 1400, attack: 0.08f, decay: 2.5f, seed: 1701);
        });
        // Clockwork: a ratchet of hard little ticks and a spring's twang.
        d["tick"] = Make(0.7f, b =>
        {
            for (int i = 0; i < 6; i++)
            {
                Band(b, i * 0.08f, 0.015f, 0.35f, 2500, 6500, attack: 0.0005f, decay: 200, seed: 1710 + i);
                Tone(b, i * 0.08f, 0.04f, 1900 - i * 60, 1850 - i * 60, 0.06f, Wave.Triangle, attack: 0.0005f, decay: 80);
            }
            Tone(b, 0.5f, 0.2f, 240, 200, 0.12f, Wave.Triangle, attack: 0.002f, decay: 14, vibratoHz: 30, vibratoDepth: 0.04f);
        });
        // Claws in earth: crunching thuds and pattering soil.
        d["dig"] = Make(0.8f, b =>
        {
            for (int i = 0; i < 4; i++)
            {
                Noise(b, i * 0.15f, 0.12f, 0.4f, 700, 220, attack: 0.002f, decay: 28, seed: 1720 + i);
                Tone(b, i * 0.15f, 0.08f, 120, 70, 0.22f, attack: 0.001f, decay: 35);
            }
            Noise(b, 0.1f, 0.6f, 0.1f, 4000, 2500, attack: 0.05f, decay: 6, highpass: true, seed: 1729);
        });
        // A great stag's bellow: a long rough call that rises, then drops away into the dark.
        d["bellow"] = Make(1.6f, b =>
        {
            Tone(b, 0, 1.4f, 140, 210, 0.3f, Wave.Saw, attack: 0.12f, decay: 1.8f, vibratoHz: 7, vibratoDepth: 0.03f);
            Tone(b, 0.9f, 0.6f, 210, 95, 0.22f, Wave.Saw, attack: 0.02f, decay: 4);
            Noise(b, 0, 1.4f, 0.12f, 500, 900, attack: 0.1f, decay: 2, seed: 1730);
            Reverb(b, 0.35f);
        });
        // A moon moth: soft glassy chimes, one after another, ringing on.
        d["chime"] = Make(1.3f, b =>
        {
            float[] notes = { 1568, 1976, 2349, 2637 };
            for (int i = 0; i < notes.Length; i++)
                Tone(b, i * 0.07f, 1.0f, notes[i], notes[i], 0.08f, Wave.Sine, attack: 0.002f, decay: 4.5f);
            Reverb(b, 0.4f);
        });
        // The summoning: a low hum swelling under shimmering bells, then a crack as the boss answers.
        d["summon"] = Make(2.2f, b =>
        {
            Tone(b, 0, 1.6f, 55, 110, 0.32f, Wave.Saw, attack: 1.2f, decay: 0.5f, vibratoHz: 5, vibratoDepth: 0.05f);
            Tone(b, 0, 1.6f, 82, 165, 0.18f, Wave.Triangle, attack: 1.2f, decay: 0.5f);
            for (int i = 0; i < 8; i++) Tone(b, 0.3f + i * 0.15f, 0.5f, 880 + i * 220, 880 + i * 220, 0.04f, Wave.Sine, attack: 0.01f, decay: 6);
            Band(b, 1.55f, 0.08f, 0.6f, 800, 6000, attack: 0.001f, decay: 30, seed: 1740);
            Tone(b, 1.55f, 0.6f, 90, 40, 0.45f, attack: 0.002f, decay: 6);
            Reverb(b, 0.4f);
        });
    }
}
