using System.Text.Json.Serialization;

namespace Highmeadow.Core;

/// <summary>How hard something is to come by.</summary>
public enum Rarity { Common, Fine, Rare, Precious, Legendary }

/// <summary>How far somebody has come in what they do. It's the world's: all the farmers playing in it have the same shops.</summary>
public sealed class Standing
{
    /// <summary>1 to <see cref="ShopGrowth.MaxRank"/>.</summary>
    public int Rank { get; set; } = 1;
    /// <summary>The day they open again at this rank (<see cref="GameClock.TotalDays"/>). -1 if they've never come up.</summary>
    public int GrewOn { get; set; } = -1;
}

/// <summary>Something a shop has from a rank on: what it asks for it (0: what it always costs), and how many there are in a day (0: any number).</summary>
public sealed record Offer(string Id, int Rank, int Price = 0, int ADay = 0);

/// <summary>
/// The villagers get on in the world, and it's the farmer who brings them on. In a new valley every shop has only a few
/// things. On every second level the farmer comes up, one shop grows: they take turns, so that all of them are at the
/// second of the five ranks before one gets to the third. With every rank a shop has more, better, rarer and dearer
/// goods, pays more, and looks the part; and its keeper has a finer title.
/// </summary>
public static class ShopGrowth
{
    public const int MaxRank = 5;

    /// <summary>A shop grows on every so many levels of the farmer.</summary>
    public const int EveryLevels = 2;

    /// <summary>Who takes turns, and in what order. (Bruno first: there's no farm without seeds.)</summary>
    public static readonly IReadOnlyList<string> Turns = new[] { "bruno", "dorran", "marigold", "hanne", "brannock", "tobiah", "witch" };

    /// <summary>How much more a shop pays with every rank, and how much less it asks on the day it opens again.</summary>
    public const float PaysARank = 0.04f, OpeningOff = 0.1f;

    /// <summary>A shop that grows after this opens again the day after: today there's hardly anybody left to see it.</summary>
    const int LateMinutes = VillagerDb.ShopCloses - 60;

    /// <summary>Whether somebody has a trade to get on in.</summary>
    public static bool Has(Villager v) => !v.Passing && (v.KeepsShop || v.KeepsStand || v.Folk != null);

    /// <summary>Whether somebody has a turn of their own. The elder, Ysolde and the shops of the other villages follow when everybody here has had theirs.</summary>
    public static bool TakesTurns(Villager v) => v.Folk != null && Turns.Contains(v.Folk);

    public static int Rank(Villager v) => Math.Clamp(v.Standing.Rank, 1, MaxRank);

    /// <summary>Their shop opens again today, bigger than it was.</summary>
    public static bool OpensAgain(Villager v, int day) => v.Standing.GrewOn >= 0 && v.Standing.GrewOn == day;

    // ───────────────────────── Getting on ─────────────────────────

    /// <summary>Whose turn it is among these ranks: the first of those who have come the least far. -1 if they're all at the top.</summary>
    static int NextTurn(int[] ranks)
    {
        int least = ranks.Min();
        return least >= MaxRank ? -1 : Array.IndexOf(ranks, least);
    }

    static int[] Ranks(GameState s) => Turns.Select(k => s.Somebody(k) is { } v ? Rank(v) : MaxRank).ToArray();

    /// <summary>
    /// The farmer has come up to this level: one shop grows for each second level that hasn't been counted yet. Returns
    /// whose; <paramref name="others"/> if everybody has had a turn, so that the rest of the valley has come on as well.
    /// </summary>
    public static List<Villager> LevelUp(GameState s, int level, out bool others)
    {
        var grown = new List<Villager>();
        for (; s.ShopLevel < level; s.ShopLevel++)
        {
            if ((s.ShopLevel + 1) % EveryLevels != 0) continue;
            int turn = NextTurn(Ranks(s));
            if (turn < 0) continue;
            var v = s.Somebody(Turns[turn])!;
            Up(s, v, Rank(v) + 1);
            if (!grown.Contains(v)) grown.Add(v);
        }
        others = Follow(s, news: true);
        return grown;
    }

    static void Up(GameState s, Villager v, int rank) =>
        (v.Standing.Rank, v.Standing.GrewOn) = (rank, s.Clock.TotalDays + (s.Clock.Minutes >= LateMinutes ? 1 : 0));

