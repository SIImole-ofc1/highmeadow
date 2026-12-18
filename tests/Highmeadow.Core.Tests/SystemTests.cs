using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class InventoryTests
{
    [Fact]
    public void Stacks_fill_before_new_slots_are_used()
    {
        var inv = new Inventory();
        Assert.Equal(0, inv.Add("wood", 150));
        Assert.Equal(99, inv.Slots[0]!.Count);
        Assert.Equal(51, inv.Slots[1]!.Count);

        inv.Add("wood", 10);
        Assert.Equal(160, inv.Count("wood"));
        Assert.Null(inv.Slots[2]);
    }

    [Fact]
    public void Tools_do_not_stack()
    {
        var inv = new Inventory();
        inv.Add("hoe", 2);
        Assert.Equal(1, inv.Slots[0]!.Count);
        Assert.Equal(1, inv.Slots[1]!.Count);
    }

    [Fact]
    public void Full_bag_reports_leftovers()
    {
        var inv = new Inventory();
        for (int i = 0; i < Inventory.Size; i++) inv.Add("hoe", 1);
        Assert.False(inv.CanAdd("wood", 1));
        Assert.Equal(5, inv.Add("wood", 5));
    }

    [Fact]
    public void Remove_fails_without_change_when_short()
    {
        var inv = new Inventory();
        inv.Add("stone", 3);
        Assert.False(inv.Remove("stone", 4));
        Assert.Equal(3, inv.Count("stone"));
        Assert.True(inv.Remove("stone", 3));
        Assert.Null(inv.Slots[0]);
    }

    [Fact]
    public void Selection_wraps_around()
    {
        var inv = new Inventory { Selected = -1 };
        Assert.Equal(Inventory.HotbarSize - 1, inv.Selected);
        inv.Selected = Inventory.HotbarSize;
        Assert.Equal(0, inv.Selected);
    }
}

public class ClockTests
{
    [Fact]
    public void Ten_minutes_pass_per_tick()
    {
        var c = new GameClock { SecondsPerTick = 1 };
        Assert.Equal(3, c.Advance(3.5));
        Assert.Equal(GameClock.DayStart + 30, c.Minutes);
        Assert.Equal("6:30 am", c.TimeText);
    }

    [Fact]
    public void Clock_runs_on_past_two_and_stops_at_six_in_the_morning()
    {
        var c = new GameClock { SecondsPerTick = 1 };
        c.Advance(10_000);
        Assert.Equal(GameClock.NightEnd, c.Minutes);
        Assert.True(c.NightOver);
        Assert.Equal("6:00 am", c.TimeText);
    }

    [Fact]
    public void Seasons_and_years_roll_over()
    {
        var c = new GameClock { Season = Season.Winter, Day = GameClock.DaysPerSeason };
        Assert.True(c.NextDay());
        Assert.Equal(Season.Spring, c.Season);
        Assert.Equal(2, c.Year);
        Assert.Equal(1, c.Day);
        Assert.Equal(GameClock.DayStart, c.Minutes);
    }

    [Theory]
    [InlineData(720, "12:00 pm")]
    [InlineData(1450, "12:10 am")]
    [InlineData(1110, "6:30 pm")]
    public void Formats_time(int minutes, string text) => Assert.Equal(text, GameClock.FormatTime(minutes));
}

public class WorldTests
{
    [Fact]
    public void Generated_meadow_has_its_landmarks()
    {
        var w = WorldGen.Create(42);
        foreach (var kind in new[] { BuildingKind.Cabin, BuildingKind.Stall, BuildingKind.ShippingBin, BuildingKind.Well })
            Assert.NotNull(w.FindBuilding(kind));
        Assert.Contains(w.Level, l => l == 2);
        Assert.Contains(w.Ground, g => g == Ground.Stairs);
        Assert.Contains(w.Objects, o => o.Type == ObjType.Ore && WorldGen.OreTier(o.Item) >= 2); // gems and gold up high
        Assert.Contains(w.Ground, g => g == Ground.Water);
        Assert.Equal(Ground.Backdrop, w.GroundAt(10, 0));

        var (dx, dy) = w.Layout.CabinDoorFront;
        Assert.False(w.IsSolid(dx, dy));
        Assert.Equal(BuildingKind.Cabin, w.BuildingAt(dx, dy - 1)!.Kind);
    }

    [Fact]
    public void Same_seed_makes_the_same_meadow()
    {
        var a = WorldGen.Create(7);
        var b = WorldGen.Create(7);
        Assert.Equal(a.Ground, b.Ground);
        Assert.Equal(a.Objects.Select(o => o.Type), b.Objects.Select(o => o.Type));
    }

    [Fact]
    public void The_stall_and_well_can_be_reached_from_the_cabin()
    {
        var w = WorldGen.Create(99);
        var start = w.Layout.CabinDoorFront;
        var seen = new bool[w.Width * w.Height];
        var queue = new Queue<(int X, int Y)>();
        queue.Enqueue(start);
        seen[w.Idx(start.X, start.Y)] = true;
        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
            {
                if (!w.InBounds(nx, ny) || seen[w.Idx(nx, ny)] || w.IsSolid(nx, ny)) continue;
                seen[w.Idx(nx, ny)] = true;
                queue.Enqueue((nx, ny));
            }
        }

