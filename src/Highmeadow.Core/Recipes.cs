namespace Highmeadow.Core;

/// <summary>What has to be nearby to make something. Hand recipes work anywhere.</summary>
public enum Station { Hand, Workbench, Furnace, Campfire }

/// <summary>An ingredient: an item id, or "#fish" for any fish.</summary>
public readonly record struct Need(string Item, int Count)
{
    public bool IsTag => Item.StartsWith('#');

    public bool Matches(ItemDef def) => Item switch
    {
        "#fish" => def.Kind == ItemKind.Fish,
        _ => def.Id == Item,
    };

    public string Name => Item switch
    {
        "#fish" => "Any fish",
        _ => ItemDb.Get(Item).Name,
    };
}

public sealed record Recipe(string Output, int Count, Station Station, Need[] Needs)
{
    public ItemDef Def => ItemDb.Get(Output);
}

public static class RecipeDb
{
    public static readonly IReadOnlyList<Recipe> All = new Recipe[]
    {
        R("torch", 2, Station.Hand, ("wood", 1), ("fiber", 1)),
        R("campfire", 1, Station.Hand, ("wood", 10), ("stone", 5)),
        R("snowman", 1, Station.Hand, ("snowball", 3), ("wood", 2), ("stone", 1)),
        R("workbench", 1, Station.Hand, ("wood", 25)),
        R("chest", 1, Station.Hand, ("wood", 30)),
        R("fence", 2, Station.Hand, ("wood", 2)),
        R("gate", 1, Station.Hand, ("wood", 6)),
        R("wooden_sword", 1, Station.Hand, ("wood", 12)),
        R("furnace", 1, Station.Hand, ("stone", 25), ("wood", 10)),

        R("copper_bar", 1, Station.Furnace, ("copper_ore", 5), ("coal", 1)),
        R("iron_bar", 1, Station.Furnace, ("iron_ore", 5), ("coal", 1)),
        R("gold_bar", 1, Station.Furnace, ("gold_ore", 5), ("coal", 1)),

        R("fishing_rod", 1, Station.Workbench, ("wood", 10), ("fiber", 10)),
        R("copper_axe", 1, Station.Workbench, ("copper_bar", 3), ("wood", 5)),
        R("copper_pickaxe", 1, Station.Workbench, ("copper_bar", 3), ("wood", 5)),
        R("iron_axe", 1, Station.Workbench, ("iron_bar", 3), ("wood", 5)),
        R("iron_pickaxe", 1, Station.Workbench, ("iron_bar", 3), ("wood", 5)),
        R("copper_sword", 1, Station.Workbench, ("copper_bar", 4), ("wood", 3)),
        R("iron_sword", 1, Station.Workbench, ("iron_bar", 4), ("copper_bar", 1)),
        R("crystal_sword", 1, Station.Workbench, ("iron_bar", 3), ("crystal", 3), ("shadow_essence", 5)),
        R("lamp_post", 1, Station.Workbench, ("stone", 4), ("copper_bar", 1), ("coal", 1)),
        R("brazier", 1, Station.Workbench, ("stone", 8), ("copper_bar", 1), ("coal", 2)),
        R("waystone", 1, Station.Workbench, ("stone", 20), ("copper_bar", 2), ("coal", 2)),
        R("pump", 1, Station.Workbench, ("copper_bar", 2), ("stone", 10), ("wood", 5)),
        R("pipe", 4, Station.Workbench, ("wood", 3), ("stone", 1)),
        R("sprinkler", 1, Station.Workbench, ("copper_bar", 1), ("stone", 2)),
        R("iron_sprinkler", 1, Station.Workbench, ("iron_bar", 1), ("copper_bar", 1)),
        R("bed", 1, Station.Workbench, ("wood", 20), ("fiber", 15)),
        R("table", 1, Station.Workbench, ("wood", 15)),
        R("chair", 1, Station.Workbench, ("wood", 8), ("fiber", 2)),
        R("bookshelf", 1, Station.Workbench, ("wood", 20)),
        R("rug", 1, Station.Workbench, ("fiber", 25)),
        R("potted_plant", 1, Station.Workbench, ("stone", 5), ("fiber", 5)),
        R("floor_lamp", 1, Station.Workbench, ("wood", 5), ("copper_bar", 1), ("coal", 1)),
        R("fireplace", 1, Station.Workbench, ("stone", 30), ("copper_bar", 2)),
        R("wardrobe", 1, Station.Workbench, ("wood", 25)),
        R("painting", 1, Station.Workbench, ("wood", 5), ("fiber", 5), ("crystal", 1)),
        // These need plans from the level-up tree (see Skills.PlansFor).
        R("scarecrow", 1, Station.Workbench, ("wood", 10), ("fiber", 10)),
        R("rain_barrel", 1, Station.Workbench, ("wood", 20), ("copper_bar", 1)),
        R("rocking_chair", 1, Station.Workbench, ("wood", 25), ("fiber", 5)),
        R("cuckoo_clock", 1, Station.Workbench, ("wood", 15), ("copper_bar", 2)),
        R("bee_house", 1, Station.Workbench, ("wood", 30), ("copper_bar", 1), ("fiber", 10)),

        R("grilled_fish", 1, Station.Campfire, ("#fish", 1)),
        R("baked_potato", 1, Station.Campfire, ("potato", 1)),
        R("mushroom_soup", 1, Station.Campfire, ("chanterelle", 2)),
        R("berry_tart", 1, Station.Campfire, ("wild_berries", 3)),
        R("veggie_stew", 1, Station.Campfire, ("potato", 1), ("radish", 1)),
        R("omelette", 1, Station.Campfire, ("egg", 2)),

        // Decorations: walls, floors and ornaments to build with.
        R("stone_wall", 2, Station.Workbench, ("stone", 2)),
        R("brick_wall", 3, Station.Furnace, ("stone", 2), ("coal", 1)),
        R("timber_wall", 2, Station.Workbench, ("wood", 2)),
        R("hedge", 2, Station.Hand, ("fiber", 4), ("wood", 1)),
        R("cobble_floor", 2, Station.Workbench, ("stone", 1)),
        R("brick_floor", 4, Station.Furnace, ("stone", 1), ("coal", 1)),
        R("plank_floor", 2, Station.Workbench, ("wood", 1)),
        R("stone_pillar", 1, Station.Workbench, ("stone", 6)),
        R("owl_statue", 1, Station.Workbench, ("stone", 20), ("coal", 1)),
        R("fountain", 1, Station.Workbench, ("stone", 25), ("copper_bar", 1)),
        R("planter", 1, Station.Workbench, ("wood", 4), ("fiber", 4)),
        R("barrel", 1, Station.Workbench, ("wood", 6)),
        R("crate", 1, Station.Workbench, ("wood", 4)),
        R("garden_bench", 1, Station.Workbench, ("wood", 8)),
        R("banner", 1, Station.Workbench, ("wood", 3), ("fiber", 6)),
        R("bone_lantern", 1, Station.Workbench, ("bone", 2), ("coal", 1)),
        R("shadow_lamp", 1, Station.Workbench, ("shadow_essence", 2), ("stone", 4)),
    };

