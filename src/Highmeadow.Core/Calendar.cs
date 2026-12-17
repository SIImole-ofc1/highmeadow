namespace Highmeadow.Core;

public enum Season { Spring, Summer, Fall, Winter }

public enum Weather { Sunny, Rain, Snow }

/// <summary>How the leafy trees look: as usual for the season, or in one of the in-between stages.</summary>
public enum TreeLook { Normal, Buds, Blossom, Bare }

/// <summary>
/// The look of the valley on a given day: snow melting away in early spring, buds, then blossom,
/// then leaves; in late fall the trees go bare and leaves pile up on the grass.
/// </summary>
public readonly record struct SeasonLook(float SnowCover, TreeLook Trees, float Litter, bool PineSnow)
{
    public static SeasonLook For(GameClock c)
    {
        // How far into the season we are, in days, counting the time of day.
        float t = c.Day - 1 + Math.Clamp((c.Minutes - GameClock.DayStart) / 1200f, 0, 1);
        switch (c.Season)
        {
            case Season.Spring:
            {
                float snow = Math.Clamp(0.85f - t * 0.24f, 0, 1); // gone by the middle of day 4
                var trees = t < 3 ? TreeLook.Buds : t < 10 ? TreeLook.Blossom : TreeLook.Normal;
                return new SeasonLook(snow, trees, 0, snow > 0.45f);
            }
            case Season.Fall:
            {
                float litter = Math.Clamp((t - 12) / 14f, 0, 1) * 0.55f;
                return new SeasonLook(0, t >= 20 ? TreeLook.Bare : TreeLook.Normal, litter, false);
            }
            default:
                return new SeasonLook(0, TreeLook.Normal, 0, false);
        }
    }
}

public static class SeasonExtensions
{
    public static Season Next(this Season s) => (Season)(((int)s + 1) % 4);
}

/// <summary>
/// In-game calendar and clock. Time moves in 10-minute ticks from 6:00 am through the night
/// until 6:00 the next morning, when a new day begins even for a farmer who never went to bed.
/// Each season lasts 28 days. A whole day takes 15 real minutes,
/// but how much of that is daylight changes with the season: summer days are long and its
/// nights short, winter nights long. In spring the day (6 am to 8 pm) takes 10 minutes and
/// the night 5; summer is 11 and 4, fall 9 and 6, and winter 6½ and 8½, with night at 5:30 pm.
/// </summary>
public sealed class GameClock
{
    public const int DaysPerSeason = 28;
    public const int DayStart = 6 * 60;
    public const int NightStart = 20 * 60; // in spring; see NightStartIn
    public const int PassOutTime = 26 * 60; // 2:00 am: the pace of the night is set by the hours before this
    public const int NightEnd = 30 * 60;    // 6:00 am the next morning: the day turns over
    public const int MinutesPerTick = 10;

    /// <summary>Real seconds from waking up until 2 am. The small hours after that pass at the night's pace.</summary>
    public const double FullDaySeconds = 900;

    /// <summary>When night falls in each season.</summary>
    public static int NightStartIn(Season s) => s switch
    {
        Season.Summer => 21 * 60,
        Season.Fall => 19 * 60,
        Season.Winter => 17 * 60 + 30,
        _ => 20 * 60,
    };

    /// <summary>Real seconds of daylight in each season; the night gets the rest of the 15 minutes.</summary>
    public static double DaySecondsIn(Season s) => s switch
    {
        Season.Summer => 660,
        Season.Fall => 540,
        Season.Winter => 390,
        _ => 600,
    };

    public static double DayTickIn(Season s) => DaySecondsIn(s) / ((NightStartIn(s) - DayStart) / MinutesPerTick);
    public static double NightTickIn(Season s) => (FullDaySeconds - DaySecondsIn(s)) / ((PassOutTime - NightStartIn(s)) / MinutesPerTick);

    /// <summary>When the sky starts to brighten: late in winter, early in summer.</summary>
    public static float DawnIn(Season s) => s switch
    {
        Season.Summer => 5.9f,
        Season.Fall => 6.7f,
        Season.Winter => 7.6f,
        _ => 6.3f,
    };

