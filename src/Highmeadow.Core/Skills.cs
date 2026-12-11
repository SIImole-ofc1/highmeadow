namespace Highmeadow.Core;

/// <summary>One step on the level-up tree, bought with a skill point.</summary>
/// <param name="Branch">Which column of the tree it's in: 0 farming, 1 crafting, 2 gathering, 3 vitality, 4 magic.</param>
/// <param name="Tier">Its row: a perk needs the one above it in its column first.</param>
/// <param name="Icon">The item whose picture stands for it.</param>
public sealed record Perk(string Id, string Name, int Branch, int Tier, string Icon, string Description);

/// <summary>
/// Experience and levels. Farm work, gathering, fishing, crafting and fighting earn XP; each level
/// gives a skill point to spend on the level-up tree: four columns of perks, each needing the one
/// above it.
/// </summary>
public static class Skills
{
    public static readonly string[] Branches = { "Farming", "Crafting", "Gathering", "Vitality", "Magic" };

    public static readonly IReadOnlyList<Perk> All = new Perk[]
    {
        new("swift_can", "Swift Can", 0, 0, "watering_can", "Watering is twice as quick and takes no energy."),
        new("deep_can", "Deep Can", 0, 1, "watering_can", "The watering can holds twice as much water."),
        new("wide_can", "Wide Can", 0, 2, "watering_can", "The watering can waters the soil either side too."),
        new("rich_soil", "Rich Soil", 0, 3, "radish", "Watered crops sometimes grow two steps in a night."),

        new("garden_plans", "Garden Plans", 1, 0, "scarecrow", "The workbench makes a scarecrow and a rain barrel, which fills the watering can."),
        new("cottage_plans", "Cottage Plans", 1, 1, "rocking_chair", "The workbench makes a rocking chair and a cuckoo clock."),
        new("keeper_plans", "Keeper's Plans", 1, 2, "bee_house", "The workbench makes a bee house, which makes honey every few days."),
        new("big_harvest", "Big Harvest", 1, 3, "pumpkin", "Harvests sometimes give one more crop."),

        new("woodcutter", "Woodcutter", 2, 0, "axe", "Trees and stumps give more wood, and fall in fewer chops."),
        new("miner", "Miner", 2, 1, "pickaxe", "Rocks give more stone, and ore veins sometimes give more ore."),
        new("keen_eye", "Keen Eye", 2, 2, "wild_berries", "Forage and wild berries sometimes come in twos."),
        new("quick_bite", "Quick Bite", 2, 3, "fishing_rod", "Fish bite twice as soon."),

        new("stamina", "Stamina", 3, 0, "hot_cocoa", "20 more energy."),
        new("tough", "Tough", 3, 1, "bone", "One more heart."),
        new("swordplay", "Swordplay", 3, 2, "wooden_sword", "Every sword hits a little harder."),
        new("fleet_foot", "Fleet Foot", 3, 3, "feather_cap", "Walk and run a little faster."),

        new("deep_well", "Deep Well", 4, 0, "mana_tonic", "40 more mana."),
        new("quick_mind", "Quick Mind", 4, 1, "spark_wand", "Mana fills back up twice as fast."),
        new("spellcraft", "Spellcraft", 4, 2, "fire_staff", "Spells hit 2 harder, and mending gives a heart more."),
        new("frugal_casting", "Frugal Casting", 4, 3, "frost_staff", "Spells cost a third less mana."),
    };

    public static Perk? Get(string id) => All.FirstOrDefault(p => p.Id == id);

    /// <summary>XP needed to go from this level to the next. It grows a little with every level.</summary>
    public static int XpToNext(int level) => 40 + level * 20;

    /// <summary>The perk above this one in its column, which must be learned first; null at the top.</summary>
    public static Perk? Before(Perk p) => All.FirstOrDefault(o => o.Branch == p.Branch && o.Tier == p.Tier - 1);

    /// <summary>Which workbench recipes each set of plans unlocks.</summary>
    public static readonly IReadOnlyDictionary<string, string> PlansFor = new Dictionary<string, string>
    {
        ["scarecrow"] = "garden_plans",
        ["rain_barrel"] = "garden_plans",
        ["rocking_chair"] = "cottage_plans",
        ["cuckoo_clock"] = "cottage_plans",
        ["bee_house"] = "keeper_plans",
    };
}
