namespace Highmeadow.Core;

/// <summary>
/// What people in the valley know about it, and all of it true: tomorrow's weather, how far it is to a castle, what
/// has time to ripen, who pays best for what's in the bag, what bites, whose birthday comes next.
/// </summary>
public static class Hearsay
{
    static string Low(ItemDef d) => d.Name.ToLowerInvariant();

    /// <summary>"radishes, potatoes and kale".</summary>
    public static string List(IEnumerable<string> things, string and = "and")
    {
        var l = things.ToList();
        return l.Count == 0 ? "" : l.Count == 1 ? l[0] : string.Join(", ", l.Take(l.Count - 1)) + $" {and} " + l[^1];
    }

    public static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    // ───────────────────────── The sky ─────────────────────────

    /// <summary>Tomorrow's weather.</summary>
    public static Weather Tomorrow(GameState s) => DayCycle.Tomorrow(s);

    // ───────────────────────── Where things are ─────────────────────────

    /// <summary>How far and which way it is from the village to a column of the valley: "about an hour's walk east". (A farmer walks five tiles a second.)</summary>
    public static string Way(GameState s, int x)
    {
        int home = s.Outdoors.Layout.CabinDoorX, d = Math.Abs(x - home);
        string side = x >= home ? "east" : "west";
        // Minutes of the clock on the road.
        double min = d / 5.0 * GameClock.MinutesPerTick / GameClock.DayTickIn(s.Clock.Season);
        return min switch
        {
            < 12 => $"just up the road to the {side}",
            < 28 => $"a short walk {side}",
            < 50 => $"half an hour or so {side}",
            < 85 => $"about an hour's walk {side}",
            < 150 => $"a good two hours {side}",
            < 300 => $"half a day {side}",
            _ => $"a long day's walk {side}",
        };
    }

    /// <summary>The nearest building of a kind to the village.</summary>
    public static Building? Nearest(GameState s, Func<Building, bool> want)
    {
        int home = s.Outdoors.Layout.CabinDoorX;
        return s.Outdoors.Buildings.Where(want).OrderBy(b => Math.Abs(b.X + b.W / 2 - home)).FirstOrDefault();
    }

    /// <summary>The nearest castle or crypt whose master is still up, else the nearest there is.</summary>
    public static Building? Ruin(GameState s, BuildingKind kind) =>
        Nearest(s, b => b.Kind == kind && !s.BossesBeaten.Contains(b.Id)) ?? Nearest(s, b => b.Kind == kind);

    /// <summary>The nearest village that isn't the farmer's own.</summary>
    public static VillageSite? NextVillage(GameState s)
    {
        int home = s.Outdoors.Layout.CabinDoorX;
        return s.Outdoors.Layout.Villages.Where(v => !v.Home && v.Houses.Count > 1).OrderBy(v => Math.Abs(v.X - home)).FirstOrDefault();
    }

    /// <summary>Which way the nearest land of a kind lies, or null if there's none.</summary>
    public static string? LandAt(GameState s, params Biome[] kinds)
    {
        var l = s.Outdoors.Layout;
        int home = l.CabinDoorX;
        for (int d = 4; d < l.Biomes.Length; d += 2)
            foreach (int x in new[] { home + d, home - d })
                if (x >= s.Outdoors.MinX && x < s.Outdoors.Width && Array.IndexOf(kinds, l.BiomeAt(x)) >= 0) return Way(s, x);
        return null;
    }

    // ───────────────────────── The field ─────────────────────────

    /// <summary>What would still ripen this season if it went into the ground today and was watered every day, the dearest first.</summary>
    public static List<CropDef> StillTime(GameState s) =>
        CropDb.Usual.Where(c => c.GrowsIn(s.Clock.Season) && c.DaysToMature <= GameClock.DaysPerSeason - s.Clock.Day).OrderByDescending(c => c.SellPrice * c.Yield).ToList();

    /// <summary>What brings in most for the days it takes, of what there's still time for.</summary>
    public static CropDef? BestCrop(GameState s)
    {
        int left = GameClock.DaysPerSeason - s.Clock.Day;
        return StillTime(s).OrderByDescending(c =>
        {
            // A crop that grows again is picked every few days until the season's out.
            int picks = c.Regrows ? 1 + (left - c.DaysToMature) / c.RegrowDays : 1;
            int days = c.Regrows ? left : c.DaysToMature;
            return (c.SellPrice * c.Yield * picks - c.SeedPrice) / (double)Math.Max(1, days);
        }).FirstOrDefault();
    }

