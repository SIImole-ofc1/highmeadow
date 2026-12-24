using System.Text.Json.Serialization;

namespace Highmeadow.Core;

/// <summary>The rooms a house of the farmer's own can have, in a row from west to east with the first one in the middle.</summary>
public enum Wing : byte { Main, West, East, FarWest, FarEast }

/// <summary>A window in the back wall of a room: where its middle is, in half tiles from the room's left wall, and which kind it is.</summary>
public sealed class RoomWindow
{
    public int X { get; set; }
    public string Style { get; set; } = HomePlans.PlainWindow;
}

/// <summary>What one room of a house looks like.</summary>
public sealed class RoomFit
{
    public Wing Wing { get; set; }
    public string Paper { get; set; } = "";
    public string Floor { get; set; } = "";
    public List<RoomWindow> Windows { get; set; } = new();
}

/// <summary>The rooms of a house and how they're done up. It goes with the building: saved with it, and shared with friends.</summary>
public sealed class HomePlan
{
    public List<RoomFit> Rooms { get; set; } = new();

    [JsonIgnore] public int Extra => Rooms.Count(r => r.Wing != Wing.Main);
    public RoomFit? Of(Wing wing) => Rooms.FirstOrDefault(r => r.Wing == wing);

    public HomePlan Copy() => new()
    {
        Rooms = Rooms.Select(r => new RoomFit { Wing = r.Wing, Paper = r.Paper, Floor = r.Floor, Windows = r.Windows.Select(w => new RoomWindow { X = w.X, Style = w.Style }).ToList() }).ToList(),
    };
}

/// <summary>A wallpaper or a floor. Bought once, it's there for every room.</summary>
public sealed record Fitting(string Id, string Name, int Price);

/// <summary>A kind of window, with the size of its panes in pixels.</summary>
public sealed record WindowKind(string Id, string Name, int W, int H);

/// <summary>
/// The insides of the farmer's own houses (cabin, house, workshop and treehouse). Each is one map, wide enough for all
/// the rooms it can ever have, side by side; what hasn't been built yet is solid wall that's never seen. So a new room
/// moves nothing: it's dug out of the wall next to the last one, with a doorway between them.
/// </summary>
public static class HomePlans
{
    /// <summary>The columns of a side room, its outer wall included, and the rows of wall above every floor.</summary>
    public const int SideW = 10, WallRows = 3;

    /// <summary>The rows of the doorways between rooms.</summary>
    public const int DoorTop = WallRows + 2, DoorRows = 2;

    public const string PlainWindow = "plain";

    public static bool Has(BuildingKind kind) => kind is BuildingKind.Cabin or BuildingKind.House or BuildingKind.Workshop or BuildingKind.Treehouse;

    /// <summary>The columns of the first room, both its walls included.</summary>
    public static int MainW(BuildingKind kind) => kind switch { BuildingKind.Workshop => 20, BuildingKind.House => 14, BuildingKind.Treehouse => 10, _ => 12 };
    public static int FloorRows(BuildingKind kind) => kind == BuildingKind.Workshop ? 9 : 7;
    public static int MapW(BuildingKind kind) => MainW(kind) + 4 * SideW;
    public static int MapH(BuildingKind kind) => WallRows + FloorRows(kind) + 1;

    /// <summary>Which rooms a house can have besides its first. (There's only so much room in a tree.)</summary>
    public static IReadOnlyList<Wing> Wings(BuildingKind kind) =>
        kind == BuildingKind.Treehouse ? new[] { Wing.West, Wing.East } : new[] { Wing.West, Wing.East, Wing.FarWest, Wing.FarEast };

    /// <summary>The room a side room is reached through.</summary>
    public static Wing Through(Wing wing) => wing switch { Wing.FarWest => Wing.West, Wing.FarEast => Wing.East, _ => Wing.Main };

