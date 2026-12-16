using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Creative worlds: everything free and never running out, and the cheat window's switches kept.</summary>
public class CreativeTests
{
    static GameState Make() => GameState.NewGame(5, rules: new WorldRules { Creative = true });

    [Fact]
    public void A_creative_world_has_endless_gold_and_an_endless_bag()
    {
        var s = Make();
        Assert.True(s.IsCreative);
        Assert.True(s.Gold >= Creative.Gold);
        Assert.True(s.Inventory.Endless);
        int slot = Array.FindIndex(s.Inventory.Slots, st => st != null);
        int n = s.Inventory.Slots[slot]!.Count;
        s.Inventory.RemoveFromSlot(slot, 1);
        Assert.Equal(n, s.Inventory.Slots[slot]!.Count);
    }

    [Fact]
    public void Anything_can_be_made_from_nothing()
    {
        var s = Make();
        var r = RecipeDb.All.First(x => x.Output == "chest");
        Assert.True(s.HasIngredients(r));
        Assert.True(s.Craft(r, new HashSet<Station> { Station.Hand }, new List<GameEvent>()));
        Assert.True(s.Inventory.Count("chest") >= 1);
    }

    [Fact]
    public void Nothing_hurts_while_unhurt_is_on()
    {
        var s = Make();
        Assert.False(s.Hurt(500));
        Assert.Equal(s.MaxHealth, s.Health);
        s.Cheats.Unhurt = false;
        s.Hurt(10);
        Assert.True(s.Health < s.MaxHealth);
    }

    [Fact]
    public void A_creative_world_earns_no_achievements()
    {
        var s = Make();
        s.Bump(Achievements.Planted, 1000);
        Assert.Empty(Achievements.CheckNew(s));
    }

    [Fact]
    public void The_item_list_has_everything_and_a_search_narrows_it()
    {
        var all = Creative.Items(0, "");
        Assert.True(all.Count > 200);
        Assert.Contains(all, d => d.Id == "diamond");
        var wood = Creative.Items(0, "wood");
        Assert.NotEmpty(wood);
        Assert.All(wood, d => Assert.True(d.Name.Contains("wood", StringComparison.OrdinalIgnoreCase) || d.Id.Contains("wood")));
        Assert.All(Creative.Items(6, ""), d => Assert.Equal(ItemKind.Clothing, d.Kind));
    }

    [Fact]
    public void Giving_a_thing_fills_a_stack_and_clothes_go_to_the_wardrobe()
    {
        var s = Make();
        Assert.Equal(Inventory.MaxStack, Creative.Give(s, ItemDb.Get("diamond"), one: false));
        Assert.Equal(1, Creative.Give(s, ItemDb.Get("ruby"), one: true));
        Assert.Equal(1, Creative.Give(s, ItemDb.Get("star_hat"), one: false));
        Assert.Contains("star_hat", s.OwnedClothes);
        Assert.True(Creative.AllClothes(s) > 20);
        Assert.Equal(ClothingDb.All.Count, s.OwnedClothes.Count);
    }

    [Fact]
    public void The_cheats_and_the_mode_are_saved()
    {
        var s = Make();
        s.Cheats.Speed = 4;
        s.Cheats.Fly = true;
        s.Cheats.StopClock = true;
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.True(back.IsCreative);
        Assert.True(back.Inventory.Endless);
        Assert.Equal(4, back.Cheats.Speed);
        Assert.True(back.Cheats.Fly);
        Assert.True(back.Cheats.StopClock);
    }

    [Fact]
    public void A_survival_world_is_untouched()
    {
        var s = GameState.NewGame(5);
        Assert.False(s.IsCreative);
        Assert.False(s.Inventory.Endless);
        Assert.Equal(500, s.Gold);
        Assert.False(s.HasIngredients(RecipeDb.All.First(x => x.Output == "chest")));
    }
}
