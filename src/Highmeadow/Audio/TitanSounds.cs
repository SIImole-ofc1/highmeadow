using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>
/// The great bosses of the ruins: an iron golem's clang and furnace roar, molten iron sizzling where it falls,
/// ice cracking off a frost widow, venom splatting, a giant spider's screech, a wraith's wail, the slime
/// sovereign's great wobbling boing, and a deep roar for the rest of them as they wake and rage.
/// </summary>
public static class TitanSounds
{
    static float[] Make(float seconds, Action<float[]> paint)
    {
        var b = Buffer(seconds);
        paint(b);
        return b;
    }

    public static void Add(Dictionary<string, float[]> d)
    {
        // A sword on thick iron plate: a hard strike and a ringing that dies away.
        d["clang"] = Make(0.6f, b =>
        {
            Band(b, 0, 0.04f, 0.5f, 2200, 7500, attack: 0.0005f, decay: 70, seed: 1601);
            Tone(b, 0, 0.55f, 620, 610, 0.16f, Wave.Triangle, attack: 0.001f, decay: 7);
            Tone(b, 0, 0.5f, 1480, 1470, 0.1f, Wave.Sine, attack: 0.001f, decay: 9);
            Tone(b, 0, 0.12f, 150, 100, 0.3f, attack: 0.001f, decay: 30);
        });
        // The furnace roars: bellows wheezing under a deep grinding growl, and the plates rattling.
        d["forgeroar"] = Make(1.5f, b =>
        {
            Tone(b, 0, 1.4f, 62, 48, 0.42f, Wave.Saw, attack: 0.1f, decay: 1.7f, vibratoHz: 14, vibratoDepth: 7);
            Noise(b, 0, 1.4f, 0.5f, 300, 1400, attack: 0.15f, decay: 1.5f, seed: 1602);
            for (int i = 0; i < 6; i++) Band(b, 0.15f + i * 0.17f, 0.04f, 0.18f, 2000, 6000, attack: 0.001f, decay: 60, seed: 1603 + i);
            Reverb(b, 0.3f);
        });
        // Molten iron hitting stone: a hiss and crackle.
        d["sizzle"] = Make(0.8f, b =>
        {
            Noise(b, 0, 0.75f, 0.35f, 7000, 3500, attack: 0.005f, decay: 5, highpass: true, seed: 1610);
            for (int i = 0; i < 8; i++) Band(b, 0.04f + i * 0.08f, 0.01f, 0.14f, 3000, 8000, attack: 0.0005f, decay: 150, seed: 1611 + i);
            Tone(b, 0, 0.1f, 180, 90, 0.25f, decay: 30);
        });
        // Ice: a bright crack and tinkling splinters.
        d["icecrack"] = Make(0.5f, b =>
        {
            Band(b, 0, 0.03f, 0.55f, 3000, 9000, attack: 0.0005f, decay: 90, seed: 1620);
            for (int i = 0; i < 6; i++) Tone(b, 0.02f + i * 0.035f, 0.12f, 2600 + i * 530, 2500 + i * 500, 0.06f, Wave.Triangle, decay: 24);
            Noise(b, 0, 0.3f, 0.12f, 8000, 5000, decay: 14, highpass: true, seed: 1621);
        });
        // Venom splatting on the floor: a wet slap and a bubbling.
        d["venomsplat"] = Make(0.6f, b =>
        {
            Noise(b, 0, 0.1f, 0.55f, 1300, 400, attack: 0.001f, decay: 35, seed: 1630);
            for (int i = 0; i < 5; i++) Tone(b, 0.08f + i * 0.08f, 0.06f, 300 + i * 70, 600 + i * 90, 0.12f, decay: 40);
        });
        // A giant spider's screech: a dry rasping shriek over many clicking legs.
        d["screech"] = Make(1.1f, b =>
        {
            Tone(b, 0, 0.9f, 1300, 900, 0.18f, Wave.Saw, attack: 0.03f, decay: 3, vibratoHz: 33, vibratoDepth: 0.08f);
            Noise(b, 0, 0.9f, 0.35f, 5500, 2500, attack: 0.03f, decay: 3, highpass: true, seed: 1640);
            for (int i = 0; i < 14; i++) Band(b, i * 0.06f, 0.012f, 0.16f, 2500, 7000, attack: 0.0005f, decay: 150, seed: 1641 + i);
            Reverb(b, 0.25f);
        });
        // A wraith's wail: a hollow, wavering howl that rises and sinks away.
        d["wail"] = Make(1.6f, b =>
        {
            Tone(b, 0, 1.5f, 330, 520, 0.16f, Wave.Triangle, attack: 0.3f, decay: 1.6f, vibratoHz: 6, vibratoDepth: 0.05f);
            Tone(b, 0.1f, 1.4f, 495, 700, 0.08f, Wave.Sine, attack: 0.3f, decay: 1.8f, vibratoHz: 5, vibratoDepth: 0.06f);
            Noise(b, 0, 1.5f, 0.12f, 1800, 900, attack: 0.3f, decay: 1.5f, seed: 1660);
            Reverb(b, 0.45f);
        });
        // The slime sovereign landing: a great wobbling boing.
        d["boing"] = Make(0.7f, b =>
        {
            Tone(b, 0, 0.65f, 90, 220, 0.35f, attack: 0.005f, decay: 5, vibratoHz: 9, vibratoDepth: 0.15f);
            Noise(b, 0, 0.15f, 0.4f, 900, 300, attack: 0.002f, decay: 25, seed: 1670);
        });
        // A great beast's roar as it wakes or rages.
        d["titanroar"] = Make(1.5f, b =>
        {
            Tone(b, 0, 1.4f, 85, 58, 0.42f, Wave.Saw, attack: 0.06f, decay: 1.8f, vibratoHz: 9, vibratoDepth: 6);
            Tone(b, 0, 1.3f, 128, 92, 0.22f, Wave.Square, attack: 0.08f, decay: 2, vibratoHz: 12, vibratoDepth: 5);
            Noise(b, 0, 1.4f, 0.4f, 400, 1200, attack: 0.08f, decay: 1.7f, seed: 1680);
            Reverb(b, 0.3f);
        });
    }
}
