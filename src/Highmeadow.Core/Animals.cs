namespace Highmeadow.Core;

public enum AnimalKind { Chicken, Sheep, Cow }

/// <summary>A farm animal living in a coop or barn.</summary>
public sealed class Animal
{
    public const int PerBuilding = 4;
    public const int DaysToGrow = 2;

    static readonly string[] NamePool =
    {
        "Clover", "Biscuit", "Maple", "Juniper", "Pip", "Hazel", "Thistle", "Bramble", "Nutmeg", "Willow",
        "Moss", "Pebble Jr.", "Fern", "Acorn", "Dumpling", "Saffron", "Barley", "Poppy", "Wren", "Tansy",
    };

    public int Id { get; set; }
    public AnimalKind Kind { get; set; }
    public string Name { get; set; } = "";

    /// <summary>The building it lives in.</summary>
    public int Home { get; set; }

    public int Hearts { get; set; }
    public bool PettedToday { get; set; }

    /// <summary>Days since it came to the farm.</summary>
    public int Days { get; set; }

    public bool Grown => Days >= DaysToGrow;

    public string Product => Kind switch
    {
        AnimalKind.Chicken => "egg",
        AnimalKind.Sheep => "wool",
        _ => "milk",
    };

    /// <summary>Sheep only grow a full fleece every third day.</summary>
    public int ProduceEvery => Kind == AnimalKind.Sheep ? 3 : 1;

    public BuildingKind HomeKind => Kind == AnimalKind.Chicken ? BuildingKind.Coop : BuildingKind.Barn;

    public static AnimalKind? KindFor(string shopItem) => shopItem switch
    {
        "chick" => AnimalKind.Chicken,
        "lamb" => AnimalKind.Sheep,
        "calf" => AnimalKind.Cow,
        _ => null,
    };

    public static string RandomName(Random rng, IEnumerable<Animal> taken)
    {
        var used = taken.Select(a => a.Name).ToHashSet();
        var free = NamePool.Where(n => !used.Contains(n)).ToList();
        return free.Count > 0 ? free[rng.Next(free.Count)] : NamePool[rng.Next(NamePool.Length)] + " II";
    }
}

/// <summary>A travelling merchant who drives their wagon along the valley road today.</summary>
public sealed class MerchantVisit
{
    public const int Arrives = 8 * 60;
    public const int Leaves = 18 * 60;

    static readonly string[] NamePool =
    {
        "Mira the Tailor", "Old Tobin", "Sella of the Roads", "Garrick Vane", "Ysolde", "Brannoch", "Wendeline", "Corvin Ashby",
    };

    public string Name { get; set; } = "";

    /// <summary>Seed for how the merchant looks and what their horse and wagon look like.</summary>
    public int LookSeed { get; set; }

    public List<string> Stock { get; set; } = new();

    /// <summary>
    /// Rolls whether a merchant comes tomorrow and what they bring. They come about every other day,
    /// and never stay away more than three days.
    /// </summary>
    public static MerchantVisit? Roll(Random rng, int daysSinceLast, IReadOnlySet<string> owned, Season season)
    {
        if (daysSinceLast < 3 && rng.NextDouble() > 0.45) return null;

        var v = new MerchantVisit { Name = NamePool[rng.Next(NamePool.Length)], LookSeed = rng.Next() };
        var clothes = ClothingDb.All.Where(c => !c.Starter && !c.Sewn && !c.Magic && !c.Found && !owned.Contains(c.Id)).OrderBy(_ => rng.Next()).Take(6);
        v.Stock.AddRange(clothes.Select(c => c.Id));

        var curios = new List<string> { "crystal", "iron_bar", "copper_bar", "painting", "lamp_post", "coal" };
        var next = CropDb.All.Where(c => c.GrowsIn(season.Next()) && !c.GrowsIn(season)).Select(c => c.SeedId);
        curios.AddRange(next);
        v.Stock.AddRange(curios.OrderBy(_ => rng.Next()).Take(3));
        return v;
    }

    /// <summary>What the merchant charges: curios cost more on the road.</summary>
    public static int PriceOf(ItemDef def) => def.BuyPrice > 0 ? def.BuyPrice : Math.Max(10, def.SellPrice * 3);
}
