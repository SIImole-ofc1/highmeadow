namespace Highmeadow.Core;

/// <summary>
/// One of the fifteen bosses called up out in the valley with a summoning item made at a workbench, furnace or
/// cauldron: the item, the boss it calls, its own name, what it is, and its numbers.
/// </summary>
public sealed record SummonDef(string Item, string ItemName, MonsterKind Boss, string Name, string Epithet, string Kind,
    int Hp, int Damage, Station Station, (string Item, int Count)[] Needs, string ItemText, string Calls);

/// <summary>
/// Who has a world's summoning item of one kind, or that its boss is up: kept with the world (not with a farmer),
/// so with friends only one of each is about at a time.
/// </summary>
public sealed class SummonRecord
{
    public string Item { get; set; } = "";
    /// <summary>The farmer holding it: a friend's id, or "" for the world's own farmer.</summary>
    public string Who { get; set; } = "";
    public string WhoName { get; set; } = "";
    /// <summary>It has been used: its boss is out in the valley.</summary>
    public bool Up { get; set; }
}

/// <summary>
/// The summoned bosses. Each has one summoning item, and a world may only have one of each about at a time:
/// nobody can make it while somebody holds one or its boss is up, and once the boss is beaten (or gone) it can
/// be made again. Summoning items stay in the bag: they can't be dropped, put in a chest, thrown away or sold,
/// so who has one is always known. They work only out in the valley.
/// </summary>
public static class Summons
{
    const string Up = "Lift it up out in the valley";

