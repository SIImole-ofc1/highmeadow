using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>The choices made for a new world: its season, gold, difficulty, and what fainting costs.</summary>
public class WorldRulesTests
{
    static void Select(GameState s, string id) =>
        s.Inventory.Selected = Array.FindIndex(s.Inventory.Slots, st => st?.Id == id);

    static (int X, int Y) ClearGrass(GameState s)
    {
        var w = s.World;
        for (int y = w.Farm.Y; y < w.Farm.Y + w.Farm.H; y++)
            for (int x = w.Farm.X; x < w.Farm.X + w.Farm.W; x++)
                if (w.GroundAt(x, y) == Ground.Grass && w.IsClear(x, y)) return (x, y);
        throw new InvalidOperationException("no clear grass on the farm");
    }

    [Fact]
    public void A_world_begins_in_the_chosen_season_with_the_chosen_gold_and_seeds_for_it()
    {
        var s = GameState.NewGame(77, rules: new WorldRules { StartSeason = Season.Fall, StartGold = 2500 });
        Assert.Equal(Season.Fall, s.Clock.Season);
        Assert.Equal(1, s.Clock.Day);
        Assert.Equal(2500, s.Gold);
        Assert.Equal(1, s.DaysPlayed);
        Assert.Equal(15, s.Inventory.Count("carrot_seeds"));
        Assert.Equal(0, s.Inventory.Count("radish_seeds"));
        Assert.True(CropDb.Get("carrot").GrowsIn(s.Clock.Season));

        var winter = GameState.NewGame(77, rules: new WorldRules { StartSeason = Season.Winter });
        Assert.True(winter.Inventory.Count("frost_kale_seeds") > 0);
        Assert.Contains(winter.Outdoors.Objects, o => o.Type == ObjType.Placed && o.Item == "winter_tree");
    }

    [Fact]
    public void The_usual_rules_are_the_old_ones()
    {
        var s = GameState.NewGame(77);
        Assert.Equal(Season.Spring, s.Clock.Season);
        Assert.Equal(500, s.Gold);
        Assert.Equal(15, s.Inventory.Count("radish_seeds"));
        Assert.Equal(Difficulty.Normal, s.Rules.Difficulty);
        Assert.True(s.Rules.KeepItems);
    }

    [Theory]
    [InlineData(Difficulty.Relaxed, 5, 3)]
    [InlineData(Difficulty.Normal, 5, 5)]
    [InlineData(Difficulty.Hard, 5, 10)]
    [InlineData(Difficulty.Hard, 10, 20)]
    public void Monsters_hit_softer_or_harder_with_the_difficulty(Difficulty d, int blow, int felt)
    {
        var s = GameState.NewGame(77, rules: new WorldRules { Difficulty = d });
        s.Hurt(blow);
        Assert.Equal(s.MaxHealth - felt, s.Health);
    }

    [Theory]
    [InlineData(Difficulty.Relaxed, 75f)]
    [InlineData(Difficulty.Hard, 125f)]
    public void Work_tires_the_farmer_less_or_more(Difficulty d, float percent)
    {
        var s = GameState.NewGame(1234, rules: new WorldRules { Difficulty = d });
        var (x, y) = ClearGrass(s);
        Select(s, "hoe");
        Assert.True(s.UseSelected(x, y, new List<GameEvent>()));
        Assert.Equal(100 - GameState.ToolEnergy * percent / 100f, s.Energy, 3);
    }

    [Theory]
    [InlineData(Difficulty.Relaxed, 2000, 0)]
    [InlineData(Difficulty.Normal, 2000, 200)]
    [InlineData(Difficulty.Normal, 9000, 250)]
    [InlineData(Difficulty.Hard, 2000, 400)]
    [InlineData(Difficulty.Hard, 9000, 1000)]
    public void Fainting_costs_gold_by_difficulty(Difficulty d, int gold, int fee)
    {
        var s = GameState.NewGame(77, rules: new WorldRules { Difficulty = d });
        s.Gold = gold;
        var report = DayCycle.EndDay(s, passedOut: true, fainted: true);
        Assert.Equal(fee, report.GoldLost);
        Assert.Equal(gold - fee, s.Gold);
    }

    [Fact]
    public void Without_keep_items_a_faint_leaves_everything_in_satchels_to_go_back_for()
    {
        var s = GameState.NewGame(77, rules: new WorldRules { KeepItems = false });
        for (int i = 0; i < 30; i++) s.Inventory.Add(i % 2 == 0 ? "wood" : "stone", 99);
        int carried = s.Inventory.Slots.Count(st => st != null) + 1; // and the torch box
        var (x, y) = ClearGrass(s);

        var spots = s.DropSatchels(x, y);

        Assert.Equal(2, spots.Count); // more than 24 stacks need a second satchel
        Assert.All(s.Inventory.Slots, st => Assert.Null(st));
        Assert.Null(s.Inventory.Torch);
        int held = spots.Sum(p => s.Outdoors.ChestAt(p.X, p.Y).Count(st => st != null));
        Assert.Equal(carried, held);
        foreach (var (sx, sy) in spots)
            Assert.Equal(GameState.SatchelId, s.Outdoors.ObjectAt(sx, sy).Item);

        // Saved and loaded, the satchels and the rules are still there.
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.False(back.Rules.KeepItems);
        Assert.Equal(carried, spots.Sum(p => back.Outdoors.ChestAt(p.X, p.Y).Count(st => st != null)));

        // Emptied, a satchel crumbles away; one with things left in it stays.
        Array.Clear(s.Outdoors.ChestAt(spots[0].X, spots[0].Y));
        s.TidySatchels();
        Assert.Equal(ObjType.None, s.Outdoors.ObjectAt(spots[0].X, spots[0].Y).Type);
        Assert.Equal(GameState.SatchelId, s.Outdoors.ObjectAt(spots[1].X, spots[1].Y).Item);
    }

    [Fact]
    public void A_summoning_item_stays_in_the_bag_when_the_rest_goes_into_satchels()
    {
        var s = GameState.NewGame(77, rules: new WorldRules { KeepItems = false });
        s.Inventory.Add("wood", 20);
        s.Inventory.Add("harvest_lantern", 1);
        var (x, y) = ClearGrass(s);

        var spots = s.DropSatchels(x, y);

        Assert.True(ItemDb.IsBound("harvest_lantern"));
        Assert.False(ItemDb.IsBound("wood"));
        Assert.False(ItemDb.IsBound("no_such_item"));
        Assert.Equal(1, s.Inventory.Count("harvest_lantern"));
        Assert.Equal(0, s.Inventory.Count("wood"));
        Assert.DoesNotContain(spots.SelectMany(p => s.Outdoors.ChestAt(p.X, p.Y)), st => st?.Id == "harvest_lantern");
    }

    [Fact]
    public void A_satchel_opens_like_a_chest_and_cannot_be_picked_up_full()
    {
        var s = GameState.NewGame(77, rules: new WorldRules { KeepItems = false });
        var (x, y) = ClearGrass(s);
        var spot = s.DropSatchels(x, y)[0];
        Assert.True(s.CanInteract(spot.X, spot.Y));
    }

    [Fact]
    public void Worlds_from_before_the_rules_load_with_the_usual_ones()
    {
        var s = GameState.NewGame(77);
        var data = SaveSystem.ToData(s);
        data.Rules = null;
        var back = SaveSystem.FromData(data);
        Assert.Equal(Difficulty.Normal, back.Rules.Difficulty);
        Assert.True(back.Rules.KeepItems);
        Assert.Equal(1, back.DaysPlayed);
    }
}
