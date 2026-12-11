using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class WaterTests
{
    /// <summary>A grass field with a pond five wide and three deep in the middle.</summary>
    static World Pond()
    {
        var w = new World(9, 7, 0);
        for (int i = 0; i < w.Ground.Length; i++) w.Ground[i] = Ground.Grass;
        for (int y = 2; y < 5; y++)
            for (int x = 2; x < 7; x++)
                w.SetGround(x, y, Ground.Water);
        return w;
    }

    [Fact]
    public void The_edge_of_a_pond_can_be_waded_but_its_middle_is_too_deep()
    {
        var w = Pond();
        Assert.True(w.IsShallow(2, 3));
        Assert.True(w.CanStand(2, 3, 0));
        Assert.True(w.CanStand(4, 2, 0));
        Assert.False(w.IsShallow(4, 3));
        Assert.False(w.CanStand(4, 3, 0));
        Assert.False(w.CanStand(3, 3, 0));
    }

    [Fact]
    public void A_bridge_goes_on_water_and_can_be_walked_on()
    {
        var s = GameState.NewGame(77);
        var bridge = ItemDb.Get("bridge");
        var w = s.World;
        var door = w.Layout.CabinDoorFront;
        int gx = door.X + 2, gy = door.Y + 2;
        w.SetGround(gx, gy, Ground.Grass);
        w.ObjectAt(gx, gy) = default;
        Assert.NotNull(s.CantPlace(bridge, gx, gy));
        w.SetGround(gx, gy, Ground.Water);
        Assert.Null(s.CantPlace(bridge, gx, gy));

        var pond = Pond();
        Assert.False(pond.CanStand(4, 3, 0));
        pond.ObjectAt(4, 3) = WorldObject.Placed(World.Bridge);
        Assert.True(pond.HasBridge(4, 3));
        Assert.True(pond.CanStand(4, 3, 0));
    }

    [Fact]
    public void A_bridge_is_crafted_at_the_workbench()
    {
        var r = RecipeDb.All.Single(r => r.Output == "bridge");
        Assert.Equal(Station.Workbench, r.Station);
    }

    [Fact]
    public void Some_valleys_have_a_river_and_the_road_bridges_it()
    {
        int rivers = 0;
        for (int seed = 1; seed <= 24; seed++)
        {
            var w = WorldGen.Create(seed);
            bool any = false;
            for (int x = w.MinX; x < w.Width; x++)
            {
                int r = w.Layout.RoadAt(x);
                if (w.GroundAt(x, r) != Ground.Water) continue;
                any = true;
                Assert.True(w.HasBridge(x, r), $"seed {seed}: the road ends in the river at {x}");
                Assert.True(w.CanStand(x, r, 0));
            }
            if (any) rivers++;
        }
        Assert.InRange(rivers, 2, 16);
    }

    [Fact]
    public void A_river_has_a_deep_middle_from_the_cliff_to_the_bottom()
    {
        for (int seed = 1; seed <= 40; seed++)
        {
            var w = WorldGen.Create(seed);
            int cx = FindRiver(w);
            if (cx < 0) continue;
            int deepRows = 0;
            for (int y = w.Horizon; y < w.Height; y++)
                for (int x = cx - 4; x < cx + WorldGen.RiverWidth + 4; x++)
                    if (w.GroundAt(x, y) == Ground.Water && !w.Walkable(x, y)) { deepRows++; break; }
            Assert.True(deepRows > 15, $"seed {seed}: only {deepRows} rows of deep river");
            return;
        }
        Assert.Fail("no river in 40 valleys");
    }

    /// <summary>A column where the road is a bridge over water: a river crossing.</summary>
    static int FindRiver(World w)
    {
        for (int x = w.MinX; x < w.Width; x++)
            if (w.HasBridge(x, w.Layout.RoadAt(x))) return x;
        return -1;
    }
}
