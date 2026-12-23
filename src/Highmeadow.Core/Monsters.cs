namespace Highmeadow.Core;

/// <summary>
/// The things that come out after dark, and the bosses that guard the great chest at the heart of every
/// old ruin (the stone golem and, after it, the nine others: new kinds go on the end, as saves keep the number).
/// </summary>
public enum MonsterKind
{
    Slime, Gnome, Skeleton, Golem, King, Bat, Wolf, Ghost, Mage, Mimic, Spider, Weaver,
    IronGolem, BroodQueen, FrostWidow, VenomMother, BoneColossus, SlimeSovereign, WraithLord, DireAlpha, Archmage,
    // Called up out in the valley with a summoning item (see Summons).
    PumpkinKing, ScarecrowBaron, ElderTreant, HiveEmpress, MoleTyrant, BogMonarch, StormRoc, MagmaSalamander, Yeti,
    MushroomMatriarch, ClockworkKnight, MoonMoth, CrystalBasilisk, ShadowStag, AmberScorpion,
}

/// <summary>
/// The kinds of skeleton: the plain one with a bone club; a quick one with a knife; one behind a
/// wooden shield that takes a blow before it breaks; an archer that keeps its distance; and a big
/// brute that flashes red before it throws a bomb or a fire bottle at the farmer's feet.
/// </summary>
public enum SkeletonType { Club, Knife, Shield, Archer, Brute }

/// <summary>
/// The night monsters' numbers: how tough they are, how hard they hit, and when they turn up.
/// Health is in points, ten to a heart.
/// </summary>
public static class Monsters
{
    /// <summary>Points of health a monster starts with, tougher from the second year on.</summary>
    public static int MaxHp(MonsterKind kind, int year) => kind switch
    {
        MonsterKind.Slime => 3 + (year - 1) * 2,
        MonsterKind.Gnome => 4 + (year - 1) * 2,
        MonsterKind.Golem => 90 + (year - 1) * 30,
        MonsterKind.King => 150 + (year - 1) * 40,
        MonsterKind.Bat => 3 + (year - 1) * 2,
        MonsterKind.Wolf => 9 + (year - 1) * 3,
        MonsterKind.Ghost => 7 + (year - 1) * 3,
        MonsterKind.Mage => 12 + (year - 1) * 4,
        MonsterKind.Mimic => 24 + (year - 1) * 8,
        MonsterKind.Spider => 4 + (year - 1) * 2,
        MonsterKind.Weaver => 18 + (year - 1) * 6,
        MonsterKind.IronGolem => 130 + (year - 1) * 40,
        MonsterKind.BroodQueen or MonsterKind.VenomMother => 110 + (year - 1) * 35,
        MonsterKind.FrostWidow => 105 + (year - 1) * 35,
        MonsterKind.BoneColossus => 125 + (year - 1) * 40,
        MonsterKind.SlimeSovereign => 100 + (year - 1) * 30,
        MonsterKind.WraithLord => 100 + (year - 1) * 35,
        MonsterKind.DireAlpha => 105 + (year - 1) * 35,
        MonsterKind.Archmage => 95 + (year - 1) * 30,
        _ when Summons.ForBoss(kind) is { } sd => sd.Hp + (year - 1) * sd.Hp / 3,
        _ => 10 + (year - 1) * 4,
    };

    /// <summary>Health a hit from it takes: half a heart, or a whole one for a skeleton's club.</summary>
    public static int Damage(MonsterKind kind) => kind switch
    {
        MonsterKind.Skeleton => 10, MonsterKind.Golem => 15, MonsterKind.King => 18, MonsterKind.Wolf => 8, MonsterKind.Ghost => 6, MonsterKind.Mimic => 12, MonsterKind.Spider => 6, MonsterKind.Weaver => 10,
        MonsterKind.IronGolem => 18, MonsterKind.BoneColossus => 16, MonsterKind.DireAlpha => 14,
        MonsterKind.BroodQueen or MonsterKind.FrostWidow or MonsterKind.VenomMother or MonsterKind.SlimeSovereign => 12,
        MonsterKind.WraithLord or MonsterKind.Archmage => 11,
        _ when Summons.ForBoss(kind) is { } sd => sd.Damage,
        _ => 5,
    };

