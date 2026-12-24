namespace Highmeadow.Core;

public enum DayMark { Season, Birthday, Fireworks, Together, Merchant, Seeds, Present, Crops, Moon }

/// <summary>Something there is to know about a day: what it's called, a sentence about it, and whose day or which thing it is.</summary>
public sealed record DayNote(DayMark Kind, string Title, string Text, string? Folk = null, string? Icon = null);

/// <summary>
/// What the calendar knows: birthdays, when the seasons turn, fireworks, the days that belong to the farmer and their
/// sweetheart, and when what's in the beds will be ripe.
/// </summary>
public static class Almanac
{
    /// <summary>The number of a day, counted as <see cref="GameClock.TotalDays"/> does.</summary>
    public static int Total(int year, Season season, int day) => ((year - 1) * 4 + (int)season) * GameClock.DaysPerSeason + day;

    /// <summary>
    /// When the crops in the fields are ripe, by the number of the day, if they're watered every day. What won't live to see it,
    /// because the season's over first, isn't in it.
    /// </summary>
    public static Dictionary<int, List<(CropDef Crop, int Count)>> Harvests(GameState s)
    {
        var found = new Dictionary<(int Day, string Crop), int>();
        int today = s.Clock.TotalDays, last = today - s.Clock.Day + GameClock.DaysPerSeason;
        foreach (var c in s.Outdoors.Crops)
        {
            if (c == null || c.Dead) continue;
            int left = c.IsMature ? 0 : c.Def.StageDays.Skip(c.Stage).Sum() - c.DaysInStage;
            if (today + left > last && !c.Def.Seasons.Contains(s.Clock.Season.Next())) continue;
            var key = (today + Math.Max(0, left), c.CropId);
            found[key] = found.GetValueOrDefault(key) + 1;
        }
        return found.GroupBy(f => f.Key.Day).ToDictionary(g => g.Key, g => g.OrderByDescending(f => f.Value).Select(f => (CropDb.Get(f.Key.Crop), f.Value)).ToList());
    }

    /// <summary>Everybody with a birthday on a day: the people of the village, and the witch.</summary>
    public static IEnumerable<Villager> Birthdays(GameState s, Season season, int day) =>
        s.Everybody.Where(v => v.Folk != null && !v.Passing && Bonds.BirthdayOf(v) == (season, day));

    public static List<DayNote> On(GameState s, int year, Season season, int day, IReadOnlyDictionary<int, List<(CropDef Crop, int Count)>>? harvests = null)
    {
        var notes = new List<DayNote>();
        int total = Total(year, season, day), today = s.Clock.TotalDays;
        foreach (var v in Birthdays(s, season, day))
            notes.Add(new(DayMark.Birthday, $"{v.Name}'s birthday", total < today ? "It's been." : $"A present counts three times as much {(total == today ? "today" : "that day")}, and it's welcome even if you've given two this week.", v.Folk));
        if (Courting.Sweetheart(s) is { } dear && total > dear.Bond.Since && (total - dear.Bond.Since) % GameClock.DaysPerSeason == 0)
        {
            int n = (total - dear.Bond.Since) / GameClock.DaysPerSeason;
            notes.Add(new(DayMark.Together, n == 1 ? $"A season with {dear.Name}" : n % 4 == 0 ? $"{(n == 4 ? "A year" : $"{n / 4} years")} with {dear.Name}" : $"{n} seasons with {dear.Name}", "Take her for a walk, or away for the day.", dear.Folk));
        }
        if (day == 1) notes.Add(new(DayMark.Season, $"{season} begins", season switch
        {
            Season.Spring => "The snow melts in the first few days. Sow early: spring is short.",
            Season.Summer => "Long days and short nights. What likes the heat goes in now.",
            Season.Fall => "The nights get longer. For most of what grows it's the last chance.",
            _ => "Only a few things grow in the snow. A campfire or a greenhouse keeps a bed warm.",
        }));
        if (day == GameClock.DaysPerSeason) notes.Add(new(DayMark.Season, $"The last day of {season.ToString().ToLowerInvariant()}", $"Pick what's ripe: whatever doesn't grow in {season.Next().ToString().ToLowerInvariant()} is gone tomorrow."));
        if (day == GameClock.DaysPerSeason - 6) notes.Add(new(DayMark.Seeds, "Seeds for next season", $"From today Bruno has the seeds for {season.Next().ToString().ToLowerInvariant()}, too.", null, "starmelon_seeds"));
        if (VillageWorks.Done(s, VillageWorks.Fireworks) && day % VillageWorks.FeteEvery == 0)
            notes.Add(new(DayMark.Fireworks, "Fireworks", "Over the fountain, from nine till ten. Everybody pays a tenth more all day.", Icon: "star_globe"));
        if (season == Season.Winter && day == 25) notes.Add(new(DayMark.Present, "A present under the tree", "Set up a Christmas tree, and look under it from today on.", Icon: "winter_tree"));
        if (total == today && s.Merchant is { } m) notes.Add(new(DayMark.Merchant, $"{m.Name} is on the road", $"With a wagon full of clothes, from {GameClock.FormatTime(MerchantVisit.Arrives)} to {GameClock.FormatTime(MerchantVisit.Leaves)}."));
        if (harvests != null && harvests.TryGetValue(total, out var ripe))
            notes.Add(new(DayMark.Crops, total == today ? "Ripe today" : "Ripe, if you water", string.Join(", ", ripe.Take(4).Select(r => $"{r.Count} {r.Crop.Name}")) + (ripe.Count > 4 ? " and more" : "") + ".", Icon: ripe[0].Crop.Id));
        if (day == 15) notes.Add(new(DayMark.Moon, "Full moon", "The brightest night of the season."));
        return notes;
    }
}
