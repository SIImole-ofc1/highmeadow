namespace Highmeadow.Core;

/// <summary>
/// What a tile is made of. Cliff is the rock face below a higher level; Stairs climb it.
/// Floor and Wall are only used inside houses.
/// </summary>
public enum Ground : byte { Backdrop, Grass, Path, Tilled, Water, Cliff, Stairs, Floor, Wall, Sand }

public enum ObjType : byte
{
    None, Pine, Birch, Stump, Rock, Boulder, Weed, Twig, Flower, Fence, Lantern, Bush, Bench, Forage, Lilypad,
    Oak, Fern, TallGrass, BerryBush, Reed, Log, Ore, Mushroom, TallFlower, Placed, SnowPile,
}

/// <summary>Something standing on a tile: a tree, a rock, a weed, a torch the farmer put down...</summary>
public struct WorldObject
{
    public ObjType Type;
    public byte Variant;
    public sbyte Hp;

    /// <summary>The forage you pick up, the ore inside a rock, or the item that was placed here.</summary>
    public string? Item;

    public readonly bool IsEmpty => Type == ObjType.None;

    public static WorldObject Of(ObjType type, int variant = 0, int hp = 1, string? item = null) =>
        new() { Type = type, Variant = (byte)variant, Hp = (sbyte)hp, Item = item };

    public static WorldObject Placed(string item) => Of(ObjType.Placed, 0, 2, item);
}

/// <summary>
/// What a building is. ShippingBin is the market stand in the home village (a box by the cabin in
/// worlds from before the village); Fountain stands in the village square.
/// </summary>
public enum BuildingKind { Cabin, Stall, ShippingBin, Well, House, Coop, Barn, VillagerHouse, Castle, Crypt, WitchHut, Fountain,
    Greenhouse, Workshop, Treehouse, Windmill, FishPond, HotSpring, Watchtower, HorseStand }

/// <summary>What grows along each stretch of the valley.</summary>
public enum Biome : byte { Meadow, PineForest, BirchGrove, OakWood, Lakeland, Highlands, Quarry, Flowerfield, Marsh, MapleWood, BlossomGrove }

/// <summary>A cluster of villager houses along the road, or a lone cottage.</summary>
public sealed class VillageSite
{
    public string Name { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
    public List<int> Houses { get; set; } = new();
    /// <summary>Which of <see cref="HouseStyles.Regions"/> its cottages are built in; -1 before there were regions.</summary>
    public int Region { get; set; } = -1;

    /// <summary>The farmer's own village, just down the road from the farm, with its market stand.</summary>
    public bool Home { get; set; }

    /// <summary>In the home village: who lives in each of <see cref="Houses"/>, as a key of <see cref="VillagerDb.Folk"/>.</summary>
    public List<string> Folk { get; set; } = new();
}

/// <summary>
/// The shape of a generated valley: where the farm, the road, the villages and each biome are,
/// and which land belongs to the farmer.
/// </summary>
public sealed class WorldLayout
{
    /// <summary>The tile just below the cabin door.</summary>
    public int CabinDoorX { get; set; } = 42;
    public int CabinDoorY { get; set; } = 9;
    public TileRect PreTilled { get; set; } = new(51, 9, 5, 3);
    /// <summary>The nearest to the fountain a merchant's wagon pulls up (see <see cref="MerchantVisit.Along"/>); in a world without one, always here.</summary>
    public int MerchantStopX { get; set; } = 93;
    public int MerchantStopY { get; set; } = 20;

    /// <summary>The column Road and Biomes begin at: below 0 once the valley has grown west.</summary>
    public int Start { get; set; }

    /// <summary>The top row of the two-row road, for every column from Start.</summary>
    public byte[] Road { get; set; } = Array.Empty<byte>();
    public byte[] Biomes { get; set; } = Array.Empty<byte>();
    public List<VillageSite> Villages { get; set; } = new();

    /// <summary>Which ends of the first valley have grown on: 1 east, -1 west.</summary>
    public List<int> Grown { get; set; } = new();

    /// <summary>Whether castles and crypts have been put in this valley (worlds from before them get some when loaded).</summary>
    public bool Ruins { get; set; }

    /// <summary>Whether the witch's hut has been looked for a place in this valley (older worlds get one when loaded).</summary>
    public bool Witch { get; set; }
    /// <summary>Every village has its horse stand (since 1.1.43).</summary>
    public bool Stables { get; set; }

