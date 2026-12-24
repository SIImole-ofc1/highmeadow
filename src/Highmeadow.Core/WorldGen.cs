namespace Highmeadow.Core;

/// <summary>
/// Grows a valley from a seed. It is long and shallow: 600 tiles from west to east and 50 from
/// the mountains at the top to the forest at the bottom. Along its length run stretches of
/// meadow, woods, lakes, flower fields and highlands; terraces climb toward the peaks, a winding
/// road runs the whole way, and villages and lone cottages sit beside it. The farm is near the
/// middle. Every seed makes a different valley.
/// </summary>
public static partial class WorldGen
{
    public const int Width = 600;
    public const int Height = 50;
    public const int Horizon = 4;

    /// <summary>The widest valley there is, for sizing the mountain backdrop.</summary>
    public const int MaxWidth = 600;

    const int FarmW = 24, FarmH = 10;

    /// <param name="houseRegion">The country every village's houses are built in (see <see cref="HouseStyles.Regions"/>), or -1 for each its own.</param>
    /// <param name="lands">How wide each kind of land is. Small is the valley as it always was, tile for tile.</param>
    public static World Create(int seed, int houseRegion = -1, BiomeSize lands = BiomeSize.Small)
    {
        var rng = new Random(seed);
        var w = new World(Width, Height, Horizon);
        w.Layout.HouseRegion = houseRegion >= 0 && houseRegion < HouseStyles.Regions.Length ? houseRegion : -1;
        w.Layout.Lands = lands;
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                w.SetGround(x, y, y < Horizon ? Ground.Backdrop : Ground.Grass);

        int home = Width / 2 + rng.Next(-40, 41);
        var biomes = PlanBiomes(rng, home, Times(lands));
        w.Layout.Biomes = biomes.Select(b => (byte)b).ToArray();
        var (d1, d2) = PlanTerraces(rng, biomes, home);
        var road = PlanRoad(rng, d1, home);
        w.Layout.Road = road;
        var stairs = Terraces(w, rng, d1, d2, 0, Width);
        CarveRoad(w, 0, Width, 1);
        foreach (var (sx, sy) in stairs) PathDown(w, sx, sy + 1);
        Gravel(w, rng, 0, Width);
        Lakes(w, rng, biomes, d1, home, 0, Width, 3, Width - 3);
        River(w, seed, 0, Width, home, RiverChance);
        PlaceHome(w, home);
        PlaceHomeVillage(w, seed);
        PlaceVillages(w, rng, biomes, home, 0, Width);
        PlaceLanterns(w, 0, Width);
        PlaceHorizonEdge(w, rng, 0, Width);
        PlaceBorderForest(w, rng, 0, Width, sides: true);
        PlaceWaterPlants(w, rng, 0, Width);
        ScatterFarmDebris(w, rng);
        ScatterWilds(w, rng, 0, Width);
        TidyHomeVillage(w, seed);
        Dungeons.PlaceRuins(w, seed, 0, Width);
        w.Layout.Ruins = true;
        WitchHut.Place(w, seed, 0, Width, anyWoods: true);
        w.Layout.Witch = true;
        return w;
    }

    // ───────────────────────── Planning the valley ─────────────────────────

    static readonly (Biome Kind, int Weight)[] BiomeWeights =
    {
        (Biome.Meadow, 2), (Biome.PineForest, 3), (Biome.BirchGrove, 2), (Biome.OakWood, 2),
        (Biome.Lakeland, 2), (Biome.Flowerfield, 2), (Biome.Highlands, 2), (Biome.Quarry, 2),
        (Biome.Marsh, 2), (Biome.MapleWood, 2), (Biome.BlossomGrove, 2),
    };

    /// <summary>Stretches of each biome along the valley. The farm sits in a meadow, with highlands a short walk away.</summary>
    static Biome[] PlanBiomes(Random rng, int home, int times)
    {
        var b = new Biome[Width];
        int left = home - 36, right = home + 44;
        for (int x = Math.Max(0, left); x < Math.Min(Width, right); x++) b[x] = Biome.Meadow;
        var nearOres = new[] { Biome.Flowerfield, Biome.Highlands, Biome.Quarry };
        bool east = rng.Next(2) == 0;
        Fill(b, rng, right, +1, east ? nearOres : Array.Empty<Biome>(), times);
        Fill(b, rng, left - 1, -1, east ? Array.Empty<Biome>() : nearOres, times);
        return b;
    }

    /// <summary>How many times as wide as usual the lands are.</summary>
    public static int Times(BiomeSize lands) => 1 << Math.Clamp((int)lands, 0, 3);

    /// <param name="first">The lands to begin with. They're never more than twice as wide as usual, so the first ores stay a walk away.</param>
    static void Fill(Biome[] b, Random rng, int from, int dir, Biome[] first, int times)
    {
        int x = from, i = 0;
        var prev = Biome.Meadow;
        while (x >= 0 && x < Width)
        {
            var kind = i < first.Length ? first[i] : Pick(rng, prev);
            int len = kind switch
            {
                Biome.Quarry => rng.Next(32, 46),
                Biome.Flowerfield when i == 0 && first.Length > 0 => rng.Next(16, 24),
                _ => rng.Next(42, 82),
            } * (i < first.Length ? Math.Min(times, 2) : times);
            for (int k = 0; k < len && x >= 0 && x < Width; k++, x += dir) b[x] = kind;
            prev = kind;
            i++;
        }
    }

    static Biome Pick(Random rng, Biome prev)
    {
        int total = BiomeWeights.Sum(w => w.Weight);
        for (int tries = 0; ; tries++)
        {
            int r = rng.Next(total);
            foreach (var (kind, weight) in BiomeWeights)
            {
                if ((r -= weight) >= 0) continue;
                // A quarry is the top of the highlands, so it only follows them.
                bool ok = kind != prev && (kind != Biome.Quarry || prev == Biome.Highlands);
                if (ok || tries > 20) return kind;
                break;
            }
        }
    }

    /// <summary>
    /// How many rows of raised ground stand below the horizon in each column: level 1 (d1) and
    /// level 2 (d2). High in the highlands and the quarry, low in the meadows, almost flat by the farm.
    /// </summary>
    static (int[] D1, int[] D2) PlanTerraces(Random rng, Biome[] b, int home)
    {
        var t1 = new int[Width];
        var t2 = new int[Width];
        for (int x = 0; x < Width;)
        {
            var (run, target, high) = TerraceRun(rng, b[x], NearHome(x, home, 40));
            for (int k = 0; k < run && x < Width; k++, x++)
            {
                t1[x] = target;
                t2[x] = high;
            }
        }
        var d1 = Ramp(t1);
        var d2 = Ramp(t2);
        for (int x = 0; x < Width; x++)
        {
            d2[x] = Math.Min(d2[x], d1[x] - 4);
            if (d2[x] < 3) d2[x] = 0;
        }
        return (d1, d2);
    }

    /// <summary>A stretch of terrace: how many columns, how deep level 1 is, and level 2 (in the quarry).</summary>
    static (int Run, int Target, int High) TerraceRun(Random rng, Biome b, bool nearHome)
    {
        int run = rng.Next(6, 13);
        int target = b switch
        {
            Biome.Highlands => rng.Next(8, 13),
            Biome.Quarry => rng.Next(12, 16),
            Biome.PineForest => rng.Next(2, 7),
            Biome.OakWood => rng.Next(1, 6),
            Biome.BirchGrove => rng.Next(0, 5),
            Biome.Flowerfield or Biome.Lakeland or Biome.Marsh => rng.Next(0, 3),
            Biome.MapleWood => rng.Next(1, 6),
            _ => rng.Next(0, 4),
        };
        if (nearHome) target = Math.Min(target, 2);
        if (target == 1) target = 0; // a one-row terrace looks like a kerb
        int high = b == Biome.Quarry ? rng.Next(5, target - 3) : 0;
        return (run, target, high);
    }

    /// <summary>
    /// Smooths a staircase of targets into cliffs that step one row at a time, a row every two
    /// columns at most. Each slope stays on the higher side of a change, so a highland never
    /// spills its cliffs into the meadow beside it.
    /// </summary>
    static int[] Ramp(int[] target)
    {
        int n = target.Length;
        int[] Pass(int start, int end, int step)
        {
            var d = new int[n];
            int cur = target[start], since = 9;
            for (int x = start; x != end; x += step)
            {
                since++;
                if (cur > target[x] && since >= 2) { cur--; since = 0; }
                else if (cur < target[x]) { cur = target[x]; since = 0; }
                d[x] = cur;
            }
            return d;
        }
        var fwd = Pass(0, n, 1);
        var back = Pass(n - 1, -1, -1);
        var o = new int[n];
        for (int x = 0; x < n; x++) o[x] = Math.Min(fwd[x], back[x]);
        return o;
    }

    /// <summary>The road's top row in each column: it winds gently, and runs straight past the farm.</summary>
    static byte[] PlanRoad(Random rng, int[] d1, int home)
    {
        var r = new byte[Width];
        double p1 = rng.NextDouble() * 10, p2 = rng.NextDouble() * 10;
        int cur = -1, since = 99;
        for (int x = 0; x < Width; x++)
        {
            double wave = 31 + 3.4 * Math.Sin(x * 0.012 + p1) + 1.9 * Math.Sin(x * 0.037 + p2);
            if (NearHome(x, home, 48)) wave = 30;
            int lowest = Horizon + d1[x] + 6;
            int t = Math.Clamp((int)Math.Round(wave), lowest, Height - 10);
            if (cur < 0) cur = t;
            since++;
            if (t != cur && since >= 4)
            {
                cur += Math.Sign(t - cur);
                since = 0;
            }
            cur = Math.Max(cur, lowest);
            r[x] = (byte)cur;
        }
        return r;
    }

