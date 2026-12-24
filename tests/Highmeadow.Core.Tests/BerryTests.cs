using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class BerryTests
{
    [Fact]
    public void WhatsPickedIsWhatWasOnTheBush()
    {
        var s = GameState.NewGame(21);
        var w = s.Outdoors;
        var found = new HashSet<string>();
        int picked = 0;
        for (int y = w.Horizon; y < w.Height && picked < 60; y++)
            for (int x = w.MinX; x < w.Width && picked < 60; x++)
            {
                if (w.ObjectAt(x, y) is not { Type: ObjType.BerryBush, Hp: > 0 }) continue;
                var on = Berries.At(w, x, y);
                Array.Clear(s.Inventory.Slots);
                s.Interact(x, y, new());
                Assert.True(s.Inventory.Count(on.Id) >= 1, on.Id);
                Assert.Equal(1, s.Inventory.Slots.Count(st => st != null));
                found.Add(on.Id);
                picked++;
            }
        Assert.True(picked > 5);
        Assert.True(found.Count >= 3, string.Join(" ", found));
    }

    [Fact]
    public void EveryLandHasABerryAndEveryBerryALand()
    {
        foreach (Biome land in Enum.GetValues<Biome>()) Assert.Contains(Berries.All, b => b.Lands.Contains(land));
        Assert.All(Berries.All, b => Assert.NotEmpty(b.Lands));
        Assert.All(Berries.All, b => Assert.True(ItemDb.Exists(b.Id), b.Id));
        Assert.Equal(8, Berries.All.Length);
    }

    [Fact]
    public void TheKitchenTakesAnyOfThem()
    {
        var s = GameState.NewGame(1);
        var jam = RecipeDb.All.First(r => r.Output == "forest_jam");
        s.Inventory.Add("bilberry", 2);
        s.Inventory.Add("cloudberry", 2);
        s.Inventory.Add("sugar", 1);
        Assert.True(s.Craft(jam, new HashSet<Station> { jam.Station }, new()));
        Assert.Equal(1, s.Inventory.Count("forest_jam"));
        Assert.Equal(0, s.Inventory.Count("bilberry") + s.Inventory.Count("cloudberry"));
    }
}
