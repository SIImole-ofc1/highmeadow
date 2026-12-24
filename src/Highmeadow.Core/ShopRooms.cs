namespace Highmeadow.Core;

/// <summary>What someone does at a spot in a shop: stand looking at something, sit, or (its keeper) work.</summary>
public enum ShopSpotKind { Browse, Sit, Work }

/// <summary>A spot in a shop for someone to be. Dir: 0 down, 1 up, 2 left, 3 right.</summary>
public readonly record struct ShopSpot(ShopSpotKind Kind, int X, int Y, int Dir);

/// <summary>A piece of shop furniture: how many tiles across it is, and what there is to say about it.</summary>
public sealed record ShopFitting(string Id, string Name, int W, bool Solid, int Light, params string[] Looks);

/// <summary>Where everything in one kind of shop goes.</summary>
public sealed class ShopPlan
{
    public required VillagerRole Role { get; init; }
    public List<(string Id, int X, int Y)> Things { get; } = new();
    public List<ShopSpot> Spots { get; } = new();
}

/// <summary>
/// The insides of the village shops. Each kind of shop has a room of its own: a counter with the keeper
/// behind it, what the trade needs (an oven, a forge, a meat rail...), the goods on show, and somewhere
/// to sit. A shop's room is always laid out the same way, so it isn't saved: it's made again whenever
/// it's needed, and nothing in it can be taken, moved or added to.
/// </summary>
public static class ShopRooms
{
    /// <summary>A shop's <see cref="World.Theme"/> is this plus its keeper's <see cref="VillagerRole"/>.</summary>
    public const int ThemeBase = 10;

    public const int Width = 17, Height = 11;

    /// <summary>The first row of floor: above it, the back wall is two rows high under its beam.</summary>
    public const int FloorTop = 3;

    /// <summary>The row the keeper stands in, and the counter in front of them.</summary>
    public const int KeeperRow = 4, CounterRow = 5, CounterX = 5, CounterW = 7;

    /// <summary>The rest of something more than one tile wide: solid, and never drawn.</summary>
    public const string Filler = "shop_filler";

    /// <summary>Chairs at the tables: facing right, and facing left.</summary>
    public const string ChairRight = "shop_chair_r", ChairLeft = "shop_chair_l";

    /// <summary>The shop's cat, asleep in a basket.</summary>
    public const string Cat = "shop_cat";

    /// <summary>A glass case with the pride of the house in it: a shop has its first with the third rank (its Variant says which rank's treasure it holds).</summary>
    public const string Showcase = "shop_showcase";

    /// <summary>Where the glass cases stand, one more with every rank from the third on: either side of the way in, clear in every plan.</summary>
    static readonly (int X, int Y)[] CaseSpots = { (5, 7), (11, 7), (10, 9) };