    /// <summary>Whether the home village has been built by the farm (older worlds get it when loaded).</summary>
    public bool HomeVillage { get; set; }

    /// <summary>Whether the home village stands round the cabin (since 1.0.93; before, it was down the road past the stall).</summary>
    public bool HomeByCabin { get; set; }

    /// <summary>Whether the farmer's house and Bruno's stand are in the home village (since 1.1.15; before, the house was up the hill and Bruno far down the road).</summary>
    public bool InVillage { get; set; }

    /// <summary>The country all the valley's houses are built in, picked when the world was made; -1 for each village its own.</summary>
    public int HouseRegion { get; set; } = -1;

    /// <summary>How wide each kind of land is, picked when the world was made.</summary>
    public BiomeSize Lands { get; set; }

    /// <summary>How often there's a village, a castle, a crypt and a witch's hut, picked when the world was made.</summary>
    public Often VillagesOften { get; set; }
    public Often CastlesOften { get; set; }
    public Often CryptsOften { get; set; }
    public Often WitchesOften { get; set; }

    /// <summary>
    /// Whether there's one of these too near already for another to stand here. Those of the first valley count for both ways on
    /// from it, the ones past its ends only for their own, so it doesn't matter which way the farmer explores first.
    /// </summary>
    public bool TooSoon(IEnumerable<int> others, int x, int apart) =>
        others.Any(o => Math.Abs(o - x) < apart && (o >= 0 && o < WorldGen.Width || o < CabinDoorX == x < CabinDoorX));

    /// <summary>Land the farmer owns: they can till and build only here.</summary>
    public List<TileRect> Owned { get; set; } = new();

    /// <summary>The wallpapers and floors bought so far ("paper:stars"): each is there for every room of every house (see <see cref="HomePlans"/>).</summary>
    public List<string> Fittings { get; set; } = new();

    public (int X, int Y) CabinDoorFront => (CabinDoorX, CabinDoorY);
    public (int X, int Y) MerchantStop => (MerchantStopX, MerchantStopY);

    public int RoadAt(int x) => Road.Length == 0 ? 20 : Road[Math.Clamp(x - Start, 0, Road.Length - 1)];
    public Biome BiomeAt(int x) => Biomes.Length == 0 ? Biome.Meadow : (Biome)Biomes[Math.Clamp(x - Start, 0, Biomes.Length - 1)];
    public bool Owns(int x, int y) => Owned.Any(r => r.Contains(x, y));

    /// <summary>The fixed valley of versions before 1.1, for saves made then.</summary>
    public static WorldLayout Legacy(int width, TileRect farm)
    {
        var l = new WorldLayout { Road = Enumerable.Repeat((byte)20, width).ToArray(), Biomes = new byte[width] };
        for (int x = 0; x < width; x++)
            l.Biomes[x] = (byte)(x < 36 ? Biome.PineForest : x < 79 ? Biome.Meadow : x < 120 ? Biome.Flowerfield
                : x < 178 ? Biome.Highlands : Biome.PineForest);
        // Before land could be bought, the whole valley was the farmer's to till.
        l.Owned.Add(new TileRect(0, 0, width, 64));
        return l;
    }
}

public sealed class Building
{
    public int Id { get; set; }
    public BuildingKind Kind { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int W { get; set; }
    public int H { get; set; }

    /// <summary>Which look a villager house has: roof colour and trim.</summary>
    public int Style { get; set; }

    /// <summary>What's in it: eggs, wool and milk waiting in a coop or barn, wheat and flour in a mill, fish in a pond.</summary>
    public List<ItemStack> Produce { get; set; } = new();

    /// <summary>For a house of the farmer's own that something has been changed in: its rooms, their walls and floors and windows. Null until then.</summary>
    public HomePlan? Home { get; set; }

    /// <summary>How big a villager's house has become (see <see cref="HouseGrowth"/>): 0 one floor, 1 two, 2 two with a balcony, a porch and roses.</summary>
    public int Grown { get; set; }
    /// <summary>The day the builders will be done with it; 0 when there aren't any at it.</summary>
    public int ReadyOn { get; set; }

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

    public bool HasInterior => Kind is BuildingKind.Cabin or BuildingKind.House or BuildingKind.Castle or BuildingKind.Crypt
        or BuildingKind.Greenhouse or BuildingKind.Workshop or BuildingKind.Treehouse;
    public bool IsHome => Kind is BuildingKind.Cabin or BuildingKind.House or BuildingKind.VillagerHouse;
    public bool HoldsAnimals => Kind is BuildingKind.Coop or BuildingKind.Barn;

    /// <summary>For a coop or barn: how many lofts have been built on to it, each with room for as many animals again.</summary>
    public int Lofts => HoldsAnimals ? Math.Clamp(Style, 0, MostLofts) : 0;
    public const int MostLofts = 2;
    public int AnimalRoom => HoldsAnimals ? Animal.PerBuilding * (1 + Lofts) : 0;

    /// <summary>The planks of a fish pond's jetty: from the bank in front out to the middle of the water. They can be walked on.</summary>
    public bool JettyAt(int x, int y) => Kind == BuildingKind.FishPond && x == X + W / 2 && y >= Y + H / 2 && y < Y + H;

    /// <summary>The tile in the bottom row with the door in it.</summary>
    public (int X, int Y) Door => (X + W / 2, Y + H - 1);

    /// <summary>The tile just outside the door.</summary>
    public (int X, int Y) DoorFront => (X + W / 2, Y + H);
}

/// <summary>A spot where an ore was mined out. It grows back when the days run down.</summary>
/// <summary>Something put down on the ground (dropped from the backpack), lying there until picked up. Positions are in pixels.</summary>
public sealed class GroundDrop
{
    public string Id { get; set; } = "";
    public int Count { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
}

public sealed class OreBed
{
    public int X { get; set; }
    public int Y { get; set; }
    public string Ore { get; set; } = "coal";
    public int Days { get; set; }
}

public readonly record struct TileRect(int X, int Y, int W, int H)
{
    public bool Contains(int x, int y) => x >= X && x < X + W && y >= Y && y < Y + H;
}

/// <summary>
/// A map: the meadow outside, or the inside of a house. A grid of ground tiles with a height level,
/// and objects, crops and buildings on top.
/// </summary>
public sealed class World
{
    public const int Tile = 16;

