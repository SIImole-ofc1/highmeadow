using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Hunting the wild animals, cooking the meat, and sorting the Craft tab.</summary>
public class HuntTests
{
    static readonly string[] Meats = { "venison", "boar_meat", "rabbit_meat", "duck_meat", "game_meat" };

    [Fact]
    public void Every_animal_gives_its_own_meat_and_a_little_experience()
    {
        var s = GameState.NewGame(41);
        var ev = new List<GameEvent>();
        foreach (var (animal, meat) in new[] { ("rabbit", "rabbit_meat"), ("deer", "venison"), ("boar", "boar_meat"), ("duck", "duck_meat"), ("squirrel", "game_meat"), ("sparrow", "game_meat") })
        {
            int had = s.Inventory.Count(meat), xp = s.Xp + s.Level * 1000;
            Assert.Equal(meat, s.Hunted(animal, ev));
            Assert.True(s.Inventory.Count(meat) > had, animal);
            Assert.True(s.Xp + s.Level * 1000 > xp, animal);
        }
        Assert.Equal(6, s.Counter(Achievements.Hunted));
        Assert.Equal(1, s.Counter("hunted:boar"));
    }

    [Fact]
    public void Big_game_gives_more_meat_and_takes_more_blows()
    {
        var s = GameState.NewGame(42);
        var ev = new List<GameEvent>();
        for (int i = 0; i < 10; i++) s.Hunted("deer", ev);
        Assert.InRange(s.Inventory.Count("venison"), 20, 30);
        Assert.True(GameState.GameHealth("boar") > GameState.GameHealth("deer"));
        Assert.True(GameState.GameHealth("deer") > GameState.GameHealth("rabbit"));
        Assert.Equal(1, GameState.GameHealth("sparrow"));
    }

    [Fact]
    public void Raw_meat_is_sellable_but_must_be_cooked_to_eat()
    {
        foreach (var id in Meats)
        {
            var d = ItemDb.Get(id);
            Assert.Equal(ItemKind.Meat, d.Kind);
            Assert.True(d.Sellable);
            Assert.False(d.Edible);
            Assert.True(new Need("#meat", 1).Matches(d));
        }
        Assert.False(new Need("#meat", 1).Matches(ItemDb.Get("trout")));
        Assert.Equal("Any meat", new Need("#meat", 1).Name);
    }

    [Fact]
    public void Burgers_pizza_salami_steak_and_soups_can_all_be_cooked()
    {
        string[] dishes =
        {
            "burger", "pizza", "salami", "salami_pizza", "steak", "sandwich", "rabbit_stew", "hunters_stew", "roast_duck",
            "meat_pie", "goulash", "bacon_eggs", "jerky", "roast_meat", "cheese", "pumpkin_soup", "carrot_soup", "kale_soup",
            "leek_soup", "fish_soup", "fries", "blueberry_muffin",
        };
        foreach (var id in dishes)
        {
            var r = RecipeDb.All.Single(x => x.Output == id);
            Assert.Equal(Station.Campfire, r.Station);
            Assert.True(r.Def.Edible, id);
            Assert.Equal(ItemKind.Food, r.Def.Kind);
            Assert.All(r.Needs, n => Assert.True(n.IsTag || ItemDb.Exists(n.Item), $"{id} needs {n.Item}"));
        }
        // Every meat goes into something.
        foreach (var m in Meats)
            Assert.Contains(RecipeDb.All, r => r.Needs.Any(n => n.Item == m || n.Item == "#meat"));
    }

    [Fact]
    public void A_burger_cooks_from_hunted_meat_at_a_campfire()
    {
        var s = GameState.NewGame(43);
        var ev = new List<GameEvent>();
        s.Inventory.Add("boar_meat", 1);
        s.Inventory.Add("bread", 1);
        s.Inventory.Add("tomato", 1);
        var burger = RecipeDb.All.Single(r => r.Output == "burger");
        Assert.False(s.Craft(burger, new HashSet<Station> { Station.Workbench }, ev));
        Assert.True(s.Craft(burger, new HashSet<Station> { Station.Campfire }, ev));
        Assert.Equal(1, s.Inventory.Count("burger"));
        Assert.Equal(0, s.Inventory.Count("boar_meat"));
        Assert.True(ItemDb.Get("burger").Energy > ItemDb.Get("roast_meat").Energy);
    }

    [Fact]
    public void The_craft_tab_sorts_into_food_tools_magic_home_and_materials()
    {
        Assert.Equal(CraftCat.Food, Cat("burger"));
        Assert.Equal(CraftCat.Food, Cat("flour"));
        Assert.Equal(CraftCat.Food, Cat("sugar"));
        Assert.Equal(CraftCat.Tools, Cat("iron_axe"));
        Assert.Equal(CraftCat.Tools, Cat("gold_sword"));
        Assert.Equal(CraftCat.Magic, Cat("spark_wand"));
        Assert.Equal(CraftCat.Magic, Cat("mana_tonic"));
        Assert.Equal(CraftCat.Magic, Cat("waystone"));
        Assert.Equal(CraftCat.Materials, Cat("iron_bar"));
        Assert.Equal(CraftCat.Home, Cat("chair"));
        Assert.Equal(CraftCat.Home, Cat("torch"));
        Assert.Same(RecipeDb.Crafting, RecipeDb.Of(RecipeDb.Crafting, CraftCat.All));
        // Every recipe lands in exactly one sort, and none is left empty.
        int sum = Enum.GetValues<CraftCat>().Where(c => c != CraftCat.All).Sum(c => RecipeDb.Of(RecipeDb.Crafting, c).Count);
        Assert.Equal(RecipeDb.Crafting.Count, sum);
        Assert.All(Enum.GetValues<CraftCat>(), c => Assert.NotEmpty(RecipeDb.Of(RecipeDb.Crafting, c)));
    }

    static CraftCat Cat(string output) => RecipeDb.CategoryOf(RecipeDb.All.Single(r => r.Output == output));

    [Fact]
    public void Hunting_has_its_achievements()
    {
        Assert.Contains(Achievements.All, a => a.Id == "into_the_wild");
        Assert.Contains(Achievements.All, a => a.Id == "boar_hunter");
    }
}
