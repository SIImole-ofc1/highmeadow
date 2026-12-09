using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class VillageTests
{
    static void Select(GameState s, string id)
    {
        for (int i = 0; i < Inventory.Size; i++)
            if (s.Inventory.Slots[i]?.Id == id)
            {
                s.Inventory.Selected = i;
                return;
            }
        throw new InvalidOperationException($"{id} not in bag");
    }

    /// <summary>A plot of clear grass outside your land, far enough from everything to be for sale.</summary>
    static TileRect FreePlot(GameState s, int w, int h)
    {
        var world = s.Outdoors;
        for (int x = 10; x < world.Width - 10; x += 3)
            for (int y = world.Horizon + 2; y < world.Height - h - 3; y += 2)
            {
                var r = new TileRect(x, y, w, h);
                if (VillagerDb.LandProblem(world, r) != null) continue;
                bool grass = true;
                for (int yy = y; yy < y + h && grass; yy++)
                    for (int xx = x; xx < x + w && grass; xx++)
                        grass = world.GroundAt(xx, yy) == Ground.Grass && world.IsClear(xx, yy) && world.LevelAt(xx, yy) == 0;
                if (grass) return r;
            }
        throw new InvalidOperationException("no free plot");
    }

    [Fact]
    public void Every_new_world_is_a_long_valley_with_villages_and_people()
    {
        var a = GameState.NewGame(11);
        var b = GameState.NewGame(12);
        Assert.Equal(WorldGen.Width, a.Outdoors.Width);
        Assert.Equal(WorldGen.Height, a.Outdoors.Height);
        Assert.NotEmpty(a.Outdoors.Layout.Villages);
        Assert.NotEmpty(a.Villagers);
        Assert.Contains(a.Villagers, v => v.Role == VillagerRole.Elder);
        Assert.All(a.Villagers, v => Assert.Equal(BuildingKind.VillagerHouse, a.Outdoors.BuildingById(v.HomeId)!.Kind));
        // Different seeds give different valleys.
        Assert.NotEqual(a.Outdoors.Layout.Road, b.Outdoors.Layout.Road);
    }

    [Fact]
    public void You_can_only_till_your_own_land_until_you_buy_more()
    {
        var s = GameState.NewGame(77);
        var ev = new List<GameEvent>();
        var plot = FreePlot(s, 3, 3);
        Select(s, "hoe");

        s.UseSelected(plot.X, plot.Y, ev);
        Assert.Equal(Ground.Grass, s.World.GroundAt(plot.X, plot.Y));
        Assert.Contains(ev, e => e.Kind == Fx.Fail);

        s.Gold = 10_000;
        int price = s.LandPrice(plot);
        Assert.True(price >= 9 * 18);
        ev.Clear();
        Assert.True(s.BuyLand(plot, ev));
        Assert.Equal(10_000 - price, s.Gold);
        Assert.True(s.Outdoors.Layout.Owns(plot.X + 2, plot.Y + 2));

        ev.Clear();
        s.UseSelected(plot.X, plot.Y, ev);
        Assert.Equal(Ground.Tilled, s.World.GroundAt(plot.X, plot.Y));
        // The same land can't be sold twice.
        Assert.False(s.BuyLand(plot, ev));
    }

    [Fact]
    public void Land_costs_more_near_a_village_and_needs_the_gold()
    {
        var s = GameState.NewGame(5);
        var village = s.Outdoors.Layout.Villages[0];
        var near = new TileRect(village.X, village.Y, 2, 2);
        var far = Enumerable.Range(0, s.Outdoors.Width / 10)
            .Select(i => new TileRect(i * 10, 20, 2, 2))
            .First(r => s.Outdoors.Layout.Villages.All(v => Math.Abs(v.X - (r.X + 1)) >= 30));
        Assert.True(VillagerDb.LandPricePerTile(s.Outdoors, near) > VillagerDb.LandPricePerTile(s.Outdoors, far));

        var plot = FreePlot(s, 4, 4);
        s.Gold = s.LandPrice(plot) - 1;
        var ev = new List<GameEvent>();
        Assert.False(s.BuyLand(plot, ev));
        Assert.False(s.Outdoors.Layout.Owns(plot.X, plot.Y));
    }

    [Fact]
    public void Talking_once_a_day_makes_friends_and_villagers_trade()
    {
        var s = GameState.NewGame(9);
        var ev = new List<GameEvent>();
        var v = s.Villagers[0];
        s.TalkTo(v, ev);
        s.TalkTo(v, ev);
        Assert.Equal(3, v.Friendship);
        Assert.Single(ev, e => e.Kind == Fx.Talk);

        var fisher = new Villager { Name = "Test", Role = VillagerRole.Fisher };
        s.Inventory.Add("trout", 2);
        int gold = s.Gold;
        if (ItemDb.Exists("trout"))
        {
            Assert.True(s.SellTo(fisher, "trout", 2, ev));
            Assert.True(s.Gold > gold);
            Assert.Equal(0, s.Inventory.Count("trout"));
        }
        // Nobody buys what they don't want.
        Assert.False(s.SellTo(new Villager { Role = VillagerRole.Elder }, "wood", 1, ev));
    }
}