    /// <summary>The first column of the map. The valley grows west past it as the farmer explores.</summary>
    public int MinX { get; private set; }

    /// <summary>One past the last column of the map.</summary>
    public int Width { get; private set; }
    public int Height { get; }

    /// <summary>First walkable row. Rows above it are open sky with the mountains behind.</summary>
    public int Horizon { get; }

    /// <summary>How many columns the map has now.</summary>
    public int Span => Width - MinX;

    /// <summary>Goes up each time the map grows, so anything keyed by tile index knows to start again.</summary>
    public int Growth { get; private set; }

    public Ground[] Ground { get; private set; }

    /// <summary>How high each tile is: 0 is the valley floor, 1 and 2 are the raised plateaus.</summary>
    public byte[] Level { get; private set; }

    public bool[] Watered { get; private set; }
    public WorldObject[] Objects { get; private set; }
    public Crop?[] Crops { get; private set; }
    public List<Building> Buildings { get; } = new();

    /// <summary>What is inside each chest, by tile index.</summary>
    public Dictionary<int, ItemStack?[]> Chests { get; } = new();

    /// <summary>Mined-out ore veins, waiting to grow back.</summary>
    public List<OreBed> OreBeds { get; } = new();

    /// <summary>Things lying on the ground, dropped by the farmer.</summary>
    public List<GroundDrop> Drops { get; } = new();

    /// <summary>The most things kept lying about on one map; past it, the oldest go (into the shipping bin, by GameState).</summary>
    public const int MaxDrops = 300;

    /// <summary>The cleared farmland next to the cabin.</summary>
    public TileRect Farm { get; set; }

    /// <summary>Where everything is in a generated valley. Empty for the inside of a house.</summary>
    public WorldLayout Layout { get; set; } = new();

    /// <summary>For the inside of a house: the building it belongs to. 0 for the meadow.</summary>
    public int BuildingId { get; init; }

    public bool IsInterior => BuildingId != 0;

    /// <summary>How an inside looks: a home (0), a castle (1), a crypt (2), a greenhouse (3), a village shop (from <see cref="ShopRooms.ThemeBase"/>), or somebody else's home (from <see cref="HomeRooms.ThemeBase"/>).</summary>
    public int Theme { get; init; }

    /// <summary>Inside a castle or crypt, which is dark and has monsters lying in wait.</summary>
    public bool IsDungeon => Theme is Dungeons.CastleTheme or Dungeons.CryptTheme;

    /// <summary>Under the glass of a greenhouse: there's soil in here, it's never winter, and the light is the day's own.</summary>
    public bool IsGreenhouse => Theme == Dungeons.GreenhouseTheme;

