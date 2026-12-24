namespace Highmeadow.Core;

/// <summary>A spot in a castle or crypt where a monster lies in wait for the farmer.</summary>
public sealed class Lair
{
    public int X { get; set; }
    public int Y { get; set; }
    public MonsterKind Kind { get; set; }

    /// <summary>One of the guards of the great chest.</summary>
    public bool Guard { get; set; }
}

/// <summary>
/// Old castles and crypts out in the wilds. Each has a door that leads into a big, dark place of
/// rooms and passages, with monsters lying in wait at any hour, piles of gold, chests of loot and,
/// in the farthest room, a great chest with something rare in it. The farther from home, the richer.
/// </summary>
public static class Dungeons
{
    public const string TreasureChest = "treasure_chest", GoldPile = "gold_pile", Sconce = "sconce";
    /// <summary>A chest that isn't: it looks like any other until it's opened, and then it bites.</summary>
    public const string Mimic = "mimic_chest";
    public const string Cobweb = "cobweb", BonePile = "bone_pile", Coffin = "coffin", Throne = "throne", WeaponRack = "weapon_rack";

    /// <summary>Footprints, in tiles.</summary>
    public const int CastleW = 9, CastleH = 5, CryptW = 5, CryptH = 3;

    /// <summary>The look of a map: a home, a castle or a crypt.</summary>
    public const int HomeTheme = 0, CastleTheme = 1, CryptTheme = 2, GreenhouseTheme = 3;

    /// <summary>How likely an ordinary chest in a ruin is to be a mimic, by the ruin's tier.</summary>
    public static double MimicChance(int tier) => 0.25 + 0.05 * Math.Clamp(tier, 0, 2);

    public static bool IsDungeon(BuildingKind kind) => kind is BuildingKind.Castle or BuildingKind.Crypt;

    /// <summary>How rich and well guarded it is, 0 to 3: the farther from home, the more.</summary>
    public static int Tier(Building b) => b.Style / 4;

    /// <summary>Which look it has outside.</summary>
    public static int Look(Building b) => b.Style % 4;

    static readonly string[] CastleNames =
    {
        "Rookhaven", "Greymoor", "Thornwall", "Highcrag", "Duskmere", "Stormwatch", "Oldkeep", "Ashfell",
        "Wolfden", "Briarcliff", "Frostgate", "Mournvale", "Kestrel", "Hollowmere", "Cinderfell", "Larkspire",
    };
    static readonly string[] CryptWords = { "Mossy", "Silent", "Sunken", "Forgotten", "Hollow", "Old", "Weeping", "Crooked", "Ivy", "Lantern" };
    static readonly string[] CryptKinds = { "Barrow", "Crypt", "Tomb", "Catacombs", "Vault" };

    /// <summary>The name shown going in: "Rookhaven Castle", "The Mossy Barrow".</summary>
    public static string Name(Building b)
    {
        int h = Seeds.Mix(b.X, b.Y, 17);
        if (b.Kind == BuildingKind.Castle) return CastleNames[h % CastleNames.Length] + " Castle";
        return $"The {CryptWords[h % CryptWords.Length]} {CryptKinds[h / 7 % CryptKinds.Length]}";
    }

    // ───────────────────────── Out in the valley ─────────────────────────

    /// <summary>
    /// Puts castles and crypts along columns x0 to x1, well away from home and the villages.
    /// With <paramref name="intoOldWorld"/> it is adding them to a world from before there were
    /// any, so it only builds where nothing but wild things stand.
    /// </summary>
    public static int PlaceRuins(World w, int seed, int x0, int x1, bool intoOldWorld = false, int? keepClear = null)
    {
        var rng = new Random(Seeds.Mix(seed, x0, 606));
        int home = w.Layout.CabinDoorX, made = 0;
        for (int x = x0 + 30 + rng.Next(50); x < x1 - 24;)
        {
            if (keepClear is { } k && Math.Abs(x - k) < 14) x += 9;
            else if (TryCastle(w, rng, x, home, intoOldWorld))
            {
                made++;
                x += rng.Next(190, 270);
            }
            else x += 9;
        }
        for (int x = x0 + 16 + rng.Next(40); x < x1 - 12;)
        {
            if (keepClear is { } k && Math.Abs(x - k) < 10) x += 7;
            else if (TryCrypt(w, rng, x, home, intoOldWorld))
            {
                made++;
                x += rng.Next(70, 120);
            }
            else x += 7;
        }
        return made;
    }

