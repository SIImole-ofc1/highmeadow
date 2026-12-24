namespace Highmeadow.Core;

/// <summary>
/// More to make and to put about: fences and gates of every sort, blocks to build walls with, paving, ornaments
/// for the garden and the parlour, a few tools and swords with a trick of their own, and presents.
/// </summary>
public static class Furnishings
{
    // ───────────────────────── Fences ─────────────────────────

    /// <summary>Every fence there is: they all join up with each other, and with the gates.</summary>
    public static readonly string[] Fences = { "fence", "picket_fence", "iron_fence", "rope_fence", "wattle_fence", "rose_fence" };
    public static readonly string[] Gates = { "gate", "picket_gate", "iron_gate" };

    public static bool IsFence(string? id) => id != null && Array.IndexOf(Fences, id) >= 0;
    public static bool IsGate(string? id) => id != null && Array.IndexOf(Gates, id) >= 0;

    // ───────────────────────── Presents ─────────────────────────

    /// <summary>Made to be given away: everybody's glad of one, and each has somebody who has wanted it for years.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Presents = new Dictionary<string, string[]>
    {
        ["chocolate_box"] = new[] { "hanne", "vesna" },
        ["wildflower_posy"] = new[] { "marigold", "ysolde" },
        ["scented_candle"] = new[] { "ilse", "marigold" },
        ["tea_tin"] = new[] { "aldous", "ysolde" },
        ["wooden_fox"] = new[] { "brannock", "tobiah" },
        ["warm_socks"] = new[] { "tobiah", "bruno" },
        ["winter_jar"] = new[] { "ilse", "hanne" },
        ["silver_comb"] = new[] { "vesna", "marigold" },
        ["pocket_compass"] = new[] { "brannock", "vesna" },
        ["lucky_horseshoe"] = new[] { "dorran", "bruno" },
        ["picnic_basket"] = new[] { "bruno", "hanne" },
        ["obsidian_cat"] = new[] { "witch", "ilse" },
    };

    public static bool IsPresent(string id) => Presents.ContainsKey(id);

    /// <summary>Whether this is the present that somebody has always wanted.</summary>
    public static bool AlwaysWanted(string id, string? folk) => folk != null && Presents.TryGetValue(id, out var who) && Array.IndexOf(who, folk) >= 0;

    // ───────────────────────── A word with it ─────────────────────────

    static readonly IReadOnlyDictionary<string, string[]> Words = new Dictionary<string, string[]>
    {
        ["garden_gnome"] = new[]
        {
            "He looks past you, politely.", "You turn round, and turn back. Was his other hand up before?",
            "Somebody has put a daisy in his hat. It wasn't you.", "He's smiling. He knows about the turnips.",
        },
        ["birdhouse"] = new[] { "Peep?", "A small, stern face looks out, and goes in again.", "Somebody in there is rearranging the furniture." },
        ["bird_bath"] = new[] { "Splash, splash. He doesn't mind being watched.", "Cold! says the sparrow, and gets back in." },
        ["mailbox"] = new[]
        {
            "A postcard with a whale on it. 'Lovely here. Wish you were wetter.' No name.",
            "A seed catalogue, addressed to 'The One With The Hoe'.",
            "Only a spider. She's had a letter, though.",
            "'You may already have won a goat!' says the envelope.",
        },
        ["topiary"] = new[] { "You snip off one leaf. There. Perfect.", "It's a rabbit. From behind it's a cabbage." },
        ["globe"] = new[]
        {
            "You spin it and put your finger down: the sea. It's nearly always the sea.",
            "You spin it and put your finger down: Highmeadow, in pencil. What are the odds?",
            "Round and round it goes. It squeaks a little at the equator.",
        },
        ["teddy_bear"] = new[] { "You straighten his bow.", "He's a very good listener.", "You give him a hug. Nobody saw." },
        ["wall_mirror"] = new[] { "Hello, you.", "There's some straw in your hair. It suits you.", "You try out your serious face. No." },
        ["mounted_fish"] = new[] { "It was THIS big.", "You could swear it winked." },
        ["wall_shelf"] = new[] { "Plum jam, 'Not Plum Jam', and a cactus called Gerald." },
        ["tapestry"] = new[] { "If you look long enough, the stag has moved.", "In the corner, very small, somebody has stitched a hedgehog." },
        ["scarecrow"] = new[] { "He's outstanding in his field." },
        ["wind_chimes"] = new[] { "" },
        ["piano"] = new[] { "" },
    };