    /// <summary>
    /// The ten bosses that can be found asleep before the great chest at the heart of a ruin. Which one
    /// guards which ruin is fixed by the ruin, so a ruin always has the same boss.
    /// </summary>
    public static readonly MonsterKind[] VaultBosses =
    {
        MonsterKind.Golem, MonsterKind.IronGolem, MonsterKind.BroodQueen, MonsterKind.FrostWidow, MonsterKind.VenomMother,
        MonsterKind.BoneColossus, MonsterKind.SlimeSovereign, MonsterKind.WraithLord, MonsterKind.DireAlpha, MonsterKind.Archmage,
    };

    /// <summary>The boss asleep in a ruin's great chamber, the same each visit.</summary>
    public static MonsterKind VaultBoss(int buildingId) => VaultBosses[(int)((uint)(buildingId * 7 + 3) * 2654435761u % (uint)VaultBosses.Length)];

    /// <summary>One of the ten ruin bosses (not the hollow king, who has his own throne).</summary>
    public static bool IsVaultBoss(MonsterKind kind) => Array.IndexOf(VaultBosses, kind) >= 0;

    /// <summary>Any boss: the ten of the great chambers, the hollow king, and the fifteen called up with summoning items.</summary>
    public static bool IsBoss(MonsterKind kind) => kind == MonsterKind.King || IsVaultBoss(kind) || Summons.IsSummoned(kind);

    /// <summary>The giant spiders: the brood queen, the frost widow and the venom mother.</summary>
    public static bool IsGiantSpider(MonsterKind kind) => kind is MonsterKind.BroodQueen or MonsterKind.FrostWidow or MonsterKind.VenomMother;

    /// <summary>A frost widow's shard: it stings, and freezes the farmer where they stand for a moment.</summary>
    public const int FrostDamage = 7;
    public const float FrostHold = 0.9f;
    /// <summary>A venom mother's glob: it bursts into a pool of poison that burns like fire.</summary>
    public const int VenomDamage = 8;
    /// <summary>A gob of molten iron from an iron golem: it splashes into a patch of burning ground.</summary>
    public const int SlagDamage = 10;

    static readonly Dictionary<MonsterKind, string[]> BossNames = new()
    {
        [MonsterKind.IronGolem] = new[] { "Anvilheart", "Old Clangor", "Rivetjaw", "Cinderplate", "Slagfist", "Hammerfall", "Bellowsback", "Ironsides" },
        [MonsterKind.BroodQueen] = new[] { "Skreeva", "Mother Nettle", "Vexa", "Ossira", "Krith", "Old Many-Eyes", "Thessaly", "Grimsilk" },
        [MonsterKind.FrostWidow] = new[] { "Rimeweb", "Sister Sleet", "Hoarveil", "Glissa", "Wintersilk", "Isolde Frostfang", "Nivra", "Old Icemother" },
        [MonsterKind.VenomMother] = new[] { "Mother Blight", "Gall", "Nightshade", "Vireen", "Bilefang", "Hemlock", "Old Sickle", "Murka" },
        [MonsterKind.BoneColossus] = new[] { "Marrowmount", "Old Ribcage", "Ossuary", "Gravejaw", "Calcifax", "Tombshank", "Knucklebones", "Skullhorn" },
        [MonsterKind.SlimeSovereign] = new[] { "King Glob", "Queen Ooze", "His Wobbliness", "Gloopus the Great", "Lord Squelch", "Dame Jellica", "Big Burble", "Emperor Splotch" },
        [MonsterKind.WraithLord] = new[] { "Morvane", "Duke Pallor", "Hollowcrown", "Ysmeer", "Lord Gloam", "Vesperine", "Count Shroud", "Old Grief" },
        [MonsterKind.DireAlpha] = new[] { "Greyfang", "Old Scar", "Ashmane", "Howlmother", "Rend", "Moonjaw", "Blackruff", "Frostpelt" },
        [MonsterKind.Archmage] = new[] { "Zerathis", "Malvoren", "Isaura the Grey", "Corvin Ashe", "Nethra", "Orlok the Learned", "Sabeth", "Quillon Vane" },
    };

