using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>The big level-up tree: its boosts add up, and each one changes what it says it does.</summary>
public class BigTreeTests
{
    static GameState WithPerks(params string[] ids)
    {
        var s = GameState.NewGame(9);
        s.SkillPoints = ids.Length;
        foreach (var id in ids)
        {
            var p = Skills.Get(id)!;
            // Learn the path down to it, so prerequisites are met the honest way.
            var chain = new Stack<Perk>();
            for (var q = p; q != null; q = Skills.Before(q)) if (!s.Has(q.Id)) chain.Push(q);
            s.SkillPoints += chain.Count;
            while (chain.Count > 0) Assert.True(s.Learn(chain.Pop().Id));
        }
        s.SkillPoints = 0;
        return s;
    }

    [Fact]
    public void The_twenty_perks_from_before_keep_their_ids_so_old_saves_keep_them()
    {
        foreach (var id in new[] { "swift_can", "deep_can", "wide_can", "rich_soil", "garden_plans", "cottage_plans", "keeper_plans",
                     "big_harvest", "woodcutter", "miner", "keen_eye", "quick_bite", "stamina", "tough", "swordplay", "fleet_foot",
                     "deep_well", "quick_mind", "spellcraft", "frugal_casting" })
            Assert.NotNull(Skills.Get(id));
    }

    [Fact]
    public void Every_perk_with_a_boost_says_what_it_does_and_capstones_are_the_last_step()
    {
        foreach (var p in Skills.All)
        {
            if (p.Boost != Boost.None) Assert.True(p.Amount > 0, p.Id);
            Assert.Equal(p.Tier == Skills.Tiers - 1, p.Capstone);
        }
        Assert.Equal(44, Skills.All.Count(p => p.Capstone));
    }

    [Fact]
    public void Every_fifth_level_gives_two_points()
    {
        var s = GameState.NewGame(9);
        var ev = new List<GameEvent>();
        int xp = 0;
        for (int l = 0; l < 10; l++) xp += Skills.XpToNext(l);
        s.GainXp(xp, 0, 0, ev);
        Assert.Equal(10, s.Level);
        Assert.Equal(13, s.SkillPoints); // 12 from levels, and one more from the level 10 gift
    }

    [Fact]
    public void Boosts_of_a_kind_add_up_along_a_path()
    {
        var s = WithPerks("bumper_crop");   // Full Basket, Big Harvest, Bumper Crop
        Assert.Equal(0.05f + 0.08f, s.Bonus(Boost.CropYield), 3);
        Assert.Equal(0, s.Bonus(Boost.SellPrice));
    }

    [Fact]
    public void Swapping_perks_for_as_many_others_changes_the_totals()
    {
        var s = GameState.NewGame(9);
        foreach (var id in new[] { "giant_slayer", "hunter" }) s.Perks.Add(id);
        Assert.True(s.Bonus(Boost.BossDamage) > 0);
        s.Perks.Clear();
        foreach (var id in new[] { "shield_splitter", "second_breath" }) s.Perks.Add(id);
        Assert.Equal(0, s.Bonus(Boost.BossDamage));
        Assert.Equal(2, s.Bonus(Boost.Lifesteal));
    }

    [Fact]
    public void Hearts_energy_and_water_go_up_the_moment_they_are_learned()
    {
        var s = GameState.NewGame(9);
        int hp = s.MaxHealth, en = s.MaxEnergy;
        var t = WithPerks("hardy", "second_wind", "rain_cask");
        Assert.Equal(hp + GameState.HeartHp + 5 + 10, t.MaxHealth);          // Tough, Sturdy, Hardy
        Assert.Equal(en + 20 + 15, t.MaxEnergy);                              // Stamina, Second Wind
        Assert.Equal(s.CanCapacity * 2 + 20, t.CanCapacity);                  // Deep Can, then Rain Cask
    }

    [Fact]
    public void Armour_softens_blows_but_never_by_more_than_half()
    {
        var plain = GameState.NewGame(9);
        plain.Hurt(40);
        var armoured = WithPerks("ironclad", "bulwark");
        armoured.Hurt(40);
        Assert.True(armoured.Health > plain.Health);
        Assert.True(armoured.MaxHealth - armoured.Health >= 20);
    }

    [Fact]
    public void Trade_perks_lower_shop_prices_and_raise_what_things_sell_for()
    {
        var plain = GameState.NewGame(9);
        var trader = WithPerks("golden_touch", "friends_price");
        Assert.Equal(100, plain.Cost(100));
        Assert.Equal(77, trader.Cost(100));                                    // 23% off
        plain.Shipped.Add(new ItemStack("pumpkin", 10));
        trader.Shipped.Add(new ItemStack("pumpkin", 10));
        Assert.True(trader.ShippedValue >= plain.ShippedValue * 1.2f);
    }

    [Fact]
    public void Scholarly_perks_give_more_xp_and_keep_the_fractions()
    {
        var s = WithPerks("well_read");                                        // 3 + 3 + 4 = 10% more
        var ev = new List<GameEvent>();
        for (int i = 0; i < 10; i++) s.GainXp(1, 0, 0, ev);
        Assert.Equal(11, ev.Where(e => e.Kind == Fx.Xp).Sum(e => e.Amount));
    }

    [Fact]
    public void Magic_perks_lower_costs_and_raise_damage_and_mana()
    {
        var plain = GameState.NewGame(9);
        var mage = WithPerks("effortless_magic", "archmage", "archmages_well");
        Assert.True(mage.ManaCost(Spells.Fireball) < plain.ManaCost(Spells.Fireball));
        Assert.Equal(plain.SpellDamage(Spells.Fireball) + 2 + 1 + 1 + 2 + 3, mage.SpellDamage(Spells.Fireball));
        Assert.Equal(plain.MaxMana + 40 + 15 + 20 + 25 + 40, mage.MaxMana);
    }

    [Fact]
    public void Recovery_perks_heal_slowly_over_time()
    {
        var plain = GameState.NewGame(9);
        var s = WithPerks("troll_blood");                                      // 1 + 2 + 4 health a minute
        plain.Health = s.Health = 50;
        Assert.Equal(0, plain.Regen(60));
        int got = 0;
        for (int i = 0; i < 600; i++) got += s.Regen(0.1f);
        Assert.Equal(7, got);
        Assert.Equal(57, s.Health);
    }

    [Fact]
    public void A_saved_game_keeps_the_new_perks_and_their_boosts()
    {
        var s = WithPerks("executioner", "shadow_step");
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.True(back.Has("executioner") && back.Has("shadow_step"));
        Assert.Equal(s.Bonus(Boost.CritChance), back.Bonus(Boost.CritChance), 3);
        Assert.Equal(s.Bonus(Boost.Dodge), back.Bonus(Boost.Dodge), 3);
    }
}
