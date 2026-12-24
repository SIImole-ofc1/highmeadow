namespace Highmeadow.Core;

/// <summary>
/// What the buildings of a farm do besides standing there: the greenhouse where anything grows in any season, the
/// windmill, the fish pond, the hot spring and the watchtower.
/// </summary>
public static class Homestead
{
    // ───────────────────────── The greenhouse ─────────────────────────

    public const int GlassW = 16, GlassH = 12;

    /// <summary>Two beds of twenty-five patches with a path between them, a barrel to fill the can at, and a lamp in each corner.</summary>
    public static World CreateGreenhouse(Building b)
    {
        var room = new World(GlassW, GlassH, 0) { BuildingId = b.Id, Theme = Dungeons.GreenhouseTheme };
        for (int y = 0; y < GlassH; y++)
            for (int x = 0; x < GlassW; x++)
            {
                bool wall = y <= 1 || x == 0 || x == GlassW - 1 || y == GlassH - 1;
                bool bed = y is >= 4 and <= 8 && (x is >= 2 and <= 6 || x is >= 9 and <= 13);
                room.SetGround(x, y, wall ? Ground.Wall : bed ? Ground.Tilled : Ground.Floor);
            }
        var exit = WorldGen.RoomExit(room);
        room.SetGround(exit.X, exit.Y, Ground.Floor);
        room.ObjectAt(7, 2) = WorldObject.Placed("rain_barrel");
        room.ObjectAt(1, 2) = WorldObject.Placed("floor_lamp");
        room.ObjectAt(14, 2) = WorldObject.Placed("floor_lamp");
        return room;
    }

    /// <summary>A long, bare room for chests and machines, with a workbench and a furnace to begin with.</summary>
    public static World CreateWorkshop(Building b)
    {
        const int w = 20, h = 12;
        var room = new World(w, h, 0) { BuildingId = b.Id };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                room.SetGround(x, y, y <= 1 || x == 0 || x == w - 1 || y == h - 1 ? Ground.Wall : Ground.Floor);
        var exit = WorldGen.RoomExit(room);
        room.SetGround(exit.X, exit.Y, Ground.Floor);
        room.ObjectAt(3, 2) = WorldObject.Placed("workbench");
        room.ObjectAt(5, 2) = WorldObject.Placed("furnace");
        room.ObjectAt(15, 2) = WorldObject.Placed("floor_lamp");
        return room;
    }

    /// <summary>A snug round-cornered room up in the branches.</summary>
    public static World CreateTreehouse(Building b)
    {
        const int w = 10;
        var room = new World(w, WorldGen.RoomHeight, 0) { BuildingId = b.Id };
        for (int y = 0; y < WorldGen.RoomHeight; y++)
            for (int x = 0; x < w; x++)
                room.SetGround(x, y, y <= 1 || x == 0 || x == w - 1 || y == WorldGen.RoomHeight - 1 ? Ground.Wall : Ground.Floor);
        var exit = WorldGen.RoomExit(room);
        room.SetGround(exit.X, exit.Y, Ground.Floor);
        room.ObjectAt(2, 3) = WorldObject.Placed("bed");
        room.ObjectAt(w / 2, 5) = WorldObject.Placed("rug");
        room.ObjectAt(7, 2) = WorldObject.Placed("bookshelf");
        room.ObjectAt(8, 2) = WorldObject.Placed("floor_lamp");
        return room;
    }

    // ───────────────────────── Overnight ─────────────────────────

    /// <summary>How much wheat the hopper holds, how much is ground in a night, and how much flour comes of one.</summary>
    public const int MillHolds = 60, MillGrinds = 20, FlourEach = 2;

    /// <summary>The most fish that get on with each other in one pond.</summary>
    public const int PondHolds = 12;

    /// <summary>In how many nights a pond has one more of its fish: the common ones are quick about it.</summary>
    public static int PondNights(string fish) => ItemDb.Exists(fish) ? ItemDb.Get(fish).SellPrice switch { < 50 => 1, < 100 => 2, < 200 => 4, _ => 7 } : 1;

    /// <summary>How many young ones so many fish have in one go.</summary>
    public static int PondYoung(int count) => count < 2 ? 0 : Math.Max(1, count / 4);

    public static ItemStack? Holds(Building b, string id) => b.Produce.Find(st => st.Id == id);
    public static ItemStack? Fish(Building b) => b.Kind == BuildingKind.FishPond ? b.Produce.FirstOrDefault() : null;

    public static void Put(Building b, string id, int count)
    {
        if (Holds(b, id) is { } st) st.Count += count;
        else b.Produce.Add(new ItemStack(id, count));
    }

    static void Take(Building b, string id, int count)
    {
        if (Holds(b, id) is not { } st) return;
        st.Count -= count;
        if (st.Count <= 0) b.Produce.Remove(st);
    }

