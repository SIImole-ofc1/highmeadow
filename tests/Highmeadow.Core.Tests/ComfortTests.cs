using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Starred items for the action wheel, and sitting on benches and chairs.</summary>
public class ComfortTests
{
    [Fact]
    public void Up_to_eight_items_can_be_starred_and_unstarred()
    {
        var s = GameState.NewGame(7);
        string[] ids = { "wood", "stone", "fiber", "hoe", "axe", "pickaxe", "torch", "watering_can" };
        foreach (var id in ids) Assert.True(s.ToggleFavourite(id));
        Assert.False(s.ToggleFavourite("coal"));          // the ninth doesn't fit
        Assert.Equal(GameState.MaxFavourites, s.Favourites.Count);
        Assert.True(s.ToggleFavourite("stone"));          // unstarring makes room
        Assert.DoesNotContain("stone", s.Favourites);
        Assert.True(s.ToggleFavourite("coal"));
    }

    [Fact]
    public void Starred_items_are_saved_with_the_world()
    {
        var s = GameState.NewGame(8);
        s.ToggleFavourite("torch");
        s.ToggleFavourite("hoe");
        var path = Path.Combine(Path.GetTempPath(), $"highmeadow-test-{Guid.NewGuid():N}.json");
        try
        {
            SaveSystem.Save(s, path);
            var l = SaveSystem.Load(path);
            Assert.Equal(new[] { "torch", "hoe" }, l.Favourites);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Benches_and_chairs_are_for_sitting()
    {
        var s = GameState.NewGame(9);
        var w = s.World;
        var ev = new List<GameEvent>();

        var bench = FindBench(w);
        Assert.NotNull(bench);
        var (bx, by) = bench!.Value;
        Assert.True(s.CanInteract(bx, by));
        Assert.Equal(InteractResult.Sit, s.Interact(bx, by, ev));
        Assert.Equal(InteractResult.Sit, s.Interact(bx + 1, by, ev)); // either end of it

        var spot = w.Layout.CabinDoorFront;
        int cx = spot.X + 3, cy = spot.Y + 2;
        w.ObjectAt(cx, cy) = WorldObject.Placed("chair");
        Assert.True(s.CanInteract(cx, cy));
        Assert.Equal(InteractResult.Sit, s.Interact(cx, cy, ev));

        // Which is also how a friend's game knows what they're sitting on, or that it's just the grass.
        Assert.True(GameState.IsSeat(w, bx, by) && GameState.IsSeat(w, cx, cy));
        w.ObjectAt(cx, cy) = default;
        Assert.False(GameState.IsSeat(w, cx, cy));
        Assert.False(GameState.IsSeat(w, -1, cy));
    }

    static (int X, int Y)? FindBench(World w)
    {
        for (int y = 0; y < w.Height; y++)
            for (int x = 0; x < w.Width; x++)
                if (w.ObjectAt(x, y) is { Type: ObjType.Bench, Variant: 0 }) return (x, y);
        return null;
    }
}