    /// <summary>The columns of floor in a room: the first of them and how many.</summary>
    public static (int X, int W) Inner(BuildingKind kind, Wing wing)
    {
        int m = MainW(kind);
        return wing switch
        {
            Wing.FarWest => (1, SideW - 1),
            Wing.West => (SideW + 1, SideW - 1),
            Wing.East => (2 * SideW + m, SideW - 1),
            Wing.FarEast => (3 * SideW + m, SideW - 1),
            _ => (2 * SideW + 1, m - 2),
        };
    }

    /// <summary>The column of the wall between a side room and the one it's reached through.</summary>
    public static int DoorColumn(BuildingKind kind, Wing wing) => wing switch
    {
        Wing.FarWest => SideW,
        Wing.West => 2 * SideW,
        Wing.East => 2 * SideW + MainW(kind) - 1,
        _ => 3 * SideW + MainW(kind) - 1,
    };

    /// <summary>The room a column is in (a wall between two counts with the one nearer the middle).</summary>
    public static Wing WingAt(BuildingKind kind, int x)
    {
        int m = MainW(kind);
        return x < SideW ? Wing.FarWest : x < 2 * SideW ? Wing.West : x < 2 * SideW + m ? Wing.Main : x < 3 * SideW + m ? Wing.East : Wing.FarEast;
    }

    /// <summary>The rooms of a house, whether or not anything has been changed in it.</summary>
    public static HomePlan Of(Building b) => b.Home is { Rooms.Count: > 0 } home && home.Of(Wing.Main) != null ? home : Untouched(b.Kind);

    /// <summary>The rooms of a house, to change something in them.</summary>
    public static HomePlan Edit(Building b)
    {
        if (b.Home?.Of(Wing.Main) == null) b.Home = Untouched(b.Kind).Copy();
        return b.Home!;
    }

    static readonly Dictionary<BuildingKind, HomePlan> _untouched = new();

    static HomePlan Untouched(BuildingKind kind)
    {
        lock (_untouched)
        {
            if (!_untouched.TryGetValue(kind, out var plan)) _untouched[kind] = plan = new HomePlan { Rooms = { Fresh(kind, Wing.Main) } };
            return plan;
        }
    }

    /// <summary>A room as the builders leave it.</summary>
    static RoomFit Fresh(BuildingKind kind, Wing wing)
    {
        int half = Inner(kind, wing).W * 2;
        var at = half switch { > 30 => new[] { 5, 14, half - 14, half - 5 }, > 22 => new[] { 4, 12, half - 4 }, > 18 => new[] { 3, half / 2 + 1, half - 3 }, _ => new[] { 4, half - 4 } };
        string style = kind switch { BuildingKind.Workshop => "wide", BuildingKind.Treehouse => "round", _ => PlainWindow };
        return new RoomFit
        {
            Wing = wing,
            Paper = kind switch { BuildingKind.Workshop => "brick", BuildingKind.Treehouse => "logs", _ => "straw_stripe" },
            Floor = kind == BuildingKind.Workshop ? "flagstones" : "honey_boards",
            Windows = at.Select(x => new RoomWindow { X = x, Style = style }).ToList(),
        };
    }

    // ───────────────────────── The map ─────────────────────────

    /// <summary>The inside of a house, with the rooms it has and what stands in it to begin with.</summary>
    public static World Create(Building b)
    {
        var room = Shell(b);
        int x0 = 2 * SideW, y0 = WallRows - 2; // (as it was laid out before there were side rooms)
        void Put(int x, int y, string item) => room.ObjectAt(x0 + x, y0 + y) = WorldObject.Placed(item);
        switch (b.Kind)
        {
            case BuildingKind.Cabin:
                Put(2, 3, "bed");
                Put(5, 2, "fireplace");
                Put(8, 2, "bookshelf");
                Put(10, 2, "potted_plant");
                Put(8, 5, "table");
                Put(7, 5, "chair");
                Put(5, 6, "rug");
                Put(1, 7, "wardrobe");
                break;
            case BuildingKind.Workshop:
                Put(3, 2, "workbench");
                Put(5, 2, "furnace");
                Put(15, 2, "floor_lamp");
                break;
            case BuildingKind.Treehouse:
                Put(2, 3, "bed");
                Put(5, 5, "rug");
                Put(7, 2, "bookshelf");
                Put(8, 2, "floor_lamp");
                break;
            default:
                Put(7, 5, "rug");
                break;
        }
        return room;
    }

