namespace Highmeadow.Core;

/// <summary>A kind of fish, and when it bites. Hours run 6..26 like the clock (26 is 2 am).</summary>
public sealed record FishDef(
    string Id,
    string Name,
    Season[] Seasons,
    float FromHour,
    float ToHour,
    int Weight,
    float Difficulty,
    int Price,
    string Description)
{
    public bool RainOnly { get; init; }

    public bool Bites(Season season, float hour, Weather weather) =>
        Array.IndexOf(Seasons, season) >= 0 && hour >= FromHour && hour < ToHour && (!RainOnly || weather == Weather.Rain);
}

public static class FishDb
{
    static readonly Season[] AllYear = { Season.Spring, Season.Summer, Season.Fall, Season.Winter };
    static readonly Season[] Warm = { Season.Spring, Season.Summer, Season.Fall };

    public static readonly IReadOnlyList<FishDef> All = new FishDef[]
    {
        new("perch", "Perch", AllYear, 6, 26, 30, 0.25f, 40, "A striped little fighter."),
        new("carp", "Carp", Warm, 6, 26, 25, 0.15f, 30, "Lazy and round."),
        new("trout", "Mountain Trout", Warm, 6, 20, 20, 0.45f, 55, "Speckled like river stones."),
        new("pike", "Pike", new[] { Season.Summer, Season.Fall, Season.Winter }, 6, 20, 10, 0.65f, 90, "All teeth and bad temper."),
        new("alpine_char", "Alpine Char", new[] { Season.Spring, Season.Summer }, 6, 12, 8, 0.6f, 110, "Only bites in the cold morning."),
        new("catfish", "Catfish", Warm, 6, 26, 10, 0.55f, 85, "Loves a rainy day.") { RainOnly = true },
        new("frostfin", "Frostfin", new[] { Season.Winter }, 6, 26, 12, 0.6f, 160, "Swims under the ice all winter."),
        new("moonfish", "Moonfish", AllYear, 20, 26, 5, 0.8f, 240, "Glows faintly. Only bites at night."),
    };

    public static FishDef Get(string id) => All.First(f => f.Id == id);

    /// <summary>Picks what bites right now, weighted by how common each fish is.</summary>
    public static FishDef Pick(Random rng, Season season, float hour, Weather weather)
    {
        var options = All.Where(f => f.Bites(season, hour, weather)).ToList();
        if (options.Count == 0) return All[0];
        int total = options.Sum(f => f.Weight);
        int r = rng.Next(total);
        foreach (var f in options)
        {
            if (r < f.Weight) return f;
            r -= f.Weight;
        }
        return options[^1];
    }
}