    /// <summary>The mill grinds and the fish have young ones.</summary>
    public static void Night(GameState s)
    {
        foreach (var b in s.Outdoors.Buildings)
        {
            if (b.Kind == BuildingKind.Windmill && Holds(b, "wheat") is { } wheat)
            {
                int n = Math.Min(MillGrinds, wheat.Count);
                Take(b, "wheat", n);
                Put(b, "flour", n * FlourEach);
            }
            if (Fish(b) is { } fish && fish.Count is >= 2 and < PondHolds && s.Clock.TotalDays % PondNights(fish.Id) == 0)
                fish.Count = Math.Min(PondHolds, fish.Count + PondYoung(fish.Count));
        }
    }

    // ───────────────────────── By hand ─────────────────────────

    public const string Soaked = "soaked";

    /// <summary>Whether the farmer has had their hot bath today.</summary>
    public static bool HasSoaked(GameState s) => s.Counter(Soaked) == s.Clock.TotalDays + 1;

    /// <summary>E at one of them.</summary>
    public static void Use(GameState s, Building b, int x, int y, List<GameEvent> ev)
    {
        switch (b.Kind)
        {
            case BuildingKind.Windmill: Mill(s, b, x, y, ev); break;
            case BuildingKind.FishPond: Pond(s, b, x, y, ev); break;
            case BuildingKind.HotSpring: Soak(s, x, y, ev); break;
            case BuildingKind.Watchtower:
                ev.Add(new(Fx.Message, x, y, s.Clock.IsNight
                    ? "The wooden archer turns its head, just a little. Something's out there."
                    : "Up on the platform stands an archer made of wood. By night it looks after everything within ten paces."));
                break;
        }
    }

    static void Mill(GameState s, Building b, int x, int y, List<GameEvent> ev)
    {
        int inside = Holds(b, "wheat")?.Count ?? 0, room = MillHolds - inside;
        if (s.SelectedItem?.Id == "wheat" && room > 0)
        {
            int n = Math.Min(room, s.Inventory.Slots[s.Inventory.Selected]!.Count);
            s.Inventory.RemoveFromSlot(s.Inventory.Selected, n);
            Put(b, "wheat", n);
            ev.Add(new(Fx.Mill, x, y, $"In it goes: {n} wheat. The stones grind {MillGrinds} a night."));
            return;
        }
        if (Holds(b, "flour") is { } flour)
        {
            Fetch(s, b, flour, flour.Count, x, y, ev);
            return;
        }
        ev.Add(new(Fx.Message, x, y, inside > 0
            ? $"The stones are turning. {inside} wheat still to grind; come back in the morning."
            : $"The hopper's empty. Bring wheat in your hand, and every ear gives {FlourEach} flour overnight."));
    }

    static void Pond(GameState s, Building b, int x, int y, List<GameEvent> ev)
    {
        var fish = Fish(b);
        var held = s.SelectedItem;
        if (held is { Kind: ItemKind.Fish })
        {
            if (fish != null && fish.Id != held.Id)
            {
                ev.Add(new(Fx.Fail, x, y, $"There are {ItemDb.Get(fish.Id).Name} in there. They'd rather keep to themselves."));
                return;
            }
            if (fish is { Count: >= PondHolds })
            {
                ev.Add(new(Fx.Fail, x, y, "The pond's full. Take your rod and catch a few first."));
                return;
            }
            s.Inventory.RemoveFromSlot(s.Inventory.Selected, 1);
            Put(b, held.Id, 1);
            int now = Fish(b)!.Count, nights = PondNights(held.Id);
            ev.Add(new(Fx.Splash, x, y, now < 2
                ? $"The {held.Name} swims round once and looks about for company. With two there'll be young ones."
                : $"{now} {held.Name} now. There'll be more every {(nights == 1 ? "night" : nights + " nights")}, up to {PondHolds}."));
            return;
        }
        if (fish == null) ev.Add(new(Fx.Message, x, y, "Something wild comes up the ditch now and then: fish for it with your rod. Or hold a fish and press E, and it lives here. Two of a kind have young ones."));
        else ev.Add(new(Fx.Message, x, y, fish.Count switch
        {
            1 => $"One {ItemDb.Get(fish.Id).Name}, on its own. It could do with company.",
            2 => $"Two {ItemDb.Get(fish.Id).Name}, going round each other. If you fish for them now there won't be any young ones.",
            _ => $"{fish.Count} {ItemDb.Get(fish.Id).Name}, and hungry. Take your rod: they bite sooner here than anywhere.",
        }));
    }

    /// <summary>One of a pond's fish has been landed, and isn't in the pond any more. False if somebody else got the last one first.</summary>
    public static bool Land(Building b, string id)
    {
        if (Fish(b) is not { } fish || fish.Id != id) return false;
        Take(b, id, 1);
        return true;
    }