    /// <summary>The walls and floors of a house, with nothing in it.</summary>
    static World Shell(Building b)
    {
        var room = new World(MapW(b.Kind), MapH(b.Kind), 0) { BuildingId = b.Id };
        for (int y = 0; y < room.Height; y++)
            for (int x = 0; x < room.Width; x++) room.SetGround(x, y, Ground.Wall);
        foreach (var r in Of(b).Rooms) Dig(room, b.Kind, r.Wing);
        var exit = WorldGen.RoomExit(room);
        room.SetGround(exit.X, exit.Y, Ground.Floor);
        return room;
    }

    static void Dig(World room, BuildingKind kind, Wing wing)
    {
        var (x0, w) = Inner(kind, wing);
        for (int y = WallRows; y < WallRows + FloorRows(kind); y++)
            for (int x = x0; x < x0 + w; x++) room.SetGround(x, y, Ground.Floor);
        if (wing == Wing.Main) return;
        for (int y = DoorTop; y < DoorTop + DoorRows; y++) room.SetGround(DoorColumn(kind, wing), y, Ground.Floor);
    }

    /// <summary>Whether this is a room from before houses could have more than one.</summary>
    public static bool IsOld(World room, Building b) => Has(b.Kind) && room.Theme == Dungeons.HomeTheme && room.Width != MapW(b.Kind);

    /// <summary>How far everything in an old room moves, in tiles, to stand where it did.</summary>
    public static (int X, int Y) OldOffset => (2 * SideW, WallRows - 2);

    /// <summary>An old room's things, all where they were, in the house as it's laid out now.</summary>
    public static World Moved(World old, Building b)
    {
        var room = Shell(b);
        var (dx, dy) = OldOffset;
        for (int y = 0; y < old.Height; y++)
            for (int x = 0; x < old.Width; x++)
            {
                int nx = x + dx, ny = y + dy;
                if (!room.InBounds(nx, ny)) continue;
                var o = old.ObjectAt(x, y);
                if (o.IsEmpty) continue;
                room.ObjectAt(nx, ny) = o;
                if (old.Chests.TryGetValue(old.Idx(x, y), out var slots)) room.Chests[room.Idx(nx, ny)] = slots;
            }
        foreach (var d in old.Drops) room.Drops.Add(new GroundDrop { Id = d.Id, Count = d.Count, X = d.X + dx * World.Tile, Y = d.Y + dy * World.Tile });
        // Where the farmer has hung something, there's no window.
        if (Of(b).Of(Wing.Main)!.Windows.Any(w => Blocked(room, b.Kind, Wing.Main, w))) Edit(b).Of(Wing.Main)!.Windows.RemoveAll(w => Blocked(room, b.Kind, Wing.Main, w));
        return room;
    }

    // ───────────────────────── New rooms ─────────────────────────

    /// <summary>What the next room costs, by how many have been added already.</summary>
    public static (int Gold, Need[] Needs) Cost(BuildingKind kind, int added)
    {
        if (kind == BuildingKind.Treehouse)
            return added == 0 ? (900, new[] { new Need("wood", 80), new Need("fiber", 30) }) : (1800, new[] { new Need("wood", 120), new Need("fiber", 40), new Need("iron_bar", 2) });
        return added switch
        {
            0 => (1200, new[] { new Need("wood", 60), new Need("stone", 40) }),
            1 => (2500, new[] { new Need("wood", 90), new Need("stone", 60), new Need("iron_bar", 3) }),
            2 => (4500, new[] { new Need("wood", 120), new Need("stone", 90), new Need("gold_bar", 3) }),
            _ => (8000, new[] { new Need("wood", 160), new Need("stone", 120), new Need("gold_bar", 5), new Need("quartz", 6) }),
        };
    }