    /// <summary>The name of the boss in a ruin's great chamber, the same each visit: a golem's own name, or one of its kind's.</summary>
    public static string BossName(MonsterKind kind, int buildingId)
    {
        if (!BossNames.TryGetValue(kind, out var names)) return GolemName(buildingId);
        return names[(int)((uint)(buildingId + 11) * 2246822519u % (uint)names.Length)];
    }

    /// <summary>What a boss is, after its name on its bar: "Anvilheart, the Iron Golem".</summary>
    public static string Epithet(MonsterKind kind) => kind switch
    {
        MonsterKind.Golem => "the Stone Golem",
        MonsterKind.King => "the Hollow King",
        MonsterKind.IronGolem => "the Iron Golem",
        MonsterKind.BroodQueen => "the Brood Queen",
        MonsterKind.FrostWidow => "the Frost Widow",
        MonsterKind.VenomMother => "the Venom Mother",
        MonsterKind.BoneColossus => "the Bone Colossus",
        MonsterKind.SlimeSovereign => "the Slime Sovereign",
        MonsterKind.WraithLord => "the Wraith Lord",
        MonsterKind.DireAlpha => "the Dire Alpha",
        MonsterKind.Archmage => "the Archmage",
        _ => Summons.ForBoss(kind)?.Epithet ?? "",
    };

    /// <summary>A weaver spider's web: a sting as it hits, then it holds the farmer fast.</summary>
    public const int WebDamage = 4;
    /// <summary>How long a weaver glows red before it spits, and how long its web holds the farmer.</summary>
    public const float WebWarn = 1.5f, WebHold = 2f;

    /// <summary>The colours small spiders come in: black, brown, green, pale, crimson, violet.</summary>
    public const int SpiderColours = 6;

    /// <summary>Is this stretch of the valley woodland, where spiders come out after dark?</summary>
    public static bool Forest(Biome b) => b is Biome.PineForest or Biome.BirchGrove or Biome.OakWood or Biome.MapleWood or Biome.Marsh;

    /// <summary>The mimic's first bite, when the lid comes up: it takes the farmer by surprise.</summary>
    public const int MimicAmbush = 15;

    /// <summary>A mage's bolt of violet fire.</summary>
    public const int BoltDamage = 9;
    /// <summary>A summoned boss's stinger, crow, brass bolt or crystal shard: it flies straight and stings.</summary>
    public const int StingDamage = 7;

    /// <summary>The king's charge: the whole weight of him behind the sword.</summary>
    public const int DashDamage = 26;

    /// <summary>A golem's thrown boulder.</summary>
    public const int BoulderDamage = 12;

    /// <summary>How much tougher a golem is in a grander ruin (tier 0 to 2): half as tough again for each step.</summary>
    public static float GolemToughness(int tier) => 1 + 0.5f * Math.Clamp(tier, 0, 2);

    static readonly string[] GolemNames = { "Mossback", "Old Bramblestone", "Fernhollow", "Granite Bloom", "Ivyheart", "Thornshoulder", "Lichenjaw", "Cobblepetal" };

    /// <summary>The name of the golem sleeping in a ruin, the same each visit.</summary>
    public static string GolemName(int buildingId) => GolemNames[(int)((uint)buildingId * 2654435761u % (uint)GolemNames.Length)];

    static readonly string[] KingNames = { "Osric", "Varrow", "Aldwin", "Corvane", "Ebrick", "Malgrave", "Hollen", "Thessar" };

    /// <summary>The name of the king on a castle's throne, the same each visit.</summary>
    public static string KingName(int buildingId) => KingNames[(int)((uint)(buildingId + 7) * 2246822519u % (uint)KingNames.Length)];

