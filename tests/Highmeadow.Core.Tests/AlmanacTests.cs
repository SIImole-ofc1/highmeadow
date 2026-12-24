using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class AlmanacTests
{
    [Fact]
    public void Everybodys_birthday_is_in_the_calendar_once_a_year()
    {
        var s = GameState.NewGame(42);
        var found = new List<string>();
        foreach (var season in Enum.GetValues<Season>())
            for (int day = 1; day <= GameClock.DaysPerSeason; day++)
                found.AddRange(Almanac.On(s, 1, season, day).Where(n => n.Kind == DayMark.Birthday).Select(n => n.Folk!));
        Assert.Equal(s.Everybody.Where(v => v.Folk != null && !v.Passing).Select(v => v.Folk!).Order(), found.Order());
        Assert.True(found.Count >= 10);
    }

    [Fact]
    public void Its_days_are_the_clocks_days()
    {
        var s = GameState.NewGame(42);
        for (int i = 0; i < 130; i++)
        {
            Assert.Equal(s.Clock.TotalDays, Almanac.Total(s.Clock.Year, s.Clock.Season, s.Clock.Day));
            s.Clock.NextDay();
        }
    }

    [Fact]
    public void It_knows_when_the_seasons_turn_and_what_there_is_to_do_before()
    {
        var s = GameState.NewGame(42);
        foreach (var season in Enum.GetValues<Season>())
        {
            Assert.Contains(Almanac.On(s, 2, season, 1), n => n.Title == $"{season} begins");
            Assert.Contains(Almanac.On(s, 2, season, 22), n => n.Kind == DayMark.Seeds && n.Text.Contains(season.Next().ToString().ToLowerInvariant()));
            Assert.Contains(Almanac.On(s, 2, season, 28), n => n.Kind == DayMark.Season);
        }
        // Bruno has them that very day, and not the day before.
        s.Somebody("bruno")!.Standing.Rank = 2;
        bool Summer() => s.ShopStock().Any(d => CropDb.All.FirstOrDefault(c => c.SeedId == d.Id) is { } c && !c.GrowsIn(Season.Spring));
        while (s.Clock.Day < 21) s.Clock.NextDay();
        Assert.False(Summer());
        s.Clock.NextDay();
        Assert.True(Summer());
    }

    [Fact]
    public void What_is_sown_is_ripe_on_the_day_it_says_if_its_watered()
    {
        var s = GameState.NewGame(42);
        int at = Array.FindIndex(s.Outdoors.Crops, c => c == null);
        var def = CropDb.All.First(c => c.Seasons.Contains(Season.Spring) && c.StageDays.Sum() <= 10);
        var crop = s.Outdoors.Crops[at] = new Crop(def.Id);
        var (day, crops) = Assert.Single(Almanac.Harvests(s), h => h.Value.Any(c => c.Crop == def));
        Assert.Contains(crops, c => c.Count >= 1);
        Assert.Contains(Almanac.On(s, 1, Season.Spring, day, Almanac.Harvests(s)), n => n.Kind == DayMark.Crops && n.Text.Contains(def.Name));
        int days = 0;
        for (; !crop.IsMature; days++) crop.Grow();
        Assert.Equal(day, s.Clock.TotalDays + days);
        // What the season's end kills isn't promised.
        while (s.Clock.Day < 27) s.Clock.NextDay();
        s.Outdoors.Crops[at] = new Crop(CropDb.All.First(c => c.Seasons.SequenceEqual(new[] { Season.Spring }) && c.StageDays.Sum() > 3).Id);
        Assert.DoesNotContain(Almanac.Harvests(s), h => h.Key > 28);
    }

    [Fact]
    public void The_day_you_got_together_comes_round_every_season()
    {
        var s = GameState.NewGame(42);
        s.Somebody("vesna")!.Bond.Since = 5;
        Assert.DoesNotContain(Almanac.On(s, 1, Season.Spring, 5), n => n.Kind == DayMark.Together);
        Assert.Contains(Almanac.On(s, 1, Season.Summer, 5), n => n.Title == "A season with Vesna");
        Assert.Contains(Almanac.On(s, 2, Season.Spring, 5), n => n.Title == "A year with Vesna");
        Assert.DoesNotContain(Almanac.On(s, 2, Season.Spring, 6), n => n.Kind == DayMark.Together);
    }
}