    /// <summary>Those who have no turn of their own come as far as the last of those who have. Returns whether any of them did.</summary>
    public static bool Follow(GameState s, bool news = false)
    {
        int rank = Ranks(s).Min();
        bool any = false;
        foreach (var v in s.Everybody)
        {
            if (TakesTurns(v) || !Has(v) || Rank(v) >= rank) continue;
            if (news) Up(s, v, rank);
            else v.Standing.Rank = rank;
            any = true;
        }
        return any;
    }

    /// <summary>The level of the farmer at which somebody comes up next; null when they can't any further.</summary>
    public static int? LevelFor(GameState s, Villager v)
    {
        if (Rank(v) >= MaxRank) return null;
        var ranks = Ranks(s);
        for (int level = s.ShopLevel + 1; ; level++)
        {
            if (level % EveryLevels != 0) continue;
            int turn = NextTurn(ranks);
            if (turn < 0) return null;
            ranks[turn]++;
            if (Turns[turn] == v.Folk || !TakesTurns(v) && ranks.Min() > Rank(v)) return level;
        }
    }

    /// <summary>How far the farmer has come on the way to that level, 0 to 1; 1 at the last rank.</summary>
    public static float ToNext(GameState s, Villager v)
    {
        if (LevelFor(s, v) is not { } to) return 1;
        // (From one turn to the next it's as many levels as it takes to go once round.)
        int from = Math.Max(0, to - EveryLevels * Turns.Count);
        float now = Math.Max(s.ShopLevel, s.Level + Math.Clamp(s.Xp / (float)Skills.XpToNext(s.Level), 0, 1));
        return Math.Clamp((now - from) / (to - from), 0, 1);
    }

    /// <summary>
    /// A world has been loaded, whose shops were counted up to this level: null in one from before they grew with the
    /// farmer. There they've at least what they always had, and as much as the farmer's level is worth.
    /// </summary>
    public static void Begin(GameState s, int? counted)
    {
        s.ShopLevel = Math.Max(0, counted ?? s.Level);
        if (counted == null)
        {
            var ranks = Turns.Select(_ => 1).ToArray();
            for (int level = EveryLevels; level <= s.Level && NextTurn(ranks) is >= 0 and var turn; level += EveryLevels) ranks[turn]++;
            foreach (var v in s.Everybody.Where(Has))
                v.Standing.Rank = Math.Clamp(TakesTurns(v) ? Math.Max(ranks[Array.IndexOf(Turns.ToArray(), v.Folk)], Rank(v)) : Rank(v), 2, MaxRank);
        }
        Follow(s);
    }

    // ───────────────────────── What they're called ─────────────────────────

    static readonly Dictionary<string, string[]> Titles = new()
    {
        ["tobiah"] = new[] { "Market Keeper", "Fair Dealer", "Market Master", "Grand Market Master", "Voice of the Market" },
        ["marigold"] = new[] { "Gardener", "Kitchen Gardener", "Head Gardener", "Prize Gardener", "Queen of Gardens" },
        ["hanne"] = new[] { "Baker", "Morning Baker", "Master Baker", "Court Baker", "Baker to the Crown" },
        ["brannock"] = new[] { "Butcher", "Smokehouse Butcher", "Master Butcher", "Hunt Provisioner", "Lord of the Long Table" },
        ["dorran"] = new[] { "Smith", "Ironsmith", "Goldsmith", "Diamond Smith", "Smith of Legends" },
        ["aldous"] = new[] { "Village Elder", "Keeper of Records", "Valley Chronicler", "High Elder", "Father of the Valley" },
        ["ysolde"] = new[] { "Retired Adventurer", "Sword Teacher", "Swordmistress", "Captain of the Watch", "Legend of the Crypts" },
        ["bruno"] = new[] { "Seed Seller", "Seed Collector", "Seed Master", "Keeper of Rare Seeds", "Grandfather of Harvests" },
        ["witch"] = new[] { "Witch of the Marsh", "Hedge Enchantress", "Mistress of Brews", "High Witch", "Grandmother of Magic" },
    };

    /// <summary>Things from the shops that do something: wound up, looked through, fished with.</summary>
    public const string MusicBox = "music_box", Telescope = "telescope", SilverRod = "silver_rod";

    static readonly string[] Better = { "", "", "Master ", "Renowned ", "Grand Master " };

