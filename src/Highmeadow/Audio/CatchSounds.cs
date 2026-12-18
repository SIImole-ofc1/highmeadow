using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// The sounds of the new fishing and of the mimic: a nibble at the bobber, the strike (a whip of line and
/// a slap of water), the fish thrown out with a big splash, a little fanfare for holding it up, a fish
/// hung on the drying rack; and a chest that creaks, bursts, roars, and bites.
/// </summary>
public static class CatchSounds
{
    static float[] Make(float seconds, Action<float[]> paint)
    {
        var b = Buffer(seconds);
        paint(b);
        return b;
    }

    public static void Add(Dictionary<string, float[]> d)
    {
        d["nibble"] = Make(0.18f, b =>
        {
            Tone(b, 0, 0.06f, 700, 1100, 0.14f, decay: 40);
            Noise(b, 0.01f, 0.1f, 0.08f, 3500, 1800, decay: 30, seed: 1301);
        });
        d["fishhit"] = Make(0.6f, b =>
        {
            // The rod whipped back, the line singing tight, and the water slapping.
            Band(b, 0, 0.12f, 0.45f, 1800, 6500, attack: 0.002f, decay: 30, seed: 1310);
            Tone(b, 0.02f, 0.25f, 1200, 1900, 0.12f, Wave.Triangle, decay: 10);
            Noise(b, 0.05f, 0.35f, 0.45f, 2800, 700, decay: 9, seed: 1311);
            Tone(b, 0.04f, 0.12f, 140, 70, 0.4f, decay: 30);
            Reverb(b, 0.12f);
        });
        d["splashbig"] = Make(0.8f, b =>
        {
            Noise(b, 0, 0.5f, 0.55f, 3500, 600, decay: 6, seed: 1320);
            Noise(b, 0.08f, 0.4f, 0.25f, 5000, 2000, decay: 9, highpass: true, seed: 1321);
            Tone(b, 0, 0.15f, 220, 90, 0.3f, decay: 22);
            for (int i = 0; i < 5; i++) Tone(b, 0.25f + i * 0.07f, 0.05f, 900 + i * 140, 1500, 0.06f, decay: 40);
        });
        d["trophy"] = Make(1.0f, b =>
        {
            int[] notes = { 72, 76, 79, 84 };
            for (int i = 0; i < notes.Length; i++) Bell(b, (int)(i * 0.08f * Rate), Midi(notes[i]), 0.6f, 0.13f);
            Pluck(b, (int)(0.32f * Rate), Midi(88), 0.6f, 0.12f);
            Reverb(b, 0.25f);
        });
        d["hang"] = Make(0.35f, b =>
        {
            Band(b, 0, 0.18f, 0.25f, 400, 2200, attack: 0.01f, decay: 14, seed: 1330);
            Tone(b, 0.08f, 0.08f, 1500, 1300, 0.08f, Wave.Triangle, decay: 30);
        });

        // ── The mimic ──
        d["creak"] = Make(0.6f, b =>
        {
            for (int i = 0; i < 9; i++) Tone(b, i * 0.05f, 0.05f, 180 + i * 18, 160 + i * 22, 0.16f, Wave.Saw, attack: 0.004f, decay: 25);
            Noise(b, 0, 0.5f, 0.05f, 900, 500, decay: 4, seed: 1340);
        });
        d["chestburst"] = Make(0.5f, b =>
        {
            Band(b, 0, 0.1f, 0.6f, 300, 3000, attack: 0.001f, decay: 25, seed: 1341);
            for (int i = 0; i < 4; i++) Band(b, 0.05f + i * 0.06f, 0.05f, 0.25f, 600, 4000, attack: 0.001f, decay: 60, seed: 1342 + i);
            Tone(b, 0, 0.12f, 110, 55, 0.4f, decay: 25);
        });
        d["mimicroar"] = Make(0.9f, b =>
        {
            Syllable(b, 0, 0.8f, 95, 520, 900, 0.32f);
            Tone(b, 0, 0.8f, 70, 50, 0.22f, Wave.Saw, attack: 0.03f, decay: 3, vibratoHz: 28, vibratoDepth: 0.08f);
            Noise(b, 0, 0.8f, 0.18f, 2600, 900, attack: 0.04f, decay: 3, seed: 1350);
            Reverb(b, 0.18f);
        });
        d["chomp"] = Make(0.5f, b =>
        {
            // Teeth slamming together: a hard wooden crack and a wet crunch.
            Band(b, 0, 0.04f, 0.8f, 800, 5000, attack: 0.0005f, decay: 90, seed: 1360);
            Tone(b, 0, 0.1f, 160, 60, 0.55f, decay: 30);
            Noise(b, 0.02f, 0.2f, 0.35f, 2200, 600, decay: 18, seed: 1361);
            for (int i = 0; i < 3; i++) Band(b, 0.05f + i * 0.04f, 0.03f, 0.2f, 1200, 4200, attack: 0.0005f, decay: 80, seed: 1362 + i);
            Reverb(b, 0.1f);
        });
        d["mimicgrowl"] = Make(0.6f, b =>
        {
            Tone(b, 0, 0.55f, 85, 70, 0.25f, Wave.Saw, attack: 0.05f, decay: 4, vibratoHz: 22, vibratoDepth: 0.1f);
            Noise(b, 0, 0.55f, 0.12f, 1500, 700, attack: 0.05f, decay: 4, seed: 1370);
        });
        d["mimichop"] = Make(0.3f, b =>
        {
            Tone(b, 0, 0.1f, 120, 60, 0.45f, decay: 35);
            Band(b, 0, 0.06f, 0.35f, 300, 2400, attack: 0.001f, decay: 50, seed: 1371);
            Band(b, 0.03f, 0.03f, 0.12f, 2000, 6000, attack: 0.001f, decay: 90, seed: 1372);
        });
        d["mimiclunge"] = Make(0.4f, b =>
        {
            Noise(b, 0, 0.3f, 0.3f, 1200, 4000, attack: 0.02f, decay: 10, seed: 1373);
            Syllable(b, 0, 0.3f, 140, 600, 1300, 0.18f);
        });
        d["mimichurt"] = Make(0.4f, b =>
        {
            Syllable(b, 0, 0.3f, 200, 700, 1200, 0.22f);
            Band(b, 0, 0.05f, 0.3f, 600, 3000, attack: 0.001f, decay: 60, seed: 1374);
        });
        d["mimicdie"] = Make(1.0f, b =>
        {
            Syllable(b, 0, 0.5f, 160, 600, 1000, 0.25f);
            for (int i = 0; i < 6; i++) Band(b, 0.1f + i * 0.07f, 0.06f, 0.3f - i * 0.03f, 400, 3500, attack: 0.001f, decay: 40, seed: 1380 + i);
            for (int i = 0; i < 6; i++) Bell(b, (int)((0.35f + i * 0.06f) * Rate), Midi(84 + (i * 5) % 12), 0.4f, 0.05f);
            Reverb(b, 0.2f);
        });
    }
}
