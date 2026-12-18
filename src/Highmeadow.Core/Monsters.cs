namespace Highmeadow.Core;

/// <summary>The things that come out after dark, and the stone golems that sleep at the heart of old ruins.</summary>
public enum MonsterKind { Slime, Gnome, Skeleton, Golem, King, Bat, Wolf, Ghost, Mage, Mimic, Spider, Weaver }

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
        _ => 10 + (year - 1) * 4,
    };

    /// <summary>Health a hit from it takes: half a heart, or a whole one for a skeleton's club.</summary>
    public static int Damage(MonsterKind kind) => kind switch
    {
        MonsterKind.Skeleton => 10, MonsterKind.Golem => 15, MonsterKind.King => 18, MonsterKind.Wolf => 8, MonsterKind.Ghost => 6, MonsterKind.Mimic => 12, MonsterKind.Spider => 6, MonsterKind.Weaver => 10, _ => 5,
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
    public static MonsterKind Pick(Random rng, int totalDays, int minutes, bool noGrace = false, int level = 0, bool forest = false)
    {
        // In the woods, spiders: small quick ones from the first night, the big weavers from the third.
        if (forest && rng.NextDouble() < 0.4) return totalDays >= 3 && rng.NextDouble() < 0.25 ? MonsterKind.Weaver : MonsterKind.Spider;
        bool late = minutes >= 22 * 60 || minutes < 5 * 60;
        // On Hard, everything comes from the first night, and skeletons at any hour of it.
        if (noGrace) (totalDays, late) = (Math.Max(totalDays, 4), true);
        if (level >= 3) totalDays = Math.Max(totalDays, 4);
        if (level >= 6) late = true;
        int slime = 5, gnome = totalDays >= 2 ? 3 : 0, skeleton = totalDays >= 4 && late ? 2 + Math.Min(4, level / 4) : 0;
        // Bats from the third night, wolves (in packs) from the fifth; ghosts and mages only properly late,
        // ghosts from the sixth night and mages from the seventh (or for a farmer of level 5 or more).
        int bat = totalDays >= 3 ? 2 : 0, wolf = totalDays >= 5 ? 2 : 0;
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
    /// when the world lets them grow: 7% more health and 4% harder blows a level, up to 2½ and 2 times.
    /// </summary>
    public static float HealthGrowth(int level) => Math.Min(2.5f, 1 + 0.07f * level);
    public static float DamageGrowth(int level) => Math.Min(2f, 1 + 0.04f * level);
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
        _ => "night skeleton",
    };
}