    /// <summary>What somebody of this rank is called; <paramref name="plain"/> is what they're called to begin with.</summary>
    public static string TitleOf(Villager v, string plain) =>
        v.Folk != null && Titles.TryGetValue(v.Folk, out var own) ? Rank(v) == 1 ? plain : own[Rank(v) - 1] : Has(v) ? Better[Rank(v) - 1] + plain : plain;

    static readonly string[] Kinds = { "", "Busy ", "Fine ", "Grand ", "Royal " };

    /// <summary>What it says over the door: "Bakery", then "Busy Bakery", "Fine Bakery", and at last "Royal Bakery".</summary>
    public static string SignOf(Villager v) => SignOf(v, Rank(v));

    /// <summary>The same at any rank. Whoever has no shop has their title on a board instead.</summary>
    public static string SignOf(Villager v, int rank) => v.Folk is "aldous" or "ysolde" ? Titles[v.Folk][rank - 1]
        : Kinds[rank - 1] + (v.Folk == "bruno" ? "Seed Stand" : v.Folk == "witch" ? "Witch's Hut" : v.KeepsStand ? "Market Stand" : v.ShopName);

    /// <summary>What becomes of somebody without a shop when they get on: land is cheaper, or lessons go deeper.</summary>
    public const float LandARank = 0.04f, SwordARank = 0.5f;

    /// <summary>What their rank does for a farmer, besides what there is to buy; null at the first.</summary>
    public static string? Does(Villager v)
    {
        int up = Rank(v) - 1;
        if (up == 0) return null;
        return v.Folk switch
        {
            "aldous" => $"Land costs {MathF.Round(LandARank * up * 100)}% less.",
            "ysolde" => $"Your sword hits {(SwordARank * up).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)} harder.",
            "witch" => "There's a lot more on her shelves than at first.",
            "bruno" => CropDb.All.Count(c => c.Rank > 0 && c.Rank <= up + 1) is > 0 and var rare ? $"{rare} rare {(rare == 1 ? "seed" : "seeds")} in his drawer." : "All the seeds of the season, and sprinklers.",
            _ => $"Pays you {MathF.Round(PaysARank * up * 100)}% more than at first.",
        };
    }

    /// <summary>The news, in a line.</summary>
    public static string News(Villager v) => v.Folk switch
    {
        "aldous" => $"Aldous is {A(v.Title)} now. His land costs less.",
        "ysolde" => $"Ysolde is {A(v.Title)} now. Your sword hits harder for it.",
        "witch" => "Out in the marsh, Baba Yaga has new wares.",
        "bruno" => Rank(v) == 2 ? "Bruno has built on to his stand. All the season's seeds!" : "Bruno has built on to his stand. New wares!",
        "tobiah" => "Tobiah's market stand has grown. He pays more now.",
        _ => $"{v.Name}'s {v.ShopName.ToLowerInvariant()} has grown: it's a {SignOf(v)} now!",
    };

    static string A(string what) => (what.StartsWith("Keeper of the") || what.StartsWith("Father") || what.StartsWith("Captain") ? "the " : "aeiouAEIOU".Contains(what[0]) ? "an " : "a ") + what;

    /// <summary>What they say themselves, the day it's happened.</summary>
    public static string Proud(Villager v) => v.Folk switch
    {
        "tobiah" => "{laugh}Look at it! New boards, new roof, and the city's sending two carts now. They've heard how far you've come, neighbour. {happy}I can pay you more for it, too.",
        "marigold" => "{surprised}Did you see it from outside? {happy}There's a whole new bed! I watched you getting better and better at it over there, and I thought: well, then so can I.",
        "hanne" => "{happy}Come in, come in, look round! A new sign, new shelves, and something in the case I've never dared to bake before. {shy}Everything's a little cheaper today. To celebrate.",
        "brannock" => "Hm. Bigger, isn't it. {happy}Built the rail myself. Some cuts up there I never had before. {calm}You're getting on, so I'd better, too. A farmer like that wants feeding.",
        "dorran" => "{happy}Hear that? New anvil. Rings like a bell. {calm}You've come a long way with those old tools. Time there was something better for you on the rack. Have a look.",
        "aldous" => "{happy}They've voted me a new title, can you imagine? At my age. {calm}It comes with a better pen. And I may let land go for a little less now.",
        "ysolde" => "{laugh}They want me to teach half the valley now. {calm}Fine. You're still first in line. Watch my feet, not the blade.",
        "bruno" => "{happy}See the new boards? Built them myself, between customers. {wink}And there's a drawer at the back now with seeds you won't find anywhere else.",
        "witch" => "{laugh}Fu-fu-fu! The needle's been busy, little dove. The hut has grown another shelf. {wink}It didn't ask me first.",
        _ => $"{{happy}}You've come on just the right day! We've opened again today, bigger than ever. {{calm}}A {SignOf(v)}, imagine! And everything's a little cheaper today.",
    };

