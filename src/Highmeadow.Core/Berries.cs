namespace Highmeadow.Core;

/// <summary>A kind of berry that grows on bushes, the colours of it (light, middle, dark), and the lands it grows in.</summary>
public sealed record BerryDef(string Id, string Name, int Price, int Energy, string About, uint Light, uint Mid, uint Dark, params Biome[] Lands);

/// <summary>
/// The berries of the valley. What grows on a bush goes by where it stands, in patches, so a bush always bears the same, and
/// what's picked is what was to be seen on it.
/// </summary>
public static class Berries
{
    /// <summary>What recipes ask for that don't mind which.</summary>
    public const string Any = "#berry";

    public static readonly BerryDef[] All =
    {
        new("wild_berries", "Wild Berries", 32, 15, "Red, small and tart. They grow nearly everywhere.", 0xF27A6E, 0xC9353A, 0x8A2230,
            Biome.Meadow, Biome.OakWood, Biome.Lakeland, Biome.Flowerfield, Biome.MapleWood),
        new("bilberry", "Bilberries", 36, 16, "Blue right through, and so is your tongue afterwards.", 0x7C88E8, 0x3F4AB4, 0x262C78,
            Biome.PineForest, Biome.BirchGrove, Biome.Highlands, Biome.Meadow),
        new("raspberry", "Raspberries", 42, 18, "Soft and pink, and gone before you're home.", 0xFFA0B8, 0xE04878, 0x98264E,
            Biome.BirchGrove, Biome.OakWood, Biome.BlossomGrove, Biome.Flowerfield),
        new("blackberry", "Blackberries", 40, 18, "Nearly black, with thorns to match.", 0x8A5AA8, 0x4A2A66, 0x281640,
            Biome.OakWood, Biome.MapleWood, Biome.Lakeland, Biome.Meadow),
        new("cranberry", "Cranberries", 46, 14, "Dark red and sour, from the wet places.", 0xE85868, 0xA01C3C, 0x600E26,
            Biome.Marsh, Biome.Lakeland),
        new("cloudberry", "Cloudberries", 68, 22, "Orange and golden, and never many of them. They like it high up and lonely.", 0xFFD27A, 0xF09A34, 0xB8601C,
            Biome.Highlands, Biome.Quarry, Biome.Marsh, Biome.PineForest),
        new("gooseberry", "Gooseberries", 38, 16, "Green, stripy and hairy. Better than they look.", 0xD8EE8C, 0xA0C24C, 0x64862C,
            Biome.Meadow, Biome.Lakeland, Biome.BlossomGrove, Biome.Flowerfield),
        new("golden_raspberry", "Golden Raspberries", 60, 20, "Yellow as honey, and as sweet.", 0xFFF2A0, 0xF2CC48, 0xB88A24,
            Biome.BlossomGrove, Biome.MapleWood, Biome.BirchGrove),
    };

    static readonly HashSet<string> Ids = new(All.Select(b => b.Id).Concat(new[] { "blueberry", "strawberry" }));

    /// <summary>Whether something counts as a berry in the kitchen (those from the field do, too).</summary>
    public static bool Is(string id) => Ids.Contains(id);

    /// <summary>What grows on a bush here.</summary>
    public static int KindAt(World w, int x, int y)
    {
        var land = w.Layout.BiomeAt(x);
        int n = 0;
        foreach (var b in All) if (Array.IndexOf(b.Lands, land) >= 0) n++;
        if (n == 0) return 0;
        int pick = (int)((uint)Seeds.Mix((int)Math.Floor(x / 9.0), y / 7, 4145) % (uint)n);
        for (int i = 0; i < All.Length; i++)
            if (Array.IndexOf(All[i].Lands, land) >= 0 && pick-- == 0) return i;
        return 0;
    }

    public static BerryDef At(World w, int x, int y) => All[KindAt(w, x, y)];
}