    public static readonly SummonDef[] All =
    {
        new("harvest_lantern", "Harvest Lantern", MonsterKind.PumpkinKing, "Gourdolph", "the Pumpkin King", "pumpkin king", 110, 12,
            Station.Workbench, new[] { ("pumpkin", 3), ("torch", 3), ("coal", 5) },
            "A carved pumpkin with a coal burning inside. " + Up + " and the Pumpkin King comes rolling.", "a giant grinning pumpkin on writhing vines"),
        new("straw_effigy", "Straw Effigy", MonsterKind.ScarecrowBaron, "Old Tatters", "the Scarecrow Baron", "scarecrow baron", 100, 12,
            Station.Workbench, new[] { ("wheat", 12), ("wood", 6), ("fiber", 8) },
            "A little straw man bound with twine. " + Up + " and the Scarecrow Baron climbs down off his pole.", "a tall ragged scarecrow with a sickle and a flock of crows"),
        new("heartwood_seed", "Heartwood Seed", MonsterKind.ElderTreant, "Oakenmoor", "the Elder Treant", "elder treant", 150, 15,
            Station.Workbench, new[] { ("hazelnut", 5), ("pine_cone", 5), ("wood", 40), ("emerald", 1) },
            "A seed of green-veined wood that beats like a heart. " + Up + " and the Elder Treant tears itself out of the ground.", "a walking oak with a mossy face"),
        new("royal_jelly", "Royal Jelly", MonsterKind.HiveEmpress, "Queen Melliflua", "the Hive Empress", "hive empress", 100, 11,
            Station.Cauldron, new[] { ("honey", 5), ("sugar", 3), ("gold_bar", 1) },
            "A golden jar humming softly. " + Up + " and the Hive Empress comes down out of the sky.", "a giant crowned bee"),
        new("golden_trowel", "Golden Trowel", MonsterKind.MoleTyrant, "Grubnose", "the Mole Tyrant", "mole tyrant", 120, 14,
            Station.Workbench, new[] { ("gold_bar", 2), ("iron_bar", 1), ("wood", 3) },
            "A trowel of solid gold. " + Up + " and the Mole Tyrant bursts up out of the earth.", "a huge mole with great digging claws and a gold tooth"),
        new("bog_lily", "Bog Lily", MonsterKind.BogMonarch, "Bloatbelly", "the Bog Monarch", "bog monarch", 120, 12,
            Station.Cauldron, new[] { ("wild_leek", 3), ("mint", 3), ("jade", 1), ("shadow_essence", 5) },
            "A dark lily that never dries. " + Up + " and the Bog Monarch comes hopping.", "a giant warty toad wearing a lily pad"),
        new("storm_feather", "Storm Feather", MonsterKind.StormRoc, "Skyrend", "the Storm Roc", "storm roc", 110, 13,
            Station.Workbench, new[] { ("silver_bar", 2), ("sapphire", 1), ("crystal", 2) },
            "A feather forged of silver, crackling. " + Up + " and the Storm Roc swoops down with the thunder.", "a giant storm bird crackling with lightning"),
        new("ember_egg", "Ember Egg", MonsterKind.MagmaSalamander, "Cinderhide", "the Magma Salamander", "magma salamander", 125, 14,
            Station.Furnace, new[] { ("ruby", 1), ("coal", 15), ("iron_bar", 2), ("egg", 1) },
            "An egg baked hard in the furnace, still glowing. " + Up + " and the Magma Salamander hatches out of the ground.", "a great lizard of cooling lava"),
        new("snow_globe", "Snow Globe", MonsterKind.Yeti, "Frostmaw", "the Mountain Yeti", "mountain yeti", 135, 15,
            Station.Workbench, new[] { ("snowball", 10), ("crystal", 2), ("silver_bar", 1) },
            "A glass ball where the snow never settles. " + Up + " and the Mountain Yeti comes down from the peaks.", "a huge shaggy white ape with blue horns"),
        new("glowcap_spore", "Glowcap Spore", MonsterKind.MushroomMatriarch, "Mother Morel", "the Mushroom Matriarch", "mushroom matriarch", 115, 11,
            Station.Cauldron, new[] { ("morel", 3), ("chanterelle", 3), ("shadow_essence", 5) },
            "A glowing spore the size of a fist. " + Up + " and the Mushroom Matriarch sprouts.", "a great old mushroom with a spotted cap"),
        new("brass_key", "Brass Key", MonsterKind.ClockworkKnight, "Sir Brassmond", "the Clockwork Knight", "clockwork knight", 130, 15,
            Station.Workbench, new[] { ("copper_bar", 3), ("bronze_bar", 2), ("gold_bar", 1) },
            "A big brass winding key. " + Up + " and the Clockwork Knight marches in, ticking.", "a knight of brass and gears with a great key in its back"),
        new("moon_lantern", "Moon Lantern", MonsterKind.MoonMoth, "Lunessa", "the Moon Moth", "moon moth", 95, 11,
            Station.Workbench, new[] { ("silk", 6), ("crystal", 2), ("quartz", 2) },
            "A silk lantern with moonlight inside. " + Up + " and the Moon Moth flutters down to it.", "a giant pale moth with moons on its wings"),
        new("prism_shard", "Prism Shard", MonsterKind.CrystalBasilisk, "Prismfang", "the Crystal Basilisk", "crystal basilisk", 125, 14,
            Station.Workbench, new[] { ("crystal", 3), ("amethyst", 1), ("sapphire", 1), ("emerald", 1) },
            "A shard that throws rainbows. " + Up + " and the Crystal Basilisk slithers out of the light.", "a great lizard grown over with crystals"),
        new("antler_charm", "Antler Charm", MonsterKind.ShadowStag, "Gloamhart", "the Shadow Stag", "shadow stag", 115, 14,
            Station.Cauldron, new[] { ("bone", 8), ("game_meat", 2), ("shadow_essence", 10) },
            "A charm of bone and dark thread. " + Up + " and the Shadow Stag steps out of the dusk.", "a great black stag with glowing antlers"),
        new("amber_idol", "Amber Idol", MonsterKind.AmberScorpion, "Stingrath", "the Amber Scorpion", "amber scorpion", 120, 13,
            Station.Workbench, new[] { ("topaz", 2), ("gold_bar", 1), ("spider_eye", 2) },
            "A little scorpion carved in amber. " + Up + " and the Amber Scorpion digs itself up.", "a giant golden scorpion"),
    };

    static readonly Dictionary<string, SummonDef> ByItem = All.ToDictionary(d => d.Item);
    static readonly Dictionary<MonsterKind, SummonDef> ByBoss = All.ToDictionary(d => d.Boss);

    public static SummonDef? Of(string item) => ByItem.GetValueOrDefault(item);
    public static SummonDef? ForBoss(MonsterKind kind) => ByBoss.GetValueOrDefault(kind);
    public static bool IsSummon(string item) => ByItem.ContainsKey(item);
    public static bool IsSummoned(MonsterKind kind) => ByBoss.ContainsKey(kind);

