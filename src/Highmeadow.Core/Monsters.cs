namespace Highmeadow.Core;

/// <summary>The things that come out after dark.</summary>
public enum MonsterKind { Slime, Gnome, Skeleton }

/// <summary>
/// The night monsters' numbers: how tough they are, how hard they hit, and when they turn up.
/// Health is in points, ten to a heart.
/// </summary>
public static class Monsters
{
    /// <summary>Points of health a monster starts with, tougher from the second year on.</summary>
    public static int MaxHp(MonsterKind kind, int year) => kind switch
    {
        MonsterKind.Slime => 3 + (year - 1) * 2,
        MonsterKind.Gnome => 4 + (year - 1) * 2,
        _ => 10 + (year - 1) * 4,
    };

    /// <summary>Health a hit from it takes: half a heart, or a whole one for a skeleton's club.</summary>
    public static int Damage(MonsterKind kind) => kind == MonsterKind.Skeleton ? 10 : 5;

    /// <summary>How many may be about at once: a few at first, more as the days go by.</summary>
    public static int MostAtOnce(int totalDays) => Math.Min(8, 3 + totalDays / 8);

    /// <summary>
    /// Which monster comes out next. Slimes from the first night; gnomes from the second;
    /// skeletons from the fourth, and only late (after ten).
    /// </summary>
    public static MonsterKind Pick(Random rng, int totalDays, int minutes, bool noGrace = false)
    {
        bool late = minutes >= 22 * 60 || minutes < 5 * 60;
        // On Hard, everything comes from the first night, and skeletons at any hour of it.
        if (noGrace) (totalDays, late) = (Math.Max(totalDays, 4), true);
        int slime = 5, gnome = totalDays >= 2 ? 3 : 0, skeleton = totalDays >= 4 && late ? 2 : 0;
        int r = rng.Next(slime + gnome + skeleton);
        return r < slime ? MonsterKind.Slime : r < slime + gnome ? MonsterKind.Gnome : MonsterKind.Skeleton;
    }

    public static string Name(MonsterKind kind) => kind switch
    {
        MonsterKind.Slime => "night slime",
        MonsterKind.Gnome => "night gnome",
        _ => "night skeleton",
    };
}
