using System.Text.RegularExpressions;
using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Going away for a day with a sweetheart: where to, how often, what's brought home, and the album.</summary>
public class JourneyTests
{
    static (GameState S, Villager V) Couple(string key)
    {
        var s = GameState.NewGame(4321);
        var v = s.Villagers.Single(x => x.Folk == key);
        v.Friendship = 85;
        Courting.Begin(s, v);
        s.Clock.Minutes = 9 * 60;
        return (s, v);
    }

    static IEnumerable<string> Spoken(Travels t) => t.Where.Append(t.Again).Append(t.TooLate).Append(t.TooSoon).Append(t.Another).Append(t.Far)
        .Concat(t.Trips.SelectMany(x => x.Say.Concat(x.End).Append(x.Offer).Concat(x.Replies.SelectMany(r => r.Answer))));

    [Fact]
    public void There_are_eleven_places_for_each_of_the_four_and_all_that_belongs_to_them()
    {
        Assert.Equal(Courting.All.Select(c => c.Key).OrderBy(k => k), Journeys.All.Select(t => t.Key).OrderBy(k => k));
        Assert.Equal(44, Journeys.Places);
        var trips = Journeys.All.SelectMany(t => t.Trips).ToList();
        Assert.Equal(44, trips.Select(t => t.Id).Distinct().Count());
        Assert.Equal(44, trips.Select(t => t.Title).Distinct().Count());
        Assert.All(Journeys.All, t => Assert.Equal(11, t.Trips.Length));
        foreach (var t in trips)
        {
            Assert.True(ItemDb.Exists(t.Gift) && !ItemDb.IsUnique(t.Gift) && t.Count > 0, t.Title);
            Assert.InRange(ItemDb.Get(t.Gift).SellPrice * t.Count, 1, 1900);
            Assert.True(t.Say.Length >= 2 && t.End.Length >= 1 && t.Replies.Length == 3 && t.Seasons.Length > 0, t.Title);
            Assert.All(t.Replies, r => Assert.True(r.Points is >= 4 and <= 6 && r.Answer.Length > 0 && r.Label.Length is > 2 and < 70 && !r.Label.Contains('{'), r.Label));
            Assert.Same(t, Journeys.ById(t.Id));
        }
    }

    [Fact]
    public void Every_line_is_said_only_once_and_the_game_knows_the_faces_in_it()
    {
        var lines = Journeys.All.SelectMany(Spoken).ToList();
        // (A long silence may come twice.)
        var said = lines.Where(l => l.Count(char.IsLetter) > 12).ToList();
        Assert.Equal(said.Count, said.Distinct().Count());
        var moods = Enum.GetNames<Mood>().Select(m => m.ToLowerInvariant()).ToHashSet();
        var others = new Regex(@"\b(husband|boyfriend|fianc|engaged|married|admirer|my ex)\b", RegexOptions.IgnoreCase);
        foreach (string line in lines)
        {
            Assert.False(others.IsMatch(line), line);
            foreach (Match m in Regex.Matches(line, @"\{([^}]*)\}"))
                Assert.True(moods.Contains(m.Groups[1].Value) || m.Groups[1].Value is "days" or "season", line);
        }
        Assert.All(Journeys.All, t => Assert.True(t.TooSoon.Contains("{days}") && t.Far.Contains("{season}")));
    }