    /// <summary>Why a summoning item can't be made just now (someone has one, or its boss is up), or null if it can.</summary>
    public static string? Locked(GameState s, string item, string me = "")
    {
        if (Of(item) is not { } d || !s.SummonLocks.TryGetValue(item, out var r)) return null;
        if (r.Up) return $"{d.Name}, {d.Epithet}, is out in the valley. Beat it first.";
        string who = r.Who == me ? "You already have" : $"{(string.IsNullOrEmpty(r.WhoName) ? "Someone" : r.WhoName)} has";
        return $"{who} the {d.ItemName}. Only one at a time, until its boss is beaten.";
    }

    /// <summary>Somebody made one: nobody else can until its boss is beaten.</summary>
    public static void Claim(GameState s, string item, string who, string whoName) =>
        s.SummonLocks[item] = new SummonRecord { Item = item, Who = who, WhoName = whoName };

    /// <summary>It was used: its boss is up.</summary>
    public static void Raised(GameState s, string item)
    {
        if (!s.SummonLocks.TryGetValue(item, out var r)) s.SummonLocks[item] = r = new SummonRecord { Item = item };
        r.Up = true;
    }

    /// <summary>Its boss was beaten (or went): it can be made again.</summary>
    public static bool Free(GameState s, string item) => s.SummonLocks.Remove(item);

    /// <summary>What each leaves when it's beaten, besides a purse of gold.</summary>
    public static (string Item, int Count)[] Hoard(MonsterKind kind) => kind switch
    {
        MonsterKind.PumpkinKing => new[] { ("pumpkin", 5), ("pumpkin_pie", 2), ("coal", 6), ("topaz", 1), ("ruby", 1) },
        MonsterKind.ScarecrowBaron => new[] { ("wheat", 12), ("bread", 3), ("fiber", 10), ("sapphire", 1), ("gold_bar", 1) },
        MonsterKind.ElderTreant => new[] { ("wood", 40), ("hazelnut", 6), ("pine_cone", 6), ("emerald", 2), ("jade", 1) },
        MonsterKind.HiveEmpress => new[] { ("honey", 8), ("honey_cake", 2), ("gold_bar", 2), ("topaz", 1) },
        MonsterKind.MoleTyrant => new[] { ("gold_ore", 8), ("iron_ore", 8), ("coal", 6), ("diamond", 1) },
        MonsterKind.BogMonarch => new[] { ("jade", 2), ("shadow_essence", 6), ("wild_leek", 4), ("emerald", 1) },
        MonsterKind.StormRoc => new[] { ("silver_bar", 3), ("sapphire", 2), ("crystal", 3), ("quartz", 2) },
        MonsterKind.MagmaSalamander => new[] { ("ruby", 2), ("obsidian", 3), ("coal", 10), ("gold_bar", 1) },
        MonsterKind.Yeti => new[] { ("snowball", 10), ("crystal", 3), ("silver_bar", 2), ("sapphire", 1), ("game_meat", 3) },
        MonsterKind.MushroomMatriarch => new[] { ("morel", 4), ("chanterelle", 4), ("mushroom_soup", 2), ("amethyst", 1), ("shadow_essence", 5) },
        MonsterKind.ClockworkKnight => new[] { ("copper_bar", 4), ("bronze_bar", 3), ("gold_bar", 2), ("mithril_bar", 1) },
        MonsterKind.MoonMoth => new[] { ("silk", 10), ("crystal", 3), ("quartz", 3), ("amethyst", 2) },
        MonsterKind.CrystalBasilisk => new[] { ("crystal", 5), ("amethyst", 2), ("sapphire", 1), ("emerald", 1), ("diamond", 1) },
        MonsterKind.ShadowStag => new[] { ("game_meat", 4), ("bone", 6), ("shadow_essence", 10), ("obsidian", 2), ("amethyst", 1) },
        MonsterKind.AmberScorpion => new[] { ("topaz", 3), ("gold_bar", 2), ("spider_eye", 3), ("ruby", 1) },
        _ => Array.Empty<(string, int)>(),
    };

    /// <summary>The items' own text in the bag.</summary>
    public static void AddItems(Action<ItemDef> add)
    {
        foreach (var d in All)
            add(new ItemDef(d.Item, d.ItemName, ItemKind.Resource, 0, 0, ToolType.None, null, 0,
                $"{d.ItemText} Only one in the world at a time; it stays in your bag.") { Bound = true });
    }

    public static IEnumerable<Recipe> Recipes() =>
        All.Select(d => new Recipe(d.Item, 1, d.Station, d.Needs.Select(n => new Need(n.Item, n.Count)).ToArray()));
}
