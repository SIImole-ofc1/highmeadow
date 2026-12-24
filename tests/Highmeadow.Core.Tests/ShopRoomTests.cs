using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>The insides of the village shops: laid out so people can get about, and nobody can carry them off.</summary>
public class ShopRoomTests
{
    public static IEnumerable<object[]> Shops() =>
        from role in ShopRooms.Roles from mirrored in new[] { false, true } select new object[] { role, mirrored };

    /// <summary>A building whose shop is laid out this way round.</summary>
    static Building ShopBuilding(bool mirrored) =>
        new(BuildingKind.VillagerHouse, 10, 10, 4, 3) { Id = Enumerable.Range(1, 100).First(i => ShopRooms.Mirrored(i) == mirrored) };

    static HashSet<(int X, int Y)> Reach(World room, (int X, int Y) from, int minY = 0)
    {
        var seen = new HashSet<(int X, int Y)> { from };
        var todo = new Queue<(int X, int Y)>(seen);
        while (todo.TryDequeue(out var at))
            foreach (var (dx, dy) in new[] { (0, 1), (0, -1), (1, 0), (-1, 0) })
            {
                var to = (X: at.X + dx, Y: at.Y + dy);
                if (to.Y >= minY && room.CanStand(to.X, to.Y, 0) && seen.Add(to)) todo.Enqueue(to);
            }
        return seen;
    }

    [Theory]
    [MemberData(nameof(Shops))]
    public void EverythingFitsInItsRoom(VillagerRole role, bool mirrored)
    {
        var plan = ShopRooms.PlanFor(role, mirrored);
        Assert.True(plan.Things.Count > 15);
        var taken = new HashSet<(int, int)>();
        foreach (var (id, x, y) in plan.Things)
        {
            Assert.True(ItemDb.Exists(id), id);
            for (int i = 0; i < (ShopRooms.Fitting(id)?.W ?? 1); i++)
            {
                Assert.InRange(x + i, 1, ShopRooms.Width - 2);
                Assert.InRange(y, ShopRooms.FloorTop, ShopRooms.Height - 2);
                Assert.True(taken.Add((x + i, y)), $"{id} stands on something else in the {role}'s shop");
            }
        }
        // The counter is in the middle, with a way round it to the keeper's side.
        Assert.Contains(plan.Things, t => t.Id.StartsWith("counter_") && t.X == ShopRooms.CounterX && t.Y == ShopRooms.CounterRow);
        Assert.All(plan.Spots, s => Assert.True(s.Kind == ShopSpotKind.Sit || !taken.Contains((s.X, s.Y))));
    }

    [Theory]
    [MemberData(nameof(Shops))]
    public void PeopleCanGetToEverySpot(VillagerRole role, bool mirrored)
    {
        for (int rank = 1; rank <= ShopGrowth.MaxRank; rank++) CanGetToEverySpot(role, mirrored, rank);
    }