    /// <summary>Whether pressing E at it does something.</summary>
    public static bool Talks(string id) => id is "sundial" or "grandfather_clock" || Words.ContainsKey(id);

    /// <summary>What there is to say about something when the farmer stops at it; empty for what only makes a sound, null for anything else.</summary>
    public static string? Word(GameState s, string id)
    {
        if (id == "sundial")
            return s.Clock.IsNight ? "By moonlight it says half past eleven. It isn't."
                : s.Weather != Weather.Sunny ? "No sun, no time. You're free!" : $"The shadow says {s.Clock.TimeText}, near enough.";
        if (id == "grandfather_clock") return $"Tock. {s.Clock.TimeText}. Tock.";
        return Words.TryGetValue(id, out var w) ? w[s.Rng.Next(w.Length)] : null;
    }

    // ───────────────────────── All of it ─────────────────────────

    static PlaceInfo Wall => new(true, 0, PlaceWhere.Outdoors) { Joins = true, Decor = true };
    static PlaceInfo Glow(int light) => new(true, light, PlaceWhere.Outdoors) { Joins = true, Decor = true };
    static PlaceInfo Floor => new(false) { Flat = true, Joins = true, Decor = true };
    static PlaceInfo Rail => new(true, 0, PlaceWhere.Outdoors) { Low = true, Decor = true };
    static PlaceInfo Gate => new(true, 0, PlaceWhere.Outdoors) { Opens = true, Low = true, Decor = true };
    static PlaceInfo Garden => new(true, 0, PlaceWhere.Outdoors) { Decor = true };
    static PlaceInfo Room => new(true, 0, PlaceWhere.Indoors) { Decor = true };
    static PlaceInfo Any => new(true) { Decor = true };
    static PlaceInfo Hung => new(false, 0, PlaceWhere.Wall) { Decor = true };

    sealed record Thing(string Id, string Name, int Price, PlaceInfo Place, string About, int Count, Station At, params (string Item, int Count)[] Needs);

