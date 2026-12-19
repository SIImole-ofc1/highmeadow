using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>The ten bosses of the great chambers: one asleep in each castle and crypt, a different one in different ruins.</summary>
public class BossTests
{
    static readonly MonsterKind[] Newer =
    {
        MonsterKind.IronGolem, MonsterKind.BroodQueen, MonsterKind.FrostWidow, MonsterKind.VenomMother, MonsterKind.BoneColossus,
        MonsterKind.SlimeSovereign, MonsterKind.WraithLord, MonsterKind.DireAlpha, MonsterKind.Archmage,
    };

    [Fact]
    public void There_are_ten_and_each_ruin_always_has_the_same_one()
    {
        Assert.Equal(10, Monsters.VaultBosses.Length);
        Assert.Equal(10, Monsters.VaultBosses.Distinct().Count());
        Assert.Contains(MonsterKind.Golem, Monsters.VaultBosses);
        Assert.All(Newer, k => Assert.Contains(k, Monsters.VaultBosses));
        for (int id = 0; id < 200; id++) Assert.Equal(Monsters.VaultBoss(id), Monsters.VaultBoss(id));
        // All ten turn up, and none hogs the valley.
        var counts = Enumerable.Range(1, 1000).GroupBy(Monsters.VaultBoss).ToDictionary(g => g.Key, g => g.Count());
        Assert.Equal(10, counts.Count);
        Assert.All(counts.Values, n => Assert.InRange(n, 50, 200));
    }

    [Fact]
    public void The_chamber_of_a_ruin_holds_its_own_boss()
    {
        int seen = 0;
        var kinds = new HashSet<MonsterKind>();
        for (int seed = 1; seed <= 6; seed++)
        {
            var s = GameState.NewGame(seed);
            foreach (var b in s.Outdoors.Buildings.Where(b => b.Kind is BuildingKind.Castle or BuildingKind.Crypt))
            {
                var w = Dungeons.CreateInterior(b);
                var lair = Assert.Single(w.Lairs, l => Monsters.IsVaultBoss(l.Kind));
                Assert.Equal(Monsters.VaultBoss(b.Id), lair.Kind);
                Assert.True(lair.Guard);
                kinds.Add(lair.Kind);
                seen++;
            }
        }
        Assert.True(seen > 6);
        Assert.True(kinds.Count >= 3, $"different ruins, different bosses ({string.Join(", ", kinds)})");
    }

    [Fact]
    public void Bosses_are_tough_hit_hard_and_have_names()
    {
        foreach (var k in Newer)
        {
            Assert.True(Monsters.IsBoss(k));
            Assert.True(Monsters.IsVaultBoss(k));
            Assert.True(Monsters.MaxHp(k, 1) >= Monsters.MaxHp(MonsterKind.Golem, 1) * 3 / 4, $"{k} is tough");
            Assert.True(Monsters.Damage(k) > Monsters.Damage(MonsterKind.Skeleton), $"{k} hits hard");
            Assert.False(string.IsNullOrWhiteSpace(Monsters.Name(k)));
            Assert.NotEqual(k.ToString(), Monsters.Name(k));
            Assert.False(string.IsNullOrWhiteSpace(Monsters.Epithet(k)));
            var name = Monsters.BossName(k, 7);
            Assert.False(string.IsNullOrWhiteSpace(name));
            Assert.Equal(name, Monsters.BossName(k, 7));
            // It can't be met out in the meadows or by chance in the halls.
            var rng = new Random(3);
            for (int i = 0; i < 1000; i++) Assert.NotEqual(k, Monsters.Pick(rng, 60, 23 * 60, true, 40));
        }
        Assert.True(Monsters.IsBoss(MonsterKind.King));
        Assert.False(Monsters.IsVaultBoss(MonsterKind.King));
        Assert.False(Monsters.IsBoss(MonsterKind.Weaver));
        Assert.True(Monsters.IsGiantSpider(MonsterKind.FrostWidow));
        Assert.False(Monsters.IsGiantSpider(MonsterKind.Weaver));
        Assert.True(Monsters.FrostHold < Monsters.WebHold, "ice holds for less time than a web");
    }

    [Theory]
    [InlineData(MonsterKind.IronGolem, "iron_bar")]
    [InlineData(MonsterKind.BroodQueen, "silk")]
    [InlineData(MonsterKind.FrostWidow, "sapphire")]
    [InlineData(MonsterKind.VenomMother, "emerald")]
    [InlineData(MonsterKind.BoneColossus, "bone")]
    [InlineData(MonsterKind.SlimeSovereign, "shadow_essence")]
    [InlineData(MonsterKind.WraithLord, "silver_bar")]
    [InlineData(MonsterKind.DireAlpha, "game_meat")]
    [InlineData(MonsterKind.Archmage, "crystal")]
    public void Each_boss_leaves_its_hoard_and_good_xp(MonsterKind kind, string item)
    {
        var s = GameState.NewGame(4);
        var ev = new List<GameEvent>();
        int xp = s.Xp, level = s.Level, gold = s.Gold;
        s.MonsterDefeated(kind, ev);
        Assert.True(s.Inventory.Count(item) >= 1, $"{kind} leaves {item}");
        Assert.True(s.Level > level || s.Xp - xp >= 100, $"{kind} gives plenty of xp (level {level} -> {s.Level})");
        Assert.Equal(1, s.Counter("beast:" + kind.ToString().ToLowerInvariant()));
        Assert.True(s.Gold >= gold);
    }

    [Fact]
    public void The_journey_book_tells_of_every_boss_and_where_it_sleeps()
    {
        foreach (var k in Monsters.VaultBosses)
        {
            var page = Assert.Single(Bestiary.All, p => p.Kind == k);
            Assert.True(page.Boss);
            Assert.Contains("castle", page.Where, StringComparison.OrdinalIgnoreCase);
            Assert.Equal("beast:" + k.ToString().ToLowerInvariant(), page.Counter);
        }
    }
}
