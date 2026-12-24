namespace Highmeadow.Core;

/// <summary>What has to be nearby to make something. Hand recipes work anywhere.</summary>
public enum Station { Hand, Workbench, Furnace, Campfire, Loom, Cauldron, Keg }

/// <summary>An ingredient: an item id, or "#fish" for any fish, "#milk" for cow or goat milk, "#meat" for any raw meat.</summary>
public readonly record struct Need(string Item, int Count)
{
    public bool IsTag => Item.StartsWith('#');

    public bool Matches(ItemDef def) => Item switch
    {
        "#fish" => def.Kind == ItemKind.Fish,
        "#milk" => def.Id is "milk" or "goat_milk",
        "#meat" => def.Kind == ItemKind.Meat,
        Berries.Any => Berries.Is(def.Id),
        // (The other kinds are only asked for in quests. What there's just one of is never meant.)
        _ when IsTag => !def.Bound && !ItemDb.IsUnique(def.Id) && Bonds.KindsOf(def).Contains(Item),
        _ => def.Id == Item,
    };

    public string Name => Item switch
    {
        "#fish" => "Any fish",
        "#milk" => "Milk (any)",
        "#meat" => "Any meat",
        Berries.Any => "Any berries",
        _ when IsTag => Quests.KindName(Item),
        _ => ItemDb.Get(Item).Name,
    };
}

/// <summary>The sorts the Craft tab can filter by.</summary>
public enum CraftCat { All, Food, Tools, Magic, Home, Materials, Clothes }

public sealed record Recipe(string Output, int Count, Station Station, Need[] Needs)
{
    public ItemDef Def => ItemDb.Get(Output);
}

public static class RecipeDb
{
    /// <summary>Whether something comes out of a witch's cauldron.</summary>
    public static bool IsBrew(string item) => (_brews ??= All.Where(r => r.Station == Station.Cauldron).Select(r => r.Output).ToHashSet()).Contains(item);
    static HashSet<string>? _brews;

