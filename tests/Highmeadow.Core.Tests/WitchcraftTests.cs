using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class WitchcraftTests
{
    /// <summary>The middle of the farm, cleared to bare grass for <paramref name="reach"/> tiles round.</summary>
    static (int X, int Y) FindClearSquare(GameState s, int reach = 1)
    {
        var w = s.World;
        bool Free(int x, int y)
        {
            for (int dy = -reach - 1; dy <= reach + 1; dy++)
                for (int dx = -reach - 1; dx <= reach + 1; dx++)
                    if (!w.InBounds(x + dx, y + dy) || w.BuildingAt(x + dx, y + dy) != null || w.GroundAt(x + dx, y + dy) == Ground.Water) return false;
            return true;
        }
        var (x, y) = Enumerable.Range(w.Farm.Y, w.Farm.H).SelectMany(yy => Enumerable.Range(w.Farm.X, w.Farm.W).Select(xx => (xx, yy)))
            .First(p => Free(p.xx, p.yy));
        for (int dy = -reach; dy <= reach; dy++)
            for (int dx = -reach; dx <= reach; dx++)
            {
                w.SetGround(x + dx, y + dy, Ground.Grass);
                w.ObjectAt(x + dx, y + dy) = default;
                w.Crops[w.Idx(x + dx, y + dy)] = null;
                w.Watered[w.Idx(x + dx, y + dy)] = false;
            }
        return (x, y);
    }

    static void Hold(GameState s, string id, int count = 1)
    {
        s.Inventory.Add(id, count);
        for (int i = 0; i < Inventory.Size; i++)
            if (s.Inventory.Slots[i]?.Id == id)
            {
                s.Inventory.Selected = i;
                return;
            }
        throw new InvalidOperationException($"{id} not in bag");
    }

    [Fact]
    public void Every_magic_thing_is_an_item_and_the_potions_and_tools_work_from_the_hotbar()
    {
        foreach (var id in Witchcraft.Tools.Concat(Witchcraft.Decor).Append(Witchcraft.Cauldron))
            Assert.True(ItemDb.Exists(id), id);
        foreach (var p in Witchcraft.Potions)
        {
            Assert.True(ItemDb.Exists(p.Id), p.Id);
            Assert.True(ItemDb.Get(p.Id).IsPotion);
            Assert.True(p.Instant != null || (p.Minutes > 0 && p.Boosts.Length > 0), p.Id);
        }
        Assert.All(Witchcraft.Tools, id => Assert.NotEqual(Enchant.None, ItemDb.Get(id).Enchant));
    }

    [Fact]
    public void A_potion_boosts_for_its_hours_then_wears_off()
    {
        var s = GameState.NewGame(7);
        float before = s.Bonus(Boost.MoveSpeed);
        Hold(s, "swift_draught");
        var ev = new List<GameEvent>();

        s.UseSelected(s.World.Farm.X + 2, s.World.Farm.Y + 2, ev);

        Assert.Equal(0, s.Inventory.Count("swift_draught"));
        Assert.Equal(before + 0.4f, s.Bonus(Boost.MoveSpeed), 3);
        Assert.Equal(180, s.BrewLeft("swift_draught"));
        s.Clock.Minutes += 179;
        Assert.Equal(before + 0.4f, s.Bonus(Boost.MoveSpeed), 3);
        s.Clock.Minutes += 1;
        Assert.Equal(before, s.Bonus(Boost.MoveSpeed), 3);
        Assert.Equal(0, s.BrewLeft("swift_draught"));
        s.PruneBrews();
        Assert.Empty(s.Brews);
    }

    [Fact]
    public void A_second_bottle_starts_the_clock_again_rather_than_stacking()
    {
        var s = GameState.NewGame(7);
        Hold(s, "luck_brew", 2);
        var ev = new List<GameEvent>();
        s.UseSelected(s.World.Farm.X, s.World.Farm.Y, ev);
        s.Clock.Minutes += 60;
        s.UseSelected(s.World.Farm.X, s.World.Farm.Y, ev);

        Assert.Equal(0.3f, s.BrewBonus(Boost.LootLuck), 3);
        Assert.Equal(720, s.BrewLeft("luck_brew"));
    }

    [Fact]
    public void Brews_are_kept_in_the_save()
    {
        var s = GameState.NewGame(7);
        Hold(s, "giant_brew");
        s.UseSelected(s.World.Farm.X, s.World.Farm.Y, new List<GameEvent>());

        var back = SaveSystem.FromData(SaveSystem.ToData(s));

        Assert.Equal(s.BrewLeft("giant_brew"), back.BrewLeft("giant_brew"));
        Assert.Equal(2f, back.BrewBonus(Boost.MeleeDamage), 3);
    }

    [Fact]
    public void The_growth_elixir_grows_the_crops_round_about_and_nothing_further()
    {
        var s = GameState.NewGame(7);
        var w = s.World;
        var (x, y) = FindClearSquare(s, 4);
        foreach (var (cx, cy) in new[] { (x, y), (x + 3, y), (x + 4, y) })
        {
            w.SetGround(cx, cy, Ground.Tilled);
            Hold(s, "radish_seeds");
            s.UseSelected(cx, cy, new List<GameEvent>());
            Assert.NotNull(w.CropAt(cx, cy));
        }
        Hold(s, "growth_elixir");

        s.UseSelected(x, y, new List<GameEvent>());

        Assert.Equal(1, w.CropAt(x, y)!.Stage);
        Assert.Equal(1, w.CropAt(x + 3, y)!.Stage);
        Assert.Equal(0, w.CropAt(x + 4, y)!.Stage);
        Assert.Equal(0, s.Inventory.Count("growth_elixir"));
    }

    [Fact]
    public void Rain_in_a_bottle_waters_the_dry_soil_round_about()
    {
        var s = GameState.NewGame(7);
        var w = s.World;
        var (x, y) = FindClearSquare(s, 1);
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                w.SetGround(x + dx, y + dy, Ground.Tilled);
        Hold(s, "rain_bottle");

        s.UseSelected(x, y, new List<GameEvent>());

        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                Assert.True(w.IsWatered(x + dx, y + dy));
        Assert.Equal(0, s.Inventory.Count("rain_bottle"));
    }

    [Fact]
    public void A_healing_draught_mends_every_heart_but_is_kept_when_not_hurt()
    {
        var s = GameState.NewGame(7);
        Hold(s, "heal_draught");
        s.UseSelected(0, 0, new List<GameEvent>());
        Assert.Equal(1, s.Inventory.Count("heal_draught"));

        s.Health = 10;
        s.UseSelected(0, 0, new List<GameEvent>());
        Assert.Equal(s.MaxHealth, s.Health);
        Assert.Equal(0, s.Inventory.Count("heal_draught"));
    }

    [Fact]
    public void The_moonsilver_hoe_leaves_its_patch_watered_and_never_tires()
    {
        var s = GameState.NewGame(7);
        var (x, y) = FindClearSquare(s, 1);
        Hold(s, "moon_hoe");
        float energy = s.Energy;

        s.UseSelected(x, y, new List<GameEvent>());

        Assert.Equal(Ground.Tilled, s.World.GroundAt(x, y));
        Assert.True(s.World.IsWatered(x, y));
        Assert.Equal(energy, s.Energy);
    }

    [Fact]
    public void The_rain_can_waters_the_square_of_nine_and_never_runs_dry()
    {
        var s = GameState.NewGame(7);
        var w = s.World;
        var (x, y) = FindClearSquare(s, 1);
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                w.SetGround(x + dx, y + dy, Ground.Tilled);
        Hold(s, "rain_can");
        int water = s.Water;

        s.UseSelected(x, y, new List<GameEvent>());

        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                Assert.True(w.IsWatered(x + dx, y + dy));
        Assert.Equal(water, s.Water);
    }

    [Fact]
    public void The_thunder_axe_fells_a_tree_in_one_blow_and_the_star_pickaxe_a_boulder()
    {
        var s = GameState.NewGame(7);
        var w = s.World;
        var (x, y) = FindClearSquare(s, 0);
        w.ObjectAt(x, y) = WorldObject.Of(ObjType.Pine, 0, 6);
        Hold(s, "thunder_axe");
        s.UseSelected(x, y, new List<GameEvent>());
        Assert.Equal(ObjType.Stump, w.ObjectAt(x, y).Type);

        w.ObjectAt(x, y) = WorldObject.Of(ObjType.Boulder, 0, 30);
        Hold(s, "star_pick");
        s.UseSelected(x, y, new List<GameEvent>());
        Assert.NotEqual(ObjType.Boulder, w.ObjectAt(x, y).Type);
    }

    [Fact]
    public void The_wind_scythe_cuts_wide()
    {
        var s = GameState.NewGame(7);
        var w = s.World;
        var (x, y) = FindClearSquare(s, 3);
        foreach (var (dx, dy) in new[] { (0, 0), (3, 0), (-3, 3), (2, -3) })
            w.ObjectAt(x + dx, y + dy) = WorldObject.Of(ObjType.Weed);
        Hold(s, "wind_scythe");

        s.UseSelected(x, y, new List<GameEvent>());

        foreach (var (dx, dy) in new[] { (0, 0), (3, 0), (-3, 3), (2, -3) })
            Assert.True(w.ObjectAt(x + dx, y + dy).IsEmpty, $"weed left at {dx},{dy}");
    }

    [Fact]
    public void The_cauldron_brews_the_potions_from_things_that_exist()
    {
        Assert.Equal(Station.Cauldron, RecipeDb.StationFor(Witchcraft.Cauldron));
        Assert.Contains(RecipeDb.All, r => r.Output == Witchcraft.Cauldron && r.Station != Station.Cauldron);
        foreach (var p in Witchcraft.Potions)
            Assert.Contains(RecipeDb.All, r => r.Output == p.Id && r.Station == Station.Cauldron);
        foreach (var r in RecipeDb.All.Where(r => r.Station == Station.Cauldron))
            Assert.All(r.Needs, n => Assert.True(n.IsTag ? ItemDb.All.Any(n.Matches) : ItemDb.Exists(n.Item), $"{r.Output} needs {n.Item}"));
    }

    [Fact]
    public void Each_witch_sells_a_cauldron_a_tool_potions_and_ornaments_of_her_own()
    {
        var wares = Enumerable.Range(0, 12).Select(i => Witchcraft.Wares(41, 100 + i * 200, rank: 2)).ToList();
        foreach (var list in wares)
        {
            Assert.Equal(list.Count, list.Distinct().Count());
            Assert.Contains(Witchcraft.Cauldron, list);
            Assert.Equal(2, list.Count(Witchcraft.Tools.Contains));
            Assert.Equal(3, list.Count(id => Witchcraft.Potion(id) != null));
        }
        Assert.True(wares.Select(l => string.Join(",", l.OrderBy(x => x))).Distinct().Count() >= 8);
        Assert.Equal(wares[2], Witchcraft.Wares(41, 500, rank: 2));
        // At first: the cauldron, a tool and a potion.
        for (int i = 0; i < 12; i++)
        {
            var few = Witchcraft.Wares(41, 100 + i * 200);
            Assert.Equal(Witchcraft.SmallWares, few.Count);
            Assert.All(few, id => Assert.Contains(id, wares[i]));
        }
    }
}