    static readonly ShopFitting[] All =
    {
        // Anywhere.
        new(Filler, "Shop Furniture", 1, true, 0),
        new(ChairRight, "Shop Chair", 1, false, 0),
        new(ChairLeft, "Shop Chair", 1, false, 0),
        new("shop_table", "Shop Table", 1, true, 0, "Somebody left a crossword. Four down is \"goat\"."),
        new("barrel_table", "Barrel Table", 1, true, 0, "A barrel makes a fine table if you mind your knees."),
        new(Cat, "Shop Cat", 1, true, 0, "It opens one eye, looks you over and goes back to sleep."),

        new(Showcase, "Glass Case", 1, true, 0, "Under glass, on a velvet cushion: the pride of the house. It's for sale at the counter."),

        // The bakery.
        new("counter_baker", "Bakery Counter", 7, true, 0, "Tarts and buns behind the glass, all in rows."),
        new("bread_oven", "Bread Oven", 3, true, 84, "The heat comes at you like a summer's day. Don't touch the door."),
        new("bread_rack", "Bread Rack", 2, true, 0, "Loaves from this morning. The bottom shelf is still warm.", "Round loaves, long loaves, and one shaped like a hedgehog."),
        new("knead_table", "Kneading Table", 2, true, 0, "A lump of dough is having a rest under a cloth."),
        new("flour_sacks", "Flour Sacks", 1, true, 0, "Flour from the mill. Everything near them is a little white."),
        new("cake_stand", "Cake Stand", 2, true, 0, "Cakes under glass. One of them is winking at you, surely.", "Three tiers of cake. It would be rude not to look."),
        new("bread_basket", "Bread Basket", 1, true, 0, "Long loaves standing up like umbrellas."),

        // The smithy.
        new("counter_smith", "Smithy Counter", 7, true, 0, "The top is all dents. Each one was a sale."),
        new("shop_forge", "Forge", 3, true, 96, "White-hot in the middle, and it breathes when the bellows go."),
        new("shop_anvil", "Anvil", 1, true, 0, "It rings if you flick it. The smith would rather you didn't."),
        new("quench_tub", "Quenching Tub", 1, true, 0, "Black water. Now and then a bubble comes up."),
        new("tool_rack", "Tool Rack", 2, true, 0, "Hammers, tongs, chisels, and a gap where the good hammer goes."),
        new("coal_bin", "Coal Bin", 1, true, 0, "Coal from the high quarry, heaped up for the week."),
        new("ingot_pile", "Stacked Ingots", 1, true, 0, "Copper, iron, and one gold bar on top, for show."),
        new("grindstone", "Grindstone", 1, true, 0, "Give it a push and it goes round for ages."),
        new("armour_stand", "Suit of Mail", 1, true, 0, "It isn't for sale. It isn't watching you either. Probably."),
        new("sword_barrel", "Barrel of Blades", 1, true, 0, "\"All seconds, half price\". They look sharp enough."),
        new("weapon_table", "Table of Blades", 2, true, 0, "Swords laid out on red cloth. You can see your face in the middle one."),

        // The flower shop.
        new("counter_florist", "Flower Shop Counter", 7, true, 0, "Ribbon, paper, scissors, and a bunch half tied."),
        new("flower_stand", "Flower Stand", 2, true, 0, "Three steps of pots, tallest at the back.", "Every colour there is, and one there isn't a name for."),
        new("flower_bucket", "Bucket of Flowers", 1, true, 0, "Cut this morning. There's a bee in there still."),
        new("potting_bench", "Potting Bench", 2, true, 0, "Pots, a trowel and good black earth. It smells of rain."),
        new("tall_plant", "Tall Plant", 1, true, 0, "It has been here longer than the shop, they say."),

        // The tackle shop.
        new("counter_fisher", "Tackle Shop Counter", 7, true, 0, "Hooks and floats sorted into little drawers."),
        new("boat_shelf", "Boat Shelf", 2, true, 40, "Half an old rowing boat stood on end, with shelves where the seats were."),
        new("rod_rack", "Rod Rack", 2, true, 0, "Rods for brook trout, rods for pike, and one nobody has ever dared to use."),
        new("fish_ice", "Fish on Ice", 2, true, 0, "This morning's catch on crushed ice. The big one looks surprised."),
        new("net_frame", "Drying Nets", 2, true, 0, "Nets hung up to dry, with a small crab still holding on."),
        new("fish_barrel", "Fish Barrel", 1, true, 0, "Something splashes. You step back."),
        new("crab_pots", "Crab Pots", 1, true, 0, "Wicker pots with rope handles. Empty, this time."),
        new("rope_coil", "Coil of Rope", 1, true, 0, "Good rope, and a red float with a number on it."),
        new("old_anchor", "Old Anchor", 1, true, 0, "How did an anchor get up a mountain? There's a story there."),

        // The general store.
        new("counter_trader", "Store Counter", 7, true, 0, "A brass till, a jar of sweets, and a bell to ring for service."),
        new("goods_shelf", "Goods Shelf", 2, true, 0, "Jam, soap, string, candles, buttons, more jam.", "Tins stacked to the top. The labels all say \"Good\"."),
        new("cloth_shelf", "Bolts of Cloth", 2, true, 0, "Wool from the valley and silk from over the pass."),
        new("produce_bins", "Produce Bins", 2, true, 0, "Apples, potatoes and carrots, sold by the scoop."),
        new("iron_stove", "Iron Stove", 1, true, 66, "The kettle on top is thinking about it."),
        new("checker_barrel", "Checkers", 1, true, 0, "Black is winning. The red side has been thinking since Tuesday."),
        new("old_globe", "Old Globe", 1, true, 0, "Highmeadow isn't marked on it. Somebody has pencilled it in."),
        new("lantern_stand", "Lantern Stand", 1, true, 62, "Lanterns for sale, and all of them lit."),

        // The butcher's.
        new("counter_butcher", "Butcher's Counter", 7, true, 0, "Scrubbed white, with a roll of brown paper at the end."),
        new("meat_rail", "Meat Rail", 3, true, 0, "Hams, sausages and a side of bacon, all on hooks."),
        new("chopping_block", "Chopping Block", 1, true, 0, "The cleaver stands up by itself."),
        new("ice_chest", "Ice Chest", 2, true, 0, "It's cold to the touch, even in summer."),
        new("meat_case", "Meat Case", 2, true, 0, "Chops and salami behind glass, with a sprig of parsley each."),
        new("shop_scale", "Weighing Scale", 1, true, 0, "You step on. It says something about the pie, and you step off."),

        // The garden shop.
        new("counter_seeds", "Garden Shop Counter", 7, true, 0, "Packets in rows, a scoop, and earth in every crack."),
        new("seed_drawers", "Seed Drawers", 2, true, 0, "Forty little drawers. The labels are in very neat handwriting.", "One drawer is marked \"Don't know\"."),
        new("packet_rack", "Seed Packets", 1, true, 0, "It turns round, and it squeaks."),
        new("seed_sacks", "Seed Sacks", 1, true, 0, "Wheat, sunflower and beans, with a scoop in each."),
        new("seedling_table", "Seedlings", 2, true, 0, "Tiny green things in rows, every one of them leaning at the window."),
        new("wheelbarrow", "Wheelbarrow", 2, true, 0, "Full of earth and pansies. It hasn't gone anywhere in years."),
        new("shop_scarecrow", "Retired Scarecrow", 1, true, 0, "Retired. He gets a new hat every spring."),

        // Somebody's home (see HomeRooms, which has more to say about most of these).
        new("home_bed", "Bed", 2, true, 0, "A bed with a quilt. It's rude to bounce on it."),
        new("home_night", "Bedside Lamp", 1, true, 58, "A lamp to read by."),
        new("home_kitchen", "Kitchen", 3, true, 0, "Pots, pans, and a drawer that sticks."),
        new("home_shelf", "Bookshelf", 2, true, 0, "You can tell a lot about people from their shelves."),
        new("home_table", "Table for Two", 1, true, 40, "A table for two."),
        new("home_chair", "Armchair", 1, true, 0, "It looks very comfortable."),
        new("home_packets", "Seed Packets", 2, true, 0, "Two hundred packets for next season. Sixty-one have got names, and one marrow has a nose."),
        new("home_bean", "The Bean", 1, true, 0, "He was on the third stair last time. He's in a growing phase."),
        new("home_plates", "Plate Rack", 2, true, 0, "No two of them match. The blue one with the wonky rim is yours."),
        new("home_bertha", "Old Bertha", 1, true, 0, "Sixty-one years old, and never a day off. She bubbles.", "\"Good evening, Bertha.\" You're almost sure that she heard."),
        new("home_lens", "Lens Bench", 2, true, 44, "Eleven nights' work, on a piece of velvet. You keep your sleeves well away.", "Look through it, and there's the whole room, upside down."),
        new("home_telescope", "Telescope", 1, true, 0, "It's pointing at the one corner of the sky that she hasn't drawn yet."),
        new("home_band", "Shelf of Instruments", 2, true, 0, "A drum, a flute, a squeeze box and a pair of spoons. All of them get a turn."),
        new("home_fiddle", "The Fiddle", 1, true, 0, "You don't touch it. You touch it a little. It hums."),
        new("home_mice", "Bag of Mice", 1, true, 0, "Mrs Pavle looks out at you. Behind her there are seven more pairs of eyes.", "\"Shh,\" says a red scarf, more or less."),
        new("home_trunk", "Travelling Trunk", 1, true, 0, "Labels from all over, one on top of the other."),
    };