        var stall = w.FindBuilding(BuildingKind.Stall)!;
        Assert.True(seen[w.Idx(stall.X + 1, stall.Y + stall.H)], "front of the stall is reachable");
        var well = w.FindBuilding(BuildingKind.Well)!;
        Assert.True(seen[w.Idx(well.X, well.Y + 1)], "front of the well is reachable");
        var stand = w.FindBuilding(BuildingKind.ShippingBin)!;
        Assert.True(seen[w.Idx(stand.X + 1, stand.Y + stand.H)], "front of the market stand is reachable");
    }
}

public class PhysicsTests
{
    [Fact]
    public void Walking_into_water_wades_the_shallows_and_stops_at_the_deep()
    {
        var w = new World(6, 3, 0);
        for (int i = 0; i < w.Ground.Length; i++) w.Ground[i] = Ground.Grass;
        for (int y = 0; y < 3; y++)
            for (int x0 = 3; x0 < 6; x0++)
                w.SetGround(x0, y, Ground.Water);

        var (x, _) = Physics.Move(w, 24, 24, 60, 0);

        // Column 3 is the shallow edge; column 4 has water all round it.
        Assert.Equal(64 - Physics.HalfWidth, x, 2);
    }

    [Fact]
    public void Walkers_slide_around_corners()
    {
        var w = new World(6, 6, 0);
        for (int i = 0; i < w.Ground.Length; i++) w.Ground[i] = Ground.Grass;
        w.SetGround(3, 2, Ground.Cliff); // a single blocking tile

        // Walking right, feet just clipping the bottom edge of the water tile (rows 32..48).
        float y = 3 * 16 + Physics.HalfHeight - 2;
        var (_, ny) = Physics.Move(w, 42, y, 2, 0);

        Assert.True(ny > y, "nudged downward, away from the tile above");
    }
}

public class SaveTests
{
    [Fact]
    public void Save_and_load_round_trip()
    {
        var s = GameState.NewGame(555);
        var p = s.World.Layout.PreTilled;
        s.World.Crops[s.World.Idx(p.X, p.Y)] = new Crop("radish") { Stage = 2, DaysInStage = 0 };
        s.World.Watered[s.World.Idx(p.X, p.Y)] = true;
        s.Gold = 1234;
        s.Inventory.Add("wood", 42);
        s.Shipped.Add(new ItemStack("potato", 2));
        s.Clock.Day = 12;
        s.Clock.Season = Season.Fall;

        var path = Path.Combine(Path.GetTempPath(), $"highmeadow-test-{Guid.NewGuid():N}.json");
        try
        {
            SaveSystem.Save(s, path);
            var l = SaveSystem.Load(path);

            Assert.Equal(1234, l.Gold);
            Assert.Equal(42, l.Inventory.Count("wood"));
            Assert.Equal(12, l.Clock.Day);
            Assert.Equal(Season.Fall, l.Clock.Season);
            Assert.Equal(2, l.World.CropAt(p.X, p.Y)!.Stage);
            Assert.True(l.World.IsWatered(p.X, p.Y));
            Assert.Equal(s.World.Ground, l.World.Ground);
            Assert.Equal(s.World.Objects.Select(o => o.Type), l.World.Objects.Select(o => o.Type));
            var door = s.World.Layout.CabinDoorFront;
            Assert.Equal(BuildingKind.Cabin, l.World.BuildingAt(door.X, door.Y - 1)!.Kind);
            Assert.Single(l.Shipped);
            // The generated valley comes back the same: its layout, villages and people.
            Assert.Equal(s.World.Layout.Road, l.World.Layout.Road);
            Assert.Equal(s.World.Layout.Villages.Count, l.World.Layout.Villages.Count);
            Assert.Equal(s.World.Layout.Owned.Count, l.World.Layout.Owned.Count);
            Assert.Equal(s.Villagers.Select(v => v.Name), l.Villagers.Select(v => v.Name));
            Assert.All(l.Villagers, v => Assert.NotNull(l.Outdoors.BuildingById(v.HomeId)));
        }
        finally
        {
            File.Delete(path);
        }
    }
}

public class SeedTests
{
    [Fact]
    public void Mix_GivesTheSameNumberInEveryRun()
    {
        // A fixed value: if this changes, saved farms would get different weather after loading.
        Assert.Equal(626599782, Seeds.Mix(1234, 5, 31));
    }

    [Fact]
    public void Mix_DiffersForNeighbouringDays()
    {
        var values = Enumerable.Range(1, 50).Select(d => Seeds.Mix(42, d, 31)).ToHashSet();
        Assert.Equal(50, values.Count);
    }

    [Fact]
    public void SameFarm_GetsTheSameWeather()
    {
        var a = GameState.NewGame(99);
        var b = GameState.NewGame(99);
        for (int i = 0; i < 10; i++)
        {
            DayCycle.EndDay(a, passedOut: false);
            DayCycle.EndDay(b, passedOut: false);
            Assert.Equal(a.Weather, b.Weather);
        }
    }
}
