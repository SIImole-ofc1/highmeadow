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

    /// <summary>The farmer passed out because the night monsters wore their hearts down, not from staying up.</summary>
    public bool Fainted { get; init; }

    /// <summary>The farmer never went to bed: the day turned over at 6 am wherever they were.</summary>
    public bool StayedUp { get; init; }

    /// <summary>News of friends this morning: whose birthday it is, and what somebody left on the step.</summary>
    public IReadOnlyList<string> Friends { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Multiplayer: the new day as the host's world made it, for a friend's copy, which doesn't grow crops,
/// roll weather or send merchants itself.
/// </summary>
public sealed record HostDawn(int Year, Season Season, int Day, Weather Weather, MerchantVisit? Merchant, int DaysSinceMerchant);

/// <summary>What happens overnight: sales, crop growth, weather, animals, and the valley slowly growing back.</summary>
public static class DayCycle
{
    const int MaxForage = 14;
    const int MaxWildWeeds = 90;

    /// <param name="fainted">Passed out because their hearts ran out (so <paramref name="passedOut"/> too).</param>
    /// <param name="stayedUp">Never slept: hearts don't mend, and energy only comes back to half if it was lower.</param>
    /// <param name="host">On a friend's copy in multiplayer: the host's new day. Only the farmer's own night
    /// happens here (sales, energy, hearts); the world's comes from the host.</param>
    public static DayReport EndDay(GameState s, bool passedOut, bool fainted = false, bool stayedUp = false, HostDawn? host = null)
    {
        passedOut |= fainted;
        var w = s.Outdoors;
        int day = s.Clock.Day, year = s.Clock.Year;
        var season = s.Clock.Season;

        // Sales from the shipping bin.
        var sales = s.CrateSales();
        foreach (var k in s.Counters.Keys.Where(k => k.StartsWith("sold:")).ToList()) s.Counters.Remove(k);   // (a new day: everybody's hungry again)
        VillageWorks.PutUpAll(s);
        int earned = sales.Sum(l => l.Total);
        s.Gold += earned;
        s.TotalEarned += earned;
        s.Signal("earned", earned);
        s.Shipped.Clear();

        int lost = 0;
        if (passedOut)
        {
            lost = s.Rules.FaintFee(s.Gold);
            s.Gold -= lost;
        }

        // Crops grow if they were watered today; soil dries overnight.
        var rng = new Random(Seeds.Mix(s.Seed, s.Clock.TotalDays, 31));
        int produce = 0;
        bool newSeason;
        if (host != null)
        {
            newSeason = host.Season != s.Clock.Season;
            s.Clock.SetTo(host.Year, host.Season, host.Day, GameClock.DayStart, 0);
            s.Weather = host.Weather;
            s.Merchant = host.Merchant;
            s.DaysSinceMerchant = host.DaysSinceMerchant;
            if (newSeason) ApplySeasonDecor(s);
            goto farmer;
        }
        for (int i = 0; i < w.Ground.Length; i++)
        {
            var crop = w.Crops[i];
            // In winter only frost kale grows in the cold; everything else needs a fire nearby.
            if (crop != null && w.Watered[i] && (season != Season.Winter || crop.Def.GrowsIn(Season.Winter) || w.IsHeated(w.XOf(i), w.YOf(i)) || w.EverBlooms(w.XOf(i), w.YOf(i))))
                GrowOne(s, crop, rng);
            if (crop == null && w.Ground[i] == Ground.Tilled && !w.Watered[i] && rng.NextDouble() < 0.08)
            {
                int x = w.XOf(i), y = w.YOf(i);
                if (!w.Layout.PreTilled.Contains(x, y)) w.Ground[i] = Ground.Grass;
            }
            Heirlooms.Night(ref w.Objects[i], w.Watered[i]);
            w.Watered[i] = false;
        }

        UnderGlass(s, rng);
        produce = AnimalsOvernight(s);
        Homestead.Night(s);
        BeesOvernight(s);
        RacksOvernight(s);

        newSeason = s.Clock.NextDay();
        HouseGrowth.Night(s);
        if (newSeason) WitherOutOfSeasonCrops(s);
        ApplySeasonDecor(s);

        s.Weather = WeatherOn(s);
        if (s.Weather == Weather.Rain) WaterAllSoil(w);
        // Sprinklers on a working pump water the soil around them at dawn.
        Irrigation.Refresh(w);
        Irrigation.WaterSoil(w);
        DewRoundTheEverbloom(w);
        foreach (var glass in s.Interiors.Values.Where(r => r.IsGreenhouse))
        {
            Irrigation.Refresh(glass);
            Irrigation.WaterSoil(glass);
        }

        SpawnOvernight(s, rng);

        s.DaysSinceMerchant++;
        s.Merchant = MerchantVisit.Roll(rng, s.DaysSinceMerchant, s.OwnedClothes, s.Clock.Season);
        // Something to blow into is always on the wagon, for as long as there is one the farmer hasn't got.
        if (s.Merchant != null && Minstrel.NextHorn(s, rng) is { } horn) s.Merchant.Stock.Add(horn.Id);
        if (s.Merchant != null) s.DaysSinceMerchant = 0;

        farmer:
        if (stayedUp)
            s.Energy = Math.Max(s.Energy, s.MaxEnergy / 2f);
        else
        {
            s.Energy = passedOut ? s.MaxEnergy / 2f : s.MaxEnergy;
            // A night's sleep mends the hearts: all of them, or half as many on Hard.
            int mended = (int)MathF.Round(s.MaxHealth * s.Rules.SleepMends / GameState.HeartHp) * GameState.HeartHp;
            s.Health = passedOut ? s.MaxHealth / 2 : Math.Min(s.MaxHealth, s.Health + mended);
        }
        s.Mana = s.MaxMana;
        s.BloomedToday.Clear();
        s.GoatPettedToday = false;
        s.ReseedRng();
        Quests.Morning(s);
        var friends = Bonds.Morning(s, s.Rng).ToList();
        friends.AddRange(Courting.Morning(s, s.Rng, host == null));
        friends.AddRange(Pets.Morning(s));
        if (s.FreshFromTheOven() is { } fresh) friends.Add($"In the little oven, still warm: {fresh.Name}.");

        return new DayReport(day, season, year, sales, earned, passedOut, lost, newSeason, s.Weather)
        {
            Produce = produce,
            Merchant = s.Merchant?.Name,
            Fainted = fainted,
            StayedUp = stayedUp,
            Friends = friends,
        };
    }

    /// <summary>A night's growth for a crop that was watered.</summary>
    static void GrowOne(GameState s, Crop crop, Random rng)
    {
        // The world's crop speed: on Slow a night is sometimes lost, on Fast there's often a second step.
        if (s.Rules.CropGrowth != Growth.Slow || rng.NextDouble() >= 0.3) crop.Grow();
        double twice = (s.Has("rich_soil") ? 0.15 : 0) + s.Bonus(Boost.CropGrowth);
        if (twice > 0 && rng.NextDouble() < twice) crop.Grow();
        if (s.Rules.CropGrowth == Growth.Fast && rng.NextDouble() < 0.4) crop.Grow();
    }

    /// <summary>In the greenhouses everything that was watered grows, whatever the season, and the beds stay beds.</summary>
    static void UnderGlass(GameState s, Random rng)
    {
        foreach (var w in s.Interiors.Values.Where(r => r.IsGreenhouse).OrderBy(r => r.BuildingId))
            for (int i = 0; i < w.Ground.Length; i++)
            {
                if (w.Watered[i] && w.Crops[i] is { } crop) GrowOne(s, crop, rng);
                Heirlooms.Night(ref w.Objects[i], w.Watered[i]);
                w.Watered[i] = false;
            }
    }

    /// <summary>Bee houses fill a little more with honey each night, outside of winter.</summary>
    static void BeesOvernight(GameState s)
    {
        if (s.Clock.Season == Season.Winter) return;
        var w = s.Outdoors;
        for (int i = 0; i < w.Objects.Length; i++)
            if (w.Objects[i] is { Type: ObjType.Placed, Item: "bee_house" } o && o.Variant < GameState.HoneyDays)
                w.Objects[i].Variant++;
    }

    /// <summary>The fish on the drying racks dry a night further in the wind.</summary>
    static void RacksOvernight(GameState s)
    {
        var w = s.Outdoors;
        foreach (var (i, hooks) in w.Chests)
        {
            if (w.Objects[i] is not { Type: ObjType.Placed, Item: Bait.Rack }) continue;
            for (int k = 0; k < Bait.Hooks && k < hooks.Length; k++)
                if (hooks[k] is { } fish && fish.Count <= Bait.DryDays) fish.Count++;
            w.Objects[i].Variant = Bait.Look(hooks);
        }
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
            int count = (a.Hearts >= 6 && loved ? 2 : 1) + (s.Bonus(Boost.AnimalProduce) is > 0 and var more && s.Rng.NextDouble() < more ? 1 : 0);
            var stack = home.Produce.FirstOrDefault(p => p.Id == a.Product);
            if (stack == null) home.Produce.Add(new ItemStack(a.Product, count));
            else stack.Count = Math.Min(Inventory.MaxStack, stack.Count + count);
            made += count;
        }
        return made;
    }

    /// <summary>The weather of the day it is. (It has dice of its own, thrown for the date alone, so that somebody with the right knees can tell it a day early.)</summary>
    static Weather WeatherOn(GameState s) => RollWeather(s.Clock.Season, new Random(Seeds.Mix(s.Seed, s.Clock.TotalDays, 9091)), s.Clock.Day, s.Rules.RainScale);

    /// <summary>What the weather will be tomorrow.</summary>
    public static Weather Tomorrow(GameState s)
    {
        bool turns = s.Clock.Day >= GameClock.DaysPerSeason;
        return RollWeather(turns ? s.Clock.Season.Next() : s.Clock.Season, new Random(Seeds.Mix(s.Seed, s.Clock.TotalDays + 1, 9091)),
            turns ? 1 : s.Clock.Day + 1, s.Rules.RainScale);
    }

    public static Weather RollWeather(Season season, Random rng, int day, double wet = 1)
    {
        if (day == 1) return Weather.Sunny; // every season starts with a clear sky
        double r = rng.NextDouble() / wet;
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
            if (w.Drinks(i)) w.Watered[i] = true;
    }

    /// <summary>There's dew round the everbloom every morning, as far as things grow for it.</summary>
    static void DewRoundTheEverbloom(World w)
    {
        for (int i = 0; i < w.Objects.Length; i++)
            if (w.Objects[i] is { Type: ObjType.Placed, Item: Heirlooms.Everbloom })
                Irrigation.WaterAround(w, w.XOf(i), w.YOf(i), Heirlooms.BloomReach);
    }

    static void WitherOutOfSeasonCrops(GameState s)
    {
        var w = s.Outdoors;
        for (int i = 0; i < w.Crops.Length; i++)
        {
            var crop = w.Crops[i];
            if (crop == null || crop.Dead || crop.Def.GrowsIn(s.Clock.Season)) continue;
            if (s.Clock.Season == Season.Winter && w.IsHeated(w.XOf(i), w.YOf(i)) || w.EverBlooms(w.XOf(i), w.YOf(i))) continue; // kept warm
            crop.Dead = true;
        }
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

    /// <summary>
    /// Winter brings a Christmas tree next to the cabin, and snow drifts to make snowballs from.
    /// When winter ends the tree goes back in its box, and snowmen and snowballs melt away.
    /// </summary>
    public static void ApplySeasonDecor(GameState s)
    {
        var w = s.Outdoors;
        if (s.Clock.Season == Season.Winter)
        {
            bool hasTree = s.Inventory.Count("winter_tree") > 0 || Array.Exists(w.Objects, o => o.Type == ObjType.Placed && o.Item == "winter_tree");
            if (!hasTree && FindTreeSpot(w) is { } spot) w.ObjectAt(spot.X, spot.Y) = WorldObject.Placed("winter_tree");
            return;
        }
        for (int i = 0; i < w.Objects.Length; i++)
        {
            var o = w.Objects[i];
            if (o.Type == ObjType.SnowPile || (o.Type == ObjType.Placed && o.Item is "snowman" or "winter_tree")) w.Objects[i] = default;
        }
        foreach (var id in new[] { "snowball", "snowman", "winter_tree" })
        {
            int n = s.Inventory.Count(id);
            if (n > 0) s.Inventory.Remove(id, n);
        }
    }

    /// <summary>A free grass tile beside the cabin, a few steps from the door.</summary>
    static (int X, int Y)? FindTreeSpot(World w)
    {
        var door = w.Layout.CabinDoorFront;
        (int, int)[] tries = { (3, 0), (-3, 0), (4, 1), (-4, 1), (3, 2), (-3, 2), (5, 0), (-5, 0), (2, 3), (-2, 3), (6, 2), (-6, 2) };
        foreach (var (dx, dy) in tries)
        {
            int x = door.X + dx, y = door.Y + dy;
            if (!w.InBounds(x, y) || w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y) || w.BuildingAt(x, y) != null) continue;
            if (w.BuildingAt(x, y - 1) is { } b && b.Door == (x, y - 1)) continue;
            return (x, y);
        }
        return null;
    }

    static void SpawnOvernight(GameState s, Random rng)
    {
        var w = s.Outdoors;
        var season = s.Clock.Season;

        // Snow drifts pile up around the homestead in winter.
        if (season == Season.Winter)
        {
            int piles = w.Objects.Count(o => o.Type == ObjType.SnowPile);
            var door = w.Layout.CabinDoorFront;
            for (int i = 0; i < 8 && piles < 16; i++)
            {
                int x = door.X + rng.Next(-30, 31), y = rng.Next(w.Horizon + 1, w.Height - 2);
                if (!w.InBounds(x, y) || w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y) || w.IsNearBuildingOrPath(x, y, 1)) continue;
                w.ObjectAt(x, y) = WorldObject.Of(ObjType.SnowPile, rng.Next(2));
                piles++;
            }
        }

        // The more of the valley there is, the more it holds: an explored, endless valley stays as lively.
        int scale = Math.Max(1, (int)Math.Round(w.Span / (double)WorldGen.Width));

        // Forage appears in the wild parts of the valley.
        int forage = w.Objects.Count(o => o.Type == ObjType.Forage);
        int toSpawn = Math.Min(MaxForage * scale - forage, (3 + rng.Next(4)) * scale);
        for (int i = 0; i < toSpawn; i++)
        {
            var spot = WorldGen.RandomWildTile(w, rng);
            if (spot is not { } p) continue;
            bool woods = w.Layout.BiomeAt(p.X) is Biome.PineForest or Biome.OakWood or Biome.BirchGrove or Biome.MapleWood;
            string item = woods && rng.NextDouble() < 0.6 ? WoodForageFor(season) : ForageFor(season);
            w.ObjectAt(p.X, p.Y) = WorldObject.Of(ObjType.Forage, rng.Next(2), 1, item);
        }

        // Weeds creep back, a few at a time.
        int weeds = w.Objects.Count(o => o.Type == ObjType.Weed);
        for (int i = 0; i < 4 * scale && weeds < MaxWildWeeds * scale; i++)
        {
            int x = rng.Next(w.MinX + 2, w.Width - 2), y = rng.Next(w.Horizon + 1, w.Height - 2);
            if (w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y) || w.IsNearBuildingOrPath(x, y, 1)) continue;
            w.ObjectAt(x, y) = WorldObject.Of(rng.NextDouble() < 0.5 ? ObjType.Weed : ObjType.TallGrass, rng.Next(3));
            weeds++;
        }

        // Flowers seed themselves in spring and summer.
        if (season is Season.Spring or Season.Summer)
            for (int i = 0; i < 4 * scale; i++)
            {
                var spot = WorldGen.RandomWildTile(w, rng);
                if (spot is not { } p) continue;
                bool tall = rng.NextDouble() < 0.2;
                w.ObjectAt(p.X, p.Y) = WorldObject.Of(tall ? ObjType.TallFlower : ObjType.Flower, rng.Next(tall ? 4 : 8));
            }

        // Now and then a young tree takes root in the woods.
        for (int i = 0; i < scale; i++)
        {
            if (rng.NextDouble() >= 0.4) continue;
            var spot = WorldGen.RandomWildTile(w, rng, where: (x, y) => WorldGen.IsWoodland(w, x, y));
            if (spot is { } p) w.ObjectAt(p.X, p.Y) = WorldGen.TreeFor(w.Layout.BiomeAt(p.X), rng);
        }

        // Berry bushes fruit again in summer and fall.
        for (int i = 0; i < w.Objects.Length; i++)
        {
            ref var o = ref w.Objects[i];
            if (o.Type != ObjType.BerryBush) continue;
            if (season is Season.Summer or Season.Fall) { if (o.Hp == 0 && rng.NextDouble() < 0.4) o.Hp = 1; }
            else o.Hp = 0;
        }

        // Mined veins grow back, and the highlands refill.
        WorldGen.RegrowOres(w, rng);
    }
}
