namespace Highmeadow.Core;

/// <summary>
/// The homes of the four who can be courted, for when they let the farmer in: each a room of her own, with a bed under
/// a quilt, a stove with the kettle on, a table for two and what she lives for. The shopkeepers live over their shops,
/// so it's the same door: a shop by day, and a home when it's shut. Like the shops, the rooms are always laid out the
/// same way and aren't saved, and nothing in them can be taken, moved or added to.
/// </summary>
public static class HomeRooms
{
    /// <summary>A home's <see cref="World.Theme"/> is this plus whose it is (her place in <see cref="Keys"/>).</summary>
    public const int ThemeBase = 30;

    public static readonly string[] Keys = { "marigold", "hanne", "ilse", "vesna" };

    /// <summary>Whose home a room is.</summary>
    public static string Whose(World room) => Keys[Math.Clamp(room.Theme - ThemeBase, 0, Keys.Length - 1)];
    public static int Index(string? key) => Array.IndexOf(Keys, key);

    /// <summary>Whether somebody has a home the farmer can be asked into.</summary>
    public static bool Has(Villager? v) => v != null && Index(v.Folk) >= 0;

    // ───────────────────────── The plans ─────────────────────────

    // Seven rows of floor, fifteen tiles across, like the shops. #: under the bed's pillow. 5: where she stands to do
    // something at what's behind it; 6: where she stands and looks out into the room.
    static readonly Dictionary<char, string> Legend = new()
    {
        ['#'] = ShopRooms.Filler, ['B'] = "home_bed", ['n'] = "home_night", ['K'] = "home_kitchen", ['Z'] = "iron_stove", ['C'] = "home_shelf",
        ['A'] = "home_chair", ['T'] = "home_table", ['>'] = ShopRooms.ChairRight, ['<'] = ShopRooms.ChairLeft, ['@'] = ShopRooms.Cat,
        ['P'] = "potted_plant", ['L'] = "floor_lamp", ['U'] = "tall_plant", ['b'] = "flower_bucket", ['f'] = "flower_stand", ['S'] = "flour_sacks",
        ['l'] = "lantern_stand", ['x'] = "crate", ['r'] = "barrel",
        ['s'] = "home_packets", ['Y'] = "home_bean", ['p'] = "home_plates", ['o'] = "home_bertha", ['i'] = "home_lens", ['t'] = "home_telescope",
        ['d'] = "home_band", ['v'] = "home_fiddle", ['m'] = "home_mice", ['k'] = "home_trunk",
    };

    static readonly Dictionary<string, string[]> Rows = new()
    {
        ["marigold"] = new[]
        {
            "##nCC.ss.KKKZ.Y",
            "BB..5..5..5....",
            "......6.......b",
            "b...>T<........",
            ".............ff",
            "U..............",
            "bU.@........Pbb",
        },
        ["hanne"] = new[]
        {
            "ZKKKpp.CC...n##",
            ".5...5..5....BB",
            "o.....6........",
            "S.......>T<....",
            "...............",
            "r............A.",
            "P@............L",
        },
        ["ilse"] = new[]
        {
            "n##.CC.KKKZ.ii.",
            ".BB.5...5...5..",
            "........6.....t",
            "l..>T<.........",
            "l..............",
            "..............x",
            "LP...........rl",
        },
        ["vesna"] = new[]
        {
            "KKKZ.CC.dd..n##",
            ".5...5..5..m.BB",
            "v......6.......",
            "....>T<........",
            "..............k",
            "x..............",
            "kP..........LPx",
        },
    };

