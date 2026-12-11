using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// The sounds of the hunt: a wild boar grunting as it roots about, squealing when it is hit and
/// thundering into a charge; a little squeak from a startled rabbit; and the soft thump of an
/// animal going down.
/// </summary>
public static class HuntSounds
{
    static float[] Make(float seconds, Action<float[]> paint)
    {
        var b = Buffer(seconds);
        paint(b);
        return b;
    }

    public static void Add(Dictionary<string, float[]> d)
    {
        d["boargrunt"] = Make(0.6f, b =>
        {
            // Two snuffling grunts: a low buzzing tone through the nose.
            for (int i = 0; i < 2; i++)
            {
                float at = i * 0.2f;
                Tone(b, at, 0.16f, 92 - i * 8, 74, 0.32f, Wave.Saw, attack: 0.01f, decay: 14, vibratoHz: 38, vibratoDepth: 14);
                Band(b, at, 0.14f, 0.16f, 180, 900, attack: 0.01f, decay: 16, seed: 900 + i);
            }
            Reverb(b, 0.12f);
        });
        d["boarhurt"] = Make(0.55f, b =>
        {
            Tone(b, 0, 0.42f, 620, 980, 0.16f, Wave.Saw, attack: 0.01f, decay: 5, vibratoHz: 24, vibratoDepth: 60);
            Tone(b, 0, 0.38f, 930, 1400, 0.07f, Wave.Square, attack: 0.01f, decay: 6, vibratoHz: 27, vibratoDepth: 80);
            Band(b, 0, 0.3f, 0.1f, 800, 3000, attack: 0.005f, decay: 9, seed: 910);
            Reverb(b, 0.15f);
        });
        d["boarcharge"] = Make(0.9f, b =>
        {
            // A rising squeal and the scrape of hooves digging in.
            Tone(b, 0, 0.5f, 380, 900, 0.18f, Wave.Saw, attack: 0.02f, decay: 4, vibratoHz: 20, vibratoDepth: 50);
            Tone(b, 0, 0.5f, 120, 90, 0.2f, Wave.Triangle, attack: 0.01f, decay: 5);
            for (int i = 0; i < 4; i++)
                Band(b, 0.05f + i * 0.12f, 0.06f, 0.2f, 200, 1800, attack: 0.002f, decay: 40, seed: 920 + i);
            Reverb(b, 0.2f);
        });
        d["squeak"] = Make(0.2f, b =>
        {
            Tone(b, 0, 0.12f, 1900, 2600, 0.12f, Wave.Triangle, attack: 0.003f, decay: 18, vibratoHz: 30, vibratoDepth: 120);
            Reverb(b, 0.1f);
        });
        d["critterdown"] = Make(0.6f, b =>
        {
            // A soft thump in the grass and a puff.
            Tone(b, 0, 0.18f, 140, 60, 0.4f, Wave.Sine, attack: 0.002f, decay: 18);
            Noise(b, 0, 0.25f, 0.22f, 1200, 300, attack: 0.005f, decay: 12, seed: 930);
            Band(b, 0.04f, 0.3f, 0.1f, 2000, 6000, attack: 0.01f, decay: 10, seed: 931);
            Reverb(b, 0.2f);
        });
    }
}
