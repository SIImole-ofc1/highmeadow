using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>XP, levels, and the perks of the level-up tree.</summary>
public class SkillTests
{
    static (int X, int Y) ClearGrass(GameState s)
    {
        var w = s.World;
        for (int y = w.Farm.Y; y < w.Farm.Y + w.Farm.H; y++)
            for (int x = w.Farm.X + 1; x < w.Farm.X + w.Farm.W - 1; x++)
                if (w.GroundAt(x, y) == Ground.Grass && w.IsClear(x, y)
                    && w.GroundAt(x - 1, y) == Ground.Grass && w.GroundAt(x + 1, y) == Ground.Grass
                    && w.IsClear(x - 1, y) && w.IsClear(x + 1, y))
                    return (x, y);
        throw new InvalidOperationException("no clear grass on the farm");
    }

    static void Select(GameState s, string id)
    {
        if (s.Inventory.Count(id) == 0) s.Inventory.Add(id, 1);
        s.Inventory.Selected = Array.FindIndex(s.Inventory.Slots, st => st?.Id == id);
    }

    [Fact]
    public void A_new_farmer_starts_at_level_zero_with_nothing_learned()
    {
        var s = GameState.NewGame(5);
        Assert.Equal(0, s.Level);
        Assert.Equal(0, s.Xp);
        Assert.Equal(0, s.SkillPoints);
        Assert.Empty(s.Perks);
    }

    [Fact]
    public void Filling_the_bar_levels_up_and_gives_a_skill_point()
    {
        var s = GameState.NewGame(5);
        var ev = new List<GameEvent>();
        s.GainXp(Skills.XpToNext(0) - 1, 3, 4, ev);
        Assert.Equal(0, s.Level);
        Assert.Contains(ev, e => e.Kind == Fx.Xp && e.X == 3 && e.Y == 4);
        Assert.DoesNotContain(ev, e => e.Kind == Fx.LevelUp);

        s.GainXp(3, 0, 0, ev);
        Assert.Equal(1, s.Level);
        Assert.Equal(2, s.Xp);
        Assert.Equal(1, s.SkillPoints);
        Assert.Contains(ev, e => e.Kind == Fx.LevelUp && e.Amount == 1);
    }

    [Fact]
    public void A_big_reward_can_jump_several_levels_at_once()
    {
        var s = GameState.NewGame(5);
        var ev = new List<GameEvent>();
        s.GainXp(Skills.XpToNext(0) + Skills.XpToNext(1) + Skills.XpToNext(2) + 7, 0, 0, ev);
        Assert.Equal(3, s.Level);
        Assert.Equal(7, s.Xp);
        Assert.Equal(3, s.SkillPoints);
        Assert.Equal(3, ev.Count(e => e.Kind == Fx.LevelUp));
    }

    [Fact]
    public void Each_level_takes_a_little_more_xp_than_the_last()
    {
        for (int l = 0; l < 30; l++) Assert.True(Skills.XpToNext(l + 1) > Skills.XpToNext(l));
    }

    [Fact]
    public void The_tree_has_eleven_branches_of_four_paths_of_five_and_each_perk_needs_the_one_above()
    {
        Assert.Equal(11, Skills.Branches.Length);
        Assert.Equal(220, Skills.All.Count);
        Assert.Equal(220, Skills.All.Select(p => p.Id).Distinct().Count());
        Assert.Equal(220, Skills.All.Select(p => p.Name).Distinct().Count());
        for (int b = 0; b < 11; b++)
            for (int path = 0; path < Skills.Paths; path++)
                for (int t = 0; t < Skills.Tiers; t++)
                {
                    var p = Assert.Single(Skills.All, p => p.Branch == b && p.Path == path && p.Tier == t);
                    Assert.True(ItemDb.Exists(p.Icon), p.Icon);
                    Assert.False(string.IsNullOrWhiteSpace(p.Description), p.Id);
                    Assert.Same(p, Skills.At(b, path, t));
                    if (t == 0) Assert.Null(Skills.Before(p));
                    else Assert.Equal((b, path, t - 1), (Skills.Before(p)!.Branch, Skills.Before(p)!.Path, Skills.Before(p)!.Tier));
                }
    }

