using System.Text.Json;
using Highmeadow.Core;
using Highmeadow.Core.Net;

namespace Highmeadow.Core.Tests;

public class HousePlanTests
{
    static GameState Rich()
    {
        var s = GameState.NewGame(7);
        s.Gold = 100000;
        return s;
    }

    static Building House(GameState s, BuildingKind kind)
    {
        if (kind == BuildingKind.Cabin) return s.Outdoors.FindBuilding(kind)!;
        var bp = BlueprintDb.Get(kind);
        var b = new Building(kind, s.Outdoors.MinX + 2, s.Outdoors.Horizon + 2, bp.W, bp.H);
        s.Outdoors.AddBuilding(b);
        return b;
    }

    static void Stock(GameState s, IEnumerable<Need> needs)
    {
        Array.Clear(s.Inventory.Slots);
        foreach (var n in needs) s.Inventory.Add(n.Item, n.Count);
    }

    static HashSet<(int, int)> Reach(World room)
    {
        var seen = new HashSet<(int, int)>();
        var todo = new Queue<(int X, int Y)>();
        todo.Enqueue(WorldGen.RoomEntry(room));
        while (todo.Count > 0)
        {
            var (x, y) = todo.Dequeue();
            if (!room.InBounds(x, y) || room.IsSolid(x, y) || !seen.Add((x, y))) continue;
            foreach (var (dx, dy) in new[] { (0, 1), (1, 0), (0, -1), (-1, 0) }) todo.Enqueue((x + dx, y + dy));
        }
        return seen;
    }

    [Theory]
    [InlineData(BuildingKind.Cabin)]
    [InlineData(BuildingKind.House)]
    [InlineData(BuildingKind.Workshop)]
    [InlineData(BuildingKind.Treehouse)]
    public void EveryRoomCanBeBuiltAndWalkedInto(BuildingKind kind)
    {
        var s = Rich();
        var b = House(s, kind);
        s.Enter(b);
        var room = s.World;
        Assert.True(room.IsOwnHouse);
        int before = Reach(room).Count, gold = s.Gold, built = 0;
        foreach (var wing in HomePlans.Wings(kind))
        {
            var (price, needs) = HomePlans.Cost(kind, built);
            Assert.All(needs, n => Assert.True(ItemDb.Exists(n.Item), n.Item));
            Array.Clear(s.Inventory.Slots);
            Assert.NotNull(HomePlans.CantBuild(s, b, wing, room));      // nothing to build it with
            Stock(s, needs);
            Assert.True(HomePlans.Build(s, b, wing, room), HomePlans.CantBuild(s, b, wing, room));
            Assert.Equal(gold -= price, s.Gold);
            Assert.All(needs, n => Assert.Equal(0, s.Inventory.Count(n)));
            Assert.Equal(++built, b.Home!.Extra);

            var (x0, w) = HomePlans.Inner(kind, wing);
            var seen = Reach(room);
            Assert.Contains(seen, p => p.Item1 == x0 || p.Item1 == x0 + w - 1);
            Assert.True(seen.Count > before + 40, $"{wing}: {seen.Count} after {before}");
            before = seen.Count;
            Assert.False(HomePlans.Build(s, b, wing, room));             // not twice
        }
        Assert.Equal(room.Width / 2, WorldGen.RoomExit(room).X);
        // The plan alone gives the same house again.
        var again = HomePlans.Create(b);
        for (int i = 0; i < room.Ground.Length; i++) Assert.Equal(room.Ground[i], again.Ground[i]);
    }

    [Fact]
    public void AFarRoomNeedsTheOneBeforeItAndADoorwayThatIsFree()
    {
        var s = Rich();
        var b = House(s, BuildingKind.House);
        s.Enter(b);
        Stock(s, HomePlans.Cost(b.Kind, 0).Needs);
        Assert.Contains("First", HomePlans.CantBuild(s, b, Wing.FarWest, s.World)!);
        int near = HomePlans.DoorColumn(b.Kind, Wing.West) + 1;
        s.World.ObjectAt(near, HomePlans.DoorTop) = WorldObject.Placed("chest");
        Assert.Contains("doorway", HomePlans.CantBuild(s, b, Wing.West, s.World)!);
        s.World.ObjectAt(near, HomePlans.DoorTop) = default;
        Assert.Null(HomePlans.CantBuild(s, b, Wing.West, s.World));
        s.Gold = 10;
        Assert.Contains("1200g", HomePlans.CantBuild(s, b, Wing.West, s.World)!);
    }

