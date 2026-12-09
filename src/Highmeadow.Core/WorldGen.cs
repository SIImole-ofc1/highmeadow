namespace Highmeadow.Core;

/// <summary>
/// Builds the valley. It is wide and shallow, so the mountains stay in sight:
/// Whisperwood and its lake in the west, the farm in the middle, the flower meadows and
/// the lookout hill, then the highlands and the quarry in the east, with a road along the bottom.
/// The layout is hand-placed; trees, flowers, rocks and ores are scattered from the seed.
/// </summary>
public static class WorldGen
{
    public const int Width = 200;
    public const int Height = 26;
    public const int Horizon = 4;

    /// <summary>The valley road: two rows of path running the whole width.</summary>
    public const int RoadY = 20;

    /// <summary>Tile just below the cabin door.</summary>
    public static readonly (int X, int Y) CabinDoorFront = (42, 9);

    public static readonly TileRect FarmRect = new(49, 8, 24, 10);
    public static readonly TileRect PreTilled = new(51, 9, 5, 3);

    // Raised ground. The cliff face runs along the row below each rectangle.
    public static readonly TileRect WestRidge = new(3, Horizon, 28, 5);
    public static readonly TileRect Lookout = new(88, Horizon, 10, 4);
    public static readonly TileRect Highlands = new(122, Horizon, 55, 9);
    public static readonly TileRect Quarry = new(140, Horizon, 31, 4);

    /// <summary>Where the travelling merchants park their wagon.</summary>
    public static readonly (int X, int Y) MerchantStop = (93, RoadY);

    public static World Create(int seed)
    {
        var rng = new Random(seed);
        var w = new World(Width, Height, Horizon) { Farm = FarmRect };

        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                w.SetGround(x, y, y < Horizon ? Ground.Backdrop : Ground.Grass);

        Plateau(w, rng, WestRidge, 1, 6);
        Plateau(w, rng, Lookout, 1, 92);
        Plateau(w, rng, Highlands, 1, 130, 166);
        Plateau(w, rng, Quarry, 2, 151);
        Gravel(w, rng);

        Pond(w, rng, 20.5, 14.2, 8.6, 3.4);   // Whisperwood lake
        Pond(w, rng, 104.5, 12.4, 5.2, 2.7);  // meadow pond
        CarvePaths(w);

        w.AddBuilding(new Building(BuildingKind.Cabin, 40, 6, 4, 3));
        w.AddBuilding(new Building(BuildingKind.ShippingBin, 45, 8, 1, 1));
        w.AddBuilding(new Building(BuildingKind.Well, 46, 6, 2, 1));
        w.AddBuilding(new Building(BuildingKind.Stall, 80, 17, 3, 2));

        // Lanterns along the road and by the cabin, benches by the pond and on the lookout.
        for (int x = 36; x < Width - 8; x += 14)
            if (w.IsClear(x, RoadY - 1) && w.GroundAt(x, RoadY - 1) == Ground.Grass)
                w.ObjectAt(x, RoadY - 1) = WorldObject.Of(ObjType.Lantern);
        w.ObjectAt(44, 11) = WorldObject.Of(ObjType.Lantern);
        Bench(w, 100, 16);
        Bench(w, 91, 5);

        PlaceHorizonEdge(w, rng);
        PlaceBorderForest(w, rng);
        PlaceWaterPlants(w, rng);

        for (int y = PreTilled.Y; y < PreTilled.Y + PreTilled.H; y++)
            for (int x = PreTilled.X; x < PreTilled.X + PreTilled.W; x++)
                w.SetGround(x, y, Ground.Tilled);

        ScatterFarmDebris(w, rng);
        ScatterWilds(w, rng);
        return w;
    }

    // ───────────────────────── Shaping the land ─────────────────────────

