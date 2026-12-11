using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Magic (staves, mana, the spells and their perks) and the harder Hard mode.</summary>
public class MagicTests
{
    static GameState Hard() => GameState.NewGame(1234, rules: new WorldRules { Difficulty = Difficulty.Hard });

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

    /// <summary>A clear grass tile on the farm with its eight neighbours clear too.</summary>
    static (int X, int Y) OpenPatch(GameState s)
    {
        var w = s.World;
        for (int y = w.Farm.Y + 1; y < w.Farm.Y + w.Farm.H - 1; y++)
            for (int x = w.Farm.X + 1; x < w.Farm.X + w.Farm.W - 1; x++)
            {
                bool ok = true;
                for (int dy = -1; dy <= 1 && ok; dy++)
                    for (int dx = -1; dx <= 1 && ok; dx++)
                        ok = w.GroundAt(x + dx, y + dy) is Ground.Grass or Ground.Tilled && w.IsClear(x + dx, y + dy) && w.CropAt(x + dx, y + dy) == null;
                if (ok) return (x, y);
            }
        throw new InvalidOperationException("no open patch on the farm");
    }

    // ───────────────────────── Staves and spells ─────────────────────────

    [Fact]
    public void Every_staff_casts_a_known_spell_and_can_be_made()
    {
        foreach (var id in new[] { "spark_wand", "frost_staff", "fire_staff", "mending_staff", "bloom_staff" })
        {
            var def = ItemDb.Get(id);
            Assert.True(def.IsStaff);
            Assert.Equal(ItemKind.Weapon, def.Kind);
            Assert.NotNull(Spells.Get(def.Spell));
            Assert.Contains(RecipeDb.All, r => r.Output == id);
        }
        Assert.Contains(RecipeDb.All, r => r.Output == "mana_tonic");
    }

    [Fact]
    public void The_mana_bar_shows_only_once_a_staff_is_carried()
    {
        var s = GameState.NewGame(1234);
        Assert.False(s.KnowsMagic);
        s.Inventory.Add("spark_wand", 1);
        Assert.True(s.KnowsMagic);
    }

    [Fact]
    public void Spells_cost_mana_and_are_refused_without_enough()
    {
        var s = GameState.NewGame(1234);
        Assert.Equal(Spells.BaseMana, s.Mana);
        Assert.True(s.SpendMana(Spells.Fireball));
        Assert.Equal(Spells.BaseMana - Spells.Fireball.Cost, s.Mana);

        s.Mana = Spells.Fireball.Cost - 1;
        Assert.False(s.SpendMana(Spells.Fireball));
        Assert.Equal(Spells.Fireball.Cost - 1, s.Mana);
        Assert.Equal(1, s.Counter(Achievements.Spells));
    }

    [Fact]
    public void Mana_fills_back_up_over_time_twice_as_fast_with_quick_mind()
    {
        var s = GameState.NewGame(1234);
        s.Mana = 0;
        s.RefillMana(Spells.RefillSeconds / 2);
        Assert.Equal(s.MaxMana / 2f, s.Mana, 2);
        s.RefillMana(999);
        Assert.Equal(s.MaxMana, s.Mana);

        s.Perks.Add("quick_mind");
        s.Mana = 0;
        s.RefillMana(Spells.RefillSeconds / 2);
        Assert.Equal(s.MaxMana, s.Mana);
    }

    [Fact]
    public void Magic_perks_deepen_cheapen_and_strengthen_spells()
    {
        var s = GameState.NewGame(1234);
        int maxBefore = s.MaxMana, costBefore = s.ManaCost(Spells.Fireball), dmgBefore = s.SpellDamage(Spells.Fireball);
        s.Perks.Add("deep_well");
        s.Perks.Add("frugal_casting");
        s.Perks.Add("spellcraft");
        Assert.Equal(maxBefore + 40, s.MaxMana);
        Assert.True(s.ManaCost(Spells.Fireball) < costBefore);
        Assert.Equal(dmgBefore + 2, s.SpellDamage(Spells.Fireball));
        Assert.Equal(0, s.SpellDamage(Spells.Mend));
    }

    [Fact]
    public void Mending_heals_two_hearts_and_never_past_full()
    {
        var s = GameState.NewGame(1234);
        s.Health = 50;
        Assert.Equal(Spells.MendHp, s.MendSpell());
        Assert.Equal(50 + Spells.MendHp, s.Health);
        s.Health = s.MaxHealth - 5;
        Assert.Equal(5, s.MendSpell());
        Assert.Equal(s.MaxHealth, s.Health);
    }

