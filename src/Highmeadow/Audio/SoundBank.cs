using static Highmeadow.Audio.Synth;

namespace Highmeadow.Audio;

/// <summary>Recipes for every sound effect and ambient loop.</summary>
public static class SoundBank
{
    public static Dictionary<string, float[]> Effects()
    {
        var d = new Dictionary<string, float[]>();

        float[] Make(float seconds, Action<float[]> paint)
        {
            var b = Buffer(seconds);
            paint(b);
            return b;
        }

        d["till"] = Make(0.2f, b =>
        {
            Noise(b, 0, 0.16f, 0.9f, 1100, 250, decay: 22, seed: 3);
            Tone(b, 0, 0.12f, 120, 70, 0.5f, decay: 30);
        });
        d["water"] = Make(0.45f, b =>
        {
            Noise(b, 0, 0.4f, 0.35f, 3500, 1800, attack: 0.04f, decay: 6, seed: 5);
            var r = new Random(4);
            for (int i = 0; i < 6; i++)
            {
                float f = 900 + (float)r.NextDouble() * 1400;
                Tone(b, 0.03f + i * 0.05f, 0.05f, f, f * 1.6f, 0.18f, decay: 40);
            }
        });
        d["chop"] = Make(0.25f, b =>
        {
            Tone(b, 0, 0.1f, 170, 90, 0.7f, decay: 35);
            Noise(b, 0, 0.05f, 0.6f, 4000, 1500, decay: 60, seed: 7);
            Tone(b, 0.005f, 0.18f, 420, 380, 0.25f, Wave.Triangle, decay: 20);
        });
        d["treefall"] = Make(1.1f, b =>
        {
            Tone(b, 0, 0.5f, 300, 140, 0.25f, Wave.Saw, attack: 0.05f, decay: 3, vibratoHz: 30, vibratoDepth: 20);
            Noise(b, 0.45f, 0.6f, 0.9f, 900, 200, attack: 0.01f, decay: 5, seed: 9);
            Tone(b, 0.45f, 0.4f, 90, 50, 0.6f, decay: 8);
        });
        d["mine"] = Make(0.3f, b =>
        {
            Tone(b, 0, 0.25f, 1800, 1750, 0.25f, decay: 18);
            Tone(b, 0, 0.2f, 2730, 2700, 0.15f, decay: 25);
            Tone(b, 0, 0.15f, 4100, 4000, 0.08f, decay: 30);
            Noise(b, 0, 0.04f, 0.5f, 6000, 3000, decay: 80, seed: 11);
        });
        d["rockbreak"] = Make(0.4f, b =>
        {
            Noise(b, 0, 0.35f, 0.9f, 2200, 400, decay: 10, seed: 13);
            Tone(b, 0, 0.15f, 1600, 1500, 0.15f, decay: 25);
            Tone(b, 0, 0.2f, 140, 80, 0.4f, decay: 20);
        });
        // Pushing into a bush: leaves brushing, and a soft wobbly boing as it squashes.
        d["bushrustle"] = Make(0.42f, b =>
        {
            Noise(b, 0, 0.32f, 0.3f, 2800, 1300, attack: 0.03f, decay: 7, seed: 71);
            Noise(b, 0.05f, 0.2f, 0.18f, 5200, 3000, attack: 0.02f, decay: 12, highpass: true, seed: 72);
            Tone(b, 0, 0.36f, 190, 150, 0.12f, attack: 0.02f, decay: 7, vibratoHz: 11, vibratoDepth: 22);
        });
        d["cut"] = Make(0.18f, b => Noise(b, 0, 0.16f, 0.55f, 2500, 6000, attack: 0.02f, decay: 18, highpass: true, seed: 15));
        d["swing"] = Make(0.16f, b => Noise(b, 0, 0.15f, 0.25f, 800, 3000, attack: 0.04f, decay: 14, highpass: true, seed: 17));
        d["plant"] = Make(0.15f, b =>
        {
            Noise(b, 0, 0.06f, 0.4f, 900, 400, decay: 40, seed: 19);
            Tone(b, 0.02f, 0.08f, 520, 700, 0.18f, Wave.Triangle, decay: 30);
        });
        d["pickup"] = Make(0.22f, b =>
        {
            Tone(b, 0, 0.08f, 880, 880, 0.25f, Wave.Triangle, decay: 20);
            Tone(b, 0.07f, 0.14f, 1320, 1320, 0.25f, Wave.Triangle, decay: 14);
        });
        d["harvest"] = Make(0.3f, b =>
        {
            Tone(b, 0, 0.06f, 300, 600, 0.35f, decay: 30);
            Tone(b, 0.05f, 0.1f, 784, 784, 0.22f, Wave.Triangle, decay: 18);
            Tone(b, 0.12f, 0.16f, 1175, 1175, 0.22f, Wave.Triangle, decay: 12);
        });
        d["coin"] = Make(0.35f, b =>
        {
            Tone(b, 0, 0.08f, 988, 988, 0.22f, Wave.Square, decay: 20);
            Tone(b, 0.07f, 0.28f, 1319, 1319, 0.22f, Wave.Square, decay: 9);
        });
        d["ship"] = Make(0.45f, b =>
        {
            Noise(b, 0, 0.12f, 0.6f, 700, 300, decay: 25, seed: 21);
            Tone(b, 0, 0.12f, 180, 120, 0.4f, decay: 25);
            Tone(b, 0.12f, 0.08f, 988, 988, 0.16f, Wave.Square, decay: 20);
            Tone(b, 0.19f, 0.24f, 1319, 1319, 0.16f, Wave.Square, decay: 9);
        });
        d["eat"] = Make(0.4f, b =>
        {
            for (int i = 0; i < 3; i++) Tone(b, i * 0.11f, 0.09f, 420 - i * 60, 260 - i * 40, 0.35f, decay: 25);
        });
        d["refill"] = Make(0.6f, b =>
        {
            var r = new Random(8);
            for (int i = 0; i < 9; i++)
            {
                float f = 300 + i * 70 + (float)r.NextDouble() * 80;
                Tone(b, i * 0.05f, 0.08f, f, f * 1.8f, 0.2f, decay: 30);
            }
            Noise(b, 0, 0.5f, 0.15f, 1500, 2500, attack: 0.05f, decay: 4, seed: 23);
        });
        d["fail"] = Make(0.3f, b =>
        {
            Tone(b, 0, 0.12f, 330, 330, 0.22f, Wave.Triangle, decay: 12);
            Tone(b, 0.11f, 0.18f, 247, 247, 0.22f, Wave.Triangle, decay: 10);
        });
        d["menu"] = Make(0.06f, b => Tone(b, 0, 0.05f, 1200, 1200, 0.15f, Wave.Triangle, decay: 50));
        // A page of the level-up tree turning: a quick papery swish.
        d["page"] = Make(0.12f, b =>
        {
            Noise(b, 0, 0.1f, 0.12f, 2500, 5000, attack: 0.02f, decay: 22, seed: 41);
            Tone(b, 0.01f, 0.05f, 900, 1150, 0.05f, Wave.Triangle, decay: 45);
        });
        d["blip"] = Make(0.04f, b => Tone(b, 0, 0.03f, 700, 640, 0.06f, Wave.Triangle, decay: 60));
        d["select"] = Make(0.2f, b =>
        {
            Tone(b, 0, 0.07f, 660, 660, 0.2f, Wave.Triangle, decay: 25);
            Tone(b, 0.06f, 0.12f, 990, 990, 0.2f, Wave.Triangle, decay: 18);
        });
        d["bleat"] = Make(0.6f, b =>
        {
            Tone(b, 0, 0.18f, 360, 400, 0.22f, Wave.Saw, attack: 0.02f, decay: 4, vibratoHz: 22, vibratoDepth: 25);
            Tone(b, 0.17f, 0.4f, 400, 330, 0.22f, Wave.Saw, attack: 0.02f, decay: 4, vibratoHz: 24, vibratoDepth: 30);
        });
        d["sleep"] = Make(2.2f, b =>
        {
            int[] notes = { 74, 78, 81, 86, 90 };
            for (int i = 0; i < notes.Length; i++) Bell(b, (int)(i * 0.18f * Rate), Midi(notes[i]), 1.8f, 0.18f);
            Reverb(b, 0.4f);
        });
        d["morning"] = Make(2.2f, b =>
        {
            int[] notes = { 74, 81, 79, 83, 86 };
            for (int i = 0; i < notes.Length; i++) Pluck(b, (int)(i * 0.14f * Rate), Midi(notes[i]), 1.4f, 0.2f);
            Reverb(b, 0.35f);
        });
        d["chirp"] = Make(0.5f, b =>
        {
            var r = new Random(12);
            for (int i = 0; i < 3; i++)
            {
                float f = 3000 + (float)r.NextDouble() * 900;
                Tone(b, i * 0.11f, 0.07f, f, f * 1.3f, 0.12f, decay: 25);
            }
        });
        d["door"] = Make(0.5f, b =>
        {
            Tone(b, 0, 0.35f, 220, 340, 0.12f, Wave.Saw, attack: 0.05f, decay: 3, vibratoHz: 40, vibratoDepth: 12);
            Noise(b, 0.3f, 0.12f, 0.5f, 600, 200, decay: 30, seed: 27);
        });
        d["pet"] = Make(0.4f, b =>
        {
            Tone(b, 0, 0.12f, 784, 784, 0.18f, decay: 12);
            Tone(b, 0.1f, 0.25f, 1047, 1047, 0.18f, decay: 8);
        });
        AddMore(d, Make);
        NatureSounds.Add(d);
        MagicSounds.Add(d);
        BattleSounds.Add(d);
        DarkSounds.Add(d);
        HuntSounds.Add(d);
        RuinSounds.Add(d);
        BossSounds.Add(d);
        BookSounds.Add(d);
        PackSounds.Add(d);
        SignSounds.Add(d);
        TitleSounds.Add(d);
        TomeSounds.Add(d);
        LifeSounds.Add(d);
        CatchSounds.Add(d);
        SpiderSounds.Add(d);
        TitanSounds.Add(d);
        SummonSounds.Add(d);
        ShopSounds.Add(d);
        FriendSounds.Add(d);
        HeirloomSounds.Add(d);
        VictorySounds.Add(d);
        QuestSounds.Add(d);
        return d;
    }