    /// <summary>Where everything goes in somebody's home.</summary>
    public static ShopPlan PlanFor(string key)
    {
        var plan = new ShopPlan { Role = VillagerRole.Neighbor };
        if (!Rows.TryGetValue(key, out var rows)) return plan;
        for (int r = 0; r < rows.Length; r++)
            for (int i = 0; i < rows[r].Length;)
            {
                int x = i + 1, y = ShopRooms.FloorTop + r, w = 1;
                switch (rows[r][i])
                {
                    case '.': break;
                    case '5': plan.Spots.Add(new(ShopSpotKind.Work, x, y, 1)); break;
                    case '6': plan.Spots.Add(new(ShopSpotKind.Browse, x, y, 0)); break;
                    case var ch:
                        string id = Legend[ch];
                        w = ShopRooms.Fitting(id)?.W ?? 1;
                        plan.Things.Add((id, x, y));
                        if (id is ShopRooms.ChairRight or ShopRooms.ChairLeft) plan.Spots.Add(new(ShopSpotKind.Sit, x, y, id == ShopRooms.ChairRight ? 3 : 2));
                        break;
                }
                i += w;
            }
        return plan;
    }

    public static ShopPlan PlanFor(World room) => PlanFor(Whose(room));

    /// <summary>Her room, furnished.</summary>
    public static World Create(Building b, string key)
    {
        var room = new World(ShopRooms.Width, ShopRooms.Height, 0) { BuildingId = b.Id, Theme = ThemeBase + Math.Max(0, Index(key)) };
        ShopRooms.Furnish(room, PlanFor(key));
        return room;
    }

    /// <summary>A word or two at the door, when the farmer comes in.</summary>
    public static string[] Welcome(string key) => key switch
    {
        "marigold" => new[] { "Oh! You came!", "Mind the bean!", "Come in, come in!", "Shoes on, shoes off, who cares!" },
        "hanne" => new[] { "Boots off, please!", "Sit, sit!", "Hungry? Of course you are.", "Ah. There you are." },
        "ilse" => new[] { "...Hello.", "It's open.", "I saw you coming.", "Mind the lens." },
        _ => new[] { "FINALLY!", "Mind the mice!", "Come in, sit anywhere!", "There's soup! Probably!" },
    };

    /// <summary>What she says at the door when it's late.</summary>
    public static string GoodNight(string key) => key switch
    {
        "marigold" => "Off you go, before I start naming things after you!",
        "hanne" => "I'm up at a quarter to four. Take a bun for the way.",
        "ilse" => "It's gone clear. I'll have to go up. ...Good night.",
        _ => "Out, out! I've got a song to finish! It's about you leaving!",
    };

    /// <summary>What she says to herself, or to somebody at her table who isn't saying anything.</summary>
    public static string[] Murmurs(string key) => key switch
    {
        "marigold" => new[] { "Now where's my trowel?", "Hello, bean.", "Sixty-two. That's Gerald.", "♪", "It smells of rain. Good.", "You've got a leaf in your hair." },
        "hanne" => new[] { "Four o'clock comes early.", "Good girl, Bertha.", "Who moved the sieve?", "♪", "There's more in the pot.", "My feet!" },
        "ilse" => new[] { "...", "Half a hair too thick.", "Clear till ten, I think.", "Hm.", "Nice and quiet.", "I'll trim that wick." },
        _ => new[] { "♪", "Eleven! And they all sneeze!", "Rhymes with 'goose'...", "Ha!", "Shh, you lot!", "It wants a drum." },
    };

    /// <summary>What there is to say about something in her room.</summary>
    public static string? Look(World room, string id, Random rng)
    {
        string key = Whose(room);
        var own = Words.TryGetValue((key, id), out var w) ? w : ShopRooms.Fitting(id)?.Looks;
        return own is { Length: > 0 } ? own[rng.Next(own.Length)] : null;
    }