    // ───────────────────────── What they sell ─────────────────────────

    static readonly Dictionary<VillagerRole, Offer[]> Goods = new()
    {
        [VillagerRole.Baker] = new Offer[]
        {
            new("croissant", 2, 240), new("walnut_torte", 3, 760, 3), new("rose_cake", 4, 1450, 2), new("crown_cake", 5, 3600, 1),
        },
        [VillagerRole.Smith] = new Offer[]
        {
            new("copper_scythe", 2), new("bronze_bar", 2), new("iron_axe", 2, 620), new("iron_pickaxe", 2, 620), new("iron_hoe", 2, 560), new("iron_can", 2, 560), new("iron_scythe", 2, 560), new("iron_sword", 2, 780),
            new("silver_bar", 3), new("gold_bar", 3), new("silver_sword", 3, 1200), new("gold_axe", 3, 2200, 1), new("gold_pickaxe", 3, 2200, 1), new("gold_hoe", 3, 1900, 1), new("gold_can", 3, 1900, 1), new("gold_scythe", 3, 1900, 1), new("gold_sword", 3, 2600, 1),
            new("ruby_sword", 4, 5200, 1), new("diamond_axe", 4, 6400, 1), new("diamond_pickaxe", 4, 6800, 1), new("diamond_hoe", 4, 5800, 1), new("diamond_can", 4, 5800, 1), new("diamond_scythe", 4, 5800, 1),
            new("mithril_bar", 5, 3800, 2), new("diamond_sword", 5, 9800, 1), new("mithril_axe", 5, 14500, 1), new("mithril_pickaxe", 5, 15500, 1), new("mithril_sword", 5, 21000, 1),
        },
        [VillagerRole.Butcher] = new Offer[]
        {
            new("steak", 2), new("boar_sausage", 2, 290), new("smoked_ham", 3, 860, 3), new("hunters_platter", 4, 1600, 2), new("long_roast", 5, 3800, 1),
        },
        [VillagerRole.Florist] = new Offer[]
        {
            new("planter", 2, 90), new("hedge", 2, 20), new("garden_bench", 2, 120), new("rose_bouquet", 3, 520, 4), new("orchid_pot", 4, 1300, 2), new("moon_lily", 5, 3400, 1),
        },
        [VillagerRole.Fisher] = new Offer[]
        {
            new(Bait.DriedFish, 2), new("fish_soup", 2), new(Bait.Rack, 2, 320), new(Bait.SilverLure, 3, 190), new("aquarium", 4, 1700, 1), new("silver_rod", 5, 4200, 1),
        },
        [VillagerRole.Trader] = new Offer[]
        {
            new("candelabra", 2, 420), new("gem_lamp", 2, 460), new("keg", 2, 380), new("silver_ring", 3, 1050, 2), new("music_box", 3, 1100, 1),
            new("telescope", 4, 1900, 1), new("ruby_amulet", 4, 2700, 1), new("star_globe", 5, 4200, 1), new("diamond_ring", 5, 5800, 1),
        },
        // (Marigold sells what's ripe, and nothing else.)
        [VillagerRole.Seeds] = new Offer[]
        {
            new("honey", 2, 170, 4), new("harvest_basket", 3, 950, 3), new("giant_pumpkin", 4, 1900, 1), new("golden_pear", 5, 3000, 1),
        },
    };

    /// <summary>
    /// What a shop that has only just begun doesn't have yet, of all the everyday things in its trade: they come with the
    /// second rank, together with its first finer ones.
    /// </summary>
    static readonly Dictionary<VillagerRole, string[]> NotYet = new()
    {
        [VillagerRole.Baker] = new[] { "cookies", "flour", "sugar", "beer" },
        [VillagerRole.Smith] = new[] { "iron_bar", "copper_sword", "copper_hoe", "copper_can", "lamp_post" },
        [VillagerRole.Butcher] = new[] { "venison", "boar_meat", "roast_meat", "salami" },
        [VillagerRole.Seeds] = new[] { "pumpkin", "beet", "mint" },
        [VillagerRole.Florist] = new[] { "rug" },
        [VillagerRole.Fisher] = new[] { "torch" },
        [VillagerRole.Trader] = new[] { "bookshelf", "guitar", "floor_lamp", "painting", "crystal" },
    };
    static readonly string[] BrunoNotYet = { "sprinkler", "iron_sprinkler", "hot_cocoa" };