    /// <summary>Raises a rectangle to a level, with a cliff face along the bottom and stairs up it.</summary>
    static void Plateau(World w, Random rng, TileRect r, int level, params int[] stairsX)
    {
        var bottom = new int[r.W];
        int dip = 0;
        for (int i = 0; i < r.W; i++)
        {
            if (i % 4 == 0 && i > 1 && i < r.W - 2 && rng.NextDouble() < 0.55) dip = rng.Next(2);
            bottom[i] = r.Y + r.H - 1 + dip;
        }
        foreach (int sx in stairsX)
            for (int i = sx - r.X - 2; i <= sx - r.X + 3; i++)
                if (i >= 0 && i < r.W) bottom[i] = r.Y + r.H - 1;

        for (int i = 0; i < r.W; i++)
        {
            int x = r.X + i;
            for (int y = r.Y; y <= bottom[i]; y++) w.Level[w.Idx(x, y)] = (byte)level;
            int cy = bottom[i] + 1;
            w.SetGround(x, cy, Ground.Cliff);
            w.Level[w.Idx(x, cy)] = (byte)(level - 1);
        }
        foreach (int sx in stairsX)
            for (int dx = 0; dx < 2; dx++)
            {
                int cy = r.Y + r.H;
                w.SetGround(sx + dx, cy, Ground.Stairs);
                w.Level[w.Idx(sx + dx, cy)] = (byte)(level - 1);
            }
    }

    /// <summary>Bare stony ground up in the quarry.</summary>
    static void Gravel(World w, Random rng)
    {
        for (int y = Horizon; y < Highlands.Y + Highlands.H; y++)
            for (int x = Highlands.X; x < Highlands.X + Highlands.W; x++)
            {
                if (w.GroundAt(x, y) != Ground.Grass) continue;
                bool quarry = w.LevelAt(x, y) == 2;
                double n = Math.Sin(x * 0.37 + y * 0.61) + Math.Sin(x * 0.13 - y * 0.29) + rng.NextDouble() * 0.6;
                if (quarry ? n > -0.9 : x > 136 && n > 0.95) w.SetGround(x, y, Ground.Sand);
            }
    }

    static void Pond(World w, Random rng, double cx, double cy, double rx, double ry)
    {
        for (int y = Horizon + 1; y < RoadY - 1; y++)
            for (int x = (int)(cx - rx - 1); x <= (int)(cx + rx + 1); x++)
            {
                if (w.GroundAt(x, y) != Ground.Grass || w.LevelAt(x, y) != 0) continue;
                if (w.GroundAt(x, y - 1) is Ground.Cliff or Ground.Stairs) continue;
                double dx = (x + 0.5 - cx) / rx, dy = (y + 0.5 - cy) / ry;
                double wobble = Math.Sin(x * 1.7 + y * 0.9) * 0.08 + rng.NextDouble() * 0.05;
                if (dx * dx + dy * dy <= 1.0 - wobble) w.SetGround(x, y, Ground.Water);
            }
    }

    static void CarvePaths(World w)
    {
        for (int x = 0; x < Width; x++)
        {
            w.SetGround(x, RoadY, Ground.Path);
            w.SetGround(x, RoadY + 1, Ground.Path);
        }
        // Cabin door down to the road.
        for (int y = CabinDoorFront.Y; y < RoadY; y++)
        {
            w.SetGround(42, y, Ground.Path);
            w.SetGround(43, y, Ground.Path);
        }
        // In front of the stall.
        for (int x = 80; x <= 82; x++) w.SetGround(x, 19, Ground.Path);
        // Up to the lookout, the highlands and the quarry: a path leads to each staircase.
        PathDown(w, 92, Lookout.Y + Lookout.H + 1);
        PathDown(w, 130, Highlands.Y + Highlands.H + 1);
        PathDown(w, 166, Highlands.Y + Highlands.H + 1);
        PathDown(w, 6, WestRidge.Y + WestRidge.H + 1);
    }

