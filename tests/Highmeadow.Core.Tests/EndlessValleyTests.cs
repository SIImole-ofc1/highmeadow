using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>The valley grows east and west as the farmer explores.</summary>
public class EndlessValleyTests
{
    static HashSet<(int, int)> Reachable(World w, (int X, int Y) start)
    {
        var seen = new HashSet<(int, int)> { start };
        var queue = new Queue<(int X, int Y)>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            int level = w.LevelAt(x, y);
            int stairs = w.GroundAt(x, y) == Ground.Stairs ? level : -1;
            foreach (var n in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
            {
                if (seen.Contains(n) || !w.InBounds(n.Item1, n.Item2)) continue;
                if (!w.CanStand(n.Item1, n.Item2, level, stairs)) continue;
                seen.Add(n);
                queue.Enqueue(n);
            }
        }
        return seen;
    }

    [Fact]
    public void A_map_from_before_generated_valleys_keeps_its_size()
    {
        var s = GameState.NewGame(4002);
        var w = s.Outdoors;
        w.Layout = WorldLayout.Legacy(w.Width, w.Farm);
        Assert.False(s.GrowValleyNear(w.Width - 10));
        Assert.False(s.GrowValleyNear(w.MinX + 10));
        Assert.Equal((0, WorldGen.Width), (w.MinX, w.Width));
    }

    [Fact]
    public void Walking_near_an_end_grows_the_valley_there()
    {
        var s = GameState.NewGame(4001);
        var w = s.Outdoors;
        Assert.False(s.GrowValleyNear(w.Layout.CabinDoorX));
        Assert.Equal((0, WorldGen.Width), (w.MinX, w.Width));

        Assert.True(s.GrowValleyNear(w.Width - 10));
        Assert.Equal(WorldGen.Width + WorldGen.Stretch, w.Width);
        Assert.True(s.GrowValleyNear(w.MinX + 10));
        Assert.Equal(-WorldGen.Stretch, w.MinX);
        Assert.Equal(50, w.Height);
        Assert.Equal(w.MinX, w.Layout.Start);
        Assert.Equal(w.Span, w.Layout.Road.Length);
        Assert.Equal(w.Span, w.Layout.Biomes.Length);
        // Every new tile is land: grass and the rest below the horizon, sky above it.
        for (int x = w.MinX; x < w.Width; x++)
        {
            Assert.Equal(Ground.Backdrop, w.GroundAt(x, 0));
            Assert.NotEqual(Ground.Backdrop, w.GroundAt(x, w.Horizon + 1));
        }
    }

    [Fact]
    public void The_road_runs_on_unbroken_and_can_be_walked_to_the_new_ends()
    {
        var s = GameState.NewGame(4002);
        var w = s.Outdoors;
        for (int i = 0; i < 3; i++)
        {
            s.GrowValleyNear(w.Width - 1);
            s.GrowValleyNear(w.MinX);
        }
        for (int x = w.MinX; x < w.Width; x++)
        {
            int r = w.Layout.RoadAt(x);
            // Where a river crosses, the road is a bridge.
            Assert.True(w.GroundAt(x, r) == Ground.Path || w.HasBridge(x, r), $"road broken at {x}");
            Assert.True(w.GroundAt(x, r + 1) == Ground.Path || w.HasBridge(x, r + 1), $"road broken at {x}");
            if (x > w.MinX) Assert.True(Math.Abs(r - w.Layout.RoadAt(x - 1)) <= 12, $"the road jumps at {x}");
        }
        var seen = Reachable(w, w.Layout.CabinDoorFront);
        Assert.Contains((w.Width - 3, w.Layout.RoadAt(w.Width - 3)), seen);
        Assert.Contains((w.MinX + 2, w.Layout.RoadAt(w.MinX + 2)), seen);
    }