    static string[] NotYetAt(Villager v) => v.Folk == "bruno" ? BrunoNotYet : NotYet.GetValueOrDefault(v.Role) ?? Array.Empty<string>();

    /// <summary>Whether somebody's shop has only just begun, and does without this for now.</summary>
    public static bool Without(Villager v, string id) => Rank(v) == 1 && Array.IndexOf(NotYetAt(v), id) >= 0;

    /// <summary>What Bruno has at his stand from each rank on, besides the season's seeds.</summary>
    static readonly Offer[] BrunoHas =
    {
        new("rain_barrel", 2, 260), new("bee_house", 2, 380), new("bone_lantern", 3, 240),
    };

    /// <summary>Everything a trade has to offer one day, best last.</summary>
    public static IEnumerable<Offer> OffersOf(Villager v) => v.Folk == "bruno" ? BrunoHas : Goods.GetValueOrDefault(v.Role) ?? Array.Empty<Offer>();

    public static IEnumerable<Offer> AllOffers => Goods.Values.SelectMany(o => o).Concat(BrunoHas);

    /// <summary>What their rank has brought them so far.</summary>
    public static IEnumerable<Offer> Now(Villager v) => OffersOf(v).Where(o => o.Rank <= Rank(v));

    /// <summary>The things a rank brings, the finest first.</summary>
    public static IEnumerable<string> Brings(Villager v, int rank)
    {
        var ids = OffersOf(v).Where(o => o.Rank == rank).OrderByDescending(o => o.Price > 0 ? o.Price : VillagerDb.PriceOf(ItemDb.Get(o.Id))).Select(o => o.Id);
        if (v.Folk == "bruno") ids = CropDb.All.Where(c => c.Rank == rank).Select(c => c.SeedId).Concat(ids);
        return (rank == 2 ? ids.Concat(NotYetAt(v)) : ids).Where(ItemDb.Exists);
    }

    /// <summary>What there is to look forward to: the things the next rank brings.</summary>
    public static IEnumerable<string> Coming(Villager v) => Brings(v, Rank(v) + 1);

    /// <summary>And what else it brings, in two or three words, where that isn't goods.</summary>
    public static string Promise(Villager v) => v.Folk switch
    {
        "tobiah" => Rank(v) == 1 ? "He'll know what the city wants" : "Even better prices",
        "witch" => "Another shelf of wares",
        "aldous" => "Cheaper land",
        "ysolde" => "A harder hit",
        _ => "More seeds",
    };

    /// <summary>Something came in with the rank they've just got: it's new for a few days.</summary>
    public static bool IsNew(Villager v, string id, int day) => v.Standing.GrewOn >= 0 && day - v.Standing.GrewOn is >= 0 and < 4
        && Brings(v, Rank(v)).Contains(id);

    public static Offer? OfferOf(Villager v, string id) => OffersOf(v).FirstOrDefault(o => o.Id == id);

    /// <summary>The pride of a shop: what stands under glass in it, from the third rank on.</summary>
    public static string? Pride(VillagerRole role, int rank) => rank < 3 ? null
        : Goods.GetValueOrDefault(role)?.Where(o => o.Rank == rank).OrderByDescending(o => o.Price).FirstOrDefault()?.Id;

    /// <summary>How many of something they have in a day, or any number.</summary>
    public static int InADay(Villager v, string id) => OfferOf(v, id) is { ADay: > 0 } o ? o.ADay + Math.Max(0, Rank(v) - o.Rank) / 2 : int.MaxValue;

    // ───────────────────────── What the market wants ─────────────────────────

    /// <summary>How much more Tobiah pays for what's asked for that day, by his rank.</summary>
    public static float WantedPays(Villager v) => !v.KeepsStand ? 0 : Rank(v) switch { 1 => 0, 2 => 0.25f, 3 => 0.35f, 4 => 0.45f, _ => 0.6f };