    static readonly Thing[] Things =
    {
        // Fences and gates.
        new("picket_fence", "Picket Fence", 3, Rail, "Pointed and whitewashed. Joins up with every other fence and gate.", 2, Station.Workbench, ("wood", 3)),
        new("iron_fence", "Iron Railing", 12, Rail, "Black iron with a spike on every bar. Joins up with every other fence and gate.", 4, Station.Workbench, ("iron_bar", 1), ("coal", 1)),
        new("rope_fence", "Rope Fence", 3, Rail, "Posts with a thick rope slung between them. Joins up with every other fence and gate.", 2, Station.Hand, ("wood", 1), ("fiber", 2)),
        new("wattle_fence", "Wattle Fence", 3, Rail, "Willow twigs woven round stakes, as it's been done for a thousand years. Joins up with every other fence and gate.", 2, Station.Hand, ("wood", 2), ("fiber", 1)),
        new("rose_fence", "Rose Trellis", 9, Rail, "A trellis with roses climbing on it; they sleep under the snow in winter. Joins up with every other fence and gate.", 2, Station.Workbench, ("wood", 3), ("fiber", 3)),
        new("picket_gate", "Picket Gate", 8, Gate, "A white gate with a latch. Press E to open it.", 1, Station.Workbench, ("wood", 6)),
        new("iron_gate", "Iron Gate", 30, Gate, "Wrought iron, with a curl at the top. Press E to open it.", 1, Station.Workbench, ("iron_bar", 1), ("coal", 1)),
        // Blocks.
        new("log_wall", "Log Wall", 4, Wall, "Round logs, one on the other. Joins up into walls monsters can't get past.", 2, Station.Workbench, ("wood", 3)),
        new("plaster_wall", "Plaster Wall", 5, Wall, "White plaster in a dark oak frame. Joins up into walls monsters can't get past.", 2, Station.Workbench, ("wood", 2), ("stone", 1)),
        new("sandstone_wall", "Sandstone Wall", 5, Wall, "Warm yellow blocks, as in the south. Joins up into walls monsters can't get past.", 2, Station.Furnace, ("stone", 3)),
        new("mossy_wall", "Mossy Wall", 5, Wall, "It looks as though it had always stood there. Joins up into walls monsters can't get past.", 2, Station.Workbench, ("stone", 2), ("fiber", 1)),
        new("marble_wall", "Marble Wall", 12, Wall, "White, with grey veins, and cool even in summer. Joins up into walls monsters can't get past.", 4, Station.Workbench, ("stone", 8), ("quartz", 1)),
        new("glass_wall", "Glass Blocks", 14, Wall, "Thick greenish glass with the light caught in it. Joins up into walls monsters can't get past.", 4, Station.Furnace, ("quartz", 1), ("coal", 1)),
        new("ice_wall", "Ice Blocks", 6, Glow(24), "Sawn out of the lake, and it won't melt; nobody has found out why. Glimmers at night. Joins up into walls monsters can't get past.", 2, Station.Workbench, ("snowball", 2)),
        new("obsidian_wall", "Obsidian Wall", 30, Glow(34), "Black glass with a red glow deep inside. Joins up into walls monsters can't get past.", 6, Station.Furnace, ("obsidian", 1), ("stone", 6), ("coal", 1)),
        // Paving.
        new("flagstone_floor", "Flagstones", 2, Floor, "Big, flat, uneven slabs with grass in the joints. Joins up; walk right over it.", 4, Station.Workbench, ("stone", 3)),
        new("gravel_floor", "Gravel", 1, Floor, "It crunches. Joins up; walk right over it.", 4, Station.Hand, ("stone", 2)),
        new("stepping_stones", "Stepping Stones", 2, Floor, "Round stones to hop along, with the ground showing between them.", 4, Station.Hand, ("stone", 2)),
        new("parquet_floor", "Parquet", 3, Floor, "Oak laid in a herringbone. Joins up; for parlours and dance floors.", 4, Station.Workbench, ("wood", 4)),
        new("marble_floor", "Marble Tiles", 6, Floor, "Black and white, like a chessboard. Joins up; walk right over it.", 6, Station.Workbench, ("stone", 8), ("quartz", 1)),
        new("mosaic_floor", "Mosaic", 6, Floor, "A thousand little stones in blue, white and gold. Joins up; walk right over it.", 4, Station.Workbench, ("stone", 4), ("quartz", 1)),
        new("petal_floor", "Petal Path", 2, Floor, "Petals strewn over the ground, and they never blow away.", 4, Station.Hand, ("fiber", 2), ("mint", 1)),
        // For the garden.
        new("garden_gnome", "Garden Gnome", 30, Garden with { Low = true }, "He isn't one of those. He's made of clay. Probably.", 1, Station.Furnace, ("stone", 8), ("coal", 1)),
        new("birdhouse", "Birdhouse", 20, Garden, "Somebody has moved in already: now and then a head looks out.", 1, Station.Workbench, ("wood", 8)),
        new("bird_bath", "Bird Bath", 25, Garden, "There's always a sparrow having a wash in it.", 1, Station.Workbench, ("stone", 12)),
        new("flower_arch", "Flower Arch", 40, new PlaceInfo(false, 0, PlaceWhere.Outdoors) { Decor = true }, "Roses over a wooden arch. Walk through it, and mind the bees.", 1, Station.Workbench, ("wood", 10), ("fiber", 6)),
        new("pinwheel", "Pinwheel", 12, Garden with { Low = true }, "It spins as soon as there's a breath of wind.", 1, Station.Hand, ("wood", 2), ("fiber", 2)),
        new("sundial", "Sundial", 35, Garden with { Low = true }, "It's never wrong, and it's no use at all at night.", 1, Station.Workbench, ("stone", 10), ("copper_bar", 1)),
        new("hay_bale", "Hay Bale", 6, Garden with { Low = true }, "Smells of August.", 1, Station.Hand, ("fiber", 10)),
        new("log_pile", "Log Pile", 12, Garden with { Low = true }, "Split, stacked and ready for winter.", 1, Station.Hand, ("wood", 10)),
        new("flower_barrow", "Flower Barrow", 30, Garden with { Low = true }, "An old wheelbarrow that has retired and grows flowers now.", 1, Station.Workbench, ("wood", 10), ("iron_bar", 1)),
        new("topiary", "Topiary Rabbit", 25, Garden, "Clipped once a week. It has started to look back.", 1, Station.Workbench, ("wood", 6), ("fiber", 8)),
        new("jack_o_lantern", "Jack-o'-Lantern", 90, new PlaceInfo(true, 64) { Low = true, Decor = true }, "It grins. Monsters keep out of its light.", 1, Station.Hand, ("pumpkin", 1), ("torch", 1)),
        new("parasol_table", "Parasol Table", 45, Garden, "A striped parasol and two glasses of something cold.", 1, Station.Workbench, ("wood", 12), ("wool", 1)),
        new("mailbox", "Mailbox", 18, Garden, "The little flag is up. Somebody has written to you!", 1, Station.Workbench, ("wood", 5), ("copper_bar", 1)),
        new("paper_lanterns", "Paper Lanterns", 40, new PlaceInfo(true, 84, PlaceWhere.Outdoors) { Decor = true }, "Three on a pole: red, gold and blue. Monsters keep out of their light.", 1, Station.Workbench, ("wood", 4), ("fiber", 6), ("torch", 1)),
        new("wind_chimes", "Wind Chimes", 30, Garden, "Bronze pipes that ring when the wind has something to say. Press E to give them a push.", 1, Station.Workbench, ("wood", 4), ("bronze_bar", 1)),
        // For the parlour.
        new("armchair", "Armchair", 60, new PlaceInfo(false, 0, PlaceWhere.Indoors) { Decor = true }, "Deep, red and hard to get out of. Press E to sit.", 1, Station.Workbench, ("wood", 10), ("wool", 2)),
        new("globe", "Globe", 60, Room with { Low = true }, "The valley isn't on it. Somebody has pencilled it in.", 1, Station.Workbench, ("wood", 6), ("bronze_bar", 1)),
        new("grandfather_clock", "Grandfather Clock", 120, Room, "Tock, it says. It has never been heard to say tick.", 1, Station.Workbench, ("wood", 16), ("bronze_bar", 1), ("quartz", 1)),
        new("piano", "Piano", 260, Room, "Upright, and only a little out of tune. Press E to play something.", 1, Station.Workbench, ("wood", 40), ("iron_bar", 2), ("silver_bar", 1)),
        new("teddy_bear", "Teddy Bear", 45, new PlaceInfo(true) { Low = true, Decor = true }, "One ear has been sewn back on. He doesn't mind.", 1, Station.Loom, ("wool", 2)),
        new("stove", "Kitchen Stove", 80, new PlaceInfo(true, 50, PlaceWhere.Indoors) { Decor = true }, "Cook on it: everything a campfire makes, without going out in the rain.", 1, Station.Workbench, ("iron_bar", 4), ("stone", 15)),
        new("flower_vase", "Vase of Flowers", 25, new PlaceInfo(true) { Low = true, Decor = true }, "Fresh from the meadow every season.", 1, Station.Furnace, ("stone", 4), ("fiber", 3)),
        new("round_rug", "Round Rug", 40, new PlaceInfo(false, 0, PlaceWhere.Indoors) { Flat = true, Decor = true }, "Braided in rings, blue and cream.", 1, Station.Loom, ("wool", 2)),
        new("tapestry", "Tapestry", 90, Hung, "A white stag in a wood, stitch by stitch. Hangs on a wall.", 1, Station.Loom, ("wool", 3), ("fiber", 4)),
        new("wall_mirror", "Mirror", 70, Hung, "In a gilt frame. You look tired. And rather well. Hangs on a wall.", 1, Station.Workbench, ("silver_bar", 1), ("quartz", 1)),
        new("wall_shelf", "Wall Shelf", 25, Hung, "Jars, a book and a small cactus. Hangs on a wall.", 1, Station.Workbench, ("wood", 6)),
        new("mounted_fish", "The One That Didn't Get Away", 60, Hung, "Every year it gets a little longer when you tell of it. Hangs on a wall.", 1, Station.Workbench, ("#fish", 1), ("wood", 4)),
        // Beds. (They all sell for the same: a look costs what it costs, and isn't there to be traded with.)
        new("bed_hay", "Hay Nest", 60, Room, "Scratchy and warm, and it smells of summer. Sleep here to end the day.", 1, Station.Hand, ("fiber", 25), ("wood", 5)),
        new("bed_blue", "Bluebird Bed", 60, Room, "White boards, a quilt like a clear morning, and a bird. Sleep here to end the day.", 1, Station.Workbench, ("wood", 20), ("wool", 1)),
        new("bed_rose", "Rosebud Bed", 60, Room, "Roses on the quilt, and one on the headboard. Sleep here to end the day.", 1, Station.Workbench, ("wood", 20), ("wool", 1), ("fiber", 10)),
        new("bed_log", "Log Bed", 60, Room, "Whole logs and a checked blanket. A bear would be pleased. Sleep here to end the day.", 1, Station.Workbench, ("wood", 40), ("wool", 1)),
        new("bed_sheep", "Sheep Bed", 60, Room, "You needn't count it, there's only the one. Sleep here to end the day.", 1, Station.Workbench, ("wood", 10), ("wool", 4)),
        new("bed_brass", "Brass Bed", 60, Room, "Four brass knobs. One of them unscrews. There's nothing in it. Sleep here to end the day.", 1, Station.Workbench, ("bronze_bar", 3), ("wool", 1)),
        new("bed_shroom", "Toadstool Bed", 60, Room, "Red with white spots, and moss for a blanket. Sleep here to end the day.", 1, Station.Workbench, ("wood", 20), ("morel", 3), ("fiber", 12)),
        new("bed_pumpkin", "Pumpkin Bed", 60, Room, "It was a coach once, until midnight. Sleep here to end the day.", 1, Station.Workbench, ("pumpkin", 3), ("wood", 15), ("wool", 1)),
        new("bed_boat", "Boat Bed", 60, Room, "Tied up by the wall, and on some nights it rocks. Sleep here to end the day.", 1, Station.Workbench, ("wood", 45), ("fiber", 15), ("wool", 1)),
        new("bed_poster", "Four-Poster", 60, Room, "Red curtains, tied back with gold. Sleep here to end the day.", 1, Station.Workbench, ("wood", 40), ("wool", 3), ("gold_bar", 1)),
        new("bed_coffin", "Crypt Bed", 60, Room, "Red satin, and you can leave the lid off. Very quiet. Sleep here to end the day.", 1, Station.Workbench, ("wood", 25), ("bone", 10), ("silk", 6)),
        new("bed_ice", "Ice Bed", 60, Room, "Sawn out of the lake, with furs on it. Warmer than you'd think. Sleep here to end the day.", 1, Station.Workbench, ("snowball", 20), ("quartz", 2), ("wool", 3)),
        new("bed_moon", "Moon Bed", 60, Room, "A sleeping moon at your head, and stars that twinkle on the quilt. Sleep here to end the day.", 1, Station.Workbench, ("silver_bar", 2), ("crystal", 2), ("wool", 2)),
        new("bed_dragon", "Dragon Bed", 60, Room, "It watches over you all night, and now and then it blinks. Sleep here to end the day.", 1, Station.Workbench, ("gold_bar", 2), ("emerald", 1), ("wool", 3)),
        new("bed_royal", "King's Bed", 60, Room, "Gold, velvet and ermine. There may be a pea in it. Sleep here to end the day.", 1, Station.Workbench, ("gold_bar", 5), ("silk", 8), ("wool", 4)),
        // Presents.
        new("chocolate_box", "Box of Chocolates", 130, null!, "Twelve, and all of them are the best one. For giving.", 1, Station.Campfire, ("sugar", 2), ("#milk", 1), ("hazelnut", 2)),
        new("wildflower_posy", "Wildflower Posy", 60, null!, "Tied with grass, and still a little wet. For giving.", 1, Station.Hand, ("edelweiss", 1), ("mint", 1), ("fiber", 2)),
        new("scented_candle", "Scented Candle", 90, null!, "Honey and mint. The whole room smells of June. For giving.", 1, Station.Campfire, ("honey", 1), ("mint", 1)),
        new("tea_tin", "Tin of Mountain Tea", 70, null!, "Mint, berries and something nobody will name. For giving.", 1, Station.Workbench, ("mint", 2), (Berries.Any, 2), ("tin_ore", 1)),
        new("wooden_fox", "Carved Fox", 40, null!, "Whittled on a long evening. It fits in a pocket. For giving.", 1, Station.Workbench, ("wood", 8)),
        new("warm_socks", "Warm Socks", 230, null!, "Striped, thick, and long enough to get lost in. For giving.", 1, Station.Loom, ("wool", 1), ("fiber", 2)),
        new("winter_jar", "Winter in a Jar", 110, null!, "Shake it, and it snows on a tiny Highmeadow. For giving.", 1, Station.Workbench, ("quartz", 2), ("wood", 2)),
        new("silver_comb", "Silver Comb", 260, null!, "Waves along the back, like the sea. For giving.", 1, Station.Workbench, ("silver_bar", 1), ("quartz", 1)),
        new("pocket_compass", "Pocket Compass", 130, null!, "It points north, and a little bit towards home. For giving.", 1, Station.Workbench, ("bronze_bar", 1), ("quartz", 1)),
        new("lucky_horseshoe", "Lucky Horseshoe", 120, null!, "Hang it open end up, or the luck runs out. For giving.", 1, Station.Furnace, ("iron_bar", 1)),
        new("picnic_basket", "Picnic Basket", 260, null!, "Bread, cheese, and a cloth with checks on it. For giving.", 1, Station.Hand, ("bread", 1), ("cheese", 1), ("fiber", 6)),
        new("obsidian_cat", "Obsidian Cat", 170, null!, "Black, smooth, and not always where you left it. For giving.", 1, Station.Workbench, ("obsidian", 1), ("stone", 2)),
    };

