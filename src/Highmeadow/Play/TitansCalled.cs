using Highmeadow.Core;
using Microsoft.Xna.Framework;

namespace Highmeadow.Play;

/// <summary>
/// The fifteen bosses called up out in the valley with summoning items: the same brain as the bosses of the
/// ruins, each with its own handful of moves, sounds and colours.
/// </summary>
public sealed partial class Titan
{
    static Spec Called(MonsterKind kind) => kind switch
    {
        // A giant jack-o'-lantern on writhing vines: it bounces, lobs flaming pumpkins and calls gnomes.
        MonsterKind.PumpkinKing => new(40, 16, 9, 26, 44, new[] { TitanMove.Bite, TitanMove.Pounce, TitanMove.Lob, TitanMove.Summon },
            "gnomecackle", "titanroar", "bonk", "rockbreak", "flames", new(255, 190, 60), new(6, -26))
            { Brood = MonsterKind.Gnome, BroodCount = 2, Cap = 4, Lobbed = Missile.Molotov, Lobs = 3, LeapHeight = 40, LobSpread = 44,
              WarnColor = new(255, 150, 30), BiteWarn = "bushrustle", BiteHit = "bigswing", PounceWarn = "gnomecackle", SpringSound = "jump", LandSound = "bigland" },

        // A tall ragged scarecrow: it scatters into crows and comes together elsewhere, sweeps its sickle and flings crows.
        MonsterKind.ScarecrowBaron => new(54, 10, 6, 30, 26, new[] { TitanMove.Bite, TitanMove.Blink, TitanMove.Volley, TitanMove.Summon },
            "crow", "laugh", "bushrustle", "crow", "crow", new(255, 214, 80), new(3, -49))
            { Brood = MonsterKind.Bat, BroodCount = 3, Cap = 5, Shot = Missile.Sting, Shots = 5, Spread = 0.8f, Tint = new(40, 36, 52),
              WarnColor = new(255, 200, 70), BiteWarn = "swing", BiteHit = "bigswing", ShotSound = "crow", BlinkSound = "flutter" },

        // A walking oak: slow, very tough; it drives its roots into the ground, hurls logs and wakes the gnomes.
        MonsterKind.ElderTreant => new(58, 16, 16, 14, 46, new[] { TitanMove.Bite, TitanMove.Slam, TitanMove.Lob, TitanMove.Summon },
            "treefall", "titanroar", "chop", "treefall", "rumble", new(160, 255, 120), new(6, -44))
            { Brood = MonsterKind.Gnome, BroodCount = 2, Cap = 4, Lobbed = Missile.Boulder, Lobs = 2,
              WarnColor = new(140, 255, 90), BiteWarn = "creak", BiteHit = "bigswing" },

        // A giant crowned bee hovering high: fans of stingers, and a dive.
        MonsterKind.HiveEmpress => new(34, 14, 5, 38, 36, new[] { TitanMove.Bite, TitanMove.Volley, TitanMove.Charge },
            "buzz", "buzz", "bathurt", "batdie", "buzz", new(255, 120, 40), new(15, -20))
            { Shot = Missile.Sting, Shots = 5, Spread = 0.7f, Tint = new(255, 214, 60), Hover = 14,
              WarnColor = new(255, 210, 40), BiteWarn = "buzz", BiteHit = "bite", ChargeWarn = "buzz", ChargeGo = "buzz", ShotSound = "swing" },

        // A huge mole with digging claws: it burrows and bursts up elsewhere, slams, charges and flings rocks.
        MonsterKind.MoleTyrant => new(30, 18, 12, 28, 50, new[] { TitanMove.Bite, TitanMove.Slam, TitanMove.Charge, TitanMove.Lob, TitanMove.Blink },
            "dig", "titanroar", "boarhurt", "critterdown", "dig", new(255, 96, 96), new(22, -18))
            { Lobbed = Missile.Boulder, Lobs = 2, WarnColor = new(255, 170, 90),
              BiteWarn = "sniff", BiteHit = "bigswing", ChargeWarn = "boargrunt", ChargeGo = "boarcharge", BlinkSound = "dig" },

        // A giant warty toad: high leaps that shake the ground, a lashing tongue, bog venom and slimes.
        MonsterKind.BogMonarch => new(34, 18, 11, 20, 52, new[] { TitanMove.Pounce, TitanMove.Bite, TitanMove.Lob, TitanMove.Summon },
            "frog", "frog", "slime", "slimedie", "frog", new(255, 224, 70), new(14, -30))
            { Brood = MonsterKind.Slime, BroodCount = 3, Cap = 6, Lobbed = Missile.Venom, Lobs = 2, LeapHeight = 50,
              WarnColor = new(170, 255, 80), BiteWarn = "frog", BiteHit = "chomp", PounceWarn = "frog", SpringSound = "jump", LandSound = "bigland" },

        // A giant storm bird: fans of lightning, a dive and a swoop.
        MonsterKind.StormRoc => new(40, 16, 7, 40, 44, new[] { TitanMove.Bite, TitanMove.Volley, TitanMove.Charge, TitanMove.Pounce },
            "screech", "thunderclap", "bathurt", "thunder", "thunder", new(255, 255, 180), new(22, -34))
            { Shot = Missile.Bolt, Shots = 5, Spread = 0.8f, Tint = new(255, 236, 120), Hover = 18,
              WarnColor = new(255, 240, 120), BiteWarn = "screech", BiteHit = "peck", PounceWarn = "screech", SpringSound = "flutter",
              ChargeWarn = "screech", ChargeGo = "flutter", ShotSound = "thunderclap" },

        // A great lizard of cooling lava: molten rock lobbed, a charge and a snap.
        MonsterKind.MagmaSalamander => new(24, 18, 10, 32, 54, new[] { TitanMove.Bite, TitanMove.Charge, TitanMove.Lob },
            "forgeroar", "forgeroar", "sizzle", "fizzle", "flames", new(255, 236, 110), new(26, -18))
            { Lobbed = Missile.Slag, Lobs = 3, WarnColor = new(255, 120, 30),
              BiteWarn = "sizzle", BiteHit = "chomp", ChargeWarn = "forgeroar", ChargeGo = "boarcharge" },

        // A huge shaggy ape of the peaks: it pounds the ground, hurls snowballs, throws ice and charges.
        MonsterKind.Yeti => new(48, 15, 14, 24, 40, new[] { TitanMove.Slam, TitanMove.Lob, TitanMove.Volley, TitanMove.Charge },
            "titanroar", "titanroar", "boargrunt", "golemdie", "icecrack", new(110, 224, 255), new(8, -40))
            { Shot = Missile.Frost, Shots = 3, Spread = 0.5f, Lobbed = Missile.Boulder, Lobs = 1,
              WarnColor = new(120, 220, 255), ChargeWarn = "growl", ChargeGo = "boarcharge" },

        // A great old mushroom: clouds of spores, slimes, a slam, and it bursts into spores to grow back elsewhere.
        MonsterKind.MushroomMatriarch => new(46, 15, 12, 14, 42, new[] { TitanMove.Lob, TitanMove.Summon, TitanMove.Slam, TitanMove.Blink },
            "bloom", "rumble", "plop", "slimedie", "fizzle", new(210, 255, 150), new(6, -30))
            { Brood = MonsterKind.Slime, BroodCount = 2, Cap = 5, Lobbed = Missile.Venom, Lobs = 4, LobSpread = 50,
              WarnColor = new(220, 120, 255), BlinkSound = "fizzle" },

        // A knight of brass and gears: it charges, slams and fires brass bolts.
        MonsterKind.ClockworkKnight => new(50, 12, 15, 24, 32, new[] { TitanMove.Bite, TitanMove.Charge, TitanMove.Slam, TitanMove.Volley },
            "tick", "clang", "clang", "chains", "tick", new(120, 224, 255), new(5, -44))
            { Shot = Missile.Sting, Shots = 3, Spread = 0.35f, Tint = new(236, 190, 90),
              WarnColor = new(120, 210, 255), BiteWarn = "tick", BiteHit = "superswing", ChargeWarn = "tick", ChargeGo = "kingdash", ShotSound = "clang" },

        // A giant pale moth: fans of moonlit dust, vanishing, and bats.
        MonsterKind.MoonMoth => new(36, 14, 4, 34, 40, new[] { TitanMove.Volley, TitanMove.Blink, TitanMove.Summon, TitanMove.Bite },
            "flutter", "chime", "bathurt", "batdie", "chime", new(214, 236, 255), new(6, -30))
            { Brood = MonsterKind.Bat, BroodCount = 3, Cap = 5, Shot = Missile.Bolt, Shots = 5, Spread = 0.9f, Tint = new(200, 226, 255),
              Hover = 16, Keep = 60, BlinkFar = true, Bursts = 1,
              WarnColor = new(190, 220, 255), BiteWarn = "flutter", BiteHit = "bite", ShotSound = "chime", BlinkSound = "flutter" },

        // A great lizard grown over with crystals: fans of crystal shards, a charge and a snap.
        MonsterKind.CrystalBasilisk => new(26, 18, 11, 30, 54, new[] { TitanMove.Bite, TitanMove.Volley, TitanMove.Charge },
            "chime", "titanroar", "glass", "shatter", "chime", new(255, 130, 230), new(26, -20))
            { Shot = Missile.Sting, Shots = 5, Spread = 0.6f, Tint = new(232, 160, 255),
              WarnColor = new(240, 140, 255), BiteWarn = "spiderhiss", BiteHit = "chomp", ChargeWarn = "chime", ChargeGo = "boarcharge", ShotSound = "glass" },

        // A great black stag with glowing antlers: it charges, steps out of the dusk elsewhere, throws shadow bolts and calls ghosts.
        MonsterKind.ShadowStag => new(50, 15, 9, 40, 44, new[] { TitanMove.Bite, TitanMove.Charge, TitanMove.Blink, TitanMove.Volley, TitanMove.Summon },
            "bellow", "bellow", "boarhurt", "ghostdie", "ghost", new(150, 255, 210), new(18, -44))
            { Brood = MonsterKind.Ghost, BroodCount = 2, Cap = 3, Shot = Missile.Bolt, Shots = 3, Spread = 0.45f, Tint = new(120, 255, 190), Alpha = 0.96f,
              WarnColor = new(110, 255, 190), BiteWarn = "snort", BiteHit = "bigswing", ChargeWarn = "bellow", ChargeGo = "hoof", ShotSound = "ghost" },

        // A giant golden scorpion: it springs and stings, lobs venom and charges.
        _ => new(28, 18, 10, 32, 52, new[] { TitanMove.Bite, TitanMove.Pounce, TitanMove.Lob, TitanMove.Charge },
            "spiderskitter", "screech", "spiderhurt", "spiderdie", "spiderhiss", new(255, 90, 40), new(24, -18))
            { Lobbed = Missile.Venom, Lobs = 2, WarnColor = new(255, 190, 40),
              BiteWarn = "spiderhiss", BiteHit = "spiderbite", PounceWarn = "spiderhiss", SpringSound = "spiderskitter", ChargeWarn = "spiderskitter", ChargeGo = "spiderskitter" },
    };
}
