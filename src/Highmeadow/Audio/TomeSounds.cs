using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>The book of beasts: a heavy old thing with iron on it, and leaves of thick skin.</summary>
public static class TomeSounds
{
    static float[] Make(float seconds, Action<float[]> paint)
    {
        var b = Buffer(seconds);
        paint(b);
        return b;
    }

    /// <summary>Iron against iron: a clasp, a link of the chain.</summary>
    static void Clink(float[] b, float at, float vol, float high, int seed)
    {
        foreach (var (k, v) in new[] { (1f, 1f), (2.32f, 0.6f), (3.87f, 0.34f) })
            Tone(b, at, 0.16f, 1240 * high * k, 1220 * high * k, vol * v, attack: 0.0006f, decay: 34 + 12 * k);
        Band(b, at, 0.008f, vol * 1.4f, 3200, 8200, attack: 0.0003f, decay: 420, seed: seed);
    }

    /// <summary>One thick leaf going over: it's lifted, bends, and slaps down.</summary>
    static void Leaf(float[] b, float at, float vol, float long_, int seed)
    {
        Noise(b, at, long_, 0.20f * vol, 520, 2600, attack: long_ * 0.55f, decay: 7, seed: seed);
        Band(b, at + long_ * 0.1f, long_ * 0.8f, 0.08f * vol, 2200, 6400, attack: long_ * 0.5f, decay: 9, seed: seed + 1);
        for (int i = 0; i < 5; i++) Band(b, at + long_ * (0.12f + 0.15f * i), 0.012f, 0.055f * vol, 900 + 260 * i, 3600, attack: 0.001f, decay: 200, seed: seed + 2 + i);
        Noise(b, at + long_ * 0.94f, 0.07f, 0.24f * vol, 1500, 300, attack: 0.001f, decay: 44, seed: seed + 9);
        Tone(b, at + long_ * 0.94f, 0.07f, 132, 84, 0.12f * vol, attack: 0.001f, decay: 40);
    }

    public static void Add(Dictionary<string, float[]> d)
    {
        // Down through the air, a thump (0.17) with its clasps and chain, the cover creaks over and strikes (0.45), and
        // three leaves come after it.
        d["tomefall"] = Make(1.7f, b =>
        {
            Noise(b, 0, 0.19f, 0.22f, 160, 900, attack: 0.13f, decay: 12, seed: 7301);
            Tone(b, 0.168f, 0.42f, 92, 40, 0.62f, attack: 0.001f, decay: 11);
            Noise(b, 0.168f, 0.16f, 0.40f, 900, 130, attack: 0.001f, decay: 22, seed: 7302);
            foreach (var (t, v, h) in new[] { (0.172f, 0.050f, 1f), (0.205f, 0.034f, 1.22f), (0.238f, 0.026f, 0.86f), (0.292f, 0.016f, 1.34f), (0.36f, 0.010f, 1.1f) }) Clink(b, t, v, h, 7310 + (int)(t * 1000));
            for (int i = 0; i < 12; i++) Band(b, 0.20f + i * 0.019f, 0.022f, 0.075f * (1 - i / 16f), 210 + i * 26, 620 + i * 50, attack: 0.002f, decay: 80, seed: 7330 + i);
            Leaf(b, 0.27f, 0.8f, 0.25f, 7350);
            Leaf(b, 0.32f, 0.7f, 0.25f, 7362);
            Leaf(b, 0.37f, 0.7f, 0.25f, 7374);
            Tone(b, 0.45f, 0.24f, 108, 58, 0.36f, attack: 0.001f, decay: 18);
            Noise(b, 0.45f, 0.10f, 0.22f, 800, 180, attack: 0.001f, decay: 30, seed: 7386);
            Clink(b, 0.456f, 0.03f, 0.94f, 7387);
            // The night it tells of: two low notes, far off.
            Tone(b, 0.30f, 1.1f, 73.4f, 73.4f, 0.10f, Wave.Triangle, attack: 0.2f, decay: 2.4f);
            Tone(b, 0.42f, 1.0f, 110f, 110f, 0.055f, Wave.Triangle, attack: 0.25f, decay: 2.6f);
            Reverb(b, 0.20f);
        });
        d["tomepage"] = Make(0.6f, b => { Leaf(b, 0, 1, 0.31f, 7400); Reverb(b, 0.08f); });
        d["tomepage2"] = Make(0.6f, b => { Leaf(b, 0, 1, 0.33f, 7420); Reverb(b, 0.08f); });
        d["tomepages"] = Make(0.9f, b =>
        {
            for (int i = 0; i < 4; i++) Leaf(b, i * 0.055f, 0.85f - i * 0.08f, 0.30f, 7440 + i * 14);
            Reverb(b, 0.08f);
        });
        // Off the pack again.
        d["tomeaway"] = Make(0.5f, b =>
        {
            Noise(b, 0, 0.10f, 0.20f, 260, 900, attack: 0.02f, decay: 22, seed: 7500);
            Noise(b, 0.04f, 0.30f, 0.17f, 900, 180, attack: 0.08f, decay: 11, seed: 7501);
            Clink(b, 0.02f, 0.026f, 1.1f, 7502);
            Clink(b, 0.07f, 0.018f, 0.9f, 7503);
        });
        // Colour running into a picture: a breath, and three soft notes.
        d["tomeink"] = Make(1.6f, b =>
        {
            Noise(b, 0, 0.7f, 0.05f, 700, 2600, attack: 0.3f, decay: 5, seed: 7510);
            int[] notes = { 62, 69, 74 };
            for (int i = 0; i < notes.Length; i++) Bell(b, (int)((0.04f + i * 0.13f) * Rate), Midi(notes[i]), 1.1f, 0.045f);
            Reverb(b, 0.24f);
        });
    }
}