    /// <summary>Everything here that's put up somewhere, for looking through.</summary>
    public static IEnumerable<string> Placed => Things.Where(t => t.Place != null).Select(t => t.Id);

    public static void AddItems(Action<ItemDef> add)
    {
        foreach (var t in Things)
            add(new ItemDef(t.Id, t.Name, t.Place != null ? ItemKind.Placeable : ItemKind.Resource, t.Price, 0, ToolType.None, null, 0, t.About) { Place = t.Place });

        void Sword(string id, string name, int tier, int damage, int price, Enchant trick, string about) =>
            add(new ItemDef(id, name, ItemKind.Weapon, price, 0, ToolType.Sword, null, 0, about) { Tier = tier, Damage = damage, Enchant = trick });
        Sword("candy_sword", "Candy Cane Sword", 1, 4, 90, Enchant.None, "Sharpened by licking. Nobody has ever been beaten by one and not been embarrassed.");
        Sword("fish_sword", "Swordfish", 1, 5, 110, Enchant.None, "It's a fish. It's a sword. It smells like one of the two.");
        Sword("rapier_sword", "Rapier", 2, 5, 260, Enchant.Quick, "Thin as a reed. Two cuts in the time of one.");
        Sword("thorn_sword", "Thornblade", 3, 9, 700, Enchant.Thorn, "A living blade, green to the tip. Now and then a blow gives you back half a heart.");
        Sword("frost_sword", "Frostbite", 3, 10, 760, Enchant.Frost, "So cold that it steams. Whatever it hits is slow for a while.");
        Sword("great_sword", "Greatsword", 3, 13, 640, Enchant.Wide, "As long as you are. Slow to come round, but it sweeps up everything in front of you.");
        Sword("ember_sword", "Emberblade", 4, 12, 1300, Enchant.Ember, "It never quite went out after the forge. Whatever it hits goes on burning.");
        Sword("sun_sword", "Sunblade", 4, 13, 1500, Enchant.Sun, "A piece of noon with a handle. Skeletons, ghosts and shadows take half as much again.");

        void Tool(string id, string name, ToolType tool, int tier, int price, Enchant trick, string about) =>
            add(new ItemDef(id, name, ItemKind.Tool, price, 0, tool, null, 0, about) { Tier = tier, Enchant = trick });
        Tool("great_axe", "Woodcutter's Great Axe", ToolType.Axe, 3, 520, Enchant.Twin, "Two heads. It bites into the trees on either side of the one you hit, too.");
        Tool("sledgehammer", "Sledgehammer", ToolType.Pickaxe, 2, 300, Enchant.Twin, "Not subtle. It breaks the rocks on either side of the one you hit, too.");
        Tool("harvest_sickle", "Harvest Sickle", ToolType.Scythe, 2, 280, Enchant.Reap, "Swing it over your beds: it picks everything that's ripe two paces round, and sows the same again if you have the seeds with you.");
        Tool("gold_rod", "Gold Rod", ToolType.FishingRod, 2, 900, Enchant.None, "Fish have been seen queueing for it. Bites come sooner still, and the green part is bigger still.");
    }