    /// <summary>What stands on the farmer's land: how many plants, how many of them dry, how many ripe.</summary>
    public static (int All, int Dry, int Ripe) Field(GameState s)
    {
        var w = s.Outdoors;
        int all = 0, dry = 0, ripe = 0;
        for (int i = 0; i < w.Crops.Length; i++)
            if (w.Crops[i] is { Dead: false } c)
            {
                all++;
                if (c.IsMature) ripe++;
                else if (!w.Watered[i]) dry++;
            }
        return (all, dry, ripe);
    }

    // ───────────────────────── Buying and selling ─────────────────────────

    /// <summary>Who in the village pays most for things in the bag, and more than Tobiah would.</summary>
    public static List<(ItemDef What, Villager Who, int Price)> BetterPrices(GameState s)
    {
        var folk = s.Villagers.Where(v => v.Folk != null && v.Buys).ToList();
        var stand = folk.FirstOrDefault(v => v.KeepsStand);
        var found = new List<(ItemDef, Villager, int)>();
        foreach (var d in s.Inventory.Slots.Where(x => x != null).Select(x => x!.Def).DistinctBy(d => d.Id).Where(d => d.Sellable && !d.IsTool && !d.Bound))
        {
            int here = stand == null ? 0 : s.OfferFor(stand, d);
            var best = folk.Where(v => !v.KeepsStand).Select(v => (Who: v, Price: s.OfferFor(v, d))).OrderByDescending(o => o.Price).FirstOrDefault();
            if (best.Who != null && best.Price > here) found.Add((d, best.Who, best.Price));
        }
        return found.OrderByDescending(f => f.Item3).ToList();
    }

    // ───────────────────────── The kitchen and the bench ─────────────────────────

    /// <summary>Dishes the bag would do for, the most filling first.</summary>
    public static List<ItemDef> CanCook(GameState s) => RecipeDb.All
        .Where(r => r.Def.Kind == ItemKind.Food && r.Station is Station.Campfire or Station.Hand && r.Needs.All(n => Has(s, n)))
        .Select(r => r.Def).DistinctBy(d => d.Id).OrderByDescending(d => d.Energy).ToList();

    /// <summary>Potions the bag would do for, if there were a cauldron at hand.</summary>
    public static List<ItemDef> CanBrew(GameState s) => RecipeDb.All
        .Where(r => r.Station == Station.Cauldron && Witchcraft.Potion(r.Output) != null && r.Needs.All(n => Has(s, n)))
        .Select(r => r.Def).DistinctBy(d => d.Id).ToList();

    static readonly string[] Numbers = { "no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve" };

    /// <summary>What goes into something, as people say it: "one mint and two wild berries".</summary>
    public static string Needs(IEnumerable<(string Item, int Count)> needs) => List(needs.Select(n =>
    {
        // ("two berries, never mind which")
        if (new Need(n.Item, n.Count) is { IsTag: true } tag) return $"{(n.Count < Numbers.Length ? Numbers[n.Count] : n.Count.ToString())} {(n.Item == Berries.Any ? "berries of any kind" : tag.Name.ToLowerInvariant())}";
        string name = Low(ItemDb.Get(n.Item));
        if (n.Count > 1) name = Plural(name, n.Item);
        return $"{(n.Count < Numbers.Length ? Numbers[n.Count] : n.Count.ToString())} {name}";
    }));

    /// <summary>More than one of something: torches, berries, leaves. What nobody counts stays as it is.</summary>
    public static string Plural(string name, string id = "") =>
        id == "game_meat" ? "pieces of " + name
        : name.EndsWith('s') || id is "wood" or "stone" or "fiber" or "mint" or "honey" or "sugar" or "coal" or "wheat" or "silk" or "shadow_essence" or "obsidian" or "wool" or "milk" or "flour" or "cheese" or "bread"
            || name.EndsWith(" ore") || name.EndsWith("dust") || name.EndsWith("meat") || name.EndsWith("ice") || name.EndsWith("quartz") || name.EndsWith("fish") || name.EndsWith("koi") || name.EndsWith("trout") || name.EndsWith("perch") || name.EndsWith("pike") ? name
        : name.EndsWith("ch") || name.EndsWith("sh") || name.EndsWith('x') || name.EndsWith('z') || name.EndsWith("tomato") || name.EndsWith("potato") ? name + "es"
        : name.EndsWith('y') && !"aeiou".Contains(name[^2]) ? name[..^1] + "ies"
        : name.EndsWith("leaf") || name.EndsWith("loaf") || name.EndsWith("calf") || name.EndsWith("shelf") ? name[..^1] + "ves"
        : name + "s";

