namespace Highmeadow.Core;

public enum Ground : byte { Backdrop, Grass, Path, Tilled, Water }

public enum ObjType : byte
{
    None, Pine, Birch, Stump, Rock, Boulder, Weed, Twig, Flower, Fence, Lantern, Bush, Bench, Forage, Lilypad,
}

/// <summary>Something standing on a tile: a tree, a rock, a weed, a lantern...</summary>
public struct WorldObject
{
    public ObjType Type;
    public byte Variant;
    public sbyte Hp;
    public string? Item; // for forage

    public readonly bool IsEmpty => Type == ObjType.None;

    public static WorldObject Of(ObjType type, int variant = 0, int hp = 1, string? item = null) =>
        new() { Type = type, Variant = (byte)variant, Hp = (sbyte)hp, Item = item };
}

public enum BuildingKind { Cabin, Stall, ShippingBin, Well }

public sealed class Building
{
    public BuildingKind Kind { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int W { get; set; }
    public int H { get; set; }

    public Building() { }

    public Building(BuildingKind kind, int x, int y, int w, int h)
    {
        Kind = kind;
        X = x;
        Y = y;
        W = w;
        H = h;
    }

    public bool Contains(int x, int y) => x >= X && x < X + W && y >= Y && y < Y + H;
}

public readonly record struct TileRect(int X, int Y, int W, int H)
{
    public bool Contains(int x, int y) => x >= X && x < X + W && y >= Y && y < Y + H;
}

/// <summary>The meadow: a grid of ground tiles, with objects, crops and buildings on top.</summary>
public sealed class World
{
    public const int Tile = 16;

    public int Width { get; }
    public int Height { get; }

    /// <summary>First walkable row. Rows above it are open sky with the mountains behind.</summary>
    public int Horizon { get; }

    public Ground[] Ground { get; }
    public bool[] Watered { get; }
    public WorldObject[] Objects { get; }
    public Crop?[] Crops { get; }
    public List<Building> Buildings { get; } = new();

    /// <summary>The cleared farmland next to the cabin.</summary>
    public TileRect Farm { get; set; }

    readonly int[] _buildingAt;

    public World(int width, int height, int horizon)
    {
        Width = width;
        Height = height;
        Horizon = horizon;
        Ground = new Ground[width * height];
        Watered = new bool[width * height];
        Objects = new WorldObject[width * height];
        Crops = new Crop?[width * height];
        _buildingAt = new int[width * height];
        Array.Fill(_buildingAt, -1);
    }

    public int Idx(int x, int y) => y * Width + x;
    public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    public Ground GroundAt(int x, int y) => InBounds(x, y) ? Ground[Idx(x, y)] : Core.Ground.Backdrop;
    public void SetGround(int x, int y, Ground g) => Ground[Idx(x, y)] = g;
    public ref WorldObject ObjectAt(int x, int y) => ref Objects[Idx(x, y)];
    public Crop? CropAt(int x, int y) => InBounds(x, y) ? Crops[Idx(x, y)] : null;
    public bool IsWatered(int x, int y) => InBounds(x, y) && Watered[Idx(x, y)];

    public Building? BuildingAt(int x, int y)
    {
        if (!InBounds(x, y)) return null;
        int b = _buildingAt[Idx(x, y)];
        return b >= 0 ? Buildings[b] : null;
    }

    public void AddBuilding(Building b)
    {
        Buildings.Add(b);
        int index = Buildings.Count - 1;
        for (int y = b.Y; y < b.Y + b.H; y++)
            for (int x = b.X; x < b.X + b.W; x++)
                if (InBounds(x, y)) _buildingAt[Idx(x, y)] = index;
    }

    public Building? FindBuilding(BuildingKind kind) => Buildings.FirstOrDefault(b => b.Kind == kind);

    public static bool IsSolidObject(ObjType t) => t is ObjType.Pine or ObjType.Birch or ObjType.Stump or ObjType.Rock
        or ObjType.Boulder or ObjType.Fence or ObjType.Lantern or ObjType.Bush or ObjType.Bench;

    public bool IsSolid(int x, int y)
    {
        if (!InBounds(x, y)) return true;
        int i = Idx(x, y);
        var g = Ground[i];
        if (g == Core.Ground.Backdrop || g == Core.Ground.Water) return true;
        if (IsSolidObject(Objects[i].Type)) return true;
        return _buildingAt[i] >= 0;
    }

    /// <summary>Nothing on the tile: no object, crop or building.</summary>
    public bool IsClear(int x, int y)
    {
        if (!InBounds(x, y)) return false;
        int i = Idx(x, y);
        return Objects[i].IsEmpty && Crops[i] == null && _buildingAt[i] < 0;
    }

    public bool IsNearBuildingOrPath(int x, int y, int radius)
    {
        for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (!InBounds(nx, ny)) continue;
                if (BuildingAt(nx, ny) != null || Ground[Idx(nx, ny)] == Core.Ground.Path) return true;
            }
        return false;
    }
}