    [Fact]
    public void Perk_names_are_not_also_achievement_names()
    {
        foreach (var p in Skills.All)
        {
            Assert.Null(Achievements.Get(p.Id));
            Assert.DoesNotContain(Achievements.All, a => a.Name == p.Name);
        }
    }

    [Fact]
    public void Learning_spends_a_point_and_needs_the_perk_above()
    {
        var s = GameState.NewGame(5);
        Assert.False(s.Learn("swift_can"));    // no points yet
        s.SkillPoints = 2;
        Assert.False(s.Learn("deep_can"));     // Swift Can comes first
        Assert.Equal(2, s.SkillPoints);
        Assert.True(s.Learn("swift_can"));
        Assert.False(s.Learn("swift_can"));    // only once
        Assert.True(s.Learn("deep_can"));
        Assert.Equal(0, s.SkillPoints);
        Assert.True(s.Has("swift_can") && s.Has("deep_can"));
    }

    [Fact]
    public void Perks_that_raise_limits_raise_them_at_once()
    {
        var s = GameState.NewGame(5);
        int can = s.CanCapacity, energy = s.MaxEnergy, health = s.MaxHealth;
        s.SkillPoints = 4;
        s.Learn("swift_can");
        s.Learn("deep_can");
        s.Learn("stamina");
        s.Learn("tough");
        Assert.Equal(can * 2, s.CanCapacity);
        Assert.Equal(s.CanCapacity, s.Water);
        Assert.Equal(energy + 20, s.MaxEnergy);
        Assert.Equal(health + GameState.HeartHp, s.MaxHealth);
    }

    [Fact]
    public void Workbench_plans_must_be_learned_before_their_things_can_be_made()
    {
        var s = GameState.NewGame(5);
        var scarecrow = RecipeDb.All.First(r => r.Output == "scarecrow");
        var chest = RecipeDb.All.First(r => r.Output == "chest");
        Assert.False(s.Knows(scarecrow));
        Assert.True(s.Knows(chest));

        s.Inventory.Add("wood", 20);
        s.Inventory.Add("fiber", 20);
        var ev = new List<GameEvent>();
        var near = new HashSet<Station> { Station.Workbench, Station.Hand };
        Assert.False(s.Craft(scarecrow, near, ev));
        Assert.Contains(ev, e => e.Kind == Fx.Fail && e.Text!.Contains("Garden Plans"));

        s.SkillPoints = 1;
        s.Learn("garden_plans");
        Assert.True(s.Craft(scarecrow, near, ev));
        Assert.Equal(1, s.Inventory.Count("scarecrow"));
    }

    [Fact]
    public void Every_set_of_plans_names_a_real_recipe_and_perk()
    {
        foreach (var (item, perk) in Skills.PlansFor)
        {
            Assert.Contains(RecipeDb.All, r => r.Output == item);
            Assert.NotNull(Skills.Get(perk));
        }
    }

    [Fact]
    public void Felling_a_tree_earns_xp()
    {
        var s = GameState.NewGame(5);
        var ev = new List<GameEvent>();
        Select(s, "axe");
        var w = s.World;
        bool IsTree(int x, int y) => w.ObjectAt(x, y).Type is ObjType.Oak or ObjType.Pine or ObjType.Birch;
        var (tx, ty) = (from y in Enumerable.Range(0, w.Height)
                        from x in Enumerable.Range(w.MinX, w.Width)
                        where IsTree(x, y)
                        select (x, y)).First();
        s.MaxEnergy = 999;
        s.Energy = 999;
        for (int i = 0; i < 40 && IsTree(tx, ty); i++) s.UseSelected(tx, ty, ev);
        Assert.False(IsTree(tx, ty));
        Assert.Contains(ev, e => e.Kind == Fx.Xp && e.Amount == 5);
    }

