using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class SmeltingTests
{
    static readonly Recipe Copper = Smelting.Recipes.First(r => r.Output == "copper_bar"), Iron = Smelting.Recipes.First(r => r.Output == "iron_bar");

    static (GameState S, int X, int Y) Oven(int copper = 10)
    {
        var s = GameState.NewGame(11);
        var w = s.Outdoors;
        int x = w.Farm.X + 4, y = w.Farm.Y + 4;
        w.ObjectAt(x, y) = WorldObject.Placed(Smelting.Furnace);
        foreach (var n in Copper.Needs) s.Inventory.Add(n.Item, n.Count * copper);
        return (s, x, y);
    }

    /// <summary>With the axe, as anything that's been put down is taken up again.</summary>
    static void Lift(GameState s, int x, int y)
    {
        s.Inventory.Selected = Array.FindIndex(s.Inventory.Slots, st => st?.Id == "axe");
        for (int i = 0; i < 6; i++) s.UseSelected(x, y, new());
    }

    static FurnaceLook Look(GameState s, int x, int y) => Smelting.Look(s.Outdoors, x, y, s.Clock);

    [Fact]
    public void ABarTakesItsTime()
    {
        var (s, x, y) = Oven(3);
        Assert.True(Look(s, x, y).Empty);
        Assert.True(Smelting.Load(s, s.Outdoors, x, y, Copper, 3, new()));
        Assert.All(Copper.Needs, n => Assert.Equal(0, s.Inventory.Count(n.Item)));
        var look = Look(s, x, y);
        Assert.True(look is { Done: 0, Left: 3, Burning: true });
        Assert.False(Smelting.Fetch(s, s.Outdoors, x, y, new()));
        float one = Smelting.RealSeconds(Copper);
        Assert.InRange(one, 8, 14);
        Assert.InRange(look.AllSeconds, one * 2.9f, one * 3.1f);
        s.Clock.Advance(one / 2);
        Assert.InRange(Look(s, x, y).Progress, 0.4f, 0.6f);
        s.Clock.Advance(one * 0.6f);
        Assert.True(Look(s, x, y) is { Done: 1, Left: 2 });
        s.Clock.Advance(one * 2.2f);
        Assert.True(Look(s, x, y) is { Done: 3, Left: 0, Burning: false });
        // E takes them out, and then there's the window.
        Assert.Equal(InteractResult.Handled, s.Interact(x, y, new()));
        Assert.True(s.Inventory.Count("copper_bar") >= 3);
        Assert.True(Look(s, x, y).Empty);
        Assert.Equal(InteractResult.OpenFurnace, s.Interact(x, y, new()));
    }

    [Fact]
    public void TakingOneOutDoesntDisturbTheNext()
    {
        var (s, x, y) = Oven(4);
        Smelting.Load(s, s.Outdoors, x, y, Copper, 2, new());
        float one = Smelting.RealSeconds(Copper);
        s.Clock.Advance(one * 1.5f);
        float before = Look(s, x, y).Progress;
        Assert.True(Smelting.Fetch(s, s.Outdoors, x, y, new()));
        var look = Look(s, x, y);
        Assert.True(look is { Done: 0, Left: 1 });
        Assert.InRange(look.Progress, before - 0.05f, before + 0.05f);
        // More can be put in while it burns.
        Assert.True(Smelting.Load(s, s.Outdoors, x, y, Copper, 2, new()));
        Assert.Equal(3, Look(s, x, y).Left);
        Assert.InRange(Look(s, x, y).Progress, before - 0.05f, before + 0.05f);
    }

    [Fact]
    public void ItBurnsOnThroughTheNightAndThroughASave()
    {
        var (s, x, y) = Oven(6);
        Smelting.Load(s, s.Outdoors, x, y, Copper, 6, new());
        s.Clock.Advance(Smelting.RealSeconds(Copper) * 1.5f);
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        // (A save knows the time to ten minutes, so it may have to burn those once more.)
        float Far(GameState g) => Look(g, x, y) is var l ? l.Done + l.Progress : 0;
        Assert.InRange(Far(back), Far(s) - 0.8f, Far(s) + 0.05f);
        DayCycle.EndDay(back, false);
        Assert.True(Look(back, x, y) is { Done: 6, Left: 0 });
    }

    [Fact]
    public void OneThingAtATimeAndNoMoreThanFit()
    {
        var (s, x, y) = Oven(60);
        foreach (var n in Iron.Needs) s.Inventory.Add(n.Item, n.Count * 2);
        Assert.True(Smelting.Load(s, s.Outdoors, x, y, Copper, 1, new()));
        Assert.NotNull(Smelting.CantLoad(s, s.Outdoors, x, y, Iron, 1));
        Assert.NotNull(Smelting.CantLoad(s, s.Outdoors, x, y, Copper, Smelting.Most));
        var ev = new List<GameEvent>();
        Assert.False(Smelting.Load(s, s.Outdoors, x, y, Iron, 1, ev));
        Assert.Contains(ev, e => e.Kind == Fx.Fail);
        // What's in the fire can be raked out again, with nothing lost.
        int ore = s.Inventory.Count(Copper.Needs[0].Item);
        Assert.True(Smelting.RakeOut(s, s.Outdoors, x, y, new()));
        Assert.Equal(ore + Copper.Needs[0].Count, s.Inventory.Count(Copper.Needs[0].Item));
        Assert.True(Look(s, x, y).Empty);
        Assert.True(Smelting.Load(s, s.Outdoors, x, y, Iron, 1, new()));
    }

    [Fact]
    public void AFurnaceWithSomethingInItStaysWhereItIs()
    {
        var (s, x, y) = Oven(2);
        Smelting.Load(s, s.Outdoors, x, y, Copper, 1, new());
        Lift(s, x, y);
        Assert.True(Smelting.Is(s.Outdoors, x, y));
        Smelting.RakeOut(s, s.Outdoors, x, y, new());
        Lift(s, x, y);
        Assert.False(Smelting.Is(s.Outdoors, x, y));
    }

    [Fact]
    public void TheCraftPagePutsItIntoTheNearestFurnace()
    {
        var (s, x, y) = Oven(2);
        var near = s.StationsNear(x, y);
        Assert.Contains(Station.Furnace, near);
        Assert.True(s.Craft(Copper, near, new()));
        Assert.Equal(0, s.Inventory.Count("copper_bar"));
        Assert.Equal(1, Look(s, x, y).Left);
    }
}
