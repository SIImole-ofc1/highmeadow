using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// Spiders: the dry patter of many legs, a hiss, a bite, a squeal when hurt and a squelch when beaten;
/// and a weaver's web: a rising hum as it glows red, the wet spit, the slap of silk landing, and the
/// strands tearing when the farmer breaks free.
/// </summary>
public static class SpiderSounds
{
    static float[] Make(float seconds, Action<float[]> paint)
    {
        var b = Buffer(seconds);
        paint(b);
        return b;
    }

    public static void Add(Dictionary<string, float[]> d)
    {
        d["spiderskitter"] = Make(0.4f, b =>
        {
            for (int i = 0; i < 10; i++) Band(b, i * 0.032f + (i % 3) * 0.006f, 0.012f, 0.18f, 2500, 7000, attack: 0.0005f, decay: 150, seed: 1400 + i);
        });
        d["spiderhiss"] = Make(0.5f, b =>
        {
            Noise(b, 0, 0.42f, 0.32f, 6500, 3200, attack: 0.02f, decay: 6, highpass: true, seed: 1410);
            Band(b, 0, 0.3f, 0.12f, 3000, 5500, attack: 0.01f, decay: 9, seed: 1411);
            for (int i = 0; i < 4; i++) Band(b, 0.05f + i * 0.05f, 0.012f, 0.1f, 3000, 7000, attack: 0.0005f, decay: 150, seed: 1412 + i);
        });
        d["spiderbite"] = Make(0.25f, b =>
        {
            Band(b, 0, 0.03f, 0.5f, 1500, 6000, attack: 0.0005f, decay: 110, seed: 1420);
            Band(b, 0.035f, 0.03f, 0.4f, 1500, 6000, attack: 0.0005f, decay: 110, seed: 1421);
            Noise(b, 0.02f, 0.12f, 0.15f, 2500, 900, decay: 25, seed: 1422);
        });
        d["spiderhurt"] = Make(0.3f, b =>
        {
            Tone(b, 0, 0.16f, 1700, 2300, 0.14f, Wave.Saw, attack: 0.003f, decay: 22, vibratoHz: 40, vibratoDepth: 0.06f);
            Noise(b, 0, 0.1f, 0.2f, 3500, 1500, decay: 30, seed: 1430);
        });
        d["spiderdie"] = Make(0.6f, b =>
        {
            Tone(b, 0, 0.3f, 2100, 700, 0.14f, Wave.Saw, attack: 0.003f, decay: 8, vibratoHz: 30, vibratoDepth: 0.08f);
            Noise(b, 0.03f, 0.25f, 0.35f, 1800, 400, decay: 14, seed: 1440);
            Tone(b, 0.04f, 0.1f, 150, 60, 0.3f, decay: 30);
            for (int i = 0; i < 6; i++) Band(b, 0.2f + i * 0.04f, 0.01f, 0.1f - i * 0.012f, 2500, 6000, attack: 0.0005f, decay: 150, seed: 1441 + i);
        });

        // ── The web ──
        d["webcharge"] = Make(1.5f, b =>
        {
            // A rising, throbbing hum that tightens as the web gathers.
            Tone(b, 0, 1.45f, 110, 330, 0.18f, Wave.Saw, attack: 0.3f, decay: 0.5f, vibratoHz: 9, vibratoDepth: 0.06f);
            Tone(b, 0.2f, 1.25f, 220, 660, 0.08f, Wave.Triangle, attack: 0.5f, decay: 0.5f, vibratoHz: 14, vibratoDepth: 0.05f);
            Noise(b, 0, 1.45f, 0.06f, 4500, 2500, attack: 0.6f, decay: 0.5f, highpass: true, seed: 1450);
        });
        d["webspit"] = Make(0.45f, b =>
        {
            Noise(b, 0, 0.18f, 0.45f, 2000, 5000, attack: 0.005f, decay: 16, seed: 1460);
            Tone(b, 0, 0.12f, 500, 180, 0.25f, decay: 22);
            Band(b, 0.03f, 0.3f, 0.12f, 4000, 7500, attack: 0.01f, decay: 10, seed: 1461);
        });
        d["webhit"] = Make(0.4f, b =>
        {
            // Silk slapping round the farmer: a soft thwap and a sticky stretch.
            Noise(b, 0, 0.08f, 0.5f, 1600, 500, attack: 0.001f, decay: 40, seed: 1470);
            Tone(b, 0, 0.08f, 220, 110, 0.3f, decay: 35);
            Tone(b, 0.05f, 0.3f, 900, 600, 0.07f, Wave.Triangle, attack: 0.02f, decay: 9, vibratoHz: 22, vibratoDepth: 0.04f);
        });
        d["webbreak"] = Make(0.45f, b =>
        {
            // Strands snapping, one after another.
            for (int i = 0; i < 6; i++)
            {
                Band(b, i * 0.045f, 0.02f, 0.3f - i * 0.03f, 1800, 6500, attack: 0.0005f, decay: 120, seed: 1480 + i);
                Tone(b, i * 0.045f, 0.03f, 1400 + i * 120, 900, 0.05f, Wave.Triangle, decay: 60);
            }
            Noise(b, 0, 0.3f, 0.1f, 3500, 1500, decay: 10, seed: 1490);
        });
    }
}
