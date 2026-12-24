
namespace Highmeadow.Core.Tests;

public class HouseGrowthTests
{
    static GameState Game(int seed = 42)
    {
        var s = GameState.NewGame(seed);
        s.Gold = 100_000;
        return s;
    }

    /// <summary>Brings everything the next house needs, and sends for the builders.</summary>
    static Building Build(GameState s)
    {
        var next = HouseGrowth.Next(s)!;
        foreach (var (item, count) in VillageWorks.NeedsOf(s, VillageWorks.Houses)) s.Inventory.Add(item, count);
        VillageWorks.Bring(s, VillageWorks.Houses);
        VillageWorks.Give(s, VillageWorks.Houses, int.MaxValue);
        Assert.True(VillageWorks.Ready(s, VillageWorks.Houses));
        Assert.Contains(HouseGrowth.Whose(s, next), VillageWorks.Finish(s, VillageWorks.Houses, new Appearance(), "Robin"), StringComparison.OrdinalIgnoreCase);
        return next;
    }

    [Theory]
    [InlineData(42)]
    [InlineData(7)]
    public void The_neighbours_houses_grow_one_at_a_time_and_the_shops_stay_as_they_are(int seed)
    {
        var s = Game(seed);
        var ours = HouseGrowth.Ours(s);
        Assert.True(ours.Count >= 3, $"{ours.Count} houses");
        Assert.All(ours, b => Assert.Equal(0, b.Grown));
        Assert.DoesNotContain(ours, b => s.ShopKeeperOf(b) != null);
        Assert.Equal(0, VillageWorks.Part(s, VillageWorks.Houses));

        var first = Build(s);
        Assert.Same(first, HouseGrowth.AtWork(s));
        Assert.True(VillageWorks.Closed(s, VillageWorks.Houses));
        Assert.False(VillageWorks.Done(s, VillageWorks.Houses));
        Assert.Equal(0, first.Grown);
        var who = s.Villagers.First(v => v.HomeId == first.Id);
        int liked = who.Friendship;
        DayCycle.EndDay(s, false);
        Assert.Equal(0, first.Grown);
        DayCycle.EndDay(s, false);
        Assert.Equal((1, 0), (first.Grown, first.ReadyOn));
        Assert.True(who.Friendship >= liked + 10);

        // Everybody has a second floor before anybody has a balcony.
        for (int i = 1; i < ours.Count * HouseGrowth.Most; i++)
        {
            var b = Build(s);
            Assert.Equal(i / ours.Count, b.Grown);
            DayCycle.EndDay(s, false);
            DayCycle.EndDay(s, false);
        }
        Assert.All(ours, b => Assert.Equal(HouseGrowth.Most, b.Grown));
        Assert.True(VillageWorks.Done(s, VillageWorks.Houses));
        Assert.Null(HouseGrowth.Next(s));
        Assert.Equal(1, VillageWorks.Part(s, VillageWorks.Houses));
        Assert.Equal(0, VillageWorks.Give(s, VillageWorks.Houses, 100));
    }

    [Fact]
    public void What_is_brought_comes_out_of_the_backpack_and_no_more_than_is_needed()
    {
        var s = Game();
        s.Inventory.Add("stone", 100);
        Assert.Equal(("stone", 100), Assert.Single(VillageWorks.Bring(s, VillageWorks.Road)));
        Assert.Equal((0, 50), (s.Inventory.Count("stone"), VillageWorks.Lacks(s, VillageWorks.Road, "stone")));
        s.Inventory.Add("stone", 70);
        VillageWorks.Bring(s, VillageWorks.Road);
        Assert.Equal((20, 0), (s.Inventory.Count("stone"), VillageWorks.Lacks(s, VillageWorks.Road, "stone")));
        Assert.Empty(VillageWorks.Bring(s, VillageWorks.Road));
        Assert.False(VillageWorks.Done(s, VillageWorks.Road)); // (there's still the gold)
        Assert.Equal(0, VillageWorks.Paving(s));
        VillageWorks.Give(s, VillageWorks.Road, int.MaxValue);
        Assert.True(VillageWorks.Done(s, VillageWorks.Road));
        Assert.Equal(1, VillageWorks.Paving(s));

        // Underfoot: on the road through the village, not on the paths yet, and not out in the wilds.
        var (from, to) = VillageWorks.Stretch(s.Outdoors)!.Value;
        int x = Enumerable.Range(from, to - from).First(c => s.Outdoors.GroundAt(c, s.Outdoors.Layout.RoadAt(c)) == Ground.Path);
        Assert.True(VillageWorks.OnStone(s, x, s.Outdoors.Layout.RoadAt(x)));
        Assert.False(VillageWorks.OnStone(s, from - 5, s.Outdoors.Layout.RoadAt(from - 5)));
        var door = HouseGrowth.Ours(s)[0].DoorFront;
        Assert.False(VillageWorks.OnStone(s, door.X, door.Y));
        VillageWorks.Fill(s, VillageWorks.Paths);
        Assert.True(VillageWorks.OnStone(s, door.X, door.Y));
    }

