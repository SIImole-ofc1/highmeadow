using Highmeadow.Audio.Music;
using Highmeadow.Core;
using Highmeadow.Engine;
using Highmeadow.Play;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Highmeadow.Scenes;

/// <summary>
/// The bot reads the guide from the first chapter to the last, leafs through the calendar, has every description in the game measured against the room it
/// has, and listens whether the music goes with what's going on: rain, a walk with somebody, and when that's over.
/// </summary>
public sealed partial class PlayScene
{
    /// <summary>For a picture: the guide is read this many rows down, as soon as it's known how long the chapter is.</summary>
    int _devGuide;

    IEnumerable<float> BotGuide()
    {
        if (_s.World.IsInterior) yield break;
        // Opened with its key, at the first chapter, and read with the arrows from one end to the other.
        foreach (var x in BotPress(Keys.U)) yield return x;
        foreach (var x in WaitForMode(Mode.Backpack, 4)) yield return x;
        yield return 1;
        BotCheck(_mode == Mode.Backpack && _backpack.OpenTab == Backpack.Tab.Guide, $"U opens the guide ({_mode}, {_backpack.OpenTab})");
        BotCheck(_backpack.GuideAt.Id == Guide.All[0].Id, $"at the first chapter ({_backpack.GuideAt.Id})");
        BotPicture("guide_start");
        var seen = new List<string>();
        var empty = new List<string>();
        for (int step = 0; step < 400; step++)
        {
            yield return 0.3f;
            var (id, high, scroll) = _backpack.GuideAt;
            if (!seen.Contains(id))
            {
                seen.Add(id);
                if (high < 50) empty.Add($"{id} ({high})");
                if (id is "love" or "boss" or "bosses" or "called" or "keys") BotPicture("guide_" + id);
            }
            if (id == Guide.All[^1].Id && _backpack.GuideAt.Scroll * 10 + 10 >= high - 220) break;
            foreach (var x in BotPress(Keys.Right)) yield return x;
        }
        BotCheck(seen.SequenceEqual(Guide.All.Select(p => p.Id)), $"read on from the first of its {Guide.All.Count} chapters to the last ({seen.Count})");
        var bare = Guide.All.Where(p => ReferenceEquals(Art.Sprites.Icon(p.Icon), Art.Sprites.Icon("stone"))).Select(p => p.Id).ToList();
        BotCheck(bare.Count == 0, $"each with a picture of its own {string.Join(", ", bare)}");
        BotCheck(empty.Count == 0, $"and there's something in each of them {string.Join(", ", empty)}");
        foreach (var x in BotPress(Keys.Down)) yield return x;
        yield return 0.4f;
        BotCheck(_backpack.GuideAt.Id == Guide.All[0].Id, "down from the last is the first again");
        foreach (var x in BotPress(Keys.U)) yield return x;
        foreach (var x in WaitForMode(Mode.Playing, 4)) yield return x;
        BotCheck(_mode == Mode.Playing, $"and U shuts it ({_mode})");

        // The calendar: today's ringed, the arrows go from day to day and on into the next season, and somebody's birthday is in it.
        foreach (var x in BotPress(Keys.X)) yield return x;
        foreach (var x in WaitForMode(Mode.Calendar, 4)) yield return x;
        yield return 0.6f;
        var here = (_s.Clock.Season, _s.Clock.Year, _s.Clock.Day);
        BotCheck(_mode == Mode.Calendar && _calendar.At == here, $"X opens the calendar at today ({_calendar.At})");
        BotPicture("calendar");
        foreach (var x in BotPress(Keys.Right)) yield return x;
        yield return 0.2f;
        var next = here.Day == GameClock.DaysPerSeason ? 1 : here.Day + 1;
        BotCheck(_calendar.At.Day == next, $"right is the day after ({_calendar.At})");
        for (int i = 0; i < 4; i++)
        {
            var from = _calendar.At.Season;
            foreach (var x in BotPress(Keys.E)) yield return x;
            yield return 0.6f;
            if (_calendar.At.Season != from.Next()) BotCheck(false, $"E turns {from} over to {_calendar.At}");
        }
        BotCheck(_calendar.At == (here.Season, here.Year + 1, next), $"E turns the sheets: four of them are a year ({_calendar.At})");
        var born = Enum.GetValues<Season>().Sum(q => Enumerable.Range(1, GameClock.DaysPerSeason).Count(d => Almanac.On(_s, here.Year, q, d).Any(n => n.Kind == DayMark.Birthday)));
        BotCheck(born >= 8, $"there's a birthday on {born} days of the year");
        foreach (var x in BotPress(Keys.X)) yield return x;
        foreach (var x in WaitForMode(Mode.Playing, 4)) yield return x;
        BotCheck(_mode == Mode.Playing, $"and X hangs it back on the wall ({_mode})");

        // Every description there is, against the room it has.
        var tooLong = TextFit.TooLong(_settings);
        foreach (var t in tooLong.Take(60)) Console.WriteLine("bot: too long  " + t);
        BotCheck(tooLong.Count == 0, $"every description fits where it's shown ({tooLong.Count} don't)");

        // How to win somebody: her page says what to do next, whatever that is, all the way to being together.
        foreach (var v in _s.Everybody.Where(v => Courting.Of(v) != null))
            BotCheck(Courting.Next(_s, v).Length > 10, $"{v.Name}: {Courting.Next(_s, v)}");

        // The music goes with it all.
        if (!_g.Audio.Works) yield break;
        var sky = _s.Weather;
        int minutes = _s.Clock.Minutes;
        _s.Clock.Minutes = 11 * 60;
        _s.Weather = Weather.Sunny;
        IEnumerable<float> Until(Func<bool> done, float most)
        {
            for (float t = 0; t < most && !done(); t += 0.25f) yield return 0.25f;
        }
        yield return 2;
        string dry = _g.Audio.Setting ?? "nothing";
        _s.Weather = Weather.Rain;
        foreach (var x in Until(() => _g.Audio.Setting == "rain" && _g.Audio.NowPlaying is { } n && Calm(n), 40)) yield return x;
        BotCheck(_g.Audio.Setting == "rain" && _g.Audio.NowPlaying is { } wet && Calm(wet), $"when it begins to rain the music turns calm (from {dry} to {_g.Audio.Setting}: \"{_g.Audio.NowPlaying?.Name}\", {_g.Audio.NowPlaying?.Bpm} bpm)");

        DevFriend("vesna", 8);
        var a = _villagerActors.First(o => o.Data.Folk == "vesna");
        StartWalk(a);
        foreach (var x in Until(() => _g.Audio.Setting is { } on && on.StartsWith("with:vesna") && Hers(), 40)) yield return x;
        BotCheck(_g.Audio.Setting is { } with && with.StartsWith("with:vesna") && Hers(), $"out with Vesna it's hers ({_g.Audio.Setting}: \"{_g.Audio.NowPlaying?.Name}\")");
        EndWalk(null);
        _s.Weather = Weather.Sunny;
        foreach (var x in Until(() => _g.Audio.Setting is { } on && !on.StartsWith("with") && on != "rain" && !Hers(), 40)) yield return x;
        BotCheck(_g.Audio.Setting is { } after && !after.StartsWith("with") && !Hers(), $"and when she has gone and the sun is out, it's the valley's again ({_g.Audio.Setting}: \"{_g.Audio.NowPlaying?.Name}\")");
        _s.Weather = sky;
        _s.Clock.Minutes = minutes;

        static bool Calm(TrackSpec t) => t.Bpm <= 90 && !t.Moods.HasFlag(Moods.Dungeon);
        bool Hers() => _g.Audio.NowPlaying is { } on && Outings.All.Any(o => o.Name == on.Name);
    }
}
