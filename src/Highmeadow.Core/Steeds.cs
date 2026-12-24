namespace Highmeadow.Core;

/// <summary>A horse's colour.</summary>
public sealed record Coat(string Id, string Name, int Price, string About);

/// <summary>Something a horse wears: so much of a blow it keeps off its rider, and so hard it hits whatever it runs down.</summary>
public sealed record Barding(string Id, string Name, int Price, int Guard, int Ram, string About, Station At, params (string Item, int Count)[] Needs);

/// <summary>Somebody's horse. It belongs to its farmer.</summary>
public sealed class Steed
{
    public int Id { get; set; }
    public string Coat { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>What it's wearing, or null for only a saddle.</summary>
    public string? Barding { get; set; }

    [System.Text.Json.Serialization.JsonIgnore] public Coat Def => Steeds.CoatOf(Coat);
    [System.Text.Json.Serialization.JsonIgnore] public Barding? Wears => Steeds.BardingOf(Barding);
}

/// <summary>
/// Horses: sixteen colours of them and sixteen sorts of armour. A farmer can have several, and one of them comes when it's
/// whistled for. On its back you're quick, it jumps fences, and with armour on it runs small monsters down.
/// </summary>
public static class Steeds
{
    public const int Most = 8;

    /// <summary>How much faster than on foot, at a walk and at a gallop.</summary>
    public const float Walks = 1.55f, Gallops = 1.9f;

    public static readonly IReadOnlyList<Coat> Coats = new Coat[]
    {
        new("bay", "Bay", 3000, "Brown, with a black mane and black socks. As horses are."),
        new("chestnut", "Chestnut", 3000, "Red as a fox, and as fond of apples."),
        new("piebald", "Piebald", 3500, "Black and white in big patches. Half of him looks clean."),
        new("skewbald", "Skewbald", 3500, "Brown and white. Every side is a different horse."),
        new("grey", "Dapple Grey", 4000, "Like rain on a pond."),
        new("dun", "Dun", 3500, "The colour of a dry field, with a dark stripe down the back."),
        new("black", "Black", 4500, "At night there's only the sound of him."),
        new("white", "White", 4500, "Shows every spot of mud, and looks for more."),
        new("palomino", "Palomino", 5000, "Gold, with a mane like cream."),
        new("cream", "Cream", 4500, "Blue eyes and a pink nose. Mind the sun."),
        new("roan", "Blue Roan", 5000, "Slate blue, with a dark head. Not a paint pot in sight."),
        new("strawberry", "Strawberry Roan", 5000, "Pink, if you're honest. He'd rather you weren't."),
        new("spotted", "Spotted", 5500, "Somebody shook a brush over her."),
        new("silver", "Silver", 6500, "Dark, with a mane like moonlight on water."),
        new("golden", "Golden Mare", 9000, "Shines like a new coin, even in the rain."),
        new("night", "Night Mare", 12000, "Midnight blue, with stars. She's perfectly nice. It's only the name."),
    };

    public static readonly IReadOnlyList<Barding> Bardings = new Barding[]
    {
        new("barding_plaid", "Plaid Rug", 250, 4, 2, "Red and green checks. Warm, and that's about all.", Station.Loom, ("wool", 3)),
        new("barding_garland", "Festival Garland", 300, 4, 2, "Flowers from ears to tail. Half of them will be eaten.", Station.Hand, ("fiber", 25), ("wool", 1)),
        new("barding_quilt", "Quilted Rug", 500, 8, 3, "Blue, stitched in diamonds, and thick enough for a nip.", Station.Loom, ("wool", 5), ("fiber", 10)),
        new("barding_wood", "Bark Armour", 500, 10, 5, "Bark and willow. Woodpeckers are a worry.", Station.Workbench, ("wood", 40), ("fiber", 15)),
        new("barding_copper", "Copper Armour", 900, 14, 7, "Goes green in the rain. It suits a horse.", Station.Workbench, ("copper_bar", 8), ("wool", 2)),
        new("barding_bronze", "Bronze Armour", 1300, 18, 9, "Scales, like a carp's. Rattles at a trot.", Station.Workbench, ("bronze_bar", 8), ("wool", 2)),
        new("barding_bone", "Bone Armour", 1600, 20, 13, "Out of a crypt. Nobody asks to stroke this horse.", Station.Workbench, ("bone", 30), ("fiber", 10)),
        new("barding_iron", "Iron Armour", 1800, 22, 12, "Plate from nose to tail. Doors get out of the way.", Station.Workbench, ("iron_bar", 10), ("wool", 2)),
        new("barding_tourney", "Tourney Drapes", 2200, 18, 10, "Red and white, down to the hooves, as at a joust.", Station.Loom, ("wool", 8), ("silk", 4), ("iron_bar", 2)),
        new("barding_silver", "Silver Armour", 3000, 26, 15, "Ghosts don't care for it.", Station.Workbench, ("silver_bar", 10), ("wool", 3)),
        new("barding_gold", "Golden Armour", 4500, 28, 16, "Heavy, soft and splendid.", Station.Workbench, ("gold_bar", 10), ("wool", 3)),
        new("barding_ember", "Ember Armour", 6000, 32, 24, "Black plates with a glow in the cracks. Warm in winter.", Station.Workbench, ("obsidian", 8), ("iron_bar", 6), ("coal", 10)),
        new("barding_ice", "Ice Armour", 6000, 34, 20, "Clear as glass and it won't melt. The horse has been asked: it's fine.", Station.Workbench, ("crystal", 6), ("silver_bar", 5), ("snowball", 20)),
        new("barding_diamond", "Diamond Armour", 9000, 38, 22, "You'll be seen coming. From the next valley.", Station.Workbench, ("diamond", 6), ("silver_bar", 6)),
        new("barding_mithril", "Mithril Armour", 12000, 44, 28, "Light as a shirt, and there's nothing that goes through it.", Station.Workbench, ("mithril_bar", 10), ("silk", 4)),
        new("barding_royal", "King's Armour", 15000, 48, 30, "Blue velvet, gold plate and a plume. Bow a little when you get off.", Station.Workbench, ("mithril_bar", 6), ("gold_bar", 10), ("silk", 10)),
    };