    [Fact]
    public void Swift_can_waters_without_tiring()
    {
        var s = GameState.NewGame(5);
        var (x, y) = ClearGrass(s);
        s.World.SetGround(x, y, Ground.Tilled);
        Select(s, "watering_can");
        s.Water = s.CanCapacity;
        s.SkillPoints = 1;
        s.Learn("swift_can");
        float before = s.Energy;
        s.UseSelected(x, y, new List<GameEvent>());
        Assert.True(s.World.Watered[s.World.Idx(x, y)]);
        Assert.Equal(before, s.Energy);
    }

    [Theory]
    [InlineData(3, true)]   // facing right: the soil above and below gets water too
    [InlineData(0, false)]  // facing down: the soil left and right
    public void Wide_can_waters_either_side_across_the_way_the_farmer_faces(int facing, bool vertical)
    {
        var s = GameState.NewGame(5);
        var (x, y) = ClearGrass(s);
        var w = s.World;
        foreach (var (dx, dy) in new[] { (0, 0), (-1, 0), (1, 0), (0, -1), (0, 1) })
        {
            w.ObjectAt(x + dx, y + dy) = default;
            w.SetGround(x + dx, y + dy, Ground.Tilled);
        }
        Select(s, "watering_can");
        s.Water = s.CanCapacity;
        s.SkillPoints = 3;
        s.Learn("swift_can");
        s.Learn("deep_can");
        s.Learn("wide_can");
        s.Facing = facing;
        int water = s.Water;
        s.UseSelected(x, y, new List<GameEvent>());
        bool Wet(int dx, int dy) => w.Watered[w.Idx(x + dx, y + dy)];
        Assert.True(Wet(0, 0));
        Assert.Equal(vertical, Wet(0, -1) && Wet(0, 1));
        Assert.Equal(!vertical, Wet(-1, 0) && Wet(1, 0));
        Assert.Equal(water - 3, s.Water);
    }

    [Fact]
    public void A_rain_barrel_fills_the_watering_can()
    {
        var s = GameState.NewGame(5);
        var (x, y) = ClearGrass(s);
        Assert.False(s.CanRefillAt(x, y));
        s.World.ObjectAt(x, y) = WorldObject.Placed("rain_barrel");
        Assert.True(s.CanRefillAt(x, y));
    }

    [Fact]
    public void A_bee_house_makes_honey_after_a_few_nights_but_not_in_winter()
    {
        var s = GameState.NewGame(5);
        var (x, y) = ClearGrass(s);
        s.World.ObjectAt(x, y) = WorldObject.Placed("bee_house");
        var ev = new List<GameEvent>();
        s.Interact(x, y, ev);
        Assert.Equal(0, s.Inventory.Count("honey"));
        Assert.Contains(ev, e => e.Kind == Fx.Message && e.Text!.Contains("busy"));

        for (int i = 0; i < GameState.HoneyDays; i++) DayCycle.EndDay(s, passedOut: false);
        Assert.Equal(GameState.HoneyDays, s.Outdoors.ObjectAt(x, y).Variant);
        s.Interact(x, y, ev);
        Assert.Equal(1, s.Inventory.Count("honey"));
        Assert.Equal(0, s.Outdoors.ObjectAt(x, y).Variant);

        var winter = GameState.NewGame(5, rules: new WorldRules { StartSeason = Season.Winter });
        var (wx, wy) = ClearGrass(winter);
        winter.World.ObjectAt(wx, wy) = WorldObject.Placed("bee_house");
        DayCycle.EndDay(winter, passedOut: false);
        Assert.Equal(0, winter.Outdoors.ObjectAt(wx, wy).Variant);
    }

    [Fact]
    public void Levels_points_and_perks_are_saved()
    {
        var s = GameState.NewGame(5);
        s.GainXp(150, 0, 0, new List<GameEvent>());
        s.Learn("woodcutter");
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.Equal(s.Level, back.Level);
        Assert.Equal(s.Xp, back.Xp);
        Assert.Equal(s.SkillPoints, back.SkillPoints);
        Assert.True(back.Has("woodcutter"));
    }
}