    /// <summary>Whether the last one of its kind is too near still, in a world that's to have fewer of them.</summary>
    internal static bool TooSoon(World w, BuildingKind kind, int x, Often often, int medium, int small) =>
        often != Often.Big && w.Layout.TooSoon(w.Buildings.Where(b => b.Kind == kind).Select(b => b.X + b.W / 2), x, often == Often.Medium ? medium : small);

    static int TierAt(int x, int home) => Math.Clamp(Math.Abs(x - home) / 150, 0, 3);

    static bool FarEnough(World w, int cx, int home, int fromHome)
    {
        if (Math.Abs(cx - home) < fromHome) return false;
        if (w.Layout.Villages.Any(v => Math.Abs(v.X - cx) < 26)) return false;
        return !w.Buildings.Any(b => IsDungeon(b.Kind) && Math.Abs(b.X - cx) < 24);
    }

    static bool TryCastle(World w, Random rng, int cx, int home, bool old)
    {
        if (!FarEnough(w, cx, home, 80) || TooSoon(w, BuildingKind.Castle, cx, w.Layout.CastlesOften, 380, 700)) return false;
        int hx = cx - CastleW / 2, road = w.Layout.RoadAt(cx);
        for (int i = 0; i < 4; i++)
        {
            int hy = road - CastleH - rng.Next(3, 9);
            // Room for the towers that rise above it, and the ground in front of the gate.
            if (!Site(w, hx - 1, hy - 2, CastleW + 2, CastleH + 3, old)) continue;
            Clear(w, hx - 1, hy - 2, CastleW + 2, CastleH + 3);
            var castle = new Building(BuildingKind.Castle, hx, hy, CastleW, CastleH) { Style = TierAt(cx, home) * 4 + rng.Next(3) };
            w.AddBuilding(castle);
            PathTo(w, castle, road);
            return true;
        }
        return false;
    }

    static bool TryCrypt(World w, Random rng, int cx, int home, bool old)
    {
        if (!FarEnough(w, cx, home, 64) || TooSoon(w, BuildingKind.Crypt, cx, w.Layout.CryptsOften, 210, 420)) return false;
        var biome = w.Layout.BiomeAt(cx);
        bool wild = biome is Biome.PineForest or Biome.OakWood or Biome.BirchGrove or Biome.Highlands or Biome.Quarry or Biome.Lakeland or Biome.MapleWood or Biome.Marsh;
        if (!wild && rng.NextDouble() < 0.7) return false;
        int hx = cx - CryptW / 2, road = w.Layout.RoadAt(cx);
        for (int i = 0; i < 5; i++)
        {
            int hy = rng.Next(2) == 0 ? road - CryptH - rng.Next(3, 12) : road + 3 + rng.Next(2, 8);
            if (!Site(w, hx - 1, hy - 1, CryptW + 2, CryptH + 2, old)) continue;
            Clear(w, hx - 1, hy - 1, CryptW + 2, CryptH + 2);
            var crypt = new Building(BuildingKind.Crypt, hx, hy, CryptW, CryptH) { Style = TierAt(cx, home) * 4 + rng.Next(2) };
            w.AddBuilding(crypt);
            if (hy < road) PathTo(w, crypt, road);
            return true;
        }
        return false;
    }

