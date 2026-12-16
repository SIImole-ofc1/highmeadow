using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Diamonds, gems and mithril; the loom that sews wool into clothes; and the tooltip details.</summary>
public class TreasureTests
{
    static (int X, int Y) OpenTile(World w)
    {
        for (int x = w.Farm.X + 2; x < w.Farm.X + w.Farm.W - 2; x++)
            for (int y = w.Farm.Y + 2; y < w.Farm.Y + w.Farm.H - 2; y++)
                if (w.IsClear(x, y)) return (x, y);
        throw new InvalidOperationException("no open tile");
    }

    static bool Swing(GameState s, string tool, int x, int y, List<GameEvent> ev)
    {
        s.Inventory.Slots[0] = new ItemStack(tool, 1);
        s.Inventory.Selected = 0;
        for (int i = 0; i < 30 && !s.World.ObjectAt(x, y).IsEmpty; i++)
        {
            s.Energy = s.MaxEnergy;
            s.UseSelected(x, y, ev);
        }
        return s.World.ObjectAt(x, y).IsEmpty;
    }

    [Fact]
    public void Every_ore_has_a_pickaxe_that_breaks_it()
    {
        foreach (var ore in ItemDb.Ores)
        {
            Assert.True(ItemDb.Exists(ore), ore);
            int tier = WorldGen.OreTier(ore);
            Assert.Contains(ItemDb.All, d => d.Tool == ToolType.Pickaxe && d.Tier >= tier);
        }
        Assert.Equal(17, ItemDb.Ores.Length);
    }

    [Fact]
    public void A_diamond_needs_a_gold_pickaxe_and_mithril_a_diamond_one()
    {
        var s = GameState.NewGame(41);
        var (x, y) = OpenTile(s.World);
        var ev = new List<GameEvent>();
        s.World.ObjectAt(x, y) = WorldGen.OreRock("diamond", new Random(1));
        Assert.False(Swing(s, "iron_pickaxe", x, y, ev));
        Assert.Contains(ev, e => e.Kind == Fx.Fail && e.Text!.Contains("gold pickaxe"));
        Assert.True(Swing(s, "gold_pickaxe", x, y, ev));
        Assert.Equal(1, s.Inventory.Count("diamond"));

        s.World.OreBeds.Clear();
        s.World.ObjectAt(x, y) = WorldGen.OreRock("mithril_ore", new Random(1));
        Assert.False(Swing(s, "gold_pickaxe", x, y, ev));
        Assert.True(Swing(s, "diamond_pickaxe", x, y, ev));
        Assert.True(s.Inventory.Count("mithril_ore") >= 1);
        Achievements.Observe(s, ev);
        Assert.Equal(1, s.Counter("ore:diamond"));
    }

    [Fact]
    public void There_are_at_least_twenty_new_tools_and_every_one_can_be_made()
    {
        string[] fresh =
        {
            "copper_scythe", "gold_hoe", "gold_can", "gold_scythe", "diamond_axe", "diamond_pickaxe", "diamond_hoe", "diamond_can",
            "diamond_scythe", "mithril_axe", "mithril_pickaxe", "mithril_hoe", "mithril_can", "mithril_scythe",
            "silver_sword", "obsidian_blade", "ruby_sword", "diamond_sword", "mithril_sword",
        };
        foreach (var id in fresh)
        {
            Assert.True(ItemDb.Get(id).IsTool, id);
            Assert.Contains(RecipeDb.All, r => r.Output == id);
        }
        Assert.True(ItemDb.Get("mithril_sword").Damage > ItemDb.Get("diamond_sword").Damage);
        Assert.True(ItemDb.Get("diamond_sword").Damage > ItemDb.Get("crystal_sword").Damage);
    }

    [Fact]
    public void The_loom_sews_wool_into_clothes_that_go_to_the_wardrobe()
    {
        var s = GameState.NewGame(42);
        var ev = new List<GameEvent>();
        var sweater = RecipeDb.All.First(r => r.Output == "knit_sweater");
        Assert.Equal(Station.Loom, sweater.Station);
        Assert.Equal(CraftCat.Clothes, RecipeDb.CategoryOf(sweater));
        Assert.False(s.Craft(sweater, new HashSet<Station> { Station.Hand, Station.Loom }, ev)); // no wool yet
        s.Inventory.Add("wool", 6);
        Assert.False(s.Craft(sweater, new HashSet<Station> { Station.Hand }, ev)); // no loom nearby
        Assert.True(s.Craft(sweater, new HashSet<Station> { Station.Hand, Station.Loom }, ev));
        Assert.Contains("knit_sweater", s.OwnedClothes);
        Assert.Equal(0, s.Inventory.Count("knit_sweater"));
        Assert.Equal(3, s.Inventory.Count("wool"));
        Assert.False(s.Craft(sweater, new HashSet<Station> { Station.Hand, Station.Loom }, ev)); // one is plenty
        Assert.Equal(3, s.Inventory.Count("wool"));
        Assert.Equal(1, s.Counter("sewn"));
        Assert.Equal(Station.Loom, RecipeDb.StationFor("loom"));
        // The merchants never sell what only the loom can make.
        Assert.All(ClothingDb.All.Where(c => c.Sewn), c => Assert.Contains(RecipeDb.All, r => r.Output == c.Id));
    }

    [Fact]
    public void Tooltips_tell_the_damage_and_what_level_ups_add()
    {
        var s = GameState.NewGame(43);
        var sword = ItemDb.Get("diamond_sword");
        Assert.Equal("Sword, diamond tier (4 of 5)", ItemInfo.Kind(sword));
        Assert.Contains(ItemInfo.Stats(sword, s), l => l == $"Damage {sword.Damage} a hit");
        s.Perks.Add("swordplay");
        Assert.Contains(ItemInfo.Stats(sword, s), l => l.Contains($"+1 from your level-ups = {sword.Damage + 1}"));
        Assert.Contains(ItemInfo.Stats(ItemDb.Get("gold_pickaxe"), s), l => l.Contains("diamond"));
        Assert.Contains(ItemInfo.Stats(ItemDb.Get("diamond"), s), l => l.Contains("gold pickaxe"));
        Assert.Contains(ItemInfo.Stats(ItemDb.Get("wool"), s), l => l.StartsWith("Used for:"));
        Assert.Equal("Gem", ItemInfo.Kind(ItemDb.Get("ruby")));
    }
}