    static bool Has(GameState s, Need n) => s.Inventory.Slots.Where(x => x != null && n.Matches(x.Def)).Sum(x => x!.Count) >= n.Count;

    /// <summary>The next better tool to make for the one that lags furthest behind, and what it takes.</summary>
    public static (ItemDef Tool, string Needs)? NextTool(GameState s)
    {
        var kinds = new[] { ToolType.Pickaxe, ToolType.Axe, ToolType.Hoe, ToolType.WateringCan };
        var mine = s.Inventory.Slots.Where(x => x != null).Select(x => x!.Def).ToList();
        foreach (var (kind, tier) in kinds.Select(k => (k, Tier: mine.Where(d => d.Tool == k).Select(d => d.Tier).DefaultIfEmpty(-1).Max())).OrderBy(k => k.Tier))
        {
            var next = ItemDb.All.FirstOrDefault(d => d.Tool == kind && d.Kind == ItemKind.Tool && d.Tier == tier + 1);
            var how = next == null ? null : RecipeDb.All.FirstOrDefault(r => r.Output == next.Id);
            if (how != null) return (next!, List(how.Needs.Select(n => $"{n.Count} {Low(ItemDb.Get(n.Item))}{(n.Count > 1 && !Low(ItemDb.Get(n.Item)).EndsWith("wood") && !Low(ItemDb.Get(n.Item)).EndsWith("s") ? "s" : "")}")));
        }
        return null;
    }

    // ───────────────────────── Fish and beasts ─────────────────────────

    /// <summary>What bites at this very hour, the rarest first.</summary>
    public static List<FishDef> Biting(GameState s) =>
        FishDb.All.Where(f => f.Bites(s.Clock.Season, s.Clock.Minutes / 60f, s.Weather)).OrderBy(f => f.Weight).ToList();

    /// <summary>A beast or a boss the farmer has never beaten: one they're likely to meet soon.</summary>
    public static BeastPage? Unbeaten(GameState s, bool boss, Random rng)
    {
        var left = Bestiary.All.Where(p => p.Boss == boss && s.Counter(p.Counter) == 0).Take(boss ? 5 : 4).ToList();
        return left.Count == 0 ? null : left[rng.Next(left.Count)];
    }

    // ───────────────────────── People ─────────────────────────

    /// <summary>The next birthday among the village's people, not counting the teller's own.</summary>
    public static (Villager Who, int Days)? NextBirthday(GameState s, Villager teller)
    {
        var next = s.Everybody.Where(v => v.Folk != null && v != teller).Select(v => (Who: v, Days: Bonds.DaysToBirthday(v, s.Clock))).OrderBy(b => b.Days).FirstOrDefault();
        return next.Who == null ? null : next;
    }

    /// <summary>
    /// A present somebody else in the village would love, that the farmer doesn't know about yet. From now on they do:
    /// it's written on that person's page.
    /// </summary>
    public static (Villager Who, ItemDef What)? Fancy(GameState s, Villager teller, Random rng)
    {
        var free = (from v in s.Everybody
                    where v.Folk != null && v != teller && Bonds.Of(v) != null
                    from id in Bonds.Of(v)!.Loves
                    where !id.StartsWith('#') && ItemDb.Exists(id) && !v.Bond.Known.Contains(id)
                    select (Who: v, What: ItemDb.Get(id))).ToList();
        if (free.Count == 0) return null;
        // (Those the farmer already knows first.)
        var known = free.Where(f => f.Who.Friendship > 0).ToList();
        var tip = known.Count > 0 ? known[rng.Next(known.Count)] : free[rng.Next(free.Count)];
        tip.Who.Bond.Known.Add(tip.What.Id);
        return tip;
    }

    public static string A(ItemDef d)
    {
        string n = Low(d);
        return n.EndsWith('s') || d.Id is "bread" or "beer" or "honey" or "jerky" or "cheese" or "hot_cocoa" or "strawberry_jam" or "venison" or "goulash" or "obsidian" or "tomato_soup"
            or "pumpkin_soup" or "mithril_ore" or "mushroom_soup" or "veggie_stew" or "hunters_stew" or "charred_meat" or "shadow_essence" ? n : ("aeiou".Contains(n[0]) ? "an " : "a ") + n;
    }

    /// <summary>"3 radishes": a number of something.</summary>
    public static string Many(int n, string one, string many) => n == 1 ? $"one {one}" : $"{n:N0} {many}";
}
