namespace Highmeadow.Core;

/// <summary>
/// What a villager does for a living, which decides what they sell and what they buy. The butcher, the seed
/// seller and the market buyer live only in the home village.
/// </summary>
public enum VillagerRole { Neighbor, Elder, Baker, Smith, Florist, Fisher, Trader, Butcher, Seeds, Buyer }

/// <summary>Someone living in one of the valley's villages or cottages.</summary>
public sealed class Villager
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int LookSeed { get; set; }
    public int HomeId { get; set; }
    public string Village { get; set; } = "";
    public VillagerRole Role { get; set; }

    /// <summary>How things stand between them and the farmer. (Playing together, everybody has their own: see <see cref="SaveData.Bonds"/>.)</summary>
    public Bond Bond { get; set; } = new();

    /// <summary>How far they've come in their trade (see <see cref="ShopGrowth"/>).</summary>
    public Standing Standing { get; set; } = new();

    /// <summary>Friendship points: 10 make a heart, 100 is the most.</summary>
    public int Friendship { get => Bond.Friendship; set => Bond.Friendship = value; }
    public bool TalkedToday { get => Bond.TalkedToday; set => Bond.TalkedToday = value; }
    public bool GiftToday { get => Bond.GiftToday; set => Bond.GiftToday = value; }

    /// <summary>What a farmer's friendships are filed under: the home village's people by who they are, others by number.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string BondKey => Folk ?? "v" + Id;

    /// <summary>How high their voice is, as a pitch step for the babble while they talk.</summary>
    public float Voice { get; set; }

    /// <summary>One of the home village's own people (a key of <see cref="VillagerDb.Folk"/>), or null.</summary>
    public string? Folk { get; set; }

    public int Hearts => Math.Min(10, Friendship / 10);

    /// <summary>Somebody passing through (see <see cref="VillagerDb.Traveller"/>), not one of the valley's own people.</summary>
    public bool Passing => Id >= VillagerDb.TravellerIds;

    public string Title => Passing ? "Traveller" : ShopGrowth.TitleOf(this, VillagerDb.FolkOf(this)?.Title ?? Trade);

    string Trade => Role switch
    {
        VillagerRole.Elder => "Village Elder",
        VillagerRole.Butcher => "Butcher",
        VillagerRole.Seeds => "Gardener",
        VillagerRole.Buyer => "Market Keeper",
        VillagerRole.Baker => "Baker",
        VillagerRole.Smith => "Smith",
        VillagerRole.Florist => "Florist",
        VillagerRole.Fisher => "Fisher",
        VillagerRole.Trader => "Trader",
        _ => "Neighbour",
    };

    public bool Sells => VillagerDb.Stock(this, Season.Spring).Count > 0;

    /// <summary>Keeps a shop at home: a bakery, smithy, flower shop, tackle shop, general store, butcher's or garden shop.</summary>
    public bool KeepsShop => Role is VillagerRole.Baker or VillagerRole.Smith or VillagerRole.Florist or VillagerRole.Fisher or VillagerRole.Trader
        or VillagerRole.Butcher or VillagerRole.Seeds;

    /// <summary>Sits at the market stand in the home village and buys what the farm makes.</summary>
    public bool KeepsStand => Role == VillagerRole.Buyer;

    /// <summary>"Bakery", "Smithy" and so on: what their shop is called.</summary>
    public string ShopName => Role switch
    {
        VillagerRole.Baker => "Bakery",
        VillagerRole.Smith => "Smithy",
        VillagerRole.Florist => "Flower Shop",
        VillagerRole.Fisher => "Tackle Shop",
        VillagerRole.Trader => "General Store",
        VillagerRole.Butcher => "Butcher's",
        VillagerRole.Seeds => "Garden Shop",
        VillagerRole.Buyer => "Market Stand",
        _ => "",
    };
    public bool Buys => Role is not (VillagerRole.Neighbor or VillagerRole.Elder or VillagerRole.Seeds);
}