    static void CanGetToEverySpot(VillagerRole role, bool mirrored, int rank)
    {
        var room = ShopRooms.Create(ShopBuilding(mirrored), role, rank);
        // The glass cases take nothing else's place.
        Assert.Equal(Math.Max(0, rank - 2), room.Objects.Count(o => o.Item == ShopRooms.Showcase));
        Assert.All(ShopRooms.PlanFor(room).Things, t => Assert.Equal(t.Id, room.ObjectAt(t.X, t.Y).Item));
        Assert.All(ShopRooms.PlanFor(room).Spots, s => Assert.NotEqual(ShopRooms.Showcase, room.ObjectAt(s.X, s.Y).Item));
        Assert.True(room.IsShop);
        Assert.False(room.IsDungeon);
        Assert.Equal(role, room.ShopRole);
        var entry = WorldGen.RoomEntry(room);
        var exit = WorldGen.RoomExit(room);
        Assert.True(room.CanStand(entry.X, entry.Y, 0));
        Assert.True(room.CanStand(exit.X, exit.Y, 0));

        var plan = ShopRooms.PlanFor(room);
        // Customers keep to their own side of the counter.
        var shopFloor = Reach(room, entry, ShopRooms.CounterRow + 1);
        Assert.True(plan.Spots.Count(s => s.Kind == ShopSpotKind.Browse) >= 3);
        Assert.True(plan.Spots.Count(s => s.Kind == ShopSpotKind.Sit) >= 2);
        Assert.All(plan.Spots.Where(s => s.Kind != ShopSpotKind.Work), s => Assert.Contains((s.X, s.Y), shopFloor));
        Assert.All(plan.Spots.Where(s => s.Kind == ShopSpotKind.Sit), s => Assert.True(GameState.IsSeat(room, s.X, s.Y)));
        // Each seat faces a table.
        Assert.All(plan.Spots.Where(s => s.Kind == ShopSpotKind.Sit), s =>
            Assert.True(World.IsSolidObject(room.ObjectAt(s.X + (s.Dir == 3 ? 1 : -1), s.Y))));
        // The keeper can walk the whole counter and to their work, and the farmer can get round there too.
        var work = plan.Spots.Where(s => s.Kind == ShopSpotKind.Work).ToList();
        Assert.True(work.Count >= 2);
        Assert.All(work, s => Assert.Equal(ShopRooms.KeeperRow, s.Y));
        int left = Math.Min(ShopRooms.CounterX, work.Min(s => s.X)), right = Math.Max(ShopRooms.CounterX + ShopRooms.CounterW - 1, work.Max(s => s.X));
        for (int x = left; x <= right; x++) Assert.True(room.CanStand(x, ShopRooms.KeeperRow, 0));
        Assert.Contains((ShopRooms.CounterX, ShopRooms.KeeperRow), Reach(room, entry));
    }

    [Fact]
    public void ShopsCanBeGoneIntoAndNothingInThemMoves()
    {
        var s = GameState.NewGame(1234);
        var baker = s.Villagers.First(v => v.Role == VillagerRole.Baker);
        var bakery = s.Outdoors.BuildingById(baker.HomeId)!;
        Assert.True(s.CanGoInto(bakery));
        Assert.Equal(baker, s.ShopKeeperOf(bakery));
        var plain = s.Villagers.First(v => v.Role == VillagerRole.Neighbor);
        Assert.False(s.CanGoInto(s.Outdoors.BuildingById(plain.HomeId)!));

        s.Enter(bakery);
        Assert.True(s.World.IsShop);
        Assert.Equal(bakery, s.Inside);
        var before = s.World.Objects.ToArray();
        var ev = new List<GameEvent>();
        // Not with an axe or a pickaxe, and nothing of the farmer's goes down in it.
        var (_, x, y) = ShopRooms.PlanFor(s.World).Things.First(t => t.Id == "bread_rack");
        foreach (var tool in new[] { "axe", "pickaxe", "hoe", "scythe" })
        {
            s.Inventory.Selected = Array.FindIndex(s.Inventory.Slots, st => st?.Id == tool);
            if (s.Inventory.Selected < 0) { s.Inventory.Selected = 0; continue; }
            s.UseSelected(x, y, ev);
            s.UseSelected(x + 1, y, ev);
        }
        var entry = WorldGen.RoomEntry(s.World);
        Assert.NotNull(s.CantPlace(ItemDb.Get("chest"), entry.X, entry.Y));
        Assert.False(s.PlaceTorch(entry.X, entry.Y, ev));
        Assert.Equal(before, s.World.Objects.ToArray());
        // Pressing E on a rack, on either half of it, says something about it.
        ev.Clear();
        Assert.Equal(InteractResult.Handled, s.Interact(x + 1, y, ev));
        Assert.Contains(ev, e => e.Kind == Fx.Message && !string.IsNullOrEmpty(e.Text));
        // What's dropped in a shop lies outside its door.
        s.Drop("wood", 3, 40, 40);
        Assert.Empty(s.World.Drops);
        Assert.Contains(s.Outdoors.Drops, d => d.Id == "wood" && (int)(d.X / 16) == bakery.DoorFront.X && (int)(d.Y / 16) == bakery.DoorFront.Y);
    }