    static readonly string[] WeekDays = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };

    double _accumulator;
    double? _fixedTick;

    public int Year { get; set; } = 1;
    public Season Season { get; set; } = Season.Spring;
    public int Day { get; set; } = 1;
    public int Minutes { get; set; } = DayStart;

    /// <summary>How much slower than usual the clock runs, from the world's chosen day length.</summary>
    public double Pace { get; set; } = 1;

    /// <summary>Real seconds for one 10-minute tick of game time right now. Can be fixed for testing.</summary>
    public double SecondsPerTick
    {
        get => _fixedTick ?? (Minutes < NightStartIn(Season) ? DayTickIn(Season) : NightTickIn(Season)) * Pace;
        set => _fixedTick = value;
    }

    public int TotalDays => (Year - 1) * DaysPerSeason * 4 + (int)Season * DaysPerSeason + Day;
    public string WeekDay => WeekDays[(Day - 1) % 7];
    public bool IsPastPassOut => Minutes >= PassOutTime;
    /// <summary>6 am has come round again: the night is over and the next day begins.</summary>
    public bool NightOver => Minutes >= NightEnd;
    public bool IsNight => Minutes >= NightStartIn(Season);

    /// <summary>Fractional hour of the day (6.0 .. 30.0), smooth between ticks. Used for lighting.</summary>
    public float SmoothHour
    {
        get
        {
            if (Minutes >= NightEnd) return NightEnd / 60f;
            double frac = Math.Clamp(_accumulator / SecondsPerTick, 0, 1);
            return (float)((Minutes + frac * MinutesPerTick) / 60.0);
        }
    }

    /// <summary>
    /// The hour as the sky sees it: the time of a spring day with the same light. Dawn and dusk
    /// move with the seasons, so in winter it's still dark at 7 and night by half past 5, and in
    /// summer the light lasts until 9. Sky, sun, lamps and night sounds follow this hour, while
    /// shops, people and crops keep to the clock.
    /// </summary>
    public float SolarHour => ToSolar(SmoothHour, Season);

    public static float ToSolar(float hour, Season season)
    {
        float dawn = DawnIn(season), dusk = NightStartIn(season) / 60f;
        const float SpringDawn = 6.3f, SpringDusk = 20f, Noon = 13f;
        // The small hours come either as 0..4 or, after midnight on the same day, as 24..30.
        float h = hour >= 28 ? hour - 24 : hour;
        if (h < 4) h += 24;
        float solar;
        if (h < dawn) solar = 4 + (h - 4) / (dawn - 4) * (SpringDawn - 4);
        else if (h < Noon) solar = SpringDawn + (h - dawn) / (Noon - dawn) * (Noon - SpringDawn);
        else if (h < dusk) solar = Noon + (h - Noon) / (dusk - Noon) * (SpringDusk - Noon);
        else solar = SpringDusk + (h - dusk) / (28 - dusk) * (28 - SpringDusk);
        return solar >= 24 ? solar - 24 : solar;
    }

    /// <summary>Advances the clock by real seconds. Returns how many 10-minute ticks passed.</summary>
    /// <summary>How far into the current ten minutes the clock is, in seconds.</summary>
    public double Partial => _accumulator;

    /// <summary>Sets the clock to exactly another one's time (a multiplayer guest follows the host's clock).</summary>
    public void SetTo(int year, Season season, int day, int minutes, double partial)
    {
        Year = year;
        Season = season;
        Day = day;
        Minutes = minutes;
        _accumulator = partial;
    }

    public int Advance(double seconds)
    {
        if (Minutes >= NightEnd) return 0;
        _accumulator += seconds;
        int ticks = 0;
        while (_accumulator >= SecondsPerTick && Minutes < NightEnd)
        {
            _accumulator -= SecondsPerTick;
            Minutes += MinutesPerTick;
            ticks++;
        }
        if (Minutes >= NightEnd) _accumulator = 0;
        return ticks;
    }

    /// <summary>Moves to the morning of the next day. Returns true when a new season begins.</summary>
    public bool NextDay()
    {
        Minutes = DayStart;
        _accumulator = 0;
        Day++;
        if (Day <= DaysPerSeason) return false;

        Day = 1;
        if (Season == Season.Winter)
        {
            Season = Season.Spring;
            Year++;
        }
        else
        {
            Season = Season.Next();
        }
        return true;
    }

    public string TimeText => FormatTime(Minutes);

    /// <summary>Show times on the 24-hour clock (from Settings).</summary>
    public static bool Clock24 { get; set; }

    public static string FormatTime(int minutes)
    {
        int h = minutes / 60 % 24;
        int m = minutes % 60;
        if (Clock24) return $"{h}:{m:00}";
        string suffix = h < 12 ? "am" : "pm";
        int h12 = h % 12;
        if (h12 == 0) h12 = 12;
        return $"{h12}:{m:00} {suffix}";
    }
}
