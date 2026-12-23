using System.Text.Json.Serialization;

namespace Highmeadow.Core;

/// <summary>How hard something is to come by.</summary>
public enum Rarity { Common, Fine, Rare, Precious, Legendary }

/// <summary>How far somebody has come in what they do. It's the world's: every farmer playing in it helps along.</summary>
public sealed class Standing
{
    /// <summary>1 to <see cref="ShopGrowth.MaxRank"/>.</summary>
    public int Rank { get; set; } = 1;
    public int Points { get; set; }
    /// <summary>The morning they came up to this rank (<see cref="GameClock.TotalDays"/>): their shop opens again, bigger. -1 if they never have.</summary>
    public int GrewOn { get; set; } = -1;
    /// <summary>The day the last deal counted on, and how much has counted that day.</summary>
    public int Day { get; set; } = -1;
    public int Today { get; set; }
    /// <summary>Worlds from before this get something for what was done in them already.</summary>
    public bool Begun { get; set; }
}

/// <summary>Something a shop has from a rank on: what it asks for it (0: what it always costs), and how many there are in a day (0: any number).</summary>
public sealed record Offer(string Id, int Rank, int Price = 0, int ADay = 0);

/// <summary>
/// The villagers get on in the world. Everybody who has a trade works their way up from the first to the fifth rank, by
/// the trade the farmers bring, by the quests done for them, and a little by themselves. With every rank their shop has
/// better, rarer and dearer goods, pays more, and looks the part; and they've a finer title.
/// </summary>
public static class ShopGrowth
{
    public const int MaxRank = 5;

    /// <summary>The points each rank begins at.</summary>
    static readonly int[] Needed = { 0, 0, 120, 400, 900, 1700 };

    /// <summary>Points for every so many gold that change hands, at most so many a day; for a quest; and for every day that goes by.</summary>
    public const int GoldAPoint = 20, DealsADay = 60, ForQuest = 60, ForPresent = 4, ForStory = 25, ADay = 3;

    /// <summary>How much more a shop pays with every rank, and how much less it asks on the day it opens again.</summary>
    public const float PaysARank = 0.04f, OpeningOff = 0.1f;

    /// <summary>Whether somebody has a trade to get on in.</summary>
    public static bool Has(Villager v) => !v.Passing && (v.KeepsShop || v.KeepsStand || v.Folk != null);

    public static int Rank(Villager v) => Math.Clamp(v.Standing.Rank, 1, MaxRank);

    /// <summary>How far it is to the next rank, 0 to 1; 1 at the last.</summary>
    public static float ToNext(Villager v)
    {
        int r = Rank(v);
        return r >= MaxRank ? 1 : Math.Clamp((v.Standing.Points - Needed[r]) / (float)(Needed[r + 1] - Needed[r]), 0, 1);
    }

    /// <summary>They've earned the next rank, and it comes in the morning.</summary>
    public static bool Growing(Villager v) => Rank(v) < MaxRank && v.Standing.Points >= Needed[Rank(v) + 1];

    /// <summary>Their shop opened again this morning, bigger than it was.</summary>
    public static bool OpensAgain(Villager v, int day) => v.Standing.GrewOn >= 0 && v.Standing.GrewOn == day;

    // ───────────────────────── Getting on ─────────────────────────

    /// <summary>Counts something done for somebody's trade. (Playing together, a friend's game tells the host's: see <see cref="Fx.Trade"/>.)</summary>
    public static void Add(Villager v, int points, List<GameEvent>? ev)
    {
        if (points <= 0 || !Has(v)) return;
        v.Standing.Points = Math.Min(Needed[MaxRank] * 2, v.Standing.Points + points);
        ev?.Add(new(Fx.Trade, 0, 0, ItemId: v.BondKey, Amount: points));
    }

    /// <summary>Gold went over the counter, one way or the other. Returns what it counts for.</summary>
    internal static int Deal(GameState s, Villager v, int gold, List<GameEvent>? ev)
    {
        if (gold <= 0 || !Has(v)) return 0;
        var st = v.Standing;
        if (st.Day != s.Clock.TotalDays) (st.Day, st.Today) = (s.Clock.TotalDays, 0);
        int points = Math.Min(DealsADay - st.Today, Math.Max(1, gold / GoldAPoint));
        st.Today += Math.Max(0, points);
        Add(v, points, ev);
        return Math.Max(0, points);
    }

    /// <summary>Overnight, in the world's own game: the days bring customers, and whoever has earned a rank comes up one. Returns who did.</summary>
    public static List<Villager> Night(GameState s)
    {
        var grown = new List<Villager>();
        foreach (var v in s.Everybody)
        {
            if (!Has(v)) continue;
            Add(v, ADay, null);
            if (!Growing(v)) continue;
            v.Standing.Rank = Rank(v) + 1;
            v.Standing.GrewOn = s.Clock.TotalDays;
            grown.Add(v);
        }
        return grown;
    }