    /// <summary>What a room is called on the plan.</summary>
    public static string Name(BuildingKind kind, Wing wing) => (kind, wing) switch
    {
        (BuildingKind.Workshop, Wing.Main) => "Workshop",
        (BuildingKind.Workshop, Wing.West) => "Store room",
        (BuildingKind.Workshop, Wing.East) => "Forge",
        (BuildingKind.Workshop, Wing.FarWest) => "Cellar",
        (BuildingKind.Workshop, Wing.FarEast) => "Loom room",
        (BuildingKind.Treehouse, Wing.Main) => "Treetop room",
        (BuildingKind.Treehouse, Wing.West) => "Nest",
        (BuildingKind.Treehouse, Wing.East) => "Lookout",
        (_, Wing.West) => "Bedroom",
        (_, Wing.East) => "Kitchen",
        (_, Wing.FarWest) => "Study",
        (_, Wing.FarEast) => "Sunroom",
        _ => "Living room",
    };

    /// <summary>What stands in a new room when it's done, by tile from its left wall and the top row of its floor.</summary>
    static (int X, int Y, string Item)[] Housewarming(BuildingKind kind, Wing wing) => (kind, wing) switch
    {
        (BuildingKind.Workshop, Wing.East) => new[] { (1, 0, "furnace"), (7, 0, "floor_lamp") },
        (BuildingKind.Workshop, _) => new[] { (1, 0, "chest"), (7, 0, "floor_lamp") },
        (BuildingKind.Treehouse, _) => new[] { (4, 3, "rug"), (7, 0, "floor_lamp") },
        (_, Wing.West) => new[] { (1, 1, "bed"), (4, 3, "rug"), (7, 0, "floor_lamp") },
        (_, Wing.East) => new[] { (4, 0, "stove"), (4, 4, "table"), (3, 4, "chair"), (1, 0, "floor_lamp") },
        (_, Wing.FarWest) => new[] { (2, 0, "bookshelf"), (4, 0, "bookshelf"), (4, 3, "armchair"), (7, 0, "floor_lamp") },
        _ => new[] { (1, 0, "potted_plant"), (7, 0, "potted_plant"), (4, 3, "round_rug") },
    };

    /// <summary>Why a room can't be built just now, or null if it can.</summary>
    public static string? CantBuild(GameState s, Building b, Wing wing, World room)
    {
        var plan = Of(b);
        if (!Wings(b.Kind).Contains(wing) || plan.Of(wing) != null) return "";
        if (plan.Of(Through(wing)) == null) return $"First the {Name(b.Kind, Through(wing)).ToLowerInvariant()}: this one is reached through it.";
        if (room.Width != MapW(b.Kind)) return "";
        // The new doorway has to be free on this side.
        int door = DoorColumn(b.Kind, wing), near = door < room.Width / 2 ? door + 1 : door - 1;
        for (int y = DoorTop; y < DoorTop + DoorRows; y++)
            if (World.IsSolidObject(room.ObjectAt(near, y))) return "Something stands where the doorway goes. Move it out of the way first.";
        var (gold, needs) = Cost(b.Kind, plan.Extra);
        if (!s.IsCreative && s.Gold < gold) return $"The builders want {gold}g.";
        if (!s.IsCreative && needs.FirstOrDefault(n => s.Inventory.Count(n) < n.Count) is { Item: { } missing }) return $"There isn't enough {ItemDb.Get(missing).Name.ToLowerInvariant()}.";
        return null;
    }