    /// <summary>Sounds for the backpack, building, fishing, fighting, animals and the sky.</summary>
    static void AddMore(Dictionary<string, float[]> d, Func<float, Action<float[]>, float[]> make)
    {
        // Villager babble: five vowels, played at each villager's own pitch while they talk.
        (float F1, float F2)[] vowels = { (730, 1090), (530, 1840), (300, 2200), (570, 840), (440, 1020) };
        for (int i = 0; i < vowels.Length; i++)
        {
            var (v1, v2) = vowels[i];
            d[$"babble{i}"] = make(0.09f, b => Synth.Syllable(b, 0, 0.085f, 210, v1, v2, 0.55f));
        }
        // Leather flap and buckle.
        d["open"] = make(0.3f, b =>
        {
            Noise(b, 0, 0.12f, 0.45f, 900, 300, attack: 0.01f, decay: 25, seed: 41);
            Tone(b, 0.07f, 0.08f, 2100, 1900, 0.08f, Wave.Triangle, decay: 40);
            Tone(b, 0.1f, 0.06f, 2600, 2500, 0.06f, Wave.Triangle, decay: 50);
        });
        d["jump"] = make(0.2f, b =>
        {
            Noise(b, 0, 0.08f, 0.25f, 1200, 500, decay: 40, seed: 43);
            Tone(b, 0, 0.14f, 280, 520, 0.08f, Wave.Triangle, decay: 14);
        });
        d["land"] = make(0.16f, b =>
        {
            Noise(b, 0, 0.1f, 0.5f, 700, 200, decay: 45, seed: 44);
            Tone(b, 0, 0.08f, 110, 70, 0.3f, decay: 40);
        });
        d["plop"] = make(0.35f, b =>
        {
            Tone(b, 0, 0.12f, 300, 900, 0.3f, decay: 22);
            Noise(b, 0.02f, 0.25f, 0.25f, 2500, 900, decay: 12, seed: 45);
        });
        d["bite"] = make(0.4f, b =>
        {
            for (int i = 0; i < 3; i++) Tone(b, i * 0.08f, 0.07f, 520, 380, 0.22f, Wave.Triangle, decay: 25);
            Noise(b, 0, 0.2f, 0.2f, 3000, 1500, decay: 15, seed: 46);
        });
        d["reel"] = make(0.4f, b =>
        {
            for (int i = 0; i < 8; i++) Noise(b, i * 0.045f, 0.02f, 0.35f, 5000, 4000, decay: 120, highpass: true, seed: 47 + i);
        });
        d["catch"] = make(1.1f, b =>
        {
            Noise(b, 0, 0.3f, 0.35f, 3000, 900, decay: 9, seed: 58);
            int[] notes = { 69, 73, 76, 81 };
            for (int i = 0; i < notes.Length; i++) Pluck(b, (int)((0.12f + i * 0.09f) * Rate), Midi(notes[i]), 0.8f, 0.2f);
            Reverb(b, 0.3f);
        });
        d["hit"] = make(0.22f, b =>
        {
            Noise(b, 0, 0.12f, 0.7f, 1800, 400, decay: 30, seed: 59);
            Tone(b, 0, 0.15f, 220, 90, 0.35f, decay: 25);
        });
        d["hurt"] = make(0.35f, b =>
        {
            Tone(b, 0, 0.3f, 330, 160, 0.25f, Wave.Square, decay: 9);
            Noise(b, 0, 0.1f, 0.4f, 1500, 500, decay: 30, seed: 60);
        });
        d["slime"] = make(0.3f, b =>
        {
            Tone(b, 0, 0.25f, 180, 420, 0.25f, decay: 10, vibratoHz: 28, vibratoDepth: 30);
            Noise(b, 0, 0.15f, 0.2f, 600, 300, decay: 20, seed: 61);
        });
        d["slimedie"] = make(0.6f, b =>
        {
            Tone(b, 0, 0.5f, 420, 90, 0.3f, decay: 5, vibratoHz: 20, vibratoDepth: 25);
            Noise(b, 0.05f, 0.4f, 0.35f, 1400, 200, decay: 8, seed: 62);
            Tone(b, 0.25f, 0.3f, 1200, 1500, 0.08f, Wave.Triangle, decay: 10);
        });
        // Night gnomes: a cheeky three-note giggle before they dart in, a squeak when hit, a poof when beaten.
        d["gnome"] = make(0.4f, b =>
        {
            float[] notes = { 900, 1150, 1000 };
            for (int i = 0; i < 3; i++) Tone(b, i * 0.09f, 0.08f, notes[i], notes[i] * 1.15f, 0.16f, Wave.Triangle, decay: 22, vibratoHz: 30, vibratoDepth: 40);
        });
        d["gnomehurt"] = make(0.22f, b =>
        {
            Tone(b, 0, 0.18f, 1300, 700, 0.2f, Wave.Triangle, decay: 14, vibratoHz: 24, vibratoDepth: 50);
            Noise(b, 0, 0.06f, 0.25f, 2500, 1200, decay: 40, seed: 70);
        });
        d["gnomedie"] = make(0.6f, b =>
        {
            Noise(b, 0, 0.45f, 0.5f, 1800, 300, attack: 0.01f, decay: 7, seed: 71);
            Tone(b, 0, 0.35f, 1400, 300, 0.16f, Wave.Triangle, decay: 8);
            Tone(b, 0.2f, 0.25f, 2000, 2600, 0.06f, Wave.Sine, decay: 10);
        });
        // Night skeletons: a dry rattle of bones, the whoosh of a club, a hollow knock when hit, and a clatter when they fall apart.
        d["rattle"] = make(0.45f, b =>
        {
            for (int i = 0; i < 7; i++)
            {
                float t = i * 0.055f + (i % 2) * 0.012f;
                Noise(b, t, 0.03f, 0.3f, 4200, 2600, decay: 140, seed: 72 + i);
                Tone(b, t, 0.03f, 900 + i % 3 * 180, 820, 0.1f, Wave.Triangle, decay: 120);
            }
        });
        d["club"] = make(0.3f, b =>
        {
            Noise(b, 0, 0.26f, 0.45f, 300, 1400, attack: 0.08f, decay: 10, seed: 80);
            Tone(b, 0.05f, 0.2f, 120, 80, 0.12f, decay: 12);
        });
        d["bonk"] = make(0.25f, b =>
        {
            Tone(b, 0, 0.18f, 520, 380, 0.3f, Wave.Triangle, decay: 22);
            Tone(b, 0, 0.12f, 1250, 1100, 0.1f, Wave.Sine, decay: 30);
            Noise(b, 0, 0.04f, 0.4f, 3000, 1500, decay: 80, seed: 81);
        });
        d["bones"] = make(0.8f, b =>
        {
            var rng = new Random(82);
            for (int i = 0; i < 12; i++)
            {
                float t = i * 0.045f + (float)rng.NextDouble() * 0.04f;
                float f = 700 + (float)rng.NextDouble() * 900;
                Tone(b, t, 0.05f, f, f * 0.85f, 0.14f * (1 - i / 14f), Wave.Triangle, decay: 70);
                Noise(b, t, 0.03f, 0.22f * (1 - i / 14f), 3800, 2200, decay: 120, seed: 83 + i);
            }
            Noise(b, 0.3f, 0.35f, 0.15f, 600, 200, decay: 9, seed: 99);
        });
        // Night bats: a thin squeak, a leathery flap and squeal, a papery flutter when beaten.
        d["bat"] = make(0.3f, b =>
        {
            Tone(b, 0, 0.06f, 3200, 4200, 0.12f, Wave.Triangle, decay: 40);
            Tone(b, 0.08f, 0.06f, 3600, 4600, 0.1f, Wave.Triangle, decay: 40);
            for (int i = 0; i < 3; i++) Noise(b, i * 0.07f, 0.04f, 0.18f, 900, 500, decay: 60, seed: 300 + i);
        });
        d["batshriek"] = make(0.4f, b =>
        {
            Tone(b, 0, 0.3f, 3000, 5200, 0.12f, Wave.Triangle, decay: 8, vibratoHz: 40, vibratoDepth: 300);
            for (int i = 0; i < 4; i++) Noise(b, i * 0.08f, 0.04f, 0.15f, 900, 500, decay: 60, seed: 304 + i);
        });
        d["bathurt"] = make(0.18f, b => Tone(b, 0, 0.14f, 4200, 2400, 0.14f, Wave.Triangle, decay: 20));
        d["batdie"] = make(0.5f, b =>
        {
            Tone(b, 0, 0.25f, 3800, 1600, 0.12f, Wave.Triangle, decay: 10);
            for (int i = 0; i < 6; i++) Noise(b, i * 0.05f, 0.04f, 0.2f * (1 - i / 7f), 1200, 600, decay: 60, seed: 310 + i);
        });
        // Grey wolves: a low growl before they spring, a long howl when they catch the scent, a yelp when hit.
        d["growl"] = make(0.6f, b =>
        {
            Tone(b, 0, 0.55f, 92, 80, 0.3f, Wave.Saw, attack: 0.08f, decay: 4, vibratoHz: 22, vibratoDepth: 10);
            Noise(b, 0, 0.55f, 0.3f, 500, 300, attack: 0.08f, decay: 4, seed: 320);
            for (int i = 0; i < b.Length; i++) b[i] = MathF.Tanh(b[i] * 1.8f) * 0.6f;
        });
        d["howl"] = make(1.6f, b =>
        {
            Tone(b, 0, 1.4f, 380, 560, 0.2f, Wave.Triangle, attack: 0.25f, decay: 1.6f, vibratoHz: 5, vibratoDepth: 8);
            Tone(b, 0.7f, 0.8f, 560, 420, 0.14f, Wave.Triangle, decay: 2.2f, vibratoHz: 5, vibratoDepth: 10);
            Tone(b, 0, 1.4f, 760, 1120, 0.05f, Wave.Sine, attack: 0.25f, decay: 1.6f);
            Reverb(b, 0.45f);
        });
        d["wolfhurt"] = make(0.25f, b =>
        {
            Tone(b, 0, 0.2f, 900, 500, 0.22f, Wave.Triangle, decay: 14);
            Noise(b, 0, 0.06f, 0.3f, 2500, 1200, decay: 40, seed: 322);
        });
        d["wolfdie"] = make(0.8f, b =>
        {
            Tone(b, 0, 0.6f, 700, 260, 0.2f, Wave.Triangle, decay: 4, vibratoHz: 6, vibratoDepth: 12);
            Noise(b, 0.1f, 0.4f, 0.25f, 800, 200, decay: 8, seed: 323);
        });
        // Crypt ghosts: a hollow rising moan, a breathy shiver when struck, a sigh fading upward when banished.
        d["ghost"] = make(1.1f, b =>
        {
            Tone(b, 0, 1f, 260, 420, 0.16f, Wave.Sine, attack: 0.3f, decay: 2, vibratoHz: 6, vibratoDepth: 18);
            Tone(b, 0, 1f, 392, 630, 0.08f, Wave.Sine, attack: 0.3f, decay: 2, vibratoHz: 6.5f, vibratoDepth: 20);
            Noise(b, 0, 1f, 0.12f, 1600, 900, attack: 0.3f, decay: 2, seed: 330);
            Reverb(b, 0.5f);
        });
        d["ghosthurt"] = make(0.35f, b =>
        {
            Noise(b, 0, 0.3f, 0.3f, 3000, 1400, attack: 0.02f, decay: 9, seed: 331);
            Tone(b, 0, 0.3f, 620, 480, 0.1f, Wave.Sine, decay: 9, vibratoHz: 18, vibratoDepth: 30);
        });
        d["ghostdie"] = make(1.2f, b =>
        {
            Tone(b, 0, 1f, 420, 1400, 0.14f, Wave.Sine, decay: 2.5f, vibratoHz: 8, vibratoDepth: 30);
            Noise(b, 0, 0.9f, 0.18f, 1200, 4000, decay: 3, seed: 332);
            Reverb(b, 0.55f);
        });
        // Dark mages: a low chuckle, a rising hum as the spell gathers, the whoosh of a bolt and its crackle on impact,
        // a shimmer when they blink away, and a crack of light when beaten.
        d["magelaugh"] = make(0.7f, b =>
        {
            for (int i = 0; i < 4; i++) Tone(b, i * 0.13f, 0.1f, 210 - i * 12, 170 - i * 12, 0.22f, Wave.Saw, decay: 16);
            Reverb(b, 0.3f);
        });
        d["magecast"] = make(0.8f, b =>
        {
            Tone(b, 0, 0.75f, 220, 660, 0.14f, Wave.Saw, attack: 0.5f, decay: 1, vibratoHz: 9, vibratoDepth: 12);
            Tone(b, 0, 0.75f, 440, 1320, 0.06f, Wave.Sine, attack: 0.5f, decay: 1);
            Reverb(b, 0.3f);
        });
        d["bolt"] = make(0.45f, b =>
        {
            Noise(b, 0, 0.4f, 0.4f, 700, 2600, attack: 0.02f, decay: 7, seed: 340);
            Tone(b, 0, 0.35f, 880, 440, 0.12f, Wave.Square, decay: 9);
        });
        d["boltpop"] = make(0.4f, b =>
        {
            for (int i = 0; i < 6; i++) Noise(b, i * 0.03f, 0.03f, 0.35f * (1 - i / 7f), 5000, 3000, decay: 90, seed: 341 + i);
            Tone(b, 0, 0.25f, 1200, 300, 0.15f, Wave.Triangle, decay: 14);
        });
        d["blink"] = make(0.4f, b =>
        {
            for (int i = 0; i < 5; i++) Tone(b, i * 0.05f, 0.12f, 1400 + i * 260, 1600 + i * 260, 0.07f, Wave.Sine, decay: 18);
            Reverb(b, 0.3f);
        });
        d["magehurt"] = make(0.3f, b =>
        {
            Tone(b, 0, 0.25f, 300, 180, 0.22f, Wave.Saw, decay: 12);
            Noise(b, 0, 0.08f, 0.3f, 1800, 800, decay: 40, seed: 350);
        });
        d["magedie"] = make(1.1f, b =>
        {
            Noise(b, 0, 0.2f, 0.6f, 4000, 800, decay: 12, seed: 351);
            Tone(b, 0, 0.8f, 330, 90, 0.2f, Wave.Saw, decay: 3);
            for (int i = 0; i < 4; i++) Tone(b, 0.15f + i * 0.08f, 0.3f, 1760 - i * 220, 1760 - i * 220, 0.05f, Wave.Sine, decay: 8);
            Reverb(b, 0.4f);
        });
        // A soft rising chime when food mends a heart.
        d["heal"] = make(0.7f, b =>
        {
            Tone(b, 0, 0.3f, 784, 784, 0.12f, Wave.Sine, decay: 7);
            Tone(b, 0.09f, 0.4f, 1175, 1175, 0.1f, Wave.Sine, decay: 6);
            Reverb(b, 0.25f);
        });
        d["dragon"] = make(3.2f, b =>
        {
            // A far-off roar rolling down from the peaks.
            Tone(b, 0, 2.4f, 140, 70, 0.35f, Wave.Saw, attack: 0.5f, decay: 1.1f, vibratoHz: 7, vibratoDepth: 9);
            Tone(b, 0.05f, 2.2f, 95, 52, 0.3f, Wave.Saw, attack: 0.6f, decay: 1.2f, vibratoHz: 5, vibratoDepth: 6);
            Noise(b, 0, 2.6f, 0.5f, 500, 140, attack: 0.5f, decay: 1.2f, seed: 63);
            for (int i = 0; i < b.Length; i++) b[i] = MathF.Tanh(b[i] * 1.6f) * 0.7f;
            Reverb(b, 0.6f, 0.84f);
        });
        d["build"] = make(0.9f, b =>
        {
            for (int i = 0; i < 4; i++)
            {
                Tone(b, i * 0.16f, 0.1f, 190, 110, 0.4f, decay: 30);
                Noise(b, i * 0.16f, 0.05f, 0.5f, 3500, 1500, decay: 60, seed: 64 + i);
            }
            Pluck(b, (int)(0.66f * Rate), Midi(76), 0.5f, 0.15f);
        });
        d["craft"] = make(0.55f, b =>
        {
            Noise(b, 0, 0.08f, 0.4f, 2500, 900, decay: 40, seed: 70);
            Tone(b, 0.06f, 0.08f, 1568, 1568, 0.12f, Wave.Triangle, decay: 20);
            Tone(b, 0.14f, 0.3f, 2093, 2093, 0.12f, Wave.Triangle, decay: 9);
        });
        d["levelup"] = make(2.6f, b =>
        {
            // A fanfare: a quick climb, then a big major chord ringing out, with sparkle on top.
            int[] climb = { 67, 72, 76, 79 };
            for (int i = 0; i < climb.Length; i++)
            {
                Tone(b, i * 0.09f, 0.12f, Midi(climb[i]), Midi(climb[i]), 0.13f, Wave.Square, decay: 14);
                Pluck(b, (int)(i * 0.09f * Rate), Midi(climb[i] - 12), 0.4f, 0.12f);
            }
            float t = 0.4f;
            foreach (int n in new[] { 72, 76, 79, 84 })
            {
                Tone(b, t, 1.3f, Midi(n), Midi(n), 0.09f, Wave.Square, attack: 0.01f, decay: 2.2f, vibratoHz: 5.5f, vibratoDepth: 0.004f);
                Bell(b, (int)(t * Rate), Midi(n + 12), 1.6f, 0.07f);
            }
            Tone(b, t, 1.2f, Midi(48), Midi(48), 0.22f, Wave.Triangle, decay: 2.5f);
            for (int i = 0; i < 10; i++) Tone(b, 0.45f + i * 0.08f, 0.06f, 2800 + i * 220, 3000 + i * 220, 0.03f, Wave.Triangle, decay: 30);
            Reverb(b, 0.4f);
        });
        d["firework_launch"] = make(0.7f, b =>
        {
            // A whistling rise.
            Tone(b, 0, 0.6f, 900, 2600, 0.06f, Wave.Sine, attack: 0.05f, decay: 2);
            Noise(b, 0, 0.5f, 0.12f, 2000, 5000, attack: 0.05f, decay: 5, highpass: true, seed: 81);
        });
        d["firework"] = make(1.4f, b =>
        {
            // The bang, then crackling sparks.
            Tone(b, 0, 0.25f, 140, 50, 0.5f, decay: 14);
            Noise(b, 0, 0.3f, 0.7f, 2500, 300, decay: 12, seed: 82);
            var r = new Random(83);
            for (int i = 0; i < 26; i++)
                Noise(b, 0.15f + (float)r.NextDouble() * 1.0f, 0.02f, 0.18f + (float)r.NextDouble() * 0.15f, 6000, 3000, decay: 120, highpass: true, seed: 84 + i);
            Reverb(b, 0.3f);
        });
        d["xp"] = make(0.12f, b => Tone(b, 0, 0.09f, 1760, 2093, 0.08f, Wave.Triangle, decay: 35));
        d["achieve"] = make(1.8f, b =>
        {
            // A bright little rise, a held chord, and a shimmer on top.
            int[] notes = { 72, 76, 79, 84 };
            for (int i = 0; i < notes.Length; i++) Pluck(b, (int)(i * 0.08f * Rate), Midi(notes[i]), 0.9f, 0.17f);
            Bell(b, (int)(0.34f * Rate), Midi(88), 1.3f, 0.13f);
            Bell(b, (int)(0.34f * Rate), Midi(84), 1.3f, 0.1f);
            Bell(b, (int)(0.34f * Rate), Midi(79), 1.3f, 0.08f);
            for (int i = 0; i < 6; i++) Tone(b, 0.36f + i * 0.07f, 0.06f, 3200 + i * 260, 3400 + i * 260, 0.035f, Wave.Triangle, decay: 30);
            Reverb(b, 0.35f);
        });
        d["teleport"] = make(2.0f, b =>
        {
            // A rising shimmer: a breathy swell, a glassy sweep up and a run of bells climbing away.
            Noise(b, 0, 1.0f, 0.10f, 900, 5200, attack: 0.5f, decay: 3);
            Tone(b, 0.05f, 1.0f, 330, 990, 0.10f, Wave.Triangle, attack: 0.4f, decay: 3, vibratoHz: 7, vibratoDepth: 12);
            Tone(b, 0.05f, 1.0f, 495, 1485, 0.06f, Wave.Sine, attack: 0.45f, decay: 3);
            int[] notes = { 74, 79, 83, 86, 91 };
            for (int i = 0; i < notes.Length; i++) Bell(b, (int)((0.25f + i * 0.13f) * Rate), Midi(notes[i]), 0.9f, 0.07f);
            Reverb(b, 0.45f);
        });
        d["arrive"] = make(1.6f, b =>
        {
            // Settling: a soft low hum and two bells, falling.
            Tone(b, 0, 0.6f, 660, 330, 0.08f, Wave.Triangle, attack: 0.02f, decay: 4);
            Bell(b, 0, Midi(86), 1.1f, 0.08f);
            Bell(b, (int)(0.12f * Rate), Midi(79), 1.2f, 0.08f);
            Noise(b, 0, 0.4f, 0.05f, 4000, 1200, decay: 8, seed: 91);
            Reverb(b, 0.4f);
        });
        d["place"] = make(0.2f, b =>
        {
            Tone(b, 0, 0.12f, 160, 100, 0.4f, decay: 35);
            Noise(b, 0, 0.06f, 0.4f, 1600, 600, decay: 50, seed: 71);
        });
        d["remove"] = make(0.22f, b =>
        {
            Tone(b, 0, 0.14f, 120, 200, 0.3f, decay: 30);
            Noise(b, 0, 0.07f, 0.3f, 1200, 2400, decay: 45, seed: 72);
        });
        d["gate"] = make(0.45f, b =>
        {
            Tone(b, 0, 0.3f, 300, 420, 0.08f, Wave.Saw, attack: 0.03f, decay: 6, vibratoHz: 35, vibratoDepth: 15);
            Tone(b, 0.28f, 0.1f, 140, 90, 0.35f, decay: 40);
        });
        d["wear"] = make(0.35f, b =>
        {
            Noise(b, 0, 0.25f, 0.3f, 1800, 3500, attack: 0.05f, decay: 10, highpass: true, seed: 73);
            Tone(b, 0.15f, 0.15f, 1319, 1319, 0.1f, Wave.Triangle, decay: 14);
        });
        d["cluck"] = make(0.35f, b =>
        {
            Tone(b, 0, 0.06f, 900, 700, 0.18f, Wave.Square, decay: 30);
            Tone(b, 0.12f, 0.1f, 1000, 650, 0.16f, Wave.Square, decay: 20);
        });
        d["baa"] = make(0.6f, b => Tone(b, 0, 0.55f, 330, 300, 0.16f, Wave.Saw, attack: 0.04f, decay: 3, vibratoHz: 18, vibratoDepth: 22));
        d["moo"] = make(1f, b =>
        {
            Tone(b, 0, 0.9f, 150, 120, 0.25f, Wave.Saw, attack: 0.12f, decay: 1.8f, vibratoHz: 4, vibratoDepth: 3);
            Tone(b, 0, 0.9f, 300, 240, 0.08f, Wave.Sine, attack: 0.12f, decay: 2f);
        });
        d["horse"] = make(0.7f, b =>
        {
            Tone(b, 0, 0.6f, 700, 420, 0.12f, Wave.Saw, attack: 0.02f, decay: 4, vibratoHz: 22, vibratoDepth: 60);
            Noise(b, 0, 0.3f, 0.2f, 1400, 500, decay: 8, seed: 74);
        });
        d["clop"] = make(0.16f, b =>
        {
            // A hoof on a packed dirt road: a hollow knock with a little grit.
            Tone(b, 0, 0.07f, 520, 300, 0.32f, Wave.Sine, decay: 55);
            Tone(b, 0.004f, 0.05f, 1150, 800, 0.08f, Wave.Triangle, decay: 70);
            Noise(b, 0, 0.05f, 0.16f, 2600, 1400, decay: 80, seed: 141);
        });
        d["fire"] = make(0.5f, b =>
        {
            var r = new Random(75);
            for (int i = 0; i < 9; i++) Noise(b, (float)r.NextDouble() * 0.4f, 0.03f, 0.3f, 3500, 2000, decay: 90, seed: 76 + i);
            Noise(b, 0, 0.5f, 0.15f, 300, 300, attack: 0.05f, decay: 3, seed: 90);
        });
    }

    public static float[] WindLoop()
    {
        var b = Buffer(6.5f);
        Noise(b, 0, 6.5f, 0.9f, 400, 400, attack: 0.001f, decay: 0, seed: 33);
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)Rate;
            b[i] *= 0.5f + 0.5f * MathF.Sin(t * 0.9f) * MathF.Sin(t * 0.37f + 1);
        }
        return MakeLoop(b, 0.8f);
    }

    public static float[] CricketLoop()
    {
        var b = Buffer(4.4f);
        var r = new Random(14);
        float t = 0;
        while (t < 4.2f)
        {
            for (int p = 0; p < 3; p++) Tone(b, t + p * 0.045f, 0.03f, 4400, 4500, 0.06f, decay: 40);
            t += 0.35f + (float)r.NextDouble() * 0.4f;
        }
        return MakeLoop(b, 0.3f);
    }
}