    public static readonly IReadOnlyList<Recipe> All = new Recipe[]
    {
        R("torch", 2, Station.Hand, ("wood", 1), ("fiber", 1)),
        R("fiber", 3, Station.Hand, ("silk", 2)),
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
        R("bronze_bar", 1, Station.Furnace, ("copper_ore", 3), ("tin_ore", 2), ("coal", 1)),
        R("silver_bar", 1, Station.Furnace, ("silver_ore", 5), ("coal", 1)),
        R("mithril_bar", 1, Station.Furnace, ("mithril_ore", 5), ("coal", 3)),

        // Tools of the later metals and stones.
        R("copper_scythe", 1, Station.Workbench, ("copper_bar", 2), ("wood", 4)),
        R("gold_hoe", 1, Station.Workbench, ("gold_bar", 2), ("iron_bar", 1), ("wood", 5)),
        R("gold_can", 1, Station.Workbench, ("gold_bar", 3), ("iron_bar", 1)),
        R("gold_scythe", 1, Station.Workbench, ("gold_bar", 2), ("iron_bar", 1), ("wood", 5)),
        R("diamond_axe", 1, Station.Workbench, ("diamond", 2), ("gold_bar", 2), ("iron_bar", 2)),
        R("diamond_pickaxe", 1, Station.Workbench, ("diamond", 3), ("gold_bar", 2), ("iron_bar", 2)),
        R("diamond_hoe", 1, Station.Workbench, ("diamond", 2), ("gold_bar", 2), ("wood", 5)),
        R("diamond_can", 1, Station.Workbench, ("diamond", 2), ("gold_bar", 3)),
        R("diamond_scythe", 1, Station.Workbench, ("diamond", 2), ("gold_bar", 2), ("wood", 5)),
        R("mithril_axe", 1, Station.Workbench, ("mithril_bar", 3), ("diamond", 1), ("wood", 5)),
        R("mithril_pickaxe", 1, Station.Workbench, ("mithril_bar", 3), ("diamond", 2), ("wood", 5)),
        R("mithril_hoe", 1, Station.Workbench, ("mithril_bar", 2), ("diamond", 1), ("wood", 5)),
        R("mithril_can", 1, Station.Workbench, ("mithril_bar", 3), ("sapphire", 1)),
        R("mithril_scythe", 1, Station.Workbench, ("mithril_bar", 2), ("diamond", 1), ("wood", 5)),
        R("silver_sword", 1, Station.Workbench, ("silver_bar", 4), ("iron_bar", 1)),
        R("obsidian_blade", 1, Station.Workbench, ("obsidian", 4), ("iron_bar", 2), ("bone", 2)),
        R("ruby_sword", 1, Station.Workbench, ("gold_bar", 3), ("ruby", 2), ("iron_bar", 1)),
        R("diamond_sword", 1, Station.Workbench, ("diamond", 3), ("iron_bar", 3), ("gold_bar", 1)),
        R("mithril_sword", 1, Station.Workbench, ("mithril_bar", 4), ("diamond", 2), ("shadow_essence", 5)),

        // Jewellery: much more than the sum of its parts at the shipping bin.
        R("silver_ring", 1, Station.Workbench, ("silver_bar", 1)),
        R("gold_ring", 1, Station.Workbench, ("gold_bar", 2)),
        R("amethyst_pendant", 1, Station.Workbench, ("silver_bar", 1), ("amethyst", 2)),
        R("ruby_amulet", 1, Station.Workbench, ("gold_bar", 1), ("ruby", 2)),
        R("sapphire_brooch", 1, Station.Workbench, ("silver_bar", 2), ("sapphire", 2)),
        R("emerald_circlet", 1, Station.Workbench, ("gold_bar", 2), ("emerald", 2)),
        R("diamond_ring", 1, Station.Workbench, ("gold_bar", 1), ("diamond", 2)),

        // The loom, and what it weaves.
        R("loom", 1, Station.Workbench, ("wood", 30), ("fiber", 20), ("iron_bar", 1)),
        R("wool_beanie", 1, Station.Loom, ("wool", 1), ("fiber", 2)),
        R("wool_hood", 1, Station.Loom, ("wool", 2), ("fiber", 2)),
        R("felt_hat", 1, Station.Loom, ("wool", 2), ("sunflower", 1)),
        R("berry_beret", 1, Station.Loom, ("wool", 1), ("blueberry", 3)),
        R("knit_sweater", 1, Station.Loom, ("wool", 3)),
        R("beet_sweater", 1, Station.Loom, ("wool", 3), ("beet", 3)),
        R("sunny_sweater", 1, Station.Loom, ("wool", 3), ("sunflower", 2)),
        R("shepherd_vest", 1, Station.Loom, ("wool", 2), ("fiber", 4)),
        R("wool_robe", 1, Station.Loom, ("wool", 4), ("blueberry", 2)),
        R("wool_trousers", 1, Station.Loom, ("wool", 2), ("fiber", 3)),
        R("wool_skirt", 1, Station.Loom, ("wool", 3), ("sunflower", 1)),
        R("felt_boots", 1, Station.Loom, ("wool", 2), ("fiber", 4)),
        // The witch's cauldron, and what bubbles in it.
        R(Witchcraft.Cauldron, 1, Station.Workbench, ("iron_bar", 5), ("coal", 3)),
        R("swift_draught", 1, Station.Cauldron, ("mint", 1), (Berries.Any, 2)),
        R("owl_tonic", 1, Station.Cauldron, ("chanterelle", 1), ("blueberry", 2)),
        R("leap_potion", 1, Station.Cauldron, ("wild_leek", 1), ("fiber", 3), ("crystal", 1)),
        R("luck_brew", 1, Station.Cauldron, ("sunflower", 1), ("hazelnut", 2), ("topaz", 1)),
        R("giant_brew", 1, Station.Cauldron, ("morel", 1), ("winter_root", 1)),
        R("growth_elixir", 1, Station.Cauldron, ("wild_leek", 2), ("mint", 1), ("jade", 1)),
        R("rain_bottle", 1, Station.Cauldron, ("fiber", 2), ("quartz", 1)),
        R("heal_draught", 1, Station.Cauldron, (Berries.Any, 2), ("chanterelle", 1)),
        // Magic things to make at the cauldron, with something precious in each.
        R("glow_mushrooms", 1, Station.Cauldron, ("chanterelle", 2), ("crystal", 1)),
        R("crystal_cluster", 1, Station.Cauldron, ("crystal", 2), ("amethyst", 1), ("stone", 4)),
        R("rune_stone", 1, Station.Cauldron, ("stone", 10), ("jade", 1)),
        R("moon_jar", 1, Station.Cauldron, ("quartz", 2), ("crystal", 1)),
        R("toadstool_ring", 1, Station.Cauldron, ("morel", 2), ("fiber", 4)),
        R("moonstone_wall", 4, Station.Cauldron, ("stone", 6), ("quartz", 1)),
        R("rune_floor", 4, Station.Cauldron, ("stone", 4), ("crystal", 1)),

        // Accessories off the loom.
        R("goggles_snow", 1, Station.Loom, ("wool", 1), ("fiber", 3), ("coal", 1)),
        R("scarf_wool", 1, Station.Loom, ("wool", 2)),
        R("scarf_striped", 1, Station.Loom, ("wool", 2), ("beet", 2)),
        R("daisy_chain", 1, Station.Loom, ("fiber", 3), ("sunflower", 1)),
        R("friendship_band", 1, Station.Loom, ("fiber", 2), ("blueberry", 2)),
        R("basket_pack", 1, Station.Loom, ("fiber", 12), ("wood", 4)),
        R("wool_pack", 1, Station.Loom, ("wool", 3), ("fiber", 4)),
        R("cape_hooded_grey", 1, Station.Loom, ("wool", 4), ("fiber", 2)),
        R("cape_sun", 1, Station.Loom, ("wool", 4), ("sunflower", 3)),
        R("wool_cloak", 1, Station.Loom, ("wool", 4), ("fiber", 4)),
        R("berry_cloak", 1, Station.Loom, ("wool", 4), ("blueberry", 4)),
        R("beanie_red", 1, Station.Loom, ("wool", 1), ("beet", 2)),
        R("sweater_nordic", 1, Station.Loom, ("wool", 3), ("blueberry", 2)),
        R("sweater_moss", 1, Station.Loom, ("wool", 3), ("fiber", 5)),
        R("boots_fur", 1, Station.Loom, ("wool", 2), ("rabbit_meat", 1)),
        R("cloak_forest", 1, Station.Loom, ("wool", 4), ("fiber", 8)),

        R("fishing_rod", 1, Station.Workbench, ("wood", 15), ("fiber", 15), ("copper_bar", 2)),
        R("copper_hoe", 1, Station.Workbench, ("copper_bar", 2), ("wood", 5)),
        R("iron_hoe", 1, Station.Workbench, ("iron_bar", 2), ("wood", 5)),
        R("copper_can", 1, Station.Workbench, ("copper_bar", 3)),
        R("iron_can", 1, Station.Workbench, ("iron_bar", 3)),
        R("iron_scythe", 1, Station.Workbench, ("iron_bar", 2), ("wood", 5)),
        R("gold_axe", 1, Station.Workbench, ("gold_bar", 3), ("wood", 5)),
        R("gold_pickaxe", 1, Station.Workbench, ("gold_bar", 3), ("wood", 5)),
        R("gold_sword", 1, Station.Workbench, ("gold_bar", 4), ("iron_bar", 1)),
        R("copper_axe", 1, Station.Workbench, ("copper_bar", 3), ("wood", 5)),
        R("copper_pickaxe", 1, Station.Workbench, ("copper_bar", 3), ("wood", 5)),
        R("iron_axe", 1, Station.Workbench, ("iron_bar", 3), ("wood", 5)),
        R("iron_pickaxe", 1, Station.Workbench, ("iron_bar", 3), ("wood", 5)),
        R("copper_sword", 1, Station.Workbench, ("copper_bar", 4), ("wood", 3)),
        R("iron_sword", 1, Station.Workbench, ("iron_bar", 4), ("copper_bar", 1)),
        R("crystal_sword", 1, Station.Workbench, ("iron_bar", 3), ("crystal", 3), ("shadow_essence", 5)),
        R("spark_wand", 1, Station.Workbench, ("wood", 3), ("copper_bar", 1), ("shadow_essence", 3)),
        R("mending_staff", 1, Station.Workbench, ("wood", 4), ("copper_bar", 2), ("mint", 3), ("shadow_essence", 3)),
        R("frost_staff", 1, Station.Workbench, ("wood", 4), ("iron_bar", 1), ("crystal", 1), ("shadow_essence", 4)),
        R("fire_staff", 1, Station.Workbench, ("wood", 4), ("gold_bar", 1), ("coal", 5), ("shadow_essence", 5)),
        R("bloom_staff", 1, Station.Workbench, ("wood", 4), ("gold_bar", 1), ("crystal", 1), ("shadow_essence", 5)),
        R("mana_tonic", 2, Station.Campfire, ("mint", 1), ("shadow_essence", 1)),
        R("lamp_post", 1, Station.Workbench, ("stone", 4), ("copper_bar", 1), ("coal", 1)),
        R("brazier", 1, Station.Workbench, ("stone", 8), ("copper_bar", 1), ("coal", 2)),
        R("waystone", 1, Station.Workbench, ("stone", 20), ("copper_bar", 2), ("coal", 2)),
        R("pump", 1, Station.Workbench, ("copper_bar", 2), ("stone", 10), ("wood", 5)),
        R("pipe", 4, Station.Workbench, ("wood", 3), ("stone", 1)),
        R("bridge", 2, Station.Workbench, ("wood", 8), ("stone", 2)),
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

        R("golden_beans", 1, Station.Campfire, (Heirlooms.GoldenBean, 2), ("honey", 1)),
        R("grilled_fish", 1, Station.Campfire, ("#fish", 1)),
        R("baked_potato", 1, Station.Campfire, ("potato", 1)),
        R("mushroom_soup", 1, Station.Campfire, ("chanterelle", 2)),
        R("berry_juice", 1, Station.Campfire, (Berries.Any, 3)),
        R("forest_jam", 1, Station.Campfire, (Berries.Any, 4), ("sugar", 1)),
        R("berry_tart", 1, Station.Campfire, (Berries.Any, 3)),
        R("veggie_stew", 1, Station.Campfire, ("potato", 1), ("radish", 1)),
        R("omelette", 1, Station.Campfire, ("egg", 2)),
        R("sugar", 2, Station.Campfire, ("sugar_cane", 1)),
        R("flour", 2, Station.Hand, ("wheat", 2)),
        R("bread", 1, Station.Campfire, ("flour", 2)),
        R("tomato_soup", 1, Station.Campfire, ("tomato", 2)),
        R("beet_soup", 1, Station.Campfire, ("beet", 2), ("potato", 1)),
        R("dumplings", 2, Station.Campfire, ("flour", 1), ("potato", 1)),
        R("pancakes", 1, Station.Campfire, ("flour", 1), ("egg", 1), ("#milk", 1)),
        R("garden_salad", 2, Station.Campfire, ("tomato", 1), ("carrot", 1)),
        R("porridge", 1, Station.Campfire, ("wheat", 2), ("#milk", 1)),
        // Pastimes: beer from the keg, cigarettes rolled at the bench, a guitar, a stick for the fire.
        R("beer", 2, Station.Keg, ("hops", 3), ("wheat", 1)),
        R("cigarette", 3, Station.Workbench, ("tobacco", 2), ("fiber", 1)),
        R("guitar", 1, Station.Workbench, ("wood", 12), ("copper_bar", 2), ("fiber", 6)),
        R("bard_lute", 1, Station.Workbench, ("wood", 14), ("silk", 3), ("copper_bar", 1)),
        R("lap_harp", 1, Station.Workbench, ("wood", 10), ("silk", 5), ("gold_bar", 1)),
        R("ocarina", 1, Station.Furnace, ("stone", 12), ("coal", 2)),
        R("wooden_flute", 1, Station.Workbench, ("wood", 8)),
        R("panpipes", 1, Station.Hand, ("fiber", 14), ("wood", 2)),
        R("shawm", 1, Station.Workbench, ("wood", 10), ("copper_bar", 1)),
        R("trumpet", 1, Station.Workbench, ("bronze_bar", 4)),
        R("squeezebox", 1, Station.Workbench, ("wood", 10), ("wool", 3), ("iron_bar", 2)),
        R("thumb_piano", 1, Station.Workbench, ("wood", 5), ("iron_bar", 1)),
        R("xylophone", 1, Station.Workbench, ("wood", 18), ("fiber", 4)),
        R("hand_bells", 1, Station.Workbench, ("silver_bar", 2), ("wood", 4)),
        R("hand_drum", 1, Station.Workbench, ("wood", 6), ("wool", 2)),
        R("horn_bellow", 1, Station.Workbench, ("bone", 6), ("copper_bar", 1), ("fiber", 4)),
        R("roasting_stick", 1, Station.Hand, ("wood", 2)),
        R("keg", 1, Station.Workbench, ("wood", 20), ("copper_bar", 2)),
        R(Bait.Rack, 1, Station.Workbench, ("wood", 5), ("copper_bar", 2)),
        R("fisher_pie", 1, Station.Campfire, ("#fish", 1), ("potato", 1), ("flour", 1)),
        R("sugar_candy", 3, Station.Campfire, ("sugar", 2)),
        R("toffee", 2, Station.Campfire, ("sugar", 1), ("#milk", 1)),
        R("cookies", 3, Station.Campfire, ("flour", 1), ("sugar", 1), ("egg", 1)),
        R("honey_cake", 1, Station.Campfire, ("flour", 1), ("honey", 1), ("egg", 1), ("sugar", 1)),
        R("strawberry_jam", 1, Station.Campfire, ("strawberry", 3), ("sugar", 1)),
        R("strawberry_cake", 1, Station.Campfire, ("flour", 1), ("sugar", 1), ("egg", 1), ("strawberry", 2)),
        R("pumpkin_pie", 1, Station.Campfire, ("pumpkin", 1), ("flour", 1), ("sugar", 1), ("egg", 1)),
        R("candied_hazelnuts", 1, Station.Campfire, ("hazelnut", 3), ("sugar", 1)),
        R("snow_cream", 1, Station.Campfire, ("snowball", 1), ("#milk", 1), ("sugar", 1)),
        R("syrup_waffle", 2, Station.Campfire, ("flour", 1), ("sugar", 2)),
        R("berry_strudel", 1, Station.Campfire, ("flour", 1), (Berries.Any, 2), ("sugar", 1)),
        R("sweet_bun", 2, Station.Campfire, ("flour", 1), ("sugar", 1), ("#milk", 1)),
        R("panna_cotta", 1, Station.Campfire, ("#milk", 2), ("sugar", 1)),

        // From the hunt, and more from the kitchen garden.
        R("cheese", 2, Station.Campfire, ("#milk", 2)),
        R("roast_meat", 1, Station.Campfire, ("#meat", 1)),
        R("steak", 1, Station.Campfire, ("venison", 1)),
        R("burger", 1, Station.Campfire, ("bread", 1), ("#meat", 1), ("tomato", 1)),
        R("pizza", 1, Station.Campfire, ("flour", 1), ("tomato", 1), ("cheese", 1)),
        R("salami", 2, Station.Campfire, ("#meat", 2)),
        R("salami_pizza", 1, Station.Campfire, ("flour", 1), ("tomato", 1), ("cheese", 1), ("salami", 1)),
        R("sandwich", 1, Station.Campfire, ("bread", 1), ("salami", 1), ("cheese", 1)),
        R("rabbit_stew", 1, Station.Campfire, ("rabbit_meat", 1), ("carrot", 1), ("potato", 1)),
        R("hunters_stew", 1, Station.Campfire, ("#meat", 2), ("potato", 1), ("chanterelle", 1)),
        R("roast_duck", 1, Station.Campfire, ("duck_meat", 1), (Berries.Any, 2)),
        R("meat_pie", 1, Station.Campfire, ("#meat", 1), ("flour", 1), ("potato", 1)),
        R("goulash", 1, Station.Campfire, ("#meat", 1), ("tomato", 1), ("potato", 1)),
        R("bacon_eggs", 1, Station.Campfire, ("boar_meat", 1), ("egg", 2)),
        R("jerky", 3, Station.Campfire, ("#meat", 1), ("sugar", 1)),
        R("pumpkin_soup", 1, Station.Campfire, ("pumpkin", 1), ("#milk", 1)),
        R("carrot_soup", 1, Station.Campfire, ("carrot", 2)),
        R("kale_soup", 1, Station.Campfire, ("frost_kale", 1), ("potato", 1)),
        R("leek_soup", 1, Station.Campfire, ("wild_leek", 2), ("potato", 1)),
        R("fish_soup", 1, Station.Campfire, ("#fish", 1), ("carrot", 1)),
        R("fries", 2, Station.Campfire, ("potato", 2)),
        R("blueberry_muffin", 2, Station.Campfire, ("flour", 1), ("blueberry", 2), ("sugar", 1)),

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
        R("gem_lamp", 1, Station.Workbench, ("bronze_bar", 1), ("quartz", 2), ("amethyst", 1)),
        R("candelabra", 1, Station.Workbench, ("silver_bar", 2), ("wood", 2)),
    }.Concat(Summons.Recipes()).Concat(Furnishings.Recipes()).Concat(Steeds.Recipes()).ToArray();