    /// <summary>Inside a village shop, where everything belongs to its keeper.</summary>
    public bool IsShop => Theme is >= ShopRooms.ThemeBase and < HomeRooms.ThemeBase;

    /// <summary>Inside the home of one of the four who can be courted.</summary>
    public bool IsHome => Theme >= HomeRooms.ThemeBase;

    /// <summary>Inside a house of the farmer's own: cabin, house, workshop or treehouse (see <see cref="HomePlans"/>).</summary>
    public bool IsOwnHouse => IsInterior && Theme == Dungeons.HomeTheme;

    /// <summary>Inside a room that belongs to somebody else: nothing is put down, taken or changed here, and it isn't saved.</summary>
    public bool IsSomebodys => Theme >= ShopRooms.ThemeBase;

    /// <summary>The trade of the shop this is the inside of.</summary>
    public VillagerRole ShopRole => (VillagerRole)(Theme - ShopRooms.ThemeBase);

    /// <summary>In a shop: how far its keeper had come when the room was furnished (see <see cref="ShopGrowth"/>).</summary>
    public int ShopRank { get; init; } = 1;

    /// <summary>Where the monsters of a castle or crypt lie in wait.</summary>
    public List<Lair> Lairs { get; } = new();

    int[] _buildingAt;

    /// <param name="width">How many columns, starting at <paramref name="minX"/>.</param>
    public World(int width, int height, int horizon, int minX = 0)
    {
        MinX = minX;
        Width = minX + width;
        Height = height;
        Horizon = horizon;
        Ground = new Ground[width * height];
        Level = new byte[width * height];
        Watered = new bool[width * height];
        Objects = new WorldObject[width * height];
        Crops = new Crop?[width * height];
        _buildingAt = new int[width * height];
        Array.Fill(_buildingAt, -1);
    }

    public int Idx(int x, int y) => y * Span + (x - MinX);
    public int XOf(int i) => i % Span + MinX;
    public int YOf(int i) => i / Span;
    public bool InBounds(int x, int y) => x >= MinX && y >= 0 && x < Width && y < Height;

    /// <summary>
    /// Makes room for more valley: the map now runs from <paramref name="minX"/> to just before
    /// <paramref name="maxX"/>. Everything already there keeps its place; the new columns are empty
    /// sky, ready for the valley generator. Chests move to their tiles' new indices.
    /// </summary>
    public void Grow(int minX, int maxX)
    {
        minX = Math.Min(minX, MinX);
        maxX = Math.Max(maxX, Width);
        if (minX == MinX && maxX == Width) return;
        int oldSpan = Span, span = maxX - minX, shift = MinX - minX;
        T[] Copy<T>(T[] src)
        {
            var dst = new T[span * Height];
            for (int y = 0; y < Height; y++) Array.Copy(src, y * oldSpan, dst, y * span + shift, oldSpan);
            return dst;
        }
        Ground = Copy(Ground);
        Level = Copy(Level);
        Watered = Copy(Watered);
        Objects = Copy(Objects);
        Crops = Copy(Crops);
        var chests = Chests.ToList();
        Chests.Clear();
        int oldMinX = MinX;
        MinX = minX;
        Width = maxX;
        foreach (var (i, slots) in chests)
            Chests[Idx(i % oldSpan + oldMinX, i / oldSpan)] = slots;
        _buildingAt = new int[span * Height];
        Array.Fill(_buildingAt, -1);
        for (int b = 0; b < Buildings.Count; b++)
        {
            var bd = Buildings[b];
            for (int y = bd.Y; y < bd.Y + bd.H; y++)
                for (int x = bd.X; x < bd.X + bd.W; x++)
                    if (InBounds(x, y)) _buildingAt[Idx(x, y)] = b;
        }
        Growth++;
    }

    public Ground GroundAt(int x, int y) => InBounds(x, y) ? Ground[Idx(x, y)] : Core.Ground.Backdrop;
    public void SetGround(int x, int y, Ground g) => Ground[Idx(x, y)] = g;
    public int LevelAt(int x, int y) => InBounds(x, y) ? Level[Idx(x, y)] : 0;
    public ref WorldObject ObjectAt(int x, int y) => ref Objects[Idx(x, y)];

    /// <summary>How many tiles around it a fire keeps warm enough for crops in winter.</summary>
    public static int HeatOf(string? item) => item switch { "campfire" => 3, "brazier" => 4, _ => 0 };

