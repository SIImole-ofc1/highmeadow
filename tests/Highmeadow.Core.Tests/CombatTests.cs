using System.Text.Json;
using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Hearts, night monsters and what they leave behind.</summary>
public class CombatTests
{
    static GameState NewState() => GameState.NewGame(1234);

    static void Select(GameState s, string id)
    {
        for (int i = 0; i < Inventory.Size; i++)
            if (s.Inventory.Slots[i]?.Id == id)
            {
                s.Inventory.Selected = i;
                return;
            }
        throw new InvalidOperationException($"{id} not in bag");
    }

    [Fact]
    public void A_new_farmer_has_ten_full_hearts()
    {
        var s = NewState();
        Assert.Equal(100, s.MaxHealth);
        Assert.Equal(s.MaxHealth, s.Health);
        Assert.Equal(10, s.MaxHealth / GameState.HeartHp);
    }

    [Fact]
    public void Monsters_take_health_not_energy()
    {
        var s = NewState();
        s.Energy = 80;

        bool fainted = s.Hurt(Monsters.Damage(MonsterKind.Skeleton));

        Assert.False(fainted);
        Assert.Equal(90, s.Health);
        Assert.Equal(80, s.Energy);
    }

    [Fact]
    public void Running_out_of_hearts_faints()
    {
        var s = NewState();
        s.Health = 5;

        Assert.True(s.Hurt(10));
        Assert.Equal(0, s.Health);
    }

    [Fact]
    public void Food_heals_hearts_as_well_as_energy()
    {
        var s = NewState();
        s.Health = 40;
        s.Energy = 100;
        Select(s, "hot_cocoa");
        var ev = new List<GameEvent>();

        s.UseSelected(0, 0, ev);

        // Hot cocoa gives 45 energy: two hearts. Full energy doesn't stop a hurt farmer eating.
        Assert.Equal(60, s.Health);
        Assert.Equal(1, s.Inventory.Count("hot_cocoa"));
        Assert.Contains(ev, e => e.Kind == Fx.Eat && e.Text!.Contains("2 hearts"));
    }

    [Fact]
    public void Eating_is_turned_down_only_when_full_and_unhurt()
    {
        var s = NewState();
        Select(s, "hot_cocoa");
        var ev = new List<GameEvent>();

        s.UseSelected(0, 0, ev);

        Assert.Equal(2, s.Inventory.Count("hot_cocoa"));
        Assert.Contains(ev, e => e.Kind == Fx.Message);
    }

    [Fact]
    public void Every_food_heals_at_least_a_heart_and_says_so()
    {
        foreach (var food in ItemDb.All.Where(i => i.Edible))
        {
            // Mana tonics are drunk for mana alone.
            if (food.Energy == 0)
            {
                Assert.True(food.Mana > 0, food.Id);
                Assert.Contains("mana", food.Description);
                continue;
            }
            Assert.True(food.Heal >= GameState.HeartHp, food.Id);
            Assert.Equal(0, food.Heal % GameState.HeartHp);
            if (food.Kind == ItemKind.Food) Assert.Contains("heart", food.Description);
        }
    }

    [Theory]
    [InlineData(5, "half a heart")]
    [InlineData(10, "1 heart")]
    [InlineData(15, "1.5 hearts")]
    [InlineData(30, "3 hearts")]
    public void Hearts_read_naturally(int hp, string text) => Assert.Equal(text, GameState.HeartsText(hp));

    [Fact]
    public void Sleep_restores_every_heart()
    {
        var s = NewState();
        s.Health = 20;

        var report = DayCycle.EndDay(s, passedOut: false);

        Assert.Equal(s.MaxHealth, s.Health);
        Assert.False(report.Fainted);
    }

    [Fact]
    public void Fainting_costs_gold_and_wakes_with_half_the_hearts()
    {
        var s = NewState();
        s.Gold = 1000;
        s.Health = 0;

        var report = DayCycle.EndDay(s, passedOut: false, fainted: true);

        Assert.True(report.PassedOut);
        Assert.True(report.Fainted);
        Assert.Equal(100, report.GoldLost);
        Assert.Equal(900, s.Gold);
        Assert.Equal(s.MaxHealth / 2, s.Health);
    }