    /// <summary>Builds a room on to the house the farmer is in: paid for, dug out, papered like the one next to it, and with something in it.</summary>
    public static bool Build(GameState s, Building b, Wing wing, World room)
    {
        if (CantBuild(s, b, wing, room) != null) return false;
        var plan = Edit(b);
        var (gold, needs) = Cost(b.Kind, plan.Extra);
        if (!s.IsCreative)
        {
            s.Gold -= gold;
            foreach (var n in needs) s.Inventory.Remove(n);
        }
        var next = plan.Of(Through(wing))!;
        var fit = Fresh(b.Kind, wing);
        (fit.Paper, fit.Floor) = (next.Paper, next.Floor);
        if (next.Windows.Count > 0) foreach (var w in fit.Windows) w.Style = next.Windows[0].Style;
        fit.Windows.RemoveAll(w => !Fits(b.Kind, fit, w));
        plan.Rooms.Add(fit);
        plan.Rooms.Sort((p, q) => p.Wing.CompareTo(q.Wing));
        Dig(room, b.Kind, wing);
        var (x0, _) = Inner(b.Kind, wing);
        foreach (var (x, y, item) in Housewarming(b.Kind, wing))
            if (ItemDb.Exists(item) && room.ObjectAt(x0 + x, WallRows + y).IsEmpty) room.ObjectAt(x0 + x, WallRows + y) = WorldObject.Placed(item);
        return true;
    }

    // ───────────────────────── Wallpapers, floors and windows ─────────────────────────

    public static readonly IReadOnlyList<Fitting> Papers = new Fitting[]
    {
        new("straw_stripe", "Straw stripes", 0), new("plaster", "White plaster", 0), new("logs", "Log wall", 0), new("brick", "Red brick", 0),
        new("wainscot", "Oak panelling", 120), new("sage_sprig", "Sage and sprigs", 120), new("rose_sprig", "Rosebuds", 120), new("sky_cloud", "Clouds", 150),
        new("gingham", "Gingham", 150), new("blue_boards", "Seaside boards", 150), new("lemon", "Lemons", 180), new("strawberry", "Strawberries", 180),
        new("birch", "Birch wood", 220), new("mushroom", "Toadstools", 220), new("paws", "Cat paws", 220), new("fish", "Shoal of fish", 220),
        new("damask", "Red damask", 300), new("green_damask", "Green damask", 300), new("stone", "Castle stone", 300), new("snowflake", "Snowflakes", 300),
        new("stars", "Night sky", 400), new("sunset", "Mountains at dusk", 500), new("hearts", "Hearts", 250), new("gold_leaf", "Gold leaf", 900),
    };

    public static readonly IReadOnlyList<Fitting> Floors = new Fitting[]
    {
        new("honey_boards", "Honey boards", 0), new("oak_boards", "Dark oak boards", 0), new("ash_boards", "Pale ash boards", 0), new("flagstones", "Flagstones", 0),
        new("herringbone", "Herringbone", 200), new("terracotta", "Terracotta", 150), new("check", "Black and white", 200), new("blue_tile", "Blue tiles", 200),
        new("red_carpet", "Red carpet", 250), new("green_carpet", "Moss carpet", 250), new("blue_carpet", "Night blue carpet", 250), new("tatami", "Rush mats", 200),
        new("mosaic", "Sun mosaic", 450), new("marble", "White marble", 600), new("parquet_star", "Star parquet", 500), new("grass", "A lawn", 350),
    };

    public static readonly IReadOnlyList<WindowKind> Windows = new WindowKind[]
    {
        new(PlainWindow, "Plain", 22, 18), new("small", "Small", 12, 12), new("wide", "Wide", 34, 18), new("tall", "Tall", 14, 24),
        new("round", "Round", 16, 16), new("arch", "Arched", 18, 24), new("red_curtain", "Red curtains", 24, 19), new("blue_curtain", "Blue curtains", 24, 19),
        new("lace", "White curtains", 24, 19), new("gingham", "Gingham curtains", 24, 19), new("flowers", "Flower box", 22, 16), new("lattice", "Diamond panes", 20, 20),
        new("stained", "Stained glass", 18, 24),
    };

    public static Fitting Paper(string id) => Papers.FirstOrDefault(p => p.Id == id) ?? Papers[0];
    public static Fitting Floor(string id) => Floors.FirstOrDefault(p => p.Id == id) ?? Floors[0];
    public static WindowKind Window(string id) => Windows.FirstOrDefault(p => p.Id == id) ?? Windows[0];

