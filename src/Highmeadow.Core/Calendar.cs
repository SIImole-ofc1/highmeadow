namespace Highmeadow.Core;

public enum Season { Spring, Summer, Fall, Winter }

public enum Weather { Sunny, Rain, Snow }

public static class SeasonExtensions
{
    public static Season Next(this Season s) => (Season)(((int)s + 1) % 4);
}

/// <summary>
/// In-game calendar and clock. Time moves in 10-minute ticks from 6:00 am until 2:00 am,
/// when the farmer passes out. The day (6 am to 8 pm) takes 10 real minutes and the night
/// (8 pm to 2 am) takes 5. Each season lasts 28 days.
/// </summary>
public sealed class GameClock
{
    public const int DaysPerSeason = 28;
    public const int DayStart = 6 * 60;
    public const int NightStart = 20 * 60;
    public const int PassOutTime = 26 * 60; // 2:00 am the next morning
    public const int MinutesPerTick = 10;

    /// <summary>Real seconds the day and the night last.</summary>
    public const double DaySeconds = 600, NightSeconds = 300;

    public static readonly double DayTick = DaySeconds / ((NightStart - DayStart) / MinutesPerTick);
    public static readonly double NightTick = NightSeconds / ((PassOutTime - NightStart) / MinutesPerTick);

    static readonly string[] WeekDays = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };

    double _accumulator;
    double? _fixedTick;

    public int Year { get; set; } = 1;
    public Season Season { get; set; } = Season.Spring;
    public int Day { get; set; } = 1;
    public int Minutes { get; set; } = DayStart;

    /// <summary>Real seconds for one 10-minute tick of game time right now. Can be fixed for testing.</summary>
    public double SecondsPerTick
    {
        get => _fixedTick ?? (Minutes < NightStart ? DayTick : NightTick);
        set => _fixedTick = value;
    }

    public int TotalDays => (Year - 1) * DaysPerSeason * 4 + (int)Season * DaysPerSeason + Day;
    public string WeekDay => WeekDays[(Day - 1) % 7];
    public bool IsPastPassOut => Minutes >= PassOutTime;
    public bool IsNight => Minutes >= NightStart;

    /// <summary>Fractional hour of the day (6.0 .. 26.0), smooth between ticks. Used for lighting.</summary>
    public float SmoothHour
    {
        get
        {
            if (Minutes >= PassOutTime) return PassOutTime / 60f;
            double frac = Math.Clamp(_accumulator / SecondsPerTick, 0, 1);
            return (float)((Minutes + frac * MinutesPerTick) / 60.0);
        }
    }

    /// <summary>Advances the clock by real seconds. Returns how many 10-minute ticks passed.</summary>
    public int Advance(double seconds)
    {
        if (Minutes >= PassOutTime) return 0;
        _accumulator += seconds;
        int ticks = 0;
        while (_accumulator >= SecondsPerTick && Minutes < PassOutTime)
        {
            _accumulator -= SecondsPerTick;
            Minutes += MinutesPerTick;
            ticks++;
        }
        if (Minutes >= PassOutTime) _accumulator = 0;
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

    public static string FormatTime(int minutes)
    {
        int h = minutes / 60 % 24;
        int m = minutes % 60;
        string suffix = h < 12 ? "am" : "pm";
        int h12 = h % 12;
        if (h12 == 0) h12 = 12;
        return $"{h12}:{m:00} {suffix}";
    }
}