    /// <summary>In a world from before there were ranks, what's been done in it already counts, and so do its days.</summary>
    public static void Begin(GameState s)
    {
        foreach (var v in s.Everybody)
        {
            if (v.Standing.Begun) continue;
            v.Standing.Begun = true;
            if (!Has(v)) continue;
            v.Standing.Points += s.Clock.TotalDays * ADay + v.Bond.QuestsDone.Count * ForQuest + v.Bond.Scenes.Count * ForStory + v.Friendship;
        }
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
            "witch" => "There's more on her shelves than at first.",
            "bruno" => $"{CropDb.All.Count(c => c.Rank > 0 && c.Rank <= up + 1)} rare {(up < 4 ? "seed" : "seeds")} in his drawer.",
            _ => $"Pays you {MathF.Round(PaysARank * up * 100)}% more than at first.",
        };
    }

    /// <summary>The news of the morning, in a line.</summary>
    public static string News(Villager v) => v.Folk switch
    {
        "aldous" => $"Aldous is {A(v.Title)} now. His land costs less.",
        "ysolde" => $"Ysolde is {A(v.Title)} now. Your sword hits harder for it.",
        "witch" => "Out in the marsh, Baba Yaga has new wares.",
        "bruno" => "Bruno has built on to his stand. New seeds!",
        "tobiah" => "Tobiah's market stand has grown. He pays more now.",
        _ => $"{v.Name}'s {v.ShopName.ToLowerInvariant()} has grown overnight: a {SignOf(v)}!",
    };

    static string A(string what) => (what.StartsWith("Keeper of the") || what.StartsWith("Father") || what.StartsWith("Captain") ? "the " : "aeiouAEIOU".Contains(what[0]) ? "an " : "a ") + what;

    /// <summary>What they say themselves, the day it's happened.</summary>
    public static string Proud(Villager v) => v.Folk switch
    {
        "tobiah" => "{laugh}Look at it! New boards, new roof, and the city's sending two carts now. That's your doing, neighbour. {happy}I can pay you more for it, too.",
        "marigold" => "{surprised}Did you see it from outside? {happy}I dug till dark, and there's a whole new bed! And it's all from people like you buying my carrots.",
        "hanne" => "{happy}Come in, come in, look round! A new sign, new shelves, and something in the case I've never dared to bake before. {shy}Everything's a little cheaper today. To celebrate.",
        "brannock" => "Hm. Bigger, isn't it. {happy}Built the rail myself. Some cuts up there that nobody in the valley's ever sold. {calm}Your doing, in part. I don't forget that.",
        "dorran" => "{happy}Hear that? New anvil. Rings like a bell. {calm}With an anvil like that a man can make things he only used to dream of. Have a look at the rack.",
        "aldous" => "{happy}They've voted me a new title, can you imagine? At my age. {calm}It comes with a better pen. And I may let land go for a little less now.",
        "ysolde" => "{laugh}They want me to teach half the valley now. {calm}Fine. You're still first in line. Watch my feet, not the blade.",
        "bruno" => "{happy}See the new boards? Built them myself, between customers. {wink}And there's a drawer at the back now with seeds you won't find anywhere else.",
        "witch" => "{laugh}Fu-fu-fu! The needle's been busy, little dove. The hut has grown another shelf. {wink}It didn't ask me first.",
        _ => $"{{happy}}You've come on just the right day! We've opened again this morning, bigger than ever. {{calm}}A {SignOf(v)}, imagine! And everything's a little cheaper today.",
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

    /// <summary>The first few things the next rank brings.</summary>
    public static IEnumerable<Offer> Next(Villager v) => OffersOf(v).Where(o => o.Rank == Rank(v) + 1);

    /// <summary>What there is to look forward to: the things the next rank brings, the finest first.</summary>
    public static IEnumerable<string> Coming(Villager v)
    {
        var ids = Next(v).OrderByDescending(o => o.Price > 0 ? o.Price : VillagerDb.PriceOf(ItemDb.Get(o.Id))).Select(o => o.Id);
        return v.Folk == "bruno" ? CropDb.All.Where(c => c.Rank == Rank(v) + 1).Select(c => c.SeedId).Concat(ids) : ids;
    }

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
        && (OfferOf(v, id)?.Rank == Rank(v) || v.Folk == "bruno" && ItemDb.Exists(id) && ItemDb.Get(id).CropId is { } c && CropDb.Get(c).Rank == Rank(v));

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
