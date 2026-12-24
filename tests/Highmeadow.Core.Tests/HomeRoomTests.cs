using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class HomeRoomTests
{
    public static TheoryData<string> Homes() => new(HomeRooms.Keys);

    [Theory]
    [MemberData(nameof(Homes))]
    public void Everybodys_home_has_what_a_home_needs_and_room_to_walk(string key)
    {
        var plan = HomeRooms.PlanFor(key);
        var ids = plan.Things.Select(t => t.Id).ToList();
        foreach (string needed in new[] { "home_bed", "home_kitchen", "home_shelf", "home_table", ShopRooms.ChairRight, ShopRooms.ChairLeft }) Assert.Contains(needed, ids);
        // Chairs for two, facing each other over the table, three places to potter about at and one to look up from.
        Assert.Equal(2, plan.Spots.Count(s => s.Kind == ShopSpotKind.Sit));
        Assert.Equal(new[] { 2, 3 }, plan.Spots.Where(s => s.Kind == ShopSpotKind.Sit).Select(s => s.Dir).Order());
        Assert.True(plan.Spots.Count(s => s.Kind == ShopSpotKind.Work) >= 3);
        Assert.Contains(plan.Spots, s => s.Kind == ShopSpotKind.Browse);

        var state = GameState.NewGame(1234);
        var b = state.Outdoors.BuildingById(state.Somebody(key)!.HomeId)!;
        var room = HomeRooms.Create(b, key);
        Assert.True(room.IsHome && room.IsSomebodys && !room.IsShop);
        Assert.Equal(key, HomeRooms.Whose(room));
        // From the door there's a way to every place in it.
        var entry = WorldGen.RoomEntry(room);
        var seen = new HashSet<(int, int)> { (entry.X, entry.Y) };
        var next = new Queue<(int X, int Y)>(seen);
        while (next.Count > 0)
        {
            var p = next.Dequeue();
            foreach (var q in new[] { (p.X + 1, p.Y), (p.X - 1, p.Y), (p.X, p.Y + 1), (p.X, p.Y - 1) })
                if (room.InBounds(q.Item1, q.Item2) && q.Item2 >= ShopRooms.FloorTop && room.CanStand(q.Item1, q.Item2, 0) && seen.Add(q)) next.Enqueue(q);
        }
        foreach (var spot in plan.Spots) Assert.True(seen.Contains((spot.X, spot.Y)) || spot.Kind == ShopSpotKind.Sit && seen.Contains((spot.X, spot.Y + 1)), $"{key}: no way to {spot}");
    }

    [Fact]
    public void Each_of_them_has_something_there_that_nobody_else_has()
    {
        foreach (string key in HomeRooms.Keys)
        {
            var others = HomeRooms.Keys.Where(k => k != key).SelectMany(k => HomeRooms.PlanFor(k).Things).Select(t => t.Id).ToHashSet();
            Assert.True(HomeRooms.PlanFor(key).Things.Select(t => t.Id).Distinct().Count(id => !others.Contains(id)) >= 2, key);
            foreach (var words in new[] { HomeRooms.Welcome(key), HomeRooms.Murmurs(key) })
            {
                Assert.True(words.Length >= 4 && words.Distinct().Count() == words.Length, key);
                Assert.All(words, w => Assert.True(w.Length < 40, w));
            }
            Assert.NotEmpty(HomeRooms.GoodNight(key));
        }
    }

    [Theory]
    [MemberData(nameof(Homes))]
    public void She_opens_to_a_friend_at_her_hours_and_to_nobody_else(string key)
    {
        var s = GameState.NewGame(1234);
        var v = s.Somebody(key)!;
        var (from, to) = Courting.Of(v)!.AtHome;
        s.Clock.Minutes = (from + to) / 2;
        v.Friendship = Courting.HomeFrom * 10 - 1;
        Assert.False(Courting.Receives(s, v));
        v.Friendship = Courting.HomeFrom * 10;
        Assert.True(Courting.Receives(s, v));
        s.Clock.Minutes = to;
        Assert.False(Courting.Receives(s, v));
        s.Clock.Minutes = from - 1;
        Assert.False(Courting.Receives(s, v));
        s.Clock.Minutes = from;
        v.Bond.Hurt = 5;
        Assert.False(Courting.Receives(s, v));
        Assert.Contains(v.Name, Courting.AtTheDoor(s, v));
    }

    [Fact]
    public void Nothing_in_her_home_can_be_taken_and_the_room_isnt_saved()
    {
        var s = GameState.NewGame(1234);
        var v = s.Somebody("ilse")!;
        var home = s.Outdoors.BuildingById(v.HomeId)!;
        s.Visit(home, v);
        Assert.True(s.World.IsHome);
        var ev = new List<GameEvent>();
        var bed = HomeRooms.PlanFor("ilse").Things.First(t => t.Id == "home_bed");
        s.Interact(bed.X, bed.Y, ev);
        Assert.Equal("home_bed", s.World.ObjectAt(bed.X, bed.Y).Item);
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.False(back.World.IsHome);
        s.GoOutside();
        Assert.False(s.World.IsInterior);
    }
}