    public const int MaxHeat = 4;

    /// <summary>True when a campfire or brazier stands close enough to keep this tile warm.</summary>
    public bool IsHeated(int x, int y)
    {
        for (int dy = -MaxHeat; dy <= MaxHeat; dy++)
            for (int dx = -MaxHeat; dx <= MaxHeat; dx++)
            {
                int tx = x + dx, ty = y + dy;
                if (!InBounds(tx, ty)) continue;
                var o = Objects[Idx(tx, ty)];
                if (o.Type == ObjType.Placed && HeatOf(o.Item) >= Math.Max(Math.Abs(dx), Math.Abs(dy))) return true;
            }
        return false;
    }

    /// <summary>True near the everbloom, and anywhere in a greenhouse: whatever is sown there grows, any time of year.</summary>
    public bool EverBlooms(int x, int y)
    {
        if (IsGreenhouse) return true;
        const int r = Heirlooms.BloomReach;
        for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
                if (InBounds(x + dx, y + dy) && Objects[Idx(x + dx, y + dy)] is { Type: ObjType.Placed, Item: Heirlooms.Everbloom }) return true;
        return false;
    }

    /// <summary>Something here takes water: tilled soil, or a golden turnip, wherever it stands.</summary>
    public bool Drinks(int i) => Ground[i] == Core.Ground.Tilled || Objects[i] is { Type: ObjType.Placed, Item: Heirlooms.Turnip };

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
        if (b.Id == 0) b.Id = Buildings.Count == 0 ? 1 : Buildings.Max(x => x.Id) + 1;
        Buildings.Add(b);
        int index = Buildings.Count - 1;
        for (int y = b.Y; y < b.Y + b.H; y++)
            for (int x = b.X; x < b.X + b.W; x++)
                if (InBounds(x, y)) _buildingAt[Idx(x, y)] = index;
    }

    /// <summary>Puts a whole new list of buildings in place of the old one, keeping their ids (multiplayer sync).</summary>
    public void SetBuildings(IEnumerable<Building> buildings)
    {
        var list = buildings.ToList();
        Buildings.Clear();
        Array.Fill(_buildingAt, -1);
        foreach (var b in list) AddBuilding(b);
    }

    public Building? FindBuilding(BuildingKind kind) => Buildings.FirstOrDefault(b => b.Kind == kind);
    public Building? BuildingById(int id) => Buildings.FirstOrDefault(b => b.Id == id);

    /// <summary>
    /// What stops a walker. Bushes and small rocks don't: the farmer pushes through a bush (which
    /// wobbles) and steps over a rock without needing to jump.
    /// </summary>
    public static bool IsSolidType(ObjType t) => t is ObjType.Pine or ObjType.Birch or ObjType.Oak or ObjType.Stump
        or ObjType.Boulder or ObjType.Fence or ObjType.Lantern or ObjType.Bench or ObjType.Log or ObjType.Ore;

    /// <summary>
    /// Low things a jump clears: bushes, rocks, logs, stumps, fences, benches, and placed things
    /// that stand no higher than a fence (a chest, a gate, a potted plant). Trees, lamp posts and
    /// boulders are too tall.
    /// </summary>
    public static bool IsLowObject(in WorldObject o)
    {
        if (o.Type != ObjType.Placed)
            return o.Type is ObjType.Rock or ObjType.Bush or ObjType.BerryBush or ObjType.Log or ObjType.Stump
                or ObjType.Ore or ObjType.Fence or ObjType.Bench;
        if (o.Item == null || !ItemDb.Exists(o.Item)) return true;
        return ItemDb.Get(o.Item).Place is { Low: true };
    }

    public static bool IsSolidObject(in WorldObject o)
    {
        if (o.Type != ObjType.Placed) return IsSolidType(o.Type);
        if (o.Item == null || !ItemDb.Exists(o.Item)) return false;
        var place = ItemDb.Get(o.Item).Place;
        if (place == null || !place.Solid) return false;
        return !(place.Opens && o.Variant == 1); // an open gate lets you through
    }

    public static bool IsBlocking(Ground g) => g is Core.Ground.Backdrop or Core.Ground.Water or Core.Ground.Cliff or Core.Ground.Wall;