public static partial class VillagerDb
{
    static readonly string[] Names =
    {
        "Agna", "Bertil", "Cora", "Dagny", "Edvin", "Frida", "Gunnar", "Hedda", "Ilka", "Jorun", "Kasimir", "Liesl",
        "Magnus", "Nils", "Oda", "Petra", "Quill", "Ragna", "Sigrid", "Tobin", "Ulla", "Vidar", "Wenna", "Ylva",
        "Alois", "Brina", "Corwin", "Dorit", "Elsa", "Fenna", "Greta", "Hamish", "Ivo", "Jutta", "Kjell", "Lotte",
        "Mira", "Norbert", "Ottilie", "Pim", "Rosalind", "Stellan", "Tilda", "Ueli", "Valborg", "Wim", "Xaver", "Zenzi",
        "Annelie", "Birger", "Clemens", "Dalia", "Emmerich", "Flora", "Gisela", "Harald", "Ingrid", "Jasper",
    };

    static readonly VillagerRole[] TownRoles =
        { VillagerRole.Baker, VillagerRole.Smith, VillagerRole.Florist, VillagerRole.Fisher, VillagerRole.Trader, VillagerRole.Neighbor, VillagerRole.Neighbor };

    /// <summary>One villager for each house in the valley. The first house of each village is the elder's.</summary>
    public static List<Villager> Create(World w, int seed)
    {
        var rng = new Random(Seeds.Mix(seed, 31, 977));
        var list = new List<Villager>();
        var names = Names.OrderBy(_ => rng.Next()).ToList();
        foreach (var site in w.Layout.Villages)
        {
            if (site.Home) list.AddRange(HomeFolk(site, list.Count + 1));
            else AddVillage(list, site, rng, () => names.Count > 0 ? names[list.Count % names.Count] : "Villager", list.Count + 1);
        }
        return list;
    }

    /// <summary>
    /// Villagers for villages that grew with the valley. Each village draws from its own seed, and
    /// takes names nobody has yet while there are any left.
    /// </summary>
    public static List<Villager> ForNewVillages(IEnumerable<VillageSite> sites, int seed, IReadOnlyCollection<Villager> existing)
    {
        var list = new List<Villager>();
        var taken = new HashSet<string>(existing.Select(v => v.Name));
        int nextId = existing.Count == 0 ? 1 : existing.Max(v => v.Id) + 1;
        foreach (var site in sites)
        {
            if (site.Home)
            {
                var folk = HomeFolk(site, nextId);
                list.AddRange(folk);
                nextId += folk.Count;
                continue;
            }
            var rng = new Random(Seeds.Mix(seed, site.X, 977));
            var free = Names.Where(n => !taken.Contains(n)).OrderBy(_ => rng.Next()).ToList();
            if (free.Count == 0) free = Names.OrderBy(_ => rng.Next()).ToList();
            int i = 0;
            AddVillage(list, site, rng, () =>
            {
                string name = free[i++ % free.Count];
                taken.Add(name);
                return name;
            }, nextId);
            nextId += site.Houses.Count;
        }
        return list;
    }

    static void AddVillage(List<Villager> list, VillageSite site, Random rng, Func<string> name, int firstId)
    {
        bool town = site.Houses.Count >= 2;
        var roles = TownRoles.OrderBy(_ => rng.Next()).ToList();
        roles.Remove(VillagerRole.Baker);
        roles.Insert(0, VillagerRole.Baker); // every town has its bakery
        for (int i = 0; i < site.Houses.Count; i++)
        {
            var role = town
                ? (i == 0 ? VillagerRole.Elder : roles[(i - 1) % roles.Count])
                : new[] { VillagerRole.Fisher, VillagerRole.Trader, VillagerRole.Florist, VillagerRole.Neighbor }[rng.Next(4)];
            list.Add(new Villager
            {
                Id = firstId + i,
                Name = name(),
                LookSeed = rng.Next(),
                HomeId = site.Houses[i],
                Village = site.Name,
                Role = role,
                Voice = (float)(rng.NextDouble() * 0.6 - 0.25),
            });
        }
    }

    /// <summary>Ids from here on are people passing through.</summary>
    public const int TravellerIds = 1_000_000;

