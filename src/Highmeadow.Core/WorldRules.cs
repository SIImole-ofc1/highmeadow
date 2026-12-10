namespace Highmeadow.Core;

/// <summary>How hard a world is.</summary>
public enum Difficulty { Relaxed, Normal, Hard }

/// <summary>
/// The choices made when a world begins: the season it starts in, the gold in the farmer's pocket,
/// how hard it is, and whether the farmer keeps what they carry when they faint.
/// </summary>
public sealed class WorldRules
{
    public Season StartSeason { get; set; } = Season.Spring;
    public int StartGold { get; set; } = 500;
    public Difficulty Difficulty { get; set; } = Difficulty.Normal;

    /// <summary>
    /// On: the farmer wakes at home with everything they carried. Off: it all stays behind in
    /// satchels where they fainted, to go back for.
    /// </summary>
    public bool KeepItems { get; set; } = true;

    /// <summary>The day the world began, counted as <see cref="GameClock.TotalDays"/> counts.</summary>
    public int StartDay { get; set; } = 1;

    public static readonly int[] GoldChoices = { 0, 100, 250, 500, 1000, 2500, 5000 };

    /// <summary>How much a monster's blow hurts, next to normal.</summary>
    public float MonsterDamage => Difficulty switch { Difficulty.Relaxed => 0.5f, Difficulty.Hard => 1.5f, _ => 1 };

    /// <summary>How many monsters come out at once, next to normal.</summary>
    public float MonsterNumbers => Difficulty switch { Difficulty.Relaxed => 0.6f, Difficulty.Hard => 1.5f, _ => 1 };

    /// <summary>How much energy tools and work take, next to normal.</summary>
    public float Tiring => Difficulty switch { Difficulty.Relaxed => 0.75f, Difficulty.Hard => 1.25f, _ => 1 };

    /// <summary>The gold a neighbour takes for carrying a fainted (or passed out) farmer home.</summary>
    public int FaintFee(int gold) => Difficulty switch
    {
        Difficulty.Relaxed => 0,
        Difficulty.Hard => Math.Min(gold / 5, 1000),
        _ => Math.Min(gold / 10, 250),
    };

    public static string Describe(Difficulty d) => d switch
    {
        Difficulty.Relaxed => "Monsters hit softly and come out less, work tires you less, and fainting costs no gold.",
        Difficulty.Hard => "Monsters hit harder and come out more, work tires you more, and fainting costs a fifth of your gold (up to 1,000g).",
        _ => "The valley as it's meant to be. Fainting costs a tenth of your gold (up to 250g).",
    };

    /// <summary>The seeds a farmer starts with: a crop that grows in the season they begin in.</summary>
    public static (string Seeds, int Count) StarterSeeds(Season s) => s switch
    {
        Season.Summer => ("sunflower_seeds", 10),
        Season.Fall => ("carrot_seeds", 15),
        Season.Winter => ("frost_kale_seeds", 8),
        _ => ("radish_seeds", 15),
    };

    public WorldRules Clone() => (WorldRules)MemberwiseClone();
}
