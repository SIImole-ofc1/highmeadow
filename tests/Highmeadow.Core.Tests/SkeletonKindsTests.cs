using Highmeadow.Core;
using Xunit;

namespace Highmeadow.Core.Tests;

/// <summary>The kinds of skeleton, when each turns up, and monsters growing with the farmer's level.</summary>
public class SkeletonKindsTests
{
    static HashSet<SkeletonType> Seen(int days, int level, bool hard = false, int rolls = 2000)
    {
        var rng = new Random(7);
        var seen = new HashSet<SkeletonType>();
        for (int i = 0; i < rolls; i++) seen.Add(Monsters.PickSkeleton(rng, days, level, hard));
        return seen;
    }

    [Fact]
    public void The_first_night_brings_only_plain_skeletons()
    {
        Assert.Equal(new[] { SkeletonType.Club }, Seen(days: 1, level: 0));
    }

    [Fact]
    public void Harder_kinds_arrive_in_turn()
    {
        var second = Seen(days: 2, level: 0);
        Assert.Contains(SkeletonType.Knife, second);
        Assert.Contains(SkeletonType.Shield, second);
        Assert.DoesNotContain(SkeletonType.Archer, second);

        var third = Seen(days: 3, level: 0);
        Assert.Contains(SkeletonType.Archer, third);
        Assert.DoesNotContain(SkeletonType.Brute, third);

        Assert.Contains(SkeletonType.Brute, Seen(days: 5, level: 0));
    }

    [Fact]
    public void A_higher_level_brings_the_harder_kinds_sooner_and_more_often()
    {
        // Level 4 on the first day counts as the fifth night: brutes and all.
        Assert.Equal(5, Seen(days: 1, level: 4).Count);
        // Hard brings them two nights early.
        Assert.Contains(SkeletonType.Archer, Seen(days: 1, level: 0, hard: true));

        int Brutes(int level)
        {
            var rng = new Random(3);
            int n = 0;
            for (int i = 0; i < 4000; i++)
                if (Monsters.PickSkeleton(rng, 10, level) == SkeletonType.Brute) n++;
            return n;
        }
        Assert.True(Brutes(15) > Brutes(0) * 2, $"brutes at level 15: {Brutes(15)}, at level 0: {Brutes(0)}");
    }

    [Fact]
    public void Each_kind_has_its_own_toughness_and_bite()
    {
        Assert.True(Monsters.Toughness(SkeletonType.Brute) > 2);
        Assert.True(Monsters.Toughness(SkeletonType.Knife) < 1);
        Assert.True(Monsters.Toughness(SkeletonType.Archer) < 1);
        Assert.Equal(1f, Monsters.Toughness(SkeletonType.Shield));
        Assert.Equal(Monsters.Damage(MonsterKind.Skeleton), Monsters.Damage(SkeletonType.Club));
        Assert.True(Monsters.Damage(SkeletonType.Brute) > Monsters.Damage(SkeletonType.Club));
        Assert.True(Monsters.Damage(SkeletonType.Knife) < Monsters.Damage(SkeletonType.Club));
        Assert.True(Monsters.FireDamage > 0);
        foreach (var t in Enum.GetValues<SkeletonType>()) Assert.False(string.IsNullOrEmpty(Monsters.Name(t)));
    }

    [Fact]
    public void Monsters_grow_with_each_level_up_to_a_cap()
    {
        Assert.Equal(1f, Monsters.HealthGrowth(0));
        Assert.Equal(1f, Monsters.DamageGrowth(0));
        Assert.Equal(1f, Monsters.PaceGrowth(0));
        Assert.Equal(0, Monsters.ChampionGrowth(0));
        Assert.Equal(0, Monsters.NumbersGrowth(0));
        for (int l = 1; l <= 60; l++)
        {
            Assert.True(Monsters.HealthGrowth(l) >= Monsters.HealthGrowth(l - 1));
            Assert.True(Monsters.DamageGrowth(l) >= Monsters.DamageGrowth(l - 1));
            Assert.True(Monsters.NumbersGrowth(l) >= Monsters.NumbersGrowth(l - 1));
        }
        Assert.True(Monsters.HealthGrowth(10) > 1.5f);
        Assert.Equal(4f, Monsters.HealthGrowth(200));
        Assert.Equal(2.5f, Monsters.DamageGrowth(100));
        // The bosses go on growing with the farmer's sword.
        Assert.Equal(Monsters.HealthGrowth(15), Monsters.HealthGrowth(MonsterKind.King, 15));
        Assert.True(Monsters.HealthGrowth(MonsterKind.King, 60) > Monsters.HealthGrowth(MonsterKind.Slime, 60) * 1.2f);
        Assert.Equal(6f, Monsters.BossGrowth(200));
        Assert.Equal(1.3f, Monsters.PaceGrowth(100));
        Assert.Equal(4, Monsters.NumbersGrowth(100));
        Assert.Equal(2, Monsters.NumbersGrowth(10));
    }

    [Fact]
    public void A_higher_level_brings_skeletons_earlier_in_the_game_and_the_night()
    {
        bool Any(int days, int minutes, int level)
        {
            var rng = new Random(11);
            for (int i = 0; i < 2000; i++)
                if (Monsters.Pick(rng, days, minutes, level: level) == MonsterKind.Skeleton) return true;
            return false;
        }
        Assert.False(Any(days: 1, minutes: 23 * 60, level: 0));
        Assert.True(Any(days: 1, minutes: 23 * 60, level: 3));
        Assert.False(Any(days: 1, minutes: 21 * 60, level: 3)); // still only late at night
        Assert.True(Any(days: 1, minutes: 21 * 60, level: 6));
    }

    [Fact]
    public void Monsters_grow_with_you_unless_the_world_says_not()
    {
        Assert.True(new WorldRules().GrowingMonsters);
    }

    [Fact]
    public void Each_kind_leaves_its_own_loot()
    {
        var s = GameState.NewGame(1234);
        var ev = new List<GameEvent>();
        int coal = s.Inventory.Count("coal"), bones = s.Inventory.Count("bone");
        s.MonsterDefeated(MonsterKind.Skeleton, ev, SkeletonType.Brute);
        Assert.True(s.Inventory.Count("coal") >= coal + 3, "a brute always leaves coal");
        Assert.True(s.Inventory.Count("bone") >= bones + 3, "and a heap of bones");

        int wood = s.Inventory.Count("wood");
        s.MonsterDefeated(MonsterKind.Skeleton, ev, SkeletonType.Shield);
        Assert.Equal(wood + 2, s.Inventory.Count("wood"));
        Assert.Equal(2, s.Counter(Achievements.Skeletons));
    }
}