    /// <summary>What the city asks Tobiah for today: one thing or two that a farm has in this season, and no shop.</summary>
    public static IReadOnlyList<string> Wanted(Villager v, Season season, int day)
    {
        if (!v.KeepsStand || Rank(v) < 2) return Array.Empty<string>();
        var rng = new Random(Seeds.Mix(v.Id + 7, day, 4711));
        var pool = CropDb.Usual.Where(c => c.GrowsIn(season) && c.Id != "tobacco").Select(c => c.Id).Concat(new[] { "egg", "milk", "wool" }).ToList();
        return pool.OrderBy(_ => rng.Next()).Take(Rank(v) >= 4 ? 2 : 1).ToList();
    }

    // ───────────────────────── Rare things ─────────────────────────

    /// <summary>How rare something is: by the rank it takes to sell it, or else by what it's worth.</summary>
    public static Rarity RarityOf(ItemDef d)
    {
        if (ItemDb.IsUnique(d.Id)) return Rarity.Legendary;
        if (Wares.TryGetValue(d.Id, out var own)) return own;
        int worth = d.Kind is ItemKind.Clothing ? d.BuyPrice / 2 : d.SellPrice;
        return worth >= 1500 ? Rarity.Legendary : worth >= 700 ? Rarity.Precious : worth >= 300 ? Rarity.Rare : worth >= 150 ? Rarity.Fine : Rarity.Common;
    }

    static readonly Dictionary<string, Rarity> Wares = new()
    {
        ["croissant"] = Rarity.Fine, ["walnut_torte"] = Rarity.Rare, ["rose_cake"] = Rarity.Precious, ["crown_cake"] = Rarity.Legendary,
        ["boar_sausage"] = Rarity.Fine, ["smoked_ham"] = Rarity.Rare, ["hunters_platter"] = Rarity.Precious, ["long_roast"] = Rarity.Legendary,
        ["rose_bouquet"] = Rarity.Rare, ["orchid_pot"] = Rarity.Precious, ["moon_lily"] = Rarity.Legendary,
        [Bait.SilverLure] = Rarity.Rare, ["aquarium"] = Rarity.Precious, ["silver_rod"] = Rarity.Legendary,
        ["music_box"] = Rarity.Rare, ["telescope"] = Rarity.Precious, ["star_globe"] = Rarity.Legendary,
        ["harvest_basket"] = Rarity.Rare, ["giant_pumpkin"] = Rarity.Precious, ["golden_pear"] = Rarity.Legendary,
        ["starmelon"] = Rarity.Rare, ["starmelon_seeds"] = Rarity.Rare, ["emberfruit"] = Rarity.Legendary, ["emberfruit_seeds"] = Rarity.Legendary,
    };

    /// <summary>The things only a shop that has come far makes, in order.</summary>
    public static IEnumerable<string> OwnWares => Wares.Keys;

    // ───────────────────────── Treats ─────────────────────────

    /// <summary>Food so good that it does something for a while: a boost, for some minutes of the day.</summary>
    public static readonly PotionDef[] Treats =
    {
        new("walnut_torte", new[] { (Boost.XpGain, 0.15f) }, 240, "Learn a little faster for four hours."),
        new("rose_cake", new[] { (Boost.Friendship, 1f), (Boost.Discount, 0.05f) }, 480, "Everybody likes you a little better for eight hours."),
        new("crown_cake", new[] { (Boost.MoveSpeed, 0.15f), (Boost.XpGain, 0.25f), (Boost.EnergySaver, 0.25f) }, 720, "Faster, brighter and hardly ever tired for twelve hours."),
        new("smoked_ham", new[] { (Boost.EnergySaver, 0.15f) }, 240, "Work tires you less for four hours."),
        new("hunters_platter", new[] { (Boost.MeleeDamage, 2f) }, 360, "Hit harder for six hours."),
        new("long_roast", new[] { (Boost.MeleeDamage, 3f), (Boost.Armor, 0.15f), (Boost.HealthRegen, 1f) }, 720, "Strong as an ox for twelve hours."),
        new("harvest_basket", new[] { (Boost.ForageYield, 0.25f), (Boost.CropYield, 0.1f) }, 480, "Find and harvest more for eight hours."),
        new("golden_pear", new[] { (Boost.CropYield, 0.25f), (Boost.LootLuck, 0.2f) }, 720, "Fuller harvests and better luck for twelve hours."),
        new("emberfruit", new[] { (Boost.FireWard, 0.3f), (Boost.SpellPower, 2f) }, 360, "Fire hardly hurts you and your spells burn brighter for six hours."),
    };