    static readonly Dictionary<string, Barding> BardingById = Bardings.ToDictionary(b => b.Id);
    public static Coat CoatOf(string? id) => Coats.FirstOrDefault(c => c.Id == id) ?? Coats[0];
    public static Barding? BardingOf(string? id) => id != null ? BardingById.GetValueOrDefault(id) : null;
    public static bool IsBarding(string? id) => id != null && BardingById.ContainsKey(id);

    internal static IEnumerable<Recipe> Recipes() => Bardings.Select(b => new Recipe(b.Id, 1, b.At, b.Needs.Select(n => new Need(n.Item, n.Count)).ToArray()));

    static readonly string[] Names = { "Bella", "Storm", "Clover", "Duke", "Hedwig", "Pepper", "Falada", "Sorrel", "Barnaby", "Freya", "Conker", "Misty", "Oats", "Boreas", "Juniper", "Sir Gallop" };

    /// <summary>The one that comes when it's whistled for.</summary>
    public static Steed? Now(GameState s) => s.Steeds.FirstOrDefault(h => h.Id == s.SteedNow) ?? s.Steeds.FirstOrDefault();

    /// <summary>A name none of the others has.</summary>
    public static string NameFor(GameState s)
    {
        var free = Names.Where(n => s.Steeds.All(h => h.Name != n)).ToList();
        return free[s.Rng.Next(free.Count)];
    }

    /// <summary>Buys a horse, and it's the one that comes from now on. Null if there isn't the gold for it, or the stable's full.</summary>
    public static Steed? Buy(GameState s, Coat coat)
    {
        if (s.Steeds.Count >= Most || !s.IsCreative && s.Gold < coat.Price) return null;
        if (!s.IsCreative) s.Gold -= coat.Price;
        var steed = new Steed { Id = s.Steeds.Select(h => h.Id).DefaultIfEmpty(0).Max() + 1, Coat = coat.Id, Name = NameFor(s) };
        s.Steeds.Add(steed);
        s.SteedNow = steed.Id;
        return steed;
    }

    /// <summary>Puts armour from the bag on a horse; what it had on goes back into the bag. False if it isn't in there.</summary>
    public static bool Dress(GameState s, Steed steed, string id)
    {
        if (!IsBarding(id) || steed.Barding == id || s.Inventory.Count(id) == 0) return false;
        s.Inventory.Remove(id, 1);
        if (steed.Barding is { } old) s.Inventory.Add(old, 1);
        steed.Barding = id;
        return true;
    }

    /// <summary>Takes it off again. False if there's no room for it in the bag.</summary>
    public static bool Undress(GameState s, Steed steed)
    {
        if (steed.Barding is not { } old || s.Inventory.Add(old, 1) > 0) return false;
        steed.Barding = null;
        return true;
    }

    /// <summary>What's left of a blow to somebody on this horse.</summary>
    public static int Through(Steed? steed, int damage) => steed?.Wears is { } b && damage > 0 ? Math.Max(1, (int)MathF.Round(damage * (100 - b.Guard) / 100f)) : damage;
}
