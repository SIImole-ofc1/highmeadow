using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Spiders and weavers in the ruins and the woods, what they leave, and the journey book.</summary>
public class SpiderTests
{
    [Fact]
    public void Spiders_come_out_in_the_woods_at_night_and_weavers_only_after_a_few_nights()
    {
        var rng = new Random(4);
        var first = Enumerable.Range(0, 2000).Select(_ => Monsters.Pick(rng, 1, 22 * 60, forest: true)).ToList();
        Assert.Contains(MonsterKind.Spider, first);
        Assert.DoesNotContain(MonsterKind.Weaver, first);
        var later = Enumerable.Range(0, 2000).Select(_ => Monsters.Pick(rng, 10, 22 * 60, forest: true)).ToList();
        Assert.Contains(MonsterKind.Weaver, later);
        // Out in the open meadows, none.
        var open = Enumerable.Range(0, 2000).Select(_ => Monsters.Pick(rng, 10, 22 * 60)).ToList();
        Assert.DoesNotContain(MonsterKind.Spider, open);
        Assert.DoesNotContain(MonsterKind.Weaver, open);
        Assert.True(Monsters.Forest(Biome.PineForest));
        Assert.False(Monsters.Forest(Biome.Meadow));
    }

    [Fact]
    public void Ruins_have_spiders_in_them()
    {
        int spiders = 0, weavers = 0;
        for (int seed = 1; seed <= 12; seed++)
        {
            var s = GameState.NewGame(seed);
            foreach (var b in s.Outdoors.Buildings.Where(b => Dungeons.IsDungeon(b.Kind)).Take(2))
            {
                var w = Dungeons.CreateInterior(b);
                spiders += w.Lairs.Count(l => l.Kind == MonsterKind.Spider);
                weavers += w.Lairs.Count(l => l.Kind == MonsterKind.Weaver);
            }
        }
        Assert.True(spiders > 0);
        Assert.True(weavers > 0);
        Assert.True(spiders > weavers);
    }

    [Fact]
    public void Spiders_are_quick_and_frail_and_weavers_are_tough_and_spit_webs()
    {
        Assert.True(Monsters.MaxHp(MonsterKind.Spider, 1) < Monsters.MaxHp(MonsterKind.Skeleton, 1));
        Assert.True(Monsters.MaxHp(MonsterKind.Weaver, 1) > Monsters.MaxHp(MonsterKind.Skeleton, 1));
        Assert.True(Monsters.Damage(MonsterKind.Weaver) > Monsters.Damage(MonsterKind.Spider));
        Assert.Equal(1.5f, Monsters.WebWarn);
        Assert.Equal(2f, Monsters.WebHold);
        Assert.True(Bestiary.Get("spider").Speed > Bestiary.Get("skeleton").Speed);
    }

    [Fact]
    public void Spiders_leave_silk_and_weavers_leave_eyes_too()
    {
        var s = GameState.NewGame(2);
        var ev = new List<GameEvent>();
        s.MonsterDefeated(MonsterKind.Spider, ev);
        Assert.Equal(1, s.Inventory.Count("silk"));
        s.MonsterDefeated(MonsterKind.Weaver, ev);
        Assert.InRange(s.Inventory.Count("silk"), 3, 4);
        Assert.True(s.Inventory.Count("spider_eye") >= 1);
        Assert.Equal(1, s.Counter("beast:spider"));
        Assert.Equal(1, s.Counter("beast:weaver"));
    }

    [Fact]
    public void Silk_spins_into_fiber_by_hand()
    {
        var r = RecipeDb.All.Single(r => r.Output == "fiber" && r.Needs.Any(n => n.Item == "silk"));
        Assert.Equal(Station.Hand, r.Station);
        Assert.Equal(3, r.Count);
        Assert.True(ItemDb.Get("silk").SellPrice > 0);
        Assert.True(ItemDb.Get("spider_eye").SellPrice > ItemDb.Get("silk").SellPrice);
    }

    [Fact]
    public void The_journey_book_has_a_page_for_every_monster_and_boss()
    {
        foreach (var kind in Enum.GetValues<MonsterKind>())
            Assert.Contains(Bestiary.All, p => p.Kind == kind);
        foreach (var type in Enum.GetValues<SkeletonType>())
            Assert.Contains(Bestiary.All, p => p.Skeleton == type);
        Assert.Equal(Bestiary.All.Count, Bestiary.All.Select(p => p.Id).Distinct().Count());
        Assert.Equal(Bestiary.All.Count, Bestiary.All.Select(p => p.Counter).Distinct().Count());
        Assert.All(Bestiary.All, p =>
        {
            Assert.False(string.IsNullOrWhiteSpace(p.Where));
            Assert.False(string.IsNullOrWhiteSpace(p.When));
            Assert.False(string.IsNullOrWhiteSpace(p.Fight));
            Assert.False(string.IsNullOrWhiteSpace(p.Drops));
            Assert.InRange(p.Speed, 1, 5);
        });
        Assert.True(Bestiary.Get("golem").Boss);
        Assert.True(Bestiary.Get("king").Boss);
    }

    [Fact]
    public void The_book_counts_each_kind_of_skeleton_on_its_own_page()
    {
        var s = GameState.NewGame(2);
        var ev = new List<GameEvent>();
        s.MonsterDefeated(MonsterKind.Skeleton, ev, SkeletonType.Archer);
        s.MonsterDefeated(MonsterKind.Skeleton, ev, SkeletonType.Archer);
        s.MonsterDefeated(MonsterKind.Skeleton, ev, SkeletonType.Brute);
        Assert.Equal(2, s.Counter(Bestiary.Get("skeleton_archer").Counter));
        Assert.Equal(1, s.Counter(Bestiary.Get("skeleton_brute").Counter));
        Assert.Equal(0, s.Counter(Bestiary.Get("skeleton_knife").Counter));
    }
}
