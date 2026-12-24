namespace Highmeadow.Core;

/// <summary>
/// Pumps, water channels and sprinklers. A pump standing beside a lake, a stream or the well fills
/// every channel joined to it, and each sprinkler on that water waters the soil around it every morning.
/// Each part's Variant says which neighbours it joins (1 north, 2 east, 4 south, 8 west) and,
/// with 16, whether water reaches it.
/// </summary>
public static class Irrigation
{
    public const string Pump = "pump", Pipe = "pipe", Sprinkler = "sprinkler", IronSprinkler = "iron_sprinkler";
    public const byte North = 1, East = 2, South = 4, West = 8, Wet = 16;

    static readonly (int Dx, int Dy, byte Bit)[] Sides = { (0, -1, North), (1, 0, East), (0, 1, South), (-1, 0, West) };

    public static bool IsPart(string? id) => id is Pump or Pipe or Sprinkler or IronSprinkler;
    public static bool IsPart(in WorldObject o) => o.Type == ObjType.Placed && IsPart(o.Item);
    public static bool IsSprinkler(string? id) => id is Sprinkler or IronSprinkler;

    /// <summary>How many tiles out a sprinkler reaches: 1 waters the 8 around it, 2 the 24.</summary>
    public static int Reach(string? id) => id switch { Sprinkler => 1, IronSprinkler => 2, _ => 0 };

    public static bool IsWet(in WorldObject o) => IsPart(o) && (o.Variant & Wet) != 0;

    /// <summary>A pump draws water only from a lake, a stream or the well right beside it; in a greenhouse, from its rain barrel.</summary>
    public static bool HasSource(World w, int x, int y)
    {
        foreach (var (dx, dy, _) in Sides)
        {
            int nx = x + dx, ny = y + dy;
            if (!w.InBounds(nx, ny)) continue;
            if (w.GroundAt(nx, ny) == Ground.Water || w.BuildingAt(nx, ny)?.Kind == BuildingKind.Well) return true;
            if (w.IsGreenhouse && w.ObjectAt(nx, ny) is { Type: ObjType.Placed, Item: "rain_barrel" }) return true;
        }
        return false;
    }

    /// <summary>
    /// Works out again which parts join up and which have water. Call after a part is placed or taken away.
    /// Returns the sprinklers that have just got water, so they can show it off.
    /// </summary>
    public static List<(int X, int Y)> Refresh(World w)
    {
        var fresh = new List<(int X, int Y)>();
        if (w.IsInterior && !w.IsGreenhouse) return fresh;
        var wasWet = new HashSet<int>();
        var queue = new Queue<int>();
        var reached = new bool[w.Objects.Length];
        for (int i = 0; i < w.Objects.Length; i++)
        {
            ref var o = ref w.Objects[i];
            if (!IsPart(o)) continue;
            if ((o.Variant & Wet) != 0) wasWet.Add(i);
            int x = w.XOf(i), y = w.YOf(i);
            byte joins = 0;
            foreach (var (dx, dy, bit) in Sides)
                if (w.InBounds(x + dx, y + dy) && IsPart(w.ObjectAt(x + dx, y + dy))) joins |= bit;
            o.Variant = joins;
            if (o.Item == Pump && HasSource(w, x, y))
            {
                reached[i] = true;
                queue.Enqueue(i);
            }
        }
        // Water runs from each pump along everything joined to it.
        while (queue.Count > 0)
        {
            int i = queue.Dequeue();
            w.Objects[i].Variant |= Wet;
            int x = w.XOf(i), y = w.YOf(i);
            if (IsSprinkler(w.Objects[i].Item) && !wasWet.Contains(i)) fresh.Add((x, y));
            foreach (var (dx, dy, bit) in Sides)
            {
                if ((w.Objects[i].Variant & bit) == 0) continue;
                int j = w.Idx(x + dx, y + dy);
                if (reached[j]) continue;
                reached[j] = true;
                queue.Enqueue(j);
            }
        }
        return fresh;
    }

    /// <summary>The tilled soil a sprinkler at this spot waters.</summary>
    public static IEnumerable<(int X, int Y)> Covers(World w, int x, int y, int reach)
    {
        for (int dy = -reach; dy <= reach; dy++)
            for (int dx = -reach; dx <= reach; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                int tx = x + dx, ty = y + dy;
                if (w.InBounds(tx, ty) && w.Drinks(w.Idx(tx, ty))) yield return (tx, ty);
            }
    }

    /// <summary>Every sprinkler with water waters the soil around it. Returns how many patches got wet.</summary>
    public static int WaterSoil(World w)
    {
        if (w.IsInterior && !w.IsGreenhouse) return 0;
        int n = 0;
        for (int i = 0; i < w.Objects.Length; i++)
        {
            var o = w.Objects[i];
            if (!IsWet(o) || !IsSprinkler(o.Item)) continue;
            n += WaterAround(w, w.XOf(i), w.YOf(i), Reach(o.Item));
        }
        return n;
    }

    /// <summary>Waters the soil around one sprinkler. Returns how many patches were dry.</summary>
    public static int WaterAround(World w, int x, int y, int reach)
    {
        int n = 0;
        foreach (var (tx, ty) in Covers(w, x, y, reach))
        {
            int j = w.Idx(tx, ty);
            if (w.Watered[j]) continue;
            w.Watered[j] = true;
            n++;
        }
        return n;
    }
}