    [Fact]
    public void Only_a_sweetheart_goes_away_with_the_farmer_by_day_and_every_third_day()
    {
        var (s, v) = Couple("marigold");
        var ev = new List<GameEvent>();
        Assert.True(Journeys.Can(s, v));
        Assert.Null(Journeys.WhyNot(s, v));
        Assert.False(Journeys.Can(s, s.Somebody("hanne")!));
        Assert.False(Journeys.Can(s, s.Somebody("tobiah")!));
        s.Clock.Minutes = 16 * 60;
        Assert.False(Journeys.Can(s, v));
        Assert.Equal(Journeys.Of(v)!.TooLate, Journeys.WhyNot(s, v));
        s.Clock.Minutes = 10 * 60;
        var trip = Journeys.Offers(s, v)[0];
        Assert.True(Journeys.Finish(s, v, trip, 0, skip: true, ev));
        Assert.Equal(15 * 60, s.Clock.Minutes);
        Assert.Equal((1, 1), (Journeys.SeenInAll(s), s.Counter(Achievements.Travels)));
        Assert.True(s.Inventory.Slots.Any(st => st?.Id == trip.Gift));
        s.Clock.Minutes = 10 * 60;
        Assert.False(Journeys.Can(s, v));
        Assert.Contains("in three days", Journeys.WhyNot(s, v));
        s.Clock.NextDay();
        s.Clock.NextDay();
        Assert.Contains("tomorrow", Journeys.WhyNot(s, v));
        s.Clock.NextDay();
        Assert.True(Journeys.Can(s, v));
        // Not with somebody who's been hurt.
        Courting.FoundOut(s, v, s.Somebody("hanne")!);
        Assert.False(Journeys.Can(s, v));
        // The photograph stays.
        Assert.Equal(1, Journeys.SeenInAll(s));
        // With friends in the valley the day isn't moved on.
        var (s2, v2) = Couple("ilse");
        Journeys.Finish(s2, v2, Journeys.Offers(s2, v2)[0], 1, skip: false, ev);
        Assert.Equal(9 * 60, s2.Clock.Minutes);
    }

    [Theory]
    [InlineData("marigold")]
    [InlineData("hanne")]
    [InlineData("ilse")]
    [InlineData("vesna")]
    public void She_names_three_places_new_ones_first_until_the_album_is_full(string key)
    {
        var (s, v) = Couple(key);
        var ev = new List<GameEvent>();
        for (int n = 0; n < 11; n++)
        {
            var offers = Journeys.Offers(s, v);
            Assert.Equal(offers, Journeys.Offers(s, v));
            Assert.Equal(3, offers.Distinct().Count());
            int fresh = Journeys.Of(v)!.Trips.Count(t => Journeys.Seen(v, t) == 0);
            Assert.Equal(Math.Min(3, fresh), offers.Count(t => Journeys.Seen(v, t) == 0));
            // What's at its best now comes before what isn't.
            if (Journeys.Of(v)!.Trips.Any(t => Journeys.Seen(v, t) == 0 && t.Seasons.Contains(s.Clock.Season))) Assert.Contains(s.Clock.Season, offers[0].Seasons);
            Assert.NotNull(Journeys.Scene(v, offers[0]).Gift);
            Journeys.Finish(s, v, offers[0], n % 3, skip: true, ev);
            Assert.Null(Journeys.Scene(v, offers[0]).Gift);
            for (int d = 0; d < Journeys.Every; d++) s.Clock.NextDay();
            s.Clock.Minutes = 8 * 60;
        }
        Assert.Equal(11, Journeys.SeenWithOne(s));
        Assert.Equal(Journeys.Of(v)!.Again, Journeys.Where(s, v));
        int before = s.Inventory.Slots.Sum(st => st?.Count ?? 0);
        Journeys.Finish(s, v, Journeys.Offers(s, v)[0], 0, skip: true, ev);
        Assert.Equal((before, 11), (s.Inventory.Slots.Sum(st => st?.Count ?? 0), Journeys.SeenInAll(s)));
    }

    [Fact]
    public void The_date_under_a_photograph_is_the_day_it_was_taken_and_its_kept_with_the_game()
    {
        var (s, v) = Couple("vesna");
        s.Clock.SetTo(2, Season.Fall, 12, 9 * 60, 0);
        var trip = Journeys.Offers(s, v)[0];
        Journeys.Finish(s, v, trip, 0, skip: true, new());
        Assert.Equal("Fall 12, year 2", Journeys.DateOf(Journeys.Seen(v, trip)));
        var json = System.Text.Json.JsonSerializer.Serialize(v.Bond);
        var back = System.Text.Json.JsonSerializer.Deserialize<Bond>(json)!;
        Assert.Equal(v.Bond.Trips, back.Trips);
        Assert.True(new Bond { Trips = { ["tulips"] = 5 } }.Any);
    }
}