    public static PotionDef? Treat(string? id) => id == null ? null : Array.Find(Treats, t => t.Id == id);

    // ───────────────────────── The things themselves ─────────────────────────

    internal static void AddItems(Action<ItemDef> add)
    {
        void Food(string id, string name, int sell, int energy, string desc) => add(new ItemDef(id, name, ItemKind.Food, sell, 0, ToolType.None, null, energy,
            $"{desc} Restores {energy} energy and {ItemDef.HeartsFor(energy)} hearts." + (Treat(id) is { } t ? " " + t.Effect : "")));
        void Thing(string id, string name, int sell, PlaceInfo place, string desc) =>
            add(new ItemDef(id, name, ItemKind.Placeable, sell, 0, ToolType.None, null, 0, desc) { Place = place });

        Food("croissant", "Croissant", 110, 45, "Forty-eight layers of butter and air.");
        Food("walnut_torte", "Walnut Torte", 340, 110, "Dark, nutty, and sliced very thin on purpose.");
        Food("rose_cake", "Rose Cake", 620, 150, "Every petal is sugar. It takes a whole night.");
        Food("crown_cake", "Midsummer Crown", 1500, 400, "Five tiers, gold leaf and candied cherries. Baked for kings, once.");
        Food("boar_sausage", "Boar Sausage", 130, 60, "Coarse, peppery and smoked over beech.");
        Food("smoked_ham", "Smoked Ham", 380, 120, "Hung for a year in the chimney.");
        Food("hunters_platter", "Hunter's Platter", 700, 180, "Venison, duck, boar and pickles on an oak board.");
        Food("long_roast", "Long Table Roast", 1600, 400, "Made to feed a hunting party. Or one farmer.");
        Food("harvest_basket", "Harvest Basket", 420, 160, "The best of everything in the garden, with a cloth over it.");
        Food("golden_pear", "Golden Pear", 1300, 300, "One tree, one pear a day. It tastes of honey and sunlight.");

        add(new ItemDef("rose_bouquet", "Rose Bouquet", ItemKind.Forage, 220, 0, ToolType.None, null, 0, "A dozen red roses tied with a ribbon. There's nobody who doesn't like them."));
        add(new ItemDef(Bait.SilverLure, "Silver Lure", ItemKind.Resource, 60, 0, ToolType.None, null, 0,
            "A little silver fish with a hook in it. The very best bait: bites come much sooner, and the rarest fish come up. Used up with a cast."));
        add(new ItemDef("silver_rod", "Silver Rod", ItemKind.Tool, 900, 0, ToolType.FishingRod, null, 0,
            "Light, springy and quite unbreakable. Fish bite sooner, and they're easier to hold.") { Tier = 3 });

        Thing("orchid_pot", "Orchid", 500, new PlaceInfo(true) { Low = true, Decor = true }, "White, with a purple throat. It flowers all year if you don't fuss.");
        Thing("moon_lily", "Moon Lily", 1400, new PlaceInfo(true, 90) { Decor = true }, "It opens at dusk and shines like a small moon. Monsters keep out of its light.");
        Thing("aquarium", "Aquarium", 650, new PlaceInfo(true, 60, PlaceWhere.Indoors) { Decor = true }, "Three small fish and a castle. They come when you tap the glass.");
        Thing("music_box", "Music Box", 420, new PlaceInfo(true, 0, PlaceWhere.Indoors) { Low = true, Decor = true }, "Wind it with E, and a tiny dancer turns to a tune from over the mountains.");
        Thing("telescope", "Telescope", 720, new PlaceInfo(true, 0, PlaceWhere.Outdoors) { Decor = true }, "Brass on three legs. Look through it with E: tomorrow's weather is on its way already.");
        Thing("star_globe", "Star Globe", 1700, new PlaceInfo(true, 110) { Decor = true }, "The whole night sky under glass, turning slowly. Monsters keep out of its light.");
        Thing("giant_pumpkin", "Giant Pumpkin", 800, new PlaceInfo(true) { Decor = true }, "It took two people and a wheelbarrow to get it here. Too fine to eat.");
    }
}