    internal static IEnumerable<Recipe> Recipes()
    {
        static Recipe R(string id, int count, Station at, params (string Item, int Count)[] needs) =>
            new(id, count, at, needs.Select(n => new Need(n.Item, n.Count)).ToArray());
        foreach (var t in Things) yield return R(t.Id, t.Count, t.At, t.Needs);
        yield return R("candy_sword", 1, Station.Workbench, ("sugar", 6), ("beet", 1));
        yield return R("fish_sword", 1, Station.Workbench, ("#fish", 3), ("iron_bar", 1));
        yield return R("rapier_sword", 1, Station.Workbench, ("silver_bar", 1), ("iron_bar", 2));
        yield return R("thorn_sword", 1, Station.Workbench, ("emerald", 2), ("silver_bar", 2), ("fiber", 20));
        yield return R("frost_sword", 1, Station.Workbench, ("sapphire", 2), ("silver_bar", 2), ("crystal", 2));
        yield return R("great_sword", 1, Station.Workbench, ("iron_bar", 8), ("gold_bar", 1), ("wood", 6));
        yield return R("ember_sword", 1, Station.Workbench, ("ruby", 3), ("gold_bar", 3), ("obsidian", 2));
        yield return R("sun_sword", 1, Station.Workbench, ("topaz", 4), ("gold_bar", 5), ("diamond", 1));
        yield return R("great_axe", 1, Station.Workbench, ("gold_bar", 2), ("iron_bar", 4), ("wood", 8));
        yield return R("sledgehammer", 1, Station.Workbench, ("iron_bar", 5), ("wood", 6));
        yield return R("harvest_sickle", 1, Station.Workbench, ("iron_bar", 3), ("copper_bar", 2), ("wood", 4));
        yield return R("gold_rod", 1, Station.Workbench, ("gold_bar", 4), ("silver_bar", 1), ("silk", 4));
    }
}