    /// <summary>
    /// Whether there's open water at a spot (in pixels of the world): inside the ring of stones and not under the jetty.
    /// </summary>
    public static bool PondWater(Building b, float px, float py)
    {
        float w = b.W * World.Tile, h = b.H * World.Tile, x = px - b.X * World.Tile, y = py - b.Y * World.Tile;
        float dx = (x - w / 2) / (w / 2 - 10), dy = (y - h / 2) / (h / 2 - 11);
        if (dx * dx + dy * dy > 1) return false;
        float planks = b.W / 2 * World.Tile;
        return !(x > planks - 5 && x < planks + World.Tile + 5 && y > b.H / 2 * World.Tile - 9);
    }

    /// <summary>
    /// Where a line cast at a tile of the pond comes down: there if it's open water, or else the nearest there is on the way
    /// to the middle. Under the winter's ice there's only the hole by the end of the jetty.
    /// </summary>
    public static (float X, float Y) PondCast(Building b, int tx, int ty, bool ice)
    {
        var hole = IceHole(b);
        if (ice) return hole;
        float x = tx * World.Tile + 8, y = ty * World.Tile + 8;
        float mx = (b.X + b.W / 2f) * World.Tile - 8, my = (b.Y + b.H / 2f) * World.Tile - 6;
        for (int i = 0; i < 60 && !PondWater(b, x, y); i++)
        {
            float dx = mx - x, dy = my - y, far = MathF.Sqrt(dx * dx + dy * dy);
            if (far < 2) return hole;
            x += dx / far * 2;
            y += dy / far * 2;
        }
        return (x, y);
    }

    /// <summary>The middle of the hole somebody keeps open in the ice, just off the end of the jetty.</summary>
    public static (float X, float Y) IceHole(Building b) => ((b.X + b.W / 2) * World.Tile + 8, (b.Y + b.H / 2) * World.Tile - 15);

    /// <summary>
    /// A pond from before they were half as big again (1.1.37) grows where it stands, if there's room round it: over grass and
    /// what grows wild on it, never over anything the farmer has put there. The jetty stays where it was if it can.
    /// </summary>
    public static int GrowPonds(World w)
    {
        var bp = BlueprintDb.Get(BuildingKind.FishPond);
        int grown = 0;
        foreach (var b in w.Buildings.Where(b => b.Kind == BuildingKind.FishPond && b.W < bp.W).ToList())
        {
            bool Room(int x0, int y0)
            {
                int level = w.LevelAt(b.X, b.Y);
                for (int y = y0; y < y0 + bp.H; y++)
                    for (int x = x0; x < x0 + bp.W; x++)
                    {
                        if (b.Contains(x, y)) continue;
                        if (!w.InBounds(x, y) || y <= w.Horizon || w.BuildingAt(x, y) != null || w.CropAt(x, y) != null || w.LevelAt(x, y) != level
                            || w.GroundAt(x, y) is not (Ground.Grass or Ground.Sand) || !w.Layout.Owns(x, y)) return false;
                        if (w.ObjectAt(x, y).Type is not (ObjType.None or ObjType.Weed or ObjType.Twig or ObjType.Rock or ObjType.Flower or ObjType.Fern or ObjType.TallGrass or ObjType.TallFlower or ObjType.Bush or ObjType.Mushroom)) return false;
                    }
                return !w.IsSolid(x0 + bp.W / 2, y0 + bp.H);
            }
            foreach (int up in new[] { bp.H - b.H, 1, 0 })
            {
                int left = new[] { 1, 0, 2 }.FirstOrDefault(l => Room(b.X - l, b.Y - up), -1);
                if (left < 0) continue;
                (b.X, b.Y, b.W, b.H) = (b.X - left, b.Y - up, bp.W, bp.H);
                for (int y = b.Y; y < b.Y + b.H; y++) for (int x = b.X; x < b.X + b.W; x++) w.ObjectAt(x, y) = default;
                grown++;
                break;
            }
        }
        if (grown > 0) w.SetBuildings(w.Buildings.ToList());
        return grown;
    }

    static void Fetch(GameState s, Building b, ItemStack st, int count, int x, int y, List<GameEvent> ev)
    {
        while (count > 0 && !s.Inventory.CanAdd(st.Id, count)) count--;
        if (count == 0)
        {
            ev.Add(new(Fx.Fail, x, y, "Your backpack is full."));
            return;
        }
        string id = st.Id;
        s.Inventory.Add(id, count);
        Take(b, id, count);
        ev.Add(new(Fx.Collect, x, y, $"+{count} {ItemDb.Get(id).Name}", id, count));
    }

    static void Soak(GameState s, int x, int y, List<GameEvent> ev)
    {
        if (HasSoaked(s))
        {
            ev.Add(new(Fx.Message, x, y, "Your fingers are still wrinkly from the last time. Tomorrow."));
            return;
        }
        s.Counters[Soaked] = s.Clock.TotalDays + 1;
        s.Energy = Math.Min(s.MaxEnergy, s.Energy + s.MaxEnergy * 0.6f);
        s.Health = s.MaxHealth;
        ev.Add(new(Fx.Soak, x, y, "Aaah. The hot water takes every ache out of you."));
    }
}