    static readonly Dictionary<string, ShopFitting> ById = All.ToDictionary(f => f.Id);

    public static ShopFitting? Fitting(string? id) => id != null && ById.TryGetValue(id, out var f) ? f : null;

    public static IEnumerable<ShopFitting> Fittings => All;

    /// <summary>The fittings, as things that can stand on a tile. Nobody ever has one: they aren't in any list, shop or chest.</summary>
    public static void AddItems(Action<ItemDef> add)
    {
        foreach (var f in All)
            add(new ItemDef(f.Id, f.Name, ItemKind.Placeable, 0, 0, ToolType.None, null, 0, f.Id.StartsWith("home_") ? "Part of somebody's home." : "Part of a village shop.")
                { Place = new PlaceInfo(f.Solid, f.Light, PlaceWhere.Indoors) { Fixture = true } });
    }

    /// <summary>The seven kinds of shop.</summary>
    public static readonly VillagerRole[] Roles =
        { VillagerRole.Baker, VillagerRole.Smith, VillagerRole.Florist, VillagerRole.Fisher, VillagerRole.Trader, VillagerRole.Butcher, VillagerRole.Seeds };

    // ───────────────────────── The plans ─────────────────────────

    // Seven rows of floor, fifteen tiles across. Something wider than a tile has its letter once for
    // each tile. 1: a customer stands here, looking up at what's in front of them. In the keeper's
    // row, 5 and 6 are where they work: facing the back wall, and facing us.
    static readonly Dictionary<char, string> Legend = new()
    {
        ['T'] = "shop_table", ['8'] = "barrel_table", ['>'] = ChairRight, ['<'] = ChairLeft, ['@'] = Cat,
        ['P'] = "potted_plant", ['L'] = "floor_lamp", ['r'] = "barrel", ['x'] = "crate",
        ['O'] = "bread_oven", ['b'] = "bread_rack", ['k'] = "knead_table", ['S'] = "flour_sacks", ['D'] = "cake_stand", ['y'] = "bread_basket",
        ['F'] = "shop_forge", ['A'] = "shop_anvil", ['Q'] = "quench_tub", ['t'] = "tool_rack", ['c'] = "coal_bin", ['I'] = "ingot_pile",
        ['G'] = "grindstone", ['Y'] = "armour_stand", ['R'] = "sword_barrel", ['W'] = "weapon_table",
        ['f'] = "flower_stand", ['B'] = "flower_bucket", ['H'] = "potting_bench", ['U'] = "tall_plant",
        ['J'] = "boat_shelf", ['d'] = "rod_rack", ['i'] = "fish_ice", ['N'] = "net_frame", ['h'] = "fish_barrel", ['j'] = "crab_pots",
        ['o'] = "rope_coil", ['a'] = "old_anchor",
        ['g'] = "goods_shelf", ['m'] = "cloth_shelf", ['v'] = "produce_bins", ['Z'] = "iron_stove", ['q'] = "checker_barrel", ['e'] = "old_globe",
        ['n'] = "lantern_stand",
        ['M'] = "meat_rail", ['K'] = "chopping_block", ['E'] = "ice_chest", ['V'] = "meat_case", ['X'] = "shop_scale",
        ['z'] = "seed_drawers", ['p'] = "packet_rack", ['u'] = "seed_sacks", ['s'] = "seedling_table", ['w'] = "wheelbarrow", ['!'] = "shop_scarecrow",
    };

