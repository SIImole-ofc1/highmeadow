using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>The bigger castles and crypts, and the stone golem asleep at the heart of each.</summary>
public class GolemTests
{
    static (GameState S, Building B, World Inside) GoInto(BuildingKind kind, int seed = 11)
    {
        var s = GameState.NewGame(seed);
        var b = s.Outdoors.Buildings.First(r => r.Kind == kind);
        s.Enter(b);
        return (s, b, s.World);
    }

    [Theory]
    [InlineData(BuildingKind.Castle)]
    [InlineData(BuildingKind.Crypt)]
    public void Ruins_are_bigger_with_a_golem_asleep_before_the_great_chest(BuildingKind kind)
    {
        var (_, _, w) = GoInto(kind);
        var size = Dungeons.InteriorSize(kind == BuildingKind.Castle);
        Assert.Equal(size.W, w.Width);
        Assert.Equal(size.H, w.Height);
        Assert.True(size.W >= 56 && size.H >= 36, "bigger than the old 46 by 30");

        var golem = Assert.Single(w.Lairs, l => Monsters.IsVaultBoss(l.Kind));
        Assert.True(golem.Guard);
        Assert.True(golem.Y < Dungeons.BossRoomH + 3, $"the golem sleeps in the chamber at the top (row {golem.Y})");
        int chest = Enumerable.Range(0, w.Objects.Length).Single(i => w.Objects[i] is { Type: ObjType.Placed, Item: Dungeons.TreasureChest, Variant: 2 });
        Assert.True(chest / w.Width < golem.Y, "the great chest is behind the golem");

        // The way in is far from the golem, and it can be reached.
        var d = Dungeons.Distances(w, WorldGen.RoomEntry(w));
        Assert.True(d[w.Idx(golem.X, golem.Y)] > 20);
        Assert.True(w.Lairs.Count >= 12, $"plenty of monsters in the bigger halls ({w.Lairs.Count})");
    }

    [Fact]
    public void A_golem_is_tough_hits_hard_and_has_a_name()
    {
        Assert.True(Monsters.MaxHp(MonsterKind.Golem, 1) >= 80);
        Assert.True(Monsters.Damage(MonsterKind.Golem) > Monsters.Damage(MonsterKind.Skeleton));
        Assert.True(Monsters.BoulderDamage > 0);
        Assert.True(Monsters.GolemToughness(2) > Monsters.GolemToughness(0));
        Assert.Equal(Monsters.GolemName(7), Monsters.GolemName(7));
        Assert.False(string.IsNullOrWhiteSpace(Monsters.GolemName(-3)));
        Assert.Equal("stone golem", Monsters.Name(MonsterKind.Golem));
        // It never comes out at night on its own.
        var rng = new Random(1);
        for (int i = 0; i < 3000; i++) Assert.NotEqual(MonsterKind.Golem, Monsters.Pick(rng, 50, 23 * 60, true, 40));
    }

    [Fact]
    public void Toppling_a_golem_gives_stone_ore_crystal_and_achievements()
    {
        var s = GameState.NewGame(5);
        var ev = new List<GameEvent>();
        int stone = s.Inventory.Count("stone"), crystal = s.Inventory.Count("crystal");
        s.MonsterDefeated(MonsterKind.Golem, ev);
        Assert.True(s.Inventory.Count("stone") >= stone + 15);
        Assert.True(s.Inventory.Count("crystal") >= crystal + 1);
        Assert.Equal(1, s.Counter(Achievements.Golems));
        Assert.Contains(Achievements.All, a => a.Id == "giantfeller");
    }

    [Fact]
    public void A_toppled_golem_stays_toppled_after_saving()
    {
        var (s, b, _) = GoInto(BuildingKind.Crypt);
        s.BossesBeaten.Add(b.Id);
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.Contains(b.Id, back.BossesBeaten);
    }

    [Fact]
    public void Ruins_from_before_they_grew_are_built_afresh_unless_the_farmer_is_inside()
    {
        var (s, b, _) = GoInto(BuildingKind.Castle);
        // An old castle, the size they used to be.
        s.Interiors[b.Id] = new World(46, 30, 0) { BuildingId = b.Id, Theme = Dungeons.CastleTheme };
        s.GoOutside();

        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.False(back.Interiors.ContainsKey(b.Id));
        var rebuilt = back.InteriorOf(back.Outdoors.BuildingById(b.Id)!);
        Assert.Equal(Dungeons.InteriorSize(true).W, rebuilt.Width);
        Assert.Contains(rebuilt.Lairs, l => Monsters.IsVaultBoss(l.Kind));

        // Saved standing inside the old one: it stays as it was, so the farmer isn't stuck in a wall.
        var kept = SaveSystem.FromData(SaveSystem.ToData(s, new SavedSpot(b.Id, 100, 100)));
        Assert.Equal(46, kept.Interiors[b.Id].Width);
    }
}