    [Fact]
    public void WallpaperIsBoughtOnceForEveryRoom()
    {
        var s = Rich();
        var b = House(s, BuildingKind.Cabin);
        var dear = HomePlans.Papers.First(p => p.Price > 0);
        int gold = s.Gold;
        Assert.True(HomePlans.Fit(s, b, Wing.Main, paper: dear.Id));
        Assert.Equal(gold - dear.Price, s.Gold);
        Assert.Equal(dear.Id, HomePlans.Of(b).Of(Wing.Main)!.Paper);
        Assert.True(HomePlans.Fit(s, b, Wing.Main, paper: HomePlans.Papers[0].Id));
        Assert.True(HomePlans.Fit(s, House(s, BuildingKind.House), Wing.Main, paper: dear.Id));
        Assert.Equal(gold - dear.Price, s.Gold);
        Assert.False(HomePlans.Fit(s, b, Wing.East, floor: HomePlans.Floors[1].Id));                // no such room yet
        s.Gold = 0;
        Assert.False(HomePlans.Fit(s, b, Wing.Main, floor: HomePlans.Floors.First(f => f.Price > 0).Id));
        // One house done up leaves the others as they were.
        Assert.Equal("straw_stripe", HomePlans.Of(new Building(BuildingKind.Cabin, 0, 0, 4, 3)).Of(Wing.Main)!.Paper);
    }

    [Fact]
    public void WindowsHaveToFitBetweenTheCornersAndEachOther()
    {
        foreach (var kind in new[] { BuildingKind.Cabin, BuildingKind.House, BuildingKind.Workshop, BuildingKind.Treehouse })
        {
            var main = HomePlans.Of(new Building(kind, 0, 0, 4, 3)).Of(Wing.Main)!;
            Assert.All(main.Windows, w => Assert.True(HomePlans.Fits(kind, main, w), $"{kind} {w.X}"));
            Assert.False(HomePlans.Fits(kind, main, new RoomWindow { X = 0 }));
            Assert.False(HomePlans.Fits(kind, main, new RoomWindow { X = main.Windows[0].X + 1 }));
        }
    }