    static readonly string[] TravellerLines =
    {
        "Only passing through! I'm from {village}. We don't have shops like these at home.",
        "I walked over from {village} this morning. My feet have opinions about it.",
        "My cousin in {village} swore by the bakery here. My cousin was right, for once.",
        "Is it always this quiet? In {village} there's a rooster who never stops.",
        "I came for one thing. I've forgotten which, so I'm looking at everything.",
        "Have you been to {village}? Follow the road and ask for {name}. Everybody knows me.",
        "I'll be off before dark. I don't care for what comes out on the road at night.",
        "You're the farmer? They talk about you as far as {village}. Nice things, mostly.",
        "One more shop and then I really must go. I said that three shops ago.",
        "Somebody told me about the view from the pass. Nobody told me about the climb.",
    };

    /// <summary>
    /// Somebody passing through, met in a shop or in the street: from one of these villages, with a name
    /// nobody else has. They aren't kept with the valley's people.
    /// </summary>
    public static Villager Traveller(Random rng, IReadOnlyList<string> villages, IReadOnlySet<string> taken)
    {
        var free = Names.Where(n => !taken.Contains(n)).ToList();
        if (free.Count == 0) free = Names.ToList();
        return new Villager
        {
            Id = TravellerIds + rng.Next(1_000_000),
            Name = free[rng.Next(free.Count)],
            LookSeed = rng.Next(),
            Village = villages.Count > 0 ? villages[rng.Next(villages.Count)] : "Farwell",
            Role = VillagerRole.Neighbor,
            Voice = (float)(rng.NextDouble() * 0.6 - 0.25),
        };
    }

    /// <summary>Shops open at 8 in the morning and close at 5 in the afternoon.</summary>
    public const int ShopOpens = 8 * 60, ShopCloses = 17 * 60;
    public static bool ShopOpen(int minutes) => minutes >= ShopOpens && minutes < ShopCloses;

    /// <summary>Tobiah sits at the market stand from 6 in the morning till 7 in the evening.</summary>
    public const int StandOpens = 6 * 60, StandCloses = 19 * 60;
    public static bool StandOpen(int minutes) => minutes >= StandOpens && minutes < StandCloses;

    /// <summary>When a villager is at work: shop hours, or the stand's hours for Tobiah.</summary>
    public static bool AtWork(Villager v, int minutes) => v.KeepsStand ? StandOpen(minutes) : v.KeepsShop && ShopOpen(minutes);

    /// <summary>What a bakery always has, and what it might bake on a given day (seasonal bakes only in their season).</summary>
    static readonly string[] BakeryStaples = { "bread", "sweet_bun", "cookies", "flour", "sugar", "beer" };
    static readonly (string Id, Season? Only)[] BakeryBakes =
    {
        ("berry_tart", null), ("honey_cake", null), ("pancakes", null), ("syrup_waffle", null), ("berry_strudel", null),
        ("blueberry_muffin", Season.Summer), ("strawberry_cake", Season.Spring), ("pumpkin_pie", Season.Fall), ("meat_pie", null),
        ("pizza", null), ("sandwich", null), ("porridge", Season.Winter), ("hot_cocoa", Season.Winter), ("fisher_pie", null),
        ("toffee", null), ("candied_hazelnuts", Season.Fall), ("snow_cream", Season.Winter), ("panna_cotta", null),
    };

    /// <summary>Today's bakes at a bakery: four of them, different from day to day and from bakery to bakery.</summary>
    /// <remarks>One more with every rank the baker has come up; and in a bakery that has only just begun there are only two, the cheapest of them.</remarks>
    public static IEnumerable<string> TodaysBakes(Villager v, Season season, int day)
    {
        var rng = new Random(Seeds.Mix(v.Id, day, 6262));
        int rank = ShopGrowth.Rank(v);
        var bakes = BakeryBakes.Where(b => b.Only == null || b.Only == season).Select(b => b.Id).OrderBy(_ => rng.Next()).Take(Math.Max(5, 3 + rank));
        return rank > 1 ? bakes : bakes.OrderBy(id => PriceOf(ItemDb.Get(id))).Take(2);
    }