    [Fact]
    public void Friends_bring_their_share_and_it_is_all_saved()
    {
        var s = Game();
        VillageWorks.Credit(s, VillageWorks.Houses, null, 9_999_999);
        VillageWorks.Credit(s, VillageWorks.Houses, "wood", 500);
        VillageWorks.Credit(s, VillageWorks.Houses, "stone", 15);
        VillageWorks.Credit(s, VillageWorks.Houses, "diamond", 15);
        Assert.Equal((0, 0, 25), (VillageWorks.Missing(s, VillageWorks.Houses), VillageWorks.Lacks(s, VillageWorks.Houses, "wood"), VillageWorks.Lacks(s, VillageWorks.Houses, "stone")));
        Assert.DoesNotContain("houses:diamond", s.Works.Keys);

        var friend = GameState.NewGame(42);
        Assert.Empty(VillageWorks.Take(friend, VillageWorks.Tell(s, "Hello!")));
        Assert.Equal("Hello!", VillageWorks.Said(VillageWorks.Tell(s, "Hello!")));
        Assert.Null(VillageWorks.Said(VillageWorks.Tell(s)));
        Assert.Equal(25, VillageWorks.Lacks(friend, VillageWorks.Houses, "stone"));
        // The friend brings the last of it: it's only done when the host says so.
        VillageWorks.Credit(friend, VillageWorks.Houses, "stone", 25);
        Assert.True(VillageWorks.Ready(friend, VillageWorks.Houses));
        VillageWorks.HoldBack(friend, VillageWorks.Houses);
        Assert.False(VillageWorks.Ready(friend, VillageWorks.Houses));

        VillageWorks.Credit(s, VillageWorks.Houses, "stone", 25);
        VillageWorks.Finish(s, VillageWorks.Houses, new Appearance(), "Robin");
        int id = HouseGrowth.AtWork(s)!.Id;
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.Equal(id, HouseGrowth.AtWork(back)!.Id);
        HouseGrowth.AtWork(back)!.Grown = 1;
        Assert.Equal(1, SaveSystem.FromData(SaveSystem.ToData(back)).Outdoors.BuildingById(id)!.Grown);
    }

    [Fact]
    public void Out_along_the_road_houses_are_of_every_size_and_never_shrink()
    {
        var start = Enumerable.Range(0, 400).Select(i => HouseGrowth.SizeOn(i * 7, 20 + i % 9, 0)).ToList();
        Assert.InRange(start.Count(n => n > 0), 90, 190);
        Assert.InRange(start.Count(n => n == 2), 5, 80);
        for (int i = 0; i < 60; i++)
            for (int day = 1, last = 0; day < 500; day += 9)
            {
                int now = HouseGrowth.SizeOn(i * 11, 25, day);
                Assert.InRange(now, last, 2);
                last = now;
            }
        Assert.All(Enumerable.Range(0, 60), i => Assert.Equal(2, HouseGrowth.SizeOn(i * 11, 25, 400)));

        var s = Game();
        var away = s.Outdoors.Layout.Villages.Where(v => !v.Home).SelectMany(v => v.Houses).Select(id => s.Outdoors.BuildingById(id)!).ToList();
        Assert.NotEmpty(away);
        Assert.All(away, b => Assert.Equal(s.ShopKeeperOf(b) != null ? 0 : HouseGrowth.SizeOn(b.X, b.Y, s.Clock.TotalDays), b.Grown));
    }
}
