using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Beer, cigarettes, the guitar and the roasting stick: where they come from.</summary>
public class PastimeTests
{
    [Fact]
    public void Beer_is_brewed_in_a_keg_from_hops_and_wheat()
    {
        var r = RecipeDb.All.Single(r => r.Output == "beer");
        Assert.Equal(Station.Keg, r.Station);
        Assert.Contains(r.Needs, n => n.Item == "hops");
        Assert.Contains(r.Needs, n => n.Item == "wheat");
        Assert.Equal(Station.Keg, RecipeDb.StationFor("keg"));
        Assert.NotNull(CropDb.All.SingleOrDefault(c => c.Id == "hops"));
    }

    [Fact]
    public void Cigarettes_are_rolled_from_grown_tobacco_and_are_hard_to_buy()
    {
        Assert.Equal(Station.Workbench, RecipeDb.All.Single(r => r.Output == "cigarette").Station);
        Assert.NotNull(CropDb.All.SingleOrDefault(c => c.Id == "tobacco"));
        Assert.True(ItemDb.Get("cigarette").BuyPrice >= 300);
        // A trader has them only now and then; a baker always has beer.
        var trader = new Villager { Id = 7, Name = "Trader", Role = VillagerRole.Trader, Standing = new() { Rank = 2 } };
        int days = Enumerable.Range(0, 200).Count(d => VillagerDb.Stock(trader, Season.Summer, d).Any(i => i.Id == "cigarette"));
        Assert.InRange(days, 5, 50);
        var baker = new Villager { Id = 8, Name = "Baker", Role = VillagerRole.Baker, Standing = new() { Rank = 2 } };
        Assert.Contains(VillagerDb.Stock(baker, Season.Summer, 3), i => i.Id == "beer");
    }

    [Fact]
    public void A_beer_goes_down_even_when_full()
    {
        var s = GameState.NewGame(1);
        s.Inventory.Add("beer", 1);
        s.Inventory.Selected = Array.FindIndex(s.Inventory.Slots, st => st?.Id == "beer");
        var ev = new List<GameEvent>();
        s.UseSelected(0, 0, ev);
        Assert.Contains(ev, e => e.Kind == Fx.Eat && e.ItemId == "beer");
        Assert.Equal(0, s.Inventory.Count("beer"));
    }
}
