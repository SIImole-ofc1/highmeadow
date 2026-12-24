namespace Highmeadow.Core;

/// <summary>
/// A place to go away to for a day, with one of the four: what it's called (its picture has the same name), when it's at its
/// best, what she says when the farmer picks it, what the two of them say there, and what they bring home from it.
/// </summary>
public sealed record Trip(string Id, string Title, string When, Season[] Seasons, string Offer, string[] Say, Reply[] Replies, string[] End, string Gift, int Count = 1);

/// <summary>Going away with one of the four: the eleven places she'd like to see, and how she talks about going.</summary>
public sealed record Travels(string Key)
{
    /// <summary>What sort of places they are, for the front of her pages in the album.</summary>
    public required string Dream { get; init; }
    /// <summary>Asked to come away for a day: one of these, and then there are places to pick from.</summary>
    public required string[] Where { get; init; }
    /// <summary>The same when she's been everywhere she wanted to go: back to one of them.</summary>
    public required string Again { get; init; }
    /// <summary>It's too late in the day; and it's too soon after the last time.</summary>
    public required string TooLate { get; init; }
    public required string TooSoon { get; init; }
    /// <summary>The farmer thinks better of it.</summary>
    public required string Another { get; init; }
    /// <summary>It's another time of year there than here.</summary>
    public required string Far { get; init; }
    public required Trip[] Trips { get; init; }
}

/// <summary>
/// Travelling with whoever the farmer is going out with: every few days, for a day, to one of the places she'd like to see.
/// Each place is a picture, and a photograph of the two of them in it goes into the album, which stays the farmer's own
/// whatever becomes of the two.
/// </summary>
public static partial class Journeys
{
    /// <summary>Days from one time to the next; when the coach leaves at the latest; and how long the two are away.</summary>
    public const int Every = 3, LeaveBy = 15 * 60, Away = 5 * 60;
    /// <summary>How many places she names at a time.</summary>
    public const int AtATime = 3;

    static Season[] Sp => new[] { Season.Spring };
    static Season[] Su => new[] { Season.Summer };
    static Season[] Fa => new[] { Season.Fall };
    static Season[] Wi => new[] { Season.Winter };
    static Season[] SpSu => new[] { Season.Spring, Season.Summer };
    static Season[] FaWi => new[] { Season.Fall, Season.Winter };
    static Season[] SpFa => new[] { Season.Spring, Season.Fall };
    static Season[] SuFa => new[] { Season.Summer, Season.Fall };
    static Season[] Mild => new[] { Season.Spring, Season.Summer, Season.Fall };
    static Season[] Always => new[] { Season.Spring, Season.Summer, Season.Fall, Season.Winter };

    /// <summary>In the order of the album, and of the pictures.</summary>
    public static readonly IReadOnlyList<Travels> All = new[] { Marigold(), Hanne(), Ilse(), Vesna() };
    public static readonly int Places = All.Sum(t => t.Trips.Length);

    public static Travels? Of(Villager? v) => v?.Folk == null ? null : All.FirstOrDefault(t => t.Key == v.Folk);
    public static Trip? ById(string id) => All.SelectMany(t => t.Trips).FirstOrDefault(t => t.Id == id);

    static int Today(GameState s) => s.Clock.TotalDays + 1;

    /// <summary>The two of them have been there: on which day (counted from 1), or 0.</summary>
    public static int Seen(Villager? v, Trip t) => v?.Bond.Trips.GetValueOrDefault(t.Id) ?? 0;

    /// <summary>How many of the places the farmer has seen, with whomever.</summary>
    public static int SeenInAll(GameState s) => s.Villagers.Sum(v => Of(v)?.Trips.Count(t => Seen(v, t) > 0) ?? 0);
    /// <summary>And at the most with one of them.</summary>
    public static int SeenWithOne(GameState s) => s.Villagers.Select(v => Of(v)?.Trips.Count(t => Seen(v, t) > 0) ?? 0).DefaultIfEmpty(0).Max();

    /// <summary>The day it was, as it's written under a photograph.</summary>
    public static string DateOf(int day)
    {
        int n = Math.Max(0, day - 2);   // (days are counted from 1, and TotalDays starts with 1 on the first of spring)
        return $"{Season(n)} {n % GameClock.DaysPerSeason + 1}, year {n / (GameClock.DaysPerSeason * 4) + 1}";
        static Season Season(int n) => (Season)(n / GameClock.DaysPerSeason % 4);
    }