    /// <summary>Whether a wallpaper ("paper:stars") or floor ("floor:marble") is the farm's already, or costs nothing.</summary>
    public static bool Owned(GameState s, string kind, Fitting f) => f.Price == 0 || s.IsCreative || s.Outdoors.Layout.Fittings.Contains($"{kind}:{f.Id}");

    /// <summary>Puts a wallpaper up or a floor down in a room, buying it if need be. False if there isn't the gold for it.</summary>
    public static bool Fit(GameState s, Building b, Wing wing, string? paper = null, string? floor = null)
    {
        if (Of(b).Of(wing) == null) return false;
        var (kind, f) = paper != null ? ("paper", Paper(paper)) : ("floor", Floor(floor ?? ""));
        if (!Owned(s, kind, f))
        {
            if (s.Gold < f.Price) return false;
            s.Gold -= f.Price;
            s.Outdoors.Layout.Fittings.Add($"{kind}:{f.Id}");
        }
        var room = Edit(b).Of(wing)!;
        if (paper != null) room.Paper = f.Id; else room.Floor = f.Id;
        return true;
    }

    /// <summary>The most windows in one room.</summary>
    public static int MostWindows(BuildingKind kind, Wing wing) => Inner(kind, wing).W / 2;

    /// <summary>Whether a window fits here between the corners of the room and its other windows.</summary>
    public static bool Fits(BuildingKind kind, RoomFit room, RoomWindow window)
    {
        int wide = Inner(kind, room.Wing).W * World.Tile, half = Window(window.Style).W / 2 + 4, at = window.X * 8;
        if (at - half < 2 || at + half > wide - 2) return false;
        return room.Windows.All(o => o == window || Math.Abs(o.X * 8 - at) >= half + Window(o.Style).W / 2 + 5);
    }

    /// <summary>Whether something hangs on the wall where this window would go.</summary>
    public static bool Blocked(World room, BuildingKind kind, Wing wing, RoomWindow window)
    {
        var (x0, _) = Inner(kind, wing);
        int half = Window(window.Style).W / 2 + 2, from = x0 + (window.X * 8 - half) / World.Tile, to = x0 + (window.X * 8 + half - 1) / World.Tile;
        for (int y = 0; y < WallRows; y++)
            for (int x = from; x <= to; x++) if (room.InBounds(x, y) && !room.ObjectAt(x, y).IsEmpty) return true;
        return false;
    }

    /// <summary>The window at a tile of the back wall, if there's one.</summary>
    public static RoomWindow? WindowAt(Building b, int x)
    {
        var wing = WingAt(b.Kind, x);
        if (Of(b).Of(wing) is not { } room) return null;
        int px = (x - Inner(b.Kind, wing).X) * World.Tile;
        return room.Windows.FirstOrDefault(w => Math.Abs(w.X * 8 - (px + 8)) < Window(w.Style).W / 2 + 8);
    }

    /// <summary>Puts right whatever a save or a friend's game says about a house that can't be.</summary>
    public static HomePlan? Checked(HomePlan? home, BuildingKind kind)
    {
        if (home == null || !Has(kind) || home.Of(Wing.Main) == null) return null;
        var plan = new HomePlan();
        foreach (var r in home.Rooms.OrderBy(r => r.Wing))
        {
            if (r.Wing != Wing.Main && (!Wings(kind).Contains(r.Wing) || plan.Of(Through(r.Wing)) == null) || plan.Of(r.Wing) != null) continue;
            var fit = new RoomFit { Wing = r.Wing, Paper = Paper(r.Paper).Id, Floor = Floor(r.Floor).Id };
            foreach (var w in r.Windows)
            {
                var at = new RoomWindow { X = w.X, Style = Window(w.Style).Id };
                if (fit.Windows.Count < MostWindows(kind, r.Wing) && Fits(kind, fit, at)) fit.Windows.Add(at);
            }
            plan.Rooms.Add(fit);
        }
        return plan;
    }
}