    static readonly Dictionary<VillagerRole, string[]> Rows = new()
    {
        [VillagerRole.Baker] = new[]
        {
            "OOObb..kkbbSS.r",
            ".5.....5.......",
            "xS..CCCCCCCDDyy",
            ".....1...1.1...",
            ">T<.........>T<",
            "...............",
            "P..>T<......L.@",
        },
        [VillagerRole.Smith] = new[]
        {
            "cFFF.tt..ttYR.I",
            "..65...........",
            "Q.A.CCCCCCCIIGx",
            "......1..1.....",
            "WW..........Y.R",
            ".1..........1..",
            ">8<.........x.r",
        },
        [VillagerRole.Florist] = new[]
        {
            "UffHH..ffff.BBU",
            "...5......5....",
            "BB..CCCCCCCffBU",
            "1....1....1.1..",
            "B............ff",
            ".............1.",
            "U>T<......@..BU",
        },
        [VillagerRole.Fisher] = new[]
        {
            "JJddii.dd.NNhjj",
            "....5.....5....",
            "ho..CCCCCCCiiha",
            ".....1...1..1..",
            ">8<..........jo",
            "...............",
            "a..........>8<L",
        },
        [VillagerRole.Trader] = new[]
        {
            "ggmmgg..ggmmxrn",
            "..5......5.....",
            "xr..CCCCCCCvvrx",
            ".....1...1..1..",
            "Z>q<........vvn",
            "............1..",
            "P...........e.L",
        },
        [VillagerRole.Butcher] = new[]
        {
            "MMMEE.MMM.EErrX",
            "..6....5.......",
            "r.K.CCCCCCCVVrP",
            ".....1...1..1..",
            ">T<.........VV.",
            "............1..",
            "x..>T<.......xr",
        },
        [VillagerRole.Seeds] = new[]
        {
            "zzzz.ss.zzzzp.!",
            "..5..5...5.....",
            "uu..CCCCCCCssup",
            ".1...1...1..1..",
            "p............ww",
            "1..............",
            "!u..>T<.....@uP",
        },
    };