    /// <summary>How many days until she'd like to go away again; 0 if she would now.</summary>
    public static int DaysToGo(GameState s, Villager v) => v.Bond.Days.TryGetValue("trip", out int last) ? Math.Clamp(last + Every - Today(s), 0, Every) : 0;

    /// <summary>The two could set off now.</summary>
    public static bool Can(GameState s, Villager v) => Together(s, v) && DaysToGo(s, v) == 0 && InTime(s);
    static bool Together(GameState s, Villager v) => Of(v) != null && Courting.Together(v) && v.Bond.Hurt == 0;
    static bool InTime(GameState s) => s.Clock.Minutes is >= GameClock.DayStart and < LeaveBy;

    /// <summary>What she says if it can't be now, or null if it can.</summary>
    public static string? WhyNot(GameState s, Villager v)
    {
        if (Of(v) is not { } t || Can(s, v)) return null;
        int days = DaysToGo(s, v);
        return days > 0 ? t.TooSoon.Replace("{days}", days == 1 ? "tomorrow" : $"in {(days == 2 ? "two" : days == 3 ? "three" : days.ToString())} days") : t.TooLate;
    }

    /// <summary>
    /// The places she names today: those not seen yet come first, and among them those that are at their best now; asking
    /// twice on a day doesn't change them. Once she has been everywhere, it's three that are longest ago.
    /// </summary>
    public static List<Trip> Offers(GameState s, Villager v)
    {
        if (Of(v) is not { } t) return new();
        var rng = new Random(Seeds.Mix(s.Seed, Today(s), 7100 + v.Id));
        return t.Trips.Select(x => (Trip: x, Luck: rng.Next(1000)))
            .OrderBy(x => Seen(v, x.Trip) > 0 ? 1 : 0)
            .ThenBy(x => x.Trip.Seasons.Contains(s.Clock.Season) ? 0 : 1)
            .ThenBy(x => Seen(v, x.Trip))
            .ThenBy(x => x.Luck)
            .Take(AtATime).Select(x => x.Trip).ToList();
    }

    /// <summary>How she takes it when she's asked to come away.</summary>
    public static string Where(GameState s, Villager v)
    {
        var t = Of(v)!;
        return t.Trips.All(x => Seen(v, x) > 0) ? t.Again : t.Where[Today(s) % t.Where.Length];
    }

    /// <summary>What she says when a place has been picked.</summary>
    public static string[] Off(GameState s, Villager v, Trip trip) =>
        trip.Seasons.Contains(s.Clock.Season) ? new[] { trip.Offer } : new[] { trip.Offer, Of(v)!.Far.Replace("{season}", s.Clock.Season.ToString().ToLowerInvariant()) };

    /// <summary>The trip as a scene to be played. (There's something to bring home from it only the first time.)</summary>
    public static HeartScene Scene(Villager v, Trip t) =>
        new("trip:" + t.Id, 0, t.Title, t.When, t.Title, t.Offer, t.Say, t.Replies, t.End, Seen(v, t) > 0 ? null : t.Gift, t.Count);

    /// <summary>
    /// Home again: the photograph's in the album, the two know each other better, and a day off has done the farmer good.
    /// skip: it's that much later now (not when others are playing in the same valley, whose day it is, too). False if the
    /// present didn't fit in the bag and she keeps it for now.
    /// </summary>
    public static bool Finish(GameState s, Villager v, Trip t, int reply, bool skip, List<GameEvent> ev)
    {
        bool first = Seen(v, t) == 0;
        v.Bond.Days["trip"] = Today(s);
        if (first) v.Bond.Trips[t.Id] = Today(s);
        int points = reply >= 0 && reply < t.Replies.Length ? t.Replies[reply].Points : 3;
        s.Befriend(v, first ? points : Math.Min(2, points));
        if (first) s.Bump(Achievements.Travels);
        s.GainXp(first ? 40 : 12, 0, 0, ev);
        s.Health = s.MaxHealth;
        s.Energy = Math.Min(s.MaxEnergy, s.Energy + s.MaxEnergy * 0.5f);
        if (skip) s.Clock.Minutes = Math.Max(s.Clock.Minutes, Math.Min(s.Clock.Minutes + Away, LeaveBy + Away));
        return !first || Bonds.Hand(s, v, t.Gift, t.Count, ev);
    }
}
