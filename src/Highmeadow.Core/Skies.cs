namespace Highmeadow.Core;

/// <summary>
/// The day's sky beyond plain sun, rain or snow: some rainy days break into thunderstorms, some
/// mornings start in thick mist, and some days the wind gets up. Picked from the world's seed and the
/// date, so a day is the same however often it's loaded, and nothing extra goes in the save.
/// </summary>
public static class Skies
{
    /// <summary>Dev shots only: "storm", "fog" or "wind" forces that sky today.</summary>
    public static string? Force;

    static int DayNo(GameClock c) => (c.Year - 1) * 4 * GameClock.DaysPerSeason + (int)c.Season * GameClock.DaysPerSeason + c.Day;

    static float Roll(GameState s, int salt) => (Seeds.Mix(s.Seed, DayNo(s.Clock), salt) & 0xFFFF) / 65536f;

    /// <summary>Rain with thunder and lightning: two rainy days in five, never in winter.</summary>
    public static bool Stormy(GameState s) => Force == "storm" || s.Weather == Weather.Rain && s.Clock.Season != Season.Winter && Roll(s, 9101) < 0.4f;

    /// <summary>A misty morning, thickest at dawn and burnt off by mid-morning; most often in spring and fall.</summary>
    public static bool Foggy(GameState s) => Force == "fog" || s.Weather != Weather.Rain && Roll(s, 9102) < (s.Clock.Season is Season.Spring or Season.Fall ? 0.33f : 0.16f);

    /// <summary>A blustery day: leaves fly, the snow and rain blow sideways. Most often in fall.</summary>
    public static bool Windy(GameState s) => Force == "wind" || !Stormy(s) && Roll(s, 9103) < (s.Clock.Season == Season.Fall ? 0.35f : 0.18f);

    /// <summary>How thick the morning mist is at this hour on a foggy day, from 1 at dawn to nothing by half past ten.</summary>
    public static float MistAt(float hour) => hour < 4 ? 0 : hour < 5 ? hour - 4 : hour < 7 ? 1 : hour < 10.5f ? 1 - (hour - 7) / 3.5f : 0;
}
