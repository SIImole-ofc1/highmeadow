using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Village shops: every town has a bakery, its bakes change daily, and shops keep hours.</summary>
public class ShopTests
{
    [Fact]
    public void EveryTownHasABakery()
    {
        var s = GameState.NewGame(1234);
        foreach (var site in s.Outdoors.Layout.Villages.Where(v => v.Houses.Count >= 2))
            Assert.Contains(s.Villagers, v => site.Houses.Contains(v.HomeId) && v.Role == VillagerRole.Baker);
    }

    [Fact]
    public void OldTownsWithoutABakerGetOne()
    {
        var s = GameState.NewGame(99);
        var site = s.Outdoors.Layout.Villages.First(v => !v.Home && v.Houses.Count >= 3);
        foreach (var v in s.Villagers.Where(v => site.Houses.Contains(v.HomeId) && v.Role == VillagerRole.Baker)) v.Role = VillagerRole.Neighbor;
        var opened = VillagerDb.OpenBakeries(s.Villagers, s.Outdoors.Layout);
        Assert.Contains(site.Name, opened);
        Assert.Contains(s.Villagers, v => site.Houses.Contains(v.HomeId) && v.Role == VillagerRole.Baker);
        Assert.Empty(VillagerDb.OpenBakeries(s.Villagers, s.Outdoors.Layout)); // only once
    }

    [Fact]
    public void BakesChangeFromDayToDayButStaplesStay()
    {
        var baker = new Villager { Id = 7, Role = VillagerRole.Baker, Standing = new() { Rank = 2 } };
        var days = Enumerable.Range(1, 6).Select(d => string.Join(",", VillagerDb.TodaysBakes(baker, Season.Spring, d))).ToList();
        Assert.True(days.Distinct().Count() > 1);
        for (int d = 1; d <= 6; d++)
        {
            var stock = VillagerDb.Stock(baker, Season.Spring, d).Select(i => i.Id).ToList();
            Assert.Contains("bread", stock);
            Assert.True(stock.Count >= 7);
        }
        Assert.DoesNotContain("pumpkin_pie", Enumerable.Range(1, 30).SelectMany(d => VillagerDb.TodaysBakes(baker, Season.Spring, d)));
    }

    [Fact]
    public void ShopsKeepHours()
    {
        Assert.False(VillagerDb.ShopOpen(7 * 60 + 59));
        Assert.True(VillagerDb.ShopOpen(8 * 60));
        Assert.True(VillagerDb.ShopOpen(16 * 60 + 59));
        Assert.False(VillagerDb.ShopOpen(17 * 60));
        Assert.False(VillagerDb.ShopOpen(25 * 60));
    }
}