    [Fact]
    public void Bloom_grows_the_crops_around_once_a_day_each()
    {
        var s = GameState.NewGame(1234);
        var (x, y) = OpenPatch(s);
        foreach (var (dx, dy) in new[] { (0, 0), (1, 0), (-1, 1) })
        {
            s.World.SetGround(x + dx, y + dy, Ground.Tilled);
            s.World.Crops[s.World.Idx(x + dx, y + dy)] = new Crop("radish");
        }
        var ev = new List<GameEvent>();

        Assert.Equal(3, s.BloomSpell(x, y, ev));
        Assert.Equal(1, s.World.CropAt(x, y)!.Stage);
        Assert.Equal(3, ev.Count(e => e.Kind == Fx.Bloom));
        // Again the same day: nothing more.
        Assert.Equal(0, s.BloomSpell(x, y, ev));

        DayCycle.EndDay(s, passedOut: false);
        Assert.Equal(3, s.BloomSpell(x, y, new List<GameEvent>()));
    }

    [Fact]
    public void A_mana_tonic_refills_mana_and_is_refused_when_full()
    {
        var s = GameState.NewGame(1234);
        Select(s, "mana_tonic");
        s.Inventory.Add("mana_tonic", 1);
        var ev = new List<GameEvent>();

        s.UseSelected(0, 0, ev);
        Assert.Equal(2, s.Inventory.Count("mana_tonic"));
        Assert.Contains(ev, e => e.Kind == Fx.Message);

        s.Mana = 5;
        s.UseSelected(0, 0, ev);
        Assert.Equal(1, s.Inventory.Count("mana_tonic"));
        Assert.Equal(45, s.Mana);
    }

    [Fact]
    public void Sleeping_refills_mana_and_a_save_keeps_it()
    {
        var s = GameState.NewGame(1234);
        s.Perks.Add("deep_well");
        s.Mana = 12;
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.Equal(12, back.Mana);

        back.Mana = 90;
        var again = SaveSystem.FromData(SaveSystem.ToData(back));
        Assert.Equal(90, again.Mana);

        DayCycle.EndDay(again, passedOut: false);
        Assert.Equal(again.MaxMana, again.Mana);
    }

    [Fact]
    public void The_skill_tree_has_a_magic_branch_that_starts_with_the_four_old_spell_perks()
    {
        int magic = Array.IndexOf(Skills.Branches, "Magic");
        Assert.True(magic >= 0);
        var perks = Skills.All.Where(p => p.Branch == magic).ToList();
        Assert.Equal(20, perks.Count);
        var tops = perks.Where(p => p.Tier == 0).Select(p => p.Id).OrderBy(id => id);
        Assert.Equal(new[] { "deep_well", "frugal_casting", "quick_mind", "spellcraft" }, tops);
    }

    // ───────────────────────── Hard mode ─────────────────────────

    [Fact]
    public void Hard_monsters_hit_twice_as_hard_come_in_double_and_are_tougher_and_faster()
    {
        var r = new WorldRules { Difficulty = Difficulty.Hard };
        var n = new WorldRules();
        Assert.Equal(2f, r.MonsterDamage);
        Assert.Equal(2f, r.MonsterNumbers);
        Assert.True(r.MonsterToughness > n.MonsterToughness);
        Assert.True(r.MonsterPace > n.MonsterPace);
        Assert.True(r.ChampionChance > n.ChampionChance);
        Assert.Equal(0, new WorldRules { Difficulty = Difficulty.Relaxed }.ChampionChance);
    }

    [Fact]
    public void Hard_monsters_come_out_at_dusk_with_no_easy_first_nights()
    {
        var r = new WorldRules { Difficulty = Difficulty.Hard };
        foreach (var season in Enum.GetValues<Season>())
            Assert.True(r.MonsterHourIn(season) <= new WorldRules().MonsterHourIn(season));
        Assert.True(r.NoGraceNights);
        Assert.False(r.TorchScares);
        Assert.True(new WorldRules().TorchScares);

        // Skeletons can come on the very first evening.
        var rng = new Random(5);
        bool skeleton = Enumerable.Range(0, 200).Any(_ => Monsters.Pick(rng, 1, 20 * 60, noGrace: true) == MonsterKind.Skeleton);
        Assert.True(skeleton);
        rng = new Random(5);
        Assert.DoesNotContain(Enumerable.Range(0, 200).Select(_ => Monsters.Pick(rng, 1, 20 * 60)), k => k == MonsterKind.Skeleton);
    }

    [Fact]
    public void On_hard_sleep_mends_only_half_and_shipping_pays_less()
    {
        var s = Hard();
        s.Health = 10;
        s.Shipped.Add(new ItemStack("radish", 10));
        int price = ItemDb.Get("radish").SellPrice, gold = s.Gold;

        DayCycle.EndDay(s, passedOut: false);

        Assert.Equal(10 + s.MaxHealth / 2, s.Health);
        Assert.Equal(gold + (int)MathF.Round(10 * price * 0.8f), s.Gold);

        var normal = GameState.NewGame(1234);
        normal.Health = 10;
        DayCycle.EndDay(normal, passedOut: false);
        Assert.Equal(normal.MaxHealth, normal.Health);
    }

    [Fact]
    public void Hard_takes_two_hearts_for_a_one_heart_blow()
    {
        var s = Hard();
        int before = s.Health;
        s.Hurt(Monsters.Damage(MonsterKind.Skeleton));
        Assert.Equal(before - 2 * GameState.HeartHp, s.Health);
    }
}
