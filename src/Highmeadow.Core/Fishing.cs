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
        new("perch", "Perch", AllYear, 6, 30, 30, 0.25f, 40, "A striped little fighter."),
        new("carp", "Carp", Warm, 6, 30, 25, 0.15f, 30, "Lazy and round."),
        new("trout", "Mountain Trout", Warm, 6, 20, 20, 0.45f, 55, "Speckled like river stones."),
        new("pike", "Pike", new[] { Season.Summer, Season.Fall, Season.Winter }, 6, 20, 10, 0.65f, 90, "All teeth and bad temper."),
        new("alpine_char", "Alpine Char", new[] { Season.Spring, Season.Summer }, 6, 12, 8, 0.6f, 110, "Only bites in the cold morning."),
        new("catfish", "Catfish", Warm, 6, 30, 10, 0.55f, 85, "Loves a rainy day.") { RainOnly = true },
        new("frostfin", "Frostfin", new[] { Season.Winter }, 6, 30, 12, 0.6f, 160, "Swims under the ice all winter."),
        new("moonfish", "Moonfish", AllYear, 20, 30, 5, 0.8f, 240, "Glows faintly. Only bites at night."),
    };

    public static FishDef Get(string id) => All.First(f => f.Id == id);

    /// <summary>
    /// Picks what bites right now, weighted by how common each fish is. Good bait (<paramref name="luck"/>
    /// above 0) tempts the shy, hard-fighting ones out more often.
    /// </summary>
    public static FishDef Pick(Random rng, Season season, float hour, Weather weather, float luck = 0)
    {
        var options = All.Where(f => f.Bites(season, hour, weather)).ToList();
        if (options.Count == 0) return All[0];
        int Weigh(FishDef f) => (int)MathF.Round(f.Weight * (f.Difficulty >= 0.5f ? 1 + luck * 2 : 1));
        int total = options.Sum(Weigh);
        int r = rng.Next(total);
        foreach (var f in options)
        {
            if (r < Weigh(f)) return f;
            r -= Weigh(f);
        }
        return options[^1];
    }
}

/// <summary>
/// Nothing bites a bare hook: every cast takes one bait. Bread and vegetables do; dried fish, made on a
/// drying rack out in the open air, is what they really can't resist: bites come sooner and the rare fish
/// come up more often. Dried fish is used first, then whatever bait is cheapest.
/// </summary>
public static class Bait
{
    public const string DriedFish = "dried_fish";
    /// <summary>The best there is, from a tackle shop that has come far.</summary>
    public const string SilverLure = "silver_lure";
    public const string Rack = "drying_rack";
    /// <summary>Nights a fish hangs on the rack before it's dried.</summary>
    public const int DryDays = 3;
    /// <summary>Fish one rack holds at once.</summary>
    public const int Hooks = 3;

    public static readonly string[] Breads = { "bread", "sweet_bun" };
    public static readonly string[] Vegetables = { "radish", "potato", "carrot", "pumpkin", "frost_kale", "tomato", "beet", "wild_leek" };

    public static bool Is(string id) => id is DriedFish or SilverLure || Array.IndexOf(Breads, id) >= 0 || Array.IndexOf(Vegetables, id) >= 0;

    /// <summary>How much sooner fish bite on it, 0 to 1.</summary>
    public static float Lure(string id) => id == SilverLure ? 0.55f : id == DriedFish ? 0.4f : Array.IndexOf(Breads, id) >= 0 ? 0.2f : 0;

    /// <summary>How much more often the rare fish come up on it.</summary>
    public static float Luck(string id) => id == SilverLure ? 1.1f : id == DriedFish ? 0.6f : Array.IndexOf(Breads, id) >= 0 ? 0.2f : 0;

    /// <summary>The bait the next cast takes from the bag, or null with none.</summary>
    public static string? Pick(Inventory bag)
    {
        if (bag.Count(SilverLure) > 0) return SilverLure;
        if (bag.Count(DriedFish) > 0) return DriedFish;
        return bag.Slots.Where(s => s != null && Is(s.Id)).OrderBy(s => s!.Def.SellPrice).Select(s => s!.Id).FirstOrDefault();
    }

    /// <summary>What hangs on each hook: 0 nothing, 1 a fish still drying, 2 a dried one.</summary>
    public static int Hook(ItemStack? st) => st == null ? 0 : st.Count > DryDays ? 2 : 1;

    /// <summary>The rack's picture: the three hooks, each empty, wet or dry.</summary>
    public static byte Look(ItemStack?[] hooks) => (byte)(Hook(hooks[0]) + 3 * Hook(hooks[1]) + 9 * Hook(hooks[2]));
}
