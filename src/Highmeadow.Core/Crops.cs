using System.Text.Json.Serialization;

namespace Highmeadow.Core;

/// <summary>
/// A kind of crop. A crop passes through <see cref="StageDays"/>.Length growing stages
/// and is ripe once it has finished the last one. It only grows on days it was watered.
/// </summary>
public sealed record CropDef(
    string Id,
    string Name,
    Season[] Seasons,
    int[] StageDays,
    int RegrowDays,
    int SellPrice,
    int SeedPrice,
    int Yield,
    string Description)
{
    /// <summary>From this rank on Bruno has its seeds, and nobody else ever does (see <see cref="ShopGrowth"/>); 0 for what everybody grows.</summary>
    public int Rank { get; init; }

    public int Stages => StageDays.Length;
    public int DaysToMature => StageDays.Sum();
    public bool Regrows => RegrowDays > 0;
    public string SeedId => Id + "_seeds";
    public bool GrowsIn(Season s) => Array.IndexOf(Seasons, s) >= 0;
    public string SeasonText => Seasons.Count() > 2 ? $"{string.Join(", ", Seasons.SkipLast(1))} & {Seasons.Last()}" : string.Join(" & ", Seasons);
}

public static class CropDb
{
    public static readonly IReadOnlyList<CropDef> All = new CropDef[]
    {
        new("radish", "Radish", new[] { Season.Spring }, new[] { 1, 1, 1, 1 }, 0, 40, 15, 1,
            "Crisp and peppery. Ready in no time."),
        new("potato", "Potato", new[] { Season.Spring }, new[] { 1, 2, 2, 1 }, 0, 80, 40, 1,
            "A hearty mountain spud."),
        new("edelweiss", "Edelweiss", new[] { Season.Spring, Season.Summer }, new[] { 2, 2, 2, 1 }, 0, 120, 55, 1,
            "A woolly white star of the high meadows."),
        new("blueberry", "Blueberry", new[] { Season.Summer }, new[] { 2, 3, 3, 4 }, 3, 26, 80, 3,
            "Keeps fruiting every 3 days once ripe."),
        new("sunflower", "Sunflower", new[] { Season.Summer, Season.Fall }, new[] { 1, 2, 3, 2 }, 0, 95, 45, 1,
            "Always turns to face the peaks at dawn."),
        new("pumpkin", "Pumpkin", new[] { Season.Fall }, new[] { 2, 3, 4, 4 }, 0, 320, 100, 1,
            "Slow to grow, but worth every day."),
        new("carrot", "Carrot", new[] { Season.Fall }, new[] { 1, 1, 2, 1 }, 0, 65, 25, 1,
            "Sweet and crunchy."),
        new("frost_kale", "Frost Kale", new[] { Season.Winter }, new[] { 2, 2, 2, 2 }, 0, 140, 60, 1,
            "Grows sweeter after every frost."),
        new("strawberry", "Strawberry", new[] { Season.Spring }, new[] { 1, 2, 2, 3 }, 4, 48, 90, 2,
            "Sweet and red. Fruits every 4 days once ripe."),
        new("tomato", "Tomato", new[] { Season.Summer }, new[] { 2, 2, 3, 3 }, 3, 36, 60, 2,
            "Sun-warmed and juicy. Fruits every 3 days once ripe."),
        new("sugar_cane", "Sugar Cane", new[] { Season.Summer, Season.Fall }, new[] { 2, 2, 3, 3 }, 3, 32, 60, 2,
            "Tall, sweet stalks that grow back every 3 days. Boil them over a fire for sugar."),
        new("wheat", "Wheat", new[] { Season.Summer, Season.Fall }, new[] { 1, 2, 2, 2 }, 0, 22, 15, 3,
            "Golden ears that whisper in the wind. Grind them into flour."),
        new("beet", "Beet", new[] { Season.Fall }, new[] { 1, 2, 2, 1 }, 0, 75, 30, 1,
            "Deep red and earthy. Makes a fine soup."),
        new("hops", "Hops", new[] { Season.Summer, Season.Fall }, new[] { 2, 2, 3, 3 }, 3, 32, 70, 2,
            "Climbing vines heavy with green cones. Brew them with wheat into beer in a keg."),
        new("tobacco", "Tobacco", new[] { Season.Summer }, new[] { 2, 3, 3, 3 }, 0, 90, 120, 3,
            "Broad leaves that dry to a warm brown. Roll them into cigarettes at a workbench."),
        new("starmelon", "Starmelon", new[] { Season.Spring, Season.Summer, Season.Fall }, new[] { 2, 3, 4, 3 }, 0, 640, 260, 1,
            "Night blue outside, with stars on it that really shine. Sweet as anything.") { Rank = 3 },
        new("emberfruit", "Emberfruit", new[] { Season.Summer, Season.Fall, Season.Winter }, new[] { 3, 3, 4, 4 }, 5, 460, 900, 2,
            "It glows on the bush like a coal, and the snow round it melts. Fruits every 5 days once ripe. Eaten, one keeps you warm: fire hardly hurts you and your spells burn brighter for six hours.") { Rank = 5 },
    };

    /// <summary>What everybody grows: all but the rare ones that only Bruno has the seeds of.</summary>
    public static readonly IReadOnlyList<CropDef> Usual = All.Where(c => c.Rank == 0).ToList();

    static readonly Dictionary<string, CropDef> ById = All.ToDictionary(c => c.Id);

    public static CropDef Get(string id) =>
        ById.TryGetValue(id, out var def) ? def : throw new KeyNotFoundException($"Unknown crop '{id}'");

    public static bool Exists(string id) => ById.ContainsKey(id);
}

/// <summary>A crop planted on one tile of soil.</summary>
public sealed class Crop
{
    public string CropId { get; set; } = "";
    public int Stage { get; set; }
    public int DaysInStage { get; set; }
    public bool Dead { get; set; }

    [JsonIgnore] public CropDef Def => CropDb.Get(CropId);
    [JsonIgnore] public bool IsMature => !Dead && Stage >= Def.Stages;

    public Crop() { }

    public Crop(string cropId) => CropId = cropId;

    /// <summary>One that can be picked at once.</summary>
    public static Crop Ripe(CropDef def) => new(def.Id) { Stage = def.Stages };

    /// <summary>One night of growth after a watered day.</summary>
    public void Grow()
    {
        if (Dead || IsMature) return;
        DaysInStage++;
        if (DaysInStage >= Def.StageDays[Stage])
        {
            Stage++;
            DaysInStage = 0;
        }
    }

    /// <summary>After harvesting a regrowing crop, it goes back to its last stage.</summary>
    public void ResetForRegrow()
    {
        Stage = Def.Stages - 1;
        DaysInStage = Math.Max(0, Def.StageDays[^1] - Def.RegrowDays);
    }
}
