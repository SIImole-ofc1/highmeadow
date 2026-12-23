using System.Text.Json;
using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>The variety update: regional villages, better farm tools, new crops, food, sweets and clothes.</summary>
public class VarietyTests
{
    static void Select(GameState s, string id)
    {
        if (s.Inventory.Count(id) == 0) s.Inventory.Add(id, 1);
        for (int i = 0; i < Inventory.Size; i++)
            if (s.Inventory.Slots[i]?.Id == id)
            {
                s.Inventory.Selected = i;
                return;
            }
        throw new InvalidOperationException($"{id} not in bag");
    }

    /// <summary>A row of three clear grass tiles on the farm, left to right.</summary>
    static (int X, int Y) GrassRow(GameState s)
    {
        var w = s.World;
        for (int y = w.Farm.Y; y < w.Farm.Y + w.Farm.H; y++)
            for (int x = w.Farm.X; x < w.Farm.X + w.Farm.W - 3; x++)
                if (Enumerable.Range(0, 3).All(i => w.GroundAt(x + i, y) == Ground.Grass && w.IsClear(x + i, y) && w.Layout.Owns(x + i, y)))
                    return (x, y);
        throw new InvalidOperationException("no row of clear grass on the farm");
    }

    // ───────────────────────── Villages ─────────────────────────

    [Theory]
    [InlineData(11)]
    [InlineData(1234)]
    [InlineData(4002)]
    public void Every_village_keeps_to_one_region_and_its_houses_share_the_look(int seed)
    {
        var w = GameState.NewGame(seed).Outdoors;
        Assert.NotEmpty(w.Layout.Villages);
        foreach (var v in w.Layout.Villages)
        {
            Assert.InRange(v.Region, 0, HouseStyles.Regions.Length - 1);
            Assert.NotNull(HouseStyles.Describe(v));
            foreach (int id in v.Houses)
                if (w.BuildingById(id) is { Kind: BuildingKind.VillagerHouse } b)
                    Assert.Equal(v.Region, HouseStyles.RegionOf(b.Style));
        }
    }

    [Theory]
    [InlineData(11)]
    [InlineData(1234)]
    [InlineData(4002)]
    public void Next_door_villages_are_from_different_regions_and_names_are_not_repeated(int seed)
    {
        var villages = GameState.NewGame(seed).Outdoors.Layout.Villages.OrderBy(v => v.X).ToList();
        for (int i = 1; i < villages.Count; i++) Assert.NotEqual(villages[i - 1].Region, villages[i].Region);
        Assert.Equal(villages.Count, villages.Select(v => v.Name).Distinct().Count());
    }

    [Fact]
    public void The_same_seed_always_gives_the_same_villages()
    {
        var a = GameState.NewGame(31).Outdoors;
        var b = GameState.NewGame(31).Outdoors;
        Assert.Equal(
            a.Layout.Villages.Select(v => (v.Name, v.Region)),
            b.Layout.Villages.Select(v => (v.Name, v.Region)));
        Assert.Equal(a.Buildings.Select(x => x.Style), b.Buildings.Select(x => x.Style));
    }

    [Fact]
    public void Villages_in_a_world_from_before_regions_get_one_and_keep_their_names()
    {
        var s = GameState.NewGame(77);
        var data = JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(SaveSystem.ToData(s)))!;
        var outdoors = data.Outdoors;
        var names = outdoors.Layout!.Villages.Select(v => v.Name).ToList();
        foreach (var v in outdoors.Layout.Villages) v.Region = -1;
        foreach (var b in outdoors.Buildings.Where(b => b.Kind == BuildingKind.VillagerHouse)) b.Style = 1;

        var back = SaveSystem.FromData(data);

