namespace Highmeadow.Core;

/// <summary>
/// Builds the starting meadow. The layout is hand-placed (cabin, farm, pond, stall, paths);
/// trees, rocks and flowers are scattered from a seed.
/// </summary>
public static class WorldGen
{
    public const int Width = 80;
    public const int Height = 34;
    public const int Horizon = 9;

    /// <summary>Tile just below the cabin door, where the farmer wakes up.</summary>
    public static readonly (int X, int Y) CabinDoorFront = (7, 13);

    public static readonly TileRect FarmRect = new(15, 11, 22, 10);
    public static readonly TileRect PreTilled = new(16, 12, 5, 3);

    const int PathTop = 22;

    public static World Create(int seed)
    {
        var rng = new Random(seed);
        var w = new World(Width, Height, Horizon) { Farm = FarmRect };

        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                w.SetGround(x, y, y < Horizon ? Ground.Backdrop : Ground.Grass);

        CarvePond(w, rng);
        CarvePaths(w);

        w.AddBuilding(new Building(BuildingKind.Cabin, 5, 10, 4, 3));
        w.AddBuilding(new Building(BuildingKind.ShippingBin, 10, 12, 1, 1));
        w.AddBuilding(new Building(BuildingKind.Well, 12, 11, 2, 1));
        w.AddBuilding(new Building(BuildingKind.Stall, 38, 19, 3, 2));

        // Decorations that belong to the layout.
        foreach (var (lx, ly) in new[] { (9, 15), (14, 21), (27, 21), (37, 21), (41, 21), (49, 21), (63, 21), (72, 24) })
            w.ObjectAt(lx, ly) = WorldObject.Of(ObjType.Lantern);
        w.ObjectAt(59, 20) = WorldObject.Of(ObjType.Bench, 0);
        w.ObjectAt(60, 20) = WorldObject.Of(ObjType.Bench, 1);

        PlaceHorizonEdge(w, rng);
        PlaceBorderForest(w, rng);
        PlaceLilypads(w, rng);

        // Starting soil.
        for (int y = PreTilled.Y; y < PreTilled.Y + PreTilled.H; y++)
            for (int x = PreTilled.X; x < PreTilled.X + PreTilled.W; x++)
                w.SetGround(x, y, Ground.Tilled);

        ScatterFarmDebris(w, rng);
        ScatterWilds(w, rng);
        return w;
    }

    static void CarvePond(World w, Random rng)
    {
        const double cx = 56.5, cy = 15.2, rx = 6.6, ry = 4.1;
        for (int y = Horizon + 1; y < PathTop - 1; y++)
            for (int x = 48; x < 66; x++)
            {
                double dx = (x + 0.5 - cx) / rx, dy = (y + 0.5 - cy) / ry;
                double wobble = Math.Sin(x * 1.7 + y * 0.9) * 0.08 + rng.NextDouble() * 0.04;
                if (dx * dx + dy * dy <= 1.0 - wobble) w.SetGround(x, y, Ground.Water);
            }
    }

    static void CarvePaths(World w)
    {
        for (int x = 2; x < Width - 6; x++)
        {
            w.SetGround(x, PathTop, Ground.Path);
            w.SetGround(x, PathTop + 1, Ground.Path);
        }
        for (int y = CabinDoorFront.Y; y < PathTop; y++)
        {
            w.SetGround(7, y, Ground.Path);
            w.SetGround(8, y, Ground.Path);
        }
        for (int x = 38; x <= 40; x++) w.SetGround(x, 21, Ground.Path);
        for (int y = 20; y < PathTop; y++)
        {
            w.SetGround(55, y, Ground.Path);
            w.SetGround(56, y, Ground.Path);
        }
    }

    static void PlaceHorizonEdge(World w, Random rng)
    {
        int y = Horizon;
        for (int x = 2; x < Width - 2; x++)
        {
            if (x is >= 4 and <= 9) continue; // behind the cabin
            if (w.GroundAt(x, y) != Ground.Grass) continue;
            double r = rng.NextDouble();
            w.ObjectAt(x, y) = r < 0.12
                ? WorldObject.Of(ObjType.Pine, rng.Next(3), 6)
                : WorldObject.Of(ObjType.Fence);
        }
    }