    /// <summary>Open, even, dry ground with nothing built on it; for an old world, nothing but wild things on it either.</summary>
    internal static bool Site(World w, int x, int y, int width, int height, bool old)
    {
        if (y <= w.Horizon + 1 || y + height >= w.Height - 3) return false;
        if (x < w.MinX + 3 || x + width > w.Width - 3) return false;
        if (w.NearCliff(x, y, width, height)) return false;
        int level = w.LevelAt(x, y);
        for (int ty = y; ty < y + height; ty++)
            for (int tx = x; tx < x + width; tx++)
            {
                if (w.GroundAt(tx, ty) is not (Ground.Grass or Ground.Sand) || w.LevelAt(tx, ty) != level) return false;
                if (w.BuildingAt(tx, ty) != null || w.Layout.Owns(tx, ty) || w.CropAt(tx, ty) != null) return false;
                if (old && !Wild(w.ObjectAt(tx, ty).Type)) return false;
            }
        if (old && w.OreBeds.Any(b => b.X >= x && b.X < x + width && b.Y >= y && b.Y < y + height)) return false;
        return true;
    }

    internal static bool Wild(ObjType t) => t is ObjType.None or ObjType.Pine or ObjType.Birch or ObjType.Oak or ObjType.Stump
        or ObjType.Rock or ObjType.Boulder or ObjType.Weed or ObjType.Twig or ObjType.Flower or ObjType.Bush
        or ObjType.Forage or ObjType.Fern or ObjType.TallGrass or ObjType.BerryBush or ObjType.Reed or ObjType.Log
        or ObjType.Mushroom or ObjType.TallFlower or ObjType.SnowPile;

    internal static void Clear(World w, int x, int y, int width, int height)
    {
        for (int ty = y; ty < y + height; ty++)
            for (int tx = x; tx < x + width; tx++)
                if (w.InBounds(tx, ty)) w.ObjectAt(tx, ty) = default;
    }

    /// <summary>A footpath from the door down to the road, as far as the ground allows.</summary>
    internal static void PathTo(World w, Building b, int road)
    {
        var (dx, dy) = b.DoorFront;
        int level = w.LevelAt(dx, dy);
        for (int y = dy; y < road; y++)
        {
            if (w.GroundAt(dx, y) is not (Ground.Grass or Ground.Path) || w.LevelAt(dx, y) != level || w.BuildingAt(dx, y) != null) break;
            if (!w.IsClear(dx, y) && !Wild(w.ObjectAt(dx, y).Type)) break;
            w.ObjectAt(dx, y) = default;
            w.SetGround(dx, y, Ground.Path);
        }
    }

    // ───────────────────────── Inside ─────────────────────────

    readonly record struct Room(int X, int Y, int W, int H)
    {
        public int Cx => X + W / 2;
        public int Cy => Y + H / 2;
        public bool Overlaps(Room o, int gap) =>
            X - gap < o.X + o.W && o.X - gap < X + W && Y - gap < o.Y + o.H && o.Y - gap < Y + H;
    }

    /// <summary>How big the inside of a castle or a crypt is, in tiles.</summary>
    public static (int W, int H) InteriorSize(bool castle) => castle ? (64, 40) : (56, 36);

    /// <summary>The golem's chamber at the top of every castle and crypt, where the great chest is.</summary>
    public const int BossRoomW = 17, BossRoomH = 10;