    /// <summary>What goes in the beaten-bosses list for a castle's king (the golem's is the building id itself).</summary>
    public static int KingKey(int buildingId) => -buildingId - 1;

    /// <summary>How many may be about at once: a few at first, more as the days go by.</summary>
    public static int MostAtOnce(int totalDays) => Math.Min(8, 3 + totalDays / 8);

    /// <summary>
    /// Which monster comes out next. Slimes from the first night; gnomes from the second;
    /// skeletons from the fourth, and only late (after ten). A farmer of level 3 or more meets
    /// skeletons whatever the day, from level 6 at any hour, and more of them the higher they go.
    /// </summary>
    /// <param name="wolves">Somebody has asked the farmer to hunt wolves: there are a lot more of them about.</param>
    public static MonsterKind Pick(Random rng, int totalDays, int minutes, bool noGrace = false, int level = 0, bool forest = false, bool wolves = false)
    {
        // In the woods, spiders: small quick ones from the first night, the big weavers from the third.
        if (forest && rng.NextDouble() < 0.4) return totalDays >= 3 && rng.NextDouble() < 0.25 ? MonsterKind.Weaver : MonsterKind.Spider;
        bool late = minutes >= 22 * 60 || minutes < 5 * 60;
        // On Hard, everything comes from the first night, and skeletons at any hour of it.
        if (noGrace) (totalDays, late) = (Math.Max(totalDays, 4), true);
        if (level >= 3) totalDays = Math.Max(totalDays, 4);
        if (level >= 6) late = true;
        int slime = 5, gnome = totalDays >= 2 ? 3 : 0, skeleton = totalDays >= 4 && late ? 2 + Math.Min(4, level / 4) : 0;
        // Bats from the third night, and wolves (in packs, and most of all in the woods); ghosts and mages only
        // properly late, ghosts from the sixth night and mages from the seventh (or for a farmer of level 5 or more).
        int bat = totalDays >= 3 ? 2 : 0, wolf = totalDays < 3 ? 0 : wolves ? 12 : forest ? 7 : 5;
        int ghost = totalDays >= 6 && late ? 1 : 0, mage = (totalDays >= 7 || level >= 5) && late ? 1 + Math.Min(2, level / 8) : 0;
        int r = rng.Next(slime + gnome + skeleton + bat + wolf + ghost + mage);
        if ((r -= slime) < 0) return MonsterKind.Slime;
        if ((r -= gnome) < 0) return MonsterKind.Gnome;
        if ((r -= skeleton) < 0) return MonsterKind.Skeleton;
        if ((r -= bat) < 0) return MonsterKind.Bat;
        if ((r -= wolf) < 0) return MonsterKind.Wolf;
        if ((r -= ghost) < 0) return MonsterKind.Ghost;
        return MonsterKind.Mage;
    }

    /// <summary>
    /// Which kind of skeleton comes. Plain ones always can; knives and shields from the second
    /// night (or level 2); archers from the third (level 3); brutes from the fifth (level 5). The
    /// higher the farmer's level, the more of the harder kinds.
    /// </summary>
    public static SkeletonType PickSkeleton(Random rng, int totalDays, int level, bool hard = false)
    {
        int stage = Math.Max(totalDays + (hard ? 2 : 0), level + 1);
        int club = 10, knife = stage >= 2 ? 5 + level / 2 : 0, shield = stage >= 2 ? 5 + level / 2 : 0;
        int archer = stage >= 3 ? 4 + level / 2 : 0, brute = stage >= 5 ? 1 + level / 3 : 0;
        int r = rng.Next(club + knife + shield + archer + brute);
        if ((r -= club) < 0) return SkeletonType.Club;
        if ((r -= knife) < 0) return SkeletonType.Knife;
        if ((r -= shield) < 0) return SkeletonType.Shield;
        return r < archer ? SkeletonType.Archer : SkeletonType.Brute;
    }