    /// <summary>Everything to eat that ever comes out of a baker's oven.</summary>
    public static IEnumerable<string> Bakes(Villager v) => BakeryStaples.Concat(BakeryBakes.Select(b => b.Id)).Concat(ShopGrowth.OffersOf(v).Select(o => o.Id))
        .Where(id => id != "beer" && ItemDb.Exists(id) && ItemDb.Get(id).Kind == ItemKind.Food).Distinct();

    /// <summary>
    /// What a villager sells. A baker's day's bakes change with <paramref name="day"/>. A shop that has only just begun
    /// has a handful of things (see <see cref="ShopGrowth.Without"/>).
    /// </summary>
    public static IReadOnlyList<ItemDef> Stock(Villager v, Season season, int day = 0)
    {
        bool begun = ShopGrowth.Rank(v) > 1;
        IEnumerable<string> ids = v.Role switch
        {
            VillagerRole.Baker => BakeryStaples.Concat(TodaysBakes(v, season, day)),
            VillagerRole.Smith => new[] { "coal", "copper_bar", "iron_bar", "copper_axe", "copper_pickaxe", "copper_hoe", "copper_can", "copper_sword", "lamp_post" },
            VillagerRole.Florist => CropDb.Usual.Where(c => c.GrowsIn(season)).OrderBy(c => begun ? 0 : c.SeedPrice).Take(begun ? 99 : 3).Select(c => c.SeedId)
                .Concat(new[] { "potted_plant", "rug" }),
            VillagerRole.Fisher => new[] { "fishing_rod", "grilled_fish", "trail_mix", "torch" },
            VillagerRole.Trader when !begun => new[] { "chest", "fence", "gate" },
            VillagerRole.Trader => new[] { "chest", "crystal", "painting", "floor_lamp", "bookshelf", "fence", "gate", "guitar" }
                // Cigarettes are hard to come by: now and then a trader has a few under the counter.
                .Concat(new Random(Seeds.Mix(v.Id, day, 7717)).Next(9) == 0 ? new[] { "cigarette" } : Array.Empty<string>()),
            VillagerRole.Butcher => ButcherStock,
            VillagerRole.Seeds => begun ? Garden(season) : SmallGarden(season),
            _ => Array.Empty<string>(),
        };
        // And what their rank has brought them, the finest first of all.
        ids = ShopGrowth.Now(v).OrderByDescending(o => o.Rank).Select(o => o.Id).Concat(ids.Where(id => !ShopGrowth.Without(v, id)));
        return ids.Where(ItemDb.Exists).Distinct().Select(ItemDb.Get).ToList();
    }

    /// <summary>
    /// Every town gets a bakery: in older worlds, a town without a baker has one of its neighbours open one.
    /// Returns the villages that got a new bakery.
    /// </summary>
    public static List<string> OpenBakeries(IList<Villager> all, WorldLayout layout)
    {
        var opened = new List<string>();
        foreach (var site in layout.Villages)
        {
            if (site.Houses.Count < 2 || site.Home) continue;
            var folk = all.Where(v => site.Houses.Contains(v.HomeId)).ToList();
            if (folk.Count == 0 || folk.Any(v => v.Role == VillagerRole.Baker)) continue;
            var baker = folk.FirstOrDefault(v => v.Role == VillagerRole.Neighbor);
            if (baker == null) continue;
            baker.Role = VillagerRole.Baker;
            opened.Add(site.Name);
        }
        return opened;
    }

    /// <summary>What keeps in Marigold's cellar long after it was dug up or cut.</summary>
    static readonly string[] Cellar = { "potato", "carrot", "beet", "pumpkin", "wheat" };

    /// <summary>
    /// What grows in Marigold's garden, ripe and ready: this season's crops, what she finds along her hedge, and then
    /// what keeps in the cellar. No seeds (Bruno has those), and no tobacco.
    /// </summary>
    public static IEnumerable<string> Garden(Season season) => CropDb.Usual.Where(c => c.GrowsIn(season) && c.Id != "tobacco").Select(c => c.Id)
        .Concat(season switch
        {
            Season.Spring => new[] { "wild_leek", "mint" },
            Season.Summer => new[] { "wild_berries", "mint" },
            Season.Fall => new[] { "hazelnut", "wild_berries" },
            _ => new[] { "winter_root", "hazelnut" },
        })
        .Concat(Cellar).Distinct();