    // ───────────────────────── Shaping the land ─────────────────────────

    /// <summary>Raises the terraces, with a cliff along the bottom of each and stairs up them. Returns the stairs on the valley floor.</summary>
    /// <param name="d1">Terrace depths for the columns from <paramref name="x0"/> up to <paramref name="x1"/>.</param>
    static List<(int X, int Y)> Terraces(World w, Random rng, int[] d1, int[] d2, int x0, int x1)
    {
        var floorStairs = new List<(int, int)>();
        for (int x = x0; x < x1; x++)
        {
            int k = x - x0;
            for (int y = Horizon; y < Horizon + d1[k]; y++) w.Level[w.Idx(x, y)] = 1;
            for (int y = Horizon; y < Horizon + d2[k]; y++) w.Level[w.Idx(x, y)] = 2;
            if (d1[k] > 0) w.SetGround(x, Horizon + d1[k], Ground.Cliff);
            if (d2[k] > 0) w.SetGround(x, Horizon + d2[k], Ground.Cliff);
            if (d2[k] > 0) w.Level[w.Idx(x, Horizon + d2[k])] = 1;
        }

        void Stairs(int[] d, int level, List<(int, int)>? record)
        {
            int last = -999;
            for (int k = 3; k < d.Length - 5; k++)
            {
                int x = x0 + k;
                if (d[k] == 0) { last = -999; continue; }
                bool flat = d[k - 1] == d[k] && d[k + 1] == d[k] && d[k + 2] == d[k];
                if (!flat || k - last < 34 + rng.Next(22)) continue;
                int cy = Horizon + d[k];
                for (int dx = 0; dx < 2; dx++)
                {
                    w.SetGround(x + dx, cy, Ground.Stairs);
                    w.Level[w.Idx(x + dx, cy)] = (byte)(level - 1);
                }
                // Some stairs get a path down to the road; the others are for finding.
                if (rng.NextDouble() < 0.45) record?.Add((x, cy));
                last = k;
            }
        }
        Stairs(d1, 1, floorStairs);
        Stairs(d2, 2, null);
        return floorStairs;
    }

    /// <summary>Carves the road through columns x0 to x1, each joined to its neighbour on the <paramref name="dir"/> side it came from.</summary>
    static void CarveRoad(World w, int x0, int x1, int dir)
    {
        var l = w.Layout;
        for (int x = x0; x < x1; x++)
        {
            int a = l.RoadAt(x), b = w.InBounds(x - dir, a) ? l.RoadAt(x - dir) : a;
            for (int y = Math.Min(a, b); y <= Math.Max(a, b) + 1; y++) w.SetGround(x, y, Ground.Path);
        }
    }

    /// <summary>A two-wide path from the foot of some stairs down to the road.</summary>
    static void PathDown(World w, int x, int fromY)
    {
        for (int y = fromY; y < w.Layout.RoadAt(x); y++)
            for (int dx = 0; dx < 2; dx++)
                if (w.GroundAt(x + dx, y) == Ground.Grass) w.SetGround(x + dx, y, Ground.Path);
    }

    /// <summary>Bare stony ground up in the quarry and on the highland tops.</summary>
    static void Gravel(World w, Random rng, int x0, int x1)
    {
        for (int y = Horizon; y < Height; y++)
            for (int x = x0; x < x1; x++)
            {
                if (w.GroundAt(x, y) != Ground.Grass || w.LevelAt(x, y) == 0) continue;
                var b = w.Layout.BiomeAt(x);
                if (b is not (Biome.Highlands or Biome.Quarry)) continue;
                double n = Math.Sin(x * 0.37 + y * 0.61) + Math.Sin(x * 0.13 - y * 0.29) + rng.NextDouble() * 0.6;
                double cut = w.LevelAt(x, y) == 2 ? -0.9 : b == Biome.Quarry ? 0.3 : 0.95;
                if (n > cut) w.SetGround(x, y, Ground.Sand);
            }
    }

    /// <param name="b">Biomes and <paramref name="d1"/> terrace depths for columns x0 to x1.</param>
    /// <param name="lo">Water stays from this column up to (not including) <paramref name="hi"/>.</param>
    static void Lakes(World w, Random rng, Biome[] b, int[] d1, int home, int x0, int x1, int lo, int hi)
    {
        for (int x = x0; x < x1;)
        {
            // (A wide land gets its lakes piece by piece, as many to the mile as a small one.)
            int end = x, most = w.Layout.Lands == BiomeSize.Small ? int.MaxValue : 70;
            while (end < x1 && b[end - x0] == b[x - x0] && end - x < most) end++;
            int count = b[x - x0] switch
            {
                Biome.Lakeland => rng.Next(2, 4),
                Biome.Marsh => rng.Next(5, 9),
                Biome.Highlands or Biome.Quarry => 0,
                _ => rng.NextDouble() < 0.55 ? 1 : 0,
            };
            bool marsh = b[x - x0] == Biome.Marsh;
            for (int i = 0; i < count && end - x > 14; i++)
            {
                int cx = rng.Next(x + 7, end - 7);
                if (NearHome(cx, home, 46)) continue;
                int r = w.Layout.RoadAt(cx);
                double rx = (marsh ? rng.Next(2, 5) : rng.Next(4, b[x - x0] == Biome.Lakeland ? 10 : 7)) + 0.6, ry = (marsh ? rng.Next(1, 3) : rng.Next(2, 4)) + 0.4;
                bool north = rng.Next(2) == 0;
                double cy = north ? Horizon + d1[cx - x0] + 3 + ry + rng.Next(3) : r + 4 + ry + rng.Next(4);
                if (north ? cy + ry > r - 2 : cy + ry > Height - 5) continue;
                Pond(w, rng, cx + 0.5, cy, rx, ry, lo, hi);
            }
            x = end;
        }
    }

    /// <summary>How likely a new valley is to have a river, and each stretch it grows by.</summary>
    public const double RiverChance = 0.35, StretchRiverChance = 0.2;
    public const int RiverWidth = 4;

    /// <summary>
    /// Now and then a river: it wells up under the terrace cliff and winds down to the bottom of
    /// the valley, four tiles wide so its middle is too deep to wade. Where it crosses the road or
    /// a path it gets a bridge. It has a random generator of its own, so a valley without one
    /// comes out exactly as it did before rivers.
    /// </summary>
    /// <returns>The column the river starts from, or -1 when this valley has none.</returns>
    public static int River(World w, int seed, int x0, int x1, int home, double chance)
    {
        var rng = new Random(Seeds.Mix(seed, x0, 707));
        if (rng.NextDouble() >= chance) return -1;
        for (int attempt = 0; attempt < 16; attempt++)
        {
            int cx = rng.Next(x0 + 12, x1 - 12 - RiverWidth);
            if (NearHome(cx, home, 60) || !RiverRoom(w, cx)) continue;
            double phase = rng.NextDouble() * 6.3, phase2 = rng.NextDouble() * 6.3;
            int prev = cx;
            for (int y = Horizon; y < Height; y++)
            {
                double bend = 2.6 * Math.Sin(y * 0.21 + phase) + 1.2 * Math.Sin(y * 0.47 + phase2);
                int c = Math.Clamp((int)Math.Round(cx + bend), prev - 1, prev + 1);
                prev = c;
                for (int k = 0; k < RiverWidth; k++)
                {
                    int x = c + k;
                    if (!w.InBounds(x, y) || w.LevelAt(x, y) != 0) continue;
                    var g = w.GroundAt(x, y);
                    if (g is not (Ground.Grass or Ground.Sand or Ground.Path or Ground.Water)) continue;
                    w.SetGround(x, y, Ground.Water);
                    w.ObjectAt(x, y) = g == Ground.Path ? WorldObject.Placed(World.Bridge) : default;
                }
            }
            return cx;
        }
        return -1;
    }

    /// <summary>No stairs come down anywhere near: a river at the foot of a stairway would cut it off.</summary>
    static bool RiverRoom(World w, int cx)
    {
        for (int x = cx - 6; x < cx + RiverWidth + 6; x++)
            for (int y = Horizon; y < Height; y++)
                if (!w.InBounds(x, y) || w.GroundAt(x, y) == Ground.Stairs) return false;
        return true;
    }

    static void Pond(World w, Random rng, double cx, double cy, double rx, double ry, int lo, int hi)
    {
        for (int y = (int)(cy - ry - 1); y <= (int)(cy + ry + 1); y++)
            for (int x = (int)Math.Floor(cx - rx - 1); x <= (int)Math.Floor(cx + rx + 1); x++)
            {
                if (y <= Horizon || y >= Height - 4 || x < lo || x >= hi) continue;
                if (w.GroundAt(x, y) != Ground.Grass || w.LevelAt(x, y) != 0) continue;
                if (w.GroundAt(x, y - 1) is Ground.Cliff or Ground.Stairs) continue;
                if (w.IsNearBuildingOrPath(x, y, 1)) continue;
                double dx = (x + 0.5 - cx) / rx, dy = (y + 0.5 - cy) / ry;
                double wobble = Math.Sin(x * 1.7 + y * 0.9) * 0.08 + rng.NextDouble() * 0.05;
                if (dx * dx + dy * dy <= 1.0 - wobble) w.SetGround(x, y, Ground.Water);
            }
    }

    // ───────────────────────── The farm ─────────────────────────