    /// <summary>How tough each kind of skeleton is, next to a plain one.</summary>
    public static float Toughness(SkeletonType t) => t switch
    {
        SkeletonType.Knife => 0.7f,
        SkeletonType.Archer => 0.6f,
        SkeletonType.Brute => 2.6f,
        _ => 1,
    };

    /// <summary>Health each blow takes: a knife's quick jab or an arrow half a heart, a brute's slam or bomb a heart and a half.</summary>
    public static int Damage(SkeletonType t) => t switch
    {
        SkeletonType.Knife or SkeletonType.Archer => 5,
        SkeletonType.Brute => 15,
        _ => 10,
    };

    /// <summary>Health a fire bottle's flames take each time they lick the farmer.</summary>
    public const int FireDamage = 5;

    /// <summary>
    /// How much tougher (more health), harder-hitting and quicker monsters are as the farmer levels up,
    /// when the world lets them grow: 7% more health and 4% harder blows a level, up to 2½ and 2 times. After that
    /// they still grow, only slowly, up to 4 and 2½ times, as the swords do.
    /// </summary>
    public static float HealthGrowth(int level) => level <= SlowFrom ? 1 + 0.07f * level : Math.Min(4f, 1 + 0.07f * SlowFrom + 0.02f * (level - SlowFrom));
    public static float DamageGrowth(int level) => level <= 25 ? 1 + 0.04f * level : Math.Min(2.5f, 2 + 0.01f * (level - 25));
    /// <summary>The level from which monsters grow slowly.</summary>
    const int SlowFrom = 21;
    /// <summary>The great ones keep up with the farmer's sword for longer: up to six times as tough, so that no boss is ever down in a few blows.</summary>
    public static float BossGrowth(int level) => level <= SlowFrom ? HealthGrowth(level) : Math.Min(6f, HealthGrowth(SlowFrom) + 0.045f * (level - SlowFrom));
    /// <summary>How much tougher this kind is for a farmer of this level.</summary>
    public static float HealthGrowth(MonsterKind kind, int level) => IsBoss(kind) ? BossGrowth(level) : HealthGrowth(level);
    public static float PaceGrowth(int level) => Math.Min(1.3f, 1 + 0.012f * level);
    public static double ChampionGrowth(int level) => Math.Min(0.12, 0.006 * level);
    /// <summary>One more monster about at once for every five levels, up to four more.</summary>
    public static int NumbersGrowth(int level) => Math.Min(4, level / 5);

    public static string Name(SkeletonType t) => t switch
    {
        SkeletonType.Knife => "skeleton cutthroat",
        SkeletonType.Shield => "shield skeleton",
        SkeletonType.Archer => "skeleton archer",
        SkeletonType.Brute => "skeleton brute",
        _ => "night skeleton",
    };

    public static string Name(MonsterKind kind) => kind switch
    {
        MonsterKind.Slime => "night slime",
        MonsterKind.Gnome => "night gnome",
        MonsterKind.Golem => "stone golem",
        MonsterKind.King => "hollow king",
        MonsterKind.Bat => "night bat",
        MonsterKind.Wolf => "grey wolf",
        MonsterKind.Ghost => "crypt ghost",
        MonsterKind.Mage => "dark mage",
        MonsterKind.Mimic => "mimic",
        MonsterKind.Spider => "spider",
        MonsterKind.Weaver => "weaver spider",
        MonsterKind.IronGolem => "iron golem",
        MonsterKind.BroodQueen => "brood queen",
        MonsterKind.FrostWidow => "frost widow",
        MonsterKind.VenomMother => "venom mother",
        MonsterKind.BoneColossus => "bone colossus",
        MonsterKind.SlimeSovereign => "slime sovereign",
        MonsterKind.WraithLord => "wraith lord",
        MonsterKind.DireAlpha => "dire alpha",
        MonsterKind.Archmage => "archmage",
        MonsterKind.Skeleton => "night skeleton",
        _ => Summons.ForBoss(kind)?.Kind ?? "night skeleton",
    };
}