    /// <summary>
    /// The rooms and passages inside a castle or crypt, with its monsters, gold and chests. At the far end,
    /// up at the top, is a great chamber where a stone golem sleeps in front of the great chest.
    /// </summary>
    public static World CreateInterior(Building b)
    {
        bool castle = b.Kind == BuildingKind.Castle;
        int tier = Tier(b);
        var rng = new Random(Seeds.Mix(b.X * 31 + b.Y, b.Id, castle ? 41 : 43));
        var (width, height) = InteriorSize(castle);
        var w = new World(width, height, 0) { BuildingId = b.Id, Theme = castle ? CastleTheme : CryptTheme };
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                w.SetGround(x, y, Ground.Wall);

        var rooms = new List<Room>();
        // The way in, at the bottom in the middle, with the doorway out below it.
        var entry = new Room(width / 2 - 3, height - 6, 7, 5);
        rooms.Add(entry);
        if (castle)
        {
            // A great hall straight ahead, with the throne at the far end.
            rooms.Add(new Room(width / 2 - 8, height - 16, 17, 9));
        }
        // The golem's chamber, as far from the way in as it gets.
        var boss = new Room(width / 2 - BossRoomW / 2, 2, BossRoomW, BossRoomH);
        rooms.Add(boss);
        int want = castle ? 15 : 14;
        for (int tries = 0; tries < 900 && rooms.Count < want; tries++)
        {
            int rw = rng.Next(5, castle ? 12 : 11), rh = rng.Next(4, castle ? 9 : 8);
            var r = new Room(rng.Next(2, width - rw - 2), rng.Next(2, height - rh - 4), rw, rh);
            if (rooms.Any(o => o.Overlaps(r, 2))) continue;
            rooms.Add(r);
        }
        foreach (var r in rooms) Carve(w, r.X, r.Y, r.W, r.H);
        var exit = WorldGen.RoomExit(w);
        w.SetGround(exit.X, exit.Y, Ground.Floor);
        if (castle) Carve(w, width / 2 - 1, height - 7, 3, 1); // the hall opens onto the entrance

        // Passages: each room joined to the nearest one already joined, and a couple of loops.
        var joined = new List<Room> { rooms[0] };
        var left = rooms.Skip(1).ToList();
        while (left.Count > 0)
        {
            var (a, z) = (from j in joined from l in left orderby Math.Abs(j.Cx - l.Cx) + Math.Abs(j.Cy - l.Cy) select (j, l)).First();
            Passage(w, rng, a, z);
            joined.Add(z);
            left.Remove(z);
        }
        for (int i = 0; i < 2 && rooms.Count > 3; i++)
            Passage(w, rng, rooms[rng.Next(1, rooms.Count)], rooms[rng.Next(1, rooms.Count)]);

        // The golem's chamber keeps the great chest.
        var hall = castle ? rooms[1] : rooms[0];
        Furnish(w, rng, rooms, entry, hall, boss, castle, tier);
        return w;
    }

    static void Carve(World w, int x, int y, int width, int height)
    {
        for (int ty = y; ty < y + height; ty++)
            for (int tx = x; tx < x + width; tx++)
                if (tx > 0 && ty > 0 && tx < w.Width - 1 && ty < w.Height - 1) w.SetGround(tx, ty, Ground.Floor);
    }

    /// <summary>A passage two tiles wide between the middles of two rooms, along then up, or up then along.</summary>
    static void Passage(World w, Random rng, Room a, Room b)
    {
        int x0 = a.Cx, y0 = a.Cy, x1 = b.Cx, y1 = b.Cy;
        bool alongFirst = rng.Next(2) == 0;
        int cornerX = alongFirst ? x1 : x0, cornerY = alongFirst ? y0 : y1;
        Line(w, x0, y0, cornerX, cornerY);
        Line(w, cornerX, cornerY, x1, y1);
    }

    static void Line(World w, int x0, int y0, int x1, int y1)
    {
        int dx = Math.Sign(x1 - x0), dy = Math.Sign(y1 - y0);
        int x = x0, y = y0;
        while (true)
        {
            Carve(w, x, y, 2, 2);
            if (x == x1 && y == y1) break;
            x += dx;
            y += dy;
            if (dx != 0 && x == x1) dx = 0;
            if (dy != 0 && y == y1) dy = 0;
        }
    }