    /// <summary>The four things she has while the garden is still small.</summary>
    static IEnumerable<string> SmallGarden(Season season) => season switch
    {
        Season.Spring => new[] { "radish", "strawberry", "potato", "carrot" },
        Season.Summer => new[] { "tomato", "blueberry", "potato", "carrot" },
        Season.Fall => new[] { "wheat", "wild_berries", "potato", "carrot" },
        _ => new[] { "frost_kale", "hazelnut", "potato", "carrot" },
    };

    /// <summary>
    /// How many of something there are to be had in a day: Marigold sells only what she has picked that morning, more
    /// of the cheap things than of the dear ones. Nobody else's goods run out.
    /// </summary>
    public static int Picked(Villager v, ItemDef def, int day)
    {
        if (ShopGrowth.OfferOf(v, def.Id) != null) return ShopGrowth.InADay(v, def.Id);
        if (v.Role != VillagerRole.Seeds) return int.MaxValue;
        // (Her garden grows with her.)
        float usual = Math.Clamp(300f / Math.Max(10, def.SellPrice), 3, 12) * (0.75f + 0.25f * ShopGrowth.Rank(v));
        return Math.Max(2, (int)MathF.Round(usual * (0.7f + 0.6f * (Seeds.Mix(v.Id * 131 + def.Id.Length * 17 + def.Id[0], day, 5501) & 0xFF) / 255f)));
    }

    static readonly string[] ButcherStock = { "venison", "boar_meat", "rabbit_meat", "duck_meat", "roast_meat", "jerky", "salami" };

    /// <summary>Dishes made with meat, which the butcher buys for a little more than the shipping crate pays.</summary>
    static readonly HashSet<string> MeatDishes = new()
        { "roast_meat", "steak", "salami", "salami_pizza", "jerky", "hunters_stew", "meat_pie", "goulash" };

    /// <summary>What this villager asks for an item: the rare things have prices of their own.</summary>
    public static int PriceAt(Villager v, ItemDef def) => ShopGrowth.OfferOf(v, def.Id) is { Price: > 0 } o ? o.Price : PriceOf(def);

    /// <summary>What a villager asks for an item.</summary>
    public static int PriceOf(ItemDef def) => def.BuyPrice > 0 ? def.BuyPrice : Math.Max(5, def.SellPrice * 2 + 10);

    /// <summary>How much more than the shipping bin a villager pays, or 0 if they don't want it.</summary>
    public static float BuyFactor(Villager v, ItemDef def)
    {
        if (!def.Sellable) return 0;
        return v.Role switch
        {
            VillagerRole.Baker => def.Kind is ItemKind.Crop or ItemKind.AnimalProduct ? 1.25f : 0,
            VillagerRole.Smith => def.Id.EndsWith("_ore") || def.Id.EndsWith("_bar") || def.Id is "coal" or "crystal" or "stone" ? 1.2f : 0,
            VillagerRole.Florist => def.Kind == ItemKind.Forage || def.Id is "edelweiss" or "sunflower" ? 1.3f : 0,
            VillagerRole.Fisher => def.Kind == ItemKind.Fish ? 1.3f : 0,
            VillagerRole.Trader => 1.05f,
            // Raw meat fetches half again as much at the butcher's, and dishes made with it a bit more.
            VillagerRole.Butcher => def.Kind == ItemKind.Meat ? 1.6f : MeatDishes.Contains(def.Id) ? 1.3f : 0,
            // Tobiah takes anything that sells, at the shipping crate's price but paid on the spot. Not tools, by accident.
            VillagerRole.Buyer => def.IsTool ? 0 : 1f,
            _ => 0,
        };
    }

    /// <summary>What they give for one, by their trade and their rank.</summary>
    public static int OfferFor(Villager v, ItemDef def) => BuyFactor(v, def) is > 0 and var f ? (int)MathF.Round(def.SellPrice * (f + ShopGrowth.PaysARank * (ShopGrowth.Rank(v) - 1))) : 0;