    /// <summary>Water at the edge of a lake or a river (land beside it): shallow enough to wade through.</summary>
    public bool IsShallow(int x, int y)
    {
        if (GroundAt(x, y) != Core.Ground.Water) return false;
        return Dry(x, y - 1) || Dry(x + 1, y) || Dry(x, y + 1) || Dry(x - 1, y);

        bool Dry(int nx, int ny) => InBounds(nx, ny) && GroundAt(nx, ny) is not (Core.Ground.Water or Core.Ground.Backdrop or Core.Ground.Cliff or Core.Ground.Wall);
    }

    /// <summary>Planks to walk on here: a bridge laid over the water, or a pond's jetty.</summary>
    public bool HasBridge(int x, int y) => InBounds(x, y) && (Objects[Idx(x, y)] is { Type: ObjType.Placed, Item: Bridge } || OnJetty(x, y));

    /// <summary>The jetty of a fish pond.</summary>
    public bool OnJetty(int x, int y) => BuildingAt(x, y) is { Kind: BuildingKind.FishPond } b && b.JettyAt(x, y);

    public const string Bridge = "bridge";

    /// <summary>Water someone can be in: wading at the edge, or on a bridge.</summary>
    public bool Walkable(int x, int y) => IsShallow(x, y) || HasBridge(x, y);

    /// <summary>Solid for everyone, whatever level they are on.</summary>
    public bool IsSolid(int x, int y)
    {
        if (!InBounds(x, y)) return true;
        int i = Idx(x, y);
        if (IsBlocking(Ground[i]) && !(Ground[i] == Core.Ground.Water && Walkable(x, y))) return true;
        if (IsSolidObject(Objects[i])) return true;
        return _buildingAt[i] >= 0 && !OnJetty(x, y);
    }

    /// <summary>
    /// Whether someone standing on <paramref name="level"/> can step onto this tile.
    /// Stairs join a level to the one above it. <paramref name="stairs"/> is the level of the stairs
    /// the walker is on right now, or -1.
    /// </summary>
    /// <summary>
    /// Open water a swimmer can be in: water out past the shallows, with nothing standing in it,
    /// on the swimmer's own level.
    /// </summary>
    public bool Swimmable(int x, int y, int level)
    {
        if (!InBounds(x, y)) return false;
        int i = Idx(x, y);
        return Ground[i] == Core.Ground.Water && Level[i] == level && !IsSolidObject(Objects[i]) && _buildingAt[i] < 0;
    }

    /// <summary>Water too deep to wade: away from the bank and with no bridge over it.</summary>
    public bool IsDeep(int x, int y) => InBounds(x, y) && GroundAt(x, y) == Core.Ground.Water && !IsShallow(x, y) && !HasBridge(x, y);

    public bool CanStand(int x, int y, int level, int stairs = -1)
    {
        if (IsSolid(x, y)) return false;
        int i = Idx(x, y);
        if (Ground[i] == Core.Ground.Stairs) return true;
        int l = Level[i];
        if (l == level) return true;
        return stairs >= 0 && (l == stairs || l == stairs + 1);
    }

    /// <summary>Whether the same placed thing (a wall, a floor) stands on this tile.</summary>
    public bool HasPlaced(int x, int y, string id) =>
        InBounds(x, y) && Objects[Idx(x, y)] is { Type: ObjType.Placed } o && o.Item == id;

    /// <summary>Which sides of a wall or floor join a neighbour of the same kind: 1 north, 2 east, 4 south, 8 west.</summary>
    public int JoinMask(int x, int y, string id) =>
        (HasPlaced(x, y - 1, id) ? 1 : 0) | (HasPlaced(x + 1, y, id) ? 2 : 0)
        | (HasPlaced(x, y + 1, id) ? 4 : 0) | (HasPlaced(x - 1, y, id) ? 8 : 0);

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
                if (BuildingAt(nx, ny) != null || Ground[Idx(nx, ny)] is Core.Ground.Path or Core.Ground.Stairs) return true;
            }
        return false;
    }

    /// <summary>True if any tile in the rectangle is next to a cliff or stairs (so a building there would look wrong).</summary>
    public bool NearCliff(int x, int y, int w, int h)
    {
        for (int ty = y - 1; ty <= y + h; ty++)
            for (int tx = x - 1; tx <= x + w; tx++)
                if (GroundAt(tx, ty) is Core.Ground.Cliff or Core.Ground.Stairs) return true;
        return false;
    }

    public ItemStack?[] ChestAt(int x, int y)
    {
        int i = Idx(x, y);
        if (!Chests.TryGetValue(i, out var slots))
        {
            slots = new ItemStack?[Inventory.ChestSize];
            Chests[i] = slots;
        }
        return slots;
    }
}
