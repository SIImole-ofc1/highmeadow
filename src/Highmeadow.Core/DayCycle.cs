namespace Highmeadow.Core;

public sealed record SaleLine(string ItemId, int Count, int Total);

public sealed record DayReport(
    int Day,
    Season Season,
    int Year,
    IReadOnlyList<SaleLine> Sales,
    int Earned,
    bool PassedOut,
    int GoldLost,
    bool NewSeason,
    Weather Tomorrow)
{
    /// <summary>Eggs, wool and milk waiting in the coops and barns this morning.</summary>
    public int Produce { get; init; }

    /// <summary>Name of the merchant coming down the road today, if any.</summary>
    public string? Merchant { get; init; }
}

/// <summary>What happens overnight: sales, crop growth, weather, animals, and the valley slowly growing back.</summary>
public static class DayCycle
{
    const int MaxForage = 14;
    const int MaxWildWeeds = 90;

    public static DayReport EndDay(GameState s, bool passedOut)
    {
        var w = s.Outdoors;
        int day = s.Clock.Day, year = s.Clock.Year;
        var season = s.Clock.Season;

        // Sales from the shipping bin.
        var sales = s.Shipped.Select(st => new SaleLine(st.Id, st.Count, st.Count * st.Def.SellPrice)).ToList();
        int earned = sales.Sum(l => l.Total);
        s.Gold += earned;
        s.Shipped.Clear();

        int lost = 0;
        if (passedOut)
        {
            lost = Math.Min(s.Gold / 10, 250);
            s.Gold -= lost;
        }

        // Crops grow if they were watered today; soil dries overnight.
        var rng = new Random(Seeds.Mix(s.Seed, s.Clock.TotalDays, 31));
        for (int i = 0; i < w.Ground.Length; i++)
        {
            var crop = w.Crops[i];
            if (crop != null && w.Watered[i]) crop.Grow();
            if (crop == null && w.Ground[i] == Ground.Tilled && !w.Watered[i] && rng.NextDouble() < 0.08)
            {
                int x = i % w.Width, y = i / w.Width;
                if (!w.Layout.PreTilled.Contains(x, y)) w.Ground[i] = Ground.Grass;
            }
            w.Watered[i] = false;
        }

        int produce = AnimalsOvernight(s);

        bool newSeason = s.Clock.NextDay();
        if (newSeason) WitherOutOfSeasonCrops(s);

        s.Weather = RollWeather(s.Clock.Season, rng, s.Clock.Day);
        if (s.Weather == Weather.Rain) WaterAllSoil(w);

        SpawnOvernight(s, rng);

        s.DaysSinceMerchant++;
        s.Merchant = MerchantVisit.Roll(rng, s.DaysSinceMerchant, s.OwnedClothes, s.Clock.Season);
        if (s.Merchant != null) s.DaysSinceMerchant = 0;

        s.Energy = passedOut ? s.MaxEnergy / 2f : s.MaxEnergy;
        s.GoatPettedToday = false;
        foreach (var v in s.Villagers)
        {
            v.TalkedToday = false;
            v.GiftToday = false;
        }
        s.ReseedRng();

        return new DayReport(day, season, year, sales, earned, passedOut, lost, newSeason, s.Weather)
        {
            Produce = produce,
            Merchant = s.Merchant?.Name,
        };
    }

    /// <summary>Animals grow up and make eggs, wool and milk for the morning. Returns how many things were made.</summary>
    static int AnimalsOvernight(GameState s)
    {
        int made = 0;
        foreach (var a in s.Animals)
        {
            a.Days++;
            bool loved = a.PettedToday;
            a.PettedToday = false;
            if (!loved) a.Hearts = Math.Max(0, a.Hearts - (a.Days % 3 == 0 ? 1 : 0));
            if (!a.Grown || a.Days % a.ProduceEvery != 0) continue;
            var home = s.Outdoors.BuildingById(a.Home);
            if (home == null) continue;
            int count = a.Hearts >= 6 && loved ? 2 : 1;
            var stack = home.Produce.FirstOrDefault(p => p.Id == a.Product);
            if (stack == null) home.Produce.Add(new ItemStack(a.Product, count));
            else stack.Count = Math.Min(Inventory.MaxStack, stack.Count + count);
            made += count;
        }
        return made;
    }