    /// <summary>What this shopkeeper would take off the farmer's hands, out of the hotbar and the bag.</summary>
    public static List<ItemDef> WouldBuy(Villager v, Inventory bag)
        => bag.Slots.Where(st => st != null).Select(st => st!.Def).DistinctBy(d => d.Id).Where(d => OfferFor(v, d) > 0).ToList();

    /// <summary>Gold per tile of land: wild land is cheap, land near villages costs more.</summary>
    public static int LandPricePerTile(World w, TileRect r)
    {
        int cx = r.X + r.W / 2;
        // (The home village doesn't count: land next to the farm stays cheap.)
        bool nearVillage = w.Layout.Villages.Any(v => !v.Home && Math.Abs(v.X - cx) < 30);
        return nearVillage ? 30 : 18;
    }

    /// <summary>
    /// Whether a piece of land can be bought: inside the valley, on the valley floor or terraces,
    /// not already owned, and not covering anyone's house or the road.
    /// </summary>
    public static string? LandProblem(World w, TileRect r)
    {
        if (r.W < 2 || r.H < 2) return "Pick at least 2 by 2 tiles.";
        if (r.X < w.MinX + 3 || r.Y <= w.Horizon || r.X + r.W > w.Width - 3 || r.Y + r.H > w.Height - 3) return "That's beyond the valley.";
        for (int y = r.Y; y < r.Y + r.H; y++)
            for (int x = r.X; x < r.X + r.W; x++)
            {
                if (w.Layout.Owns(x, y)) return "Part of that is yours already.";
                if (w.BuildingAt(x, y) is { Kind: BuildingKind.VillagerHouse or BuildingKind.Stall or BuildingKind.Well }) return "Someone lives there.";
                if (w.BuildingAt(x, y) is { Kind: BuildingKind.ShippingBin or BuildingKind.Fountain }) return "That belongs to the village.";
                if (w.GroundAt(x, y) == Ground.Path && y >= w.Layout.RoadAt(x) && y <= w.Layout.RoadAt(x) + 1) return "The road belongs to everyone.";
            }
        return null;
    }

    // ───────────────────────── What they say ─────────────────────────