    static void PathDown(World w, int x, int fromY)
    {
        for (int y = fromY; y < RoadY; y++)
            for (int dx = 0; dx < 2; dx++)
                if (w.GroundAt(x + dx, y) == Ground.Grass) w.SetGround(x + dx, y, Ground.Path);
    }

    static void Bench(World w, int x, int y)
    {
        w.ObjectAt(x, y) = WorldObject.Of(ObjType.Bench, 0);
        w.ObjectAt(x + 1, y) = WorldObject.Of(ObjType.Bench, 1);
    }

    static void PlaceHorizonEdge(World w, Random rng)
    {
        int y = Horizon;
        for (int x = 0; x < Width; x++)
        {
            if (w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y)) continue;
            if (x is >= 38 and <= 48) continue; // the view from the cabin
            double r = rng.NextDouble();
            if (w.LevelAt(x, y) > 0)
            {
                if (r < 0.35) w.ObjectAt(x, y) = Tree(rng, 0.1, 0);
                else if (r < 0.5) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Rock, rng.Next(3));
                continue;
            }
            w.ObjectAt(x, y) = r < 0.14 ? Tree(rng, 0.2, 0) : WorldObject.Of(ObjType.Fence);
        }
    }

    static void PlaceBorderForest(World w, Random rng)
    {
        for (int y = Horizon; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                if (y is RoadY or RoadY + 1) continue;
                bool edge = x < 2 || x >= Width - 2 || y >= Height - 2;
                bool fringe = !edge && (x < 4 || x >= Width - 4 || y >= Height - 3) && rng.NextDouble() < 0.5;
                if (!edge && !fringe) continue;
                if (w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y)) continue;
                w.ObjectAt(x, y) = Tree(rng, 0.25, 0.15);
            }
    }

    static void PlaceWaterPlants(World w, Random rng)
    {
        for (int y = Horizon; y < Height; y++)
            for (int x = 1; x < Width - 1; x++)
            {
                var g = w.GroundAt(x, y);
                if (g == Ground.Water)
                {
                    bool open = w.GroundAt(x - 1, y) == Ground.Water && w.GroundAt(x + 1, y) == Ground.Water &&
                                w.GroundAt(x, y - 1) == Ground.Water && w.GroundAt(x, y + 1) == Ground.Water;
                    if (open && rng.NextDouble() < 0.09) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Lilypad, rng.Next(3));
                }
                else if (g == Ground.Grass && w.IsClear(x, y) && NextToWater(w, x, y) && rng.NextDouble() < 0.35)
                {
                    w.ObjectAt(x, y) = WorldObject.Of(ObjType.Reed, rng.Next(3));
                }
            }
    }

    static bool NextToWater(World w, int x, int y) =>
        w.GroundAt(x - 1, y) == Ground.Water || w.GroundAt(x + 1, y) == Ground.Water ||
        w.GroundAt(x, y - 1) == Ground.Water || w.GroundAt(x, y + 1) == Ground.Water;

    // ───────────────────────── Scattering things ─────────────────────────

    /// <summary>A pine, birch or oak, with the right number of hits.</summary>
    public static WorldObject Tree(Random rng, double birch, double oak)
    {
        double r = rng.NextDouble();
        if (r < oak) return WorldObject.Of(ObjType.Oak, rng.Next(3), 8);
        if (r < oak + birch) return WorldObject.Of(ObjType.Birch, rng.Next(3), 5);
        return WorldObject.Of(ObjType.Pine, rng.Next(3), 6);
    }

    public static WorldObject OreRock(string ore, Random rng) => WorldObject.Of(ObjType.Ore, rng.Next(2), OreHp(ore), ore);

    public static int OreHp(string ore) => ore switch
    {
        "iron_ore" => 5,
        "gold_ore" or "crystal" => 6,
        _ => 3,
    };

    /// <summary>The pickaxe needed to break an ore: 0 basic, 1 copper, 2 iron.</summary>
    public static int OreTier(string ore) => ore switch
    {
        "iron_ore" => 1,
        "gold_ore" or "crystal" => 2,
        _ => 0,
    };

    static string PickOre(Random rng, bool high)
    {
        double r = rng.NextDouble();
        if (!high) return r < 0.45 ? "coal" : "copper_ore";
        return r < 0.25 ? "coal" : r < 0.62 ? "iron_ore" : r < 0.84 ? "gold_ore" : "crystal";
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
                else if (r < 0.24) w.ObjectAt(x, y) = WorldObject.Of(ObjType.TallGrass, rng.Next(3));
            }
    }

    static bool IsNearPreTilled(int x, int y) =>
        x >= PreTilled.X - 1 && x <= PreTilled.X + PreTilled.W && y >= PreTilled.Y - 1 && y <= PreTilled.Y + PreTilled.H;

    enum Region { WestWood, Ridge, Home, Meadow, Lookout, Highlands, Quarry, BelowHighlands, EastWood, South }

    static Region RegionOf(World w, int x, int y)
    {
        int level = w.LevelAt(x, y);
        if (y > RoadY + 1) return Region.South;
        if (level == 2) return Region.Quarry;
        if (level == 1)
            return x < 60 ? Region.Ridge : x < 110 ? Region.Lookout : Region.Highlands;
        if (x < 36) return Region.WestWood;
        if (x < 79) return Region.Home;
        if (x < 120) return Region.Meadow;
        if (x < 178) return Region.BelowHighlands;
        return Region.EastWood;
    }

    static void ScatterWilds(World w, Random rng)
    {
        for (int y = Horizon + 1; y < Height - 2; y++)
            for (int x = 2; x < Width - 2; x++)
            {
                if (w.Farm.Contains(x, y)) continue;
                if (w.GroundAt(x, y) is not (Ground.Grass or Ground.Sand) || !w.IsClear(x, y)) continue;
                if (w.IsNearBuildingOrPath(x, y, 1)) continue;
                if (x == CabinDoorFront.X && y == CabinDoorFront.Y) continue;
                if (w.GroundAt(x, y + 1) is Ground.Cliff or Ground.Stairs) continue; // keep cliff tops tidy
                var obj = Wild(RegionOf(w, x, y), rng, w.GroundAt(x, y) == Ground.Sand);
                if (!obj.IsEmpty) w.ObjectAt(x, y) = obj;
            }
    }

    static WorldObject Wild(Region region, Random rng, bool gravel)
    {
        double r = rng.NextDouble();
        WorldObject O(ObjType t, int variants, int hp = 1) => WorldObject.Of(t, rng.Next(variants), hp);

        switch (region)
        {
            case Region.WestWood:
                if ((r -= 0.22) < 0) return Tree(rng, 0.25, 0.3);
                if ((r -= 0.12) < 0) return O(ObjType.Fern, 3);
                if ((r -= 0.03) < 0) return O(ObjType.Mushroom, 3);
                if ((r -= 0.015) < 0) return O(ObjType.Log, 2, 4);
                if ((r -= 0.05) < 0) return O(ObjType.Flower, 8);
                if ((r -= 0.06) < 0) return O(ObjType.TallGrass, 3);
                if ((r -= 0.03) < 0) return O(ObjType.Bush, 2);
                if ((r -= 0.02) < 0) return WorldObject.Of(ObjType.BerryBush, 0, 1);
                if ((r -= 0.02) < 0) return O(ObjType.Rock, 3);
                return default;
            case Region.Ridge:
                if ((r -= 0.18) < 0) return Tree(rng, 0.15, 0.1);
                if ((r -= 0.08) < 0) return O(ObjType.Fern, 3);
                if ((r -= 0.05) < 0) return O(ObjType.Rock, 3);
                if ((r -= 0.07) < 0) return O(ObjType.Flower, 8);
                if ((r -= 0.06) < 0) return O(ObjType.TallGrass, 3);
                return default;
            case Region.Home:
                if ((r -= 0.04) < 0) return Tree(rng, 0.5, 0.1);
                if ((r -= 0.11) < 0) return O(ObjType.Flower, 8);
                if ((r -= 0.03) < 0) return O(ObjType.TallFlower, 4);
                if ((r -= 0.06) < 0) return O(ObjType.TallGrass, 3);
                if ((r -= 0.03) < 0) return O(ObjType.Weed, 3);
                if ((r -= 0.02) < 0) return O(ObjType.Bush, 2);
                if ((r -= 0.015) < 0) return O(ObjType.Rock, 3);
                if ((r -= 0.006) < 0) return WorldObject.Of(ObjType.Boulder, 0, 4);
                return default;
            case Region.Meadow:
                if ((r -= 0.05) < 0) return Tree(rng, 0.6, 0.15);
                if ((r -= 0.22) < 0) return O(ObjType.Flower, 8);
                if ((r -= 0.07) < 0) return O(ObjType.TallFlower, 4);
                if ((r -= 0.08) < 0) return O(ObjType.TallGrass, 3);
                if ((r -= 0.03) < 0) return WorldObject.Of(ObjType.BerryBush, 0, 1);
                if ((r -= 0.02) < 0) return O(ObjType.Bush, 2);
                if ((r -= 0.015) < 0) return O(ObjType.Weed, 3);
                return default;
            case Region.Lookout:
                if ((r -= 0.26) < 0) return O(ObjType.Flower, 8);
                if ((r -= 0.06) < 0) return O(ObjType.TallFlower, 4);
                if ((r -= 0.05) < 0) return O(ObjType.TallGrass, 3);
                return default;
            case Region.Highlands:
                if ((r -= 0.04) < 0) return OreRock(PickOre(rng, false), rng);
                if ((r -= 0.06) < 0) return O(ObjType.Rock, 3);
                if ((r -= 0.02) < 0) return WorldObject.Of(ObjType.Boulder, 0, 4);
                if (gravel) return (r -= 0.03) < 0 ? O(ObjType.TallGrass, 3) : default;
                if ((r -= 0.06) < 0) return Tree(rng, 0.1, 0);
                if ((r -= 0.08) < 0) return O(ObjType.TallGrass, 3);
                if ((r -= 0.05) < 0) return O(ObjType.Flower, 8);
                if ((r -= 0.03) < 0) return O(ObjType.Fern, 3);
                return default;
            case Region.Quarry:
                if ((r -= 0.10) < 0) return OreRock(PickOre(rng, true), rng);
                if ((r -= 0.06) < 0) return O(ObjType.Rock, 3);
                if ((r -= 0.04) < 0) return WorldObject.Of(ObjType.Boulder, 0, 4);
                if ((r -= 0.02) < 0) return O(ObjType.TallGrass, 3);
                return default;
            case Region.BelowHighlands:
                if ((r -= 0.08) < 0) return Tree(rng, 0.2, 0.05);
                if ((r -= 0.04) < 0) return O(ObjType.Rock, 3);
                if ((r -= 0.06) < 0) return O(ObjType.Flower, 8);
                if ((r -= 0.06) < 0) return O(ObjType.TallGrass, 3);
                if ((r -= 0.02) < 0) return O(ObjType.Fern, 3);
                return default;
            case Region.EastWood:
                if ((r -= 0.32) < 0) return Tree(rng, 0.1, 0.05);
                if ((r -= 0.08) < 0) return O(ObjType.Fern, 3);
                if ((r -= 0.02) < 0) return O(ObjType.Mushroom, 3);
                if ((r -= 0.015) < 0) return O(ObjType.Log, 2, 4);
                return default;
            default: // south of the road
                if ((r -= 0.12) < 0) return Tree(rng, 0.35, 0.2);
                if ((r -= 0.08) < 0) return O(ObjType.Flower, 8);
                if ((r -= 0.04) < 0) return O(ObjType.TallFlower, 4);
                if ((r -= 0.05) < 0) return O(ObjType.Bush, 2);
                if ((r -= 0.06) < 0) return O(ObjType.TallGrass, 3);
                return default;
        }
    }

    /// <summary>A random open grass tile away from the farm, paths and buildings, or null.</summary>
    public static (int X, int Y)? RandomWildTile(World w, Random rng, int tries = 60, Func<int, int, bool>? where = null)
    {
        for (int i = 0; i < tries; i++)
        {
            int x = rng.Next(2, w.Width - 2), y = rng.Next(w.Horizon + 1, w.Height - 2);
            if (w.Farm.Contains(x, y)) continue;
            if (w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y)) continue;
            if (w.IsNearBuildingOrPath(x, y, 1)) continue;
            if (where != null && !where(x, y)) continue;
            return (x, y);
        }
        return null;
    }

    /// <summary>Whether ores grow back here overnight: the highlands and the quarry.</summary>
    public static bool IsQuarryTile(World w, int x, int y) => w.LevelAt(x, y) >= 1 && x >= Highlands.X;

    /// <summary>Puts a new ore or rock somewhere in the highlands, so mining never runs dry.</summary>
    public static void RegrowOre(World w, Random rng)
    {
        for (int i = 0; i < 40; i++)
        {
            int x = rng.Next(Highlands.X, Highlands.X + Highlands.W), y = rng.Next(Horizon + 1, Highlands.Y + Highlands.H);
            if (!IsQuarryTile(w, x, y) || !w.IsClear(x, y) || w.GroundAt(x, y) is not (Ground.Grass or Ground.Sand)) continue;
            if (w.GroundAt(x, y + 1) is Ground.Cliff or Ground.Stairs || w.IsNearBuildingOrPath(x, y, 1)) continue;
            bool high = w.LevelAt(x, y) == 2;
            w.ObjectAt(x, y) = rng.NextDouble() < 0.6 ? OreRock(PickOre(rng, high), rng) : WorldObject.Of(ObjType.Rock, rng.Next(3));
            return;
        }
    }

    // ───────────────────────── Inside houses ─────────────────────────

    public const int RoomHeight = 10;

    /// <summary>
    /// An empty room for a house: two rows of wall at the top, wooden floor, and a doorway
    /// in the middle of the bottom wall. The cabin comes furnished.
    /// </summary>
    public static World CreateInterior(Building b)
    {
        int width = b.Kind == BuildingKind.House ? 14 : 12;
        var room = new World(width, RoomHeight, 0) { BuildingId = b.Id };
        for (int y = 0; y < RoomHeight; y++)
            for (int x = 0; x < width; x++)
            {
                bool wall = y <= 1 || x == 0 || x == width - 1 || y == RoomHeight - 1;
                room.SetGround(x, y, wall ? Ground.Wall : Ground.Floor);
            }
        var exit = RoomExit(room);
        room.SetGround(exit.X, exit.Y, Ground.Floor);

        if (b.Kind == BuildingKind.Cabin)
        {
            Put(room, 2, 3, "bed");
            Put(room, 5, 2, "fireplace");
            Put(room, 8, 2, "bookshelf");
            Put(room, 10, 2, "potted_plant");
            Put(room, 8, 5, "table");
            Put(room, 7, 5, "chair");
            Put(room, 5, 6, "rug");
            Put(room, 1, 7, "wardrobe");
        }
        else
        {
            Put(room, width / 2, 5, "rug");
        }
        return room;
    }

    static void Put(World room, int x, int y, string item) => room.ObjectAt(x, y) = WorldObject.Placed(item);

    /// <summary>The doorway at the bottom of a room. Walking onto it leads back outside.</summary>
    public static (int X, int Y) RoomExit(World room) => (room.Width / 2, room.Height - 1);

    /// <summary>Where the farmer stands after coming in through the door.</summary>
    public static (int X, int Y) RoomEntry(World room) => (room.Width / 2, room.Height - 2);
}
