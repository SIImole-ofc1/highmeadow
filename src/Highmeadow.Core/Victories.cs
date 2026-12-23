namespace Highmeadow.Core;

/// <summary>How a fight with a boss went, from its waking to the last blow.</summary>
/// <param name="Seconds">How long it took.</param>
/// <param name="Blows">How many blows it took.</param>
/// <param name="Lost">How much health the farmer lost over it.</param>
/// <param name="Low">The least health they had left at any time.</param>
/// <param name="Friends">How many friends fought beside them.</param>
public readonly record struct FightRecord(float Seconds, int Blows, int Lost, int Low, int Friends = 0);

/// <summary>
/// How big a boss's fall is made: a good fight, a great one, or one for the songs. It goes by how hard the boss is,
/// by the world's difficulty, and by how the fight went.
/// </summary>
public static class Victories
{
    public const int Good = 1, Great = 2, Legend = 3;

    /// <summary>How hard a boss is to begin with: how much it can take, times how hard it hits.</summary>
    public static int Might(MonsterKind kind) => Monsters.MaxHp(kind, 1) * Monsters.Damage(kind);

    /// <summary>What the boss alone is worth.</summary>
    public static int Rank(MonsterKind kind) => Might(kind) switch { >= 1900 => Legend, >= 1400 => Great, _ => Good };

    /// <param name="before">How many of its kind the farmer had beaten already.</param>
    /// <param name="maxHealth">The farmer's health when they're well.</param>
    public static int Size(MonsterKind kind, Difficulty difficulty, int before, in FightRecord fight, int maxHealth)
    {
        int size = Rank(kind);
        if (difficulty == Difficulty.Hard) size++;
        if (Close(fight, maxHealth)) size++;
        // The first of its kind always gets its page; one that was no trouble the second time gets less.
        if (before <= 0) size = Math.Max(size, Great);
        else if (fight.Lost == 0 && fight.Seconds < 12) size--;
        return Math.Clamp(size, Good, Legend);
    }

    /// <summary>It could have gone the other way: a heart left, or not much more.</summary>
    static bool Close(in FightRecord fight, int maxHealth) => fight.Lost > 0 && fight.Low <= Math.Max(GameState.HeartHp, maxHealth / 6);

    /// <summary>The fight in a few words, as the storybook would put it.</summary>
    public static string Verdict(in FightRecord fight, int size, int maxHealth) =>
        fight.Lost == 0 ? "without a scratch"
        : Close(fight, maxHealth) ? "by a hair's breadth"
        : fight.Friends > 0 ? "side by side"
        : fight.Seconds < 20 ? "in the blink of an eye"
        : fight.Seconds > 180 ? "after a long, long fight"
        : size switch { Legend => "one for the songs", Great => "a hard fight", _ => "well fought" };

    /// <summary>How long, in words short enough for a line of writing.</summary>
    public static string Lasted(float seconds)
    {
        int s = Math.Max(1, (int)MathF.Round(seconds)), m = s / 60;
        return m == 0 ? $"{s} second{(s == 1 ? "" : "s")}" : $"{m}:{s % 60:00} minutes";
    }

    /// <summary>"in 48 seconds, with 23 blows" (with friends, nobody counted whose they were)</summary>
    public static string Tale(in FightRecord fight) =>
        $"in {Lasted(fight.Seconds)}, " + (fight.Friends > 0 ? "all together" : fight.Blows <= 1 ? "with a single blow" : $"with {fight.Blows} blows");
}