    [Fact]
    public void Growing_west_keeps_everything_where_it_was()
    {
        var s = GameState.NewGame(4003);
        var w = s.Outdoors;
        var cabin = w.FindBuilding(BuildingKind.Cabin)!;
        var (cx, cy) = (cabin.X, cabin.Y);
        var door = w.Layout.CabinDoorFront;
        int chestX = door.X + 3, chestY = door.Y + 1;
        w.ObjectAt(chestX, chestY) = WorldObject.Placed("chest");
        w.ChestAt(chestX, chestY)[0] = new ItemStack("crystal", 3);
        var groundBefore = Enumerable.Range(0, WorldGen.Width).Select(x => w.GroundAt(x, 20)).ToArray();
        int roadBefore = w.Layout.RoadAt(300);
        var biomeBefore = w.Layout.BiomeAt(300);

        s.GrowValleyNear(w.MinX + 5);

        Assert.True(w.MinX < 0);
        Assert.Same(cabin, w.BuildingAt(cx, cy));
        Assert.Equal(3, w.ChestAt(chestX, chestY)[0]!.Count);
        Assert.Equal("chest", w.ObjectAt(chestX, chestY).Item);
        Assert.Equal(groundBefore, Enumerable.Range(0, WorldGen.Width).Select(x => w.GroundAt(x, 20)).ToArray());
        Assert.Equal(roadBefore, w.Layout.RoadAt(300));
        Assert.Equal(biomeBefore, w.Layout.BiomeAt(300));
        Assert.Equal(cabin, w.BuildingAt(door.X - 1, door.Y - 1));
    }

    [Fact]
    public void The_same_seed_grows_the_same_valley()
    {
        World Grown()
        {
            var s = GameState.NewGame(4004);
            s.GrowValleyNear(s.Outdoors.Width - 1);
            s.GrowValleyNear(s.Outdoors.MinX);
            return s.Outdoors;
        }
        var a = Grown();
        var b = Grown();
        Assert.Equal(a.Ground, b.Ground);
        Assert.Equal(a.Level, b.Level);
        Assert.Equal(a.Objects.Select(o => (o.Type, o.Variant, o.Item)), b.Objects.Select(o => (o.Type, o.Variant, o.Item)));
    }

    [Fact]
    public void A_grown_valley_is_saved_and_loaded()
    {
        var s = GameState.NewGame(4005);
        s.GrowValleyNear(s.Outdoors.MinX);
        s.GrowValleyNear(s.Outdoors.Width - 1);
        var w = s.Outdoors;
        var back = SaveSystem.FromData(SaveSystem.ToData(s)).Outdoors;
        Assert.Equal((w.MinX, w.Width), (back.MinX, back.Width));
        Assert.Equal(w.Layout.Start, back.Layout.Start);
        Assert.Equal(w.Ground, back.Ground);
        Assert.Equal(w.Objects.Count(o => !o.IsEmpty), back.Objects.Count(o => !o.IsEmpty));
        Assert.Equal(w.Layout.RoadAt(w.MinX + 5), back.Layout.RoadAt(w.MinX + 5));
        Assert.Equal(w.Layout.Grown, back.Layout.Grown);
        // It carries on growing from where it left off.
        var s2 = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.True(s2.GrowValleyNear(s2.Outdoors.MinX));
    }

    [Fact]
    public void New_villages_have_villagers()
    {
        var s = GameState.NewGame(4006);
        int villages = s.Outdoors.Layout.Villages.Count;
        for (int i = 0; i < 8; i++)
        {
            s.GrowValleyNear(s.Outdoors.Width - 1);
            s.GrowValleyNear(s.Outdoors.MinX);
        }
        var l = s.Outdoors.Layout;
        Assert.True(l.Villages.Count > villages + 2, $"only {l.Villages.Count - villages} new villages in {16 * WorldGen.Stretch} columns");
        Assert.Equal(l.Villages.Count, l.Villages.Select(v => v.Name).Distinct().Count());
        foreach (var site in l.Villages)
            foreach (int house in site.Houses)
                Assert.Contains(s.Villagers, v => v.HomeId == house);
        Assert.Equal(s.Villagers.Count, s.Villagers.Select(v => v.Id).Distinct().Count());
        // Every kind of land turns up somewhere along the way.
        var kinds = Enumerable.Range(s.Outdoors.MinX, s.Outdoors.Span).Select(l.BiomeAt).Distinct().Count();
        Assert.Equal(Enum.GetValues<Biome>().Length, kinds);
    }

    [Fact]
    public void Overnight_life_reaches_the_new_land()
    {
        var s = GameState.NewGame(4007);
        s.GrowValleyNear(s.Outdoors.MinX);
        var w = s.Outdoors;
        for (int i = 0; i < 6; i++) DayCycle.EndDay(s, false);
        Assert.Contains(Enumerable.Range(0, w.Objects.Length), i => w.Objects[i].Type == ObjType.Forage && w.XOf(i) < 0
            || w.Objects[i].Type == ObjType.Weed && w.XOf(i) < 0);
    }
}
