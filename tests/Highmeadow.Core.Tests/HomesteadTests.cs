using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class HomesteadTests
{
    static GameState New()
    {
        var s = GameState.NewGame(7);
        s.Gold = 100000;
        return s;
    }

    static Building Put(GameState s, BuildingKind kind)
    {
        var bp = BlueprintDb.Get(kind);
        var b = new Building(kind, s.Outdoors.MinX + 2, s.Outdoors.Horizon + 2, bp.W, bp.H);
        s.Outdoors.AddBuilding(b);
        return b;
    }

    static void Hold(GameState s, string id, int count = 1)
    {
        Array.Clear(s.Inventory.Slots);
        s.Inventory.Add(id, count);
        s.Inventory.Selected = Array.FindIndex(s.Inventory.Slots, st => st?.Id == id);
    }

    [Fact]
    public void EveryBuildingCanBePaidForWithThingsThereAre()
    {
        foreach (var bp in BlueprintDb.All)
        {
            Assert.All(bp.Needs, n => Assert.True(ItemDb.Exists(n.Item), n.Item));
            Assert.True(bp.W is >= 2 and <= 6 && bp.H is >= 2 and <= 5);
        }
        Assert.Equal(10, BlueprintDb.All.Count);
    }

    [Theory]
    [InlineData(BuildingKind.Greenhouse)]
    [InlineData(BuildingKind.Workshop)]
    [InlineData(BuildingKind.Treehouse)]
    public void TheRoomsAreOpenFromTheDoor(BuildingKind kind)
    {
        var s = New();
        var b = Put(s, kind);
        Assert.True(b.HasInterior);
        Assert.Equal(InteractResult.Enter, s.Interact(b.Door.X, b.Door.Y, new()));
        s.Enter(b);
        var room = s.World;
        var seen = new HashSet<(int, int)>();
        var todo = new Queue<(int X, int Y)>();
        todo.Enqueue(WorldGen.RoomEntry(room));
        while (todo.Count > 0)
        {
            var (x, y) = todo.Dequeue();
            if (room.IsSolid(x, y) || !seen.Add((x, y))) continue;
            foreach (var (dx, dy) in new[] { (0, 1), (1, 0), (0, -1), (-1, 0) }) todo.Enqueue((x + dx, y + dy));
        }
        for (int y = 0; y < room.Height; y++)
            for (int x = room.MinX; x < room.Width; x++)
                if (!room.IsSolid(x, y)) Assert.Contains((x, y), seen);
    }

    [Fact]
    public void AnythingGrowsUnderGlassInWinter()
    {
        var s = New();
        s.Clock.SetTo(1, Season.Winter, 5, GameClock.DayStart, 0);
        s.Enter(Put(s, BuildingKind.Greenhouse));
        var crop = CropDb.All.First(c => !c.GrowsIn(Season.Winter) && !c.Regrows);
        var seed = ItemDb.All.First(i => i.CropId == crop.Id);
        Hold(s, seed.Id, 5);
        s.UseSelected(3, 5, new());
        var room = s.World;
        Assert.NotNull(room.CropAt(3, 5));
        for (int n = 0; n < 40 && room.CropAt(3, 5) is { IsMature: false }; n++)
        {
            Assert.True(s.NeedsWater(3, 5));
            room.Watered[room.Idx(3, 5)] = true;
            DayCycle.EndDay(s, false);
            Assert.Equal(Ground.Tilled, room.GroundAt(12, 7));
        }
        Assert.True(room.CropAt(3, 5) is { IsMature: true, Dead: false });
    }

    [Fact]
    public void WhatGrowsUnderGlassIsKeptInTheSave()
    {
        var s = New();
        var b = Put(s, BuildingKind.Greenhouse);
        s.Enter(b);
        s.World.Crops[s.World.Idx(4, 6)] = new Crop(CropDb.All[0].Id);
        var again = SaveSystem.FromData(SaveSystem.ToData(s));
        var room = again.Interiors[b.Id];
        Assert.True(room.IsGreenhouse);
        Assert.Equal(CropDb.All[0].Id, room.CropAt(4, 6)!.Def.Id);
        Assert.Equal(BuildingKind.Greenhouse, again.Outdoors.BuildingById(b.Id)!.Kind);
    }

    [Fact]
    public void APumpByTheBarrelWatersTheBeds()
    {
        var s = New();
        s.Enter(Put(s, BuildingKind.Greenhouse));
        var w = s.World;
        Assert.Null(s.CantPlace(ItemDb.Get("pump"), 7, 3));
        Assert.NotNull(s.CantPlace(ItemDb.Get("pump"), 7, 9));
        Assert.Null(s.CantPlace(ItemDb.Get("sprinkler"), 5, 5));
        Assert.Null(s.CantPlace(ItemDb.Get("garden_gnome"), 7, 9));
        Assert.NotNull(s.CantPlace(ItemDb.Get("bee_house"), 7, 9));
        w.ObjectAt(7, 3) = WorldObject.Placed("pump");
        for (int y = 4; y <= 5; y++) w.ObjectAt(7, y) = WorldObject.Placed("pipe");
        w.ObjectAt(6, 5) = WorldObject.Placed("sprinkler");
        Irrigation.Refresh(w);
        Assert.True(Irrigation.IsWet(w.ObjectAt(6, 5)));
        DayCycle.EndDay(s, false);
        Assert.True(w.IsWatered(5, 4) && w.IsWatered(5, 6));
        Assert.False(w.IsWatered(2, 8));
    }

    [Fact]
    public void TheMillGrindsOvernight()
    {
        var s = New();
        var b = Put(s, BuildingKind.Windmill);
        Hold(s, "wheat", 50);
        s.Interact(b.Door.X, b.Door.Y, new());
        Assert.Equal(0, s.Inventory.Count("wheat"));
        DayCycle.EndDay(s, false);
        Assert.Equal(30, Homestead.Holds(b, "wheat")!.Count);
        s.Interact(b.Door.X, b.Door.Y, new());
        Assert.Equal(40, s.Inventory.Count("flour"));
        Assert.Null(Homestead.Holds(b, "flour"));
        for (int i = 0; i < 3; i++) DayCycle.EndDay(s, false);
        s.Interact(b.Door.X, b.Door.Y, new());
        Assert.Equal(100, s.Inventory.Count("flour"));
    }

    [Fact]
    public void ThePondFillsUpWithFishOfItsOwn()
    {
        var s = New();
        var b = Put(s, BuildingKind.FishPond);
        // The farmer's own don't go in, whatever they are.
        foreach (var id in new[] { "trout", "carp", "golden_koi" })
        {
            Hold(s, id, 2);
            s.Interact(b.Door.X, b.Door.Y, new());
            Assert.Equal(2, s.Inventory.Count(id));
            Assert.Empty(Homestead.Fish(b));
        }
        DayCycle.EndDay(s, false);
        Assert.Equal(Homestead.PondNightly, Homestead.FishCount(b));
        for (int i = 0; i < 12; i++) DayCycle.EndDay(s, false);
        Assert.Equal(Homestead.PondHolds, Homestead.FishCount(b));
        Assert.True(Homestead.Fish(b).Count >= 3, "different ones");
        Assert.All(Homestead.Fish(b), f => Assert.True(ItemDb.Exists(f.Id) && FishDb.Find(f.Id) != null, f.Id));
        // What bites lives there, and nobody scoops them out by hand: they're landed one at a time, down to the last.
        Array.Clear(s.Inventory.Slots);
        s.Interact(b.Door.X, b.Door.Y, new());
        Assert.Equal(Homestead.PondHolds, Homestead.FishCount(b));
        Assert.False(Homestead.Land(b, "alpine_char"));
        var rng = new Random(5);
        for (int i = Homestead.PondHolds; i > 0; i--)
        {
            var bit = Homestead.Biting(b, rng);
            Assert.NotNull(bit);
            Assert.True(Homestead.Land(b, bit!.Id));
            Assert.Equal(i - 1, Homestead.FishCount(b));
        }
        Assert.Null(Homestead.Biting(b, rng));
        Assert.Empty(Homestead.Fish(b));
    }

    [Fact]
    public void EveryFishOfThePondComesUpTheDitchSometime()
    {
        var rng = new Random(3);
        var seen = new HashSet<string>();
        for (int i = 0; i < 4000; i++) seen.Add(FishDb.PickForPond(rng));
        Assert.True(FishDb.Pond.All(f => seen.Contains(f.Id)));
        Assert.True(FishDb.Pond.Count >= 8);
    }

    [Fact]
    public void ThePondsJettyIsForWalkingOn()
    {
        var s = New();
        var w = s.Outdoors;
        for (int y = w.Horizon + 1; y < w.Horizon + 10; y++)
            for (int x = w.MinX + 1; x < w.MinX + 11; x++) { w.ObjectAt(x, y) = default; w.SetGround(x, y, Ground.Grass); w.Level[w.Idx(x, y)] = 0; }
        var b = Put(s, BuildingKind.FishPond);
        Assert.Equal((6, 5), (b.W, b.H));
        int planks = 0;
        for (int y = b.Y; y < b.Y + b.H; y++)
            for (int x = b.X; x < b.X + b.W; x++)
            {
                Assert.Equal(!b.JettyAt(x, y), w.IsSolid(x, y));
                if (b.JettyAt(x, y)) planks++;
            }
        Assert.Equal(3, planks);
        Assert.True(b.JettyAt(b.Door.X, b.Door.Y));
        // From the bank in front out to the end of it, and no further; and not off the side.
        Assert.True(w.CanStand(b.DoorFront.X, b.DoorFront.Y - 3, w.LevelAt(b.X, b.Y)));
        Assert.False(w.CanStand(b.DoorFront.X, b.DoorFront.Y - 4, w.LevelAt(b.X, b.Y)));
        Assert.False(w.CanStand(b.DoorFront.X + 1, b.DoorFront.Y - 2, w.LevelAt(b.X, b.Y)));
        // A line aimed at any of its tiles comes down in open water, in winter in the hole in the ice.
        for (int y = b.Y; y < b.Y + b.H; y++)
            for (int x = b.X; x < b.X + b.W; x++)
            {
                var (px, py) = Homestead.PondCast(b, x, y, false);
                Assert.True(Homestead.PondWater(b, px, py), $"{x - b.X},{y - b.Y}");
                Assert.Equal(Homestead.IceHole(b), Homestead.PondCast(b, x, y, true));
            }
        var hole = Homestead.IceHole(b);
        Assert.True(Homestead.PondWater(b, hole.X, hole.Y));
    }

    [Fact]
    public void AnOldPondGrowsWhereThereIsRoom()
    {
        var s = New();
        var w = s.Outdoors;
        var f = w.Farm;
        void Clear(int cx, int cy)
        {
            for (int y = cy - 4; y < cy + 6; y++)
                for (int x = cx - 4; x < cx + 9; x++) { w.ObjectAt(x, y) = default; w.Crops[w.Idx(x, y)] = null; w.SetGround(x, y, Ground.Grass); }
        }
        int px = f.X + f.W / 2, py = f.Y + f.H / 2;
        Clear(px, py);
        w.ObjectAt(px - 1, py) = new WorldObject { Type = ObjType.Weed };
        var b = new Building(BuildingKind.FishPond, px, py, 4, 3);
        w.AddBuilding(b);
        Homestead.Put(b, "trout", 3);
        var door = b.Door;
        Assert.Equal(1, Homestead.GrowPonds(w));
        Assert.Equal((6, 5), (b.W, b.H));
        Assert.Equal(door, b.Door);
        Assert.Equal(3, Homestead.FishCount(b));
        Assert.Same(b, w.BuildingAt(b.X, b.Y));
        Assert.Equal(0, Homestead.GrowPonds(w));
        // Walled in by what the farmer has put there, it stays as it is.
        w.SetBuildings(w.Buildings.Where(o => o != b).ToList());
        Clear(px, py);
        var c = new Building(BuildingKind.FishPond, px, py, 4, 3);
        w.AddBuilding(c);
        for (int y = py - 1; y <= py + 3; y++) { w.ObjectAt(px - 1, y) = WorldObject.Placed("chest"); w.ObjectAt(px + 4, y) = WorldObject.Placed("chest"); }
        Assert.Equal(0, Homestead.GrowPonds(w));
        Assert.Equal((4, 3), (c.W, c.H));
        Assert.True(w.CanStand(c.Door.X, c.Door.Y, w.LevelAt(px, py)));
    }

    [Fact]
    public void TheSpringHelpsOnceADay()
    {
        var s = New();
        var b = Put(s, BuildingKind.HotSpring);
        s.Health = 5;
        s.Energy = 1;
        s.Interact(b.Door.X, b.Door.Y, new());
        Assert.Equal(s.MaxHealth, s.Health);
        Assert.True(s.Energy > s.MaxEnergy * 0.55f);
        s.Health = 5;
        s.Interact(b.Door.X, b.Door.Y, new());
        Assert.Equal(5, s.Health);
        DayCycle.EndDay(s, false);
        s.Health = 5;
        s.Interact(b.Door.X, b.Door.Y, new());
        Assert.Equal(s.MaxHealth, s.Health);
    }

    [Fact]
    public void TheSickleReapsAndSows()
    {
        var s = New();
        var w = s.World;
        var crop = CropDb.All.First(c => c.GrowsIn(Season.Spring) && !c.Regrows);
        var seed = ItemDb.All.First(i => i.CropId == crop.Id);
        var f = w.Layout.PreTilled;
        int cx = f.X + 1, cy = f.Y + 1;
        for (int y = cy - 1; y <= cy + 1; y++)
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                w.ObjectAt(x, y) = default;
                w.SetGround(x, y, Ground.Tilled);
                var c = new Crop(crop.Id);
                while (!c.IsMature) c.Grow();
                w.Crops[w.Idx(x, y)] = c;
            }
        Hold(s, "harvest_sickle");
        s.Inventory.Add(seed.Id, 4);
        s.UseSelected(cx, cy, new());
        Assert.True(s.Inventory.Count(crop.Id) >= 9, $"{s.Inventory.Count(crop.Id)} {crop.Id}, seeds {s.Inventory.Count(seed.Id)}, {s.SelectedItem?.Id}: {string.Join(" | ", s.Inventory.Slots.Where(z => z != null).Select(z => z!.Id + z.Count))}");
        Assert.Equal(0, s.Inventory.Count(seed.Id));
        int sown = 0;
        for (int y = cy - 1; y <= cy + 1; y++)
            for (int x = cx - 1; x <= cx + 1; x++)
                if (w.CropAt(x, y) is { IsMature: false }) sown++;
        Assert.InRange(sown, 3, 4);
    }

    [Fact]
    public void TheSledgehammerBreaksThreeForOneBlow()
    {
        var s = New();
        var w = s.World;
        int x = w.Layout.CabinDoorX, y = w.Layout.CabinDoorY + 3;
        for (int i = -2; i <= 2; i++) w.ObjectAt(x + i, y) = WorldObject.Of(ObjType.Rock);
        s.Facing = 1;
        Hold(s, "sledgehammer");
        float before = s.Energy;
        s.UseSelected(x, y, new());
        Assert.True(w.ObjectAt(x - 1, y).IsEmpty && w.ObjectAt(x, y).IsEmpty && w.ObjectAt(x + 1, y).IsEmpty);
        Assert.False(w.ObjectAt(x - 2, y).IsEmpty);
        Assert.InRange(before - s.Energy, 0.5f, GameState.ToolEnergy * 1.5f);
    }

    [Fact]
    public void EverythingNewCanBeMadeAndPutSomewhere()
    {
        foreach (var id in Furnishings.Placed)
        {
            var d = ItemDb.Get(id);
            Assert.True(d.Place!.Decor && RecipeDb.All.Any(r => r.Def.Id == id), id);
        }
        Assert.All(Furnishings.Presents.Keys, id => Assert.True(Bonds.CanGive(ItemDb.Get(id)), id));
    }

    [Fact]
    public void EverybodyIsGladOfAPresent()
    {
        var s = New();
        foreach (var v in s.Villagers)
            foreach (var id in Furnishings.Presents.Keys)
            {
                var taste = Bonds.TasteFor(v, ItemDb.Get(id));
                Assert.True(taste >= Taste.Likes, $"{v.Name}: {id} {taste}");
                if (Furnishings.AlwaysWanted(id, v.Folk)) Assert.Equal(Taste.Loves, taste);
            }
    }

    [Fact]
    public void GatesOpenAndFencesDont()
    {
        var s = New();
        var w = s.World;
        int x = w.Layout.CabinDoorX, y = w.Layout.CabinDoorY + 3;
        foreach (var id in Furnishings.Gates)
        {
            w.ObjectAt(x, y) = WorldObject.Placed(id);
            Assert.True(w.IsSolid(x, y) && s.CanInteract(x, y), id);
            s.Interact(x, y, new());
            Assert.False(w.IsSolid(x, y), id);
        }
        foreach (var id in Furnishings.Fences)
        {
            w.ObjectAt(x, y) = WorldObject.Placed(id);
            Assert.True(w.IsSolid(x, y), id);
        }
    }

    [Fact]
    public void FriendsTendTheSameGreenhouse()
    {
        var host = New();
        var b = Put(host, BuildingKind.Greenhouse);
        host.Enter(b);
        var theirs = host.World;
        var guest = New();
        guest.Outdoors.AddBuilding(new Building(b.Kind, b.X, b.Y, b.W, b.H));

        // The room comes whole through the door, as it does over the wire.
        var json = System.Text.Json.JsonSerializer.Serialize(SaveSystem.ToMap(theirs), SaveSystem.Options);
        var mine = SaveSystem.FromMap(System.Text.Json.JsonSerializer.Deserialize<MapData>(json, SaveSystem.Options)!);
        Assert.True(mine.IsGreenhouse);
        guest.Interiors[b.Id] = mine;
        guest.Enter(guest.Outdoors.BuildingById(b.Id)!);
        Highmeadow.Core.Net.WorldSync up = new(), down = new();
        up.Reset(mine);
        down.Reset(theirs);

        // The guest sows and waters in the middle of winter: the host has the plant, and the wet soil.
        guest.Clock.SetTo(1, Season.Winter, 3, 600, 0);
        host.Clock.SetTo(1, Season.Winter, 3, 600, 0);
        Hold(guest, "tomato_seeds", 1);
        guest.UseSelected(3, 5, new());
        Assert.NotNull(guest.World.CropAt(3, 5));
        guest.World.Watered[guest.World.Idx(3, 5)] = true;
        down.ApplyTiles(theirs, up.TileChanges(guest.World));
        Assert.Equal("tomato", theirs.CropAt(3, 5)?.CropId);
        Assert.True(theirs.IsWatered(3, 5));

        // The night happens on the host's side, and the guest sees what grew.
        for (int night = 0; night < 4; night++)
        {
            theirs.Watered[theirs.Idx(3, 5)] = true;
            DayCycle.EndDay(host, passedOut: false);
        }
        up.ApplyTiles(guest.World, down.TileChanges(theirs));
        Assert.True(theirs.CropAt(3, 5)!.Stage > 0);
        Assert.Equal(theirs.CropAt(3, 5)!.Stage, guest.World.CropAt(3, 5)!.Stage);
        Assert.False(guest.World.CropAt(3, 5)!.Dead);
    }
}
