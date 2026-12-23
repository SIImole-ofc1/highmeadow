using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Bait for every cast, the drying rack, and the mimics down in the ruins.</summary>
public class FishingBaitTests
{
    [Fact]
    public void Nobody_begins_with_a_rod_and_the_help_says_how_to_come_by_one()
    {
        var s = GameState.NewGame(1);
        Assert.DoesNotContain(s.Inventory.Slots, st => st != null && ItemDb.Get(st.Id).Tool == ToolType.FishingRod);
        var q = Quests.All.First(x => x.Goals.Any(g => g.Key == "fished"));
        int goal = Array.FindIndex(q.Goals, g => g.Key == "fished");
        Assert.Contains(Quests.HelpFor(s, q, null, goal), line => line.Contains("You've no rod yet"));
        Assert.True(s.Inventory.Add("fishing_rod", 1) == 0);
        Assert.DoesNotContain(Quests.HelpFor(s, q, null, goal), line => line.Contains("You've no rod yet"));
    }

    [Theory]
    [InlineData("fishing", "fishing_rod")]
    [InlineData("ROD", "fishing_rod")]
    [InlineData("torches", "torch")]
    public void Searching_the_recipes_finds_what_was_meant(string words, string id)
    {
        Assert.Contains(RecipeDb.Search(RecipeDb.Crafting, words), r => r.Output == id);
        Assert.Equal(id, RecipeDb.Search(RecipeDb.Crafting, words)[0].Output);
    }

    [Fact]
    public void Searching_for_nothing_shows_everything_and_nonsense_shows_nothing()
    {
        Assert.Equal(RecipeDb.Crafting.Count, RecipeDb.Search(RecipeDb.Crafting, "  ").Count);
        Assert.Empty(RecipeDb.Search(RecipeDb.Crafting, "zzyzx"));
        Assert.NotEmpty(RecipeDb.Search(RecipeDb.Decor, "lamp"));
    }

    [Fact]
    public void Nothing_bites_without_bait()
    {
        var s = GameState.NewGame(1);
        foreach (var id in Bait.Breads.Concat(Bait.Vegetables).Append(Bait.DriedFish)) s.Inventory.Remove(id, s.Inventory.Count(id));
        var ev = new List<GameEvent>();
        Assert.Null(s.TakeBait(ev));
        Assert.Contains(ev, e => e.Kind == Fx.Fail);
    }

    [Fact]
    public void Dried_fish_goes_on_the_hook_first_then_the_cheapest_bait()
    {
        var s = GameState.NewGame(1);
        var ev = new List<GameEvent>();
        s.Inventory.Add("bread", 2);
        s.Inventory.Add("radish", 2);
        s.Inventory.Add(Bait.DriedFish, 1);
        Assert.Equal(Bait.DriedFish, s.TakeBait(ev));
        Assert.Equal(0, s.Inventory.Count(Bait.DriedFish));
        Assert.Equal("radish", s.TakeBait(ev));   // cheaper than bread
        Assert.Equal(1, s.Inventory.Count("radish"));
        Assert.True(Bait.Lure(Bait.DriedFish) > Bait.Lure("bread"));
        Assert.True(Bait.Lure("bread") > Bait.Lure("radish"));
        Assert.False(Bait.Is("perch"));
    }

    [Fact]
    public void Good_bait_brings_up_the_rare_fish_more_often()
    {
        int Rare(float luck)
        {
            var rng = new Random(5);
            return Enumerable.Range(0, 4000).Count(_ => FishDb.Pick(rng, Season.Summer, 10, Weather.Sunny, luck).Difficulty >= 0.5f);
        }
        Assert.True(Rare(Bait.Luck(Bait.DriedFish)) > Rare(0) * 1.2);
    }

    [Fact]
    public void The_drying_rack_is_made_of_wood_and_copper_and_stands_outdoors_only()
    {
        var r = RecipeDb.All.Single(r => r.Output == Bait.Rack);
        Assert.Equal(Station.Workbench, r.Station);
        Assert.Contains(r.Needs, n => n.Item == "wood" && n.Count == 5);
        Assert.Contains(r.Needs, n => n.Item == "copper_bar" && n.Count == 2);
        Assert.Equal(PlaceWhere.Outdoors, ItemDb.Get(Bait.Rack).Place!.Where);
    }

    /// <summary>A rack put down on open ground next to the cabin, with its spot.</summary>
    static (GameState S, int X, int Y) WithRack()
    {
        var s = GameState.NewGame(3);
        var w = s.World;
        for (int y = 1; y < w.Height - 1; y++)
            for (int x = w.Layout.CabinDoorX - 12; x < w.Layout.CabinDoorX + 12; x++)
                if (w.GroundAt(x, y) is Ground.Grass && w.IsClear(x, y) && w.BuildingAt(x, y) == null)
                {
                    w.ObjectAt(x, y) = WorldObject.Placed(Bait.Rack);
                    return (s, x, y);
                }
        throw new InvalidOperationException("no open ground");
    }