    public static string Greeting(Villager v, GameState s, Random rng)
    {
        if (v.Passing) return TravellerLines[rng.Next(TravellerLines.Length)].Replace("{village}", v.Village).Replace("{name}", v.Name);
        var lines = new List<string>();
        string farm = s.Name;
        var folk = FolkOf(v);
        if (folk != null)
        {
            // (What's between the two of them comes before anything else: a hurt before their birthday, even.)
            if (Courting.IsHurt(v) && Courting.Hello(s, v, rng) is { } cold) return cold;
            // (Someone who has already said hello in their first-meeting scene goes straight on to chatting.)
            if (!IsLoner(v) && !v.TalkedToday && v.Friendship == 0 && v.Bond.Days.Count == 0 && s.Counter("met:v" + v.Id) == 0) return folk.Hello.Replace("{village}", v.Village);
            var nature = Bonds.Of(v);
            if (nature != null)
            {
                if (!v.TalkedToday && Bonds.IsBirthday(v, s.Clock)) return nature.Birthday;
                if (Courting.Hello(s, v, rng) is { } heart) return heart;
                if (v.Bond.News)
                {
                    v.Bond.News = false;
                    return nature.News;
                }
                // The better they know you, the more they say that they wouldn't say to just anybody.
                var later = nature.Later.Where(l => v.Hearts >= l.Hearts).Select(l => l.Line).ToList();
                if (later.Count > 0 && rng.NextDouble() < 0.2 + 0.03 * v.Hearts)
                    // (What they've only just begun to say comes up most.)
                    return later[Math.Max(rng.Next(later.Count), rng.Next(later.Count))].Replace("{village}", v.Village);
            }
            if (IsLoner(v)) return v.Folk == "bruno" ? Keepers.BrunoAgain(s, rng) : Keepers.WitchAgain(s, rng);
            // Mostly their own talk, now and then the weather or the season like everyone else.
            if (rng.NextDouble() < 0.7)
            {
                var own = folk.Lines.Select(l => l.Replace("{village}", v.Village).Replace("{farm}", farm)).ToList();
                if (v.Role == VillagerRole.Seeds) own.Add(SowingTip(s.Clock.Season));
                if (v.Hearts >= 4) own.Add(folk.Friendly.Replace("{village}", v.Village));
                return own[rng.Next(own.Count)];
            }
        }
        if (folk == null && !v.TalkedToday && v.Friendship == 0)
            return v.Role switch
            {
                VillagerRole.Elder => $"Welcome to {v.Village}! I keep the land records for this part of the valley. If you ever want more room to farm, I can sell you a plot.",
                VillagerRole.Baker => $"Oh, a new face! I'm {v.Name}, I bake for all of {v.Village}. Come by when you're hungry.",
                VillagerRole.Smith => $"Name's {v.Name}. If it's metal, I can make it or melt it. I pay well for ore.",
                VillagerRole.Florist => $"Hello there! I'm {v.Name}. Flowers, seeds, a pot or two... and I'll buy anything pretty you find in the woods.",
                VillagerRole.Fisher => $"Shh, the fish are listening. I'm {v.Name}. Bring me your catch and I'll pay better than any bin.",
                VillagerRole.Trader => $"{v.Name}, trader of this and that. I buy most things and sell the rest!",
                _ => $"Hi! I'm {v.Name}. You must be the one who moved onto the old farm. Welcome!",
            };

        switch (s.Weather)
        {
            case Weather.Rain: lines.Add("Listen to that rain. Good for the gardens, bad for my socks."); break;
            case Weather.Snow: lines.Add("Snow again! The little ones will be building snowmen all day."); break;
        }
        switch (s.Clock.Season)
        {
            case Season.Spring: lines.Add("The snow's finally gone from the passes. Everything smells green again."); lines.Add("Did you see the blossoms on the birches? Spring up here is short, but it's lovely."); break;
            case Season.Summer: lines.Add("Long days! I could sit in the sun by the lake until midnight."); lines.Add("Watch out for the midday heat on the highlands. Bring water."); break;
            case Season.Fall: lines.Add("The whole valley's gone orange. My favourite time of year."); lines.Add("Rain, rain and more rain. At least the mushrooms are happy."); break;
            case Season.Winter: lines.Add("Keep your crops warm if you're growing anything. A brazier or a campfire does wonders."); lines.Add("The nights are so long now. Good for stargazing, though."); break;
        }
        int h = s.Clock.Minutes / 60;
        if (h < 9) lines.Add("Up early too? The mornings are my favourite.");
        else if (h >= 18) lines.Add("Evening already. I can smell everyone's suppers from here.");
        lines.Add($"How is everything at {farm}? I hear the soil there is good.");
        lines.Add("Some nights you can see a dragon gliding past the peaks. Don't worry, it never comes down.");
        lines.Add("Night monsters stay away from light, you know. A torch by the door is all it takes.");
        lines.Add($"Have you met everyone in {v.Village}? We're a small bunch, but a friendly one.");
        if (v.Hearts >= 3) lines.Add($"It's always nice when you stop by, {(string.IsNullOrEmpty(s.Name) ? "friend" : "neighbour")}.");
        if (v.Hearts >= 6) lines.Add("You've become one of us, you know. The whole village says so.");
        lines.Add(v.Role switch
        {
            VillagerRole.Elder => "Land's cheaper out in the wilds than near the village. Just so you know.",
            VillagerRole.Baker => "Fresh tarts today! Well, fresh-ish.",
            VillagerRole.Smith => "Copper's easy to find in the highlands. Iron and gold are up in the quarry.",
            VillagerRole.Florist => "Edelweiss only grows where it's cold and high. Just like me!",
            VillagerRole.Fisher => "The lakes bite best at dawn and dusk. Patience is the whole trick.",
            VillagerRole.Trader => "A merchant's wagon came through last week. Fancy clothes! Too fancy for me.",
            _ => "I'm thinking of planting a little garden. Any tips?",
        });
        if (Bonds.IsBirthday(v, s.Clock) && !v.TalkedToday) return $"{{happy}}It's my birthday today! {{shy}}I wasn't going to say anything. {{laugh}}Well, now I have.";
        return lines[rng.Next(lines.Count)];
    }
}