        var villages = back.Outdoors.Layout.Villages;
        Assert.Equal(names, villages.Select(v => v.Name));
        Assert.All(villages, v => Assert.InRange(v.Region, 0, HouseStyles.Regions.Length - 1));
        foreach (var v in villages)
            foreach (int id in v.Houses)
                if (back.Outdoors.BuildingById(id) is { Kind: BuildingKind.VillagerHouse } b)
                    Assert.Equal(v.Region, HouseStyles.RegionOf(b.Style));
    }

    [Fact]
    public void Villages_in_newly_explored_valley_are_regional_too()
    {
        var s = GameState.NewGame(4002);
        var w = s.Outdoors;
        int before = w.Layout.Villages.Count;
        for (int i = 0; i < 6; i++) s.GrowValleyNear(w.Width - 10);
        Assert.True(w.Layout.Villages.Count > before);
        Assert.All(w.Layout.Villages, v => Assert.True(v.Region >= 0, $"{v.Name} has no region"));
    }

    // ───────────────────────── Tools ─────────────────────────

    [Theory]
    [InlineData("hoe")]
    [InlineData("copper_hoe")]
    [InlineData("iron_hoe")]
    [InlineData("gold_hoe")]
    [InlineData("diamond_hoe")]
    [InlineData("mithril_hoe")]
    [InlineData("moon_hoe")]
    public void Every_hoe_tills_exactly_one_patch_at_a_stroke(string hoe)
    {
        for (int facing = 0; facing < 4; facing++)
        {
            var s = GameState.NewGame(1234);
            var (x, y) = GrassRow(s);
            Select(s, hoe);
            s.Facing = facing;
            int before = s.World.Ground.Count(g => g == Ground.Tilled);

            Assert.True(s.UseSelected(x, y, new List<GameEvent>()));

            Assert.Equal(Ground.Tilled, s.World.GroundAt(x, y));
            Assert.Equal(before + 1, s.World.Ground.Count(g => g == Ground.Tilled));
            Assert.Equal(100 - GameState.HoeEnergy(ItemDb.Get(hoe)), s.Energy, 3);
        }
    }

    [Fact]
    public void A_better_hoe_is_quicker_and_lighter()
    {
        var hoes = new[] { "hoe", "copper_hoe", "iron_hoe", "gold_hoe", "diamond_hoe", "mithril_hoe" }.Select(ItemDb.Get).ToList();
        Assert.Equal(GameState.ToolEnergy, GameState.HoeEnergy(hoes[0]));
        for (int i = 1; i < hoes.Count; i++)
        {
            Assert.True(GameState.HoeEnergy(hoes[i]) < GameState.HoeEnergy(hoes[i - 1]) && GameState.HoeEnergy(hoes[i]) > 0);
            Assert.True(GameState.HoeSpeed(hoes[i]) > GameState.HoeSpeed(hoes[i - 1]));
        }
    }

    [Fact]
    public void A_plain_hoe_still_tills_one_patch()
    {
        var s = GameState.NewGame(1234);
        var (x, y) = GrassRow(s);
        Select(s, "hoe");
        s.Facing = 3;
        s.UseSelected(x, y, new List<GameEvent>());
        Assert.Equal(Ground.Tilled, s.World.GroundAt(x, y));
        Assert.Equal(Ground.Grass, s.World.GroundAt(x + 1, y));
    }

    [Fact]
    public void A_copper_can_waters_two_patches_in_a_row()
    {
        var s = GameState.NewGame(1234);
        s.Weather = Weather.Sunny;
        var (x, y) = GrassRow(s);
        for (int i = 0; i < 3; i++) s.World.SetGround(x + i, y, Ground.Tilled);
        Select(s, "copper_can");
        s.Facing = 3;
        s.Water = 10;

        s.UseSelected(x, y, new List<GameEvent>());

        Assert.True(s.World.Watered[s.World.Idx(x, y)]);
        Assert.True(s.World.Watered[s.World.Idx(x + 1, y)]);
        Assert.False(s.World.Watered[s.World.Idx(x + 2, y)]);
        Assert.Equal(8, s.Water);
    }

    [Fact]
    public void An_iron_scythe_sweeps_the_weeds_all_round_the_target()
    {
        var s = GameState.NewGame(1234);
        var (x, y) = GrassRow(s);
        y = Math.Max(y, s.World.Farm.Y + 1);
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = 0; dx <= 2; dx++)
                s.World.ObjectAt(x + dx, y + dy) = WorldObject.Of(ObjType.Weed);
        Select(s, "iron_scythe");

        s.UseSelected(x + 1, y, new List<GameEvent>());

        for (int dy = -1; dy <= 1; dy++)
            for (int dx = 0; dx <= 2; dx++)
                Assert.True(s.World.ObjectAt(x + dx, y + dy).IsEmpty);
    }

    [Fact]
    public void New_tools_are_better_tiers_of_the_old_ones()
    {
        Assert.Equal((ToolType.Hoe, 1), (ItemDb.Get("copper_hoe").Tool, ItemDb.Get("copper_hoe").Tier));
        Assert.Equal((ToolType.Hoe, 2), (ItemDb.Get("iron_hoe").Tool, ItemDb.Get("iron_hoe").Tier));
        Assert.Equal((ToolType.WateringCan, 2), (ItemDb.Get("iron_can").Tool, ItemDb.Get("iron_can").Tier));
        Assert.Equal((ToolType.Scythe, 2), (ItemDb.Get("iron_scythe").Tool, ItemDb.Get("iron_scythe").Tier));
        Assert.Equal(3, ItemDb.Get("gold_axe").Tier);
        Assert.Equal(3, ItemDb.Get("gold_pickaxe").Tier);
    }

    // ───────────────────────── Crops, food and clothes ─────────────────────────

    [Fact]
    public void The_new_crops_exist_with_seeds()
    {
        foreach (var id in new[] { "strawberry", "tomato", "sugar_cane", "wheat", "beet" })
        {
            var crop = CropDb.Get(id);
            Assert.True(ItemDb.Exists(crop.SeedId));
            Assert.True(ItemDb.Exists(crop.Id));
        }
    }

    [Fact]
    public void Every_recipe_needs_real_things_and_every_new_dish_can_be_made()
    {
        foreach (var r in RecipeDb.All)
            foreach (var n in r.Needs)
                Assert.True(n.IsTag || ItemDb.Exists(n.Item), $"{r.Output} needs unknown {n.Item}");
        foreach (var id in new[]
                 {
                     "sugar", "flour", "bread", "tomato_soup", "beet_soup", "dumplings", "pancakes", "garden_salad", "porridge", "fisher_pie",
                     "sugar_candy", "toffee", "cookies", "honey_cake", "strawberry_jam", "strawberry_cake", "pumpkin_pie",
                     "candied_hazelnuts", "snow_cream", "syrup_waffle", "berry_strudel", "sweet_bun", "panna_cotta",
                     "copper_hoe", "iron_hoe", "copper_can", "iron_can", "iron_scythe", "gold_axe", "gold_pickaxe", "gold_sword",
                 })
            Assert.Contains(RecipeDb.All, r => r.Output == id);
    }

    [Fact]
    public void Goat_milk_counts_as_milk_in_recipes()
    {
        var need = new Need("#milk", 1);
        Assert.True(need.Matches(ItemDb.Get("milk")));
        Assert.True(need.Matches(ItemDb.Get("goat_milk")));
        Assert.False(need.Matches(ItemDb.Get("honey")));
    }

    [Fact]
    public void Sweets_and_dishes_are_food()
    {
        foreach (var id in new[] { "bread", "cookies", "strawberry_cake", "snow_cream", "panna_cotta" })
            Assert.True(ItemDb.Get(id).Energy > 0, $"{id} should be edible");
    }

    [Fact]
    public void Clothing_ids_are_unique_and_every_slot_has_starters()
    {
        Assert.Equal(ClothingDb.All.Count, ClothingDb.All.Select(c => c.Id).Distinct().Count());
        foreach (var slot in Enum.GetValues<ClothingSlot>().Where(sl => sl != ClothingSlot.Cloak))
            Assert.NotEmpty(ClothingDb.Starters(slot));
        Assert.Contains(ClothingDb.All, c => c.Style == ClothingDb.Headscarf);
        Assert.Contains(ClothingDb.All, c => c.Style == ClothingDb.LongSkirt);
        Assert.Contains(ClothingDb.All, c => c.Style == ClothingDb.Embroidered);
    }
}