    static readonly Dictionary<(string Key, string Id), string[]> Words = new()
    {
        [("marigold", "home_bed")] = new[] { "A quilt with a flower for every bed in the garden. There's an earthy handprint on it.", "There's a seed catalogue under the pillow, open at the beans." },
        [("marigold", "home_shelf")] = new[] { "Grandmother's garden book, fifty-one years of it. There are flowers pressed in the corners.", "Jars of seeds, all with names. One of them says \"Reginald\"." },
        [("marigold", "home_kitchen")] = new[] { "A trowel in with the spoons, and a spoon in with the trowels.", "Two soup bowls, washed. One of them has a radish painted on it." },
        [("marigold", "home_table")] = new[] { "A jam jar with this morning's flowers in it, and a crumb with a pin in it." },
        [("marigold", "home_night")] = new[] { "The lamp, and beside it three cans of oil. She isn't going to run out again." },
        [("marigold", "iron_stove")] = new[] { "The kettle's on, and there are bulbs drying behind it." },
        [("marigold", ShopRooms.Cat)] = new[] { "It has been asleep in the seed tray. There's a print of it in there." },
        [("marigold", "tall_plant")] = new[] { "It leans over as you go by. It's probably the draught." },
        [("hanne", "home_bed")] = new[] { "Made at four this morning, with the corners tucked in. You could bounce a bun on it.", "A blue and white quilt. It smells of cinnamon." },
        [("hanne", "home_shelf")] = new[] { "Recipes, in three people's handwriting. The oldest just says \"enough\".", "Cookery books with flour in them, and one love story, right at the back." },
        [("hanne", "home_kitchen")] = new[] { "Everything's where it should be. You move a spoon. It feels as if somebody knew.", "Tomorrow's sugar, weighed out already." },
        [("hanne", "home_table")] = new[] { "The good candle, a cloth with no creases in it, and a loaf in case anybody's hungry." },
        [("hanne", "home_night")] = new[] { "An alarm clock with two bells. It's set for a quarter to four." },
        [("hanne", "home_chair")] = new[] { "The only chair in the house with a cushion, and a stool for her feet. It hardly looks used." },
        [("hanne", "iron_stove")] = new[] { "She has got forty ovens in her head, and this is the one that she makes the cocoa on." },
        [("hanne", ShopRooms.Cat)] = new[] { "It isn't allowed downstairs. It smells of buns, though." },
        [("ilse", "home_bed")] = new[] { "A dark blue quilt, with the stars sewn on where they belong. She has checked them.", "Under the window, so that you can see out lying down." },
        [("ilse", "home_shelf")] = new[] { "Nineteen years of notebooks. \"Cloud\", says one page. The next one says \"Cloud\", too.", "Letters from her father, tied up with string. The top one's four pages long, about a gull." },
        [("ilse", "home_kitchen")] = new[] { "Two cups on the shelf. One of them has a sheep on it, and its handle's on the left." },
        [("ilse", "home_table")] = new[] { "A lamp with the wick turned down, and a pen, and a letter that says \"Dear Father, it's\"." },
        [("ilse", "home_night")] = new[] { "This one she puts in the window, every night. You can see it nearly as far as your gate." },
        [("ilse", "iron_stove")] = new[] { "Milk for the cocoa, on the very smallest flame." },
        [("ilse", "lantern_stand")] = new[] { "The village lamps come home to be mended. She has polished every one." },
        [("vesna", "home_bed")] = new[] { "A quilt made of eleven villages: a patch from every one she has played in.", "She still sleeps on the side by the door. Only from habit, she says." },
        [("vesna", "home_shelf")] = new[] { "Tunes on the backs of bills, menus and one parking fine for a horse.", "Programmes from everywhere, and a pebble from every road." },
        [("vesna", "home_kitchen")] = new[] { "Eleven bowls. You don't look at the bottom one." },
        [("vesna", "home_table")] = new[] { "A pack of cards with five aces in it." },
        [("vesna", "home_night")] = new[] { "A candle in a bottle, and a comb with a tune scratched on it." },
        [("vesna", "iron_stove")] = new[] { "If you listen, you can hear the last chord in the kettle." },
        [("vesna", "home_trunk")] = new[] { "Labels from all over, one on top of the other. The newest one says \"{village}\", and nothing's been stuck over it.", "It's empty. She has unpacked. She says that it's the oddest feeling." },
    };
}