    [Fact]
    public void Fish_hung_on_the_rack_are_dried_after_three_nights()
    {
        var (s, x, y) = WithRack();
        var ev = new List<GameEvent>();
        s.Inventory.Add("perch", 2);
        int perch = s.Inventory.Count("perch");
        Assert.Equal(InteractResult.Handled, s.Interact(x, y, ev));
        Assert.Equal(InteractResult.Handled, s.Interact(x, y, ev));
        Assert.Equal(perch - 2, s.Inventory.Count("perch"));
        Assert.Equal(Bait.Look(s.World.ChestAt(x, y)), s.World.ObjectAt(x, y).Variant);
        // Not dry yet after two nights: E only says how long is left.
        for (int night = 0; night < 2; night++) DayCycle.EndDay(s, false);
        int dried = s.Inventory.Count(Bait.DriedFish);
        s.Interact(x, y, ev);
        Assert.Equal(dried, s.Inventory.Count(Bait.DriedFish));
        // After the third, both come down dried.
        DayCycle.EndDay(s, false);
        s.Interact(x, y, ev);
        Assert.Equal(dried + 2, s.Inventory.Count(Bait.DriedFish));
        Assert.Equal(0, s.World.ObjectAt(x, y).Variant);
    }

    [Fact]
    public void A_rack_holds_three_fish_and_hands_them_back_when_picked_up()
    {
        var (s, x, y) = WithRack();
        var ev = new List<GameEvent>();
        s.Inventory.Add("carp", 5);
        int carp = s.Inventory.Count("carp");
        for (int i = 0; i < 4; i++) s.Interact(x, y, ev);
        Assert.Equal(carp - Bait.Hooks, s.Inventory.Count("carp"));
        Assert.Equal(Bait.Hooks, s.World.ChestAt(x, y).Count(h => h != null));
        // Picked up, the fish come down too: nothing is lost, and nothing is doubled.
        var pickaxe = s.Inventory.Slots.First(st => st != null && st.Def.Tool == ToolType.Pickaxe);
        s.Inventory.Selected = Array.IndexOf(s.Inventory.Slots, pickaxe);
        s.UseSelected(x, y, ev);
        Assert.True(s.World.ObjectAt(x, y).IsEmpty);
        Assert.Equal(carp, s.Inventory.Count("carp"));
        Assert.Equal(1, s.Inventory.Count(Bait.Rack));
    }

    [Fact]
    public void Some_chests_in_the_ruins_are_mimics_that_wake_when_opened()
    {
        int mimics = 0, chests = 0;
        foreach (int seed in new[] { 11, 12, 13, 14, 15, 16 })
        {
            var s = GameState.NewGame(seed);
            foreach (var b in s.Outdoors.Buildings.Where(b => Dungeons.IsDungeon(b.Kind)))
            {
                s.Enter(b);
                var w = s.World;
                for (int y = 0; y < w.Height; y++)
                    for (int x = 0; x < w.Width; x++)
                    {
                        var o = w.ObjectAt(x, y);
                        if (o.Item == Dungeons.Mimic)
                        {
                            mimics++;
                            Assert.False(w.Chests.ContainsKey(w.Idx(x, y)), "a mimic holds no chest of loot");
                            if (mimics == 1)
                            {
                                var ev = new List<GameEvent>();
                                Assert.Equal(InteractResult.Mimic, s.Interact(x, y, ev));
                                Assert.True(w.ObjectAt(x, y).IsEmpty);
                            }
                        }
                        if (o.Item == Dungeons.TreasureChest && o.Variant < 2) chests++;
                    }
                s.GoOutside();
            }
        }
        Assert.True(mimics > 0, "no mimics anywhere");
        Assert.True(chests > mimics, $"{mimics} mimics and only {chests} real chests");
    }

    [Fact]
    public void A_beaten_mimic_gives_up_its_hoard()
    {
        var s = GameState.NewGame(4);
        int gold = s.Gold;
        var ev = new List<GameEvent>();
        s.MonsterDefeated(MonsterKind.Mimic, ev);
        Assert.True(s.Gold > gold);
        Assert.Contains(ev, e => e.Kind == Fx.Loot);
        Assert.True(Monsters.MaxHp(MonsterKind.Mimic, 1) > Monsters.MaxHp(MonsterKind.Skeleton, 1));
    }
}