    [Fact]
    public void ShopsAreNotSavedButTheFarmerInOneIs()
    {
        var s = GameState.NewGame(1234);
        var bakery = s.Outdoors.BuildingById(s.Villagers.First(v => v.Role == VillagerRole.Baker).HomeId)!;
        s.Clock.Minutes = 11 * 60;
        s.Enter(bakery);
        var data = SaveSystem.ToData(s, new SavedSpot(bakery.Id, 100, 150));
        Assert.DoesNotContain(data.Interiors, m => m.BuildingId == bakery.Id);
        var back = SaveSystem.FromData(data, out var spot);
        Assert.Equal(new SavedSpot(bakery.Id, 100, 150), spot);
        Assert.True(back.InteriorOf(back.Outdoors.BuildingById(bakery.Id)!).IsShop);
        // After closing time they're outside its door instead.
        s.Clock.Minutes = 20 * 60;
        SaveSystem.FromData(SaveSystem.ToData(s, new SavedSpot(bakery.Id, 100, 150)), out spot);
        Assert.Equal(0, spot!.Value.Location);
        Assert.Equal(bakery.DoorFront.X, (int)(spot.Value.X / 16));
        Assert.Equal(bakery.DoorFront.Y, (int)(spot.Value.Y / 16));
    }

    [Fact]
    public void ShopFittingsAreNobodysToHave()
    {
        Assert.All(ShopRooms.Fittings, f => Assert.True(ItemDb.Get(f.Id).Place is { Fixture: true }));
        Assert.DoesNotContain(Creative.Items(0, ""), d => d.Place is { Fixture: true });
        Assert.DoesNotContain(RecipeDb.All, r => ShopRooms.Fitting(r.Output) != null);
        // Every one of them is in some shop, or at the home of one of the four.
        var used = Shops().SelectMany(a => ShopRooms.PlanFor((VillagerRole)a[0], (bool)a[1]).Things)
            .Concat(HomeRooms.Keys.SelectMany(k => HomeRooms.PlanFor(k).Things)).Select(t => t.Id).ToHashSet();
        Assert.All(ShopRooms.Fittings, f => Assert.True(f.Id is ShopRooms.Filler or ShopRooms.Showcase || used.Contains(f.Id), $"{f.Id} isn't used"));
        // Both ways round turn up.
        Assert.Contains(Enumerable.Range(1, 40), i => ShopRooms.Mirrored(i));
        Assert.Contains(Enumerable.Range(1, 40), i => !ShopRooms.Mirrored(i));
    }

    [Fact]
    public void CustomersHaveSomethingToSay()
    {
        foreach (var role in ShopRooms.Roles)
            Assert.True(Enumerable.Range(0, 40).Select(i => ShopRooms.CustomerLine(role, new Random(i))).Distinct().Count() >= 3);
    }

    [Fact]
    public void AShopsDoorOpensAndANeighboursIsOnlyKnockedOn()
    {
        var s = GameState.NewGame(1234);
        var ev = new List<GameEvent>();
        var smithy = s.Outdoors.BuildingById(s.Villagers.First(v => v.Role == VillagerRole.Smith).HomeId)!;
        Assert.Equal(InteractResult.Enter, s.Interact(smithy.Door.X, smithy.Door.Y, ev));
        var plain = s.Villagers.First(v => v.Role == VillagerRole.Neighbor);
        var home = s.Outdoors.BuildingById(plain.HomeId)!;
        Assert.Equal(InteractResult.Handled, s.Interact(home.Door.X, home.Door.Y, ev));
        Assert.Contains(ev, e => e.Kind == Fx.Message && e.Text!.Contains(plain.Name));
    }

    [Fact]
    public void TravellersComeFromSomewhereElseWithNamesOfTheirOwn()
    {
        var s = GameState.NewGame(1234);
        var rng = new Random(5);
        var taken = s.Villagers.Select(v => v.Name).ToHashSet();
        for (int i = 0; i < 20; i++)
        {
            var t = VillagerDb.Traveller(rng, new[] { "Lindenbach", "Kalynivka" }, taken);
            Assert.True(t.Passing);
            Assert.Equal("Traveller", t.Title);
            Assert.False(t.KeepsShop || t.KeepsStand);
            Assert.Contains(t.Village, new[] { "Lindenbach", "Kalynivka" });
            Assert.DoesNotContain(t.Name, taken);
            Assert.DoesNotContain("{", s.TalkTo(t, new List<GameEvent>()));
        }
        Assert.All(s.Villagers, v => Assert.False(v.Passing));
        Assert.Equal("Farwell", VillagerDb.Traveller(rng, Array.Empty<string>(), taken).Village);
    }
}