    [Fact]
    public void Hearts_are_saved()
    {
        var s = NewState();
        s.Health = 35;

        var back = SaveSystem.FromData(SaveSystem.ToData(s));

        Assert.Equal(35, back.Health);
        Assert.Equal(100, back.MaxHealth);
    }

    [Fact]
    public void Worlds_from_before_hearts_load_with_full_health()
    {
        var s = NewState();
        var json = JsonSerializer.Serialize(SaveSystem.ToData(s));
        using var doc = JsonDocument.Parse(json);
        var old = new Dictionary<string, JsonElement>();
        foreach (var p in doc.RootElement.EnumerateObject())
            if (p.Name is not ("Health" or "MaxHealth")) old[p.Name] = p.Value.Clone();
        var data = JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(old))!;

        var back = SaveSystem.FromData(data);

        Assert.Equal(100, back.MaxHealth);
        Assert.Equal(100, back.Health);
    }

    [Fact]
    public void Each_monster_leaves_its_own_loot()
    {
        var s = NewState();
        var ev = new List<GameEvent>();
        int gold = s.Gold;

        s.MonsterDefeated(MonsterKind.Slime, ev);
        s.MonsterDefeated(MonsterKind.Gnome, ev);
        s.MonsterDefeated(MonsterKind.Skeleton, ev);

        Assert.Equal(1, s.SlimesDefeated);
        Assert.True(s.Inventory.Count("shadow_essence") >= 1);
        Assert.True(s.Gold > gold);
        Assert.True(s.Inventory.Count("bone") >= 1);
        Assert.Equal(1, s.Counter(Achievements.Gnomes));
        Assert.Equal(1, s.Counter(Achievements.Skeletons));
        Assert.Equal(3, s.Counter(Achievements.Monsters));
        Assert.Contains(ev, e => e.Kind == Fx.Loot && e.ItemId == "bone");
    }

    [Fact]
    public void Skeletons_hit_harder_and_take_more_beating()
    {
        Assert.True(Monsters.Damage(MonsterKind.Skeleton) > Monsters.Damage(MonsterKind.Gnome));
        Assert.True(Monsters.MaxHp(MonsterKind.Skeleton, 1) > Monsters.MaxHp(MonsterKind.Gnome, 1));
        Assert.True(Monsters.MaxHp(MonsterKind.Slime, 2) > Monsters.MaxHp(MonsterKind.Slime, 1));
    }

    [Fact]
    public void The_first_nights_are_gentle()
    {
        var rng = new Random(5);
        var first = Enumerable.Range(0, 200).Select(_ => Monsters.Pick(rng, 1, 23 * 60)).ToHashSet();
        Assert.Equal(new HashSet<MonsterKind> { MonsterKind.Slime }, first);

        var later = Enumerable.Range(0, 400).Select(_ => Monsters.Pick(rng, 10, 23 * 60)).ToHashSet();
        Assert.Contains(MonsterKind.Slime, later);
        Assert.Contains(MonsterKind.Gnome, later);
        Assert.Contains(MonsterKind.Skeleton, later);
        // Bats, wolves, ghosts and mages join them later in the season.
        Assert.Contains(MonsterKind.Wolf, later);
        Assert.Contains(MonsterKind.Mage, later);

        // There are wolves about on every night from the third on, and a lot of them for somebody who has to hunt them.
        double Wolves(int day, bool forest, bool wanted) => Enumerable.Range(0, 4000).Count(_ => Monsters.Pick(rng, day, 23 * 60, forest: forest, wolves: wanted) == MonsterKind.Wolf) / 4000.0;
        Assert.Equal(0, Wolves(2, false, true));
        Assert.InRange(Wolves(3, false, false), 0.2, 0.5);
        Assert.InRange(Wolves(10, false, false), 0.2, 0.35);
        Assert.InRange(Wolves(10, true, false), 0.15, 0.3);
        Assert.InRange(Wolves(10, false, true), 0.4, 0.6);

        // Skeletons wait until it's properly late.
        var early = Enumerable.Range(0, 400).Select(_ => Monsters.Pick(rng, 10, 21 * 60)).ToHashSet();
        Assert.DoesNotContain(MonsterKind.Skeleton, early);
    }
}