    static string CounterOf(VillagerRole role) => role switch
    {
        VillagerRole.Baker => "counter_baker",
        VillagerRole.Smith => "counter_smith",
        VillagerRole.Florist => "counter_florist",
        VillagerRole.Fisher => "counter_fisher",
        VillagerRole.Butcher => "counter_butcher",
        VillagerRole.Seeds => "counter_seeds",
        _ => "counter_trader",
    };

    /// <summary>Half the shops are laid out the other way round, so two bakeries aren't quite the same.</summary>
    public static bool Mirrored(int buildingId) => (unchecked((uint)buildingId * 2654435761u) >> 19 & 1) == 1;

    /// <summary>Where everything goes in a shop of this kind, seen the other way round if <paramref name="mirrored"/>.</summary>
    public static ShopPlan PlanFor(VillagerRole role, bool mirrored)
    {
        var plan = new ShopPlan { Role = role };
        if (!Rows.TryGetValue(role, out var rows)) return plan;
        for (int r = 0; r < rows.Length; r++)
        {
            int y = FloorTop + r;
            for (int i = 0; i < rows[r].Length;)
            {
                char ch = rows[r][i];
                int x = i + 1, w = 1;
                switch (ch)
                {
                    case '.': break;
                    case '1': plan.Spots.Add(new(ShopSpotKind.Browse, X(x, 1), y, 1)); break;
                    case '5': plan.Spots.Add(new(ShopSpotKind.Work, X(x, 1), y, 1)); break;
                    case '6': plan.Spots.Add(new(ShopSpotKind.Work, X(x, 1), y, 0)); break;
                    default:
                        string id = ch == 'C' ? CounterOf(role) : Legend[ch];
                        w = Fitting(id)?.W ?? 1;
                        if (mirrored) id = id == ChairRight ? ChairLeft : id == ChairLeft ? ChairRight : id;
                        plan.Things.Add((id, X(x, w), y));
                        if (id is ChairRight or ChairLeft) plan.Spots.Add(new(ShopSpotKind.Sit, X(x, 1), y, id == ChairRight ? 3 : 2));
                        break;
                }
                i += w;
            }
        }
        return plan;

        // Where something w tiles wide starts, counting from the other side of the room when it's mirrored.
        int X(int x, int w) => mirrored ? Width - 1 - (x + w - 1) : x;
    }

    public static ShopPlan PlanFor(World room) => PlanFor(room.ShopRole, Mirrored(room.BuildingId));

    /// <summary>The room of a shop, furnished.</summary>
    public static World Create(Building b, VillagerRole role, int rank = 1)
    {
        var room = new World(Width, Height, 0) { BuildingId = b.Id, Theme = ThemeBase + (int)role, ShopRank = rank };
        Furnish(room, PlanFor(room));
        for (int i = 0; i < CaseSpots.Length && 3 + i <= rank; i++)
        {
            var (x, y) = CaseSpots[i];
            room.ObjectAt(Mirrored(b.Id) ? Width - 1 - x : x, y) = WorldObject.Placed(Showcase) with { Variant = (byte)(3 + i) };
        }
        return room;
    }