    public static Weather RollWeather(Season season, Random rng, int day)
    {
        if (day == 1) return Weather.Sunny; // every season starts with a clear sky
        double r = rng.NextDouble();
        return season switch
        {
            Season.Spring => r < 0.25 ? Weather.Rain : Weather.Sunny,
            Season.Summer => r < 0.15 ? Weather.Rain : Weather.Sunny,
            Season.Fall => r < 0.25 ? Weather.Rain : Weather.Sunny,
            _ => r < 0.35 ? Weather.Snow : Weather.Sunny,
        };
    }

    public static void WaterAllSoil(World w)
    {
        for (int i = 0; i < w.Ground.Length; i++)
            if (w.Ground[i] == Ground.Tilled) w.Watered[i] = true;
    }

    static void WitherOutOfSeasonCrops(GameState s)
    {
        foreach (var crop in s.Outdoors.Crops)
            if (crop != null && !crop.Dead && !crop.Def.GrowsIn(s.Clock.Season))
                crop.Dead = true;
    }

    public static string ForageFor(Season season) => season switch
    {
        Season.Spring => "wild_leek",
        Season.Summer => "wild_berries",
        Season.Fall => "chanterelle",
        _ => "pine_cone",
    };

    /// <summary>The rarer forage of each season, found in the woods.</summary>
    public static string WoodForageFor(Season season) => season switch
    {
        Season.Spring => "morel",
        Season.Summer => "mint",
        Season.Fall => "hazelnut",
        _ => "winter_root",
    };

    static void SpawnOvernight(GameState s, Random rng)
    {
        var w = s.Outdoors;
        var season = s.Clock.Season;

        // Forage appears in the wild parts of the valley.
        int forage = w.Objects.Count(o => o.Type == ObjType.Forage);
        int toSpawn = Math.Min(MaxForage - forage, 3 + rng.Next(4));
        for (int i = 0; i < toSpawn; i++)
        {
            var spot = WorldGen.RandomWildTile(w, rng);
            if (spot is not { } p) continue;
            bool woods = p.X < 36 || p.X >= 178;
            string item = woods && rng.NextDouble() < 0.6 ? WoodForageFor(season) : ForageFor(season);
            w.ObjectAt(p.X, p.Y) = WorldObject.Of(ObjType.Forage, rng.Next(2), 1, item);
        }

        // Weeds creep back, a few at a time.
        int weeds = w.Objects.Count(o => o.Type == ObjType.Weed);
        for (int i = 0; i < 4 && weeds < MaxWildWeeds; i++)
        {
            int x = rng.Next(2, w.Width - 2), y = rng.Next(w.Horizon + 1, w.Height - 2);
            if (w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y) || w.IsNearBuildingOrPath(x, y, 1)) continue;
            w.ObjectAt(x, y) = WorldObject.Of(rng.NextDouble() < 0.5 ? ObjType.Weed : ObjType.TallGrass, rng.Next(3));
            weeds++;
        }

        // Flowers seed themselves in spring and summer.
        if (season is Season.Spring or Season.Summer)
            for (int i = 0; i < 4; i++)
            {
                var spot = WorldGen.RandomWildTile(w, rng);
                if (spot is not { } p) continue;
                bool tall = rng.NextDouble() < 0.2;
                w.ObjectAt(p.X, p.Y) = WorldObject.Of(tall ? ObjType.TallFlower : ObjType.Flower, rng.Next(tall ? 4 : 8));
            }

        // Now and then a young tree takes root in the woods.
        if (rng.NextDouble() < 0.4)
        {
            var spot = WorldGen.RandomWildTile(w, rng, where: (x, y) => WorldGen.IsWoodland(w, x, y));
            if (spot is { } p) w.ObjectAt(p.X, p.Y) = WorldGen.Tree(rng, 0.3, 0.2);
        }

        // Berry bushes fruit again in summer and fall.
        for (int i = 0; i < w.Objects.Length; i++)
        {
            ref var o = ref w.Objects[i];
            if (o.Type != ObjType.BerryBush) continue;
            if (season is Season.Summer or Season.Fall) { if (o.Hp == 0 && rng.NextDouble() < 0.4) o.Hp = 1; }
            else o.Hp = 0;
        }

        // The quarry slowly refills.
        int ores = 2 + rng.Next(3);
        for (int i = 0; i < ores; i++) WorldGen.RegrowOre(w, rng);
    }
}