    /// <summary>Tools, furniture, smelting and cooking: the Craft tab.</summary>
    public static readonly IReadOnlyList<Recipe> Crafting = All.Where(r => r.Def.Place is not { Decor: true }).ToArray();

    /// <summary>Walls, floors and ornaments: the Decor tab.</summary>
    public static readonly IReadOnlyList<Recipe> Decor = All.Where(r => r.Def.Place is { Decor: true }).ToArray();

    static Recipe R(string output, int count, Station station, params (string Item, int Count)[] needs) =>
        new(output, count, station, needs.Select(n => new Need(n.Item, n.Count)).ToArray());

    public static Station StationFor(string placedItem) => placedItem switch
    {
        "workbench" => Station.Workbench,
        "furnace" => Station.Furnace,
        "campfire" or "fireplace" => Station.Campfire,
        _ => Station.Hand,
    };
}

/// <summary>Things that can be built on the meadow, and what they cost.</summary>
public sealed record Blueprint(BuildingKind Kind, string Name, int W, int H, int Gold, Need[] Needs, string Description);

public static class BlueprintDb
{
    public static readonly IReadOnlyList<Blueprint> All = new Blueprint[]
    {
        new(BuildingKind.House, "House", 4, 3, 1000, new[] { new Need("wood", 120), new Need("stone", 60) },
            "A second home with its own room to furnish."),
        new(BuildingKind.Coop, "Chicken Coop", 3, 2, 500, new[] { new Need("wood", 80), new Need("stone", 20) },
            "Home for up to 4 chickens."),
        new(BuildingKind.Barn, "Barn", 4, 3, 800, new[] { new Need("wood", 120), new Need("stone", 40) },
            "Home for up to 4 sheep or cows."),
    };

    public static Blueprint Get(BuildingKind kind) => All.First(b => b.Kind == kind);
}
