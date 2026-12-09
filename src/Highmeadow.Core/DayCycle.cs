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
    Weather Tomorrow);

/// <summary>What happens overnight: sales, crop growth, weather, and the meadow slowly growing back.</summary>
public static class DayCycle
{
    const int MaxForage = 8;
    const int MaxWildWeeds = 60;

    public static DayReport EndDay(GameState s, bool passedOut)
    {
        var w = s.World;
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
                if (!WorldGen.PreTilled.Contains(x, y)) w.Ground[i] = Ground.Grass;
            }
            w.Watered[i] = false;
        }

        bool newSeason = s.Clock.NextDay();
        if (newSeason) WitherOutOfSeasonCrops(s);

        s.Weather = RollWeather(s.Clock.Season, rng, s.Clock.Day);
        if (s.Weather == Weather.Rain) WaterAllSoil(w);

        SpawnOvernight(s, rng);

        s.Energy = passedOut ? s.MaxEnergy / 2f : s.MaxEnergy;
        s.GoatPettedToday = false;
        s.ReseedRng();

        return new DayReport(day, season, year, sales, earned, passedOut, lost, newSeason, s.Weather);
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
        foreach (var crop in s.World.Crops)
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

    static void SpawnOvernight(GameState s, Random rng)
    {
        var w = s.World;

        // Forage appears in the wild parts of the meadow.
        int forage = w.Objects.Count(o => o.Type == ObjType.Forage);
        int toSpawn = Math.Min(MaxForage - forage, 2 + rng.Next(3));
        for (int i = 0; i < toSpawn; i++)
        {
            var spot = WorldGen.RandomWildTile(w, rng);
            if (spot is { } p)
                w.ObjectAt(p.X, p.Y) = WorldObject.Of(ObjType.Forage, rng.Next(2), 1, ForageFor(s.Clock.Season));
        }

        // Weeds creep back, a few at a time.
        int weeds = w.Objects.Count(o => o.Type == ObjType.Weed);
        for (int i = 0; i < 3 && weeds < MaxWildWeeds; i++)
        {
            int x = rng.Next(2, w.Width - 2), y = rng.Next(w.Horizon + 1, w.Height - 2);
            if (w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y) || w.IsNearBuildingOrPath(x, y, 1)) continue;
            w.ObjectAt(x, y) = WorldObject.Of(ObjType.Weed, rng.Next(3));
            weeds++;
        }

        // Now and then a young tree takes root in the wilds.
        if (rng.NextDouble() < 0.3)
        {
            var spot = WorldGen.RandomWildTile(w, rng);
            if (spot is { } p && !w.Farm.Contains(p.X, p.Y) && (p.X >= 62 || p.Y > 24))
            {
                bool birch = rng.NextDouble() < 0.4;
                w.ObjectAt(p.X, p.Y) = WorldObject.Of(birch ? ObjType.Birch : ObjType.Pine, rng.Next(3), birch ? 5 : 6);
            }
        }
    }
}