    /// <summary>Steps from a tile to every floor tile that can be walked to; -1 where it can't.</summary>
    public static int[] Distances(World w, (int X, int Y) from)
    {
        var d = new int[w.Ground.Length];
        Array.Fill(d, -1);
        var q = new Queue<(int X, int Y)>();
        d[w.Idx(from.X, from.Y)] = 0;
        q.Enqueue(from);
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            int here = d[w.Idx(x, y)];
            foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
            {
                if (!w.InBounds(nx, ny) || w.GroundAt(nx, ny) != Ground.Floor) continue;
                int i = w.Idx(nx, ny);
                if (d[i] >= 0) continue;
                d[i] = here + 1;
                q.Enqueue((nx, ny));
            }
        }
        return d;
    }

    static void Put(World w, int x, int y, string item, int variant = 0)
    {
        if (!w.InBounds(x, y)) return;
        var o = WorldObject.Placed(item);
        o.Variant = (byte)variant;
        w.ObjectAt(x, y) = o;
    }

    /// <summary>A floor tile with nothing on it, not in a doorway or the way through.</summary>
    static bool Free(World w, int x, int y) =>
        w.InBounds(x, y) && w.GroundAt(x, y) == Ground.Floor && w.ObjectAt(x, y).IsEmpty && (x, y) != WorldGen.RoomEntry(w)
        && (x, y) != WorldGen.RoomExit(w);

    /// <summary>A free tile that doesn't stand in a passage: walls on no more than one side.</summary>
    static bool Snug(World w, int x, int y)
    {
        if (!Free(w, x, y)) return false;
        int open = 0;
        foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
            if (w.GroundAt(nx, ny) == Ground.Floor) open++;
        return open >= 3;
    }

    static void Furnish(World w, Random rng, List<Room> rooms, Room entry, Room hall, Room vault, bool castle, int tier)
    {
        // Torches on the walls: along the top of every room, every few tiles.
        foreach (var r in rooms)
            for (int x = r.X + 1; x < r.X + r.W - 1; x += 4)
                if (w.GroundAt(x, r.Y - 1) == Ground.Wall && w.GroundAt(x, r.Y) == Ground.Floor && w.ObjectAt(x, r.Y - 1).IsEmpty)
                    Put(w, x, r.Y - 1, Sconce);

        if (castle)
        {
            // The great hall: a throne at the top, banners either side, and feasting tables left and
            // right of an open aisle up to the throne.
            Put(w, hall.Cx, hall.Y, Throne);
            // And on it, slumped and still, the king who never left.
            w.Lairs.Add(new Lair { X = hall.Cx, Y = hall.Y + 1, Kind = MonsterKind.King, Guard = true });
            Put(w, hall.Cx - 2, hall.Y, "banner");
            Put(w, hall.Cx + 2, hall.Y, "banner");
            foreach (int y in new[] { hall.Y + 3, hall.Y + 5 })
                for (int dx = 3; dx <= 5; dx++)
                {
                    Put(w, hall.Cx - dx, y, "table");
                    Put(w, hall.Cx + dx, y, "table");
                }
            foreach (var (px, py) in new[] { (hall.X + 1, hall.Y + 1), (hall.X + hall.W - 2, hall.Y + 1), (hall.X + 1, hall.Y + hall.H - 2), (hall.X + hall.W - 2, hall.Y + hall.H - 2) })
                Put(w, px, py, "stone_pillar");
        }

        var others = rooms.Where(r => r != entry && r != hall && r != vault).ToList();
        int n = 0;
        foreach (var r in others)
        {
            // Each room is something: a store, an armoury, a library, a tomb.
            int kind = castle ? n % 6 : n % 4;
            n++;
            if (castle && kind == 4)
            {
                // A dining room: a long table down the middle, chairs along both sides.
                int ty = r.Y + r.H / 2;
                for (int x = r.X + 2; x < r.X + r.W - 2; x++)
                {
                    if (Free(w, x, ty)) Put(w, x, ty, "table");
                    if ((x - r.X) % 2 == 0 && Free(w, x, ty - 1)) Put(w, x, ty - 1, "chair");
                    if ((x - r.X) % 2 == 0 && Free(w, x, ty + 1)) Put(w, x, ty + 1, "chair");
                }
            }
            if (castle && kind == 5)
            {
                // A gallery: statues along the top wall, a long rug and banners.
                for (int x = r.X + 1; x < r.X + r.W - 1; x += 3) if (Free(w, x, r.Y)) Put(w, x, r.Y, "owl_statue");
                for (int x = r.X + 2; x < r.X + r.W - 2; x++) if (Free(w, x, r.Y + r.H / 2)) Put(w, x, r.Y + r.H / 2, "rug");
                if (Free(w, r.X, r.Y + 1)) Put(w, r.X, r.Y + 1, "banner");
                if (Free(w, r.X + r.W - 1, r.Y + 1)) Put(w, r.X + r.W - 1, r.Y + 1, "banner");
            }
            if (!castle && kind == 3)
            {
                // A shrine: bone lanterns in a ring, and a heap of old bones in the middle.
                foreach (var (px, py) in new[] { (r.X + 1, r.Y + 1), (r.X + r.W - 2, r.Y + 1), (r.X + 1, r.Y + r.H - 2), (r.X + r.W - 2, r.Y + r.H - 2) })
                    if (Free(w, px, py)) Put(w, px, py, "bone_lantern");
                if (Free(w, r.X + r.W / 2, r.Y + r.H / 2)) Put(w, r.X + r.W / 2, r.Y + r.H / 2, BonePile, 2);
                if (Free(w, r.X + r.W / 2, r.Y)) Put(w, r.X + r.W / 2, r.Y, "shadow_lamp");
            }
            if (castle && kind == 0)
                for (int x = r.X; x < r.X + r.W; x += 2) if (Free(w, x, r.Y)) Put(w, x, r.Y, "bookshelf");
            if (castle && kind == 1)
                for (int x = r.X + 1; x < r.X + r.W - 1; x += 3) if (Free(w, x, r.Y)) Put(w, x, r.Y, WeaponRack);
            if (kind == 2 || (!castle && kind == 0))
            {
                for (int i = 0; i < 4; i++)
                {
                    int x = r.X + rng.Next(r.W), y = r.Y + rng.Next(r.H);
                    if (Snug(w, x, y)) Put(w, x, y, rng.Next(2) == 0 ? "barrel" : "crate");
                }
            }
            if (!castle && kind == 1)
                for (int x = r.X + 1; x < r.X + r.W - 1; x += 3) if (Free(w, x, r.Y + 1) && Free(w, x, r.Y)) Put(w, x, r.Y + 1, Coffin);
            if (r.W >= 8 && r.H >= 6)
                foreach (var (px, py) in new[] { (r.X + 1, r.Y + 1), (r.X + r.W - 2, r.Y + 1), (r.X + 1, r.Y + r.H - 2), (r.X + r.W - 2, r.Y + r.H - 2) })
                    if (Free(w, px, py)) Put(w, px, py, "stone_pillar");
        }

        // Cobwebs in the corners and old bones on the floor.
        foreach (var r in rooms)
        {
            if (rng.NextDouble() < (castle ? 0.35 : 0.7) && Free(w, r.X, r.Y)) Put(w, r.X, r.Y, Cobweb, 0);
            if (rng.NextDouble() < (castle ? 0.35 : 0.7) && Free(w, r.X + r.W - 1, r.Y)) Put(w, r.X + r.W - 1, r.Y, Cobweb, 1);
            for (int i = 0; i < (castle ? 1 : 2); i++)
            {
                int x = r.X + rng.Next(r.W), y = r.Y + rng.Next(r.H);
                if (r != entry && Snug(w, x, y) && rng.NextDouble() < 0.6) Put(w, x, y, BonePile, rng.Next(3));
            }
        }

        // The great chest at the top of the farthest room, then smaller chests and gold elsewhere.
        int vx = vault.Cx, vy = vault.Y;
        if (!Free(w, vx, vy)) w.ObjectAt(vx, vy) = default;
        Put(w, vx, vy, TreasureChest, 2);
        Fill(w.ChestAt(vx, vy), Loot(rng, castle, big: true, tier));
        foreach (int bx in new[] { vx - 2, vx + 2 })
            if (Free(w, bx, vy)) Put(w, bx, vy, "brazier");

        var spots = others.OrderBy(_ => rng.Next()).ToList();
        int chests = 2 + (tier >= 2 ? 1 : 0);
        foreach (var r in spots.Take(chests))
        {
            int x = r.X + rng.Next(r.W);
            var dice = rng;
            if (!Free(w, x, r.Y))
            {
                // Something stands there: another place along the same wall. (Its own dice again.)
                var free = Enumerable.Range(r.X, r.W).Where(fx => Free(w, fx, r.Y)).ToList();
                if (free.Count == 0) continue;
                dice = new Random(Seeds.Mix(w.BuildingId, r.X, r.Y * 11 + 3));
                x = free[dice.Next(free.Count)];
            }
            // Some of them are mimics, more of them in the grander ruins. Its own dice, so the rest of the ruin comes out the same.
            if (new Random(Seeds.Mix(w.BuildingId, x, r.Y * 7 + 5)).NextDouble() < MimicChance(tier))
            {
                Put(w, x, r.Y, Mimic, 0);
                continue;
            }
            Put(w, x, r.Y, TreasureChest, 0);
            Fill(w.ChestAt(x, r.Y), Loot(dice, castle, big: false, tier));
        }
        int piles = 2 + rng.Next(2) + tier / 2;
        for (int i = 0, tries = 0; i < piles && tries < 60; tries++)
        {
            var r = rooms[rng.Next(1, rooms.Count)];
            int x = r.X + rng.Next(r.W), y = r.Y + rng.Next(r.H);
            if (!Snug(w, x, y)) continue;
            Put(w, x, y, GoldPile, rng.Next(2));
            i++;
        }

        // Pillars round the great chamber, and its boss asleep in the middle of it (a golem's a mound of mossy stone).
        foreach (var (px, py) in new[] { (vault.X + 1, vault.Y + 2), (vault.X + vault.W - 2, vault.Y + 2), (vault.X + 1, vault.Y + vault.H - 2), (vault.X + vault.W - 2, vault.Y + vault.H - 2) })
            if (Free(w, px, py)) Put(w, px, py, "stone_pillar");
        w.Lairs.Add(new Lair { X = vault.Cx, Y = vault.Cy + 1, Kind = Monsters.VaultBoss(w.BuildingId), Guard = true });

        // Monsters: a few in every room but the first, and guards around the great chest in grander ruins.
        foreach (var r in rooms)
        {
            if (r == entry) continue;
            int count = (r == vault ? tier : 1 + rng.Next(2)) + (r != vault && r.W * r.H > 50 ? 1 : 0);
            for (int i = 0, tries = 0; i < count && tries < 30; tries++)
            {
                int x = r.X + rng.Next(r.W), y = r.Y + 1 + rng.Next(Math.Max(1, r.H - 1));
                if (!Free(w, x, y) || w.Lairs.Any(l => l.X == x && l.Y == y)) continue;
                var kind = r == vault ? MonsterKind.Skeleton : PickKind(rng, castle, tier);
                w.Lairs.Add(new Lair { X = x, Y = y, Kind = kind, Guard = r == vault });
                i++;
            }
        }
    }

    static MonsterKind PickKind(Random rng, bool castle, int tier)
    {
        double r = rng.NextDouble();
        // Spiders in every ruin, in the corners and the cobwebs: mostly small, a weaver now and then.
        if (r < 0.16) return r < 0.04 + tier * 0.01 ? MonsterKind.Weaver : MonsterKind.Spider;
        r = (r - 0.16) / 0.84;
        // Castles keep mages in their halls and bats in their towers; crypts are haunted, and full of bats.
        if (castle) return r < 0.4 + tier * 0.05 ? MonsterKind.Skeleton : r < 0.6 ? MonsterKind.Mage : r < 0.72 ? MonsterKind.Bat : r < 0.88 ? MonsterKind.Gnome : MonsterKind.Slime;
        return r < 0.32 + tier * 0.08 ? MonsterKind.Skeleton : r < 0.55 ? MonsterKind.Ghost : r < 0.72 ? MonsterKind.Bat : MonsterKind.Slime;
    }

    static void Fill(ItemStack?[] slots, List<ItemStack> loot)
    {
        for (int i = 0; i < loot.Count && i < slots.Length; i++) slots[i] = loot[i];
    }

    // ───────────────────────── Treasure ─────────────────────────

    static readonly (string Id, int Lo, int Hi, int Tier, int Weight)[] LootTable =
    {
        ("coal", 4, 10, 0, 10), ("torch", 4, 9, 0, 6), ("copper_ore", 4, 10, 0, 9), ("copper_bar", 1, 4, 0, 7),
        ("bone", 2, 6, 0, 5), ("shadow_essence", 1, 3, 0, 5), ("iron_ore", 3, 8, 1, 8), ("iron_bar", 1, 3, 1, 6),
        ("gold_ore", 2, 6, 2, 6), ("gold_bar", 1, 2, 2, 4), ("crystal", 1, 3, 2, 4), ("honey", 1, 3, 0, 3),
    };

    /// <summary>What a chest holds: a few stacks of ore, bars, torches and oddments; a great chest more, and a sword.</summary>
    public static List<ItemStack> Loot(Random rng, bool castle, bool big, int tier)
    {
        var got = new List<ItemStack>();
        var pool = LootTable.Where(e => e.Tier <= tier + (big ? 1 : 0) && (castle || e.Id != "honey")).ToArray();
        int n = big ? rng.Next(4, 7) : rng.Next(2, 4);
        for (int i = 0; i < n; i++)
        {
            int total = pool.Sum(e => e.Weight), pick = rng.Next(total);
            var entry = pool[0];
            foreach (var e in pool)
            {
                if (pick < e.Weight)
                {
                    entry = e;
                    break;
                }
                pick -= e.Weight;
            }
            int count = rng.Next(entry.Lo, entry.Hi + 1) + (big ? entry.Hi / 3 : 0);
            if (got.FirstOrDefault(s => s.Id == entry.Id) is { } same) same.Count += count;
            else got.Add(new ItemStack(entry.Id, count));
            // A great chest holds something different in every stack.
            if (big && pool.Length > 1) pool = pool.Where(e => e.Id != entry.Id).ToArray();
        }
        if (big)
        {
            string sword = tier switch { 0 => "copper_sword", 1 => "iron_sword", _ => rng.NextDouble() < 0.5 ? "crystal_sword" : "iron_sword" };
            if (rng.NextDouble() < 0.6) got.Add(new ItemStack(sword, 1));
        }
        return got;
    }

    /// <summary>Rare clothes kept in the great chests, one at a time until the farmer has them all.</summary>
    public static readonly string[] CastleClothes =
        { "silver_circlet", "monocle", "wizard_hat", "pearls", "feather_cap", "glasses_gold", "chain_gold", "watch_gold", "lute", "mantle_ermine" };
    public static readonly string[] CryptClothes = { "horned_helm", "cape_tattered", "hood_shadow", "torc_bronze", "cuff_silver", "explorer_pack" };

    /// <summary>What an ordinary chest may hold besides its loot: the accessories found nowhere else.</summary>
    public static IEnumerable<string> Finds(bool castle) =>
        (castle ? CastleClothes : CryptClothes).Where(id => ClothingDb.Get(id) is { Found: true });

    /// <summary>Gold in a pile on the floor: bigger in castles and far from home.</summary>
    public static int GoldIn(Random rng, bool castle, int big, int tier) =>
        (castle ? rng.Next(40, 111) : rng.Next(25, 76)) * (2 + tier) / 2 * (big == 1 ? 2 : 1);
}