    /// <summary>
    /// Within <paramref name="reach"/> columns of the farm, or of the home village that runs west from the cabin
    /// (to about 56 columns short of the farm's middle): kept flat, dry and on a straight road.
    /// </summary>
    static bool NearHome(int x, int home, int reach) => x - home > -Math.Max(reach, HomeVillageWest + reach / 3) && x - home < reach;

    /// <summary>How far west of the farm's middle the home village reaches.</summary>
    const int HomeVillageWest = 56;

    /// <summary>
    /// The farmer's house in the front row of the village, the well beside it, the farm field, and Bruno's stand by
    /// the fountain across the road. (The rest of the village comes after: <see cref="PlaceHomeVillage"/>.)
    /// </summary>
    static void PlaceHome(World w, int home)
    {
        var l = w.Layout;
        int road = l.RoadAt(home);
        var farm = new TileRect(home - 8, road - 12, FarmW, FarmH);
        int cabX = farm.X - 9, cabY = road - HouseRow;

        // Clear, level ground for the whole homestead, and for the square across the road.
        for (int y = farm.Y - 4; y < road + 7; y++)
            for (int x = cabX - (y < road ? 3 : 8); x <= (y < road ? farm.X + FarmW + 4 : cabX + 18); x++)
            {
                if (y <= Horizon || y == road || y == road + 1) continue;
                w.SetGround(x, y, Ground.Grass);
                w.Level[w.Idx(x, y)] = 0;
                w.ObjectAt(x, y) = default;
            }

        w.Farm = farm;
        w.AddBuilding(new Building(BuildingKind.Cabin, cabX, cabY, 4, 3));
        w.AddBuilding(new Building(BuildingKind.Well, cabX + 6, cabY, 2, 1));

        l.CabinDoorX = cabX + 2;
        l.CabinDoorY = cabY + 3;
        for (int y = l.CabinDoorY; y < road; y++)
        {
            w.SetGround(cabX + 2, y, Ground.Path);
            w.SetGround(cabX + 3, y, Ground.Path);
        }
        HouseFront(w, cabX, cabY);
        PlaceStall(w, new TileRect(cabX, road + 2, 6, 4));

        l.PreTilled = new TileRect(farm.X + 2, farm.Y + 1, 5, 3);
        for (int y = l.PreTilled.Y; y < l.PreTilled.Y + l.PreTilled.H; y++)
            for (int x = l.PreTilled.X; x < l.PreTilled.X + l.PreTilled.W; x++)
                w.SetGround(x, y, Ground.Tilled);

        l.MerchantStopX = WagonStop(cabX);
        l.MerchantStopY = road;
        l.InVillage = true;
        int top = farm.Y - 3;
        l.Owned.Add(new TileRect(cabX - 2, top, farm.X + farm.W - (cabX - 2), farm.Y + farm.H - top));
    }

    /// <summary>How many rows above the road the farmer's house stands: in line with the shops.</summary>
    const int HouseRow = 5;

    /// <summary>Where a merchant's wagon stands when it stops right beside the fountain: its left end just past the basin.</summary>
    static int WagonStop(int cabX) => cabX + 6;

    /// <summary>A lantern by the door of the farmer's house, and flowers under its windows.</summary>
    static void HouseFront(World w, int cabX, int cabY)
    {
        void Put(int x, int y, WorldObject o)
        {
            if (w.InBounds(x, y) && w.GroundAt(x, y) == Ground.Grass && w.IsClear(x, y)) w.ObjectAt(x, y) = o;
        }
        Put(cabX + 4, cabY + 3, WorldObject.Of(ObjType.Lantern));
        for (int i = 0; i < 2; i++)
        {
            Put(cabX - 1, cabY + 1 + i, WorldObject.Of(ObjType.Flower, (cabX + i * 3) & 7));
            Put(cabX + 4, cabY + 1 + i, WorldObject.Of(ObjType.Flower, (cabX + 5 + i * 3) & 7));
        }
    }

    /// <summary>
    /// Bruno's stand beside the fountain, on cobbles of its own: left of the square, or right of it if something of
    /// the farmer's is in the way there. Returns false if there's no room on either side.
    /// </summary>
    static bool PlaceStall(World w, TileRect square)
    {
        foreach (int dx in new[] { -6, square.W })
        {
            var r = new TileRect(square.X + dx, square.Y, 6, square.H);
            if (!AreaFree(w, r)) continue;
            Clear(w, r.X, r.Y, r.W, r.H);
            for (int y = r.Y; y < r.Y + r.H; y++)
                for (int x = r.X; x < r.X + r.W; x++)
                    w.SetGround(x, y, Ground.Path);
            w.AddBuilding(new Building(BuildingKind.Stall, dx < 0 ? r.X + 1 : r.X + 2, r.Y + 1, 3, 2));
            return true;
        }
        return false;
    }

    // ───────────────────────── Older worlds: moving into the village ─────────────────────────

    /// <summary>
    /// For a world from before 1.1.15: the farmer's house comes down from the hill into the village's front row,
    /// across the road from the fountain, and Bruno's stand comes to the square. What the farmer put down is never
    /// lost: the house goes a little to the left or right if that's enough, and otherwise what's in its way is set
    /// down beside it. Crops and other buildings are never touched. Returns the old doorstep if the house moved.
    /// </summary>
    public static (int X, int Y)? MoveIntoVillage(World w)
    {
        var l = w.Layout;
        if (w.IsInterior || l.InVillage || !l.HomeByCabin) return null;
        if (w.FindBuilding(BuildingKind.Cabin) is not { } cabin || w.FindBuilding(BuildingKind.Fountain) is not { } fountain) return null;
        int square = fountain.X - 2;
        if (Math.Abs(cabin.X - square) > 12) return null;
        var old = l.CabinDoorFront;

        // Where: in line with the square if it can be, with as little as possible in the way.
        int best = int.MinValue, least = int.MaxValue;
        foreach (int dx in new[] { 0, 1, -1, 2, -2, 3, 4 })
        {
            int road = l.RoadAt(square + dx + 2), most = 0;
            bool can = road == l.RoadAt(square + dx) && road == l.RoadAt(square + dx + 3);
            foreach (var (x, y) in HouseTiles(square + dx, road))
            {
                if (!w.InBounds(x, y) || w.LevelAt(x, y) != 0 || w.GroundAt(x, y) is Ground.Water or Ground.Cliff or Ground.Stairs
                    || w.CropAt(x, y) != null || w.BuildingAt(x, y) is { } b && b != cabin) { can = false; break; }
                if (w.ObjectAt(x, y).Type is ObjType.Placed or ObjType.Fence or ObjType.Bench or ObjType.Lantern) most++;
            }
            if (can && most < least) (best, least) = (square + dx, most);
        }
        if (best == int.MinValue) return null;
        int r = l.RoadAt(best + 2), hy = r - HouseRow;

        // The old place: its path goes back to grass, and its lantern comes along.
        for (int y = old.Y; y < hy; y++)
            for (int x = old.X; x <= old.X + 1; x++)
                if (w.GroundAt(x, y) == Ground.Path && w.ObjectAt(x, y).IsEmpty) w.SetGround(x, y, Ground.Grass);
        if (w.InBounds(old.X + 2, old.Y + 2) && w.ObjectAt(old.X + 2, old.Y + 2).Type == ObjType.Lantern) w.ObjectAt(old.X + 2, old.Y + 2) = default;

        foreach (var (x, y) in HouseTiles(best, r))
        {
            if (w.ObjectAt(x, y).Type is ObjType.Placed or ObjType.Fence or ObjType.Bench or ObjType.Lantern) SetAside(w, x, y, best, r);
            else w.ObjectAt(x, y) = default;
            if (w.GroundAt(x, y) != Ground.Path || y < hy + 3) w.SetGround(x, y, Ground.Grass);
        }
        cabin.X = best;
        cabin.Y = hy;
        w.SetBuildings(w.Buildings.ToList());
        l.CabinDoorX = best + 2;
        l.CabinDoorY = hy + 3;
        for (int y = l.CabinDoorY; y < r; y++)
            foreach (int x in new[] { best + 2, best + 3 })
                if (w.GroundAt(x, y) != Ground.Path) w.SetGround(x, y, Ground.Path);
        HouseFront(w, best, hy);

        // Bruno, and the merchants' wagons.
        var stall = w.FindBuilding(BuildingKind.Stall);
        if (PlaceStall(w, new TileRect(square, fountain.Y - 1, 6, 4)) && stall != null)
        {
            for (int x = stall.X; x < stall.X + stall.W; x++) Unpave(w, x, stall.Y + stall.H);
            w.SetBuildings(w.Buildings.Where(b => b != stall).ToList());
        }
        l.MerchantStopX = WagonStop(square);
        l.MerchantStopY = l.RoadAt(square + 6);
        for (int x = square + 6; x <= square + 18; x++)
            for (int y = l.RoadAt(x) + 2; y < l.RoadAt(x) + 6; y++)
                if (w.InBounds(x, y) && !l.Owns(x, y) && w.ObjectAt(x, y).Type is ObjType.Pine or ObjType.Birch or ObjType.Oak or ObjType.Stump or ObjType.Boulder)
                    w.ObjectAt(x, y) = default;
        l.InVillage = true;
        return old;
    }

    /// <summary>The tiles the farmer's house and its doorstep take up, with its left edge at x.</summary>
    static IEnumerable<(int X, int Y)> HouseTiles(int x, int road)
    {
        for (int y = road - HouseRow; y < road - HouseRow + 3; y++)
            for (int i = 0; i < 4; i++) yield return (x + i, y);
        for (int y = road - HouseRow + 3; y < road; y++)
            for (int i = 2; i < 4; i++) yield return (x + i, y);
    }

