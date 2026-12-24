namespace Highmeadow.Core;

/// <summary>What an enchanted tool does beyond an ordinary one of its kind.</summary>
public enum Enchant
{
    None,
    /// <summary>A hoe that never tires the farmer, and leaves the patch it tills wet with dew: watered for the day.</summary>
    Dew,
    /// <summary>A can that waters the square of nine and never runs dry.</summary>
    Rain,
    /// <summary>An axe or pickaxe that brings down whatever it hits in one blow.</summary>
    OneBlow,
    /// <summary>A scythe that cuts everything three paces round.</summary>
    Gale,
    /// <summary>The masterhammer: one blow, and the eight round what it hits go too.</summary>
    Ring,
    /// <summary>A great axe or a sledgehammer: what stands on either side of what it hits is hit, too.</summary>
    Twin,
    /// <summary>The harvest sickle: picks whatever is ripe two paces round, and sows it again.</summary>
    Reap,
    /// <summary>A sword that's drawn back in half the time.</summary>
    Quick,
    /// <summary>A sword that sweeps far and wide, and comes round slowly.</summary>
    Wide,
    /// <summary>A sword that leaves whatever it hits slow with cold.</summary>
    Frost,
    /// <summary>A sword whose cuts go on burning.</summary>
    Ember,
    /// <summary>A sword that gives back half a heart now and then.</summary>
    Thorn,
    /// <summary>A sword that skeletons, ghosts and shadows can't bear.</summary>
    Sun,
}

/// <summary>
/// A potion: either boosts that last some minutes of the day (Minutes &gt; 0), or something that
/// happens at once when it's drunk (Instant).
/// </summary>
public sealed record PotionDef(string Id, (Boost Boost, float Amount)[] Boosts, int Minutes, string Effect, string? Instant = null);

/// <summary>A potion working on the farmer: a boost, until a minute of the calendar.</summary>
public sealed class Brew
{
    public string Potion { get; set; } = "";
    public Boost Boost { get; set; }
    public float Amount { get; set; }
    /// <summary>When it wears off: days times 1440 plus the minute of the day.</summary>
    public int Until { get; set; }
}

/// <summary>The witch's craft: potions, enchanted tools and magic things to put about the place.</summary>
public static class Witchcraft
{
    public const string Cauldron = "cauldron";

    /// <summary>Instant effects.</summary>
    public const string Grow = "grow", Rain = "rain", Mend = "mend";

    public static readonly PotionDef[] Potions =
    {
        new("swift_draught", new[] { (Boost.MoveSpeed, 0.4f) }, 180, "Run much faster for three hours."),
        new("owl_tonic", new[] { (Boost.NightSight, 1.5f) }, 480, "See in the dark for eight hours."),
        new("leap_potion", new[] { (Boost.JumpPower, 0.6f), (Boost.Glide, 1f) }, 180, "Jump higher and glide (hold Space falling) for three hours."),
        new("luck_brew", new[] { (Boost.LootLuck, 0.3f), (Boost.GoldFind, 0.3f), (Boost.SellPrice, 0.1f) }, 720, "Luckier loot, richer purses and better prices for twelve hours."),
        new("giant_brew", new[] { (Boost.MeleeDamage, 2f), (Boost.ToolPower, 0.3f) }, 180, "Hit harder with sword and tools for three hours."),
        new("growth_elixir", Array.Empty<(Boost, float)>(), 0, "Every crop within three paces grows on to its next stage at once.", Grow),
        new("rain_bottle", Array.Empty<(Boost, float)>(), 0, "A little cloud waters every patch within five paces.", Rain),
        new("heal_draught", Array.Empty<(Boost, float)>(), 0, "Mends every heart at once.", Mend),
    };

    public static PotionDef? Potion(string? id) => id == null ? null : Array.Find(Potions, p => p.Id == id);

    /// <summary>The enchanted tools: one in each witch's stock.</summary>
    public static readonly string[] Tools = { "moon_hoe", "rain_can", "thunder_axe", "star_pick", "wind_scythe" };

    /// <summary>Magic ornaments and the two magic building blocks.</summary>
    public static readonly string[] Decor =
    {
        "glow_mushrooms", "crystal_cluster", "rune_stone", "moon_jar", "star_lantern", "floating_candles",
        "crystal_ball", "spell_lectern", "owl_perch", "toadstool_ring", "enchanted_rose", "witch_broom",
        "moonstone_wall", "rune_floor",
    };

    /// <summary>
    /// What a witch sells besides her clothes: a cauldron, one enchanted tool, two potions and two magic
    /// ornaments, picked for her hut. Drawn from their own dice, so the clothes she had stay the same. (At the first rank
    /// it's the cauldron, the tool and one potion.)
    /// </summary>
    public const int SmallWares = 3;

    public static List<string> Wares(int seed, int hutX, int rank = 1)
    {
        var rng = new Random(Seeds.Mix(seed, hutX, 919));
        var list = new List<string> { Cauldron, Tools[rng.Next(Tools.Length)] };
        list.AddRange(Potions.Select(p => p.Id).OrderBy(_ => rng.Next()).Take(2));
        list.AddRange(Decor.OrderBy(_ => rng.Next()).Take(2));
        if (rank == 1) return list.Take(SmallWares).ToList();
        // What a higher rank brings has dice of its own, so that what she had before stays.
        var more = new Random(Seeds.Mix(seed, hutX, 929));
        list.AddRange(Potions.Select(p => p.Id).Except(list).OrderBy(_ => more.Next()).Take(rank - 1).ToList());
        list.AddRange(Decor.Except(list).OrderBy(_ => more.Next()).Take(rank - 1).ToList());
        list.AddRange(Tools.Except(list).OrderBy(_ => more.Next()).Take(rank / 2).ToList());
        return list;
    }
}