    static void PlaceBorderForest(World w, Random rng)
    {
        for (int y = Horizon; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                bool edge = x < 2 || x >= Width - 2 || y >= Height - 2;
                bool fringe = !edge && (x < 4 || x >= Width - 4 || y >= Height - 4) && rng.NextDouble() < 0.45;
                if (!edge && !fringe) continue;
                if (w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y)) continue;
                if (y == PathTop || y == PathTop + 1) continue;
                bool birch = rng.NextDouble() < 0.25;
                w.ObjectAt(x, y) = WorldObject.Of(birch ? ObjType.Birch : ObjType.Pine, rng.Next(3), birch ? 5 : 6);
            }
    }

    static void PlaceLilypads(World w, Random rng)
    {
        int placed = 0;
        for (int tries = 0; tries < 200 && placed < 6; tries++)
        {
            int x = rng.Next(48, 66), y = rng.Next(Horizon + 1, PathTop);
            if (w.GroundAt(x, y) != Ground.Water || !w.ObjectAt(x, y).IsEmpty) continue;
            // keep lilypads off the shore so the pond edge stays clean
            if (w.GroundAt(x - 1, y) != Ground.Water || w.GroundAt(x + 1, y) != Ground.Water ||
                w.GroundAt(x, y - 1) != Ground.Water || w.GroundAt(x, y + 1) != Ground.Water) continue;
            w.ObjectAt(x, y) = WorldObject.Of(ObjType.Lilypad, rng.Next(3));
            placed++;
        }
    }

    static void ScatterFarmDebris(World w, Random rng)
    {
        var f = w.Farm;
        for (int y = f.Y; y < f.Y + f.H; y++)
            for (int x = f.X; x < f.X + f.W; x++)
            {
                if (w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y)) continue;
                if (IsNearPreTilled(x, y)) continue;
                double r = rng.NextDouble();
                if (r < 0.10) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Weed, rng.Next(3));
                else if (r < 0.15) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Rock, rng.Next(3));
                else if (r < 0.19) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Twig, rng.Next(2));
                else if (r < 0.205) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Boulder, 0, 4);
                else if (r < 0.215) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Stump, 0, 3);
            }
    }

    static bool IsNearPreTilled(int x, int y) =>
        x >= PreTilled.X - 1 && x <= PreTilled.X + PreTilled.W && y >= PreTilled.Y - 1 && y <= PreTilled.Y + PreTilled.H;

    static void ScatterWilds(World w, Random rng)
    {
        for (int y = Horizon + 1; y < Height - 2; y++)
            for (int x = 2; x < Width - 2; x++)
            {
                if (w.Farm.Contains(x, y)) continue;
                if (w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y)) continue;
                if (w.IsNearBuildingOrPath(x, y, 1)) continue;
                if (x == CabinDoorFront.X && y == CabinDoorFront.Y) continue;

                bool east = x >= 64;
                bool south = y > PathTop + 1;
                bool nearPond = x is >= 46 and <= 67 && y < PathTop;
                double treeChance = east ? 0.26 : south ? 0.07 : nearPond ? 0.03 : 0.05;

                double r = rng.NextDouble();
                if (r < treeChance)
                {
                    bool birch = rng.NextDouble() < (east ? 0.35 : 0.5);
                    w.ObjectAt(x, y) = WorldObject.Of(birch ? ObjType.Birch : ObjType.Pine, rng.Next(3), birch ? 5 : 6);
                    continue;
                }
                r = rng.NextDouble();
                if (r < 0.10) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Flower, rng.Next(4));
                else if (r < 0.13) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Weed, rng.Next(3));
                else if (r < 0.15) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Bush, rng.Next(2));
                else if (r < 0.165) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Rock, rng.Next(3));
                else if (r < 0.172) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Boulder, 0, 4);
            }
    }

    /// <summary>A random open grass tile away from the farm, paths and buildings, or null.</summary>
    public static (int X, int Y)? RandomWildTile(World w, Random rng, int tries = 60)
    {
        for (int i = 0; i < tries; i++)
        {
            int x = rng.Next(2, w.Width - 2), y = rng.Next(w.Horizon + 1, w.Height - 2);
            if (w.Farm.Contains(x, y)) continue;
            if (w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y)) continue;
            if (w.IsNearBuildingOrPath(x, y, 1)) continue;
            return (x, y);
        }
        return null;
    }
}