    /// <summary>
    /// Sets something the farmer put down on the nearest free ground of theirs, with everything that's in it.
    /// Paving and fence posts are only taken up, and lie by the doorstep.
    /// </summary>
    static void SetAside(World w, int x, int y, int house, int road)
    {
        var o = w.ObjectAt(x, y);
        string? thing = o.Type == ObjType.Fence ? "fence" : o.Type == ObjType.Placed ? o.Item : null;
        if (thing != null && ItemDb.Exists(thing) && (o.Type == ObjType.Fence || ItemDb.Get(thing).Place is { Flat: true }))
        {
            w.Drops.Add(new GroundDrop { Id = thing, Count = 1, X = (house + 1) * World.Tile + 8 + (x - house) * 5, Y = (road - 1) * World.Tile + 4 + (y & 1) * 5 });
            w.ObjectAt(x, y) = default;
            return;
        }
        var keep = HouseTiles(house, road).ToHashSet();
        for (int far = 1; far < 40; far++)
            for (int dy = -far; dy <= far; dy++)
                for (int dx = -far; dx <= far; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != far) continue;
                    int tx = x + dx, ty = y + dy;
                    if (!w.InBounds(tx, ty) || !w.Layout.Owns(tx, ty) || keep.Contains((tx, ty)) || w.GroundAt(tx, ty) != Ground.Grass
                        || w.LevelAt(tx, ty) != 0 || w.BuildingAt(tx, ty) != null || !w.ObjectAt(tx, ty).IsEmpty || w.CropAt(tx, ty) != null) continue;
                    w.ObjectAt(tx, ty) = w.ObjectAt(x, y);
                    w.ObjectAt(x, y) = default;
                    if (w.Chests.Remove(w.Idx(x, y), out var slots)) w.Chests[w.Idx(tx, ty)] = slots;
                    return;
                }
    }

    // ───────────────────────── The home village ─────────────────────────

    /// <summary>Who keeps each shop in the home village's front row, and who lives in the homes behind it.</summary>
    static readonly string[] FrontFolk = { "marigold", "hanne", "brannock", "dorran" };
    static readonly string[] BackFolk = { "aldous", "tobiah", "ysolde" };

    /// <summary>The market stand: 3 by 2 tiles, with Tobiah's stool just right of it.</summary>
    public const int StandW = 3, StandH = 2;

    /// <summary>
    /// The farmer's own village, round the cabin. The market stand, where Tobiah sits and buys what the farm
    /// grows, is just along the road from the cabin's path. West of it a front row of shops faces the road:
    /// seeds, the bakery, the butcher's and the smithy, with three homes behind them. Across the road from
    /// the cabin door is the square, with a fountain and benches. Anything that doesn't fit is left out, and
    /// the old shipping box by the cabin makes way for the stand. Returns null when not even the stand fits.
    /// <paramref name="name"/> and <paramref name="region"/> keep an older village's when it moves here.
    /// </summary>
    public static VillageSite? PlaceHomeVillage(World w, int seed, string? name = null, int region = -1)
    {
        var l = w.Layout;
        l.HomeVillage = true;
        l.HomeByCabin = true;
        if (w.IsInterior || l.Villages.Any(v => v.Home)) return null;
        if (w.FindBuilding(BuildingKind.Cabin) is not { } cabin) return null;
        int ax = StandXOf(cabin);
        var rng = new Random(Seeds.Mix(seed, ax, 7171));
        var standArea = StandArea(w, ax);
        if (!AreaFree(w, standArea)) return null;

        // The old box by the cabin goes: the stand is where things are sold now.
        var box = w.Buildings.Where(b => b.Kind == BuildingKind.ShippingBin).ToList();
        if (box.Count > 0) w.SetBuildings(w.Buildings.Except(box));

        int road = l.RoadAt(ax + 1);
        Clear(w, standArea.X, standArea.Y, standArea.W, standArea.H);
        w.AddBuilding(new Building(BuildingKind.ShippingBin, ax, road - 3, StandW, StandH));
        for (int x = ax - 1; x <= ax + StandW; x++) w.SetGround(x, road - 1, Ground.Path);

        var site = new VillageSite { X = ax - 16, Y = l.RoadAt(ax - 16), Home = true };
        var houses = new List<(int Id, string Who)>();
        for (int i = 0; i < FrontFolk.Length; i++)
        {
            var (hx, hy) = FrontHouse(w, ax, i);
            if (AreaFree(w, new TileRect(hx - 1, hy - 1, 6, 6), cliffs: true)) houses.Add((House(w, rng, hx, hy), FrontFolk[i]));
        }
        for (int i = 0; i < BackFolk.Length; i++)
        {
            var (hx, hy) = BackHouse(w, ax, i);
            if (LaneFree(w, hx, hy) && AreaFree(w, new TileRect(hx - 1, hy - 1, 6, 5), cliffs: true)) houses.Add((House(w, rng, hx, hy), BackFolk[i]));
        }
        foreach (var (id, who) in houses)
        {
            site.Houses.Add(id);
            site.Folk.Add(who);
        }

        // The square across the road from the cabin: a fountain on cobbles, a bench either side and flowers.
        var square = SquareOf(w, cabin);
        if (AreaFree(w, square))
        {
            int sx = square.X, sy = square.Y;
            Clear(w, square.X, square.Y, square.W, square.H);
            for (int y = sy; y < sy + square.H; y++)
                for (int x = sx; x < sx + square.W; x++)
                    w.SetGround(x, y, Ground.Path);
            w.AddBuilding(new Building(BuildingKind.Fountain, sx + 2, sy + 1, 2, 2));
            Bench(w, sx, sy + 3);
            Bench(w, sx + 4, sy + 3);
            foreach (int fx in new[] { sx - 1, sx + 6 })
                for (int fy = sy; fy < sy + 3; fy++)
                    if (w.InBounds(fx, fy) && w.GroundAt(fx, fy) == Ground.Grass && w.IsClear(fx, fy) && !w.Layout.Owns(fx, fy))
                        w.ObjectAt(fx, fy) = WorldObject.Of(ObjType.Flower, rng.Next(8));
        }
        // A lantern at the far end of the village (the cabin's own lights the near end).
        foreach (int lx in new[] { ax - 32 })
        {
            int ly = l.RoadAt(lx) - 1;
            if (w.InBounds(lx, ly) && w.GroundAt(lx, ly) == Ground.Grass && w.IsClear(lx, ly) && !w.Layout.Owns(lx, ly))
                w.ObjectAt(lx, ly) = WorldObject.Of(ObjType.Lantern);
        }

        var used = new HashSet<string>(l.Villages.Select(v => v.Name));
        if (name is { Length: > 0 })
        {
            // Moved from down the road: the same village, name, look and all.
            site.Name = name;
            site.Region = region;
            HouseStyles.Apply(w, site);
        }
        else
        {
            // A name of its own: one from its region if there's one free, or else one made up like the other villages'.
            for (int i = 0; site.Name.Length == 0; i++)
            {
                string n = NameStart[rng.Next(NameStart.Length)] + NameEnd[rng.Next(NameEnd.Length)];
                if (used.Add(n) || i > 40) site.Name = n;
            }
            HouseStyles.Settle(w, site, used);
        }
        l.Villages.Add(site);
        JoinHomeVillage(w, seed);
        return site;
    }

    /// <summary>Who came to the home village later, and which row they'd like to live in: Ilse behind, where it's dark, and Vesna on the road.</summary>
    static readonly (string Who, bool Back)[] LateFolk = { ("ilse", true), ("vesna", false) };

    /// <summary>
    /// Builds a house in the home village for everybody of <see cref="LateFolk"/> who hasn't got one: at the end
    /// of their row, or else wherever along the road there's room for it, as near the others as can be. Nothing
    /// of the farmer's is touched. Returns whether anybody moved in.
    /// </summary>
    public static bool JoinHomeVillage(World w, int seed)
    {
        if (w.IsInterior || w.Layout.Villages.FirstOrDefault(v => v.Home) is not { } site) return false;
        if (w.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.ShippingBin && b.W >= StandW) is not { } stand) return false;
        bool any = false;
        foreach (var (who, back) in LateFolk)
        {
            if (site.Folk.Contains(who)) continue;
            if (SpotFor(w, stand.X, back) is not { } at) continue;
            var rng = new Random(Seeds.Mix(seed, who[0], 7373));
            site.Houses.Add(House(w, rng, at.X, at.Y));
            site.Folk.Add(who);
            any = true;
        }
        if (any && site.Region >= 0) HouseStyles.Apply(w, site);
        return any;
    }

    /// <summary>Where one more house goes: the end of its own row, the end of the other one, and then out along the road, one step at a time.</summary>
    static (int X, int Y)? SpotFor(World w, int ax, bool back)
    {
        bool Front((int X, int Y) h) => AreaFree(w, new TileRect(h.X - 1, h.Y - 1, 6, 6), cliffs: true);
        bool Behind((int X, int Y) h) => LaneFree(w, h.X, h.Y) && AreaFree(w, new TileRect(h.X - 1, h.Y - 1, 6, 5), cliffs: true);
        var front = FrontHouse(w, ax, FrontFolk.Length);
        var behind = BackHouse(w, ax, BackFolk.Length);
        if (back && Behind(behind)) return behind;
        if (Front(front)) return front;
        if (!back && Behind(behind)) return behind;
        // (Past the square there's the road the merchants stop on: a house there keeps well back from them.)
        for (int d = 0; d < 90; d++)
            foreach (int hx in new[] { ax - 8 - d, ax + 14 + d })
            {
                if (hx < w.MinX + 4 || hx + 8 > w.Width) continue;
                var (f, b) = ((hx, w.Layout.RoadAt(hx + 2) - 5), (hx, w.Layout.RoadAt(hx + 2) - 12));
                if (Front(f)) return f;
                if (Behind(b)) return b;
            }
        return null;
    }

    /// <summary>
    /// For a world whose home village went in down the road, past Bruno's stall (version 1.0.92): it moves to
    /// the cabin, if every part of it fits there. Its houses, stand and square come down, and it's built again
    /// round the cabin with the same name and look. Returns the new village and the ids of the houses taken
    /// down, or null if it stays where it is.
    /// </summary>
    public static (VillageSite Site, List<int> Gone)? MoveHomeVillage(World w, int seed)
    {
        var l = w.Layout;
        if (w.IsInterior || l.HomeByCabin) return null;
        l.HomeByCabin = true;
        if (l.Villages.FirstOrDefault(v => v.Home) is not { } old) return null;
        if (w.FindBuilding(BuildingKind.Cabin) is not { } cabin) return null;
        int ax = StandXOf(cabin);
        if (!HomeFits(w, ax, SquareOf(w, cabin))) return null;

        // Take the old one down: its houses, the stand, the fountain and benches, and the paths to them.
        var gone = new List<int>(old.Houses);
        var down = w.Buildings.Where(b => old.Houses.Contains(b.Id) || b.Kind == BuildingKind.Fountain
            || (b.Kind == BuildingKind.ShippingBin && b.W >= StandW)).ToList();
        foreach (var b in down)
        {
            int road = l.RoadAt(b.X + 1);
            if (b.Kind == BuildingKind.VillagerHouse)
                for (int y = b.Y + b.H; y < l.RoadAt(b.X + 2); y++) Unpave(w, b.X + 2, y);
            else if (b.Kind == BuildingKind.ShippingBin)
                for (int x = b.X - 1; x <= b.X + b.W; x++) Unpave(w, x, road - 1);
            else
            {
                for (int y = b.Y - 1; y < b.Y + 3; y++)
                    for (int x = b.X - 2; x < b.X + 4; x++)
                    {
                        Unpave(w, x, y);
                        if (w.InBounds(x, y) && w.ObjectAt(x, y).Type == ObjType.Bench) w.ObjectAt(x, y) = default;
                    }
            }
        }
        w.SetBuildings(w.Buildings.Except(down));
        l.Villages.Remove(old);
        var site = PlaceHomeVillage(w, seed, old.Name, old.Region);
        return site == null ? null : (site, gone);
    }

    static void Unpave(World w, int x, int y)
    {
        if (w.InBounds(x, y) && w.GroundAt(x, y) == Ground.Path && !w.Layout.Owns(x, y)) w.SetGround(x, y, Ground.Grass);
    }

    /// <summary>Whether all of the home village fits with its stand at <paramref name="ax"/>: the stand, every house and lane, and the square.</summary>
    static bool HomeFits(World w, int ax, TileRect square)
    {
        if (!AreaFree(w, StandArea(w, ax)) || !AreaFree(w, square)) return false;
        for (int i = 0; i < FrontFolk.Length; i++)
        {
            var (hx, hy) = FrontHouse(w, ax, i);
            if (!AreaFree(w, new TileRect(hx - 1, hy - 1, 6, 6), cliffs: true)) return false;
        }
        for (int i = 0; i < BackFolk.Length; i++)
        {
            var (hx, hy) = BackHouse(w, ax, i);
            if (!LaneFree(w, hx, hy) || !AreaFree(w, new TileRect(hx - 1, hy - 1, 6, 5), cliffs: true)) return false;
        }
        return true;
    }

    /// <summary>A back house's path down to the road, between the front houses: open, level ground.</summary>
    static bool LaneFree(World w, int hx, int hy)
    {
        int r = w.Layout.RoadAt(hx + 2);
        for (int y = hy + 3; y < r; y++)
            if (!(w.GroundAt(hx + 2, y) is Ground.Grass or Ground.Path or Ground.Sand && w.LevelAt(hx + 2, y) == 0
                && w.BuildingAt(hx + 2, y) == null && w.ObjectAt(hx + 2, y).Type is not (ObjType.Placed or ObjType.Fence)))
                return false;
        return true;
    }

    /// <summary>
    /// Keeps the home village a village, not a wood: trees, stumps, logs, rocks and weeds are cleared from its
    /// streets and yards and the square, and flowers go in along the house fronts. Anything the farmer put
    /// down, and their land, is left alone.
    /// </summary>
    public static void TidyHomeVillage(World w, int seed)
    {
        if (w.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.ShippingBin && b.W >= StandW) is not { } stand) return;
        var rng = new Random(Seeds.Mix(seed, stand.X, 7272));
        for (int x = stand.X - 40; x <= stand.X + 24; x++)
        {
            int road = w.Layout.RoadAt(x);
            for (int y = Math.Max(Horizon + 1, road - 15); y <= road + 7; y++)
            {
                // (Past the square, only where the merchants' wagons pull up.)
                if (x > stand.X + 12 && (y < road + 2 || y > road + 5)) continue;
                if (!w.InBounds(x, y) || w.Layout.Owns(x, y)) continue;
                ref var o = ref w.ObjectAt(x, y);
                if (o.Type is ObjType.Pine or ObjType.Birch or ObjType.Oak or ObjType.Stump or ObjType.Rock or ObjType.Boulder
                    or ObjType.Log or ObjType.Ore or ObjType.Weed or ObjType.Twig or ObjType.BerryBush or ObjType.Mushroom or ObjType.Forage)
                    o = default;
                // Wild flowers dotted about the grass between the houses.
                if (o.IsEmpty && w.GroundAt(x, y) == Ground.Grass && w.LevelAt(x, y) == 0 && w.BuildingAt(x, y) == null
                    && y < road && x < stand.X && rng.NextDouble() < 0.035 && !w.IsNearBuildingOrPath(x, y, 0))
                    o = WorldObject.Of(ObjType.Flower, rng.Next(8));
            }
        }
        // Flower beds either side of every door in the village.
        if (w.Layout.Villages.FirstOrDefault(v => v.Home) is { } site)
            foreach (int id in site.Houses)
                if (w.BuildingById(id) is { } h)
                    foreach (int fx in new[] { h.X - 1, h.X + h.W })
                        for (int fy = h.Y + 1; fy < h.Y + h.H; fy++)
                            if (w.InBounds(fx, fy) && w.GroundAt(fx, fy) == Ground.Grass && w.IsClear(fx, fy) && !w.Layout.Owns(fx, fy))
                                w.ObjectAt(fx, fy) = WorldObject.Of(ObjType.Flower, rng.Next(8));
    }

    /// <summary>The stand's left edge: just along the road west of the cabin's path, clear of the farmer's land.</summary>
    static int StandXOf(Building cabin) => cabin.X - 6;

    static TileRect StandArea(World w, int ax) => new(ax - 1, w.Layout.RoadAt(ax + 1) - 4, StandW + 2, 3);

    /// <summary>The square: across the road from the cabin door, 6 by 4 tiles, its fountain in line with the cabin's path.</summary>
    static TileRect SquareOf(World w, Building cabin)
    {
        int sx = cabin.X;
        return new TileRect(sx, w.Layout.RoadAt(sx + 2) + 2, 6, 4);
    }

    /// <summary>The front row runs west from the stand, a house every 7 columns.</summary>
    static (int X, int Y) FrontHouse(World w, int ax, int i)
    {
        int hx = ax - 8 - i * 7;
        return (hx, w.Layout.RoadAt(hx + 2) - 5);
    }

    /// <summary>The homes behind, each over a gap in the front row, so its path runs down between the shops.</summary>
    static (int X, int Y) BackHouse(World w, int ax, int i)
    {
        int hx = ax - 12 - i * 7;
        return (hx, w.Layout.RoadAt(hx + 2) - 12);
    }

    static bool AreaFree(World w, TileRect r, bool cliffs = false) => Bad(w, r, cliffs) == 0;

    /// <summary>
    /// Tiles of r that can't be built on: past the valley's ends, water, raised or tilled ground, buildings,
    /// the farmer's land, and anything the farmer put down. Trees, rocks and weeds are only cleared away.
    /// </summary>
    static int Bad(World w, TileRect r, bool cliffs = false)
    {
        if (r.X < w.MinX + 3 || r.X + r.W >= w.Width - 3 || r.Y <= Horizon + 1 || r.Y + r.H >= Height - 3) return r.W * r.H;
        int bad = cliffs && w.NearCliff(r.X, r.Y, r.W, r.H) ? 6 : 0;
        for (int y = r.Y; y < r.Y + r.H; y++)
            for (int x = r.X; x < r.X + r.W; x++)
            {
                bool ok = w.GroundAt(x, y) is Ground.Grass or Ground.Path or Ground.Sand && w.LevelAt(x, y) == 0
                    && w.BuildingAt(x, y) == null && !w.Layout.Owns(x, y) && w.CropAt(x, y) == null
                    && w.ObjectAt(x, y).Type is not (ObjType.Placed or ObjType.Fence or ObjType.Bench);
                if (!ok) bad++;
            }
        return bad;
    }

    // ───────────────────────── Villages ─────────────────────────

    static readonly string[] NameStart =
    {
        "Ash", "Birch", "Bram", "Cold", "Elder", "Fern", "Frost", "Glen", "Hazel", "Juniper", "Larch",
        "Moss", "Oaken", "Pine", "Rowan", "Stone", "Thistle", "Willow", "Wren", "Yarrow", "Heather", "Lark",
    };
    static readonly string[] NameEnd = { "brook", "by", "dale", "fold", "ford", "hollow", "lea", "mere", "stead", "wick", "holm", "crest" };

    /// <param name="b">Biomes for the columns x0 to x1.</param>
    static List<VillageSite> PlaceVillages(World w, Random rng, Biome[] b, int home, int x0, int x1)
    {
        var l = w.Layout;
        var added = new List<VillageSite>();
        var used = new HashSet<string>(l.Villages.Select(v => v.Name));
        string Name()
        {
            for (int i = 0; ; i++)
            {
                string n = NameStart[rng.Next(NameStart.Length)] + NameEnd[rng.Next(NameEnd.Length)];
                if (used.Add(n) || i > 30) return n;
            }
        }

        for (int x = x0 + 34; x < x1 - 34;)
        {
            if (Math.Abs(x - home) < 78 || b[x - x0] == Biome.Quarry || b[x - x0] == Biome.Highlands && l.Lands == BiomeSize.Small || l.Villages.Any(v => Math.Abs(v.X - x) < 70))
            {
                x += 6;
                continue;
            }
            var site = TryVillage(w, rng, x, rng.Next(3, 8), Name());
            if (site != null)
            {
                HouseStyles.Settle(w, site, used);
                l.Villages.Add(site);
                added.Add(site);
                x += rng.Next(70, 110);
            }
            else x += 8;
        }

        // Lone cottages in the woods, up a little path from the road.
        int span = x1 - x0;
        for (int i = 0; i < Math.Max(2, span / 60); i++)
        {
            int cx = rng.Next(x0 + 24, x1 - 24);
            if (Math.Abs(cx - home) < 60 || l.Villages.Any(v => Math.Abs(v.X - cx) < 34)) continue;
            if (b[cx - x0] is not (Biome.PineForest or Biome.OakWood or Biome.BirchGrove or Biome.Lakeland or Biome.MapleWood or Biome.BlossomGrove or Biome.Marsh)) continue;
            var site = TryCottage(w, rng, cx, Name());
            if (site == null) continue;
            HouseStyles.Settle(w, site, used);
            l.Villages.Add(site);
            added.Add(site);
        }
        return added;
    }

    /// <summary>
    /// Houses above the road with their doors facing it: a front row, and for bigger villages a
    /// second row behind, whose paths run down between the front houses. Lanterns stand at either end.
    /// </summary>
    static VillageSite? TryVillage(World w, Random rng, int cx, int count, string name)
    {
        int front = Math.Min(count, 4), back = count - front;
        int span = front * 4 + (front - 1) * 3;
        int x0 = cx - span / 2;
        var spots = new List<(int X, int Y)>();
        for (int i = 0; i < front; i++)
        {
            int hx = x0 + i * 7;
            int hy = w.Layout.RoadAt(hx + 2) - 5;
            if (SiteFree(w, hx - 1, hy - 1, 6, 6)) spots.Add((hx, hy));
        }
        if (spots.Count < 2) return null;
        // The back row sits behind the gaps, so its paths pass between the front houses.
        for (int i = 0; i < back && i < front - 1; i++)
        {
            int hx = x0 + i * 7 + 3;
            int road = w.Layout.RoadAt(hx + 2);
            int hy = road - 12;
            bool lane = true;
            for (int y = hy + 3; y < road && lane; y++)
                lane = w.GroundAt(hx + 2, y) is Ground.Grass or Ground.Path && w.LevelAt(hx + 2, y) == 0 && w.BuildingAt(hx + 2, y) == null;
            if (lane && SiteFree(w, hx - 1, hy - 1, 6, 5)) spots.Add((hx, hy));
        }

        var site = new VillageSite { Name = name, X = cx, Y = w.Layout.RoadAt(cx) };
        foreach (var (hx, hy) in spots) site.Houses.Add(House(w, rng, hx, hy));

        int left = x0 - 2, right = x0 + span + 1;
        foreach (int lx in new[] { left, right })
        {
            int ly = w.Layout.RoadAt(lx) - 1;
            if (w.GroundAt(lx, ly) == Ground.Grass && w.IsClear(lx, ly)) w.ObjectAt(lx, ly) = WorldObject.Of(ObjType.Lantern);
        }
        // A village well and a bench across the road.
        int wy = w.Layout.RoadAt(cx) + 3;
        if (spots.Count >= 3 && SiteFree(w, cx - 2, wy - 1, 5, 3))
        {
            Clear(w, cx - 2, wy - 1, 5, 3);
            w.AddBuilding(new Building(BuildingKind.Well, cx - 1, wy, 2, 1));
            for (int y = wy - 2; y < wy; y++) w.SetGround(cx, y, Ground.Path);
        }
        int by = w.Layout.RoadAt(cx + 5) + 3;
        if (SiteFree(w, cx + 4, by, 2, 1)) Bench(w, cx + 4, by);
        return site;
    }

    /// <summary>A cottage on its own, set back from the road with a path down to it.</summary>
    static VillageSite? TryCottage(World w, Random rng, int cx, string name)
    {
        int hx = cx - 2, road = w.Layout.RoadAt(cx);
        int hy = road - rng.Next(10, 15);
        if (!SiteFree(w, hx - 1, hy - 1, 6, 6)) return null;
        for (int y = hy + 3; y < road; y++)
            if (w.GroundAt(hx + 2, y) is not (Ground.Grass or Ground.Path) || w.LevelAt(hx + 2, y) != 0) return null;
        var site = new VillageSite { Name = name, X = cx, Y = hy };
        site.Houses.Add(House(w, rng, hx, hy));
        return site;
    }

    static int House(World w, Random rng, int hx, int hy)
    {
        Clear(w, hx - 1, hy - 1, 6, 5);
        var house = new Building(BuildingKind.VillagerHouse, hx, hy, 4, 3) { Style = rng.Next(4) };
        w.AddBuilding(house);
        for (int y = hy + 3; y < w.Layout.RoadAt(hx + 2); y++)
        {
            if (w.GroundAt(hx + 2, y) != Ground.Water) w.SetGround(hx + 2, y, Ground.Path);
            else if (w.IsClear(hx + 2, y)) w.ObjectAt(hx + 2, y) = WorldObject.Placed(World.Bridge);
        }
        // A flower bed beside the door.
        foreach (int fx in new[] { hx - 1, hx + 4 })
            if (w.GroundAt(fx, hy + 2) == Ground.Grass && w.IsClear(fx, hy + 2) && rng.NextDouble() < 0.7)
                w.ObjectAt(fx, hy + 2) = WorldObject.Of(ObjType.Flower, rng.Next(8));
        return house.Id;
    }

    /// <summary>Open, level, dry ground with nothing built on it.</summary>
    static bool SiteFree(World w, int x, int y, int width, int height)
    {
        if (x < w.MinX + 3 || y <= Horizon + 1 || x + width >= w.Width - 3 || y + height >= Height - 3) return false;
        if (w.NearCliff(x, y, width, height)) return false;
        for (int ty = y; ty < y + height; ty++)
            for (int tx = x; tx < x + width; tx++)
            {
                if (w.GroundAt(tx, ty) is not (Ground.Grass or Ground.Sand)) return false;
                if (w.LevelAt(tx, ty) != 0 || w.BuildingAt(tx, ty) != null || w.Layout.Owns(tx, ty)) return false;
            }
        return true;
    }

    static void Clear(World w, int x, int y, int width, int height)
    {
        for (int ty = y; ty < y + height; ty++)
            for (int tx = x; tx < x + width; tx++)
                if (w.InBounds(tx, ty)) w.ObjectAt(tx, ty) = default;
    }

    static void Bench(World w, int x, int y)
    {
        w.ObjectAt(x, y) = WorldObject.Of(ObjType.Bench, 0);
        w.ObjectAt(x + 1, y) = WorldObject.Of(ObjType.Bench, 1);
    }

    /// <summary>Lanterns along the road, so night walks are never pitch dark.</summary>
    static void PlaceLanterns(World w, int x0, int x1)
    {
        // Every 14th column of the whole valley, wherever a stretch begins.
        int first = x0 + (((6 - x0) % 14) + 14) % 14;
        for (int x = Math.Max(first, w.MinX + 6); x < Math.Min(x1, w.Width - 6); x += 14)
        {
            int y = w.Layout.RoadAt(x) - 1;
            if (w.GroundAt(x, y) == Ground.Grass && w.IsClear(x, y) && !w.IsNearBuildingOrPath(x, y - 1, 0))
                w.ObjectAt(x, y) = WorldObject.Of(ObjType.Lantern);
        }
    }

    static void PlaceHorizonEdge(World w, Random rng, int x0, int x1)
    {
        int y = Horizon;
        for (int x = x0; x < x1; x++)
        {
            if (w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y)) continue;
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

    /// <summary>Thick forest along the bottom of the valley, and with <paramref name="sides"/> its two ends.</summary>
    static void PlaceBorderForest(World w, Random rng, int x0, int x1, bool sides)
    {
        for (int y = Horizon; y < Height; y++)
            for (int x = x0; x < x1; x++)
            {
                bool edge = (sides && (x < x0 + 2 || x >= x1 - 2)) || y >= Height - 2;
                bool fringe = !edge && ((sides && (x < x0 + 4 || x >= x1 - 4)) || y >= Height - 3) && rng.NextDouble() < 0.5;
                if (!edge && !fringe) continue;
                if (w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y)) continue;
                w.ObjectAt(x, y) = Tree(rng, 0.25, 0.15);
            }
    }

    static void PlaceWaterPlants(World w, Random rng, int x0, int x1)
    {
        for (int y = Horizon; y < Height; y++)
            for (int x = Math.Max(x0, w.MinX + 1); x < Math.Min(x1, w.Width - 1); x++)
            {
                var g = w.GroundAt(x, y);
                if (g == Ground.Water)
                {
                    bool open = w.GroundAt(x - 1, y) == Ground.Water && w.GroundAt(x + 1, y) == Ground.Water &&
                                w.GroundAt(x, y - 1) == Ground.Water && w.GroundAt(x, y + 1) == Ground.Water;
                    if (open && w.IsClear(x, y) && rng.NextDouble() < 0.09) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Lilypad, rng.Next(3));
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


    /// <summary>A pine, birch or oak, with the right number of hits.</summary>
    public static WorldObject Tree(Random rng, double birch, double oak)
    {
        double r = rng.NextDouble();
        if (r < oak) return WorldObject.Of(ObjType.Oak, rng.Next(3), 8);
        if (r < oak + birch) return WorldObject.Of(ObjType.Birch, rng.Next(3), 5);
        return WorldObject.Of(ObjType.Pine, rng.Next(3), 6);
    }

    /// <summary>The other trees are kinds of the three: a maple and a willow grow as oaks, a cherry as a birch.</summary>
    public const int MapleVariant = 3, WillowVariant = 6, CherryVariant = 3;

    public static WorldObject Maple(Random rng) => WorldObject.Of(ObjType.Oak, MapleVariant + rng.Next(3), 8);
    public static WorldObject Willow(Random rng) => WorldObject.Of(ObjType.Oak, WillowVariant + rng.Next(3), 8);
    public static WorldObject Cherry(Random rng) => WorldObject.Of(ObjType.Birch, CherryVariant + rng.Next(3), 5);

    /// <summary>A tree of the kind that grows in this biome, for a seedling to come up as.</summary>
    public static WorldObject TreeFor(Biome b, Random rng) => b switch
    {
        Biome.MapleWood => rng.NextDouble() < 0.75 ? Maple(rng) : Tree(rng, 0.3, 0.6),
        Biome.BlossomGrove => rng.NextDouble() < 0.8 ? Cherry(rng) : Tree(rng, 0.9, 0),
        Biome.Marsh => rng.NextDouble() < 0.7 ? Willow(rng) : Tree(rng, 0.6, 0.2),
        _ => Tree(rng, 0.3, 0.2),
    };

    public static WorldObject OreRock(string ore, Random rng) => WorldObject.Of(ObjType.Ore, rng.Next(2), OreHp(ore), ore);

    public static int OreHp(string ore) => OreTier(ore) switch
    {
        0 => 3,
        1 => 5,
        2 => 6,
        3 => 9,
        _ => 14,
    };

    /// <summary>The pickaxe needed to break an ore: 0 basic, 1 copper, 2 iron, 3 gold, 4 diamond.</summary>
    public static int OreTier(string ore) => ore switch
    {
        "iron_ore" or "silver_ore" or "quartz" => 1,
        "gold_ore" or "crystal" or "amethyst" or "topaz" or "jade" => 2,
        "ruby" or "sapphire" or "emerald" or "obsidian" or "diamond" => 3,
        "mithril_ore" => 4,
        _ => 0,
    };

    /// <summary>How likely each ore is, in the lowlands and up on the high ground and in the quarry.</summary>
    static readonly (string Ore, double Low, double High)[] OreOdds =
    {
        ("coal", 40, 18), ("copper_ore", 36, 6), ("tin_ore", 24, 5), ("iron_ore", 0, 20), ("silver_ore", 0, 9), ("quartz", 0, 7),
        ("gold_ore", 0, 11), ("crystal", 0, 6), ("amethyst", 0, 4), ("topaz", 0, 3.5), ("jade", 0, 3),
        ("ruby", 0, 1.8), ("sapphire", 0, 1.8), ("emerald", 0, 1.6), ("obsidian", 0, 2.2), ("diamond", 0, 1.2), ("mithril_ore", 0, 0.9),
    };

    static string PickOre(Random rng, bool high)
    {
        double total = OreOdds.Sum(o => high ? o.High : o.Low), r = rng.NextDouble() * total;
        foreach (var (ore, low, hi) in OreOdds)
            if ((r -= high ? hi : low) < 0) return ore;
        return "coal";
    }


    // ───────────────────────── Scattering things ─────────────────────────

    static void ScatterFarmDebris(World w, Random rng)
    {
        var f = w.Farm;
        var pre = w.Layout.PreTilled;
        for (int y = f.Y; y < f.Y + f.H; y++)
            for (int x = f.X; x < f.X + f.W; x++)
            {
                if (w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y)) continue;
                if (x >= pre.X - 1 && x <= pre.X + pre.W && y >= pre.Y - 1 && y <= pre.Y + pre.H) continue;
                double r = rng.NextDouble();
                if (r < 0.10) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Weed, rng.Next(3));
                else if (r < 0.15) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Rock, rng.Next(3));
                else if (r < 0.19) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Twig, rng.Next(2));
                else if (r < 0.205) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Boulder, 0, 4);
                else if (r < 0.215) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Stump, 0, 3);
                else if (r < 0.24) w.ObjectAt(x, y) = WorldObject.Of(ObjType.TallGrass, rng.Next(3));
            }
    }

    enum Region { Home, Meadow, Flowers, PineWood, BirchWood, OakWood, Lakeside, Ridge, Highlands, Quarry, BelowHighlands, South, Marsh, Maples, Blossom }

    static Region RegionOf(World w, int x, int y)
    {
        var l = w.Layout;
        int level = w.LevelAt(x, y);
        var b = l.BiomeAt(x);
        if (level == 2) return Region.Quarry;
        if (level == 1) return b is Biome.Highlands or Biome.Quarry ? Region.Highlands : Region.Ridge;
        bool south = y > l.RoadAt(x) + 1;
        if (!south && Math.Abs(x - l.CabinDoorX) < 32) return Region.Home;
        return b switch
        {
            Biome.PineForest => Region.PineWood,
            Biome.BirchGrove => Region.BirchWood,
            Biome.OakWood => Region.OakWood,
            Biome.Lakeland => Region.Lakeside,
            Biome.Marsh => Region.Marsh,
            Biome.MapleWood => Region.Maples,
            Biome.BlossomGrove => Region.Blossom,
            Biome.Flowerfield => south ? Region.Meadow : Region.Flowers,
            Biome.Highlands or Biome.Quarry => Region.BelowHighlands,
            _ => south ? Region.South : Region.Meadow,
        };
    }

    static void ScatterWilds(World w, Random rng, int x0, int x1)
    {
        var l = w.Layout;
        for (int y = Horizon + 1; y < w.Height - 2; y++)
            for (int x = Math.Max(x0, w.MinX + 2); x < Math.Min(x1, w.Width - 2); x++)
            {
                if (w.Farm.Contains(x, y) || l.Owns(x, y)) continue;
                if (w.GroundAt(x, y) is not (Ground.Grass or Ground.Sand) || !w.IsClear(x, y)) continue;
                if (w.IsNearBuildingOrPath(x, y, 1)) continue;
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
            case Region.PineWood:
                if ((r -= 0.27) < 0) return Tree(rng, 0.15, 0.1);
                if ((r -= 0.10) < 0) return O(ObjType.Fern, 3);
                if ((r -= 0.03) < 0) return O(ObjType.Mushroom, 3);
                if ((r -= 0.015) < 0) return O(ObjType.Log, 2, 4);
                if ((r -= 0.04) < 0) return O(ObjType.TallGrass, 3);
                if ((r -= 0.02) < 0) return O(ObjType.Rock, 3);
                return default;
            case Region.BirchWood:
                if ((r -= 0.17) < 0) return Tree(rng, 0.75, 0.05);
                if ((r -= 0.09) < 0) return O(ObjType.Flower, 8);
                if ((r -= 0.05) < 0) return O(ObjType.Fern, 3);
                if ((r -= 0.07) < 0) return O(ObjType.TallGrass, 3);
                if ((r -= 0.03) < 0) return O(ObjType.TallFlower, 4);
                if ((r -= 0.02) < 0) return O(ObjType.Mushroom, 3);
                return default;
            case Region.OakWood:
                if ((r -= 0.19) < 0) return Tree(rng, 0.15, 0.65);
                if ((r -= 0.04) < 0) return O(ObjType.Bush, 6);
                if ((r -= 0.03) < 0) return WorldObject.Of(ObjType.BerryBush, 0, 1);
                if ((r -= 0.03) < 0) return O(ObjType.Mushroom, 3);
                if ((r -= 0.015) < 0) return O(ObjType.Log, 2, 4);
                if ((r -= 0.07) < 0) return O(ObjType.Fern, 3);
                if ((r -= 0.04) < 0) return O(ObjType.Flower, 8);
                return default;
            case Region.Marsh:
                // Willows, reeds and rushes, wet tussocks and the odd mossy log.
                if ((r -= 0.07) < 0) return Willow(rng);
                if ((r -= 0.10) < 0) return O(ObjType.Reed, 3);
                if ((r -= 0.16) < 0) return O(ObjType.TallGrass, 3);
                if ((r -= 0.04) < 0) return O(ObjType.Fern, 3);
                if ((r -= 0.03) < 0) return O(ObjType.Mushroom, 3);
                if ((r -= 0.02) < 0) return O(ObjType.Log, 2, 4);
                if ((r -= 0.03) < 0) return O(ObjType.TallFlower, 4);
                return default;
            case Region.Maples:
                // Red and orange maples, a few oaks among them, ferns and toadstools in the leaf litter.
                if ((r -= 0.15) < 0) return Maple(rng);
                if ((r -= 0.04) < 0) return Tree(rng, 0.3, 0.6);
                if ((r -= 0.08) < 0) return O(ObjType.Fern, 3);
                if ((r -= 0.04) < 0) return O(ObjType.Mushroom, 3);
                if ((r -= 0.02) < 0) return O(ObjType.Log, 2, 4);
                if ((r -= 0.03) < 0) return O(ObjType.Bush, 6);
                if ((r -= 0.03) < 0) return WorldObject.Of(ObjType.BerryBush, 0, 1);
                return default;
            case Region.Blossom:
                // Cherry trees in pink blossom over flowers and soft grass.
                if ((r -= 0.12) < 0) return Cherry(rng);
                if ((r -= 0.02) < 0) return Tree(rng, 0.9, 0);
                if ((r -= 0.16) < 0) return O(ObjType.Flower, 8);
                if ((r -= 0.06) < 0) return O(ObjType.TallFlower, 4);
                if ((r -= 0.06) < 0) return O(ObjType.TallGrass, 3);
                if ((r -= 0.02) < 0) return O(ObjType.Bush, 6);
                return default;
            case Region.Lakeside:
                if ((r -= 0.05) < 0) return Tree(rng, 0.5, 0.2);
                if ((r -= 0.11) < 0) return O(ObjType.TallGrass, 3);
                if ((r -= 0.08) < 0) return O(ObjType.Flower, 8);
                if ((r -= 0.04) < 0) return O(ObjType.TallFlower, 4);
                if ((r -= 0.02) < 0) return O(ObjType.Bush, 6);
                if ((r -= 0.015) < 0) return O(ObjType.Rock, 3);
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
                if ((r -= 0.02) < 0) return O(ObjType.Bush, 6);
                if ((r -= 0.015) < 0) return O(ObjType.Rock, 3);
                if ((r -= 0.006) < 0) return WorldObject.Of(ObjType.Boulder, 0, 4);
                return default;
            case Region.Meadow:
                if ((r -= 0.05) < 0) return Tree(rng, 0.6, 0.15);
                if ((r -= 0.20) < 0) return O(ObjType.Flower, 8);
                if ((r -= 0.06) < 0) return O(ObjType.TallFlower, 4);
                if ((r -= 0.08) < 0) return O(ObjType.TallGrass, 3);
                if ((r -= 0.03) < 0) return WorldObject.Of(ObjType.BerryBush, 0, 1);
                if ((r -= 0.02) < 0) return O(ObjType.Bush, 6);
                if ((r -= 0.015) < 0) return O(ObjType.Weed, 3);
                return default;
            case Region.Flowers:
                if ((r -= 0.30) < 0) return O(ObjType.Flower, 8);
                if ((r -= 0.10) < 0) return O(ObjType.TallFlower, 4);
                if ((r -= 0.06) < 0) return O(ObjType.TallGrass, 3);
                if ((r -= 0.025) < 0) return Tree(rng, 0.8, 0.1);
                if ((r -= 0.02) < 0) return WorldObject.Of(ObjType.BerryBush, 0, 1);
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
            default: // south of the road
                if ((r -= 0.12) < 0) return Tree(rng, 0.35, 0.2);
                if ((r -= 0.08) < 0) return O(ObjType.Flower, 8);
                if ((r -= 0.04) < 0) return O(ObjType.TallFlower, 4);
                if ((r -= 0.05) < 0) return O(ObjType.Bush, 6);
                if ((r -= 0.06) < 0) return O(ObjType.TallGrass, 3);
                return default;
        }
    }

    /// <summary>Whether trees seed themselves here overnight: woods, and the wild land south of the road.</summary>
    public static bool IsWoodland(World w, int x, int y) =>
        w.Layout.BiomeAt(x) is Biome.PineForest or Biome.OakWood or Biome.BirchGrove or Biome.MapleWood or Biome.BlossomGrove or Biome.Marsh || y > w.Layout.RoadAt(x) + 1;

    /// <summary>A random open grass tile away from the farm, paths and buildings, or null.</summary>
    public static (int X, int Y)? RandomWildTile(World w, Random rng, int tries = 60, Func<int, int, bool>? where = null)
    {
        for (int i = 0; i < tries; i++)
        {
            int x = rng.Next(w.MinX + 2, w.Width - 2), y = rng.Next(w.Horizon + 1, w.Height - 2);
            if (w.Farm.Contains(x, y) || w.Layout.Owns(x, y)) continue;
            if (w.GroundAt(x, y) != Ground.Grass || !w.IsClear(x, y)) continue;
            if (w.IsNearBuildingOrPath(x, y, 1)) continue;
            if (where != null && !where(x, y)) continue;
            return (x, y);
        }
        return null;
    }

    /// <summary>Whether ores grow back here overnight: the raised ground of the highlands and the quarry.</summary>
    public static bool IsQuarryTile(World w, int x, int y) =>
        w.LevelAt(x, y) >= 1 && w.Layout.BiomeAt(x) is Biome.Highlands or Biome.Quarry;

    /// <summary>How many nights a mined-out vein takes to grow back.</summary>
    public static int OreRegrowDays(string ore) => OreTier(ore) switch
    {
        0 => 3,
        1 => 4,
        2 => 5,
        3 => 7,
        _ => 9,
    };

    /// <summary>How many ores an open stretch of highland keeps, per tile.</summary>
    static double OreDensity(World w, int x) => w.Layout.BiomeAt(x) == Biome.Quarry ? 0.08 : 0.03;

    /// <summary>Whether a new ore may grow on this tile.</summary>
    static bool CanGrowOre(World w, int x, int y) =>
        w.IsClear(x, y) && w.GroundAt(x, y) is Ground.Grass or Ground.Sand
        && w.GroundAt(x, y + 1) is not (Ground.Cliff or Ground.Stairs) && !w.IsNearBuildingOrPath(x, y, 1);

    /// <summary>
    /// Overnight: mined-out veins grow back where they were, and where the highlands have run thin
    /// (mined before veins were remembered) new ores push up, so mining never runs dry.
    /// </summary>
    public static int RegrowOres(World w, Random rng)
    {
        int grown = 0;
        for (int i = w.OreBeds.Count - 1; i >= 0; i--)
        {
            var bed = w.OreBeds[i];
            if (--bed.Days > 0) continue;
            if (!w.InBounds(bed.X, bed.Y)) { w.OreBeds.RemoveAt(i); continue; }
            if (w.IsClear(bed.X, bed.Y) && w.GroundAt(bed.X, bed.Y) is Ground.Grass or Ground.Sand or Ground.Path)
            {
                w.ObjectAt(bed.X, bed.Y) = OreRock(bed.Ore, rng);
                w.OreBeds.RemoveAt(i);
                grown++;
            }
            // Something stands on it now; give up after a season.
            else if (bed.Days < -28) w.OreBeds.RemoveAt(i);
        }

        // Top the highlands back up to how rich they were, a few at a time.
        double want = 0;
        int have = 0;
        var open = new List<(int X, int Y)>();
        var waiting = new HashSet<(int, int)>(w.OreBeds.Select(b => (b.X, b.Y)));
        int bottom = Math.Min(w.Height - 2, w.Horizon + 24);
        for (int x = w.MinX + 2; x < w.Width - 2; x++)
        {
            var biome = w.Layout.BiomeAt(x);
            if (biome is not (Biome.Highlands or Biome.Quarry)) continue;
            for (int y = w.Horizon + 1; y < bottom; y++)
            {
                if (w.LevelAt(x, y) < 1) continue;
                var o = w.ObjectAt(x, y);
                if (o.Type == ObjType.Ore) { have++; want += OreDensity(w, x); }
                else if (!waiting.Contains((x, y)) && CanGrowOre(w, x, y)) { open.Add((x, y)); want += OreDensity(w, x); }
            }
        }
        int deficit = (int)want - have - w.OreBeds.Count;
        int count = Math.Min(Math.Max(0, deficit), 2 + Math.Max(0, deficit) / 4);
        for (int i = 0; i < count && open.Count > 0; i++)
        {
            int k = rng.Next(open.Count);
            var (x, y) = open[k];
            open[k] = open[^1];
            open.RemoveAt(open.Count - 1);
            bool high = w.LevelAt(x, y) == 2 || w.Layout.BiomeAt(x) == Biome.Quarry;
            w.ObjectAt(x, y) = OreRock(PickOre(rng, high), rng);
            grown++;
        }
        // And a loose rock or two for stone.
        for (int i = 0; i < 2 && open.Count > 0; i++)
        {
            var (x, y) = open[rng.Next(open.Count)];
            if (w.IsClear(x, y)) w.ObjectAt(x, y) = WorldObject.Of(ObjType.Rock, rng.Next(3));
        }
        return grown;
    }

    // ───────────────────────── Inside houses ─────────────────────────

    public const int RoomHeight = 10;

    /// <summary>
    /// An empty room for a house: two rows of wall at the top, wooden floor, and a doorway
    /// in the middle of the bottom wall. The cabin comes furnished.
    /// </summary>
    public static World CreateInterior(Building b)
    {
        if (Dungeons.IsDungeon(b.Kind)) return Dungeons.CreateInterior(b);
        if (b.Kind == BuildingKind.Greenhouse) return Homestead.CreateGreenhouse(b);
        if (b.Kind == BuildingKind.Workshop) return Homestead.CreateWorkshop(b);
        if (b.Kind == BuildingKind.Treehouse) return Homestead.CreateTreehouse(b);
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
