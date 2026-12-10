using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Pumps, water channels and sprinklers.</summary>
public class IrrigationTests
{
    /// <summary>A little field: a pond on the left, grass everywhere else.</summary>
    static World Field()
    {
        var w = new World(20, 12, 0);
        for (int y = 0; y < w.Height; y++)
            for (int x = 0; x < w.Width; x++)
                w.SetGround(x, y, x == 0 ? Ground.Water : Ground.Grass);
        return w;
    }

    static void Put(World w, int x, int y, string id) => w.ObjectAt(x, y) = WorldObject.Placed(id);

    static void Till(World w, int cx, int cy, int r)
    {
        for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
                if (w.IsClear(x, y)) w.SetGround(x, y, Ground.Tilled);
    }

    [Fact]
    public void A_pump_by_the_pond_fills_the_channel_and_the_sprinkler_waters_around_it()
    {
        var w = Field();
        Put(w, 1, 5, Irrigation.Pump);
        for (int x = 2; x <= 6; x++) Put(w, x, 5, Irrigation.Pipe);
        Put(w, 7, 5, Irrigation.Sprinkler);
        Till(w, 7, 5, 1);
        var fresh = Irrigation.Refresh(w);
        Assert.Equal(new[] { (7, 5) }, fresh);
        Assert.True(Irrigation.IsWet(w.ObjectAt(4, 5)));
        Assert.Equal(Irrigation.East | Irrigation.West, w.ObjectAt(4, 5).Variant & 15);
        // Of the 8 tiles around the sprinkler, the one under the channel stays grass.
        int watered = Irrigation.WaterSoil(w);
        Assert.Equal(7, watered);
        Assert.True(w.IsWatered(8, 6));
        Assert.False(w.IsWatered(9, 5)); // out of reach
    }

    [Fact]
    public void An_iron_sprinkler_reaches_two_tiles()
    {
        var w = Field();
        Put(w, 1, 5, Irrigation.Pump);
        Put(w, 2, 5, Irrigation.IronSprinkler);
        Till(w, 5, 5, 3);
        Irrigation.Refresh(w);
        Irrigation.WaterSoil(w);
        Assert.True(w.IsWatered(4, 7));
        Assert.False(w.IsWatered(5, 5));
    }

    [Fact]
    public void No_water_without_a_source_or_with_a_gap()
    {
        var w = Field();
        Put(w, 5, 5, Irrigation.Pump);            // nowhere near the pond
        Put(w, 6, 5, Irrigation.Sprinkler);
        Irrigation.Refresh(w);
        Assert.False(Irrigation.IsWet(w.ObjectAt(6, 5)));

        var v = Field();
        Put(v, 1, 5, Irrigation.Pump);
        Put(v, 2, 5, Irrigation.Pipe);
        Put(v, 4, 5, Irrigation.Pipe);             // a gap at 3
        Put(v, 5, 5, Irrigation.Sprinkler);
        Irrigation.Refresh(v);
        Assert.True(Irrigation.IsWet(v.ObjectAt(2, 5)));
        Assert.False(Irrigation.IsWet(v.ObjectAt(5, 5)));
        Put(v, 3, 5, Irrigation.Pipe);             // mend it
        Assert.Equal(new[] { (5, 5) }, Irrigation.Refresh(v));
        Assert.Empty(Irrigation.Refresh(v));        // already wet: no second first spray
    }

    [Fact]
    public void A_pump_must_stand_by_water_and_channels_may_go_on_soil()
    {
        var s = GameState.NewGame(1234);
        var w = s.World;
        var (x, y) = (s.Outdoors.Layout.PreTilled.X, s.Outdoors.Layout.PreTilled.Y);
        Assert.Equal(Ground.Tilled, w.GroundAt(x, y));
        Assert.Null(s.CantPlace(ItemDb.Get(Irrigation.Pipe), x, y));
        Assert.Null(s.CantPlace(ItemDb.Get(Irrigation.Sprinkler), x, y));
        Assert.Contains("beside", s.CantPlace(ItemDb.Get(Irrigation.Pump), x, y));
        Assert.NotNull(s.CantPlace(ItemDb.Get("chest"), x, y));
    }

    [Fact]
    public void Placing_the_last_channel_gives_a_first_spray_and_the_night_waters_again()
    {
        var s = GameState.NewGame(1234);
        var w = s.World;
        var t = s.Outdoors.Layout.PreTilled;
        // Dig a little pond just left of the tilled patch and run a channel to a sprinkler in it.
        int py = t.Y + 1;
        w.SetGround(t.X - 3, py, Ground.Water);
        foreach (int x in new[] { t.X - 2, t.X - 1 }) { w.ObjectAt(x, py) = default; w.Crops[w.Idx(x, py)] = null; w.SetGround(x, py, Ground.Grass); }
        Put(w, t.X - 2, py, Irrigation.Pump);
        Put(w, t.X, py, Irrigation.Sprinkler);
        Irrigation.Refresh(w);
        Assert.False(Irrigation.IsWet(w.ObjectAt(t.X, py)));

        s.Inventory.Slots[s.Inventory.Selected] = new ItemStack(Irrigation.Pipe, 3);
        var ev = new List<GameEvent>();
        s.UseSelected(t.X - 1, py, ev);
        Assert.Contains(ev, e => e.Kind == Fx.Spray && e.X == t.X && e.Y == py);
        Assert.True(w.IsWatered(t.X + 1, py));

        s.Weather = Weather.Sunny;
        DayCycle.EndDay(s, passedOut: false);
        if (s.Weather != Weather.Rain) Assert.True(w.IsWatered(t.X + 1, py + 1));
        Assert.True(Irrigation.IsWet(w.ObjectAt(t.X, py)));
    }

    [Fact]
    public void The_water_is_worked_out_again_after_loading()
    {
        var s = GameState.NewGame(1234);
        var w = s.World;
        var t = s.Outdoors.Layout.PreTilled;
        int py = t.Y + 1;
        w.SetGround(t.X - 2, py, Ground.Water);
        w.ObjectAt(t.X - 1, py) = WorldObject.Placed(Irrigation.Pump);
        w.ObjectAt(t.X, py) = WorldObject.Placed(Irrigation.Sprinkler);   // never refreshed: no water yet
        var path = Path.Combine(Path.GetTempPath(), $"highmeadow-test-{Guid.NewGuid():N}.json");
        try
        {
            SaveSystem.Save(s, path);
            var l = SaveSystem.Load(path);
            Assert.True(Irrigation.IsWet(l.Outdoors.ObjectAt(t.X, py)));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
