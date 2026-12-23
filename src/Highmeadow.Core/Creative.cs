namespace Highmeadow.Core;

/// <summary>
/// The cheat window's switches for a creative world. They're kept with the world, so they're
/// still set the next time it's loaded. In a survival world they only work for the game's owner (and
/// for whoever the owner hands the cheat window to).
/// </summary>
public sealed class Cheats
{
    /// <summary>Monsters, falls and fire can't hurt the farmer.</summary>
    public bool Unhurt { get; set; } = true;

    /// <summary>How fast the farmer walks and runs, next to usual.</summary>
    public float Speed { get; set; } = 1;

    /// <summary>Flying: over water, cliffs, walls and everything else.</summary>
    public bool Fly { get; set; }

    /// <summary>The clock stands still.</summary>
    public bool StopClock { get; set; }

    /// <summary>No night monsters come out.</summary>
    public bool NoMonsters { get; set; }

    /// <summary>
    /// The owner has opened the cheat window in this (survival) world, so its switches are set on purpose:
    /// until then "can't be hurt" stays off, whatever its creative default.
    /// </summary>
    public bool Used { get; set; }

    public static readonly float[] SpeedChoices = { 0.5f, 1, 1.5f, 2, 3, 4, 6, 8 };

    public Cheats Clone() => (Cheats)MemberwiseClone();
}

/// <summary>What a creative world hands out: every item there is, in an order that's easy to browse.</summary>
public static class Creative
{
    /// <summary>Gold in a creative world: as good as endless, and topped up whenever it's spent.</summary>
    public const int Gold = 9_999_999;

    /// <summary>The kinds of thing in the cheat window's item list, in order.</summary>
    public static readonly (string Name, Func<ItemDef, bool> Is)[] Groups =
    {
        ("All", _ => true),
        ("Tools", d => d.Kind is ItemKind.Tool or ItemKind.Weapon),
        ("Seeds and crops", d => d.Kind is ItemKind.Seed or ItemKind.Crop or ItemKind.Forage),
        ("Food", d => d.Kind is ItemKind.Food or ItemKind.Fish or ItemKind.Meat or ItemKind.AnimalProduct),
        ("Materials", d => d.Kind == ItemKind.Resource),
        ("Things to place", d => d.Kind == ItemKind.Placeable),
        ("Clothes", d => d.Kind == ItemKind.Clothing),
        ("One of a kind", d => ItemDb.IsUnique(d.Id)),
    };

    /// <summary>Every item, grouped by kind and then by name, filtered by a search word (any part of the name).</summary>
    public static List<ItemDef> Items(int group, string search)
    {
        var (_, isIn) = Groups[Math.Clamp(group, 0, Groups.Length - 1)];
        search = search.Trim();
        return ItemDb.All
            .Where(d => d.Kind != ItemKind.Animal && d.Place is not { Fixture: true } && isIn(d))
            .Where(d => search.Length == 0 || d.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || d.Id.Contains(search, StringComparison.OrdinalIgnoreCase))
            .OrderBy(d => d.Kind).ThenBy(d => d.Name, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Gives the farmer something from the cheat window: a full stack in the bag, or for clothes, one in
    /// the wardrobe. Returns how many were given.
    /// </summary>
    public static int Give(GameState s, ItemDef d, bool one)
    {
        if (d.Kind == ItemKind.Clothing)
            return s.OwnedClothes.Add(d.Id) ? 1 : 0;
        int n = one ? 1 : d.MaxStack;
        return n - s.Inventory.Add(d.Id, n);
    }

    /// <summary>Every piece of clothing into the wardrobe.</summary>
    public static int AllClothes(GameState s) => ClothingDb.All.Count(c => s.OwnedClothes.Add(c.Id));
}
