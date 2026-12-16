using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Achievements: counting, reaching each one once, and keeping them with the world.</summary>
public class AchievementTests
{
    [Fact]
    public void Every_achievement_has_a_unique_id_and_a_reachable_goal()
    {
        var s = GameState.NewGame(3);
        Assert.Equal(Achievements.All.Count, Achievements.All.Select(a => a.Id).Distinct().Count());
        foreach (var a in Achievements.All)
        {
            var (_, goal) = a.Progress(s);
            Assert.True(goal >= 1, a.Id);
            Assert.False(string.IsNullOrWhiteSpace(a.Name), a.Id);
            Assert.True(a.Icon.StartsWith("wheel:") || ItemDb.Exists(a.Icon), $"{a.Id} icon {a.Icon}");
        }
    }

    [Fact]
    public void A_new_world_starts_with_none_earned()
    {
        var s = GameState.NewGame(4);
        Assert.Empty(Achievements.CheckNew(s));
        Assert.Empty(s.Achieved);
    }

    [Fact]
    public void Planting_earns_first_sprout_once()
    {
        var s = GameState.NewGame(5);
        Achievements.Observe(s, new[] { new GameEvent(Fx.Plant, 1, 1) });
        var got = Achievements.CheckNew(s);
        Assert.Contains(got, a => a.Id == "first_sprout");
        Assert.Equal(s.Clock.TotalDays, s.Achieved["first_sprout"]);
        Achievements.Observe(s, new[] { new GameEvent(Fx.Plant, 2, 1) });
        Assert.DoesNotContain(Achievements.CheckNew(s), a => a.Id == "first_sprout");
    }

    [Fact]
    public void Crops_and_wild_things_are_counted_apart()
    {
        var s = GameState.NewGame(6);
        Achievements.Observe(s, new[]
        {
            new GameEvent(Fx.Harvest, 0, 0, ItemId: "carrot", Amount: 3),
            new GameEvent(Fx.Harvest, 0, 0, ItemId: "wild_berries", Amount: 2),
            new GameEvent(Fx.Craft, 0, 0, ItemId: "veggie_stew", Amount: 1),
            new GameEvent(Fx.Craft, 0, 0, ItemId: "chest", Amount: 1),
        });
        Assert.Equal(3, s.Counter(Achievements.Harvested));
        Assert.Equal(3, s.Counter("crop:carrot"));
        Assert.Equal(1, s.Counter(Achievements.Foraged));
        Assert.Equal(1, s.Counter(Achievements.Cooked));
        Assert.Equal(1, s.Counter(Achievements.Crafted));
    }

    [Fact]
    public void Gold_on_hand_and_staying_up_late_count_too()
    {
        var s = GameState.NewGame(7);
        s.Gold = 100000;
        s.Clock.Minutes = 24 * 60 + 10;
        var got = Achievements.CheckNew(s).Select(a => a.Id).ToList();
        Assert.Contains("nest_egg", got);
        Assert.Contains("night_owl", got);
    }

    [Fact]
    public void Every_place_in_the_valley_can_be_visited()
    {
        var s = GameState.NewGame(1234);
        var keys = Achievements.PlaceKeys(s.Outdoors.Layout);
        Assert.True(keys.Count >= 5, $"only {keys.Count} places");
        Assert.Contains(keys, k => k.StartsWith("village:"));
        foreach (var k in keys) s.Visited.Add(k);
        var got = Achievements.CheckNew(s).Select(a => a.Id).ToList();
        Assert.Contains("wanderer", got);
    }

    [Fact]
    public void The_explorer_sees_six_villages_and_every_kind_of_land()
    {
        var s = GameState.NewGame(1235);
        foreach (var b in Enum.GetValues<Biome>()) s.Visited.Add("land:" + b);
        for (int i = 0; i < Achievements.ExplorerVillages - 1; i++) s.Visited.Add("village:V" + i);
        Assert.DoesNotContain("explorer", Achievements.CheckNew(s).Select(a => a.Id));
        s.Visited.Add("village:Last");
        Assert.Contains("explorer", Achievements.CheckNew(s).Select(a => a.Id));
    }

    [Fact]
    public void Progress_and_earned_achievements_are_saved_with_the_world()
    {
        var s = GameState.NewGame(8);
        s.Bump(Achievements.Trees, 7);
        s.Visited.Add("land:Meadow");
        s.Bump(Achievements.Planted);
        Achievements.CheckNew(s);
        var path = Path.Combine(Path.GetTempPath(), $"highmeadow-test-{Guid.NewGuid():N}.json");
        try
        {
            SaveSystem.Save(s, path);
            var l = SaveSystem.Load(path);
            Assert.Equal(7, l.Counter(Achievements.Trees));
            Assert.Contains("land:Meadow", l.Visited);
            Assert.True(l.Achieved.ContainsKey("first_sprout"));
            Assert.Empty(Achievements.CheckNew(l));   // nothing earned twice after loading
        }
        finally
        {
            File.Delete(path);
        }
    }
}