    /// <summary>Walls and a floor with a way out, and everything where the plan has it.</summary>
    internal static void Furnish(World room, ShopPlan plan)
    {
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                room.SetGround(x, y, y < FloorTop || x == 0 || x == Width - 1 || y == Height - 1 ? Ground.Wall : Ground.Floor);
        var exit = WorldGen.RoomExit(room);
        room.SetGround(exit.X, exit.Y, Ground.Floor);
        foreach (var (id, x, y) in plan.Things)
        {
            room.ObjectAt(x, y) = WorldObject.Placed(id);
            for (int i = 1; i < (Fitting(id)?.W ?? 1); i++) room.ObjectAt(x + i, y) = WorldObject.Placed(Filler);
        }
    }

    /// <summary>The piece of furniture on a tile, whichever part of it that is.</summary>
    public static ShopFitting? FittingAt(World room, int x, int y)
    {
        for (int i = 0; i < CounterW && room.InBounds(x - i, y); i++)
        {
            var o = room.ObjectAt(x - i, y);
            if (o.Type != ObjType.Placed) return null;
            if (o.Item == Filler) continue;
            return Fitting(o.Item) is { } f && f.W > i ? f : null;
        }
        return null;
    }

    // ───────────────────────── Shop talk ─────────────────────────

    /// <summary>What a customer has to say about the shop they're in.</summary>
    public static string CustomerLine(VillagerRole shop, Random rng)
    {
        string[] lines = shop switch
        {
            VillagerRole.Baker => new[]
            {
                "I only came in for a loaf. That was two buns ago.",
                "Sit down, sit down! Everything tastes better by the oven.",
                "You can smell this place from the bridge. That's how I found it, the first time.",
                "My grandmother's recipe was better. Don't tell anyone I said so.",
            },
            VillagerRole.Smith => new[]
            {
                "I'm waiting on a hinge. I've been waiting since Sunday. I like it here, it's warm.",
                "Stand back when the hammer comes down. I lost an eyebrow once.",
                "Is that your pickaxe? Bring it in, they'll put a proper edge on it.",
                "I came to buy a nail and now I want a sword.",
            },
            VillagerRole.Florist => new[]
            {
                "I'm choosing something for a friend. Or for me. I haven't decided.",
                "Have you ever just stood somewhere and breathed in? Try it here.",
                "The yellow ones cheer up a kitchen no end.",
                "I water mine every day and they still look cross with me.",
            },
            VillagerRole.Fisher => new[]
            {
                "It was this big. No, bigger. My arms aren't long enough.",
                "Dawn's the time. Dawn, a bit of bread on the hook, and no talking.",
                "I don't even fish. I come for the stories.",
                "They say there's one in the deep lake older than the village.",
            },
            VillagerRole.Butcher => new[]
            {
                "A string of sausages, please. That's all I ever say in here.",
                "Venison stew tonight. Slowly, with carrots. That's the secret.",
                "The salami wants a week to itself. Good things do.",
                "I promised the dog a bone, and he remembers.",
            },
            VillagerRole.Seeds => new[]
            {
                "I only wanted one carrot. Look at my basket.",
                "She picks them at dawn. You can still smell the garden on them.",
                "My pumpkins came up square last year. Nobody can explain it.",
                "Earth under the nails is how you know it's a good day.",
            },
            _ => new[]
            {
                "If they haven't got it here, you don't need it.",
                "I come in for string and I leave with a lamp. Every time.",
                "Do you play checkers? I need someone to lose to me.",
                "I'm only warming my hands. Don't tell on me.",
            },
        };
        return lines[rng.Next(lines.Length)];
    }

    /// <summary>What a keeper says when the farmer comes round to their side of the counter.</summary>
    public static readonly string[] BehindCounter =
    {
        "Hey, that's my side!", "Looking for a job?", "Mind your head!", "Don't touch that one.", "Staff only! Oh, go on then.", "Wash your hands first!",
    };

    /// <summary>What a keeper calls out as the farmer comes in.</summary>
    public static readonly string[] Welcome =
    {
        "Come in, come in!", "Hello there!", "Mind the step!", "Take a look round!", "Good to see you!", "Welcome!",
    };
}
