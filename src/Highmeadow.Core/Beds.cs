namespace Highmeadow.Core;

/// <summary>
/// Beds to choose from. Each can be made at the workbench and carried into any room, or picked from the board for doing up
/// the house, where it's bought once and is then the farm's for every bed there is.
/// </summary>
public static class Beds
{
    public const string Plain = "bed";

    public static readonly IReadOnlyList<Fitting> All = new Fitting[]
    {
        new(Plain, "Patchwork Bed", 0), new("bed_hay", "Hay Nest", 80), new("bed_blue", "Bluebird Bed", 250), new("bed_rose", "Rosebud Bed", 300),
        new("bed_log", "Log Bed", 300), new("bed_sheep", "Sheep Bed", 450), new("bed_brass", "Brass Bed", 450), new("bed_shroom", "Toadstool Bed", 500),
        new("bed_pumpkin", "Pumpkin Bed", 500), new("bed_boat", "Boat Bed", 550), new("bed_poster", "Four-Poster", 900), new("bed_coffin", "Crypt Bed", 900),
        new("bed_ice", "Ice Bed", 1000), new("bed_moon", "Moon Bed", 1200), new("bed_dragon", "Dragon Bed", 2000), new("bed_royal", "King's Bed", 3000),
    };

    public static bool Is(string? id) => id == Plain || id != null && id.StartsWith("bed_", StringComparison.Ordinal);

    /// <summary>The beds that stand in a room of a house, or in the whole of it: which tile each is on.</summary>
    public static List<(int X, int Y)> In(World room, BuildingKind kind, Wing? wing = null)
    {
        var found = new List<(int, int)>();
        for (int y = 0; y < room.Height; y++)
            for (int x = room.MinX; x < room.Width; x++)
                if (room.ObjectAt(x, y) is { Type: ObjType.Placed } o && Is(o.Item) && (wing == null || HomePlans.WingAt(kind, x) == wing)) found.Add((x, y));
        return found;
    }

    /// <summary>Whether a bed's look is the farm's already, or costs nothing.</summary>
    public static bool Owned(GameState s, Fitting bed) => HomePlans.Owned(s, "bed", bed);

    /// <summary>Changes the beds in a room (or everywhere in the house) for this one, buying it if need be. False if there isn't the gold for it.</summary>
    public static bool Change(GameState s, World room, BuildingKind kind, Wing? wing, string id)
    {
        var bed = All.FirstOrDefault(b => b.Id == id) ?? All[0];
        var beds = In(room, kind, wing);
        if (beds.Count == 0) return false;
        if (!Owned(s, bed))
        {
            if (s.Gold < bed.Price) return false;
            s.Gold -= bed.Price;
            s.Outdoors.Layout.Fittings.Add("bed:" + bed.Id);
        }
        foreach (var (x, y) in beds) room.ObjectAt(x, y) = WorldObject.Placed(bed.Id);
        return true;
    }
}