    [Fact]
    public void ARoomFromBeforeComesOverWithEverythingInIt()
    {
        var s = Rich();
        var b = House(s, BuildingKind.Cabin);
        // As cabins were: twelve by ten, two rows of wall.
        var old = new World(12, 10, 0) { BuildingId = b.Id };
        for (int y = 0; y < 10; y++)
            for (int x = 0; x < 12; x++) old.SetGround(x, y, y <= 1 || x is 0 or 11 || y == 9 ? Ground.Wall : Ground.Floor);
        old.ObjectAt(1, 2) = WorldObject.Placed("chest");
        old.Chests[old.Idx(1, 2)] = new ItemStack?[Inventory.ChestSize];
        old.Chests[old.Idx(1, 2)][3] = new ItemStack("wood", 42);
        old.ObjectAt(10, 8) = WorldObject.Placed("wardrobe");
        old.ObjectAt(6, 1) = WorldObject.Placed("painting");
        old.Drops.Add(new GroundDrop { Id = "stone", Count = 5, X = 5 * 16 + 8, Y = 6 * 16 + 8 });
        s.Interiors[b.Id] = old;
        s.Enter(b);

        var file = Path.Combine(Path.GetTempPath(), $"hm-{Guid.NewGuid():N}.json");
        try
        {
            SaveSystem.Save(s, file, new SavedSpot(b.Id, 5 * 16 + 8, 6 * 16 + 8));
            var t = SaveSystem.Load(file, out var spot);
            var (dx, dy) = HomePlans.OldOffset;
            var room = t.Interiors[b.Id];
            Assert.Equal(HomePlans.MapW(b.Kind), room.Width);
            Assert.Equal("chest", room.ObjectAt(1 + dx, 2 + dy).Item);
            Assert.Equal(42, room.Chests[room.Idx(1 + dx, 2 + dy)][3]!.Count);
            Assert.Equal("wardrobe", room.ObjectAt(10 + dx, 8 + dy).Item);
            Assert.Equal("painting", room.ObjectAt(6 + dx, 1 + dy).Item);
            Assert.Equal((5 + dx, 6 + dy), room.Drops.Select(d => ((int)d.X / 16, (int)d.Y / 16)).Single());
            Assert.Equal((5 + dx, 6 + dy), ((int)spot!.Value.X / 16, (int)spot.Value.Y / 16));
            Assert.False(room.IsSolid((int)spot.Value.X / 16, (int)spot.Value.Y / 16));
            // No window behind the painting; the others are still there.
            var main = HomePlans.Of(t.Outdoors.FindBuilding(b.Kind)!).Of(Wing.Main)!;
            Assert.NotEmpty(main.Windows);
            Assert.All(main.Windows, w => Assert.False(HomePlans.Blocked(room, b.Kind, Wing.Main, w)));
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void AHouseIsSavedAndSharedAsItWasDoneUp()
    {
        var s = Rich();
        var b = House(s, BuildingKind.Cabin);
        s.Enter(b);
        Stock(s, HomePlans.Cost(b.Kind, 0).Needs);
        Assert.True(HomePlans.Build(s, b, Wing.East, s.World));
        Assert.True(HomePlans.Fit(s, b, Wing.East, paper: "stars"));
        var east = HomePlans.Edit(b).Of(Wing.East)!;
        east.Windows.Clear();
        east.Windows.Add(new RoomWindow { X = 9, Style = "arch" });

        var t = JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(SaveSystem.ToData(s), SaveSystem.Options), SaveSystem.Options)!;
        var back = SaveSystem.FromData(t);
        void Same(Building c)
        {
            var fit = c.Home!.Of(Wing.East)!;
            Assert.Equal("stars", fit.Paper);
            Assert.Equal((9, "arch"), (fit.Windows.Single().X, fit.Windows.Single().Style));
        }
        Same(back.Outdoors.FindBuilding(BuildingKind.Cabin)!);
        Assert.Contains("paper:stars", back.Outdoors.Layout.Fittings);

        // A friend's game hears of it, and has nothing to say back.
        var guest = GameState.NewGame(7);
        WorldSync here = new(), there = new();
        var home = b.Home;
        b.Home = null;
        here.BuildingsChange(s.Outdoors);
        there.BuildingsChange(guest.Outdoors);
        b.Home = home;
        there.ApplyBuildings(guest.Outdoors, here.BuildingsChange(s.Outdoors)!);
        Same(guest.Outdoors.FindBuilding(BuildingKind.Cabin)!);
        Assert.Contains("paper:stars", guest.Outdoors.Layout.Fittings);
        Assert.Null(there.BuildingsChange(guest.Outdoors));

        // Nonsense from a file or a friend is put right.
        var bad = HomePlans.Checked(new HomePlan { Rooms = { new RoomFit { Wing = Wing.Main, Paper = "no such", Windows = { new RoomWindow { X = 500 }, new RoomWindow { X = 8, Style = "?" } } }, new RoomFit { Wing = Wing.FarEast } } }, BuildingKind.Cabin)!;
        Assert.Equal(0, bad.Extra);
        Assert.Single(bad.Rooms[0].Windows);
        Assert.Null(HomePlans.Checked(new HomePlan(), BuildingKind.Cabin));
    }

    [Fact]
    public void TheBackWallIsWhereAHouseIsDoneUp()
    {
        var s = Rich();
        s.Enter(House(s, BuildingKind.House));
        var (x, _) = WorldGen.RoomEntry(s.World);
        Assert.Equal(InteractResult.DoUp, s.Interact(x, HomePlans.WallRows - 1, new()));
        Assert.True(s.CanInteract(x, HomePlans.WallRows - 1));
        s.GoOutside();
        var glass = House(s, BuildingKind.Greenhouse);
        s.Enter(glass);
        Assert.False(s.World.IsOwnHouse);
        Assert.False(HomePlans.Has(BuildingKind.Greenhouse) || HomePlans.Has(BuildingKind.Windmill));
    }

    [Theory]
    [InlineData(BuildingKind.Coop, AnimalKind.Chicken)]
    [InlineData(BuildingKind.Barn, AnimalKind.Sheep)]
    public void ALoftMakesRoomForMoreAnimals(BuildingKind kind, AnimalKind animal)
    {
        var s = Rich();
        var b = House(s, kind);
        for (int loft = 0; loft < Building.MostLofts; loft++)
        {
            Assert.Equal(4 * (loft + 1), b.AnimalRoom);
            Assert.Equal(InteractResult.AskLoft, s.Interact(b.Door.X, b.Door.Y, new()));
            Array.Clear(s.Inventory.Slots);
            Assert.False(s.AddLoft(b));
            var (gold, needs) = GameState.LoftCost(b);
            Stock(s, needs);
            int had = s.Gold;
            Assert.True(s.AddLoft(b));
            Assert.Equal(had - gold, s.Gold);
        }
        Assert.Equal(12, b.AnimalRoom);
        Assert.False(s.AddLoft(b));
        Assert.Equal(InteractResult.Handled, s.Interact(b.Door.X, b.Door.Y, new()));
        // A dozen can be bought, and no more.
        string id = ItemDb.All.First(d => Animal.KindFor(d.Id) == animal).Id;
        int bought = 0;
        while (bought < 20 && s.Buy(id, 1, new())) bought++;
        Assert.Equal(12, bought);
        Assert.All(s.Animals, a => Assert.Equal(b.Id, a.Home));
        Assert.Equal(2, SaveSystem.FromData(SaveSystem.ToData(s)).Outdoors.FindBuilding(kind)!.Lofts);
    }
}