    /// <summary>Tools, furniture, smelting and cooking: the Craft tab.</summary>
    public static readonly IReadOnlyList<Recipe> Crafting = All.Where(r => r.Def.Place is not { Decor: true }).ToArray();

    /// <summary>
    /// What's meant by a few letters, the likeliest first: names that begin with them, names with a word that does, names
    /// that have them somewhere, and then whatever is made out of something called that.
    /// </summary>
    public static IReadOnlyList<Recipe> Search(IReadOnlyList<Recipe> list, string text)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return list;
        var found = Look(words);
        // ("Torches" is a torch, and "fences" a fence.)
        if (found.Count == 0 && words.Any(w => w.Length > 3 && w.EndsWith('s')))
        {
            found = Look(words.Select(w => w.Length > 3 && w.EndsWith('s') ? w[..^1] : w).ToArray());
            if (found.Count == 0) found = Look(words.Select(w => w.Length > 4 && w.EndsWith("es", StringComparison.OrdinalIgnoreCase) ? w[..^2] : w).ToArray());
        }
        return found;

        List<Recipe> Look(string[] of) => list.Select((r, i) => (Recipe: r, At: i, Rank: of.Max(w => RankOf(r, w)))).Where(x => x.Rank < 9)
            .OrderBy(x => x.Rank).ThenBy(x => x.At).Select(x => x.Recipe).ToList();
    }

    static int RankOf(Recipe r, string word)
    {
        static int In(string name, string word)
        {
            int at = name.IndexOf(word, StringComparison.OrdinalIgnoreCase);
            if (at <= 0) return at == 0 ? 0 : 9;
            for (; at > 0; at = name.IndexOf(word, at + 1, StringComparison.OrdinalIgnoreCase))
                if (name[at - 1] is ' ' or '-') return 1;
            return 2;
        }
        int named = In(r.Def.Name, word);
        return named < 9 ? named : r.Needs.Any(n => In(n.Name, word) <= 1) ? 3 : 9;
    }

    /// <summary>Walls, floors and ornaments: the Decor tab.</summary>
    public static readonly IReadOnlyList<Recipe> Decor = All.Where(r => r.Def.Place is { Decor: true }).ToArray();

    /// <summary>Which sort a recipe falls under on the Craft tab's filter.</summary>
    public static CraftCat CategoryOf(Recipe r)
    {
        var d = r.Def;
        if (d.Kind == ItemKind.Clothing) return CraftCat.Clothes;
        if (d.IsStaff || d.Mana > 0 || d.Id == "waystone" || d.Bound) return CraftCat.Magic;
        if (d.Kind == ItemKind.Food || r.Station == Station.Campfire || d.Id == "flour") return CraftCat.Food;
        if (d.IsTool) return CraftCat.Tools;
        if (d.Kind == ItemKind.Resource) return CraftCat.Materials;
        return CraftCat.Home;
    }

    /// <summary>The recipes of one sort (All gives the whole list back).</summary>
    public static IReadOnlyList<Recipe> Of(IReadOnlyList<Recipe> list, CraftCat cat) =>
        cat == CraftCat.All ? list : list.Where(r => CategoryOf(r) == cat).ToList();

    static Recipe R(string output, int count, Station station, params (string Item, int Count)[] needs) =>
        new(output, count, station, needs.Select(n => new Need(n.Item, n.Count)).ToArray());

    public static Station StationFor(string placedItem) => placedItem switch
    {
        "workbench" => Station.Workbench,
        "furnace" => Station.Furnace,
        "loom" => Station.Loom,
        "keg" => Station.Keg,
        Witchcraft.Cauldron => Station.Cauldron,
        "campfire" or "fireplace" or "stove" => Station.Campfire,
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
            "A second home to furnish. Inside, press E at the back wall to paper it, move the windows and build more rooms on."),
        new(BuildingKind.Coop, "Chicken Coop", 3, 2, 500, new[] { new Need("wood", 80), new Need("stone", 20) },
            "Home for up to 4 chickens, and with lofts built on (press E at it) for up to 12."),
        new(BuildingKind.Barn, "Barn", 4, 3, 800, new[] { new Need("wood", 120), new Need("stone", 40) },
            "Home for up to 4 sheep or cows, and with lofts built on (press E at it) for up to 12."),
        new(BuildingKind.Greenhouse, "Greenhouse", 5, 3, 2500, new[] { new Need("wood", 60), new Need("stone", 80), new Need("iron_bar", 5), new Need("quartz", 10) },
            "Two beds under glass where any crop grows in any season."),
        new(BuildingKind.Workshop, "Workshop", 5, 3, 1800, new[] { new Need("wood", 160), new Need("stone", 90), new Need("iron_bar", 4) },
            "The biggest room there is, with a workbench and a furnace in it."),
        new(BuildingKind.Treehouse, "Treehouse", 3, 3, 900, new[] { new Need("wood", 140), new Need("fiber", 40) },
            "A snug little room in the top of an oak, with a bed and a rope ladder."),
        new(BuildingKind.Windmill, "Windmill", 3, 3, 1400, new[] { new Need("wood", 120), new Need("stone", 80), new Need("wool", 4) },
            $"Wheat in, flour out: {Homestead.FlourEach} for every ear, and {Homestead.MillGrinds} ears a night."),
        new(BuildingKind.FishPond, "Fish Pond", 6, 5, 900, new[] { new Need("stone", 60), new Need("wood", 20), new Need("fiber", 20) },
            $"Fish in it from the jetty. Goldfish, tench, koi and others come up the ditch by themselves, up to {Homestead.PondHolds} of them."),
        new(BuildingKind.HotSpring, "Hot Spring", 4, 3, 1600, new[] { new Need("stone", 120), new Need("quartz", 4), new Need("coal", 15) },
            "A hot bath under the sky. Once a day it mends every heart and most tiredness."),
        new(BuildingKind.Watchtower, "Watchtower", 2, 2, 1200, new[] { new Need("wood", 120), new Need("stone", 40), new Need("iron_bar", 3) },
            "An archer made of wood keeps the night monsters off, ten paces round."),
    };

    public static Blueprint Get(BuildingKind kind) => All.First(b => b.Kind == kind);
}
