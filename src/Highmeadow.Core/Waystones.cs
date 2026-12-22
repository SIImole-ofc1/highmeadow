namespace Highmeadow.Core;

/// <summary>A standing stone in the valley, one of the network the farmer can travel between.</summary>
public sealed class Waystone
{
    public int X { get; set; }
    public int Y { get; set; }
    public string Name { get; set; } = "";
    public bool Starred { get; set; }
}

/// <summary>Names for the parts of the valley: home, a village, or the kind of land.</summary>
public static class Places
{
    public static string NameAt(World outdoors, int x, int y)
    {
        var layout = outdoors.Layout;
        // Around the farmer's own doorstep it's home, whoever's land the street in front of it is.
        if (Math.Abs(x - layout.CabinDoorX) <= 6 && Math.Abs(y - layout.CabinDoorY) <= 5) return "Home";
        if (layout.Owns(x, y) && Math.Abs(x - layout.CabinDoorX) < 40) return "Home";
        foreach (var v in layout.Villages)
            if (Math.Abs(x - v.X) < (v.Houses.Count > 1 ? 22 : 8)) return v.Name;
        if (layout.Owns(x, y)) return "Your land";
        return layout.BiomeAt(x) switch
        {
            Biome.PineForest => "Pine forest",
            Biome.BirchGrove => "Birch grove",
            Biome.OakWood => "Old oak wood",
            Biome.Lakeland => "Lakeland",
            Biome.Highlands => "The highlands",
            Biome.Quarry => "The quarry",
            Biome.Flowerfield => "Flower fields",
            Biome.Marsh => "The marsh",
            Biome.MapleWood => "Maple wood",
            Biome.BlossomGrove => "Blossom grove",
            _ => "Open meadow",
        };
    }
}

/// <summary>
/// Waystones: press E at one to travel to any other. Every world has one beside the cabin, and
/// more can be made at the workbench and set anywhere outdoors. Each has a name (from the place
/// it stands, until the farmer renames it) and can be starred to sit at the top of the list.
/// </summary>
public static class Waystones
{
    public const string Id = "waystone";
    public const int MaxName = 18;

    /// <summary>In the order the travel list shows them: starred first, then from west to east.</summary>
    public static List<Waystone> Ordered(GameState s) =>
        s.Waystones.OrderByDescending(w => w.Starred).ThenBy(w => w.X).ThenBy(w => w.Y).ToList();

    public static Waystone? At(GameState s, int x, int y) => s.Waystones.Find(w => w.X == x && w.Y == y);

    /// <summary>The place's name, with a number after it if another stone already has it.</summary>
    public static string DefaultName(GameState s, int x, int y, Waystone? except = null)
    {
        string name = Places.NameAt(s.Outdoors, x, y);
        bool Taken(string n) => s.Waystones.Exists(w => w != except && w.Name == n);
        if (!Taken(name)) return name;
        for (int n = 2; ; n++)
            if (!Taken($"{name} {n}")) return $"{name} {n}";
    }

    /// <summary>A name as typed: trimmed and cut to length. Empty means the place's own name.</summary>
    public static string CleanName(GameState s, Waystone w, string typed)
    {
        var name = new string(typed.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (name.Length > MaxName) name = name[..MaxName].TrimEnd();
        return name.Length > 0 ? name : DefaultName(s, w.X, w.Y, w);
    }

    /// <summary>
    /// Where the farmer arrives: the tile in front of the stone if it's free, or else the nearest
    /// free tile around it.
    /// </summary>
    public static (int X, int Y) Landing(World w, Waystone ws)
    {
        (int, int)[] around = { (0, 1), (-1, 1), (1, 1), (-1, 0), (1, 0), (0, 2), (-2, 1), (2, 1), (0, -1), (-1, -1), (1, -1), (-2, 0), (2, 0) };
        int level = w.InBounds(ws.X, ws.Y) ? w.Level[w.Idx(ws.X, ws.Y)] : 0;
        foreach (var (dx, dy) in around)
        {
            int x = ws.X + dx, y = ws.Y + dy;
            if (w.InBounds(x, y) && w.CanStand(x, y, level)) return (x, y);
        }
        return (ws.X, ws.Y + 1);
    }

    /// <summary>
    /// Keeps the list in step with the stones standing in the valley: entries without a stone are
    /// dropped, and a stone without an entry gets one.
    /// </summary>
    public static void Sync(GameState s)
    {
        var w = s.Outdoors;
        s.Waystones.RemoveAll(ws => !w.InBounds(ws.X, ws.Y) || w.ObjectAt(ws.X, ws.Y) is not { Type: ObjType.Placed, Item: Id });
        for (int y = 0; y < w.Height; y++)
            for (int x = w.MinX; x < w.Width; x++)
                if (w.ObjectAt(x, y) is { Type: ObjType.Placed, Item: Id } && At(s, x, y) == null)
                    s.Waystones.Add(new Waystone { X = x, Y = y, Name = DefaultName(s, x, y) });
    }

    /// <summary>When the farmer's house has moved: the stone that stood by the old doorstep comes along, with its name.</summary>
    public static void MoveHome(GameState s, (int X, int Y) from)
    {
        var w = s.Outdoors;
        var old = s.Waystones.Where(ws => Math.Abs(ws.X - from.X) <= 7 && Math.Abs(ws.Y - from.Y) <= 4 && w.InBounds(ws.X, ws.Y)
            && w.ObjectAt(ws.X, ws.Y) is { Type: ObjType.Placed, Item: Id }).MinBy(ws => Math.Abs(ws.X - from.X) + Math.Abs(ws.Y - from.Y));
        if (old == null || PlaceHome(s) is not { } stone) return;
        (stone.Name, stone.Starred) = (old.Name, old.Starred);
        w.ObjectAt(old.X, old.Y) = default;
        s.Waystones.Remove(old);
    }

    /// <summary>Sets the home stone a few steps from the cabin door, on the other side from the Christmas tree.</summary>
    public static Waystone? PlaceHome(GameState s)
    {
        var w = s.Outdoors;
        var door = w.Layout.CabinDoorFront;
        (int, int)[] tries = { (-3, 1), (-4, 1), (-3, 2), (-4, 2), (-5, 1), (-2, 3), (4, 2), (5, 2), (-6, 2), (3, 3), (-3, 3), (6, 1) };
        foreach (var (dx, dy) in tries)
        {
            int x = door.X + dx, y = door.Y + dy;
            if (!w.InBounds(x, y) || w.GroundAt(x, y) is not (Ground.Grass or Ground.Path) || !w.IsClear(x, y) || w.BuildingAt(x, y) != null) continue;
            if (w.BuildingAt(x, y - 1) is { } b && b.Door == (x, y - 1)) continue;
            w.ObjectAt(x, y) = WorldObject.Placed(Id);
            var ws = new Waystone { X = x, Y = y, Name = "Home", Starred = true };
            s.Waystones.Add(ws);
            return ws;
        }
        return null;
    }
}
